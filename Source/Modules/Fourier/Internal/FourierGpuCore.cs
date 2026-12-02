#pragma warning disable CS0618 // FftResult is obsolete for external callers; internal module maintains it until 0.9.6.
using System;
using System.Collections.Generic;
using System.Numerics;
using BAVCL.Core.Interfaces;
using BAVCL.Core.Memory;
using BAVCL.Modules.Validation;
using ILGPU;
using ILGPU.Runtime;

namespace BAVCL.Modules.Fourier;

/// <summary>
/// GPU FFT host orchestration and private ILGPU kernel leaves following BAVCL's host-dispatch contract:
/// cacheable containers are owned at the boundary, views stay local to this file, twiddles and Bluestein
/// chirps are computed on-device in parallel, and <see cref="GPU.Synchronize"/> is called only inside the
/// enclosing <see cref="GpuScope"/>.
/// </summary>
internal static class FourierGpuCore
{
	private const int MaxSharedPow2Length = 1024;

	private static bool IsSharedPow2(int n) =>
		n >= 2 && n <= MaxSharedPow2Length && BitOperations.IsPow2(n);

	private static int BluesteinConvLength(int n, int[] factors)
	{
		if (n <= 1 || factors.Length > 0)
			return 0;
		return FftMath.NextPowerOfTwo(checked(2 * n - 1));
	}

	private static int SharedPow2GroupSize(int n)
	{
		if (n <= 2)
			return 1;
		return Math.Min(n >> 2, 256);
	}

	private static SpecializedValue<int> InverseSpec(bool inverse)
	{
		if (inverse)
			return new SpecializedValue<int>(1);
		return new SpecializedValue<int>(0);
	}

	// ---- Public module entry points ----

	public static FftResult ForwardX(Vector input)
	{
		Guard.FftInput(input);
		Vector real = new(input.Length, input.Columns, Init.UnInit, input.Gpu);
		Vector imag = new(input.Length, input.Columns, Init.UnInit, input.Gpu);
		ExecuteFloat32RealForward(input.Gpu, input, null, real, imag);
		return new FftResult(real, imag);
	}

	public static FftResult ForwardX(VectorInt input)
	{
		Guard.FftInput(input);
		Vector real = new(input.Length, input.Columns, Init.UnInit, input.Gpu);
		Vector imag = new(input.Length, input.Columns, Init.UnInit, input.Gpu);
		ExecuteFloat32RealForward(input.Gpu, null, input, real, imag);
		return new FftResult(real, imag);
	}

	public static Vector InverseX(FftResult spectrum)
	{
		ArgumentNullException.ThrowIfNull(spectrum);
		Guard.FftInput(spectrum.Real);
		Guard.MatchingGpu(spectrum.Real, spectrum.Imaginary);

		GPU gpu = spectrum.Real.Gpu;
		Vector outputReal = new(spectrum.Length, spectrum.Columns, Init.UnInit, gpu);
		using BufferEntity<float> discardImag = BufferPools.For(gpu).Float.Rent(spectrum.Length);
		ExecuteFloat32SplitInverse(gpu, spectrum.Real, spectrum.Imaginary, outputReal, discardImag);
		return outputReal;
	}

	public static VectorComplex64 ForwardX(VectorComplex64 input) => TransformComplex64X(input, inverse: false);
	public static VectorComplex64 InverseX(VectorComplex64 input) => TransformComplex64X(input, inverse: true);
	public static void ForwardXIP(VectorComplex64 input) => TransformComplex64XIP(input, inverse: false);
	public static void InverseXIP(VectorComplex64 input) => TransformComplex64XIP(input, inverse: true);

	public static Vector InverseRealX(VectorComplex64 input)
	{
		Guard.FftInput(input);
		GPU gpu = input.Gpu;
		VectorComplex64 inverted = TransformComplex64X(input, inverse: true);
		Vector real = new(input.Length, input.Columns, Init.UnInit, gpu);
		using (GpuScope.Begin(real, inverted))
		{
			gpu.fftComplex64ToRealFloat(gpu.DefaultStream, input.Length, real.GetBuffer().View, inverted.GetBuffer().View);
			gpu.Synchronize();
		}
		return real;
	}

