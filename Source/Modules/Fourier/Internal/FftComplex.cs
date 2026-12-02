using System.Runtime.CompilerServices;

namespace BAVCL.Modules.Fourier;

internal readonly record struct FftComplex(float Real, float Imaginary)
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static FftComplex operator +(FftComplex a, FftComplex b) =>
		new(a.Real + b.Real, a.Imaginary + b.Imaginary);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static FftComplex operator -(FftComplex a, FftComplex b) =>
		new(a.Real - b.Real, a.Imaginary - b.Imaginary);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static FftComplex operator *(FftComplex a, FftComplex b) =>
		new(
			a.Real * b.Real - a.Imaginary * b.Imaginary,
			a.Real * b.Imaginary + a.Imaginary * b.Real);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static FftComplex operator *(FftComplex a, float s) =>
		new(a.Real * s, a.Imaginary * s);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public FftComplex Conjugate() => new(Real, -Imaginary);
}
