using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.Game.Party;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityDashes;

public enum SwordPick
{
    OneSword,
    TwoSwords,
    NoSword,
}

public readonly record struct Brightorb(Vector3 Position, float DroppedAt, float ExplodesAt, string Side);

// Ser Zephirin lands on any of the eight spots; the side away from him and the side toward him each
// get one paladin, who dashes out to the wall ahead of that side and back along it, dropping orbs.
// Both paladins turn the same way. Thordan and the Eye sit on the two spots a quarter turn from
// Zephirin. Two players get the one-sword and two-swords markers; one sword goes away from Zephirin.
public sealed class DsrP2SanctityDashesState
{
    public const float DashStart = 14.5f;
    public const float OrbSpacing = 9f;
    public const float OrbInterval = 2.0f;
    public const float OrbFuse = 2.5f;

    public float Zephirin { get; }
    public int Turn { get; }
    public float Thordan { get; }
    public Direction Eye { get; }
    public PartyRole OneSword { get; }
    public PartyRole TwoSwords { get; }
    public IReadOnlyDictionary<PartyRole, string> Side { get; }
    public IReadOnlyList<Brightorb> Orbs { get; }

    public DsrP2SanctityDashesState(Rng rng, PartyRole playerRole, DsrP2SanctityDashesStateOverrides overrides)
    {
        var zephirin = overrides.Zephirin ?? rng.NextDirection();
        Zephirin = Norm(zephirin.RadiansFromNorth * 180f / MathF.PI);
        Turn = overrides.Clockwise is { } cw ? (cw ? 1 : -1) : rng.NextSign();
        var eyeSide = rng.NextBool() ? 90f : -90f;
        Eye = new Direction((Zephirin + eyeSide) * MathF.PI / 180f);
        Thordan = Norm(Zephirin - eyeSide);

        var forced = overrides.Pick.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        var order = rng.Shuffle(Enum.GetValues<PartyRole>()).ToList();
        OneSword = order.FirstOrDefault(r => forced.TryGetValue(r, out var v) && v == SwordPick.OneSword,
            order.First(r => !forced.ContainsKey(r)));
        TwoSwords = order.FirstOrDefault(r => r != OneSword && forced.TryGetValue(r, out var v) && v == SwordPick.TwoSwords,
            order.First(r => r != OneSword && !forced.ContainsKey(r)));

        var side = new Dictionary<PartyRole, string>();
        foreach (var (g1, g2) in new[] { (PartyRole.MainTank, PartyRole.OffTank), (PartyRole.RegenHealer, PartyRole.ShieldHealer), (PartyRole.MeleeDpsA, PartyRole.MeleeDpsB), (PartyRole.PhysRangedDps, PartyRole.CasterDps) })
        {
            var g1Side = g1 == TwoSwords || g2 == OneSword ? "toward" : "away";
            side[g1] = g1Side;
            side[g2] = g1Side == "away" ? "toward" : "away";
        }
        Side = side;

        var orbs = new List<Brightorb>();
        foreach (var sd in new[] { "away", "toward" })
        {
            var g = SideBearing(sd);
            var beta = g + Turn * 65f;
            Vector3[] path = [At(3f, beta), At(21f, beta), At(21f, g + Turn * 5f)];
            float walked = 0f, next = 0f;
            for (var i = 0; i < path.Length - 1; i++)
            {
                var length = Vector3.Distance(path[i], path[i + 1]);
                while (next <= walked + length + 1e-3f)
                {
                    var at = Vector3.Lerp(path[i], path[i + 1], (next - walked) / length);
                    var dropped = DashStart + next / OrbSpacing * OrbInterval;
                    orbs.Add(new Brightorb(at, dropped, dropped + OrbFuse, sd));
                    next += OrbSpacing;
                }
                walked += length;
            }
        }
        Orbs = orbs.OrderBy(o => o.DroppedAt).ToList();
    }

    public float SideBearing(string side) => side == "away" ? Norm(Zephirin + 180f) : Zephirin;

    public float PaladinStart(string side) => SideBearing(side) + Turn * 65f;

    // The orbs along the wall, in the order they go off.
    public IReadOnlyList<Brightorb> WallOrbs(string side) => Orbs.Where(o => o.Side == side && o.Position.Length() > 15f).ToList();

    // The wall orb a side waits on first: the one nearest a short premove the paladins' way.
    public int FirstWallOrb(string side)
    {
        var wall = WallOrbs(side);
        var premove = Norm(SideBearing(side) + Turn * 20f);
        return wall.Select((o, i) => (i, d: MathF.Abs(((DegreesOf(o.Position) - premove) % 360f + 540f) % 360f - 180f))).OrderBy(x => x.d).First().i;
    }
}
