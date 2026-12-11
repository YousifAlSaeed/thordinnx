using System.Collections.Generic;
using System.Linq;
using Thordinnx.Core.Game.Party;

namespace Thordinnx.Scenarios.Dsr.P2.Strength;

public enum StrengthPick
{
    DiveMarker,
    NoMarker,
}

// The safe line is one of the four through the centre; the three dragoons each stand at one end of
// another. Thordan lands on any of the eight spots, three non-tanks get dive markers, two of the
// other three start holding the paladins' tethers and one of them takes The Dragon's Rage.
public sealed class DsrP2StrengthState
{
    public int SafeLine { get; }
    public IReadOnlyList<float> KnightBearings { get; }
    public float Thordan { get; }
    public IReadOnlyList<PartyRole> Divers { get; }
    public IReadOnlyList<PartyRole> Stackers { get; }
    public IReadOnlyList<PartyRole> TetherSeeds { get; }
    public PartyRole Rage { get; }
    // Ser Guerrique stands 7y out on a cardinal; Heavy Impact's rings spread from him.
    public float Guerrique { get; }

    public DsrP2StrengthState(Rng rng, PartyRole playerRole, DsrP2StrengthStateOverrides overrides)
    {
        SafeLine = overrides.SafeLine ?? rng.Next(4);
        KnightBearings = Enumerable.Range(0, 4).Where(l => l != SafeLine)
            .Select(l => P2Geo.Norm(l * 45f + (rng.NextBool() ? 0f : 180f))).ToList();
        Thordan = (overrides.Thordan?.RadiansFromNorth ?? rng.NextDirection().RadiansFromNorth) * 180f / System.MathF.PI;

        var forced = overrides.Pick.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        var order = rng.Shuffle(P2Geo.NonTankPriority).ToList();
        var dive = order.Where(r => forced.TryGetValue(r, out var v) && v == StrengthPick.DiveMarker).ToList();
        foreach (var r in order)
            if (dive.Count < 3 && !dive.Contains(r) && !(forced.TryGetValue(r, out var v) && v == StrengthPick.NoMarker)) dive.Add(r);
        foreach (var r in order)
            if (dive.Count < 3 && !dive.Contains(r)) dive.Add(r);
        Divers = P2Geo.NonTankPriority.Where(dive.Contains).ToList();
        Stackers = P2Geo.NonTankPriority.Where(r => !dive.Contains(r)).ToList();
        var seeds = rng.Shuffle(Stackers).ToList();
        TetherSeeds = [seeds[0], seeds[1]];
        Rage = rng.NextObj(Stackers.ToArray());
        Guerrique = rng.Next(4) * 90f;
        PaladinsSwapped = rng.NextBool();
    }

    // The paladins stand 10y out at 120° either side of Thordan's landing spot; which one takes which
    // side changes pull to pull.
    public bool PaladinsSwapped { get; }
    public float AdelphelBearing => P2Geo.Norm(Thordan + (PaladinsSwapped ? -120f : 120f));
    public float JanlenouxBearing => P2Geo.Norm(Thordan + (PaladinsSwapped ? 120f : -120f));

    public float LetterBearing => SafeLine * 45f;
    public float NumberBearing => P2Geo.Norm(SafeLine * 45f + 180f);
    public bool IsDiver(PartyRole role) => Divers.Contains(role);
}
