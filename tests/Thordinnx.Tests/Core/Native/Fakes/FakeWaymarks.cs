using System.Collections.Generic;
using System.Numerics;
using Thordinnx.Core.Game;
using Thordinnx.Core.Native.Interfaces;

namespace Thordinnx.Tests;

internal sealed class FakeWaymarks : IWaymarks
{
    public bool Place(IReadOnlyList<(WaymarkSlot Slot, Vector3 Position)> markers) => true;
    public void ClearAll() { }
}
