using System.Collections.Generic;
using System.Numerics;
using Thordinnx.Core.Game;
using Thordinnx.Core.Map;

namespace Thordinnx.Scenarios.Dsr;

public sealed class DsrZone : IZone
{
    public static readonly DsrZone Instance = new();
    // The weather picks the arena: every phase's floor is in the one layout, each in an OB set shown
    // only under its own weathers. King Thordan's round platform shows under 46.
    public static readonly Phase P2 = new(Instance, "P2", 46, DsrConstants.BgmId.AlternativeEnd,
        init: world => world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), "Went past the arena's edge."));

    public string Name => "Dragonsong's Reprise";
    public uint TerritoryId => 968;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [new WaymarkLayout("LPDU", DsrConstants.NaurWaymarks)];

    public DutyInitData DutyInitData => DsrReplayData.DutyInitData;
}
