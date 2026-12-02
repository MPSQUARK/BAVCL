#pragma warning disable CS0618 // FftResult is obsolete for external callers; internal module maintains it until 0.9.6.
using System;
using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

internal static class FourierCore
{
	public static FftResult Forward(Vector input)
	{
		Guard.FftInput(input);
		ReadOnlySpan<float> values = input.RetrieveReadOnlySpan();
		return TransformRealValues(values, input.Is2D(), input.RowCount(), input.Columns, input.Gpu);
	}

	public static FftResult Forward(VectorInt input)
	{
		Guard.FftInput(input);
		ReadOnlySpan<int> values = input.RetrieveReadOnlySpan();
		float[] converted = ArrayPool<float>.Shared.Rent(values.Length);
		try
		{
			Span<float> srcSpan = converted.AsSpan(0, values.Length);
			for (int i = 0; i < values.Length; i++)
				srcSpan[i] = values[i];

			return TransformRealValues(srcSpan, input.Is2D(), input.RowCount(), input.Columns, input.Gpu);
		}
		finally
		{
			ArrayPool<float>.Shared.Return(converted, clearArray: false);
		}
	}

	public static Vector Inverse(FftResult spectrum)
	{
		ArgumentNullException.ThrowIfNull(spectrum);
		Guard.FftInput(spectrum.Real);
		Guard.MatchingGpu(spectrum.Real, spectrum.Imaginary);

		ReadOnlySpan<float> srcR = spectrum.Real.RetrieveReadOnlySpan();
		ReadOnlySpan<float> srcI = spectrum.Imaginary.RetrieveReadOnlySpan();
		int length = srcR.Length;
		float[] outR = new float[length];
		float[] discardI = ArrayPool<float>.Shared.Rent(length);
		try
		{
			if (spectrum.Real.Is2D())
				FftEngine<float>.Transform2DSplit(srcR, srcI, outR, discardI.AsSpan(0, length), spectrum.Real.RowCount(), spectrum.Columns, inverse: true);
			else
				FftEngine<float>.GetOrCreate(length).TransformSplit(srcR, srcI, outR, discardI.AsSpan(0, length), inverse: true);

			return new Vector(outR, spectrum.Columns, Upload.Defer, spectrum.Real.Gpu);
		}
		finally
		{
			ArrayPool<float>.Shared.Return(discardI, clearArray: false);
		}
	}

	public static VectorComplex64 Forward(VectorComplex64 input) => TransformComplex64(input, inverse: false);
	public static VectorComplex64 Inverse(VectorComplex64 input) => TransformComplex64(input, inverse: true);
	public static void ForwardIP(VectorComplex64 input) => TransformComplex64IP(input, inverse: false);
	public static void InverseIP(VectorComplex64 input) => TransformComplex64IP(input, inverse: true);

	/// <summary>Overflow- and underflow-safe Euclidean magnitude via IEEE-754 <see cref="float.Hypot"/>.</summary>
	public static Vector Magnitude(FftResult spectrum)
	{
		ArgumentNullException.ThrowIfNull(spectrum);
		ReadOnlySpan<float> real = spectrum.Real.RetrieveReadOnlySpan();
		ReadOnlySpan<float> imaginary = spectrum.Imaginary.RetrieveReadOnlySpan();
		float[] values = new float[real.Length];
		for (int i = 0; i < real.Length; i++)
			values[i] = float.Hypot(real[i], imaginary[i]);
		return new Vector(values, spectrum.Columns, Upload.Defer, spectrum.Real.Gpu);
	}

	public static Vector Phase(FftResult spectrum)
	{
		ArgumentNullException.ThrowIfNull(spectrum);
		ReadOnlySpan<float> real = spectrum.Real.RetrieveReadOnlySpan();
		ReadOnlySpan<float> imaginary = spectrum.Imaginary.RetrieveReadOnlySpan();
		float[] values = new float[real.Length];
		for (int i = 0; i < real.Length; i++)
			values[i] = MathF.Atan2(imaginary[i], real[i]);
		return new Vector(values, spectrum.Columns, Upload.Defer, spectrum.Real.Gpu);
	}

	public static Vector RealPart(VectorComplex64 source)
	{
		Guard.FftInput(source);
		ReadOnlySpan<Complex> values = source.RetrieveReadOnlySpan();
		float[] real = new float[values.Length];
		for (int i = 0; i < values.Length; i++)
			real[i] = (float)values[i].Real;
		return new Vector(real, source.Columns, Upload.Defer, source.Gpu);
	}

