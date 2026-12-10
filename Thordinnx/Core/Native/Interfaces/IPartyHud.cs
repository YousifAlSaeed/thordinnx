using Thordinnx.Core.SimObjects;

namespace Thordinnx.Core.Native.Interfaces;

// Mirrors the sim party into the _PartyList addon.
public interface IPartyHud
{
    void Refresh(SimParty party);
    void Clear();
}
