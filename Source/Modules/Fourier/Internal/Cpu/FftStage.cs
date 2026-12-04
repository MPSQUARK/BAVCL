using System.Numerics;

namespace BAVCL.Modules.Fourier;

internal readonly record struct FftStage<T>(int Radix, int Groups, T[] TwR, T[] TwI)
	where T : unmanaged, IFloatingPointIeee754<T>;