	public static VectorComplex64 Complex(FftResult source)
	{
		ArgumentNullException.ThrowIfNull(source);
		ReadOnlySpan<float> real = source.Real.RetrieveReadOnlySpan();
		ReadOnlySpan<float> imag = source.Imaginary.RetrieveReadOnlySpan();
		Complex[] output = new Complex[real.Length];
		for (int i = 0; i < real.Length; i++)
			output[i] = new Complex(real[i], imag[i]);
		return new VectorComplex64(output, source.Columns, Upload.Defer, source.Real.Gpu);
	}

	public static void CopyTo(FftResult source, VectorComplex64 destination)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(destination);
		Guard.MatchingFftShape(source.Length, source.Columns, destination.Length, destination.Columns);

		ReadOnlySpan<float> real = source.Real.RetrieveReadOnlySpan();
		ReadOnlySpan<float> imag = source.Imaginary.RetrieveReadOnlySpan();
		using var scope = destination.CpuScope(Upload.Defer);
		EditableView<Complex> view = scope.View;
		for (int i = 0; i < real.Length; i++)
			view[i] = new Complex(real[i], imag[i]);
	}

	public static FftResult Split(VectorComplex64 source)
	{
		Guard.FftInput(source);
		ReadOnlySpan<Complex> values = source.RetrieveReadOnlySpan();
		float[] real = new float[values.Length];
		float[] imag = new float[values.Length];
		for (int i = 0; i < values.Length; i++)
		{
			real[i] = (float)values[i].Real;
			imag[i] = (float)values[i].Imaginary;
		}
		return new FftResult(
			new Vector(real, source.Columns, Upload.Defer, source.Gpu),
			new Vector(imag, source.Columns, Upload.Defer, source.Gpu));
	}

	public static void CopyTo(VectorComplex64 source, FftResult destination)
	{
		Guard.FftInput(source);
		ArgumentNullException.ThrowIfNull(destination);
		Guard.MatchingFftShape(source.Length, source.Columns, destination.Length, destination.Columns);

		ReadOnlySpan<Complex> values = source.RetrieveReadOnlySpan();
		using var realScope = destination.Real.CpuScope(Upload.Defer);
		using var imagScope = destination.Imaginary.CpuScope(Upload.Defer);
		EditableView<float> realView = realScope.View;
		EditableView<float> imagView = imagScope.View;
		for (int i = 0; i < values.Length; i++)
		{
			realView[i] = (float)values[i].Real;
			imagView[i] = (float)values[i].Imaginary;
		}
	}

	private static FftResult TransformRealValues(ReadOnlySpan<float> values, bool is2D, int rows, int columns, GPU gpu)
	{
		int length = values.Length;
		float[] outR = new float[length];
		float[] outI = new float[length];

		if (is2D)
		{
			float[] zeroI = ArrayPool<float>.Shared.Rent(length);
			try
			{
				zeroI.AsSpan(0, length).Clear();
				FftEngine<float>.Transform2DSplit(values, zeroI.AsSpan(0, length), outR, outI, rows, columns, inverse: false);
			}
			finally
			{
				ArrayPool<float>.Shared.Return(zeroI, clearArray: false);
			}
		}
		else
		{
			FftEngine<float>.TransformRealForward(values, outR, outI);
		}

		return new FftResult(
			new Vector(outR, columns, Upload.Defer, gpu),
			new Vector(outI, columns, Upload.Defer, gpu));
	}

	private static VectorComplex64 TransformComplex64(VectorComplex64 input, bool inverse)
	{
		Guard.FftInput(input);
		ReadOnlySpan<Complex> values = input.RetrieveReadOnlySpan();
		Complex[] output = new Complex[values.Length];
		ExecuteComplex64(input, values, output, inverse);
		return new VectorComplex64(output, input.Columns, Upload.Defer, input.Gpu);
	}

	private static void TransformComplex64IP(VectorComplex64 input, bool inverse)
	{
		Guard.FftInput(input);
		int length = input.Length;
		ReadOnlySpan<Complex> values = input.RetrieveReadOnlySpan();
		double[] reArr = ArrayPool<double>.Shared.Rent(length);
		double[] imArr = ArrayPool<double>.Shared.Rent(length);
		try
		{
			Span<double> re = reArr.AsSpan(0, length);
			Span<double> im = imArr.AsSpan(0, length);
			Deinterleave(values, re, im);
			ExecuteComplex64Split(input, re, im, inverse);

			using var scope = input.CpuScope(Upload.Defer);
			EditableView<Complex> view = scope.View;
			for (int i = 0; i < length; i++)
				view[i] = new Complex(re[i], im[i]);
		}
		finally
		{
			ArrayPool<double>.Shared.Return(reArr, clearArray: false);
			ArrayPool<double>.Shared.Return(imArr, clearArray: false);
		}
	}

	private static void ExecuteComplex64(VectorComplex64 shapeSource, ReadOnlySpan<Complex> input, Span<Complex> output, bool inverse)
	{
		int length = input.Length;
		double[] reArr = ArrayPool<double>.Shared.Rent(length);
		double[] imArr = ArrayPool<double>.Shared.Rent(length);
		try
		{
			Span<double> re = reArr.AsSpan(0, length);
			Span<double> im = imArr.AsSpan(0, length);
			Deinterleave(input, re, im);
			ExecuteComplex64Split(shapeSource, re, im, inverse);
			Interleave(re, im, output);
		}
		finally
		{
			ArrayPool<double>.Shared.Return(reArr, clearArray: false);
			ArrayPool<double>.Shared.Return(imArr, clearArray: false);
		}
	}

	private static void ExecuteComplex64Split(VectorComplex64 shapeSource, Span<double> re, Span<double> im, bool inverse)
	{
		if (shapeSource.Is2D())
			FftEngine<double>.Transform2DSplit(re, im, re, im, shapeSource.RowCount(), shapeSource.Columns, inverse);
		else
			FftEngine<double>.GetOrCreate(re.Length).TransformSplit(re, im, re, im, inverse);
	}

	private static void Deinterleave(ReadOnlySpan<Complex> src, Span<double> re, Span<double> im)
	{
		int len = src.Length;
		int i = 0;

		if (Avx2.IsSupported && len >= 4)
		{
			ReadOnlySpan<double> interleaved = MemoryMarshal.Cast<Complex, double>(src);
			ref double srcRef = ref MemoryMarshal.GetReference(interleaved);
			ref double reRef = ref MemoryMarshal.GetReference(re);
			ref double imRef = ref MemoryMarshal.GetReference(im);

			for (; i <= len - 4; i += 4)
			{
				Vector256<double> v0 = Vector256.LoadUnsafe(ref srcRef, (nuint)(i * 2));
				Vector256<double> v1 = Vector256.LoadUnsafe(ref srcRef, (nuint)(i * 2 + 4));
				Vector256<double> lo = Avx.UnpackLow(v0, v1);   // [r0, r2, r1, r3]
				Vector256<double> hi = Avx.UnpackHigh(v0, v1);  // [i0, i2, i1, i3]
				Avx2.Permute4x64(lo, 0xD8).StoreUnsafe(ref reRef, (nuint)i);
				Avx2.Permute4x64(hi, 0xD8).StoreUnsafe(ref imRef, (nuint)i);
			}
		}

		for (; i < len; i++)
		{
			re[i] = src[i].Real;
			im[i] = src[i].Imaginary;
		}
	}

	private static void Interleave(ReadOnlySpan<double> re, ReadOnlySpan<double> im, Span<Complex> dst)
	{
		int len = re.Length;
		int i = 0;

		if (Avx2.IsSupported && len >= 4)
		{
			Span<double> interleaved = MemoryMarshal.Cast<Complex, double>(dst);
			ref double dstRef = ref MemoryMarshal.GetReference(interleaved);
			ref double reRef = ref MemoryMarshal.GetReference(re);
			ref double imRef = ref MemoryMarshal.GetReference(im);

			for (; i <= len - 4; i += 4)
			{
				Vector256<double> rVec = Vector256.LoadUnsafe(ref reRef, (nuint)i);
				Vector256<double> iVec = Vector256.LoadUnsafe(ref imRef, (nuint)i);
				Vector256<double> lo = Avx.UnpackLow(rVec, iVec);   // [r0, i0, r2, i2]
				Vector256<double> hi = Avx.UnpackHigh(rVec, iVec);  // [r1, i1, r3, i3]
				Vector256<double> out0 = Avx.Permute2x128(lo, hi, 0x20); // [r0, i0, r1, i1]
				Vector256<double> out1 = Avx.Permute2x128(lo, hi, 0x31); // [r2, i2, r3, i3]
				out0.StoreUnsafe(ref dstRef, (nuint)(i * 2));
				out1.StoreUnsafe(ref dstRef, (nuint)(i * 2 + 4));
			}
		}

		for (; i < len; i++)
			dst[i] = new Complex(re[i], im[i]);
	}
}
#pragma warning restore CS0618
