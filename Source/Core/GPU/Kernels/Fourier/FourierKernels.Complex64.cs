using System;
using System.Numerics;
using BAVCL.Core.Exceptions;
using ILGPU;
using ILGPU.Algorithms;
using ILGPU.Runtime;
using ILGPU.Util;

namespace BAVCL;

public partial class GPU
{
	private const double Fft64TwoPi = 6.283185307179586476925286766559;
	private const double Fft64Pi = 3.1415926535897932384626433832795;
	private const double Fft64Cos2Pi3 = -0.5;
	private const double Fft64Sin2Pi3 = 0.86602540378443864676372317075294;
	private const double Fft64Cos2Pi5 = 0.30901699437494742410229341718282;
	private const double Fft64Sin2Pi5 = 0.95105651629515357211643933337938;
	private const double Fft64Cos4Pi5 = -0.80901699437494742410229341718282;
	private const double Fft64Sin4Pi5 = 0.58778525229247312916870595463907;
	private const double Fft64Cos2Pi7 = 0.62348980185873353052500488400424;
	private const double Fft64Sin2Pi7 = 0.78183148246802980870844452667406;
	private const double Fft64Cos4Pi7 = -0.22252093395631440428890256449679;
	private const double Fft64Sin4Pi7 = 0.97492791218182360701813168299393;
	private const double Fft64Cos6Pi7 = -0.90096886790241912623610231950745;
	private const double Fft64Sin6Pi7 = 0.43388373911755812047576833284836;

	internal const int FftTransposeTile = 16;
	internal const int FftTransposeStride = 17;

	internal const int FftFlagInverse = 1;
	internal const int FftFlagHasTwiddles = 2;
	internal const int FftFlagApplyScale = 4;
	internal const int FftFlagPow2M = 8;

