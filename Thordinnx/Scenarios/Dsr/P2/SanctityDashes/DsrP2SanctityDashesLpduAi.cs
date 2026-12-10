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

    private const float Premove = 13f;
    private const float Step = 2f;
    private const int Samples = 40;
    private const float OrbReach = 9f + 1.3f;

    private DsrP2SanctityDashesState state = null!;
    private readonly Dictionary<string, int> walked = new();

    public void Run(DsrP2SanctityDashesState stateParam, SimWorld world)
    {
        state = stateParam;
        walked["away"] = 0;
        walked["toward"] = 0;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(BehindThordanInGroups));
        foreach (var side in new[] { "away", "toward" })
            ai.Move(12.6f, () => ByRole(role => state.Side[role] == side ? OnTheWall(role, 0) : null), jitter: 0.1f,
                facing: FacingAwayFromBothGazes(Sample(side, 0)));
        for (var t = DsrP2SanctityDashesState.FirstOrb; t < 27.5f; t += 0.2f)
        {
            var now = t;
            ai.Move(t, () => ByRole(role => StepIntoTheSpentOrbs(role, now)), jitter: 0f);
        }
    }

    private static Vector2? BehindThordanInGroups(PartyRole role) => At2(4f, Group(role) == 1 ? 200f : 160f) + Form(GroupIndex(role), 1f);

    private Vector2 Sample(string side, int j) => At2(20.3f, state.SideBearing(side) + state.Turn * (Premove + j * Step));

    private Vector2? OnTheWall(PartyRole role, int j) => Sample(state.Side[role], j) + Form(SideIndex(role), 0.5f);

    private List<Brightorb> Cover(Vector2 point, float now) =>
        state.Orbs.Where(o => o.ExplodesAt > now - 0.02f && Vector2.Distance(point, new Vector2(o.Position.X, o.Position.Z)) < OrbReach).ToList();

    private Vector2? StepIntoTheSpentOrbs(PartyRole role, float now)
    {
        var side = state.Side[role];
        if (SideIndex(role) == 0) AdvanceWhenTheOrbAheadIsSpent(side, now);
        return OnTheWall(role, walked[side]);
    }

    private void AdvanceWhenTheOrbAheadIsSpent(string side, float now)
    {
        var at = walked[side];
        var underUs = Cover(Sample(side, at), now);
        if (underUs.Count == 0 || underUs.Min(o => o.ExplodesAt) >= now + 2.2f) return;
        for (var j = at + 1; j < Samples; j++)
        {
            var cover = Cover(Sample(side, j), now);
            var arrival = now + (j - at) * Step * MathF.PI / 180f * 20.3f / AiManager.RunSpeed;
            if (cover.Any(o => !underUs.Contains(o) || o.ExplodesAt < arrival + 0.15f))
            {
                if (cover.All(underUs.Contains)) continue;
                return;
            }
            if (cover.Count == 0)
            {
                walked[side] = Math.Min(Samples - 1, j + 1);
                return;
            }
        }
    }

    // Faces where neither Thordan nor the Eye is ahead.
    private float FacingAwayFromBothGazes(Vector2 from)
    {
        var thordan = At2(25f, state.Thordan);
        var eye = At2(40f, Norm(state.Eye.RadiansFromNorth * 180f / MathF.PI));
        float Angle(Vector2 to) => Norm(MathF.Atan2(to.X - from.X, -(to.Y - from.Y)) * 180f / MathF.PI);
        float Off(float a, float b) => MathF.Abs(((a - b) % 360f + 540f) % 360f - 180f);
        var best = Enumerable.Range(0, 72).Select(i => i * 5f)
            .OrderByDescending(f => MathF.Min(Off(f, Angle(thordan)), Off(f, Angle(eye)))).First();
        return MathF.PI - best * MathF.PI / 180f;
    }

    private int SideIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => state.Side[r] == state.Side[role]).ToList().IndexOf(role);

    private static int GroupIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => Group(r) == Group(role)).ToList().IndexOf(role);

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
