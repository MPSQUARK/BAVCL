using System;
using BAVCL.Core.Exceptions;
using ILGPU;
using ILGPU.Runtime;

namespace BAVCL;

public partial class GPU
{
	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<int>>
		fftRealIntToSplit = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftRealIntToSplit), KernelDomain.Fourier);

	internal void LoadFourierInt32Kernels()
	{
		fftRealIntToSplit = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<int>>(FftRealIntToSplit_Kern);
	}

	static void FftRealIntToSplit_Kern(
		Index1D index,
		ArrayView<float> dstReal,
		ArrayView<float> dstImag,
		ArrayView<int> src)
	{
		dstReal[index] = src[index];
		dstImag[index] = 0f;
	}
}