	public static VectorComplex64 ComplexX(FftResult source)
	{
		ArgumentNullException.ThrowIfNull(source);
		VectorComplex64 destination = new(source.Length, source.Columns, Init.UnInit, source.Real.Gpu);
		CopyToX(source, destination);
		return destination;
	}

	public static void CopyToX(FftResult source, VectorComplex64 destination)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(destination);
		Guard.MatchingFftShape(source.Length, source.Columns, destination.Length, destination.Columns);
		Guard.MatchingGpu(source.Real.Gpu, destination.Gpu);

		GPU gpu = destination.Gpu;
		using (GpuScope.Begin([destination], [source.Real, source.Imaginary]))
		{
			gpu.fftSplitFloatToComplex64(
				gpu.DefaultStream, destination.Length,
				destination.GetBuffer().View, source.Real.GetBuffer().View, source.Imaginary.GetBuffer().View);
			gpu.Synchronize();
		}
	}

	public static FftResult SplitX(VectorComplex64 source)
	{
		Guard.FftInput(source);
		FftResult destination = new(
			new Vector(source.Length, source.Columns, Init.UnInit, source.Gpu),
			new Vector(source.Length, source.Columns, Init.UnInit, source.Gpu));
		CopyToX(source, destination);
		return destination;
	}

	public static void CopyToX(VectorComplex64 source, FftResult destination)
	{
		Guard.FftInput(source);
		ArgumentNullException.ThrowIfNull(destination);
		Guard.MatchingFftShape(source.Length, source.Columns, destination.Length, destination.Columns);
		Guard.MatchingGpu(source.Gpu, destination.Real.Gpu);

		GPU gpu = source.Gpu;
		using (GpuScope.Begin([destination.Real, destination.Imaginary], [source]))
		{
			gpu.fftComplex64ToSplitFloat(
				gpu.DefaultStream, source.Length,
				destination.Real.GetBuffer().View, destination.Imaginary.GetBuffer().View, source.GetBuffer().View);
			gpu.Synchronize();
		}
	}

	// ---- Complex64 orchestration ----

	private static VectorComplex64 TransformComplex64X(VectorComplex64 input, bool inverse)
	{
		Guard.FftInput(input);
		VectorComplex64 output = new(input.Length, input.Columns, Init.UnInit, input.Gpu);
		if (input.Is2D())
			ExecuteComplex642D(input.Gpu, input, output, input.RowCount(), input.Columns, inverse, inPlace: false);
		else
			ExecuteComplex641D(input.Gpu, input, output, input.Length, inverse, inPlace: false);
		return output;
	}

	private static void TransformComplex64XIP(VectorComplex64 input, bool inverse)
	{
		Guard.FftInput(input);
		if (input.Is2D())
			ExecuteComplex642D(input.Gpu, input, input, input.RowCount(), input.Columns, inverse, inPlace: true);
		else
			ExecuteComplex641D(input.Gpu, input, input, input.Length, inverse, inPlace: true);
	}

	private static void ExecuteComplex641D(
		GPU gpu, VectorComplex64 src, VectorComplex64 dst, int n, bool inverse, bool inPlace)
	{
		if (n == 1)
		{
			CopySingleElement64(gpu, src, dst, inPlace);
			return;
		}

		int[] factors = FftMath.Factorize(n);
		int convLen = BluesteinConvLength(n, factors);
		bool needsScratch = !IsSharedPow2(n) && convLen == 0;
		ElementBufferPool<Complex> pool = BufferPools.For(gpu).Complex;

		using BufferEntity<Complex>? scratch = RentIf(pool, needsScratch, n);
		using BufferEntity<Complex>? kernel = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<Complex>? workA = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<Complex>? workB = RentIf(pool, convLen > 0, convLen);

		ICacheable[] modified = CollectPins(dst, scratch?.PinTarget, kernel?.PinTarget, workA?.PinTarget, workB?.PinTarget);
		ICacheable[] readOnly = inPlace ? [] : [src];

		using (GpuScope.Begin(modified, readOnly))
		{
			LaunchAxis64(
				gpu, dst.GetBuffer().View, src.GetBuffer().View,
				ViewOrDefault(scratch), ViewOrDefault(kernel),
				ViewOrDefault(workA), ViewOrDefault(workB),
				n, batchCount: 1, factors, convLen, inverse, inPlace);
			gpu.Synchronize();
		}
	}

	private static void ExecuteComplex642D(
		GPU gpu, VectorComplex64 src, VectorComplex64 dst, int rows, int cols, bool inverse, bool inPlace)
	{
		int total = checked(rows * cols);
		ElementBufferPool<Complex> pool = BufferPools.For(gpu).Complex;

		int[] rowFactors = FftMath.Factorize(cols);
		int[] colFactors = FftMath.Factorize(rows);
		int rowConv = BluesteinConvLength(cols, rowFactors);
		int colConv = BluesteinConvLength(rows, colFactors);
		int maxKernel = Math.Max(rowConv, colConv);
		int maxBatchConv = Math.Max(checked(rows * rowConv), checked(cols * colConv));

		using BufferEntity<Complex> bufA = pool.Rent(total);
		using BufferEntity<Complex> bufB = pool.Rent(total);
		using BufferEntity<Complex> stageScratch = pool.Rent(total);
		using BufferEntity<Complex>? kernel = RentIf(pool, maxKernel > 0, maxKernel);
		using BufferEntity<Complex>? workA = RentIf(pool, maxBatchConv > 0, maxBatchConv);
		using BufferEntity<Complex>? workB = RentIf(pool, maxBatchConv > 0, maxBatchConv);

		ICacheable[] modified = CollectPins(
			dst, bufA.PinTarget, bufB.PinTarget, stageScratch.PinTarget,
			kernel?.PinTarget, workA?.PinTarget, workB?.PinTarget);
		ICacheable[] readOnly = inPlace ? [] : [src];

		using (GpuScope.Begin(modified, readOnly))
		{
			LaunchAxis64(
				gpu, bufA.View, src.GetBuffer().View, stageScratch.View,
				ViewOrDefault(kernel), ViewOrDefault(workA), ViewOrDefault(workB),
				cols, rows, rowFactors, rowConv, inverse, inPlace: false);

			LaunchTranspose64(gpu, bufB.View, bufA.View, rows, cols);

			LaunchAxis64(
				gpu, bufA.View, bufB.View, stageScratch.View,
				ViewOrDefault(kernel), ViewOrDefault(workA), ViewOrDefault(workB),
				rows, cols, colFactors, colConv, inverse, inPlace: false);

			LaunchTranspose64(gpu, dst.GetBuffer().View, bufA.View, cols, rows);
			gpu.Synchronize();
		}
	}

	private static void CopySingleElement64(GPU gpu, VectorComplex64 src, VectorComplex64 dst, bool inPlace)
	{
		if (inPlace)
			return;
		using (GpuScope.Begin(dst, src))
		{
			dst.GetBuffer().View.SubView(0, 1).CopyFrom(src.GetBuffer().View.SubView(0, 1));
			gpu.Synchronize();
		}
	}

	// ---- Float32 / Int32 orchestration ----

	private static void ExecuteFloat32RealForward(
		GPU gpu, Vector? floatInput, VectorInt? intInput, Vector dstReal, Vector dstImag)
	{
		int total = dstReal.Length;
		ElementBufferPool<float> pool = BufferPools.For(gpu).Float;
		using BufferEntity<float> srcR = pool.Rent(total);
		using BufferEntity<float> srcI = pool.Rent(total);

		ICacheable realSrc = floatInput is not null ? floatInput : intInput!;
		if (dstReal.Is2D())
			ExecuteFloat322DCore(gpu, realSrc, floatInput, intInput, null, null, srcR, srcI, dstReal, dstImag, null, dstReal.RowCount(), dstReal.Columns, inverse: false);
		else
			ExecuteFloat321DCore(gpu, realSrc, floatInput, intInput, null, null, srcR, srcI, dstReal, dstImag, null, total, inverse: false);
	}

	private static void ExecuteFloat32SplitInverse(
		GPU gpu, Vector srcReal, Vector srcImag, Vector dstReal, BufferEntity<float> discardImag)
	{
		if (srcReal.Is2D())
			ExecuteFloat322DCore(gpu, null, null, null, srcReal, srcImag, null, null, dstReal, null, discardImag, srcReal.RowCount(), srcReal.Columns, inverse: true);
		else
			ExecuteFloat321DCore(gpu, null, null, null, srcReal, srcImag, null, null, dstReal, null, discardImag, srcReal.Length, inverse: true);
	}

	private static void ExecuteFloat321DCore(
		GPU gpu, ICacheable? realSrcPin, Vector? floatInput, VectorInt? intInput,
		Vector? splitSrcR, Vector? splitSrcI,
		BufferEntity<float>? convertedR, BufferEntity<float>? convertedI,
		Vector dstReal, Vector? dstImagVec, BufferEntity<float>? dstImagBuf,
		int n, bool inverse)
	{
		ElementBufferPool<float> pool = BufferPools.For(gpu).Float;
		int[] factors = FftMath.Factorize(n);
		int convLen = BluesteinConvLength(n, factors);
		bool needsScratch = n > 1 && !IsSharedPow2(n) && convLen == 0;

		using BufferEntity<float>? scratchR = RentIf(pool, needsScratch, n);
		using BufferEntity<float>? scratchI = RentIf(pool, needsScratch, n);
		using BufferEntity<float>? kernelR = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<float>? kernelI = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<float>? workAR = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<float>? workAI = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<float>? workBR = RentIf(pool, convLen > 0, convLen);
		using BufferEntity<float>? workBI = RentIf(pool, convLen > 0, convLen);

		ICacheable dstImagPin = dstImagVec is not null ? dstImagVec : dstImagBuf!.PinTarget;
		ICacheable[] modified = CollectPins(
			dstReal, dstImagPin, convertedR?.PinTarget, convertedI?.PinTarget,
			scratchR?.PinTarget, scratchI?.PinTarget, kernelR?.PinTarget, kernelI?.PinTarget,
			workAR?.PinTarget, workAI?.PinTarget, workBR?.PinTarget, workBI?.PinTarget);
		ICacheable[] readOnly = CollectPins(realSrcPin, splitSrcR, splitSrcI);

		using (GpuScope.Begin(modified, readOnly))
		{
			PrepareFloat32Input(gpu, n, floatInput, intInput, splitSrcR, splitSrcI, convertedR, convertedI, out ArrayView<float> inR, out ArrayView<float> inI);
			ArrayView<float> outI = dstImagVec is not null ? dstImagVec.GetBuffer().View : dstImagBuf!.View;

			LaunchAxis32(
				gpu, dstReal.GetBuffer().View, outI, inR, inI,
				ViewOrDefault(scratchR), ViewOrDefault(scratchI),
				ViewOrDefault(kernelR), ViewOrDefault(kernelI),
				ViewOrDefault(workAR), ViewOrDefault(workAI),
				ViewOrDefault(workBR), ViewOrDefault(workBI),
				n, batchCount: 1, factors, convLen, inverse, inPlace: false);
			gpu.Synchronize();
		}
	}

	private static void ExecuteFloat322DCore(
		GPU gpu, ICacheable? realSrcPin, Vector? floatInput, VectorInt? intInput,
		Vector? splitSrcR, Vector? splitSrcI,
		BufferEntity<float>? convertedR, BufferEntity<float>? convertedI,
		Vector dstReal, Vector? dstImagVec, BufferEntity<float>? dstImagBuf,
		int rows, int cols, bool inverse)
	{
		int total = checked(rows * cols);
		ElementBufferPool<float> pool = BufferPools.For(gpu).Float;

		int[] rowFactors = FftMath.Factorize(cols);
		int[] colFactors = FftMath.Factorize(rows);
		int rowConv = BluesteinConvLength(cols, rowFactors);
		int colConv = BluesteinConvLength(rows, colFactors);
		int maxKernel = Math.Max(rowConv, colConv);
		int maxBatchConv = Math.Max(checked(rows * rowConv), checked(cols * colConv));

		using BufferEntity<float> bufAR = pool.Rent(total);
		using BufferEntity<float> bufAI = pool.Rent(total);
		using BufferEntity<float> bufBR = pool.Rent(total);
		using BufferEntity<float> bufBI = pool.Rent(total);
		using BufferEntity<float> scratchR = pool.Rent(total);
		using BufferEntity<float> scratchI = pool.Rent(total);
		using BufferEntity<float>? kernelR = RentIf(pool, maxKernel > 0, maxKernel);
		using BufferEntity<float>? kernelI = RentIf(pool, maxKernel > 0, maxKernel);
		using BufferEntity<float>? workAR = RentIf(pool, maxBatchConv > 0, maxBatchConv);
		using BufferEntity<float>? workAI = RentIf(pool, maxBatchConv > 0, maxBatchConv);
		using BufferEntity<float>? workBR = RentIf(pool, maxBatchConv > 0, maxBatchConv);
		using BufferEntity<float>? workBI = RentIf(pool, maxBatchConv > 0, maxBatchConv);

		ICacheable dstImagPin = dstImagVec is not null ? dstImagVec : dstImagBuf!.PinTarget;
		ICacheable[] modified = CollectPins(
			dstReal, dstImagPin, convertedR?.PinTarget, convertedI?.PinTarget,
			bufAR.PinTarget, bufAI.PinTarget, bufBR.PinTarget, bufBI.PinTarget,
			scratchR.PinTarget, scratchI.PinTarget, kernelR?.PinTarget, kernelI?.PinTarget,
			workAR?.PinTarget, workAI?.PinTarget, workBR?.PinTarget, workBI?.PinTarget);
		ICacheable[] readOnly = CollectPins(realSrcPin, splitSrcR, splitSrcI);

		using (GpuScope.Begin(modified, readOnly))
		{
			PrepareFloat32Input(gpu, total, floatInput, intInput, splitSrcR, splitSrcI, convertedR, convertedI, out ArrayView<float> inR, out ArrayView<float> inI);

			LaunchAxis32(
				gpu, bufAR.View, bufAI.View, inR, inI, scratchR.View, scratchI.View,
				ViewOrDefault(kernelR), ViewOrDefault(kernelI),
				ViewOrDefault(workAR), ViewOrDefault(workAI), ViewOrDefault(workBR), ViewOrDefault(workBI),
				cols, rows, rowFactors, rowConv, inverse, inPlace: false);

			LaunchTranspose32(gpu, bufBR.View, bufBI.View, bufAR.View, bufAI.View, rows, cols);

			LaunchAxis32(
				gpu, bufAR.View, bufAI.View, bufBR.View, bufBI.View, scratchR.View, scratchI.View,
				ViewOrDefault(kernelR), ViewOrDefault(kernelI),
				ViewOrDefault(workAR), ViewOrDefault(workAI), ViewOrDefault(workBR), ViewOrDefault(workBI),
				rows, cols, colFactors, colConv, inverse, inPlace: false);

			ArrayView<float> outI = dstImagVec is not null ? dstImagVec.GetBuffer().View : dstImagBuf!.View;
			LaunchTranspose32(gpu, dstReal.GetBuffer().View, outI, bufAR.View, bufAI.View, cols, rows);
			gpu.Synchronize();
		}
	}

	private static void PrepareFloat32Input(
		GPU gpu, int total,
		Vector? floatInput, VectorInt? intInput,
		Vector? splitSrcR, Vector? splitSrcI,
		BufferEntity<float>? convertedR, BufferEntity<float>? convertedI,
		out ArrayView<float> inR, out ArrayView<float> inI)
	{
		if (intInput is not null)
		{
			gpu.fftRealIntToSplit(gpu.DefaultStream, total, convertedR!.View, convertedI!.View, intInput.GetBuffer().View);
			inR = convertedR.View;
			inI = convertedI.View;
			return;
		}

		if (floatInput is not null)
		{
			gpu.fftRealFloatToSplit(gpu.DefaultStream, total, convertedR!.View, convertedI!.View, floatInput.GetBuffer().View);
			inR = convertedR.View;
			inI = convertedI.View;
			return;
		}

		inR = splitSrcR!.GetBuffer().View;
		inI = splitSrcI!.GetBuffer().View;
	}

	// ---- Private ILGPU kernel leaves (never call Synchronize) ----

	private static void LaunchAxis64(
		GPU gpu, ArrayView<Complex> dst, ArrayView<Complex> src, ArrayView<Complex> scratch,
		ArrayView<Complex> kernel, ArrayView<Complex> workA, ArrayView<Complex> workB,
		int n, int batchCount, int[] factors, int convLen, bool inverse, bool inPlace)
	{
		if (n == 1)
		{
			if (!inPlace)
				dst.SubView(0, batchCount).CopyFrom(src.SubView(0, batchCount));
			return;
		}

		SpecializedValue<int> invSpec = InverseSpec(inverse);

		if (IsSharedPow2(n))
		{
			int log2N = BitOperations.Log2((uint)n);
			var config = new KernelConfig(batchCount, SharedPow2GroupSize(n), SharedMemoryConfig.RequestDynamic<Complex>(n));
			gpu.fftComplex64SharedPow2(gpu.DefaultStream, config, dst, src, n, log2N, invSpec);
			return;
		}

		if (factors.Length > 0)
		{
			LaunchStockham64(gpu, dst, src, scratch, n, batchCount, factors, inverse, inPlace);
			return;
		}

		// Bluestein chirp-Z computed on-device [17].
		int[] convFactors = FftMath.Factorize(convLen);
		gpu.fftComplex64BluesteinInitKernel(gpu.DefaultStream, convLen, kernel, n, convLen, invSpec);
		LaunchAxis64(gpu, kernel, kernel, workB, default, default, default, convLen, batchCount: 1, convFactors, 0, inverse: false, inPlace: true);

		gpu.fftComplex64BluesteinChirpPad(gpu.DefaultStream, new Index2D(n, batchCount), workA, src, n, convLen, invSpec);
		gpu.fftComplex64BluesteinZeroTail(gpu.DefaultStream, new Index2D(convLen - n, batchCount), workA, n, convLen);

		LaunchAxis64(gpu, workA, workA, workB, default, default, default, convLen, batchCount, convFactors, 0, inverse: false, inPlace: true);
		gpu.fftComplex64BluesteinMulIP(gpu.DefaultStream, new Index2D(convLen, batchCount), workA, kernel, convLen);
		LaunchAxis64(gpu, workA, workA, workB, default, default, default, convLen, batchCount, convFactors, 0, inverse: true, inPlace: true);

		gpu.fftComplex64BluesteinUnpad(gpu.DefaultStream, new Index2D(n, batchCount), dst, workA, n, convLen, invSpec);
	}

	private static void LaunchStockham64(
		GPU gpu, ArrayView<Complex> dst, ArrayView<Complex> src, ArrayView<Complex> scratch,
		int n, int batchCount, int[] factors, bool inverse, bool inPlace)
	{
		int total = checked(n * batchCount);
		int stages = factors.Length;
		bool oddStages = (stages & 1) == 1;
		SpecializedValue<int> invSpec = InverseSpec(inverse);

		SelectInitialPingPong(src, dst, scratch, total, oddStages, inPlace, out ArrayView<Complex> curSrc, out ArrayView<Complex> curDst);

		int m = 1;
		for (int s = 0; s < stages; s++)
		{
			int r = factors[s];
			Index2D launch = new(n / r, batchCount);

			switch (r)
			{
				case 4: gpu.fftComplex64Radix4(gpu.DefaultStream, launch, curDst, curSrc, n, m, invSpec); break;
				case 2: gpu.fftComplex64Radix2(gpu.DefaultStream, launch, curDst, curSrc, n, m, invSpec); break;
				case 3: gpu.fftComplex64Radix3(gpu.DefaultStream, launch, curDst, curSrc, n, m, invSpec); break;
				case 5: gpu.fftComplex64Radix5(gpu.DefaultStream, launch, curDst, curSrc, n, m, invSpec); break;
				case 7: gpu.fftComplex64Radix7(gpu.DefaultStream, launch, curDst, curSrc, n, m, invSpec); break;
			}

			m *= r;
			AdvancePingPong(ref curSrc, ref curDst, dst, scratch, s == 0 && !inPlace, oddStages);
		}

		if (inverse)
			gpu.fftComplex64ScaleIP(gpu.DefaultStream, total, dst, 1.0 / n);
	}

	private static void LaunchAxis32(
		GPU gpu,
		ArrayView<float> dstR, ArrayView<float> dstI, ArrayView<float> srcR, ArrayView<float> srcI,
		ArrayView<float> scratchR, ArrayView<float> scratchI,
		ArrayView<float> kernelR, ArrayView<float> kernelI,
		ArrayView<float> workAR, ArrayView<float> workAI,
		ArrayView<float> workBR, ArrayView<float> workBI,
		int n, int batchCount, int[] factors, int convLen, bool inverse, bool inPlace)
	{
		if (n == 1)
		{
			if (!inPlace)
			{
				dstR.SubView(0, batchCount).CopyFrom(srcR.SubView(0, batchCount));
				dstI.SubView(0, batchCount).CopyFrom(srcI.SubView(0, batchCount));
			}
			return;
		}

		SpecializedValue<int> invSpec = InverseSpec(inverse);

		if (IsSharedPow2(n))
		{
			int log2N = BitOperations.Log2((uint)n);
			var config = new KernelConfig(batchCount, SharedPow2GroupSize(n), SharedMemoryConfig.RequestDynamic<float>(n * 2));
			gpu.fftFloat32SharedPow2(gpu.DefaultStream, config, dstR, dstI, srcR, srcI, n, log2N, invSpec);
			return;
		}

		if (factors.Length > 0)
		{
			LaunchStockham32(gpu, dstR, dstI, srcR, srcI, scratchR, scratchI, n, batchCount, factors, inverse, inPlace);
			return;
		}

		// Bluestein chirp-Z computed on-device [17].
		int[] convFactors = FftMath.Factorize(convLen);
		gpu.fftFloat32BluesteinInitKernel(gpu.DefaultStream, convLen, kernelR, kernelI, n, convLen, invSpec);
		LaunchAxis32(gpu, kernelR, kernelI, kernelR, kernelI, workBR, workBI, default, default, default, default, default, default, convLen, batchCount: 1, convFactors, 0, inverse: false, inPlace: true);

		gpu.fftFloat32BluesteinChirpPad(gpu.DefaultStream, new Index2D(n, batchCount), workAR, workAI, srcR, srcI, n, convLen, invSpec);
		gpu.fftFloat32BluesteinZeroTail(gpu.DefaultStream, new Index2D(convLen - n, batchCount), workAR, workAI, n, convLen);

		LaunchAxis32(gpu, workAR, workAI, workAR, workAI, workBR, workBI, default, default, default, default, default, default, convLen, batchCount, convFactors, 0, inverse: false, inPlace: true);
		gpu.fftFloat32BluesteinMulIP(gpu.DefaultStream, new Index2D(convLen, batchCount), workAR, workAI, kernelR, kernelI, convLen);
		LaunchAxis32(gpu, workAR, workAI, workAR, workAI, workBR, workBI, default, default, default, default, default, default, convLen, batchCount, convFactors, 0, inverse: true, inPlace: true);

		gpu.fftFloat32BluesteinUnpad(gpu.DefaultStream, new Index2D(n, batchCount), dstR, dstI, workAR, workAI, n, convLen, invSpec);
	}

	private static void LaunchStockham32(
		GPU gpu,
		ArrayView<float> dstR, ArrayView<float> dstI, ArrayView<float> srcR, ArrayView<float> srcI,
		ArrayView<float> scratchR, ArrayView<float> scratchI,
		int n, int batchCount, int[] factors, bool inverse, bool inPlace)
	{
		int total = checked(n * batchCount);
		int stages = factors.Length;
		bool oddStages = (stages & 1) == 1;
		SpecializedValue<int> invSpec = InverseSpec(inverse);

		SelectInitialPingPong(srcR, dstR, scratchR, total, oddStages, inPlace, out ArrayView<float> curSrcR, out ArrayView<float> curDstR);
		SelectInitialPingPong(srcI, dstI, scratchI, total, oddStages, inPlace, out ArrayView<float> curSrcI, out ArrayView<float> curDstI);

		int m = 1;
		for (int s = 0; s < stages; s++)
		{
			int r = factors[s];
			Index2D launch = new(n / r, batchCount);

			switch (r)
			{
				case 4: gpu.fftFloat32Radix4(gpu.DefaultStream, launch, curDstR, curDstI, curSrcR, curSrcI, n, m, invSpec); break;
				case 2: gpu.fftFloat32Radix2(gpu.DefaultStream, launch, curDstR, curDstI, curSrcR, curSrcI, n, m, invSpec); break;
				case 3: gpu.fftFloat32Radix3(gpu.DefaultStream, launch, curDstR, curDstI, curSrcR, curSrcI, n, m, invSpec); break;
				case 5: gpu.fftFloat32Radix5(gpu.DefaultStream, launch, curDstR, curDstI, curSrcR, curSrcI, n, m, invSpec); break;
				case 7: gpu.fftFloat32Radix7(gpu.DefaultStream, launch, curDstR, curDstI, curSrcR, curSrcI, n, m, invSpec); break;
			}

			m *= r;
			bool firstOutOfPlace = s == 0 && !inPlace;
			AdvancePingPong(ref curSrcR, ref curDstR, dstR, scratchR, firstOutOfPlace, oddStages);
			AdvancePingPong(ref curSrcI, ref curDstI, dstI, scratchI, firstOutOfPlace, oddStages);
		}

		if (inverse)
			gpu.fftFloat32ScaleIP(gpu.DefaultStream, total, dstR, dstI, 1f / n);
	}

	private static void SelectInitialPingPong<T>(
		ArrayView<T> src, ArrayView<T> dst, ArrayView<T> scratch,
		int total, bool oddStages, bool inPlace,
		out ArrayView<T> curSrc, out ArrayView<T> curDst) where T : unmanaged
	{
		if (inPlace)
		{
			if (oddStages)
			{
				scratch.SubView(0, total).CopyFrom(src.SubView(0, total));
				curSrc = scratch;
				curDst = dst;
				return;
			}
			curSrc = dst;
			curDst = scratch;
			return;
		}

		curSrc = src;
		curDst = oddStages ? dst : scratch;
	}

	private static void AdvancePingPong<T>(
		ref ArrayView<T> curSrc, ref ArrayView<T> curDst,
		ArrayView<T> dst, ArrayView<T> scratch,
		bool firstOutOfPlace, bool oddStages) where T : unmanaged
	{
		if (firstOutOfPlace)
		{
			curSrc = curDst;
			curDst = oddStages ? scratch : dst;
			return;
		}

		(curSrc, curDst) = (curDst, curSrc);
	}

	private static void LaunchTranspose64(GPU gpu, ArrayView<Complex> dst, ArrayView<Complex> src, int rows, int cols)
	{
		KernelConfig config = TransposeConfig(rows, cols, out bool aligned);
		if (aligned)
			gpu.fftComplex64TransposeAligned(gpu.DefaultStream, config, dst, src, rows, cols);
		else
			gpu.fftComplex64Transpose(gpu.DefaultStream, config, dst, src, rows, cols);
	}

	private static void LaunchTranspose32(
		GPU gpu,
		ArrayView<float> dstR, ArrayView<float> dstI,
		ArrayView<float> srcR, ArrayView<float> srcI,
		int rows, int cols)
	{
		KernelConfig config = TransposeConfig(rows, cols, out bool aligned);
		if (aligned)
			gpu.fftFloat32TransposeAligned(gpu.DefaultStream, config, dstR, dstI, srcR, srcI, rows, cols);
		else
			gpu.fftFloat32Transpose(gpu.DefaultStream, config, dstR, dstI, srcR, srcI, rows, cols);
	}

	private static KernelConfig TransposeConfig(int rows, int cols, out bool aligned)
	{
		int gridX = (cols + GPU.FftTransposeTile - 1) / GPU.FftTransposeTile;
		int gridY = (rows + GPU.FftTransposeTile - 1) / GPU.FftTransposeTile;
		aligned = (rows & (GPU.FftTransposeTile - 1)) == 0 && (cols & (GPU.FftTransposeTile - 1)) == 0;
		return new KernelConfig(new Index2D(gridX, gridY), new Index2D(GPU.FftTransposeTile, GPU.FftTransposeTile));
	}

	private static BufferEntity<T>? RentIf<T>(ElementBufferPool<T> pool, bool needed, int length) where T : unmanaged
	{
		if (!needed)
			return null;
		return pool.Rent(length);
	}

	private static ArrayView<T> ViewOrDefault<T>(BufferEntity<T>? buffer) where T : unmanaged
	{
		if (buffer is null)
			return default;
		return buffer.View;
	}

	private static ICacheable[] CollectPins(params ICacheable?[] candidates)
	{
		List<ICacheable> list = new(candidates.Length);
		for (int i = 0; i < candidates.Length; i++)
		{
			if (candidates[i] is { } item)
				list.Add(item);
		}
		return [.. list];
	}
}
#pragma warning restore CS0618
