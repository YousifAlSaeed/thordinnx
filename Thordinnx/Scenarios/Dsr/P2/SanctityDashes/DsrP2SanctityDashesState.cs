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

public readonly record struct Brightorb(Vector3 Position, float LandsAt, float ExplodesAt, string Side);

// The paladins start 5y west and east of the middle and both turn the same way. Each makes three
// dashes, the first out to the wall and two more across it 112.5° at a time, ending on its side's
// spot; three Brightspheres land on each dash and go off in the order they landed. Ser Zephirin
// stands at the "toward" spot, Thordan gazes from just past the "away" spot and the Eye opens 225°
// round from him. Two players get the one- and two-sword markers; one sword goes away.
public sealed class DsrP2SanctityDashesState
{
    public const float FirstOrb = 21.24f;
    public const float OrbFuse = 1.72f;
    private static readonly float[] Lands = [0f, 0.50f, 0.86f, 1.67f, 1.98f, 2.44f, 3.21f, 3.67f, 3.67f];

    public int Turn { get; }
    public float Zephirin { get; }
    public float Thordan { get; }
    public Direction Eye { get; }
    public PartyRole OneSword { get; }
    public PartyRole TwoSwords { get; }
    public IReadOnlyDictionary<PartyRole, string> Side { get; }
    public IReadOnlyList<Brightorb> Orbs { get; }

    public DsrP2SanctityDashesState(Rng rng, PartyRole playerRole, DsrP2SanctityDashesStateOverrides overrides)
    {
        Turn = overrides.Clockwise is { } cw ? (cw ? 1 : -1) : rng.NextSign();
        Zephirin = SideBearing("toward");
        Thordan = SideBearing("away");
        Eye = new Direction(Norm(Thordan + 225f) * MathF.PI / 180f);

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
            var start = At(5f, g + Turn * 45f);
            var wall1 = At(21f, g - Turn * 225f);
            var wall2 = At(21f, g - Turn * 112.5f);
            var wall3 = At(21f, g);
            Vector3[] spots =
            [
                start, Vector3.Lerp(start, wall1, 0.5f), wall1,
                Vector3.Lerp(wall1, wall2, 1f / 3f), Vector3.Lerp(wall1, wall2, 2f / 3f), wall2,
                Vector3.Lerp(wall2, wall3, 1f / 3f), Vector3.Lerp(wall2, wall3, 2f / 3f), wall3,
            ];
            for (var i = 0; i < spots.Length; i++)
                orbs.Add(new Brightorb(spots[i], FirstOrb + Lands[i], FirstOrb + Lands[i] + OrbFuse, sd));
        }
        Orbs = orbs.OrderBy(o => o.LandsAt).ToList();
    }

    // The paladin that starts west ends on the "away" spot, the one that starts east on "toward".
    public float SideBearing(string side) => Norm((side == "away" ? 270f : 90f) - Turn * 45f);

    public float PaladinStart(string side) => Norm(SideBearing(side) + Turn * 45f);
}
