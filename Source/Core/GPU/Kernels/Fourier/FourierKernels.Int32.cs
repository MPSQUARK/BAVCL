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

	public Action<AcceleratorStream, Index1D, ArrayView<float>, ArrayView<float>, ArrayView<int>>
		fftRealIntPackEven = (_, _, _, _, _) =>
			throw new KernelNotCompiledException(nameof(fftRealIntPackEven), KernelDomain.Fourier);

	internal void LoadFourierInt32Kernels()
	{
		fftRealIntToSplit = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<int>>(FftRealIntToSplit_Kern);
		fftRealIntPackEven = accelerator.LoadAutoGroupedKernel<
			Index1D, ArrayView<float>, ArrayView<float>, ArrayView<int>>(FftRealIntPackEven_Kern);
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

	/// <summary>Packs int32 real samples x[2k] + i*x[2k+1] into an N/2 float32 complex array [15].</summary>
	static void FftRealIntPackEven_Kern(
		Index1D index,
		ArrayView<float> dstReal,
		ArrayView<float> dstImag,
		ArrayView<int> src)
	{
		int baseIdx = index.X << 1;
		dstReal[index] = src[baseIdx];
		dstImag[index] = src[baseIdx + 1];
	}
}
