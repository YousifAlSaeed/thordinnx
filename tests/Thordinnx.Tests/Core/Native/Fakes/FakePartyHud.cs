using Thordinnx.Core.Native.Interfaces;
using Thordinnx.Core.SimObjects;

namespace Thordinnx.Tests;

internal sealed class FakePartyHud : IPartyHud
{
    public void Refresh(SimParty party) { }
    public void Clear() { }
}
