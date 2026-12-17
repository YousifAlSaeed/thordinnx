using System;
using System.Numerics;
using Thordinnx.Core.EnemyActions;
using Thordinnx.Core.Game;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Core.EnemyActions.Distribution;
using static Thordinnx.Core.EnemyActions.EnemyActionEffects;
using static Thordinnx.Core.EnemyActions.Targets;
using static Thordinnx.Core.EnemyActions.Severity;
using static Thordinnx.Scenarios.Dsr.DsrConstants;

namespace Thordinnx.Scenarios.Dsr.P2;

// King Thordan's phase: the ids and actions every P2 scenario shares.
public static class P2Ids
{
    public const uint AscalonsMercyConcealed = 0x63C8;
    public const uint AscalonsMercyConcealedHit = 0x63C9;
    public const uint AscalonsMight = 0x63C5;
    public const uint StrengthOfTheWard = 0x63D3;
    public const uint SpiralThrust = 0x63D4;
    public const uint DimensionalCollapse = 0x63DB;
    public const uint SkywardLeap = 0x63DD;
    public const uint Conviction = 0x63DE;
    public const uint ConvictionTower = 0x63DF;
    public const uint EternalConviction = 0x63E0;
    public const uint DragonsRage = 0x63CE;
    public const uint DragonsRageHit = 0x63CF;
    public const uint HolyShieldBash = 0x62D1;
    public const uint HeavenlyHeel = 0x63C7;
    public const uint SanctityOfTheWard = 0x63E1;
    public const uint SacredSever = 0x63E3;
    public const uint ShiningBlade = 0x63E2;
    public const uint BrightFlare = 0x62CF;
    public const uint HiemalStorm = 0x63E6;
    public const uint HiemalStormHit = 0x63E7;
    public const uint HolyComet = 0x63E8;
    public const uint HolyCometHit = 0x63E9;
    public const uint HolyImpact = 0x63EA;
    public const uint UltimateEnd = 0x63BD;
    public const uint UltimateEndHit = 0x63BE;
    public const uint BroadSwingRight = 0x63C0;
    public const uint BroadSwingLeft = 0x63C1;
    public const uint BroadSwingHit = 0x63C2;
    public const uint AethericBurst = 0x63C3;
    // Stand-ins with the right footprint where the real action's area doesn't draw a usable telegraph.
    public const uint CircleSix = 0x62DB;
    public const uint CircleEight = 0x63E5;
    public const uint CircleFive = 0x63CD;

    public const uint SerAdelphelName = 3634;
    public const uint SerJanlenouxName = 3635;
    public const uint SerHermenostName = 3640;
    public const uint SerHaumericName = 3643;

    // Their own bodies. Their gear is in P2Appearance: these models draw nothing without it.
    public const uint SerAdelphelBase = 12601;
    public const uint SerJanlenouxBase = 12632;
    public const uint SerHermenostBase = 12636;
    public const uint SerHaumericBase = 12638;

    public const ushort HolyShieldBashTether = 0x54;
    public const uint DiveMarker = 0x14A;
    public const uint PreyMarker = 0x11D;
    public const uint SwordOne = 0x32;
    public const uint SwordTwo = 0x33;
    public const uint SanctityTowerFirst = 0x737C;
    public const uint SanctityTowerSecond = 0x6FEB;
    public const uint SanctityConviction = 0x737B;
    public const uint SanctityConvictionSecond = 0x6FEA;
    public const uint HeavensStake = 0x6FAE;
    public const uint HeavensStakeFire = 0x6FAF;
    public const uint HeavensStakeDonut = 0x6FB0;
    public const uint BrightsphereBase = 13070;
    public const uint BrightsphereName = 4385;
    public const uint HolyCometBase = 12591;
    public const uint HolyCometName = 11321;
}

