using System;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

/// <summary>Real and imaginary single-precision spectrum. Replaced in 0.9.6 by .NET 11's built-in 32-bit Complex type.</summary>
[Obsolete("FftResult will be replaced in version 0.9.6 by C#'s (.NET 11) built-in 32-bit Complex type.")]
public sealed class FftResult
{
	public FftResult(Vector real, Vector imaginary)
	{
		ArgumentNullException.ThrowIfNull(real);
		ArgumentNullException.ThrowIfNull(imaginary);
		Guard.MatchingFftShape(real.Length, real.Columns, imaginary.Length, imaginary.Columns);
		Guard.MatchingGpu(real, imaginary);
		Guard.ArgumentIsPositive(real.Length, nameof(real));
		Guard.FftRectangular(real);

		Real = real;
		Imaginary = imaginary;
	}

	public Vector Real { get; }
	public Vector Imaginary { get; }
	public int Length => Real.Length;
	public int Columns => Real.Columns;
}
