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
        pastThePaladins.Clear();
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
        ai.Move(45.50f, () => ByRole(DiversHeadBehind), jitter: 0.1f);
        for (var t = 49.30f; t < 52.6f; t += 0.25f)
            ai.Move(t, () => ByRole(DiversTakeAFreeSpot), jitter: 0f);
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

    // Each tank owns the paladin on its side (MT the one at Thordan -120, OT +120) and waits on the
    // line that paladin's tether will take to the stack, a few steps from the paladin, so it holds the
    // tether from the start and nobody walking out to a dive spot can cross it.
    private float Side(PartyRole role) => role == PartyRole.MainTank ? -1f : 1f;

    private Vector2? TanksWaitByThePaladins(PartyRole role)
    {
        if (!IsTank(role)) return null;
        var paladin = At2(10f, state.Thordan + Side(role) * 120f);
        return Vector2.Lerp(paladin, At2(19f, state.Thordan), 0.25f);
    }

    private Vector2? TanksTakeTheTethers(PartyRole role, bool goOut)
    {
        if (!IsTank(role)) return null;
        var tethers = world.Children.OfType<SimTether>().Where(t => t.TetherId == P2Ids.HolyShieldBashTether && t.IsActive).ToList();
        var me = world.Party.Get(role);
        if (tethers.Any(t => t.B == me)) return TankWallSpot(role);
        var mine = At2(10f, state.Thordan + Side(role) * 120f);
        var chase = tethers.Where(t => t.A is { } a && t.B is ISimPartyMember holder && !IsTank(holder.Role))
            .OrderBy(t => Vector2.Distance(new Vector2(t.A!.Position.X, t.A.Position.Z), mine)).FirstOrDefault();
        if (chase?.A is not { } paladin || chase.B is not { } held) return goOut ? TankWallSpot(role) : null;
        var p = new Vector2(paladin.Position.X, paladin.Position.Z);
        var h = new Vector2(held.Position.X, held.Position.Z);
        var length = MathF.Max(0.1f, Vector2.Distance(p, h));
        // Near the stack end, unless a diver picked it up on the way out: then near the paladin, clear
        // of where the dragoon will land.
        var heldByDiver = held is ISimPartyMember m && state.IsDiver(m.Role);
        var onLine = heldByDiver
            ? Vector2.Lerp(p, h, MathF.Min(0.5f, 2.5f / length))
            : Vector2.Lerp(h, p, MathF.Min(0.5f, 2.5f / length));
        // Aim a step past the line: walking up to it from one side never crosses it.
        var here = new Vector2(me!.Position.X, me.Position.Z);
        var across = Vector2.Normalize(new Vector2(-(h - p).Y, (h - p).X));
        if (Vector2.Dot(here - onLine, across) > 0f) across = -across;
        return onLine + across * 1.2f;
    }

    private Vector2 TankWallSpot(PartyRole role) => At2(Wall, state.Thordan + Side(role) * 16f);

    private Vector2? StackersUnderThordan(PartyRole role)
    {
        var i = state.Stackers.ToList().IndexOf(role);
        return i < 0 ? null : At2(19f, state.Thordan) + Form(i, 0.6f);
    }

    private Vector2? DiversTakeAFreeSpot(PartyRole role)
    {
        if (!state.IsDiver(role)) return null;
        if (diveSpots.Count == 0) DealDiveSpots();
        if (!pastThePaladins.Contains(role))
        {
            var waypoint = DiversHeadBehind(role)!.Value;
            if (world.Party.Get(role) is { } m && Vector2.Distance(new Vector2(m.Position.X, m.Position.Z), waypoint) > 1.5f) return waypoint;
            pastThePaladins.Add(role);
        }
        return At2(20.5f, diveSpots[role]);
    }

    // Out through the back of the arena, behind the paladins, so the walk to the wall never cuts
    // across a tether running from a paladin to the stack.
    private readonly HashSet<PartyRole> pastThePaladins = [];

    private Vector2? DiversHeadBehind(PartyRole role)
    {
        if (!state.IsDiver(role)) return null;
        if (diveSpots.Count == 0) DealDiveSpots();
        var offset = Norm(diveSpots[role] - state.Thordan);
        var behind = MathF.Abs(offset - 180f) < 30f ? 180f : offset < 180f ? 140f : -140f;
        return At2(14f, state.Thordan + behind);
    }

    private void DealDiveSpots()
    {
        var spots = world.Stream("p2-dive-spots").Shuffle(new[] { state.Thordan + 105f, state.Thordan + 180f, state.Thordan - 105f }).ToList();
        var human = state.Divers.Where(r => !world.Party.IsBotDriven(world.Party.Get(r)!)).ToList();
        var bots = state.Divers.Except(human).ToList();
        // You get a random spot; the bots split the rest the way a PF does, each to whichever leaves
        // the least walking, so nobody crosses the arena through a paladin's tether.
        for (var i = 0; i < human.Count; i++) diveSpots[human[i]] = spots[i];
        var left = spots.Skip(human.Count).ToList();
        var best = Permutations(left).OrderBy(order => bots.Select((r, i) =>
            world.Party.Get(r) is { } m ? Vector2.Distance(new Vector2(m.Position.X, m.Position.Z), At2(20.5f, order[i])) : 0f).Sum()).First();
        for (var i = 0; i < bots.Count; i++) diveSpots[bots[i]] = best[i];
    }

    private static IEnumerable<List<float>> Permutations(List<float> items)
    {
        if (items.Count <= 1) { yield return items; yield break; }
        for (var i = 0; i < items.Count; i++)
            foreach (var rest in Permutations(items.Where((_, j) => j != i).ToList()))
                yield return [items[i], .. rest];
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
