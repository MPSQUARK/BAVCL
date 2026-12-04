using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

/// <summary>
/// Shared FFT factorization, exact modular Bluestein chirp generation [13], Granlund–Montgomery fast division [17], and radix-{3,5,7} trig constants.
/// </summary>
internal static class FftMath
{
	public const int MaxCachedPlans = 256;
	public const int MaxCachedPlanLength = 1_048_576;
	private const int MaxTransformLength = int.MaxValue / 2;
	private const int MaxConvolutionLength = 1 << 30;
	private static readonly int[] SupportedRadices = [4, 2, 3, 5, 7];

	public const double Cos2Pi3D = -0.5;
	public const double Sin2Pi3D = 0.86602540378443864676372317075294;
	public const double Cos2Pi5D = 0.30901699437494742410229341718282;
	public const double Sin2Pi5D = 0.95105651629515357211643933337938;
	public const double Cos4Pi5D = -0.80901699437494742410229341718282;
	public const double Sin4Pi5D = 0.58778525229247312916870595463907;
	public const double Cos2Pi7D = 0.62348980185873353052500488400424;
	public const double Sin2Pi7D = 0.78183148246802980870844452667406;
	public const double Cos4Pi7D = -0.22252093395631440428890256449679;
	public const double Sin4Pi7D = 0.97492791218182360701813168299393;
	public const double Cos6Pi7D = -0.90096886790241912623610231950745;
	public const double Sin6Pi7D = 0.43388373911755812047576833284836;

	/// <summary>
	/// Factorizes <paramref name="length"/> into mixed radices {4, 2, 3, 5, 7}.
	/// Returns empty when <paramref name="length"/> &lt;= 1 or contains a prime factor &gt; 7 (Bluestein fallback).
	/// </summary>
	public static int[] Factorize(int length)
	{
		if (length <= 1)
			return [];

		List<int> factors = new(16);
		int remaining = length;

		foreach (int radix in SupportedRadices)
		{
			while (remaining % radix == 0)
			{
				factors.Add(radix);
				remaining /= radix;
			}
		}

		if (remaining != 1)
			return [];

		return [.. factors];
	}

	public static int NextPowerOfTwo(int value)
	{
		if (value > MaxConvolutionLength)
			throw new ArgumentOutOfRangeException(nameof(value), "FFT convolution length is too large.");
		if (value <= 1)
			return 1;
		return (int)BitOperations.RoundUpToPowerOf2((uint)value);
	}

	/// <summary>
	/// Evaluates e^(-i * pi * index^2 / length) using exact modular reduction mod (2 * length)
	/// to avoid phase precision loss for large transform lengths [13].
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Complex ExactChirpForward(int index, int length)
	{
		long squared = (long)index * index % (2L * length);
		(double sin, double cos) = Math.SinCos(Math.PI * squared / length);
		return new Complex(cos, -sin);
	}

	/// <summary>
	/// Precomputes Granlund-Montgomery invariant unsigned divisor constants on host (O(1))
	/// so GPU Stockham kernels evaluate <c>local / m</c> via one wide multiply and shift with zero integer division.
	/// Valid for <c>1 &lt;= divisor &lt; 2^31</c> and <c>0 &lt;= dividend &lt; 2^31</c>.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void ComputeFastDivisor(int divisor, out ulong magic, out int shift)
	{
		int log2 = BitOperations.Log2((uint)divisor);
		shift = 32 + log2;
		magic = ((1UL << shift) + (ulong)divisor - 1UL) / (ulong)divisor;
	}

	public static void ValidateLength(int length)
	{
		Guard.ArgumentIsPositive(length);
		Guard.ArgumentIsLessThan(length, MaxTransformLength + 1);
	}

	public static void ValidateDimensions(int rows, int columns)
	{
		Guard.ArgumentIsPositive(rows);
		Guard.ArgumentIsPositive(columns);
		if (rows > int.MaxValue / columns)
			throw new ArgumentOutOfRangeException(nameof(columns), "2D FFT size is too large.");
	}
}
