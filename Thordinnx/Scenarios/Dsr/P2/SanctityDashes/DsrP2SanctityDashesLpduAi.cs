using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.Game.Ai;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityDashes;

public sealed class DsrP2SanctityDashesLpduAi : IScenarioAi<DsrP2SanctityDashesState>
{
    public string Name => "LPDU: G1 away from Zephirin, G2 toward, role partners flex";

    private DsrP2SanctityDashesState state = null!;

    public void Run(DsrP2SanctityDashesState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(SideOfThordan));
        foreach (var side in new[] { "away", "toward" })
            ai.Move(7.6f, () => ByRole(role => state.Side[role] == side ? OnWallOrb(role, state.FirstWallOrb(side)) : null), jitter: 0.1f,
                facing: FacingOutward(DegreesOf(state.WallOrbs(side)[state.FirstWallOrb(side)].Position)));
        for (var t = DsrP2SanctityDashesState.DashStart; t < 27f; t += 0.2f)
        {
            var now = t;
            ai.Move(t, () => ByRole(role => StepIntoTheSpentOrb(role, now)), jitter: 0f);
        }
    }

    private Vector2? SideOfThordan(PartyRole role) => At2(4f, Group(role) == 1 ? 200f : 160f) + Form(GroupIndex(role), 1f);

    private Vector2? StepIntoTheSpentOrb(PartyRole role, float now)
    {
        var side = state.Side[role];
        var wall = state.WallOrbs(side);
        var i = state.FirstWallOrb(side);
        while (i > 0 && wall[i - 1].ExplodesAt <= now) i--;
        return OnWallOrb(role, i);
    }

    private Vector2 OnWallOrb(PartyRole role, int index)
    {
        var side = state.Side[role];
        return At2(Wall, DegreesOf(state.WallOrbs(side)[index].Position)) + Form(SideIndex(role), 1f);
    }

    private int SideIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => state.Side[r] == state.Side[role]).ToList().IndexOf(role);

    private static int GroupIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => Group(r) == Group(role)).ToList().IndexOf(role);

    private static float FacingOutward(float bearingDegrees) => MathF.PI - bearingDegrees * MathF.PI / 180f;

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
