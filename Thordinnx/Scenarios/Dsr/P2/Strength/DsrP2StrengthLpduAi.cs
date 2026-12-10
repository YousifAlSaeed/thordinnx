using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.Game.Ai;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;

namespace Thordinnx.Scenarios.Dsr.P2.Strength;

public sealed class DsrP2StrengthLpduAi : IScenarioAi<DsrP2StrengthState>
{
    public string Name => "LPDU (PF): G1 numbers, G2 letters, random dive spots";

    private DsrP2StrengthState state = null!;
    private SimWorld world = null!;
    private Dictionary<PartyRole, float> diveSpots = new();

    public void Run(DsrP2StrengthState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        diveSpots = new();
        var ai = new AiManager(world);

        ai.Move(0.30f, () => ByRole(MainTankInFrontPartyBehind));
        ai.Move(6.35f, () => ByRole(SidestepTheFirstMercy), jitter: 0.1f);
        ai.Move(11.00f, () => ByRole(LooseAroundThordan));
        ai.Move(14.60f, () => ByRole(TSpreadOnTheSafeLine), jitter: 0.15f);
        ai.Move(24.70f, () => ByRole(StackInsideTheSecondRing), jitter: 0.1f);
        ai.Move(30.85f, () => ByRole(SidestepTheSecondMercy), jitter: 0.1f);
        ai.Move(33.60f, () => ByRole(StackersUnderThordan), jitter: 0.1f);
        ai.Move(35.60f, () => ByRole(DiversTakeAFreeSpot), jitter: 0.1f);
        for (var t = 33.6f; t < 41.9f; t += 0.3f)
        {
            var goOut = t >= 38.0f;
            ai.Move(t, () => ByRole(role => TanksTakeTheTethers(role, goOut)), jitter: 0f);
        }
        ai.Move(42.70f, () => ByRole(TakeYourTower), jitter: 0.1f);
        ai.Move(48.20f, () => ByRole(LooseAroundThordan));
    }

    private static Vector2? MainTankInFrontPartyBehind(PartyRole role)
    {
        if (role == PartyRole.MainTank) return At2(5f, 180f);
        return At2(5f, Group(role) == 1 ? -12f : 12f) + Form(GroupIndex(role), 0.6f);
    }

    private static Vector2? SidestepTheFirstMercy(PartyRole role)
    {
        if (role == PartyRole.MainTank) return At2(5f, 215f);
        return At2(5f, Group(role) == 1 ? -45f : 45f) + Form(GroupIndex(role), 0.4f);
    }

    private static Vector2? LooseAroundThordan(PartyRole role) => role switch
    {
        PartyRole.MainTank => At2(5f, 180f),
        PartyRole.OffTank => At2(6f, 150f),
        _ => At2(5.5f, Group(role) == 1 ? -15f : 15f) + Form(GroupIndex(role), 1f),
    };

    private float SafeLineEnd(PartyRole role) => Group(role) == 1 ? state.NumberBearing : state.LetterBearing;

    private Vector2? TSpreadOnTheSafeLine(PartyRole role)
    {
        var end = SafeLineEnd(role);
        if (IsTank(role)) return At2(Wall, end);
        if (role is PartyRole.RegenHealer or PartyRole.ShieldHealer) return At2(12.5f, end);
        if (role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB) return At2(Wall, end - 17f);
        return At2(Wall, end + 17f);
    }

    private Vector2? StackInsideTheSecondRing(PartyRole role) => At2(7f, SafeLineEnd(role)) + Form(GroupIndex(role), 0.6f);

    private Vector2? SidestepTheSecondMercy(PartyRole role) => At2(7f, SafeLineEnd(role) + 35f) + Form(GroupIndex(role), 0.4f);

    private Vector2? TanksTakeTheTethers(PartyRole role, bool goOut)
    {
        if (!IsTank(role)) return null;
        var tethers = world.Children.OfType<SimTether>().Where(t => t.TetherId == P2Ids.HolyShieldBashTether && t.IsActive).ToList();
        var me = world.Party.Get(role);
        if (tethers.Any(t => t.B == me)) return goOut ? TankWallSpot(role) : null;
        var loose = tethers.Where(t => t.B is ISimPartyMember holder && !IsTank(holder.Role)).ToList();
        var otherTankChasing = role == PartyRole.OffTank && !tethers.Any(t => t.B == world.Party.Get(PartyRole.MainTank)) && loose.Count == 1;
        if (loose.Count == 0 || otherTankChasing) return goOut ? TankWallSpot(role) : null;
        var chase = loose[role == PartyRole.MainTank || loose.Count == 1 ? 0 : 1];
        if (chase.A is not { } paladin || chase.B is not { } holder) return TankWallSpot(role);
        var between = Vector3.Lerp(paladin.Position, holder.Position, Math.Min(0.6f, 2.5f / MathF.Max(2.5f, Vector3.Distance(paladin.Position, holder.Position))));
        return new Vector2(between.X, between.Z);
    }

    private Vector2 TankWallSpot(PartyRole role) => At2(Wall, state.Thordan + (role == PartyRole.MainTank ? -22f : 22f));

    private Vector2? StackersUnderThordan(PartyRole role)
    {
        var i = state.Stackers.ToList().IndexOf(role);
        return i < 0 ? null : At2(19f, state.Thordan) + Form(i, 0.6f);
    }

    private Vector2? DiversTakeAFreeSpot(PartyRole role)
    {
        if (!state.IsDiver(role)) return null;
        if (diveSpots.Count == 0) DealDiveSpots();
        return At2(20.5f, diveSpots[role]);
    }

    private void DealDiveSpots()
    {
        var spots = world.Stream("p2-dive-spots").Shuffle(new[] { state.Thordan + 105f, state.Thordan + 180f, state.Thordan - 105f }).ToList();
        var human = state.Divers.Where(r => !world.Party.IsBotDriven(world.Party.Get(r)!)).ToList();
        var bots = state.Divers.Except(human).ToList();
        for (var i = 0; i < bots.Count; i++) diveSpots[bots[i]] = spots[i];
        for (var i = 0; i < human.Count; i++) diveSpots[human[i]] = spots[bots.Count + i];
    }

    private Vector2? TakeYourTower(PartyRole role)
    {
        if (IsTank(role)) return null;
        if (state.IsDiver(role))
        {
            var spot = diveSpots.TryGetValue(role, out var s) ? s : state.Thordan + 180f;
            var offset = Norm(spot - state.Thordan);
            var tower = offset < 135f ? 90f : offset > 225f ? -90f : 180f;
            return At2(13f, state.Thordan + tower);
        }
        var order = state.Stackers.ToList().IndexOf(role);
        return At2(12f, state.Thordan + new[] { 35f, 0f, -35f }[order]);
    }

    private static int GroupIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => Group(r) == Group(role)).ToList().IndexOf(role);

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
