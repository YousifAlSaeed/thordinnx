using Thordinnx.Core.Native.Interfaces;

namespace Thordinnx.Tests;

internal sealed class FakeLayoutFunctions : ILayoutFunctions
{
    public string DescribeActiveLayers() => "fake";
    public string DescribeLiveEffects() => "fake";
}
