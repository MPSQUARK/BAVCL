using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Numerics;
using System.Threading.Tasks;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

/// <summary>
/// Generic CPU FFT engine supporting iterative Stockham mixed-radix {4, 2, 3, 5, 7} [18, 21],
/// Mixed-radix Stockham auto-sort [18], Bluestein chirp-Z for arbitrary lengths [13], packed N/2 real-to-complex FFT [15], and cache-tiled separable 2D.
/// </summary>
internal sealed class FftEngine<T> where T : unmanaged, IFloatingPointIeee754<T>
{
	private static readonly ConcurrentDictionary<int, FftEngine<T>> Cache = new();
	private const int Parallel1DThreshold = 131_072;
	private const int Parallel2DThreshold = 16_384;
	private const int TransposeTile = 16;

	private readonly FftStage<T>[]? _stages;
	private readonly FftEngine<T>? _bluesteinConv;
	private readonly T[]? _chirpR;
	private readonly T[]? _chirpI;
	private readonly T[]? _kernelR;
	private readonly T[]? _kernelI;
	private (T[] TwR, T[] TwI)? _realUnpackTwiddles;

	public int Length { get; }
	public FftAlgorithm Algorithm { get; }

	private FftEngine(int length)
	{
		FftMath.ValidateLength(length);
		Length = length;

		if (length == 1)
		{
			Algorithm = FftAlgorithm.Identity;
			return;
		}

		int[] factors = FftMath.Factorize(length);
		if (factors.Length > 0)
		{
			Algorithm = FftAlgorithm.MixedRadix;
			_stages = BuildMixedRadixStages(factors);
			return;
		}

		Algorithm = FftAlgorithm.Bluestein;
		BuildBluesteinTables(length, out _bluesteinConv, out _chirpR, out _chirpI, out _kernelR, out _kernelI);
	}

	public static FftEngine<T> Create(int length) => new(length);

	public static FftEngine<T> GetOrCreate(int length)
	{
		FftMath.ValidateLength(length);
		if (length > FftMath.MaxCachedPlanLength)
			return new FftEngine<T>(length);

		if (Cache.TryGetValue(length, out FftEngine<T>? cached))
			return cached;

		FftEngine<T> engine = new(length);
		if (Cache.Count < FftMath.MaxCachedPlans)
			Cache.TryAdd(length, engine);
		return engine;
	}

	public void TransformSplit(
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		bool inverse = false)
	{
		Guard.MatchingFftLength(srcR.Length, Length);
		Guard.MatchingFftLength(srcI.Length, Length);
		Guard.MatchingFftLength(dstR.Length, Length);
		Guard.MatchingFftLength(dstI.Length, Length);

		switch (Algorithm)
		{
			case FftAlgorithm.Identity:
				CopyNonOverlapping(srcR, dstR);
				CopyNonOverlapping(srcI, dstI);
				return;

			case FftAlgorithm.MixedRadix:
				TransformMixedRadix(srcR, srcI, dstR, dstI, inverse);
				return;

			case FftAlgorithm.Bluestein:
				TransformBluestein(srcR, srcI, dstR, dstI, inverse);
				return;
		}
	}

	/// <summary>
	/// Real-to-complex forward FFT. For even N &gt;= 2, packs x[2k] + i*x[2k+1] into a single N/2 complex FFT
	/// and unpacks Hermitian bins in O(N) [15].
	/// </summary>
	public static void TransformRealForward(ReadOnlySpan<T> input, Span<T> dstR, Span<T> dstI)
	{
		int n = input.Length;
		FftMath.ValidateLength(n);
		Guard.MatchingFftLength(dstR.Length, n);
		Guard.MatchingFftLength(dstI.Length, n);

		if (n == 1)
		{
			dstR[0] = input[0];
			dstI[0] = T.Zero;
			return;
		}

		if ((n & 1) != 0)
		{
			TransformRealOdd(input, dstR, dstI);
			return;
		}

		TransformRealEvenPacked(input, dstR, dstI);
	}