	public Action<AcceleratorStream, KernelConfig, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64SharedPow2 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64SharedPow2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>
		fftComplex64Radix2 = (_, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>
		fftComplex64Radix4 = (_, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix4), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>
		fftComplex64Radix3 = (_, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix3), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>
		fftComplex64Radix5 = (_, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix5), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>
		fftComplex64Radix7 = (_, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix7), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64BluesteinInitKernel = (_, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinInitKernel), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64BluesteinChirpPad = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinChirpPad), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int>
		fftComplex64BluesteinMulIP = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinMulIP), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64BluesteinUnpad = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinUnpad), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<Complex>, ArrayView<Complex>, int, int>
		fftComplex64Transpose = (_, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Transpose), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<Complex>, ArrayView<Complex>, int, int>
		fftComplex64TransposeAligned = (_, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64TransposeAligned), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64TwiddleTransposeAligned = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64TwiddleTransposeAligned), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<Complex>, ArrayView<float>, ArrayView<float>>
		fftSplitFloatToComplex64 = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftSplitFloatToComplex64), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<Complex>>
		fftComplex64ToSplitFloat = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64ToSplitFloat), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<Complex>>
		fftComplex64ToRealFloat = (_, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64ToRealFloat), KernelDomain.Fourier);

	internal void LoadFourierComplex64Kernels()
	{
		fftComplex64SharedPow2 = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64SharedPow2_Kern);
		fftComplex64Radix2 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>(FftComplex64Radix2_Kern);
		fftComplex64Radix4 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>(FftComplex64Radix4_Kern);
		fftComplex64Radix3 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>(FftComplex64Radix3_Kern);
		fftComplex64Radix5 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>(FftComplex64Radix5_Kern);
		fftComplex64Radix7 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, ulong, int, double, double, SpecializedValue<int>>(FftComplex64Radix7_Kern);
		fftComplex64BluesteinInitKernel = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinInitKernel_Kern);
		fftComplex64BluesteinChirpPad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinChirpPad_Kern);
		fftComplex64BluesteinMulIP = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int>(FftComplex64BluesteinMulIP_Kern);
		fftComplex64BluesteinUnpad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinUnpad_Kern);
		fftComplex64Transpose = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int>(FftComplex64Transpose_Kern);
		fftComplex64TransposeAligned = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int>(FftComplex64TransposeAligned_Kern);
		fftComplex64TwiddleTransposeAligned = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64TwiddleTransposeAligned_Kern);
		fftSplitFloatToComplex64 = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<Complex>, ArrayView<float>, ArrayView<float>>(FftSplitFloatToComplex64_Kern);
		fftComplex64ToSplitFloat = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<Complex>>(FftComplex64ToSplitFloat_Kern);
		fftComplex64ToRealFloat = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<Complex>>(FftComplex64ToRealFloat_Kern);
	}

	static int FftBitReverse(int value, int log2N)
	{
		uint v = (uint)value;
		v = ((v & 0x55555555u) << 1) | ((v >> 1) & 0x55555555u);
		v = ((v & 0x33333333u) << 2) | ((v >> 2) & 0x33333333u);
		v = ((v & 0x0F0F0F0Fu) << 4) | ((v >> 4) & 0x0F0F0F0Fu);
		v = ((v & 0x00FF00FFu) << 8) | ((v >> 8) & 0x00FF00FFu);
		v = (v << 16) | (v >> 16);
		return (int)(v >> (32 - log2N));
	}

	static Complex MulComplex64(Complex a, Complex w) =>
		new(a.Real * w.Real - a.Imaginary * w.Imaginary, a.Real * w.Imaginary + a.Imaginary * w.Real);

	static Complex UnitRoot64(double angle)
	{
		XMath.SinCos(angle, out double s, out double c);
		return new(c, s);
	}

	static Complex EvalChirp64(int idx, int n, double sign)
	{
		long idxSqMod = (long)idx * idx % (2L * n);
		double angle = sign * (Fft64Pi * idxSqMod / n);
		return UnitRoot64(angle);
	}

	static int FastDivM(int local, ulong mMagic, int mShift, SpecializedValue<int> flags)
	{
		if ((flags.Value & FftFlagPow2M) != 0)
			return local >> mShift;
		return (int)(((ulong)(uint)local * mMagic) >> mShift);
	}

	static Complex ScaleComplex64(Complex v, double scale, SpecializedValue<int> flags)
	{
		if ((flags.Value & FftFlagApplyScale) != 0)
			return new(v.Real * scale, v.Imaginary * scale);
		return v;
	}

	/// <summary>
	/// Fused shared-memory radix-4/radix-2 DIT block FFT for Complex64 power-of-two lengths (2 &lt;= N &lt;= 1024) [18, 20, 22].
	/// Peels stage 0 to avoid trivial trig, uses fused XMath.SinCos, and fuses pairs of radix-2 stages to halve barriers.
	/// </summary>
	/// <summary>Shared-memory radix-2 DIT FFT for power-of-two lengths [14], [16].</summary>
	static void FftComplex64SharedPow2_Kern(
		ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int log2N, SpecializedValue<int> inverse)
	{
		ArrayView<Complex> shared = SharedMemory.GetDynamic<Complex>();
		int batchOffset = Grid.IdxX * n;
		int tid = Group.IdxX;
		int groupDim = Group.DimX;

		for (int i = tid; i < n; i += groupDim)
			shared[FftBitReverse(i, log2N)] = src[batchOffset + i];

		Group.Barrier();

		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		int stage = 0;
		int quarterN = n >> 2;

		// Stage 0 (uniform): quarter == 1, k == 0 => w1 = w2 = (1, 0), zero trig evaluations.
		if (log2N >= 2)
		{
			for (int b = tid; b < quarterN; b += groupDim)
			{
				int idx0 = b << 2;
				Complex b0 = shared[idx0];
				Complex b1 = shared[idx0 + 1];
				Complex b2 = shared[idx0 + 2];
				Complex b3 = shared[idx0 + 3];

				double u0r = b0.Real + b1.Real, u0i = b0.Imaginary + b1.Imaginary;
				double u1r = b0.Real - b1.Real, u1i = b0.Imaginary - b1.Imaginary;
				double u2r = b2.Real + b3.Real, u2i = b2.Imaginary + b3.Imaginary;
				double u3r = b2.Real - b3.Real, u3i = b2.Imaginary - b3.Imaginary;
				double rot3r = -sign * u3i;
				double rot3i = sign * u3r;

				shared[idx0] = new(u0r + u2r, u0i + u2i);
				shared[idx0 + 1] = new(u1r + rot3r, u1i + rot3i);
				shared[idx0 + 2] = new(u0r - u2r, u0i - u2i);
				shared[idx0 + 3] = new(u1r - rot3r, u1i - rot3i);
			}

			Group.Barrier();
			stage = 2;
		}

		while (stage + 2 <= log2N)
		{
			int quarter = 1 << stage;
			int mask = quarter - 1;
			double angleStep = sign * (Fft64TwoPi / (quarter << 2));

			for (int b = tid; b < quarterN; b += groupDim)
			{
				int k = b & mask;
				int block = b >> stage;
				int idx0 = (block << (stage + 2)) + k;
				int idx1 = idx0 + quarter;
				int idx2 = idx1 + quarter;
				int idx3 = idx2 + quarter;

				Complex w1 = UnitRoot64(angleStep * k);
				Complex w2 = MulComplex64(w1, w1);

				Complex b0 = shared[idx0];
				Complex b1 = MulComplex64(shared[idx1], w2);
				Complex b2 = shared[idx2];
				Complex b3 = MulComplex64(shared[idx3], w2);

				Complex u0 = new(b0.Real + b1.Real, b0.Imaginary + b1.Imaginary);
				Complex u1 = new(b0.Real - b1.Real, b0.Imaginary - b1.Imaginary);
				Complex u2 = MulComplex64(new(b2.Real + b3.Real, b2.Imaginary + b3.Imaginary), w1);
				Complex u3 = MulComplex64(new(b2.Real - b3.Real, b2.Imaginary - b3.Imaginary), w1);

				double rot3r = -sign * u3.Imaginary;
				double rot3i = sign * u3.Real;

				shared[idx0] = new(u0.Real + u2.Real, u0.Imaginary + u2.Imaginary);
				shared[idx1] = new(u1.Real + rot3r, u1.Imaginary + rot3i);
				shared[idx2] = new(u0.Real - u2.Real, u0.Imaginary - u2.Imaginary);
				shared[idx3] = new(u1.Real - rot3r, u1.Imaginary - rot3i);
			}

			Group.Barrier();
			stage += 2;
		}

		if (stage < log2N)
		{
			int half = 1 << stage;
			int mask = half - 1;
			int halfN = n >> 1;
			double angleStep = sign * (Fft64TwoPi / (half << 1));

			for (int b = tid; b < halfN; b += groupDim)
			{
				int k = b & mask;
				int block = b >> stage;
				int idx0 = (block << (stage + 1)) + k;
				int idx1 = idx0 + half;

				Complex w = UnitRoot64(angleStep * k);
				Complex u = shared[idx0];
				Complex v = MulComplex64(shared[idx1], w);
				shared[idx0] = new(u.Real + v.Real, u.Imaginary + v.Imaginary);
				shared[idx1] = new(u.Real - v.Real, u.Imaginary - v.Imaginary);
			}

			Group.Barrier();
		}

		double scale = Utilities.Select(inverse.Value != 0, 1.0 / n, 1.0);
		for (int i = tid; i < n; i += groupDim)
		{
			Complex v = shared[i];
			dst[batchOffset + i] = new(v.Real * scale, v.Imaginary * scale);
		}
	}

	static void FftComplex64Radix2_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, ulong mMagic, int mShift, double angleStep, double scale, SpecializedValue<int> flags)
	{
		int stride = n >> 1;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int outBase = batchOffset + j * (m << 1) + k;

		Complex b0 = src[inBase];
		Complex b1 = src[inBase + stride];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
			b1 = MulComplex64(b1, UnitRoot64(angleStep * k));

		dst[outBase] = ScaleComplex64(new(b0.Real + b1.Real, b0.Imaginary + b1.Imaginary), scale, flags);
		dst[outBase + m] = ScaleComplex64(new(b0.Real - b1.Real, b0.Imaginary - b1.Imaginary), scale, flags);
	}

	static void FftComplex64Radix4_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, ulong mMagic, int mShift, double angleStep, double scale, SpecializedValue<int> flags)
	{
		int stride = n >> 2;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride << 1, s3 = s2 + stride;
		int m2 = m << 1, m3 = m2 + m;
		int outBase = batchOffset + j * (m << 2) + k;
		double sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1.0, -1.0);

		Complex b0 = src[inBase];
		Complex b1 = src[inBase + stride];
		Complex b2 = src[inBase + s2];
		Complex b3 = src[inBase + s3];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			Complex w1 = UnitRoot64(angleStep * k);
			Complex w2 = MulComplex64(w1, w1);
			Complex w3 = MulComplex64(w2, w1);
			b1 = MulComplex64(b1, w1);
			b2 = MulComplex64(b2, w2);
			b3 = MulComplex64(b3, w3);
		}

		double t0r = b0.Real + b2.Real, t0i = b0.Imaginary + b2.Imaginary;
		double t1r = b0.Real - b2.Real, t1i = b0.Imaginary - b2.Imaginary;
		double t2r = b1.Real + b3.Real, t2i = b1.Imaginary + b3.Imaginary;
		double t3r = b1.Real - b3.Real, t3i = b1.Imaginary - b3.Imaginary;
		double t3ir = -sign * t3i, t3ii = sign * t3r;

		dst[outBase] = ScaleComplex64(new(t0r + t2r, t0i + t2i), scale, flags);
		dst[outBase + m] = ScaleComplex64(new(t1r + t3ir, t1i + t3ii), scale, flags);
		dst[outBase + m2] = ScaleComplex64(new(t0r - t2r, t0i - t2i), scale, flags);
		dst[outBase + m3] = ScaleComplex64(new(t1r - t3ir, t1i - t3ii), scale, flags);
	}

	static void FftComplex64Radix3_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, ulong mMagic, int mShift, double angleStep, double scale, SpecializedValue<int> flags)
	{
		int stride = n / 3;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, m2 = m * 2;
		int outBase = batchOffset + j * (m * 3) + k;
		double sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			Complex w1 = UnitRoot64(angleStep * k);
			Complex w2 = MulComplex64(w1, w1);
			b1 = MulComplex64(b1, w1);
			b2 = MulComplex64(b2, w2);
		}

		double s3 = sign * Fft64Sin2Pi3;
		double sumR = b1.Real + b2.Real, sumI = b1.Imaginary + b2.Imaginary;
		double diffR = b1.Real - b2.Real, diffI = b1.Imaginary - b2.Imaginary;
		double reR = b0.Real + Fft64Cos2Pi3 * sumR, reI = b0.Imaginary + Fft64Cos2Pi3 * sumI;
		double imR = -s3 * diffI, imI = s3 * diffR;

		dst[outBase] = ScaleComplex64(new(b0.Real + sumR, b0.Imaginary + sumI), scale, flags);
		dst[outBase + m] = ScaleComplex64(new(reR + imR, reI + imI), scale, flags);
		dst[outBase + m2] = ScaleComplex64(new(reR - imR, reI - imI), scale, flags);
	}

	static void FftComplex64Radix5_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, ulong mMagic, int mShift, double angleStep, double scale, SpecializedValue<int> flags)
	{
		int stride = n / 5;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4;
		int outBase = batchOffset + j * (m * 5) + k;
		double sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2], b3 = src[inBase + s3], b4 = src[inBase + s4];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			Complex w1 = UnitRoot64(angleStep * k);
			Complex w2 = MulComplex64(w1, w1);
			Complex w3 = MulComplex64(w2, w1);
			Complex w4 = MulComplex64(w2, w2);
			b1 = MulComplex64(b1, w1);
			b2 = MulComplex64(b2, w2);
			b3 = MulComplex64(b3, w3);
			b4 = MulComplex64(b4, w4);
		}

		double sin1 = sign * Fft64Sin2Pi5, sin2 = sign * Fft64Sin4Pi5;
		double t1r = b1.Real + b4.Real, t1i = b1.Imaginary + b4.Imaginary;
		double t2r = b2.Real + b3.Real, t2i = b2.Imaginary + b3.Imaginary;
		double t3r = b1.Real - b4.Real, t3i = b1.Imaginary - b4.Imaginary;
		double t4r = b2.Real - b3.Real, t4i = b2.Imaginary - b3.Imaginary;

		double r1r = b0.Real + Fft64Cos2Pi5 * t1r + Fft64Cos4Pi5 * t2r;
		double r1i = b0.Imaginary + Fft64Cos2Pi5 * t1i + Fft64Cos4Pi5 * t2i;
		double r2r = b0.Real + Fft64Cos4Pi5 * t1r + Fft64Cos2Pi5 * t2r;
		double r2i = b0.Imaginary + Fft64Cos4Pi5 * t1i + Fft64Cos2Pi5 * t2i;
		double i1r = -(sin1 * t3i + sin2 * t4i), i1i = sin1 * t3r + sin2 * t4r;
		double i2r = -(sin2 * t3i - sin1 * t4i), i2i = sin2 * t3r - sin1 * t4r;

		dst[outBase] = ScaleComplex64(new(b0.Real + t1r + t2r, b0.Imaginary + t1i + t2i), scale, flags);
		dst[outBase + m] = ScaleComplex64(new(r1r + i1r, r1i + i1i), scale, flags);
		dst[outBase + m4] = ScaleComplex64(new(r1r - i1r, r1i - i1i), scale, flags);
		dst[outBase + m2] = ScaleComplex64(new(r2r + i2r, r2i + i2i), scale, flags);
		dst[outBase + m3] = ScaleComplex64(new(r2r - i2r, r2i - i2i), scale, flags);
	}

	static void FftComplex64Radix7_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, ulong mMagic, int mShift, double angleStep, double scale, SpecializedValue<int> flags)
	{
		int stride = n / 7;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4, s5 = stride * 5, s6 = stride * 6;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4, m5 = m * 5, m6 = m * 6;
		int outBase = batchOffset + j * (m * 7) + k;
		double sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2], b3 = src[inBase + s3];
		Complex b4 = src[inBase + s4], b5 = src[inBase + s5], b6 = src[inBase + s6];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			Complex w1 = UnitRoot64(angleStep * k);
			Complex w2 = MulComplex64(w1, w1);
			Complex w3 = MulComplex64(w2, w1);
			Complex w4 = MulComplex64(w2, w2);
			Complex w5 = MulComplex64(w4, w1);
			Complex w6 = MulComplex64(w3, w3);
			b1 = MulComplex64(b1, w1);
			b2 = MulComplex64(b2, w2);
			b3 = MulComplex64(b3, w3);
			b4 = MulComplex64(b4, w4);
			b5 = MulComplex64(b5, w5);
			b6 = MulComplex64(b6, w6);
		}

		double sin1 = sign * Fft64Sin2Pi7, sin2 = sign * Fft64Sin4Pi7, sin3 = sign * Fft64Sin6Pi7;
		double t1r = b1.Real + b6.Real, t1i = b1.Imaginary + b6.Imaginary;
		double t2r = b2.Real + b5.Real, t2i = b2.Imaginary + b5.Imaginary;
		double t3r = b3.Real + b4.Real, t3i = b3.Imaginary + b4.Imaginary;
		double d1r = b1.Real - b6.Real, d1i = b1.Imaginary - b6.Imaginary;
		double d2r = b2.Real - b5.Real, d2i = b2.Imaginary - b5.Imaginary;
		double d3r = b3.Real - b4.Real, d3i = b3.Imaginary - b4.Imaginary;

		double r1r = b0.Real + Fft64Cos2Pi7 * t1r + Fft64Cos4Pi7 * t2r + Fft64Cos6Pi7 * t3r;
		double r1i = b0.Imaginary + Fft64Cos2Pi7 * t1i + Fft64Cos4Pi7 * t2i + Fft64Cos6Pi7 * t3i;
		double r2r = b0.Real + Fft64Cos4Pi7 * t1r + Fft64Cos6Pi7 * t2r + Fft64Cos2Pi7 * t3r;
		double r2i = b0.Imaginary + Fft64Cos4Pi7 * t1i + Fft64Cos6Pi7 * t2i + Fft64Cos2Pi7 * t3i;
		double r3r = b0.Real + Fft64Cos6Pi7 * t1r + Fft64Cos2Pi7 * t2r + Fft64Cos4Pi7 * t3r;
		double r3i = b0.Imaginary + Fft64Cos6Pi7 * t1i + Fft64Cos2Pi7 * t2i + Fft64Cos4Pi7 * t3i;

		double i1r = -(sin1 * d1i + sin2 * d2i + sin3 * d3i), i1i = sin1 * d1r + sin2 * d2r + sin3 * d3r;
		double i2r = -(sin2 * d1i - sin3 * d2i - sin1 * d3i), i2i = sin2 * d1r - sin3 * d2r - sin1 * d3r;
		double i3r = -(sin3 * d1i - sin1 * d2i + sin2 * d3i), i3i = sin3 * d1r - sin1 * d2r + sin2 * d3r;

		dst[outBase] = ScaleComplex64(new(b0.Real + t1r + t2r + t3r, b0.Imaginary + t1i + t2i + t3i), scale, flags);
		dst[outBase + m] = ScaleComplex64(new(r1r + i1r, r1i + i1i), scale, flags);
		dst[outBase + m6] = ScaleComplex64(new(r1r - i1r, r1i - i1i), scale, flags);
		dst[outBase + m2] = ScaleComplex64(new(r2r + i2r, r2i + i2i), scale, flags);
		dst[outBase + m5] = ScaleComplex64(new(r2r - i2r, r2i - i2i), scale, flags);
		dst[outBase + m3] = ScaleComplex64(new(r3r + i3r, r3i + i3i), scale, flags);
		dst[outBase + m4] = ScaleComplex64(new(r3r - i3r, r3i - i3i), scale, flags);
	}

	/// <summary>Branchless Bluestein convolution kernel initialization on-device [13].</summary>
	static void FftComplex64BluesteinInitKernel_Kern(
		Index1D index, ArrayView<Complex> kernel, int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		bool isLower = idx < n;
		bool isUpper = idx > convLen - n;
		int dist = Utilities.Select(isLower, idx, convLen - idx);
		bool isActive = isLower | isUpper;

		double kernelSign = Utilities.Select(inverse.Value != 0, -1.0, 1.0);
		Complex kVal = EvalChirp64(dist, n, kernelSign);
		kernel[idx] = new(
			Utilities.Select(isActive, kVal.Real, 0.0),
			Utilities.Select(isActive, kVal.Imaginary, 0.0));
	}

	/// <summary>Fused branchless Bluestein chirp multiply + zero-padding over [0, convLen) [13].</summary>
	static void FftComplex64BluesteinChirpPad_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		bool inRange = idx < n;
		int safeIdx = Utilities.Select(inRange, idx, 0);
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		Complex chirp = EvalChirp64(safeIdx, n, sign);
		Complex val = MulComplex64(src[batch * n + safeIdx], chirp);
		dst[batch * convLen + idx] = new(
			Utilities.Select(inRange, val.Real, 0.0),
			Utilities.Select(inRange, val.Imaginary, 0.0));
	}

	static void FftComplex64BluesteinMulIP_Kern(
		Index2D index, ArrayView<Complex> io, ArrayView<Complex> kernelSpectrum, int convLen)
	{
		int idx = index.X;
		int tid = index.Y * convLen + idx;
		io[tid] = MulComplex64(io[tid], kernelSpectrum[idx]);
	}

	static void FftComplex64BluesteinUnpad_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		double scale = Utilities.Select(inverse.Value != 0, 1.0 / n, 1.0);
		Complex chirp = EvalChirp64(idx, n, sign);
		Complex v = MulComplex64(src[batch * convLen + idx], chirp);
		dst[batch * n + idx] = new(v.Real * scale, v.Imaginary * scale);
	}

	/// <summary>
	/// Fused Bailey 4-step twiddle multiplication and aligned tiled transpose [12], [16].
	/// Multiplies element (y, x) of the (rows x cols) matrix by e^(+-i * 2*pi * x * y / (rows * cols)) before transposing.
	/// </summary>
	static void FftComplex64TwiddleTransposeAligned_Kern(
		ArrayView<Complex> dst, ArrayView<Complex> src, int rows, int cols, SpecializedValue<int> inverse)
	{
		ArrayView<Complex> tile = SharedMemory.Allocate<Complex>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		double nTotal = (double)rows * cols;
		Complex val = src[y * cols + x];
		Complex tw = UnitRoot64(sign * (Fft64TwoPi * ((long)x * y) / nTotal));
		tile[Group.IdxY * FftTransposeStride + Group.IdxX] = MulComplex64(val, tw);
		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;
		dst[outY * rows + outX] = tile[Group.IdxX * FftTransposeStride + Group.IdxY];
	}

	static void FftComplex64TransposeAligned_Kern(
		ArrayView<Complex> dst, ArrayView<Complex> src, int rows, int cols)
	{
		ArrayView<Complex> tile = SharedMemory.Allocate<Complex>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		tile[Group.IdxY * FftTransposeStride + Group.IdxX] = src[y * cols + x];
		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;
		dst[outY * rows + outX] = tile[Group.IdxX * FftTransposeStride + Group.IdxY];
	}

	static void FftComplex64Transpose_Kern(
		ArrayView<Complex> dst, ArrayView<Complex> src, int rows, int cols)
	{
		ArrayView<Complex> tile = SharedMemory.Allocate<Complex>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		if (x < cols && y < rows)
			tile[Group.IdxY * FftTransposeStride + Group.IdxX] = src[y * cols + x];

		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;

		if (outX < rows && outY < cols)
			dst[outY * rows + outX] = tile[Group.IdxX * FftTransposeStride + Group.IdxY];
	}

	static void FftSplitFloatToComplex64_Kern(
		Index1D index, ArrayView<Complex> dst, ArrayView<float> real, ArrayView<float> imaginary) =>
		dst[index] = new(real[index], imaginary[index]);

	static void FftComplex64ToSplitFloat_Kern(
		Index1D index, ArrayView<float> real, ArrayView<float> imaginary, ArrayView<Complex> src)
	{
		Complex v = src[index];
		real[index] = (float)v.Real;
		imaginary[index] = (float)v.Imaginary;
	}

	static void FftComplex64ToRealFloat_Kern(
		Index1D index, ArrayView<float> dstReal, ArrayView<Complex> src) =>
		dstReal[index] = (float)src[index].Real;
}
