using System;
using System.Buffers;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

/// <summary>Thin internal float32 2D plan facade (used by unit tests and benchmarks).</summary>
internal sealed class FftPlan2D
{
	public FftPlan2D(int rows, int columns)
	{
		FftMath.ValidateDimensions(rows, columns);
		Rows = rows;
		Columns = columns;
	}

	public int Rows { get; }
	public int Columns { get; }

	public void Transform(ReadOnlySpan<FftComplex> input, Span<FftComplex> output, bool inverse = false)
	{
		int total = checked(Rows * Columns);
		Guard.MatchingFftLength(input.Length, total);
		Guard.MatchingFftLength(output.Length, total);

		float[] reArr = ArrayPool<float>.Shared.Rent(total);
		float[] imArr = ArrayPool<float>.Shared.Rent(total);
		try
		{
			Span<float> re = reArr.AsSpan(0, total);
			Span<float> im = imArr.AsSpan(0, total);
			for (int i = 0; i < total; i++)
			{
				re[i] = input[i].Real;
				im[i] = input[i].Imaginary;
			}
			FftEngine<float>.Transform2DSplit(re, im, re, im, Rows, Columns, inverse);
			for (int i = 0; i < total; i++)
				output[i] = new FftComplex(re[i], im[i]);
		}
		finally
		{
			ArrayPool<float>.Shared.Return(reArr, clearArray: false);
			ArrayPool<float>.Shared.Return(imArr, clearArray: false);
		}
	}
}
