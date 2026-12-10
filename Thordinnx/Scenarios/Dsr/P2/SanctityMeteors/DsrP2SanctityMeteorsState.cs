using System;
using System.Collections.Generic;
using System.Linq;
using Thordinnx.Core.Game.Party;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityMeteors;

public enum PreyPick
{
    Prey,
    NoPrey,
}

public readonly record struct TowerSpot(float Bearing, float Radius);

// Two players of one role (both supports or both DPS) get Prey; Hiemal Storm takes the four of the
// other role. Eight towers rise with the Prey markers: each quadrant (a cardinal and 30° either side)
// gets one or two 18y out, and the rest stand 6y out on intercardinals. Eight more rise 18y out, one
// per compass point.
public sealed class DsrP2SanctityMeteorsState
{
    public const float OuterRadius = 18f;
    public const float InnerRadius = 6f;

    public bool PreyAreSupports { get; }
    public IReadOnlyList<PartyRole> Preys { get; }
    public IReadOnlyList<PartyRole> IceTargets { get; }
    // Where each role stands for Hiemal Storm, after the Prey swap.
    public IReadOnlyDictionary<PartyRole, float> Cardinal { get; }
    public IReadOnlyDictionary<float, IReadOnlyList<float>> OuterTowers { get; }
    public IReadOnlyList<float> InnerTowers { get; }

    public DsrP2SanctityMeteorsState(Rng rng, PartyRole playerRole, DsrP2SanctityMeteorsStateOverrides overrides)
    {
        var forced = overrides.Pick.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        var wantPrey = forced.Where(kv => kv.Value == PreyPick.Prey).Select(kv => kv.Key).ToList();
        PreyAreSupports = wantPrey.Count > 0 ? IsSupport(wantPrey[0]) : rng.NextBool();
        var members = Enum.GetValues<PartyRole>().Where(r => IsSupport(r) == PreyAreSupports).ToList();
        var preys = wantPrey.Where(members.Contains).Take(2).ToList();
        foreach (var r in rng.Shuffle(members))
            if (preys.Count < 2 && !preys.Contains(r) && !(forced.TryGetValue(r, out var v) && v == PreyPick.NoPrey)) preys.Add(r);
        foreach (var r in rng.Shuffle(members))
            if (preys.Count < 2 && !preys.Contains(r)) preys.Add(r);
        Preys = preys;
        IceTargets = Enum.GetValues<PartyRole>().Where(r => IsSupport(r) != PreyAreSupports).ToList();

        var card = new Dictionary<PartyRole, float>
        {
            [PartyRole.MainTank] = 0f, [PartyRole.PhysRangedDps] = 0f,
            [PartyRole.OffTank] = 180f, [PartyRole.CasterDps] = 180f,
            [PartyRole.RegenHealer] = 270f, [PartyRole.MeleeDpsA] = 270f,
            [PartyRole.ShieldHealer] = 90f, [PartyRole.MeleeDpsB] = 90f,
        };
        void SwapInto(PartyRole role, float target)
        {
            var other = members.First(r => r != role && card[r] == target);
            (card[role], card[other]) = (target, card[role]);
        }
        var eastWest = preys.Where(r => card[r] is 90f or 270f).ToList();
        var northSouth = preys.Where(r => card[r] is 0f or 180f).ToList();
        if (eastWest.Count == 1) SwapInto(eastWest[0], card[northSouth[0]] == 0f ? 180f : 0f);
        if (eastWest.Count == 2)
        {
            SwapInto(eastWest.First(r => card[r] == 270f), 0f);
            SwapInto(eastWest.First(r => card[r] == 90f), 180f);
        }
        Cardinal = card;

        var outer = new Dictionary<float, IReadOnlyList<float>>();
        foreach (var c in new[] { 0f, 90f, 180f, 270f })
        {
            var count = rng.Next(100) < 45 ? 2 : 1;
            outer[c] = rng.Shuffle(new[] { -30f, 0f, 30f }).Take(count).OrderBy(o => o).Select(o => Norm(c + o)).ToList();
        }
        OuterTowers = outer;
        InnerTowers = rng.Shuffle(new[] { 45f, 135f, 225f, 315f }).Take(outer.Values.Count(v => v.Count == 1)).ToList();
    }

    public bool IsMeteorRole(PartyRole role) => IsSupport(role) == PreyAreSupports;

    public PartyRole MeteorRoleAt(float cardinal) => Cardinal.First(kv => kv.Value == cardinal && IsMeteorRole(kv.Key)).Key;

    public PartyRole OtherRoleAt(float cardinal) => Cardinal.First(kv => kv.Value == cardinal && !IsMeteorRole(kv.Key)).Key;
}
