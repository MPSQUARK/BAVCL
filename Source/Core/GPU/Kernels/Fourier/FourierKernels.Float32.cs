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

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>>
		fftRealFloatPackEven = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftRealFloatPackEven), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int>
		fftRealUnpackHermitian = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftRealUnpackHermitian), KernelDomain.Fourier);

	public Action<AcceleratorStream, KernelConfig, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32SharedPow2 = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32SharedPow2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>
		fftFloat32Radix2 = (_, _, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix2), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>
		fftFloat32Radix4 = (_, _, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix4), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>
		fftFloat32Radix3 = (_, _, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix3), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>
		fftFloat32Radix5 = (_, _, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix5), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>
		fftFloat32Radix7 = (_, _, _, _, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32Radix7), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32BluesteinInitKernel = (_, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinInitKernel), KernelDomain.Fourier);

	public Action<AcceleratorStream, Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32BluesteinChirpPad = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32BluesteinChirpPad), KernelDomain.Fourier);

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

	public Action<AcceleratorStream, KernelConfig, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>
		fftFloat32TwiddleTransposeAligned = (_, _, _, _, _, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftFloat32TwiddleTransposeAligned), KernelDomain.Fourier);

	internal void LoadFourierFloat32Kernels()
	{
		fftRealFloatToSplit = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>>(FftRealFloatToSplit_Kern);
		fftRealFloatPackEven = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>>(FftRealFloatPackEven_Kern);
		fftRealUnpackHermitian = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int>(FftRealUnpackHermitian_Kern);
		fftFloat32SharedPow2 = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32SharedPow2_Kern);
		fftFloat32Radix2 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>(FftFloat32Radix2_Kern);
		fftFloat32Radix4 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>(FftFloat32Radix4_Kern);
		fftFloat32Radix3 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>(FftFloat32Radix3_Kern);
		fftFloat32Radix5 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>(FftFloat32Radix5_Kern);
		fftFloat32Radix7 = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, ulong, int, float, SpecializedValue<int>>(FftFloat32Radix7_Kern);
		fftFloat32BluesteinInitKernel = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinInitKernel_Kern);
		fftFloat32BluesteinChirpPad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinChirpPad_Kern);
		fftFloat32BluesteinMulIP = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int>(FftFloat32BluesteinMulIP_Kern);
		fftFloat32BluesteinUnpad = accelerator.LoadAutoGroupedKernel<
			Index2D, ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32BluesteinUnpad_Kern);
		fftFloat32Transpose = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>(FftFloat32Transpose_Kern);
		fftFloat32TransposeAligned = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int>(FftFloat32TransposeAligned_Kern);
		fftFloat32TwiddleTransposeAligned = accelerator.LoadKernel<
			ArrayView<float>, ArrayView<float>, ArrayView<float>, ArrayView<float>, int, int, SpecializedValue<int>>(FftFloat32TwiddleTransposeAligned_Kern);
	}

	static int Pad32Bank(int idx) => idx + (idx >> 5);

	static void MulComplex32(ref float r, ref float i, float wr, float wi)
	{
		float t = r * wr - i * wi;
		i = r * wi + i * wr;
		r = t;
	}

	static void EvalChirp32(int idx, int n, double sign, out float cr, out float ci)
	{
		// Exact modular reduction and double-precision phase avoid float32 phase loss for large N [13].
		long idxSqMod = (long)idx * idx % (2L * n);
		float angle = (float)(sign * (Fft64Pi * idxSqMod / n));
		XMath.SinCos(angle, out ci, out cr);
	}

	static void StoreScaled32(
		ArrayView<float> dstR, ArrayView<float> dstI, int pos,
		float r, float i, float scale, SpecializedValue<int> flags)
	{
		if ((flags.Value & FftFlagApplyScale) != 0)
		{
			dstR[pos] = r * scale;
			dstI[pos] = i * scale;
			return;
		}
		dstR[pos] = r;
		dstI[pos] = i;
	}

	static void FftRealFloatToSplit_Kern(
		Index1D index, ArrayView<float> dstReal, ArrayView<float> dstImag, ArrayView<float> srcReal)
	{
		dstReal[index] = srcReal[index];
		dstImag[index] = 0f;
	}

	/// <summary>Packs real samples x[2k] + i*x[2k+1] into an N/2 complex array [15].</summary>
	static void FftRealFloatPackEven_Kern(
		Index1D index, ArrayView<float> dstReal, ArrayView<float> dstImag, ArrayView<float> srcReal)
	{
		int baseIdx = index.X << 1;
		dstReal[index] = srcReal[baseIdx];
		dstImag[index] = srcReal[baseIdx + 1];
	}

	/// <summary>
	/// Branchless O(N) Hermitian unpack of an N/2 complex FFT into a full N-point real-input spectrum [15].
	/// Launched with N/2 threads; thread 0 writes DC (0) and Nyquist (N/2), threads k write k and N - k.
	/// </summary>
	static void FftRealUnpackHermitian_Kern(
		Index1D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> zR, ArrayView<float> zI,
		int half)
	{
		int k = index.X;
		int n = half << 1;
		bool isZero = k == 0;
		int mirror = Utilities.Select(isZero, 0, half - k);

		float a = zR[k];
		float b = zI[k];
		float c = zR[mirror];
		float d = zI[mirror];

		float evenR = (a + c) * 0.5f;
		float evenI = (b - d) * 0.5f;
		float oddR = (b + d) * 0.5f;
		float oddI = (c - a) * 0.5f;

		float angle = (float)(-Fft64TwoPi * k / n);
		XMath.SinCos(angle, out float wi, out float wr);
		float rotR = wr * oddR - wi * oddI;
		float rotI = wr * oddI + wi * oddR;

		float xkR = evenR + rotR;
		float xkI = evenI + rotI;
		dstR[k] = xkR;
		dstI[k] = xkI;

		int secondIdx = Utilities.Select(isZero, half, n - k);
		dstR[secondIdx] = Utilities.Select(isZero, evenR - rotR, xkR);
		dstI[secondIdx] = Utilities.Select(isZero, 0f, -xkI);
	}

	/// <summary>
	/// Fused shared-memory radix-4/radix-2 DIT block FFT for float32 split complex (2 &lt;= N &lt;= 2048) [18, 20, 22].
	/// Pads shared memory to eliminate 32-way bank conflicts, peels stage 0, and uses fused XMath.SinCos.
	/// </summary>
	static void FftFloat32SharedPow2_Kern(
		ArrayView<float> dstReal, ArrayView<float> dstImag,
		ArrayView<float> srcReal, ArrayView<float> srcImag,
		int n, int log2N, SpecializedValue<int> inverse)
	{
		ArrayView<float> shared = SharedMemory.GetDynamic<float>();
		int planeStride = Pad32Bank(n);
		int batchOffset = Grid.IdxX * n;
		int tid = Group.IdxX;
		int groupDim = Group.DimX;

		for (int i = tid; i < n; i += groupDim)
		{
			int rev = Pad32Bank(FftBitReverse(i, log2N));
			shared[rev] = srcReal[batchOffset + i];
			shared[planeStride + rev] = srcImag[batchOffset + i];
		}

		Group.Barrier();

		float sign = Utilities.Select(inverse.Value != 0, 1f, -1f);
		int stage = 0;
		int quarterN = n >> 2;

		// Stage 0 (uniform): quarter == 1, k == 0 => w1 = w2 = (1, 0), zero trig evaluations.
		if (log2N >= 2)
		{
			for (int b = tid; b < quarterN; b += groupDim)
			{
				int baseIdx = b << 2;
				int p0 = Pad32Bank(baseIdx);
				int p1 = Pad32Bank(baseIdx + 1);
				int p2 = Pad32Bank(baseIdx + 2);
				int p3 = Pad32Bank(baseIdx + 3);

				float b0r = shared[p0], b0i = shared[planeStride + p0];
				float b1r = shared[p1], b1i = shared[planeStride + p1];
				float b2r = shared[p2], b2i = shared[planeStride + p2];
				float b3r = shared[p3], b3i = shared[planeStride + p3];

				float u0r = b0r + b1r, u0i = b0i + b1i;
				float u1r = b0r - b1r, u1i = b0i - b1i;
				float u2r = b2r + b3r, u2i = b2i + b3i;
				float u3r = b2r - b3r, u3i = b2i - b3i;
				float rot3r = -sign * u3i;
				float rot3i = sign * u3r;

				shared[p0] = u0r + u2r;
				shared[planeStride + p0] = u0i + u2i;
				shared[p1] = u1r + rot3r;
				shared[planeStride + p1] = u1i + rot3i;
				shared[p2] = u0r - u2r;
				shared[planeStride + p2] = u0i - u2i;
				shared[p3] = u1r - rot3r;
				shared[planeStride + p3] = u1i - rot3i;
			}

			Group.Barrier();
			stage = 2;
		}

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
				int p0 = Pad32Bank(idx0);
				int p1 = Pad32Bank(idx0 + quarter);
				int p2 = Pad32Bank(idx0 + (quarter << 1));
				int p3 = Pad32Bank(idx0 + quarter * 3);

				XMath.SinCos(angleStep * k, out float w1i, out float w1r);
				float w2r = w1r * w1r - w1i * w1i;
				float w2i = 2f * w1r * w1i;

				float b0r = shared[p0], b0i = shared[planeStride + p0];
				float b1r = shared[p1], b1i = shared[planeStride + p1];
				float b2r = shared[p2], b2i = shared[planeStride + p2];
				float b3r = shared[p3], b3i = shared[planeStride + p3];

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

				shared[p0] = u0r + u2r;
				shared[planeStride + p0] = u0i + u2i;
				shared[p1] = u1r + rot3r;
				shared[planeStride + p1] = u1i + rot3i;
				shared[p2] = u0r - u2r;
				shared[planeStride + p2] = u0i - u2i;
				shared[p3] = u1r - rot3r;
				shared[planeStride + p3] = u1i - rot3i;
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
				int p0 = Pad32Bank(idx0);
				int p1 = Pad32Bank(idx0 + half);

				XMath.SinCos(angleStep * k, out float wi, out float wr);
				float ur = shared[p0], ui = shared[planeStride + p0];
				float vr = shared[p1], vi = shared[planeStride + p1];
				MulComplex32(ref vr, ref vi, wr, wi);

				shared[p0] = ur + vr;
				shared[planeStride + p0] = ui + vi;
				shared[p1] = ur - vr;
				shared[planeStride + p1] = ui - vi;
			}

			Group.Barrier();
		}

		float scale = Utilities.Select(inverse.Value != 0, 1f / n, 1f);
		for (int i = tid; i < n; i += groupDim)
		{
			int pi = Pad32Bank(i);
			dstReal[batchOffset + i] = shared[pi] * scale;
			dstImag[batchOffset + i] = shared[planeStride + pi] * scale;
		}
	}

	static void FftFloat32Radix2_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int m, ulong mMagic, int mShift, float scale, SpecializedValue<int> flags)
	{
		int stride = n >> 1;
		int local = index.X;
		int batch = index.Y;
		int j = FastDivM(local, mMagic, mShift, flags);
		int k = local - j * m;
		int batchOffset = batch * n;
		int inBase = batchOffset + local;
		int outBase = batchOffset + j * (m << 1) + k;

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			float sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1f, -1f);
			XMath.SinCos(sign * (Fft32TwoPi * k / (m << 1)), out float wi, out float wr);
			MulComplex32(ref b1r, ref b1i, wr, wi);
		}

		StoreScaled32(dstR, dstI, outBase, b0r + b1r, b0i + b1i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m, b0r - b1r, b0i - b1i, scale, flags);
	}

	static void FftFloat32Radix4_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int m, ulong mMagic, int mShift, float scale, SpecializedValue<int> flags)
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
		float sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			XMath.SinCos(sign * (Fft32TwoPi * k / (m << 2)), out float w1i, out float w1r);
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

		StoreScaled32(dstR, dstI, outBase, t0r + t2r, t0i + t2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m, t1r + t3ir, t1i + t3ii, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m2, t0r - t2r, t0i - t2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m3, t1r - t3ir, t1i - t3ii, scale, flags);
	}

	static void FftFloat32Radix3_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int m, ulong mMagic, int mShift, float scale, SpecializedValue<int> flags)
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
		float sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			XMath.SinCos(sign * (Fft32TwoPi * k / (m * 3)), out float w1i, out float w1r);
			float w2r = w1r * w1r - w1i * w1i, w2i = 2f * w1r * w1i;
			MulComplex32(ref b1r, ref b1i, w1r, w1i);
			MulComplex32(ref b2r, ref b2i, w2r, w2i);
		}

		float s3 = sign * Fft32Sin2Pi3;
		float sumR = b1r + b2r, sumI = b1i + b2i;
		float diffR = b1r - b2r, diffI = b1i - b2i;
		float reR = b0r + Fft32Cos2Pi3 * sumR, reI = b0i + Fft32Cos2Pi3 * sumI;
		float imR = -s3 * diffI, imI = s3 * diffR;

		StoreScaled32(dstR, dstI, outBase, b0r + sumR, b0i + sumI, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m, reR + imR, reI + imI, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m2, reR - imR, reI - imI, scale, flags);
	}

	static void FftFloat32Radix5_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int m, ulong mMagic, int mShift, float scale, SpecializedValue<int> flags)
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
		float sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		float b4r = srcR[inBase + s4], b4i = srcI[inBase + s4];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			XMath.SinCos(sign * (Fft32TwoPi * k / (m * 5)), out float w1i, out float w1r);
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

		StoreScaled32(dstR, dstI, outBase, b0r + t1r + t2r, b0i + t1i + t2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m, r1r + i1r, r1i + i1i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m4, r1r - i1r, r1i - i1i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m2, r2r + i2r, r2i + i2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m3, r2r - i2r, r2i - i2i, scale, flags);
	}

	static void FftFloat32Radix7_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int m, ulong mMagic, int mShift, float scale, SpecializedValue<int> flags)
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
		float sign = Utilities.Select((flags.Value & FftFlagInverse) != 0, 1f, -1f);

		float b0r = srcR[inBase], b0i = srcI[inBase];
		float b1r = srcR[inBase + stride], b1i = srcI[inBase + stride];
		float b2r = srcR[inBase + s2], b2i = srcI[inBase + s2];
		float b3r = srcR[inBase + s3], b3i = srcI[inBase + s3];
		float b4r = srcR[inBase + s4], b4i = srcI[inBase + s4];
		float b5r = srcR[inBase + s5], b5i = srcI[inBase + s5];
		float b6r = srcR[inBase + s6], b6i = srcI[inBase + s6];
		if ((flags.Value & FftFlagHasTwiddles) != 0)
		{
			XMath.SinCos(sign * (Fft32TwoPi * k / (m * 7)), out float w1i, out float w1r);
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

		StoreScaled32(dstR, dstI, outBase, b0r + t1r + t2r + t3r, b0i + t1i + t2i + t3i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m, r1r + i1r, r1i + i1i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m6, r1r - i1r, r1i - i1i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m2, r2r + i2r, r2i + i2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m5, r2r - i2r, r2i - i2i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m3, r3r + i3r, r3i + i3i, scale, flags);
		StoreScaled32(dstR, dstI, outBase + m4, r3r - i3r, r3i - i3i, scale, flags);
	}

	/// <summary>Branchless Bluestein convolution kernel initialization on-device [13].</summary>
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

		double kernelSign = Utilities.Select(inverse.Value != 0, -1.0, 1.0);
		EvalChirp32(dist, n, kernelSign, out float kr, out float ki);
		kernelR[idx] = Utilities.Select(isActive, kr, 0f);
		kernelI[idx] = Utilities.Select(isActive, ki, 0f);
	}

	/// <summary>Fused branchless Bluestein chirp multiply + zero-padding over [0, convLen) [13].</summary>
	static void FftFloat32BluesteinChirpPad_Kern(
		Index2D index,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int n, int convLen, SpecializedValue<int> inverse)
	{
		int idx = index.X;
		int batch = index.Y;
		bool inRange = idx < n;
		int safeIdx = Utilities.Select(inRange, idx, 0);
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		EvalChirp32(safeIdx, n, sign, out float cr, out float ci);

		int sIdx = batch * n + safeIdx;
		float sr = srcR[sIdx], si = srcI[sIdx];
		MulComplex32(ref sr, ref si, cr, ci);

		int dIdx = batch * convLen + idx;
		dstR[dIdx] = Utilities.Select(inRange, sr, 0f);
		dstI[dIdx] = Utilities.Select(inRange, si, 0f);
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
		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		float scale = Utilities.Select(inverse.Value != 0, 1f / n, 1f);
		EvalChirp32(idx, n, sign, out float cr, out float ci);

		int sIdx = batch * convLen + idx;
		float sr = srcR[sIdx], si = srcI[sIdx];
		MulComplex32(ref sr, ref si, cr, ci);

		int dIdx = batch * n + idx;
		dstR[dIdx] = sr * scale;
		dstI[dIdx] = si * scale;
	}

	/// <summary>
	/// Fused Bailey 4-step twiddle multiplication and aligned tiled transpose for split float32 [12], [16].
	/// </summary>
	static void FftFloat32TwiddleTransposeAligned_Kern(
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int rows, int cols, SpecializedValue<int> inverse)
	{
		ArrayView<float> tileR = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		ArrayView<float> tileI = SharedMemory.Allocate<float>(FftTransposeTile * FftTransposeStride);
		int x = Grid.IdxX * FftTransposeTile + Group.IdxX;
		int y = Grid.IdxY * FftTransposeTile + Group.IdxY;

		double sign = Utilities.Select(inverse.Value != 0, 1.0, -1.0);
		double nTotal = (double)rows * cols;
		float angle = (float)(sign * (Fft64TwoPi * ((long)x * y) / nTotal));
		XMath.SinCos(angle, out float wi, out float wr);

		int s = y * cols + x;
		float vr = srcR[s];
		float vi = srcI[s];
		MulComplex32(ref vr, ref vi, wr, wi);

		int tIn = Group.IdxY * FftTransposeStride + Group.IdxX;
		tileR[tIn] = vr;
		tileI[tIn] = vi;
		Group.Barrier();

		int outX = Grid.IdxY * FftTransposeTile + Group.IdxX;
		int outY = Grid.IdxX * FftTransposeTile + Group.IdxY;
		int d = outY * rows + outX;
		int tOut = Group.IdxX * FftTransposeStride + Group.IdxY;
		dstR[d] = tileR[tOut];
		dstI[d] = tileI[tOut];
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
}
