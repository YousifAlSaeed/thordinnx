using System.Collections.Generic;
using System.Numerics;
using Thordinnx.Core.Game;
using Thordinnx.Core.Map;

namespace Thordinnx.Scenarios.Dsr;

public sealed class DsrZone : IZone
{
    public static readonly DsrZone Instance = new();
    // The weather picks the arena: every phase's floor is in the one layout, each in an OB set shown
    // only under its own weathers. With none set, the duty's own floor shows: the platform the knights and Thordan fight on (P2Floor can pick another).
    public static readonly Phase P2 = new(Instance, "P2", null, DsrConstants.BgmId.AlternativeEnd,
        init: world => world.EnforceArenaBoundary(new CircleArena(DsrConstants.Geometry.ArenaRadius), "Went past the arena's edge."));

    public string Name => "Dragonsong's Reprise";
    public uint TerritoryId => 968;
    public Vector3 Origin => new(100f, 0f, 100f);

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
        [new WaymarkLayout("LPDU", LpduWaymarks)];

    // All eight on one ring near the wall, as the LPDU toolbox places them:
    // A north, B northeast, C east, D southeast, 1 south, 2 southwest, 3 west, 4 northwest.
    private const float WaymarkRadius = 18f;

    public static IReadOnlyList<Waymark> LpduWaymarks =>
    [
        new(WaymarkSlot.A,     Compass.Point(Compass.N,  WaymarkRadius)),
        new(WaymarkSlot.B,     Compass.Point(Compass.NE, WaymarkRadius)),
        new(WaymarkSlot.C,     Compass.Point(Compass.E,  WaymarkRadius)),
        new(WaymarkSlot.D,     Compass.Point(Compass.SE, WaymarkRadius)),
        new(WaymarkSlot.One,   Compass.Point(Compass.S,  WaymarkRadius)),
        new(WaymarkSlot.Two,   Compass.Point(Compass.SW, WaymarkRadius)),
        new(WaymarkSlot.Three, Compass.Point(Compass.W,  WaymarkRadius)),
        new(WaymarkSlot.Four,  Compass.Point(Compass.NW, WaymarkRadius)),
    ];

    public DutyInitData DutyInitData => DsrReplayData.DutyInitData;
}