// The gear each knight's BNpc row carries (NpcEquip), as the spawn packet sends it.
public static class P2Appearance
{
    public static readonly NpcAppearance SerAdelphel = new(MainHand: 0x4003700C9, OffHand: 0x4001F0065, Equipment: [0x20001, 0x20001, 0x0, 0x20001]);
    public static readonly NpcAppearance SerJanlenoux = new(MainHand: 0x4003900C9, OffHand: 0x4001F0065, Equipment: [0x30001, 0x30001, 0x0, 0x30001]);
    public static readonly NpcAppearance SerHermenost = new(MainHand: 0x400150191, Equipment: [0x20002, 0x20002, 0x0, 0x50001]);
    public static readonly NpcAppearance SerHaumeric = new(MainHand: 0x300240321, Equipment: [0x20004, 0x20004, 0x0, 0xB0001]);
}

public static class P2Actions
{
    // UNVERIFIED: the half-angle; the cones are narrow enough that a sidestep of a few yalms clears them.
    public static readonly EnemyAction AscalonsMercyConcealedHit = new(P2Ids.AscalonsMercyConcealedHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 12f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "in an Ascalon's Mercy Concealed cone; they snapshot where everyone stands as the bar ends, so sidestep after it",
    };

    public static readonly EnemyAction AscalonsMight = new(P2Ids.AscalonsMight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [On(OnlyCastTarget, Damage(TankBuster)), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "in front of Thordan for Ascalon's Might; only the main tank stands there",
    };

    public static readonly EnemyAction SpiralThrust = new(P2Ids.SpiralThrust)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "in a Spiral Thrust charge; the safe line has no knight at either end (G1 its number, G2 its letter)",
    };

    // UNVERIFIED: the footprint. The real puddle (63DC) grows past its sheet radius of 3; this stand-in is the
    // size it reaches.
    public static readonly EnemyAction DimensionalCollapse = new(P2Ids.CircleEight)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 8.7f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "in a Dimensional Collapse puddle; the safe wall spots are Thordan's and the other three around him",
    };

    public static readonly EnemyAction DimensionalCollapseInner = DimensionalCollapse with { ActionId = P2Ids.CircleSix };

    public static readonly EnemyAction SkywardLeap = new(P2Ids.SkywardLeap)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            On(OnlyCastTarget, Damage(), ApplyStatus(StatusId.MagicVulnerabilityUp, 12f, amplitude: 3000)),
            On(ExceptCastTarget, Damage(Lethal)),
        ],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "clipped by Skyward Leap; dive markers each take a different free wall spot away from everyone",
    };

    public static readonly EnemyAction DragonsRage = new(P2Ids.DragonsRageHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Stack(3))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "The Dragon's Rage had too few under it; unmarked non-tanks stack under Thordan",
    };

    // A red circle of an action's own size, cast for as long as a puddle lasts so you can see its
    // real reach. Does nothing when the bar ends.
    public static EnemyAction PuddleReach(uint circleActionId, float seconds) => new(circleActionId)
    {
        Cast = new() { AnimationLock = 0.1f, CastSecondsOverride = seconds },
    };

    public static readonly EnemyAction HolyShieldBash = new(P2Ids.HolyShieldBash)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [On(OnlyCastTarget, Damage(TankBuster)), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Holy Shield Bash; a tank takes each tether and stands away from the party",
    };

    public static readonly EnemyAction ConvictionTower = new(P2Ids.ConvictionTower)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 10.7f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction ConvictionTowerShort = ConvictionTower with { ActionId = P2Ids.SanctityTowerFirst, Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 11.7f } };

    public static readonly EnemyAction ConvictionTowerSecond = ConvictionTower with { ActionId = P2Ids.SanctityTowerSecond, Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 10.7f } };

    public static readonly EnemyAction EternalConviction = new(P2Ids.EternalConviction)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a tower went unsoaked",
    };

    public static readonly EnemyAction SacredSever = new(P2Ids.SacredSever)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Stack(3))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Sacred Sever had too few under it; each side needs four (swap with your role partner)",
    };

    // Stand-in footprint: a 6y circle, with the fuse the orbs burn for.
    // Each Brightsphere casts it on itself a moment after it lands.
    public static readonly EnemyAction BrightFlare = new(P2Ids.BrightFlare)
    {
        Cast = new() { AnimationLock = 0.6f, CastSecondsOverride = 0.7f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.28f },
        DeathExplanation = "in a Brightflare orb; wait for the orb in front of you to go off, then step into it",
    };

    public static readonly EnemyAction HiemalStorm = new(P2Ids.HiemalStormHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Exactly(2))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Hiemal Storm takes exactly two: stand with your cardinal partner, away from the other pairs",
    };

    public static readonly EnemyAction HeavensStake = new(P2Ids.HeavensStakeFire)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 7.2f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "in a Heavens' Stake fire circle; pairs stand on the cardinals",
    };

    // UNVERIFIED: the inner radius; the pairs stand about 10y out and the second towers at 18y.
    public static readonly EnemyAction HeavensStakeDonut = new(P2Ids.HeavensStakeDonut)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 7.2f },
        Area = new() { Size = 18.5f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "in the Heavens' Stake fire donut at the edge; stand about halfway out",
    };

    public static readonly EnemyAction HolyComet = new(P2Ids.HolyCometHit)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(Harmless)],
        Timing = new() { ImpactDelay = 0.5f },
    };

    public static readonly EnemyAction HolyImpact = new(P2Ids.HolyImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "two meteors landed too close (Holy Impact); Prey run clockwise along the wall at a steady pace",
    };

    // Arm's Length and Surecast stop it here, unlike P5's.
    public static readonly EnemyAction FaithUnmoving = new(ActionId.FaithUnmoving)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Knockback(KnockbackId.FaithUnmoving, knockbackDelay: 0.54f, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.92f },
    };

    public static readonly EnemyAction UltimateEnd = new(P2Ids.UltimateEndHit)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction BroadSwing = new(P2Ids.BroadSwingHit)
    {
        Cast = new() { AnimationLock = 0.6f },
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "hit by Broad Swing; stand behind Thordan, then step into the side his first swing hit",
    };
}