	public static void Transform2DSplit(
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		int rows, int cols, bool inverse)
	{
		FftMath.ValidateDimensions(rows, cols);
		int total = checked(rows * cols);
		Guard.MatchingFftLength(srcR.Length, total);
		Guard.MatchingFftLength(srcI.Length, total);
		Guard.MatchingFftLength(dstR.Length, total);
		Guard.MatchingFftLength(dstI.Length, total);

		FftEngine<T> rowPlan = GetOrCreate(cols);
		FftEngine<T> colPlan = GetOrCreate(rows);

		T[] bufAR = ArrayPool<T>.Shared.Rent(total);
		T[] bufAI = ArrayPool<T>.Shared.Rent(total);
		T[] bufBR = ArrayPool<T>.Shared.Rent(total);
		T[] bufBI = ArrayPool<T>.Shared.Rent(total);
		try
		{
			bool parallel = total >= Parallel2DThreshold && rows >= 8 && cols >= 8;
			TransformRowsPass(rowPlan, srcR, srcI, bufAR, bufAI, bufBR, bufBI, rows, cols, inverse, parallel);

			TransposePass(bufAR, bufAI, bufBR, bufBI, rows, cols, parallel);
			TransformBatched(colPlan, bufBR, bufBI, bufAR, bufAI, cols, rows, inverse, parallel);

			if (parallel)
			{
				TransposePass(bufAR, bufAI, bufBR, bufBI, cols, rows, parallel: true);
				bufBR.AsSpan(0, total).CopyTo(dstR);
				bufBI.AsSpan(0, total).CopyTo(dstI);
			}
			else
			{
				Transpose(bufAR.AsSpan(0, total), dstR, cols, rows);
				Transpose(bufAI.AsSpan(0, total), dstI, cols, rows);
			}
		}
		finally
		{
			ArrayPool<T>.Shared.Return(bufAR, clearArray: false);
			ArrayPool<T>.Shared.Return(bufAI, clearArray: false);
			ArrayPool<T>.Shared.Return(bufBR, clearArray: false);
			ArrayPool<T>.Shared.Return(bufBI, clearArray: false);
		}
	}

	private static FftStage<T>[] BuildMixedRadixStages(int[] factors)
	{
		FftStage<T>[] stages = new FftStage<T>[factors.Length];
		int groups = 1;
		for (int i = 0; i < factors.Length; i++)
		{
			FftButterflies.BuildStageTwiddles<T>(groups, factors[i], out T[] twR, out T[] twI);
			stages[i] = new FftStage<T>(factors[i], groups, twR, twI);
			groups *= factors[i];
		}
		return stages;
	}

	private static void BuildBluesteinTables(
		int length,
		out FftEngine<T> convEngine,
		out T[] chirpR, out T[] chirpI,
		out T[] kernelR, out T[] kernelI)
	{
		int convLen = FftMath.NextPowerOfTwo(checked(2 * length - 1));
		convEngine = GetOrCreate(convLen);
		chirpR = new T[length];
		chirpI = new T[length];
		kernelR = new T[convLen];
		kernelI = new T[convLen];

		for (int i = 0; i < length; i++)
		{
			Complex c = FftMath.ExactChirpForward(i, length);
			T cr = T.CreateTruncating(c.Real);
			T ci = T.CreateTruncating(c.Imaginary);
			chirpR[i] = cr;
			chirpI[i] = ci;
			kernelR[i] = cr;
			kernelI[i] = -ci;
			if (i != 0)
			{
				kernelR[convLen - i] = cr;
				kernelI[convLen - i] = -ci;
			}
		}

		convEngine.TransformSplit(kernelR, kernelI, kernelR, kernelI, inverse: false);
	}

	private static void TransformRealOdd(ReadOnlySpan<T> input, Span<T> dstR, Span<T> dstI)
	{
		int n = input.Length;
		T[] zeroImag = ArrayPool<T>.Shared.Rent(n);
		try
		{
			Span<T> imag = zeroImag.AsSpan(0, n);
			imag.Clear();
			GetOrCreate(n).TransformSplit(input, imag, dstR, dstI, inverse: false);
		}
		finally
		{
			ArrayPool<T>.Shared.Return(zeroImag, clearArray: false);
		}
	}

