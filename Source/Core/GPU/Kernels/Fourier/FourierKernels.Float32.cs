using System;
using BAVCL.Core.Exceptions;
using ILGPU;
using ILGPU.Algorithms;
using ILGPU.Runtime;
using ILGPU.Util;

namespace BAVCL;

public partial class GPU
{
	private const float Fft32TwoPi = 6.2831853071795864769f;
	private const float Fft32Pi = 3.1415926535897932385f;
	private const float Fft32Cos2Pi3 = -0.5f;
	private const float Fft32Sin2Pi3 = 0.86602540378443864676f;
	private const float Fft32Cos2Pi5 = 0.30901699437494742410f;
	private const float Fft32Sin2Pi5 = 0.95105651629515357212f;
	private const float Fft32Cos4Pi5 = -0.80901699437494742410f;
	private const float Fft32Sin4Pi5 = 0.58778525229247312917f;
	private const float Fft32Cos2Pi7 = 0.62348980185873353053f;
	private const float Fft32Sin2Pi7 = 0.78183148246802980871f;
	private const float Fft32Cos4Pi7 = -0.22252093395631440429f;
	private const float Fft32Sin4Pi7 = 0.97492791218182360702f;
	private const float Fft32Cos6Pi7 = -0.90096886790241912624f;
	private const float Fft32Sin6Pi7 = 0.43388373911755812048f;

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>>
		fftRealFloatToSplit = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftRealFloatToSplit), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32SharedPow2 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32SharedPow2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32Radix2 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32Radix4 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix4), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32Radix3 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix3), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32Radix5 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix5), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32Radix7 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix7), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32BluesteinInitKernel = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinInitKernel), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32BluesteinChirpPad = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinChirpPad), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, int, int>
		fftFloat32BluesteinZeroTail = (_, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinZeroTail), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int>
		fftFloat32BluesteinMulIP = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinMulIP), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32BluesteinUnpad = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinUnpad), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>
		fftFloat32Transpose = (_, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Transpose), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>
		fftFloat32TransposeAligned = (_, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32TransposeAligned), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, float>
		fftFloat32ScaleIP = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32ScaleIP), KernelDomain.Fourier);

	internal void LoadFourierFloat32Kernels()
	{
		fftRealFloatToSplit = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>>(FftRealFloatToSplit_Kern);
		fftFloat32SharedPow2 = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32SharedPow2_Kern);
		fftFloat32Radix2 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32Radix2_Kern);
		fftFloat32Radix4 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32Radix4_Kern);
		fftFloat32Radix3 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32Radix3_Kern);
		fftFloat32Radix5 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32Radix5_Kern);
		fftFloat32Radix7 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32Radix7_Kern);
		fftFloat32BluesteinInitKernel = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinInitKernel_Kern);
		fftFloat32BluesteinChirpPad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinChirpPad_Kern);
		fftFloat32BluesteinZeroTail = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, int, int>(FftFloat32BluesteinZeroTail_Kern);
		fftFloat32BluesteinMulIP = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int>(FftFloat32BluesteinMulIP_Kern);
		fftFloat32BluesteinUnpad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinUnpad_Kern);
		fftFloat32Transpose = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>(FftFloat32Transpose_Kern);
		fftFloat32TransposeAligned = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>(FftFloat32TransposeAligned_Kern);
		fftFloat32ScaleIP = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, float>(FftFloat32ScaleIP_Kern);
	}

	static void MulComplex32(ref float r, ref float i, float wr, float wi)
	{
		float t = r * wr - i * wi;
		i = r * wi + i * wr;
		r = t;
	}

	static void EvalChirp32(int idx, int n, float sign, out float cr, out float ci)
	{
		long idxSqMod = (long)idx * idx % (2L * n);
		float angle = sign * (Fft32Pi * idxSqMod / n);
		cr = XMath.Cos(angle);
		ci = XMath.Sin(angle);
	}

	static void FftRealFloatToSplit_Kern(
		Index1D index, ArrayView<float> dstReal, ArrayView<float> dstImag, ArrayView<float> srcReal)
	{
		dstReal[index] = srcReal[index];
		dstImag[index] = 0f;
	}

	/// <summary>
	/// Fused shared-memory radix-4/radix-2 DIT block FFT for float32 split complex (2 &lt;= N &lt;= 1024) [20, 22].
	/// Computes twiddles on-device in parallel and fuses pairs of radix-2 stages to halve barriers.
	/// </summary>
	static void FftFloat32SharedPow2_Kern(
		ArrayView<float> dstReal, ArrayView<float> dstImag,
		ArrayView<float> srcReal, ArrayView<float> srcImag,
		int n, int log2N, SpecializedValue<int> inverse)
	{
		ArrayView<float> shared = SharedMemory.GetDynamic<float>();
		int batchOffset = Grid.IdxX * n;
		int tid = Group.IdxX;
		int groupDim = Group.DimX;

		for (int i = tid; i < n; i += groupDim)
		{
			int rev = FftBitReverse(i, log2N);
			shared[rev] = srcReal[batchOffset + i];
			shared[n + rev] = srcImag[batchOffset + i];
		}

		Group.Barrier();

		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);
		int stage = 0;
		int quarterN = n >> 2;

		while (stage + 2 <= log2N)
		{
			int quarter = 1 << stage;
			int mask = quarter - 1;
			float angleStep = sign * (Fft32TwoPi / (quarter << 2));

			for (int b = tid; b < quarterN; b += groupDim)
			{
				int k = b & mask;
				int block = b >> stage;
				int idx0 = (block << (stage + 2)) + k;
				int idx1 = idx0 + quarter;
				int idx2 = idx1 + quarter;
				int idx3 = idx2 + quarter;

				float angle1 = angleStep * k;
				float w1r = XMath.Cos(angle1);
				float w1i = XMath.Sin(angle1);
				float w2r = w1r * w1r - w1i * w1i;
				float w2i = 2f * w1r * w1i;

				float b0r = shared[idx0], b0i = shared[n + idx0];
				float b1r = shared[idx1], b1i = shared[n + idx1];
				float b2r = shared[idx2], b2i = shared[n + idx2];
				float b3r = shared[idx3], b3i = shared[n + idx3];

				MulComplex32(ref b1r, ref b1i, w2r, w2i);
				MulComplex32(ref b3r, ref b3i, w2r, w2i);

				float u0r = b0r + b1r, u0i = b0i + b1i;
				float u1r = b0r - b1r, u1i = b0i - b1i;
				float u2r = b2r + b3r, u2i = b2i + b3i;
				float u3r = b2r - b3r, u3i = b2i - b3i;

				MulComplex32(ref u2r, ref u2i, w1r, w1i);
				MulComplex32(ref u3r, ref u3i, w1r, w1i);

				float rot3r = -sign * u3i;
				float rot3i = sign * u3r;

				shared[idx0] = u0r + u2r;
				shared[n + idx0] = u0i + u2i;
				shared[idx1] = u1r + rot3r;
				shared[n + idx1] = u1i + rot3i;
				shared[idx2] = u0r - u2r;
				shared[n + idx2] = u0i - u2i;
				shared[idx3] = u1r - rot3r;
				shared[n + idx3] = u1i - rot3i;
			}

			Group.Barrier();
			stage += 2;
		}

		if (stage < log2N)
		{
			int half = 1 << stage;
			int mask = half - 1;
			int halfN = n >> 1;
			float angleStep = sign * (Fft32TwoPi / (half << 1));

			for (int b = tid; b < halfN; b += groupDim)
			{
				int k = b & mask;
				int block = b >> stage;
				int idx0 = (block << (stage + 1)) + k;
				int idx1 = idx0 + half;

				float angle = angleStep * k;
				float ur = shared[idx0], ui = shared[n + idx0];
				float vr = shared[idx1], vi = shared[n + idx1];
				MulComplex32(ref vr, ref vi, XMath.Cos(angle), XMath.Sin(angle));

				shared[idx0] = ur + vr;
				shared[n + idx0] = ui + vi;
				shared[idx1] = ur - vr;
				shared[n + idx1] = ui - vi;
			}

			Group.Barrier();
		}

		float scale = Utilities.Select(inverse.Value != 0, 1f / n, 1f);
		for (int i = tid; i < n; i += groupDim)
		{
			dstReal[batchOffset + i] = shared[i] * scale;
			dstImag[batchOffset + i] = shared[n + i] * scale;
		}
	}

	static void FftFloat32Radix2_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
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

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		if (m > 1)
		{
			float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);
			float angle = sign * (Fft32TwoPi * k / (m << 1));
			MulComplex32(ref b1r, ref b1i, XMath.Cos(angle), XMath.Sin(angle));
		}

		dstR[outBase] = b0r + b1r;
		dstI[outBase] = b0i + b1i;
		dstR[outBase + m] = b0r - b1r;
		dstI[outBase + m] = b0i - b1i;
	}

	static void FftFloat32Radix4_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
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
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		if (m > 1)
		{
			float angle = sign * (Fft32TwoPi * k / (m << 2));
			float w1r = XMath.Cos(angle), w1i = XMath.Sin(angle);
			float w2r = w1r * w1r - w1i * w1i, w2i = 2f * w1r * w1i;
			float w3r = w2r * w1r - w2i * w1i, w3i = w2r * w1i + w2i * w1r;
			MulComplex32(ref b1r, ref b1i, w1r, w1i);
			MulComplex32(ref b2r, ref b2i, w2r, w2i);
			MulComplex32(ref b3r, ref b3i, w3r, w3i);
		}

		float t0r = b0r + b2r, t0i = b0i + b2i;
		float t1r = b0r - b2r, t1i = b0i - b2i;
		float t2r = b1r + b3r, t2i = b1i + b3i;
		float t3r = b1r - b3r, t3i = b1i - b3i;
		float t3ir = -sign * t3i, t3ii = sign * t3r;

		dstR[outBase] = t0r + t2r;
		dstI[outBase] = t0i + t2i;
		dstR[outBase + m] = t1r + t3ir;
		dstI[outBase + m] = t1i + t3ii;
		dstR[outBase + m2] = t0r - t2r;
		dstI[outBase + m2] = t0i - t2i;
		dstR[outBase + m3] = t1r - t3ir;
		dstI[outBase + m3] = t1i - t3ii;
	}

	static void FftFloat32Radix3_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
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
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		if (m > 1)
		{
			float angle = sign * (Fft32TwoPi * k / (m * 3));
			float w1r = XMath.Cos(angle), w1i = XMath.Sin(angle);
			float w2r = w1r * w1r - w1i * w1i, w2i = 2f * w1r * w1i;
			MulComplex32(ref b1r, ref b1i, w1r, w1i);
			MulComplex32(ref b2r, ref b2i, w2r, w2i);
		}

		float s3 = sign * Fft32Sin2Pi3;
		float sumR = b1r + b2r, sumI = b1i + b2i;
		float diffR = b1r - b2r, diffI = b1i - b2i;
		float reR = b0r + Fft32Cos2Pi3 * sumR, reI = b0i + Fft32Cos2Pi3 * sumI;
		float imR = -s3 * diffI, imI = s3 * diffR;

		dstR[outBase] = b0r + sumR;
		dstI[outBase] = b0i + sumI;
		dstR[outBase + m] = reR + imR;
		dstI[outBase + m] = reI + imI;
		dstR[outBase + m2] = reR - imR;
		dstI[outBase + m2] = reI - imI;
	}

	static void FftFloat32Radix5_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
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
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		float b4r = srcR[inBase + s4], b4i = srcI[inBase + s4];
		if (m > 1)
		{
			float angle = sign * (Fft32TwoPi * k / (m * 5));
			float w1r = XMath.Cos(angle), w1i = XMath.Sin(angle);
			float w2r = w1r * w1r - w1i * w1i, w2i = 2f * w1r * w1i;
			float w3r = w2r * w1r - w2i * w1i, w3i = w2r * w1i + w2i * w1r;
			float w4r = w2r * w2r - w2i * w2i, w4i = 2f * w2r * w2i;
			MulComplex32(ref b1r, ref b1i, w1r, w1i);
			MulComplex32(ref b2r, ref b2i, w2r, w2i);
			MulComplex32(ref b3r, ref b3i, w3r, w3i);
			MulComplex32(ref b4r, ref b4i, w4r, w4i);
		}

		float sin1 = sign * Fft32Sin2Pi5, sin2 = sign * Fft32Sin4Pi5;
		float t1r = b1r + b4r, t1i = b1i + b4i;
		float t2r = b2r + b3r, t2i = b2i + b3i;
		float t3r = b1r - b4r, t3i = b1i - b4i;
		float t4r = b2r - b3r, t4i = b2i - b3i;

		float r1r = b0r + Fft32Cos2Pi5 * t1r + Fft32Cos4Pi5 * t2r;
		float r1i = b0i + Fft32Cos2Pi5 * t1i + Fft32Cos4Pi5 * t2i;
		float r2r = b0r + Fft32Cos4Pi5 * t1r + Fft32Cos2Pi5 * t2r;
		float r2i = b0i + Fft32Cos4Pi5 * t1i + Fft32Cos2Pi5 * t2i;
		float i1r = -(sin1 * t3i + sin2 * t4i), i1i = sin1 * t3r + sin2 * t4r;
		float i2r = -(sin2 * t3i - sin1 * t4i), i2i = sin2 * t3r - sin1 * t4r;

		dstR[outBase] = b0r + t1r + t2r;
		dstI[outBase] = b0i + t1i + t2i;
		dstR[outBase + m] = r1r + i1r;
		dstI[outBase + m] = r1i + i1i;
		dstR[outBase + m4] = r1r - i1r;
		dstI[outBase + m4] = r1i - i1i;
		dstR[outBase + m2] = r2r + i2r;
		dstI[outBase + m2] = r2i + i2i;
		dstR[outBase + m3] = r2r - i2r;
		dstI[outBase + m3] = r2i - i2i;
	}

	static void FftFloat32Radix7_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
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
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		float b4r = srcR[inBase + s4], b4i = srcI[inBase + s4];
		float b5r = srcR[inBase + s5], b5i = srcI[inBase + s5];
		float b6r = srcR[inBase + s6], b6i = srcI[inBase + s6];
		if (m > 1)
		{
			float angle = sign * (Fft32TwoPi * k / (m * 7));
			float w1r = XMath.Cos(angle), w1i = XMath.Sin(angle);
			float w2r = w1r * w1r - w1i * w1i, w2i = 2f * w1r * w1i;
			float w3r = w2r * w1r - w2i * w1i, w3i = w2r * w1i + w2i * w1r;
			float w4r = w2r * w2r - w2i * w2i, w4i = 2f * w2r * w2i;
			float w5r = w4r * w1r - w4i * w1i, w5i = w4r * w1i + w4i * w1r;
			float w6r = w3r * w3r - w3i * w3i, w6i = 2f * w3r * w3i;
			MulComplex32(ref b1r, ref b1i, w1r, w1i);
			MulComplex32(ref b2r, ref b2i, w2r, w2i);
			MulComplex32(ref b3r, ref b3i, w3r, w3i);
			MulComplex32(ref b4r, ref b4i, w4r, w4i);
			MulComplex32(ref b5r, ref b5i, w5r, w5i);
			MulComplex32(ref b6r, ref b6i, w6r, w6i);
		}

		float sin1 = sign * Fft32Sin2Pi7, sin2 = sign * Fft32Sin4Pi7, sin3 = sign * Fft32Sin6Pi7;
		float t1r = b1r + b6r, t1i = b1i + b6i;
		float t2r = b2r + b5r, t2i = b2i + b5i;
		float t3r = b3r + b4r, t3i = b3i + b4i;
		float d1r = b1r - b6r, d1i = b1i - b6i;
		float d2r = b2r - b5r, d2i = b2i - b5i;
		float d3r = b3r - b4r, d3i = b3i - b4i;

		float r1r = b0r + Fft32Cos2Pi7 * t1r + Fft32Cos4Pi7 * t2r + Fft32Cos6Pi7 * t3r;
		float r1i = b0i + Fft32Cos2Pi7 * t1i + Fft32Cos4Pi7 * t2i + Fft32Cos6Pi7 * t3i;
		float r2r = b0r + Fft32Cos4Pi7 * t1r + Fft32Cos6Pi7 * t2r + Fft32Cos2Pi7 * t3r;
		float r2i = b0i + Fft32Cos4Pi7 * t1i + Fft32Cos6Pi7 * t2i + Fft32Cos2Pi7 * t3i;
		float r3r = b0r + Fft32Cos6Pi7 * t1r + Fft32Cos2Pi7 * t2r + Fft32Cos4Pi7 * t3r;
		float r3i = b0i + Fft32Cos6Pi7 * t1i + Fft32Cos2Pi7 * t2i + Fft32Cos4Pi7 * t3i;

		float i1r = -(sin1 * d1i + sin2 * d2i + sin3 * d3i), i1i = sin1 * d1r + sin2 * d2r + sin3 * d3r;
		float i2r = -(sin2 * d1i - sin3 * d2i - sin1 * d3i), i2i = sin2 * d1r - sin3 * d2r - sin1 * d3r;
		float i3r = -(sin3 * d1i - sin1 * d2i + sin2 * d3i), i3i = sin3 * d1r - sin1 * d2r + sin2 * d3r;

		dstR[outBase] = b0r + t1r + t2r + t3r;
		dstI[outBase] = b0i + t1i + t2i + t3i;
		dstR[outBase + m] = r1r + i1r;
		dstI[outBase + m] = r1i + i1i;
		dstR[outBase + m6] = r1r - i1r;
		dstI[outBase + m6] = r1i - i1i;
		dstR[outBase + m2] = r2r + i2r;
		dstI[outBase + m2] = r2i + i2i;
		dstR[outBase + m5] = r2r - i2r;
		dstI[outBase + m5] = r2i - i2i;
		dstR[outBase + m3] = r3r + i3r;
		dstI[outBase + m3] = r3i + i3i;
		dstR[outBase + m4] = r3r - i3r;
		dstI[outBase + m4] = r3i - i3i;
	}

	/// <summary>Branchless Bluestein convolution kernel initialization on-device [17].</summary>
	static void FftFloat32BluesteinInitKernel_Kern(
		Index1D index,
		ArrayView<float> kernelR, ArrayView<float> kernelI,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		bool isLower = idx < n;
		bool isUpper = idx > convLen - n;
		int dist = Utilities.Select(isLower, idx, convLen - idx);
		bool isActive = isLower | isUpper;

		float kernelSign = Utilities.Select(inverse.Value != 0, -1f, 1f);
		EvalChirp32(dist, n, kernelSign, out float kr, out float ki);
		kernelR[idx] = Utilities.Select(isActive, kr, 0f);
		kernelI[idx] = Utilities.Select(isActive, ki, 0f);
	}

	static void FftFloat32BluesteinChirpPad_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);
		EvalChirp32(idx, n, sign, out float cr, out float ci);

		int sIdx = batch * n + idx;
		float sr = srcR[sIdx], si = srcI[sIdx];
		MulComplex32(ref sr, ref si, cr, ci);

		int dIdx = batch * convLen + idx;
		dstR[dIdx] = sr;
		dstI[dIdx] = si;
	}

	static void FftFloat32BluesteinZeroTail_Kern(
		Index2D index, ArrayView<float> dstR, ArrayView<float> dstI, int n, int convLen)
	{
		int dIdx = index.Y * convLen + n + index.X;
		dstR[dIdx] = 0f;
		dstI[dIdx] = 0f;
	}

	static void FftFloat32BluesteinMulIP_Kern(
		Index2D index,
		ArrayView<float> ioR, ArrayView<float> ioI,
		ArrayView<float> kernelR, ArrayView<float> kernelI,
		int convLen)
	{
		int idx = index.X;
		int tid = index.Y * convLen + idx;
		float ar = ioR[tid], ai = ioI[tid];
		MulComplex32(ref ar, ref ai, kernelR[idx], kernelI[idx]);
		ioR[tid] = ar;
		ioI[tid] = ai;
	}

	static void FftFloat32BluesteinUnpad_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);
		float scale = Utilities.Select(inverse.Value != 0, 1f / n, 1f);
		EvalChirp32(idx, n, sign, out float cr, out float ci);

		int sIdx = batch * convLen + idx;
		float sr = srcR[sIdx], si = srcI[sIdx];
		MulComplex32(ref sr, ref si, cr, ci);

		int dIdx = batch * n + idx;
		dstR[dIdx] = sr * scale;
		dstI[dIdx] = si * scale;
	}

	static void FftFloat32TransposeAligned_Kern(
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int rows, int cols)
	{
		ArrayView<float> tileR = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		ArrayView<float> tileI = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		int s = y * cols + x;
		int tIn = Group.IdxY * FftTransposeStride + Group.IdxX;
		tileR[tIn] = srcR[s];
		tileI[tIn] = srcI[s];
		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;
		int d = outY * rows + outX;
		int tOut = Group.IdxX * FftTransposeStride + Group.IdxY;
		dstR[d] = tileR[tOut];
		dstI[d] = tileI[tOut];
	}

	static void FftFloat32Transpose_Kern(
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int rows, int cols)
	{
		ArrayView<float> tileR = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		ArrayView<float> tileI = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		if (x < cols && y < rows)
		{
			int s = y * cols + x;
			int t = Group.IdxY * FftTransposeStride + Group.IdxX;
			tileR[t] = srcR[s];
			tileI[t] = srcI[s];
		}

		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;

		if (outX < rows && outY < cols)
		{
			int d = outY * rows + outX;
			int t = Group.IdxX * FftTransposeStride + Group.IdxY;
			dstR[d] = tileR[t];
			dstI[d] = tileI[t];
		}
	}

	static void FftFloat32ScaleIP_Kern(
		Index1D index, ArrayView<float> real, ArrayView<float> imag, float scale)
	{
		real[index] *= scale;
		imag[index] *= scale;
	}
}
