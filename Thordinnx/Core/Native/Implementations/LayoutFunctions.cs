using Thordinnx.Core.Native.Implementations.Interop;
using Thordinnx.Core.Native.Interfaces;

namespace Thordinnx.Core.Native.Implementations;

internal sealed class LayoutFunctions : ILayoutFunctions
{
    public string DescribeActiveLayers() => LayoutQuery.DescribeActiveLayers();

    public string DescribeLiveEffects() => LayoutQuery.DescribeLiveEffects();
}
