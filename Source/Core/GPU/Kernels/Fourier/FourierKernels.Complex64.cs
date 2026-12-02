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

	public Action<AcceleratorStream, KernelConfig, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64SharedPow2 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64SharedPow2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64Radix2 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64Radix4 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix4), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64Radix3 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix3), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64Radix5 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix5), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64Radix7 = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64Radix7), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64BluesteinInitKernel = (_, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinInitKernel), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>
		fftComplex64BluesteinChirpPad = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinChirpPad), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<Complex>, int, int>
		fftComplex64BluesteinZeroTail = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64BluesteinZeroTail), KernelDomain.Fourier);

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

	public Action<AcceleratorStream, Index1D, ArrayView<Complex>, double>
		fftComplex64ScaleIP = (_, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftComplex64ScaleIP), KernelDomain.Fourier);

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
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64Radix2_Kern);
		fftComplex64Radix4 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64Radix4_Kern);
		fftComplex64Radix3 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64Radix3_Kern);
		fftComplex64Radix5 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64Radix5_Kern);
		fftComplex64Radix7 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64Radix7_Kern);
		fftComplex64BluesteinInitKernel = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinInitKernel_Kern);
		fftComplex64BluesteinChirpPad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinChirpPad_Kern);
		fftComplex64BluesteinZeroTail = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, int, int>(FftComplex64BluesteinZeroTail_Kern);
		fftComplex64BluesteinMulIP = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int>(FftComplex64BluesteinMulIP_Kern);
		fftComplex64BluesteinUnpad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<Complex>, ArrayView<Complex>, int, int, SpecializedValue<int>>(FftComplex64BluesteinUnpad_Kern);
		fftComplex64Transpose = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int>(FftComplex64Transpose_Kern);
		fftComplex64TransposeAligned = accelerator.LoadKernel<
			ArrayView<Complex>, ArrayView<Complex>, int, int>(FftComplex64TransposeAligned_Kern);
		fftComplex64ScaleIP = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<Complex>, double>(FftComplex64ScaleIP_Kern);
		fftSplitFloatToComplex64 = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<Complex>, ArrayView<float>, ArrayView<float>>(FftSplitFloatToComplex64_Kern);
		fftComplex64ToSplitFloat = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<Complex>>(FftComplex64ToSplitFloat_Kern);
		fftComplex64ToRealFloat = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<Complex>>(FftComplex64ToRealFloat_Kern);
	}

	static int FftBitReverse(int value, int log2N)
	{
		int reversed = 0;
		for (int b = 0; b < log2N; b++)
		{
			reversed = (reversed << 1) | (value & 1);
			value >>= 1;
		}
		return reversed;
	}

	static Complex MulComplex64(Complex a, Complex w) =>
		new(a.Real * w.Real - a.Imaginary * w.Imaginary, a.Real * w.Imaginary + a.Imaginary * w.Real);

	static Complex EvalChirp64(int idx, int n, double sign)
	{
		long idxSqMod = (long)idx * idx % (2L * n);
		double angle = sign * (Fft64Pi * idxSqMod / n);
		return new(XMath.Cos(angle), XMath.Sin(angle));
	}

	/// <summary>
	/// Fused shared-memory radix-4/radix-2 DIT block FFT for Complex64 power-of-two lengths (2 &lt;= N &lt;= 1024) [20, 22].
	/// Computes twiddles on-device in parallel and fuses pairs of radix-2 stages to halve barrier synchronizations.
	/// </summary>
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

				double angle1 = angleStep * k;
				Complex w1 = new(XMath.Cos(angle1), XMath.Sin(angle1));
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

				double angle = angleStep * k;
				Complex w = new(XMath.Cos(angle), XMath.Sin(angle));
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
		int n, int m, SpecializedValue<int> inverse)
	{
		int stride = n >> 1;
		int local = index.X;
		int batch = index.Y;
		int j = local / m;
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int outBase = batchOffset + j * (m << 1) + k;

		Complex b0 = src[inBase];
		Complex b1 = src[inBase + stride];
		if (m > 1)
		{
			double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
			double angle = sign * (Fft64TwoPi * k / (m << 1));
			b1 = MulComplex64(b1, new(XMath.Cos(angle), XMath.Sin(angle)));
		}

		dst[outBase] = new(b0.Real + b1.Real, b0.Imaginary + b1.Imaginary);
		dst[outBase + m] = new(b0.Real - b1.Real, b0.Imaginary - b1.Imaginary);
	}

	static void FftComplex64Radix4_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, SpecializedValue<int> inverse)
	{
		int stride = n >> 2;
		int local = index.X;
		int batch = index.Y;
		int j = local / m;
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride << 1, s3 = s2 + stride;
		int m2 = m << 1, m3 = m2 + m;
		int outBase = batchOffset + j * (m << 2) + k;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);

		Complex b0 = src[inBase];
		Complex b1 = src[inBase + stride];
		Complex b2 = src[inBase + s2];
		Complex b3 = src[inBase + s3];
		if (m > 1)
		{
			double angle = sign * (Fft64TwoPi * k / (m << 2));
			Complex w1 = new(XMath.Cos(angle), XMath.Sin(angle));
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

		dst[outBase] = new(t0r + t2r, t0i + t2i);
		dst[outBase + m] = new(t1r + t3ir, t1i + t3ii);
		dst[outBase + m2] = new(t0r - t2r, t0i - t2i);
		dst[outBase + m3] = new(t1r - t3ir, t1i - t3ii);
	}

	static void FftComplex64Radix3_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, SpecializedValue<int> inverse)
	{
		int stride = n / 3;
		int local = index.X;
		int batch = index.Y;
		int j = local / m;
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, m2 = m * 2;
		int outBase = batchOffset + j * (m * 3) + k;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2];
		if (m > 1)
		{
			double angle = sign * (Fft64TwoPi * k / (m * 3));
			Complex w1 = new(XMath.Cos(angle), XMath.Sin(angle));
			Complex w2 = MulComplex64(w1, w1);
			b1 = MulComplex64(b1, w1);
			b2 = MulComplex64(b2, w2);
		}

		double s3 = sign * Fft64Sin2Pi3;
		double sumR = b1.Real + b2.Real, sumI = b1.Imaginary + b2.Imaginary;
		double diffR = b1.Real - b2.Real, diffI = b1.Imaginary - b2.Imaginary;
		double reR = b0.Real + Fft64Cos2Pi3 * sumR, reI = b0.Imaginary + Fft64Cos2Pi3 * sumI;
		double imR = -s3 * diffI, imI = s3 * diffR;

		dst[outBase] = new(b0.Real + sumR, b0.Imaginary + sumI);
		dst[outBase + m] = new(reR + imR, reI + imI);
		dst[outBase + m2] = new(reR - imR, reI - imI);
	}

	static void FftComplex64Radix5_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, SpecializedValue<int> inverse)
	{
		int stride = n / 5;
		int local = index.X;
		int batch = index.Y;
		int j = local / m;
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4;
		int outBase = batchOffset + j * (m * 5) + k;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2], b3 = src[inBase + s3], b4 = src[inBase + s4];
		if (m > 1)
		{
			double angle = sign * (Fft64TwoPi * k / (m * 5));
			Complex w1 = new(XMath.Cos(angle), XMath.Sin(angle));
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

		dst[outBase] = new(b0.Real + t1r + t2r, b0.Imaginary + t1i + t2i);
		dst[outBase + m] = new(r1r + i1r, r1i + i1i);
		dst[outBase + m4] = new(r1r - i1r, r1i - i1i);
		dst[outBase + m2] = new(r2r + i2r, r2i + i2i);
		dst[outBase + m3] = new(r2r - i2r, r2i - i2i);
	}

	static void FftComplex64Radix7_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int m, SpecializedValue<int> inverse)
	{
		int stride = n / 7;
		int local = index.X;
		int batch = index.Y;
		int j = local / m;
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4, s5 = stride * 5, s6 = stride * 6;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4, m5 = m * 5, m6 = m * 6;
		int outBase = batchOffset + j * (m * 7) + k;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);

		Complex b0 = src[inBase], b1 = src[inBase + stride], b2 = src[inBase + s2], b3 = src[inBase + s3];
		Complex b4 = src[inBase + s4], b5 = src[inBase + s5], b6 = src[inBase + s6];
		if (m > 1)
		{
			double angle = sign * (Fft64TwoPi * k / (m * 7));
			Complex w1 = new(XMath.Cos(angle), XMath.Sin(angle));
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

		dst[outBase] = new(b0.Real + t1r + t2r + t3r, b0.Imaginary + t1i + t2i + t3i);
		dst[outBase + m] = new(r1r + i1r, r1i + i1i);
		dst[outBase + m6] = new(r1r - i1r, r1i - i1i);
		dst[outBase + m2] = new(r2r + i2r, r2i + i2i);
		dst[outBase + m5] = new(r2r - i2r, r2i - i2i);
		dst[outBase + m3] = new(r3r + i3r, r3i + i3i);
		dst[outBase + m4] = new(r3r - i3r, r3i - i3i);
	}

	/// <summary>Branchless Bluestein convolution kernel initialization on-device [17].</summary>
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

	static void FftComplex64BluesteinChirpPad_Kern(
		Index2D index, ArrayView<Complex> dst, ArrayView<Complex> src,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		Complex chirp = EvalChirp64(idx, n, sign);
		dst[batch * convLen + idx] = MulComplex64(src[batch * n + idx], chirp);
	}

	static void FftComplex64BluesteinZeroTail_Kern(
		Index2D index, ArrayView<Complex> dst, int n, int convLen) =>
		dst[index.Y * convLen + n + index.X] = new(0.0, 0.0);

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

	static void FftComplex64ScaleIP_Kern(Index1D index, ArrayView<Complex> io, double scale)
	{
		Complex v = io[index];
		io[index] = new(v.Real * scale, v.Imaginary * scale);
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
