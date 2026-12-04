using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace BAVCL.Modules.Fourier;

/// <summary>
/// Devirtualized, SIMD-vectorized (<see cref="Vector{T}"/> + FMA) Stockham auto-sort mixed-radix {2, 3, 4, 5, 7}
/// butterflies operating on split Structure-of-Arrays (SoA) spans [14, 18].
/// Uses memory-light single-arm twiddle tables (arm 1 only) and derives higher arms (w2, w3, ...) in-register
/// to reduce twiddle memory footprint and cache pressure by 67%-83%.
/// </summary>
internal static class FftButterflies
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T SignForDirection<T>(bool inverse) where T : unmanaged, IFloatingPointIeee754<T>
	{
		if (inverse)
			return T.One;
		return -T.One;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T ConjugateSignForDirection<T>(bool inverse) where T : unmanaged, IFloatingPointIeee754<T>
	{
		if (inverse)
			return -T.One;
		return T.One;
	}

	/// <summary>
	/// Builds single-arm (arm 1) forward twiddle table of length <paramref name="groups"/>.
	/// Higher radix arms (w^2, w^3, ...) are computed in-register to minimize memory footprint and L2/L3 pressure.
	/// </summary>
	public static void BuildStageTwiddles<T>(int groups, int radix, out T[] twR, out T[] twI)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		if (groups == 1)
		{
			twR = [];
			twI = [];
			return;
		}

		twR = new T[groups];
		twI = new T[groups];
		double step = -2.0 * Math.PI / (groups * radix);

		for (int k = 0; k < groups; k++)
		{
			(double sin, double cos) = Math.SinCos(step * k);
			twR[k] = T.CreateTruncating(cos);
			twI[k] = T.CreateTruncating(sin);
		}
	}

	public static void ApplyStage<T>(
		int radix, int n, int m,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int lNext = (n / radix) / m;
		ApplyStageRange(radix, n, m, 0, lNext, 0, m, srcR, srcI, dstR, dstI, twR, twI, inverse);
	}

	public static void ApplyStageRange<T>(
		int radix, int n, int m,
		int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		switch (radix)
		{
			case 4: Radix4(n, m, jStart, jEnd, kStart, kEnd, srcR, srcI, dstR, dstI, twR, twI, inverse); break;
			case 2: Radix2(n, m, jStart, jEnd, kStart, kEnd, srcR, srcI, dstR, dstI, twR, twI, inverse); break;
			case 3: Radix3(n, m, jStart, jEnd, kStart, kEnd, srcR, srcI, dstR, dstI, twR, twI, inverse); break;
			case 5: Radix5(n, m, jStart, jEnd, kStart, kEnd, srcR, srcI, dstR, dstI, twR, twI, inverse); break;
			case 7: Radix7(n, m, jStart, jEnd, kStart, kEnd, srcR, srcI, dstR, dstI, twR, twI, inverse); break;
			default: throw new ArgumentOutOfRangeException(nameof(radix));
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector<T> FmaVec<T>(in Vector<T> a, in Vector<T> b, in Vector<T> c)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		if (Fma.IsSupported && Vector<T>.Count * Unsafe.SizeOf<T>() == 32)
		{
			if (typeof(T) == typeof(double))
				return Fma.MultiplyAdd(a.AsVector256().AsDouble(), b.AsVector256().AsDouble(), c.AsVector256().AsDouble()).As<double, T>().AsVector();
			if (typeof(T) == typeof(float))
				return Fma.MultiplyAdd(a.AsVector256().AsSingle(), b.AsVector256().AsSingle(), c.AsVector256().AsSingle()).As<float, T>().AsVector();
		}
		return a * b + c;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector<T> FmsVec<T>(in Vector<T> a, in Vector<T> b, in Vector<T> c)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		if (Fma.IsSupported && Vector<T>.Count * Unsafe.SizeOf<T>() == 32)
		{
			if (typeof(T) == typeof(double))
				return Fma.MultiplySubtract(a.AsVector256().AsDouble(), b.AsVector256().AsDouble(), c.AsVector256().AsDouble()).As<double, T>().AsVector();
			if (typeof(T) == typeof(float))
				return Fma.MultiplySubtract(a.AsVector256().AsSingle(), b.AsVector256().AsSingle(), c.AsVector256().AsSingle()).As<float, T>().AsVector();
		}
		return a * b - c;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void MulComplexVec<T>(
		in Vector<T> xr, in Vector<T> xi, in Vector<T> wr, in Vector<T> wi,
		out Vector<T> br, out Vector<T> bi)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		br = FmsVec(xr, wr, xi * wi);
		bi = FmaVec(xr, wi, xi * wr);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void SquareUnitVec<T>(
		in Vector<T> wr, in Vector<T> wi,
		out Vector<T> w2r, out Vector<T> w2i)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		w2r = FmsVec(wr, wr, wi * wi);
		Vector<T> ri = wr * wi;
		w2i = ri + ri;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void MulComplexScalar<T>(
		T xr, T xi, T wr, T wi,
		out T br, out T bi)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		br = T.FusedMultiplyAdd(xr, wr, -(xi * wi));
		bi = T.FusedMultiplyAdd(xr, wi, xi * wr);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void SquareUnitScalar<T>(T wr, T wi, out T w2r, out T w2i)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		w2r = T.FusedMultiplyAdd(wr, wr, -(wi * wi));
		T ri = wr * wi;
		w2i = ri + ri;
	}

	private static void Radix2<T>(
		int n, int m, int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int stride = n >> 1;

		if (m == 1)
		{
			for (int j = jStart; j < jEnd; j++)
			{
				T a0r = srcR[j];
				T a0i = srcI[j];
				T a1r = srcR[j + stride];
				T a1i = srcI[j + stride];
				int o = j << 1;
				dstR[o] = a0r + a1r;
				dstI[o] = a0i + a1i;
				dstR[o + 1] = a0r - a1r;
				dstI[o + 1] = a0i - a1i;
			}
			return;
		}

		T conjSign = ConjugateSignForDirection<T>(inverse);
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);

		for (int j = jStart; j < jEnd; j++)
		{
			int inBase = j * m;
			int outBase = j * (m << 1);
			int k = kStart;

			for (; k <= kEnd - vecW; k += vecW)
			{
				int idx = inBase + k;
				Vector<T> b0r = new(srcR.Slice(idx));
				Vector<T> b0i = new(srcI.Slice(idx));
				Vector<T> w1r = new(twR.Slice(k));
				Vector<T> w1i = new Vector<T>(twI.Slice(k)) * vConj;
				MulComplexVec(
					new Vector<T>(srcR.Slice(idx + stride)), new Vector<T>(srcI.Slice(idx + stride)),
					w1r, w1i, out Vector<T> b1r, out Vector<T> b1i);

				int o = outBase + k;
				(b0r + b1r).CopyTo(dstR.Slice(o));
				(b0i + b1i).CopyTo(dstI.Slice(o));
				(b0r - b1r).CopyTo(dstR.Slice(o + m));
				(b0i - b1i).CopyTo(dstI.Slice(o + m));
			}

			for (; k < kEnd; k++)
			{
				int idx = inBase + k;
				T b0r = srcR[idx];
				T b0i = srcI[idx];
				MulComplexScalar(srcR[idx + stride], srcI[idx + stride], twR[k], twI[k] * conjSign, out T b1r, out T b1i);
				int o = outBase + k;
				dstR[o] = b0r + b1r;
				dstI[o] = b0i + b1i;
				dstR[o + m] = b0r - b1r;
				dstI[o + m] = b0i - b1i;
			}
		}
	}

	private static void Radix4<T>(
		int n, int m, int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int stride = n >> 2;
		int s2 = stride << 1;
		int s3 = s2 + stride;
		T sign = SignForDirection<T>(inverse);

		if (m == 1)
		{
			for (int j = jStart; j < jEnd; j++)
			{
				T b0r = srcR[j], b0i = srcI[j];
				T b1r = srcR[j + stride], b1i = srcI[j + stride];
				T b2r = srcR[j + s2], b2i = srcI[j + s2];
				T b3r = srcR[j + s3], b3i = srcI[j + s3];
				StoreRadix4Scalar(dstR, dstI, j << 2, 1, sign, b0r, b0i, b1r, b1i, b2r, b2i, b3r, b3i);
			}
			return;
		}

		int m2 = m << 1;
		int m3 = m2 + m;
		T conjSign = ConjugateSignForDirection<T>(inverse);
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);
		Vector<T> vSign = new(sign);
		Vector<T> vNegSign = new(-sign);

		for (int j = jStart; j < jEnd; j++)
		{
			int inBase = j * m;
			int outBase = j * (m << 2);
			int k = kStart;

			for (; k <= kEnd - vecW; k += vecW)
			{
				int idx = inBase + k;
				Vector<T> w1r = new(twR.Slice(k));
				Vector<T> w1i = new Vector<T>(twI.Slice(k)) * vConj;
				SquareUnitVec(w1r, w1i, out Vector<T> w2r, out Vector<T> w2i);
				MulComplexVec(w2r, w2i, w1r, w1i, out Vector<T> w3r, out Vector<T> w3i);

				Vector<T> b0r = new(srcR.Slice(idx));
				Vector<T> b0i = new(srcI.Slice(idx));
				MulComplexVec(new Vector<T>(srcR.Slice(idx + stride)), new Vector<T>(srcI.Slice(idx + stride)), w1r, w1i, out Vector<T> b1r, out Vector<T> b1i);
				MulComplexVec(new Vector<T>(srcR.Slice(idx + s2)), new Vector<T>(srcI.Slice(idx + s2)), w2r, w2i, out Vector<T> b2r, out Vector<T> b2i);
				MulComplexVec(new Vector<T>(srcR.Slice(idx + s3)), new Vector<T>(srcI.Slice(idx + s3)), w3r, w3i, out Vector<T> b3r, out Vector<T> b3i);

				Vector<T> t0r = b0r + b2r, t0i = b0i + b2i;
				Vector<T> t1r = b0r - b2r, t1i = b0i - b2i;
				Vector<T> t2r = b1r + b3r, t2i = b1i + b3i;
				Vector<T> t3r = b1r - b3r, t3i = b1i - b3i;
				Vector<T> rotR = vNegSign * t3i, rotI = vSign * t3r;

				int o = outBase + k;
				(t0r + t2r).CopyTo(dstR.Slice(o));
				(t0i + t2i).CopyTo(dstI.Slice(o));
				(t1r + rotR).CopyTo(dstR.Slice(o + m));
				(t1i + rotI).CopyTo(dstI.Slice(o + m));
				(t0r - t2r).CopyTo(dstR.Slice(o + m2));
				(t0i - t2i).CopyTo(dstI.Slice(o + m2));
				(t1r - rotR).CopyTo(dstR.Slice(o + m3));
				(t1i - rotI).CopyTo(dstI.Slice(o + m3));
			}

			for (; k < kEnd; k++)
			{
				int idx = inBase + k;
				T w1r = twR[k], w1i = twI[k] * conjSign;
				SquareUnitScalar(w1r, w1i, out T w2r, out T w2i);
				MulComplexScalar(w2r, w2i, w1r, w1i, out T w3r, out T w3i);

				T b0r = srcR[idx], b0i = srcI[idx];
				MulComplexScalar(srcR[idx + stride], srcI[idx + stride], w1r, w1i, out T b1r, out T b1i);
				MulComplexScalar(srcR[idx + s2], srcI[idx + s2], w2r, w2i, out T b2r, out T b2i);
				MulComplexScalar(srcR[idx + s3], srcI[idx + s3], w3r, w3i, out T b3r, out T b3i);
				StoreRadix4Scalar(dstR, dstI, outBase + k, m, sign, b0r, b0i, b1r, b1i, b2r, b2i, b3r, b3i);
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void StoreRadix4Scalar<T>(
		Span<T> dstR, Span<T> dstI, int o, int m, T sign,
		T b0r, T b0i, T b1r, T b1i, T b2r, T b2i, T b3r, T b3i)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		T t0r = b0r + b2r, t0i = b0i + b2i;
		T t1r = b0r - b2r, t1i = b0i - b2i;
		T t2r = b1r + b3r, t2i = b1i + b3i;
		T t3r = b1r - b3r, t3i = b1i - b3i;
		T rotR = -sign * t3i, rotI = sign * t3r;

		dstR[o] = t0r + t2r;
		dstI[o] = t0i + t2i;
		dstR[o + m] = t1r + rotR;
		dstI[o + m] = t1i + rotI;
		dstR[o + m * 2] = t0r - t2r;
		dstI[o + m * 2] = t0i - t2i;
		dstR[o + m * 3] = t1r - rotR;
		dstI[o + m * 3] = t1i - rotI;
	}

	private static void Radix3<T>(
		int n, int m, int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int stride = n / 3;
		int s2 = stride * 2;
		int m2 = m * 2;
		T sign = SignForDirection<T>(inverse);
		T conjSign = -sign;
		T c1 = T.CreateTruncating(FftMath.Cos2Pi3D);
		T s3 = sign * T.CreateTruncating(FftMath.Sin2Pi3D);
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);
		Vector<T> vC1 = new(c1);
		Vector<T> vS3 = new(s3);
		Vector<T> vNegS3 = new(-s3);

		for (int j = jStart; j < jEnd; j++)
		{
			int inBase = j * m;
			int outBase = j * (m * 3);
			int k = kStart;

			if (m >= vecW)
			{
				for (; k <= kEnd - vecW; k += vecW)
				{
					int idx = inBase + k;
					Vector<T> w1r = new(twR.Slice(k));
					Vector<T> w1i = new Vector<T>(twI.Slice(k)) * vConj;
					SquareUnitVec(w1r, w1i, out Vector<T> w2r, out Vector<T> w2i);

					Vector<T> b0r = new(srcR.Slice(idx));
					Vector<T> b0i = new(srcI.Slice(idx));
					MulComplexVec(new Vector<T>(srcR.Slice(idx + stride)), new Vector<T>(srcI.Slice(idx + stride)), w1r, w1i, out Vector<T> b1r, out Vector<T> b1i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s2)), new Vector<T>(srcI.Slice(idx + s2)), w2r, w2i, out Vector<T> b2r, out Vector<T> b2i);

					Vector<T> sumR = b1r + b2r, sumI = b1i + b2i;
					Vector<T> diffR = b1r - b2r, diffI = b1i - b2i;
					Vector<T> reR = FmaVec(vC1, sumR, b0r);
					Vector<T> reI = FmaVec(vC1, sumI, b0i);
					Vector<T> imR = vNegS3 * diffI, imI = vS3 * diffR;

					int o = outBase + k;
					(b0r + sumR).CopyTo(dstR.Slice(o));
					(b0i + sumI).CopyTo(dstI.Slice(o));
					(reR + imR).CopyTo(dstR.Slice(o + m));
					(reI + imI).CopyTo(dstI.Slice(o + m));
					(reR - imR).CopyTo(dstR.Slice(o + m2));
					(reI - imI).CopyTo(dstI.Slice(o + m2));
				}
			}

			for (; k < kEnd; k++)
			{
				int idx = inBase + k;
				T b0r = srcR[idx], b0i = srcI[idx];
				T b1r = srcR[idx + stride], b1i = srcI[idx + stride];
				T b2r = srcR[idx + s2], b2i = srcI[idx + s2];
				if (m > 1)
				{
					T w1r = twR[k], w1i = twI[k] * conjSign;
					SquareUnitScalar(w1r, w1i, out T w2r, out T w2i);
					MulComplexScalar(b1r, b1i, w1r, w1i, out b1r, out b1i);
					MulComplexScalar(b2r, b2i, w2r, w2i, out b2r, out b2i);
				}

				T sumR = b1r + b2r, sumI = b1i + b2i;
				T diffR = b1r - b2r, diffI = b1i - b2i;
				T reR = T.FusedMultiplyAdd(c1, sumR, b0r), reI = T.FusedMultiplyAdd(c1, sumI, b0i);
				T imR = -s3 * diffI, imI = s3 * diffR;

				int o = outBase + k;
				dstR[o] = b0r + sumR;
				dstI[o] = b0i + sumI;
				dstR[o + m] = reR + imR;
				dstI[o + m] = reI + imI;
				dstR[o + m2] = reR - imR;
				dstI[o + m2] = reI - imI;
			}
		}
	}

	private static void Radix5<T>(
		int n, int m, int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int stride = n / 5;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4;
		T sign = SignForDirection<T>(inverse);
		T conjSign = -sign;
		T c1 = T.CreateTruncating(FftMath.Cos2Pi5D);
		T c2 = T.CreateTruncating(FftMath.Cos4Pi5D);
		T sin1 = sign * T.CreateTruncating(FftMath.Sin2Pi5D);
		T sin2 = sign * T.CreateTruncating(FftMath.Sin4Pi5D);
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);
		Vector<T> vC1 = new(c1), vC2 = new(c2);
		Vector<T> vSin1 = new(sin1), vSin2 = new(sin2);

		for (int j = jStart; j < jEnd; j++)
		{
			int inBase = j * m;
			int outBase = j * (m * 5);
			int k = kStart;

			if (m >= vecW)
			{
				for (; k <= kEnd - vecW; k += vecW)
				{
					int idx = inBase + k;
					Vector<T> w1r = new(twR.Slice(k));
					Vector<T> w1i = new Vector<T>(twI.Slice(k)) * vConj;
					SquareUnitVec(w1r, w1i, out Vector<T> w2r, out Vector<T> w2i);
					MulComplexVec(w2r, w2i, w1r, w1i, out Vector<T> w3r, out Vector<T> w3i);
					SquareUnitVec(w2r, w2i, out Vector<T> w4r, out Vector<T> w4i);

					Vector<T> b0r = new(srcR.Slice(idx)), b0i = new(srcI.Slice(idx));
					MulComplexVec(new Vector<T>(srcR.Slice(idx + stride)), new Vector<T>(srcI.Slice(idx + stride)), w1r, w1i, out Vector<T> b1r, out Vector<T> b1i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s2)), new Vector<T>(srcI.Slice(idx + s2)), w2r, w2i, out Vector<T> b2r, out Vector<T> b2i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s3)), new Vector<T>(srcI.Slice(idx + s3)), w3r, w3i, out Vector<T> b3r, out Vector<T> b3i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s4)), new Vector<T>(srcI.Slice(idx + s4)), w4r, w4i, out Vector<T> b4r, out Vector<T> b4i);

					Vector<T> t1r = b1r + b4r, t1i = b1i + b4i;
					Vector<T> t2r = b2r + b3r, t2i = b2i + b3i;
					Vector<T> t3r = b1r - b4r, t3i = b1i - b4i;
					Vector<T> t4r = b2r - b3r, t4i = b2i - b3i;

					Vector<T> r1r = FmaVec(vC2, t2r, FmaVec(vC1, t1r, b0r));
					Vector<T> r1i = FmaVec(vC2, t2i, FmaVec(vC1, t1i, b0i));
					Vector<T> r2r = FmaVec(vC1, t2r, FmaVec(vC2, t1r, b0r));
					Vector<T> r2i = FmaVec(vC1, t2i, FmaVec(vC2, t1i, b0i));
					Vector<T> i1r = -FmaVec(vSin2, t4i, vSin1 * t3i);
					Vector<T> i1i = FmaVec(vSin2, t4r, vSin1 * t3r);
					Vector<T> i2r = -FmaVec(vSin2, t3i, -(vSin1 * t4i));
					Vector<T> i2i = FmaVec(vSin2, t3r, -(vSin1 * t4r));

					int o = outBase + k;
					(b0r + t1r + t2r).CopyTo(dstR.Slice(o)); (b0i + t1i + t2i).CopyTo(dstI.Slice(o));
					(r1r + i1r).CopyTo(dstR.Slice(o + m)); (r1i + i1i).CopyTo(dstI.Slice(o + m));
					(r1r - i1r).CopyTo(dstR.Slice(o + m4)); (r1i - i1i).CopyTo(dstI.Slice(o + m4));
					(r2r + i2r).CopyTo(dstR.Slice(o + m2)); (r2i + i2i).CopyTo(dstI.Slice(o + m2));
					(r2r - i2r).CopyTo(dstR.Slice(o + m3)); (r2i - i2i).CopyTo(dstI.Slice(o + m3));
				}
			}

			for (; k < kEnd; k++)
			{
				int idx = inBase + k;
				T b0r = srcR[idx], b0i = srcI[idx];
				T b1r = srcR[idx + stride], b1i = srcI[idx + stride];
				T b2r = srcR[idx + s2], b2i = srcI[idx + s2];
				T b3r = srcR[idx + s3], b3i = srcI[idx + s3];
				T b4r = srcR[idx + s4], b4i = srcI[idx + s4];
				if (m > 1)
				{
					T w1r = twR[k], w1i = twI[k] * conjSign;
					SquareUnitScalar(w1r, w1i, out T w2r, out T w2i);
					MulComplexScalar(w2r, w2i, w1r, w1i, out T w3r, out T w3i);
					SquareUnitScalar(w2r, w2i, out T w4r, out T w4i);
					MulComplexScalar(b1r, b1i, w1r, w1i, out b1r, out b1i);
					MulComplexScalar(b2r, b2i, w2r, w2i, out b2r, out b2i);
					MulComplexScalar(b3r, b3i, w3r, w3i, out b3r, out b3i);
					MulComplexScalar(b4r, b4i, w4r, w4i, out b4r, out b4i);
				}

				T t1r = b1r + b4r, t1i = b1i + b4i;
				T t2r = b2r + b3r, t2i = b2i + b3i;
				T t3r = b1r - b4r, t3i = b1i - b4i;
				T t4r = b2r - b3r, t4i = b2i - b3i;

				T r1r = b0r + c1 * t1r + c2 * t2r, r1i = b0i + c1 * t1i + c2 * t2i;
				T r2r = b0r + c2 * t1r + c1 * t2r, r2i = b0i + c2 * t1i + c1 * t2i;
				T i1r = -(sin1 * t3i + sin2 * t4i), i1i = sin1 * t3r + sin2 * t4r;
				T i2r = -(sin2 * t3i - sin1 * t4i), i2i = sin2 * t3r - sin1 * t4r;

				int o = outBase + k;
				dstR[o] = b0r + t1r + t2r; dstI[o] = b0i + t1i + t2i;
				dstR[o + m] = r1r + i1r; dstI[o + m] = r1i + i1i;
				dstR[o + m4] = r1r - i1r; dstI[o + m4] = r1i - i1i;
				dstR[o + m2] = r2r + i2r; dstI[o + m2] = r2i + i2i;
				dstR[o + m3] = r2r - i2r; dstI[o + m3] = r2i - i2i;
			}
		}
	}

	private static void Radix7<T>(
		int n, int m, int jStart, int jEnd, int kStart, int kEnd,
		ReadOnlySpan<T> srcR, ReadOnlySpan<T> srcI,
		Span<T> dstR, Span<T> dstI,
		ReadOnlySpan<T> twR, ReadOnlySpan<T> twI,
		bool inverse)
		where T : unmanaged, IFloatingPointIeee754<T>
	{
		int stride = n / 7;
		int s2 = stride * 2, s3 = stride * 3, s4 = stride * 4, s5 = stride * 5, s6 = stride * 6;
		int m2 = m * 2, m3 = m * 3, m4 = m * 4, m5 = m * 5, m6 = m * 6;
		T sign = SignForDirection<T>(inverse);
		T conjSign = -sign;
		T c1 = T.CreateTruncating(FftMath.Cos2Pi7D);
		T c2 = T.CreateTruncating(FftMath.Cos4Pi7D);
		T c3 = T.CreateTruncating(FftMath.Cos6Pi7D);
		T sin1 = sign * T.CreateTruncating(FftMath.Sin2Pi7D);
		T sin2 = sign * T.CreateTruncating(FftMath.Sin4Pi7D);
		T sin3 = sign * T.CreateTruncating(FftMath.Sin6Pi7D);
		int vecW = Vector<T>.Count;
		Vector<T> vConj = new(conjSign);
		Vector<T> vC1 = new(c1), vC2 = new(c2), vC3 = new(c3);
		Vector<T> vSin1 = new(sin1), vSin2 = new(sin2), vSin3 = new(sin3);

		for (int j = jStart; j < jEnd; j++)
		{
			int inBase = j * m;
			int outBase = j * (m * 7);
			int k = kStart;

			if (m >= vecW)
			{
				for (; k <= kEnd - vecW; k += vecW)
				{
					int idx = inBase + k;
					Vector<T> w1r = new(twR.Slice(k));
					Vector<T> w1i = new Vector<T>(twI.Slice(k)) * vConj;
					SquareUnitVec(w1r, w1i, out Vector<T> w2r, out Vector<T> w2i);
					MulComplexVec(w2r, w2i, w1r, w1i, out Vector<T> w3r, out Vector<T> w3i);
					SquareUnitVec(w2r, w2i, out Vector<T> w4r, out Vector<T> w4i);
					MulComplexVec(w4r, w4i, w1r, w1i, out Vector<T> w5r, out Vector<T> w5i);
					SquareUnitVec(w3r, w3i, out Vector<T> w6r, out Vector<T> w6i);

					Vector<T> b0r = new(srcR.Slice(idx)), b0i = new(srcI.Slice(idx));
					MulComplexVec(new Vector<T>(srcR.Slice(idx + stride)), new Vector<T>(srcI.Slice(idx + stride)), w1r, w1i, out Vector<T> b1r, out Vector<T> b1i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s2)), new Vector<T>(srcI.Slice(idx + s2)), w2r, w2i, out Vector<T> b2r, out Vector<T> b2i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s3)), new Vector<T>(srcI.Slice(idx + s3)), w3r, w3i, out Vector<T> b3r, out Vector<T> b3i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s4)), new Vector<T>(srcI.Slice(idx + s4)), w4r, w4i, out Vector<T> b4r, out Vector<T> b4i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s5)), new Vector<T>(srcI.Slice(idx + s5)), w5r, w5i, out Vector<T> b5r, out Vector<T> b5i);
					MulComplexVec(new Vector<T>(srcR.Slice(idx + s6)), new Vector<T>(srcI.Slice(idx + s6)), w6r, w6i, out Vector<T> b6r, out Vector<T> b6i);

					Vector<T> t1r = b1r + b6r, t1i = b1i + b6i;
					Vector<T> t2r = b2r + b5r, t2i = b2i + b5i;
					Vector<T> t3r = b3r + b4r, t3i = b3i + b4i;
					Vector<T> d1r = b1r - b6r, d1i = b1i - b6i;
					Vector<T> d2r = b2r - b5r, d2i = b2i - b5i;
					Vector<T> d3r = b3r - b4r, d3i = b3i - b4i;

					Vector<T> r1r = b0r + vC1 * t1r + vC2 * t2r + vC3 * t3r, r1i = b0i + vC1 * t1i + vC2 * t2i + vC3 * t3i;
					Vector<T> r2r = b0r + vC2 * t1r + vC3 * t2r + vC1 * t3r, r2i = b0i + vC2 * t1i + vC3 * t2i + vC1 * t3i;
					Vector<T> r3r = b0r + vC3 * t1r + vC1 * t2r + vC2 * t3r, r3i = b0i + vC3 * t1i + vC1 * t2i + vC2 * t3i;
					Vector<T> i1r = -(vSin1 * d1i + vSin2 * d2i + vSin3 * d3i), i1i = vSin1 * d1r + vSin2 * d2r + vSin3 * d3r;
					Vector<T> i2r = -(vSin2 * d1i - vSin3 * d2i - vSin1 * d3i), i2i = vSin2 * d1r - vSin3 * d2r - vSin1 * d3r;
					Vector<T> i3r = -(vSin3 * d1i - vSin1 * d2i + vSin2 * d3i), i3i = vSin3 * d1r - vSin1 * d2r + vSin2 * d3r;

					int o = outBase + k;
					(b0r + t1r + t2r + t3r).CopyTo(dstR.Slice(o)); (b0i + t1i + t2i + t3i).CopyTo(dstI.Slice(o));
					(r1r + i1r).CopyTo(dstR.Slice(o + m)); (r1i + i1i).CopyTo(dstI.Slice(o + m));
					(r1r - i1r).CopyTo(dstR.Slice(o + m6)); (r1i - i1i).CopyTo(dstI.Slice(o + m6));
					(r2r + i2r).CopyTo(dstR.Slice(o + m2)); (r2i + i2i).CopyTo(dstI.Slice(o + m2));
					(r2r - i2r).CopyTo(dstR.Slice(o + m5)); (r2i - i2i).CopyTo(dstI.Slice(o + m5));
					(r3r + i3r).CopyTo(dstR.Slice(o + m3)); (r3i + i3i).CopyTo(dstI.Slice(o + m3));
					(r3r - i3r).CopyTo(dstR.Slice(o + m4)); (r3i - i3i).CopyTo(dstI.Slice(o + m4));
				}
			}

			for (; k < kEnd; k++)
			{
				int idx = inBase + k;
				T b0r = srcR[idx], b0i = srcI[idx];
				T b1r = srcR[idx + stride], b1i = srcI[idx + stride];
				T b2r = srcR[idx + s2], b2i = srcI[idx + s2];
				T b3r = srcR[idx + s3], b3i = srcI[idx + s3];
				T b4r = srcR[idx + s4], b4i = srcI[idx + s4];
				T b5r = srcR[idx + s5], b5i = srcI[idx + s5];
				T b6r = srcR[idx + s6], b6i = srcI[idx + s6];
				if (m > 1)
				{
					T w1r = twR[k], w1i = twI[k] * conjSign;
					SquareUnitScalar(w1r, w1i, out T w2r, out T w2i);
					MulComplexScalar(w2r, w2i, w1r, w1i, out T w3r, out T w3i);
					SquareUnitScalar(w2r, w2i, out T w4r, out T w4i);
					MulComplexScalar(w4r, w4i, w1r, w1i, out T w5r, out T w5i);
					SquareUnitScalar(w3r, w3i, out T w6r, out T w6i);
					MulComplexScalar(b1r, b1i, w1r, w1i, out b1r, out b1i);
					MulComplexScalar(b2r, b2i, w2r, w2i, out b2r, out b2i);
					MulComplexScalar(b3r, b3i, w3r, w3i, out b3r, out b3i);
					MulComplexScalar(b4r, b4i, w4r, w4i, out b4r, out b4i);
					MulComplexScalar(b5r, b5i, w5r, w5i, out b5r, out b5i);
					MulComplexScalar(b6r, b6i, w6r, w6i, out b6r, out b6i);
				}

				T t1r = b1r + b6r, t1i = b1i + b6i;
				T t2r = b2r + b5r, t2i = b2i + b5i;
				T t3r = b3r + b4r, t3i = b3i + b4i;
				T d1r = b1r - b6r, d1i = b1i - b6i;
				T d2r = b2r - b5r, d2i = b2i - b5i;
				T d3r = b3r - b4r, d3i = b3i - b4i;

				T r1r = b0r + c1 * t1r + c2 * t2r + c3 * t3r, r1i = b0i + c1 * t1i + c2 * t2i + c3 * t3i;
				T r2r = b0r + c2 * t1r + c3 * t2r + c1 * t3r, r2i = b0i + c2 * t1i + c3 * t2i + c1 * t3i;
				T r3r = b0r + c3 * t1r + c1 * t2r + c2 * t3r, r3i = b0i + c3 * t1i + c1 * t2i + c2 * t3i;
				T i1r = -(sin1 * d1i + sin2 * d2i + sin3 * d3i), i1i = sin1 * d1r + sin2 * d2r + sin3 * d3r;
				T i2r = -(sin2 * d1i - sin3 * d2i - sin1 * d3i), i2i = sin2 * d1r - sin3 * d2r - sin1 * d3r;
				T i3r = -(sin3 * d1i - sin1 * d2i + sin2 * d3i), i3i = sin3 * d1r - sin1 * d2r + sin2 * d3r;

				int o = outBase + k;
				dstR[o] = b0r + t1r + t2r + t3r; dstI[o] = b0i + t1i + t2i + t3i;
				dstR[o + m] = r1r + i1r; dstI[o + m] = r1i + i1i;
				dstR[o + m6] = r1r - i1r; dstI[o + m6] = r1i - i1i;
				dstR[o + m2] = r2r + i2r; dstI[o + m2] = r2i + i2i;
				dstR[o + m5] = r2r - i2r; dstI[o + m5] = r2i - i2i;
				dstR[o + m3] = r3r + i3r; dstI[o + m3] = r3i + i3i;
				dstR[o + m4] = r3r - i3r; dstI[o + m4] = r3i - i3i;
			}
		}
	}
}
