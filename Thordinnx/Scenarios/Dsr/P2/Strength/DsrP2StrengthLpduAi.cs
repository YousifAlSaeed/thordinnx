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
        ai.Move(6.65f, () => ByRole(SidestepTheFirstMercy), jitter: 0.1f);
        ai.Move(14.00f, () => ByRole(LooseAroundThordan));
        ai.Move(30.00f, () => ByRole(TSpreadOnTheSafeLine), jitter: 0.15f);
        ai.Move(38.25f, () => ByRole(role => Distance(role) <= 9f ? IntoTheSpentCircle(role) : Distance(role) <= 12.5f ? OutPastTheFirstRing(role) : null), jitter: 0.1f);
        ai.Move(39.75f, () => ByRole(role => NearGuerrique(role) ? StackInsideTheRings(role) : WaitOutsideTheThirdRing(role)), jitter: 0.1f);
        ai.Move(41.50f, () => ByRole(role => NearGuerrique(role) ? null : StackInsideTheRings(role)), jitter: 0.05f);
        ai.Move(42.95f, () => ByRole(SidestepTheSecondMercy), jitter: 0.1f);
        ai.Move(44.80f, () => ByRole(StackersUnderThordan), jitter: 0.1f);
        ai.Move(45.50f, () => ByRole(DiversTakeAFreeSpot), jitter: 0.1f);
        ai.Move(46.00f, () => ByRole(TanksWaitByThePaladins), jitter: 0f);
        for (var t = 49.05f; t < 51.4f; t += 0.25f)
        {
            var goOut = t >= 50.40f;
            ai.Move(t, () => ByRole(role => TanksTakeTheTethers(role, goOut)), jitter: 0f);
        }
        ai.Move(54.40f, () => ByRole(TakeYourTower), jitter: 0.1f);
        ai.Move(59.50f, () => ByRole(LooseAroundThordan));
    }

    private static Vector2? MainTankInFrontPartyBehind(PartyRole role)
    {
        if (role == PartyRole.MainTank) return At2(5f, 0f);
        return At2(5f, Group(role) == 1 ? 192f : 168f) + Form(GroupIndex(role), 0.6f);
    }

    private static Vector2? SidestepTheFirstMercy(PartyRole role)
    {
        if (role == PartyRole.MainTank) return At2(5f, 35f);
        return At2(5f, Group(role) == 1 ? 225f : 135f) + Form(GroupIndex(role), 0.4f);
    }

    private static Vector2? LooseAroundThordan(PartyRole role) => role switch
    {
        PartyRole.MainTank => At2(5f, 0f),
        PartyRole.OffTank => At2(6f, 30f),
        _ => At2(5.5f, Group(role) == 1 ? 195f : 165f) + Form(GroupIndex(role), 1f),
    };

    private float SafeLineEnd(PartyRole role) => Group(role) == 1 ? state.NumberBearing : state.LetterBearing;

    private Vector2? TSpreadOnTheSafeLine(PartyRole role)
    {
        var end = SafeLineEnd(role);
        if (IsTank(role)) return At2(Wall, end);
        if (role is PartyRole.RegenHealer or PartyRole.ShieldHealer)
            return Vector2.Distance(At2(12.5f, end), Guerrique) < 7f ? At2(14f, end) : At2(12.5f, end);
        if (role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB) return At2(Wall, end - 17f);
        return At2(Wall, end + 17f);
    }

    private Vector2 Guerrique => At2(7f, state.Guerrique);

    private float Distance(PartyRole role) => TSpreadOnTheSafeLine(role) is { } spot ? Vector2.Distance(spot, Guerrique) : 99f;

    private bool NearGuerrique(PartyRole role) => Distance(role) <= 18f;

    private Vector2? OutPastTheFirstRing(PartyRole role) =>
        TSpreadOnTheSafeLine(role) is { } spot ? Guerrique + Vector2.Normalize(spot - Guerrique) * 13.5f : null;

    private Vector2? IntoTheSpentCircle(PartyRole role) =>
        TSpreadOnTheSafeLine(role) is { } spot ? Guerrique + Vector2.Normalize(spot - Guerrique) * 3f : null;

    private bool GroupNearGuerrique(PartyRole role) => Vector2.Distance(At2(16f, SafeLineEnd(role)), Guerrique) <= 18f;

    private Vector2 FromGuerrique(PartyRole role, float distance) =>
        Guerrique + Vector2.Normalize(At2(16f, SafeLineEnd(role)) - Guerrique) * distance;

    private Vector2 MercyStack(PartyRole role) => FromGuerrique(role, GroupNearGuerrique(role) ? 9.5f : 16.5f);

    private Vector2? WaitOutsideTheThirdRing(PartyRole role) => FromGuerrique(role, 18.8f) + Form(GroupIndex(role), 0.6f);

    private Vector2? StackInsideTheRings(PartyRole role) => MercyStack(role) + Form(GroupIndex(role), 0.5f);

    private Vector2? SidestepTheSecondMercy(PartyRole role)
    {
        var stack = MercyStack(role);
        var across = Vector2.Normalize(new Vector2(-stack.Y, stack.X)) * 6.5f;
        var step = Vector2.Distance(stack + across, Guerrique) <= Vector2.Distance(stack - across, Guerrique) ? across : -across;
        return stack + step + Form(GroupIndex(role), 0.4f);
    }

    private Vector2? TanksWaitByThePaladins(PartyRole role) => role switch
    {
        PartyRole.MainTank => At2(4f, state.Thordan),
        PartyRole.OffTank => At2(6.5f, state.Thordan),
        _ => null,
    };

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

    private Vector2 TankWallSpot(PartyRole role) => At2(Wall, state.Thordan + (role == PartyRole.MainTank ? -16f : 16f));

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
            return At2(12f, state.Thordan + tower);
        }
        var order = state.Stackers.ToList().IndexOf(role);
        return At2(12f, state.Thordan + new[] { 45f, 0f, -45f }[order]);
    }

    private static int GroupIndex(PartyRole role) =>
        Enum.GetValues<PartyRole>().Where(r => Group(r) == Group(role)).ToList().IndexOf(role);

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
