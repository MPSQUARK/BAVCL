using System;
using System.Buffers;
using BAVCL.Modules.Validation;

namespace BAVCL.Modules.Fourier;

/// <summary>Thin internal float32 1D plan facade (used by unit tests and benchmarks).</summary>
internal sealed class FftPlan
{
	private readonly FftEngine<float> _engine;

	private FftPlan(FftEngine<float> engine) => _engine = engine;

	public int Length => _engine.Length;
	public FftAlgorithm Algorithm => _engine.Algorithm;

	public static FftPlan Create(int length) => new(FftEngine<float>.Create(length));
	public static FftPlan GetOrCreate(int length) => new(FftEngine<float>.GetOrCreate(length));

	public void Transform(ReadOnlySpan<FftComplex> input, Span<FftComplex> output, bool inverse = false)
	{
		int n = Length;
		Guard.MatchingFftLength(input.Length, n);
		Guard.MatchingFftLength(output.Length, n);

		float[] reArr = ArrayPool<float>.Shared.Rent(n);
		float[] imArr = ArrayPool<float>.Shared.Rent(n);
		try
		{
			Span<float> re = reArr.AsSpan(0, n);
			Span<float> im = imArr.AsSpan(0, n);
			for (int i = 0; i < n; i++)
			{
				re[i] = input[i].Real;
				im[i] = input[i].Imaginary;
			}
			_engine.TransformSplit(re, im, re, im, inverse);
			for (int i = 0; i < n; i++)
				output[i] = new FftComplex(re[i], im[i]);
		}
		finally
		{
			ArrayPool<float>.Shared.Return(reArr, clearArray: false);
			ArrayPool<float>.Shared.Return(imArr, clearArray: false);
		}
	}
}