// Scenario-local placement helpers, in compass degrees (0 = north, clockwise) and yalms from the centre.
public static class P2Geo
{
    public const float Wall = 19.5f;

    public static Vector3 At(float radius, float degrees) => Compass.AtBearing(degrees * MathF.PI / 180f, radius);

    public static Vector2 At2(float radius, float degrees)
    {
        var p = At(radius, degrees);
        return new Vector2(p.X, p.Z);
    }

    public static float Norm(float degrees) => ((degrees % 360f) + 360f) % 360f;

    public static float DegreesOf(Vector3 p) => Norm(Compass.BearingOf(p) * 180f / MathF.PI);

    public static Placement Facing(Vector3 at, Vector3 toward) => new Placement(at, 0f).Face(toward);

    public static Vector2 Form(int i, float radius = 0.9f) => At2(radius, (i % 4) * 90f + 45f);

    // LPDU light parties.
    public static int Group(PartyRole role) => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? 1 : 2;

    public static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    public static bool IsSupport(PartyRole role) => (int)role <= (int)PartyRole.ShieldHealer;

    public static PartyRole Partner(PartyRole role) => role switch
    {
        PartyRole.MainTank => PartyRole.OffTank,
        PartyRole.OffTank => PartyRole.MainTank,
        PartyRole.RegenHealer => PartyRole.ShieldHealer,
        PartyRole.ShieldHealer => PartyRole.RegenHealer,
        PartyRole.MeleeDpsA => PartyRole.MeleeDpsB,
        PartyRole.MeleeDpsB => PartyRole.MeleeDpsA,
        PartyRole.PhysRangedDps => PartyRole.CasterDps,
        _ => PartyRole.PhysRangedDps,
    };

    // H1 > H2 > M1 > M2 > R1 > R2, the non-tank order the strat uses for left / middle / right.
    public static readonly PartyRole[] NonTankPriority =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];
}