	private static void TransformRealEvenPacked(ReadOnlySpan<T> input, Span<T> dstR, Span<T> dstI)
	{
		int n = input.Length;
		int half = n >> 1;
		T[] packR = ArrayPool<T>.Shared.Rent(half);
		T[] packI = ArrayPool<T>.Shared.Rent(half);
		try
		{
			Span<T> zR = packR.AsSpan(0, half);
			Span<T> zI = packI.AsSpan(0, half);
			for (int k = 0; k < half; k++)
			{
				zR[k] = input[k << 1];
				zI[k] = input[(k << 1) + 1];
			}

			FftEngine<T> halfEngine = GetOrCreate(half);
			halfEngine.TransformSplit(zR, zI, zR, zI, inverse: false);
			UnpackHermitianSpectrum(halfEngine, zR, zI, dstR, dstI);
		}
		finally
		{
			ArrayPool<T>.Shared.Return(packR, clearArray: false);
			ArrayPool<T>.Shared.Return(packI, clearArray: false);
		}
	}

	private static void UnpackHermitianSpectrum(
		FftEngine<T> halfEngine,
		ReadOnlySpan<T> zR, ReadOnlySpan<T> zI,
		Span<T> dstR, Span<T> dstI)
	{
		int half = zR.Length;
		int n = half << 1;

		dstR[0] = zR[0] + zI[0];
		dstI[0] = T.Zero;
		dstR[half] = zR[0] - zI[0];
		dstI[half] = T.Zero;

		(T[] twR, T[] twI) = halfEngine.GetRealUnpackTwiddles();
		T halfVal = T.CreateTruncating(0.5);
		for (int k = 1; k < half; k++)
		{
			T a = zR[k];
			T b = zI[k];
			T c = zR[half - k];
			T d = zI[half - k];

			T evenR = (a + c) * halfVal;
			T evenI = (b - d) * halfVal;
			T oddR = (b + d) * halfVal;
			T oddI = (c - a) * halfVal;

			T wr = twR[k];
			T wi = twI[k];
			T rotR = T.FusedMultiplyAdd(wr, oddR, -(wi * oddI));
			T rotI = T.FusedMultiplyAdd(wr, oddI, wi * oddR);

			T xkR = evenR + rotR;
			T xkI = evenI + rotI;
			dstR[k] = xkR;
			dstI[k] = xkI;
			dstR[n - k] = xkR;
			dstI[n - k] = -xkI;
		}
	}

	private (T[] TwR, T[] TwI) GetRealUnpackTwiddles()
	{
		if (_realUnpackTwiddles is { } cached)
			return cached;

		int half = Length;
		int n = half << 1;
		T[] twR = new T[half];
		T[] twI = new T[half];
		double step = -2.0 * Math.PI / n;
		for (int k = 1; k < half; k++)
		{
			(double sin, double cos) = Math.SinCos(step * k);
			twR[k] = T.CreateTruncating(cos);
			twI[k] = T.CreateTruncating(sin);
		}
		var result = (twR, twI);
		if (half <= FftMath.MaxCachedPlanLength)
			_realUnpackTwiddles = result;
		return result;
	}

