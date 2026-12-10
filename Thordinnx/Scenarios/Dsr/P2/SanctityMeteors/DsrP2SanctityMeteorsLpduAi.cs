using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.Game.Ai;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityMeteors;

public sealed class DsrP2SanctityMeteorsLpduAi : IScenarioAi<DsrP2SanctityMeteorsState>
{
    public string Name => "LPDU: pairs on cardinals, meteor role out, Prey clockwise";

    private const float PairRadius = 13f;
    private const float RunWall = 19.3f;

    private DsrP2SanctityMeteorsState state = null!;
    private Dictionary<PartyRole, TowerSpot> first = new();

    public void Run(DsrP2SanctityMeteorsState stateParam, SimWorld world)
    {
        state = stateParam;
        first = DealFirstTowers();
        var ai = new AiManager(world);

        ai.Move(0.3f, () => ByRole(PairOnYourCardinal), jitter: 0.1f);
        ai.Move(9.1f, () => ByRole(LeaveTheIceForYourFirstTower), jitter: 0.1f);
        ai.Move(13.0f, () => ByRole(StandInYourFirstTower), jitter: 0.1f);
        for (var t = 16.2f; t < 28.5f; t += 0.25f)
        {
            var now = t;
            ai.Move(t, () => ByRole(role => state.Preys.Contains(role) ? MeteorRun(role, now) : null), jitter: 0f);
        }
        for (var t = 22.4f; t < 27.0f; t += 0.3f)
        {
            var now = t;
            ai.Move(t, () => ByRole(role => AlongTheWallToYourSecondTower(role, now)), jitter: 0f);
        }
        ai.Move(27.0f, () => ByRole(InsideReadyToRideTheKnockback), jitter: 0.05f);
        ai.Kbi(29.0f, Enum.GetValues<PartyRole>().Where(r => first[r].Radius > 10f).ToList());
        ai.Move(31.0f, () => ByRole(SecondTowerSpot), jitter: 0.1f);
    }

    private Dictionary<PartyRole, TowerSpot> DealFirstTowers()
    {
        var deal = new Dictionary<PartyRole, TowerSpot>();
        var preyNorth = state.MeteorRoleAt(0f);
        var preySouth = state.MeteorRoleAt(180f);
        foreach (var c in new[] { 0f, 90f, 180f, 270f })
        {
            var outer = state.OuterTowers[c];
            var meteor = state.MeteorRoleAt(c);
            var other = state.OtherRoleAt(c);
            if (outer.Count == 1) { deal[meteor] = new(outer[0], DsrP2SanctityMeteorsState.OuterRadius); continue; }
            if (meteor == preyNorth || meteor == preySouth) continue;
            deal[meteor] = new(outer[1], DsrP2SanctityMeteorsState.OuterRadius);
            deal[other] = new(outer[0], DsrP2SanctityMeteorsState.OuterRadius);
        }
        var best = (from a in state.OuterTowers[0f] from b in state.OuterTowers[180f]
                    orderby Vector2.Distance(At2(1f, a), At2(1f, b)) descending select (a, b)).First();
        foreach (var (prey, bearing, c) in new[] { (preyNorth, best.a, 0f), (preySouth, best.b, 180f) })
        {
            deal[prey] = new(bearing, DsrP2SanctityMeteorsState.OuterRadius);
            var rest = state.OuterTowers[c].Where(b => b != bearing).ToList();
            if (rest.Count == 1) deal[state.OtherRoleAt(c)] = new(rest[0], DsrP2SanctityMeteorsState.OuterRadius);
        }
        var inner = state.InnerTowers.ToList();
        foreach (var c in new[] { 0f, 90f, 180f, 270f })
        {
            var other = state.OtherRoleAt(c);
            if (deal.ContainsKey(other)) continue;
            var pickInner = inner.OrderBy(b => Norm(b - c)).First();
            inner.Remove(pickInner);
            deal[other] = new(pickInner, DsrP2SanctityMeteorsState.InnerRadius);
        }
        return deal;
    }

    private Vector2? PairOnYourCardinal(PartyRole role)
    {
        var c = state.Cardinal[role];
        return At2(PairRadius, c) + At2(0.6f, c + (IsSupport(role) ? 90f : -90f));
    }

    private Vector2? LeaveTheIceForYourFirstTower(PartyRole role)
    {
        var tower = first[role];
        return tower.Radius > 10f ? At2(16.5f, state.Cardinal[role] + 0.5f * Math.Sign(((tower.Bearing - state.Cardinal[role]) % 360f + 540f) % 360f - 180f) * 20f) : At2(3f, state.Cardinal[role]);
    }

    private Vector2? StandInYourFirstTower(PartyRole role) => At2(first[role].Radius, first[role].Bearing);

    private float FinalCardinal(PartyRole prey) => state.Cardinal[prey] == 0f ? 180f : 0f;

    private Vector2? MeteorRun(PartyRole prey, float now)
    {
        var a0 = first[prey].Bearing;
        var total = Norm(FinalCardinal(prey) - a0);
        if (total == 0f) total = 360f;
        var other = state.Preys.First(p => p != prey);
        var lastArc = MathF.Max(100f, MathF.Min(MathF.Min(155f, total - 50f), Norm(first[other].Bearing - a0) - 22f));
        float bearing;
        if (now < 16.4f) bearing = a0;
        else if (now <= 25.5f) bearing = a0 + lastArc * MathF.Min(1f, (now - 16.5f + 0.35f) / 9f);
        else bearing = a0 + lastArc + (total - lastArc) * MathF.Min(1f, (now - 25.5f) / 2.5f);
        return At2(RunWall, bearing);
    }

    private float SecondTower(PartyRole role) =>
        state.Preys.Contains(role) ? FinalCardinal(role)
        : state.IsMeteorRole(role) ? state.Cardinal[role]
        : Norm(state.Cardinal[role] + 45f);

    private Vector2? AlongTheWallToYourSecondTower(PartyRole role, float now)
    {
        if (state.Preys.Contains(role) || first[role].Radius < 10f) return null;
        var from = first[role].Bearing;
        var turn = ((SecondTower(role) - from) % 360f + 540f) % 360f - 180f;
        var walked = MathF.Min(MathF.Abs(turn), (now - 22.4f + 0.6f) * 16f);
        return At2(DsrP2SanctityMeteorsState.OuterRadius, from + MathF.Sign(turn) * walked);
    }

    private Vector2? InsideReadyToRideTheKnockback(PartyRole role) =>
        first[role].Radius < 10f ? At2(3f, SecondTower(role)) : null;

    private Vector2? SecondTowerSpot(PartyRole role) => At2(DsrP2SanctityMeteorsState.OuterRadius, SecondTower(role));

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
