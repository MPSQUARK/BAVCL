#pragma warning disable CS0618 // FftResult is obsolete for external callers; extension methods remain until 0.9.6.
namespace BAVCL.Modules.Fourier;

public static class FourierModule
{
	extension(Vector vector)
	{
		/// <summary>Forward FFT. <c>Columns &lt;= 1</c> is 1D; <c>Columns &gt; 1</c> is a separable 2D transform.</summary>
		public FftResult Fft() => FourierCore.Forward(vector);

		public FftResult FftX() => FourierGpuCore.ForwardX(vector);

		/// <summary>Forward FFT stored as <see cref="VectorComplex64"/>, so the spectrum can be multiplied and inverted in one type.</summary>
		public VectorComplex64 FftComplex() => vector.Fft().Complex();

		public VectorComplex64 FftComplexX() => vector.FftX().ComplexX();
	}

	extension(VectorInt vector)
	{
		public FftResult Fft() => FourierCore.Forward(vector);
		public FftResult FftX() => FourierGpuCore.ForwardX(vector);
		public VectorComplex64 FftComplex() => vector.Fft().Complex();
		public VectorComplex64 FftComplexX() => vector.FftX().ComplexX();
	}

	extension(FftResult result)
	{
		public Vector Ifft() => FourierCore.Inverse(result);
		public Vector IfftX() => FourierGpuCore.InverseX(result);

		public Vector Magnitude() => FourierCore.Magnitude(result);
		public Vector Phase() => FourierCore.Phase(result);

		public VectorComplex64 Complex() => FourierCore.Complex(result);
		public VectorComplex64 ComplexX() => FourierGpuCore.ComplexX(result);
		public void CopyTo(VectorComplex64 destination) => FourierCore.CopyTo(result, destination);
		public void CopyToX(VectorComplex64 destination) => FourierGpuCore.CopyToX(result, destination);
	}

	extension(VectorComplex64 vector)
	{
		public VectorComplex64 Fft() => FourierCore.Forward(vector);
		public void FftIP() => FourierCore.ForwardIP(vector);
		public VectorComplex64 FftX() => FourierGpuCore.ForwardX(vector);
		public void FftXIP() => FourierGpuCore.ForwardXIP(vector);

		public VectorComplex64 Ifft() => FourierCore.Inverse(vector);
		public void IfftIP() => FourierCore.InverseIP(vector);
		public VectorComplex64 IfftX() => FourierGpuCore.InverseX(vector);
		public void IfftXIP() => FourierGpuCore.InverseXIP(vector);

		/// <summary>Inverse FFT, keeping the real part as a single-precision <see cref="Vector"/>.</summary>
		public Vector IfftReal() => FourierCore.RealPart(vector.Ifft());

		public Vector IfftRealX() => FourierGpuCore.InverseRealX(vector);

		public FftResult Split() => FourierCore.Split(vector);
		public FftResult SplitX() => FourierGpuCore.SplitX(vector);
		public void CopyTo(FftResult destination) => FourierCore.CopyTo(vector, destination);
		public void CopyToX(FftResult destination) => FourierGpuCore.CopyToX(vector, destination);
	}
}
#pragma warning restore CS0618