	private void TransformMixedRadix(
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		bool inverse)
	{
		if (Length >= Parallel1DThreshold)
		{
			TransformMixedRadixParallel(srcR, srcI, dstR, dstI, inverse);
			return;
		}

		FftStage<T>[] stages = _stages!;
		T[] scratchRArr = ArrayPool<T>.Shared.Rent(Length);
		T[] scratchIArr = ArrayPool<T>.Shared.Rent(Length);
		try
		{
			Span<T> scrR = scratchRArr.AsSpan(0, Length);
			Span<T> scrI = scratchIArr.AsSpan(0, Length);
			bool oddStages = (stages.Length & 1) == 1;
			bool aliasesOutput = srcR.Overlaps(dstR) || srcI.Overlaps(dstI);

			Span<T> readR, readI, writeR, writeI;
			int startStage;

			if (oddStages && aliasesOutput)
			{
				srcR.CopyTo(scrR);
				srcI.CopyTo(scrI);
				readR = scrR;
				readI = scrI;
				writeR = dstR;
				writeI = dstI;
				startStage = 0;
			}
			else
			{
				Span<T> firstR = scrR;
				Span<T> firstI = scrI;
				writeR = dstR;
				writeI = dstI;
				if (oddStages)
				{
					firstR = dstR;
					firstI = dstI;
					writeR = scrR;
					writeI = scrI;
				}

				FftStage<T> s0 = stages[0];
				FftButterflies.ApplyStage(s0.Radix, Length, s0.Groups, srcR, srcI, firstR, firstI, s0.TwR, s0.TwI, inverse);
				readR = firstR;
				readI = firstI;
				startStage = 1;
			}

			for (int i = startStage; i < stages.Length; i++)
			{
				FftStage<T> st = stages[i];
				FftButterflies.ApplyStage(st.Radix, Length, st.Groups, readR, readI, writeR, writeI, st.TwR, st.TwI, inverse);
				Span<T> tmpR = readR; readR = writeR; writeR = tmpR;
				Span<T> tmpI = readI; readI = writeI; writeI = tmpI;
			}

			CopyNonOverlapping(readR, dstR);
			CopyNonOverlapping(readI, dstI);

			if (inverse)
				ScaleSpan(dstR, dstI, T.One / T.CreateTruncating(Length));
		}
		finally
		{
			ArrayPool<T>.Shared.Return(scratchRArr, clearArray: false);
			ArrayPool<T>.Shared.Return(scratchIArr, clearArray: false);
		}
	}

	private void TransformMixedRadixParallel(
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		bool inverse)
	{
		FftStage<T>[] stages = _stages!;
		T[] bufAR = ArrayPool<T>.Shared.Rent(Length);
		T[] bufAI = ArrayPool<T>.Shared.Rent(Length);
		T[] bufBR = ArrayPool<T>.Shared.Rent(Length);
		T[] bufBI = ArrayPool<T>.Shared.Rent(Length);
		try
		{
			srcR.CopyTo(bufAR);
			srcI.CopyTo(bufAI);
			T[] readR = bufAR, readI = bufAI;
			T[] writeR = bufBR, writeI = bufBI;
			int workers = Environment.ProcessorCount;

			for (int i = 0; i < stages.Length; i++)
			{
				FftStage<T> st = stages[i];
				int lNext = (Length / st.Radix) / st.Groups;
				if (lNext >= workers)
				{
					var jWorker = new StageJWorker(st.Radix, Length, st.Groups, lNext, workers, readR, readI, writeR, writeI, st.TwR, st.TwI, inverse);
					Parallel.For(0, workers, jWorker.Execute);
				}
				else
				{
					var kWorker = new StageKWorker(st.Radix, Length, st.Groups, lNext, workers, readR, readI, writeR, writeI, st.TwR, st.TwI, inverse);
					Parallel.For(0, workers, kWorker.Execute);
				}

				(readR, writeR) = (writeR, readR);
				(readI, writeI) = (writeI, readI);
			}

			readR.AsSpan(0, Length).CopyTo(dstR);
			readI.AsSpan(0, Length).CopyTo(dstI);

			if (inverse)
				ScaleSpan(dstR, dstI, T.One / T.CreateTruncating(Length));
		}
		finally
		{
			ArrayPool<T>.Shared.Return(bufAR, clearArray: false);
			ArrayPool<T>.Shared.Return(bufAI, clearArray: false);
			ArrayPool<T>.Shared.Return(bufBR, clearArray: false);
			ArrayPool<T>.Shared.Return(bufBI, clearArray: false);
		}
	}

	private void TransformBluestein(
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		bool inverse)
	{
		FftEngine<T> conv = _bluesteinConv!;
		int convLen = conv.Length;
		T conjSign = FftButterflies.ConjugateSignForDirection<T>(inverse);
		T scale = T.One;
		if (inverse)
			scale = T.One / T.CreateTruncating(Length);

		T[] workRArr = ArrayPool<T>.Shared.Rent(convLen);
		T[] workIArr = ArrayPool<T>.Shared.Rent(convLen);
		try
		{
			Span<T> workR = workRArr.AsSpan(0, convLen);
			Span<T> workI = workIArr.AsSpan(0, convLen);
			workR.Slice(Length).Clear();
			workI.Slice(Length).Clear();

			ApplyChirp(srcR, srcI, _chirpR!, _chirpI!, workR, workI, conjSign, T.One);
			conv.TransformSplit(workR, workI, workR, workI, inverse: false);
			ApplyChirp(workR, workI, _kernelR!, _kernelI!, workR, workI, conjSign, T.One);
			conv.TransformSplit(workR, workI, workR, workI, inverse: true);
			ApplyChirp(workR.Slice(0, Length), workI.Slice(0, Length), _chirpR!, _chirpI!, dstR, dstI, conjSign, scale);
		}
		finally
		{
			ArrayPool<T>.Shared.Return(workRArr, clearArray: false);
			ArrayPool<T>.Shared.Return(workIArr, clearArray: false);
		}
	}

	private static void ApplyChirp(
		ReadOnlySpan<T> inR, ReadOnlySpan<T> inI,
		ReadOnlySpan<T> factorR, ReadOnlySpan<T> factorI,
		Span<T> outR, Span<T> outI,
		T conjSign, T scale)
	{
		int len = inR.Length;
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);
		Vector<T> vScale = new(scale);
		int i = 0;

		for (; i <= len - vecW; i += vecW)
		{
			Vector<T> xr = new(inR.Slice(i));
			Vector<T> xi = new(inI.Slice(i));
			Vector<T> fr = new(factorR.Slice(i));
			Vector<T> fi = new Vector<T>(factorI.Slice(i)) * vConj;
			(FftButterflies.FmsVec(xr, fr, xi * fi) * vScale).CopyTo(outR.Slice(i));
			(FftButterflies.FmaVec(xr, fi, xi * fr) * vScale).CopyTo(outI.Slice(i));
		}

		for (; i < len; i++)
		{
			T fr = factorR[i];
			T fi = factorI[i] * conjSign;
			T xr = inR[i];
			T xi = inI[i];
			outR[i] = T.FusedMultiplyAdd(xr, fr, -(xi * fi)) * scale;
			outI[i] = T.FusedMultiplyAdd(xr, fi, xi * fr) * scale;
		}
	}

	private static void TransformRowsPass(
		FftEngine<T> rowPlan,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		T[] dstR, T[] dstI,
		T[] scratchR, T[] scratchI,
		int rows, int cols, bool inverse, bool parallel)
	{
		if (parallel)
		{
			srcR.CopyTo(scratchR);
			srcI.CopyTo(scratchI);
			TransformBatched(rowPlan, scratchR, scratchI, dstR, dstI, rows, cols, inverse, parallel: true);
			return;
		}

		for (int r = 0; r < rows; r++)
		{
			int off = r * cols;
			rowPlan.TransformSplit(
				srcR.Slice(off, cols), srcI.Slice(off, cols),
				dstR.AsSpan(off, cols), dstI.AsSpan(off, cols),
				inverse);
		}
	}

	private static void TransformBatched(
		FftEngine<T> plan,
		T[] srcR, T[] srcI,
		T[] dstR, T[] dstI,
		int count, int length, bool inverse, bool parallel)
	{
		if (parallel)
		{
			var worker = new BatchTransformWorker(plan, srcR, srcI, dstR, dstI, length, inverse);
			Parallel.For(0, count, worker.Execute);
			return;
		}

		for (int i = 0; i < count; i++)
		{
			int off = i * length;
			plan.TransformSplit(
				srcR.AsSpan(off, length), srcI.AsSpan(off, length),
				dstR.AsSpan(off, length), dstI.AsSpan(off, length),
				inverse);
		}
	}

	private static void TransposePass(
		T[] srcR, T[] srcI, T[] dstR, T[] dstI, int rows, int cols, bool parallel)
	{
		int total = rows * cols;
		if (parallel)
		{
			int tileRows = (rows + TransposeTile - 1) / TransposeTile;
			var worker = new TransposeTileWorker(srcR, srcI, dstR, dstI, rows, cols);
			Parallel.For(0, tileRows, worker.Execute);
			return;
		}

		Transpose(srcR.AsSpan(0, total), dstR.AsSpan(0, total), rows, cols);
		Transpose(srcI.AsSpan(0, total), dstI.AsSpan(0, total), rows, cols);
	}

	private static void CopyNonOverlapping(ReadOnlySpan<T> src, Span<T> dst)
	{
		if (!src.Overlaps(dst))
			src.CopyTo(dst);
	}

	private static void ScaleSpan(Span<T> re, Span<T> im, T scale)
	{
		int vecW = Vector<T>.Count;
		Vector<T> vScale = new(scale);
		int i = 0;
		for (; i <= re.Length - vecW; i += vecW)
		{
			(new Vector<T>(re.Slice(i)) * vScale).CopyTo(re.Slice(i));
			(new Vector<T>(im.Slice(i)) * vScale).CopyTo(im.Slice(i));
		}
		for (; i < re.Length; i++)
		{
			re[i] *= scale;
			im[i] *= scale;
		}
	}

	private static void Transpose(ReadOnlySpan<T> src, Span<T> dst, int rows, int cols)
	{
		for (int rt = 0; rt < rows; rt += TransposeTile)
		{
			int rLim = Math.Min(rt + TransposeTile, rows);
			for (int ct = 0; ct < cols; ct += TransposeTile)
			{
				int cLim = Math.Min(ct + TransposeTile, cols);
				for (int r = rt; r < rLim; r++)
				{
					int srcRow = r * cols;
					for (int c = ct; c < cLim; c++)
						dst[c * rows + r] = src[srcRow + c];
				}
			}
		}
	}

	private sealed class BatchTransformWorker(
		FftEngine<T> plan, T[] srcR, T[] srcI, T[] dstR, T[] dstI, int length, bool inverse)
	{
		public void Execute(int index)
		{
			int off = index * length;
			plan.TransformSplit(
				srcR.AsSpan(off, length), srcI.AsSpan(off, length),
				dstR.AsSpan(off, length), dstI.AsSpan(off, length),
				inverse);
		}
	}

	private sealed class TransposeTileWorker(
		T[] srcR, T[] srcI, T[] dstR, T[] dstI, int rows, int cols)
	{
		public void Execute(int tileRow)
		{
			int rt = tileRow * TransposeTile;
			int rLim = Math.Min(rt + TransposeTile, rows);
			for (int ct = 0; ct < cols; ct += TransposeTile)
			{
				int cLim = Math.Min(ct + TransposeTile, cols);
				for (int r = rt; r < rLim; r++)
				{
					int srcRow = r * cols;
					for (int c = ct; c < cLim; c++)
					{
						int dstIdx = c * rows + r;
						int srcIdx = srcRow + c;
						dstR[dstIdx] = srcR[srcIdx];
						dstI[dstIdx] = srcI[srcIdx];
					}
				}
			}
		}
	}

	private sealed class StageJWorker(
		int radix, int n, int m, int lNext, int workers,
		T[] readR, T[] readI, T[] writeR, T[] writeI, T[] twR, T[] twI, bool inverse)
	{
		public void Execute(int workerId)
		{
			int jStart = (int)((long)lNext * workerId / workers);
			int jEnd = (int)((long)lNext * (workerId + 1) / workers);
			if (jStart >= jEnd)
				return;
			FftButterflies.ApplyStageRange(
				radix, n, m, jStart, jEnd, 0, m,
				readR.AsSpan(0, n), readI.AsSpan(0, n),
				writeR.AsSpan(0, n), writeI.AsSpan(0, n),
				twR, twI, inverse);
		}
	}

	private sealed class StageKWorker(
		int radix, int n, int m, int lNext, int workers,
		T[] readR, T[] readI, T[] writeR, T[] writeI, T[] twR, T[] twI, bool inverse)
	{
		public void Execute(int workerId)
		{
			int vecW = Vector<T>.Count;
			int blocks = (m + vecW - 1) / vecW;
			int kStart = Math.Min(m, (int)((long)blocks * workerId / workers) * vecW);
			int kEnd = Math.Min(m, (int)((long)blocks * (workerId + 1) / workers) * vecW);
			if (kStart >= kEnd)
				return;
			FftButterflies.ApplyStageRange(
				radix, n, m, 0, lNext, kStart, kEnd,
				readR.AsSpan(0, n), readI.AsSpan(0, n),
				writeR.AsSpan(0, n), writeI.AsSpan(0, n),
				twR, twI, inverse);
		}
	}
}
