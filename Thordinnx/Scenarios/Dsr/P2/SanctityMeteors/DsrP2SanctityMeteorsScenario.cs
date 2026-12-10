using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.EnemyActions;
using Thordinnx.Core.Game;
using Thordinnx.Core.Game.Ai;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Scenarios.Dsr.DsrConstants;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;
using Actions = Thordinnx.Scenarios.Dsr.DsrActions;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityMeteors;

// DSR P2 Sanctity of the Ward, second half: Heavens' Stake fire circles and edge donut with Hiemal
// Storm on four players, eight Conviction towers while the two Prey drop seven Holy Comets each, then
// eight wall towers under Ser Grinnaux's Faith Unmoving knockback.
public sealed class DsrP2SanctityMeteorsScenario : IScenario
{
    public string Name => "Sanctity of the Ward: Meteors";
    public IPhase Phase => DsrZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityMeteorsLpduAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityMeteorsSettingsWindow settingsWindow = new();

    private const float FireReach = 6f;
    private const float IceReach = 3f;
    public const float MeteorGap = 5f;
    // The puddles fade before the second towers, so the inside players can ride the knockback.
    private const float PuddlesLast = 16.5f;
    private static readonly float[] Intercardinals = [45f, 135f, 225f, 315f];

    // A puddle that keeps burning: the long cast's telegraph is its look, the reach decides who it kills.
    private static readonly EnemyAction FirePuddle = new(P2Ids.CircleSix)
    {
        Cast = new() { AnimationLock = 0.6f, CastSecondsOverride = PuddlesLast },
        Area = new() { AdjustTargets = Targets.Nobody },
    };

    private static readonly EnemyAction IcePuddle = new(P2Ids.DimensionalCollapse + 1)
    {
        Cast = new() { AnimationLock = 0.6f, CastSecondsOverride = PuddlesLast - 0.6f },
        Area = new() { AdjustTargets = Targets.Nobody },
    };

    private SimWorld world = null!;
    private DsrP2SanctityMeteorsState state = null!;
    private SimEnemy? haumeric, noudenet, charibert, grinnaux;
    private readonly List<(Vector3 At, float Reach, string Why)> puddles = new();
    private readonly List<Vector3> meteors = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2SanctityMeteorsState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        puddles.Clear();
        meteors.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2SanctityMeteorsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => P2Floor.Apply(world));
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(0.50f, () => Appear([haumeric, noudenet, charibert]));
        world.Events.Add(1.00f, MarkPrey);
        world.Events.Add(1.00f, () => noudenet?.Cast(P2Ids.HolyComet, animationLock: 2.1f));
        world.Events.Add(1.00f, () => haumeric?.Cast(P2Ids.HiemalStorm, animationLock: 2.1f));
        world.Events.Add(4.00f, HeavensStake);
        world.Events.Add(6.50f, () => charibert?.CastFromHelper(P2Actions.HeavensStakeDonut));
        world.Events.Add(9.00f, HiemalStorm);
        world.Events.Add(9.20f, FirePuddles);
        world.Events.Add(10.30f, FirstTowers);
        for (var k = 0; k < 7; k++)
            world.Events.Add(16.5f + 1.5f * k, HolyComet);
        world.Events.Add(22.50f, SecondTowers);
        world.Events.Add(24.00f, () => Appear([grinnaux]));
        world.Events.Add(25.70f, () => puddles.Clear());
        world.Events.Add(26.00f, () => grinnaux?.Cast(P2Actions.FaithUnmoving));
        world.Events.Add(33.00f, () => Leave([haumeric, noudenet, charibert, grinnaux]));
    }

    public void OnActionResolved(ActionResolved resolved) =>
        Towers.ResolveTower(world, resolved, P2Ids.ConvictionTower, P2Actions.EternalConviction, minSoakers: 1);

    public void Tick(float delta, float elapsed) => BurnWhoeverStandsInAPuddle();

    private void SpawnActors()
    {
        haumeric = Knight(BNpcBaseId.SerCharibert, P2Ids.SerHaumericName, 0, Appearance.SerCharibert, At(3f, 300f));
        noudenet = Knight(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, At(3f, 60f));
        charibert = Knight(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, At(3f, 180f));
        grinnaux = Knight(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, Vector3.Zero);
    }

    private SimEnemy? Knight(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance? appearance, Vector3 at)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: Facing(at, At(1f, 180f)),
            LayoutId: layoutId,
            Appearance: appearance));

    private static void Appear(IEnumerable<SimEnemy?> knights)
    {
        foreach (var knight in knights)
        {
            knight?.PlayActionTimeline(TimelineId.KnightAppears);
            knight?.SetVisibleInEnemyList(true);
        }
    }

    private static void Leave(IEnumerable<SimEnemy?> knights)
    {
        foreach (var knight in knights)
        {
            knight?.SetVisibleInEnemyList(false);
            knight?.PlayActionTimeline(TimelineId.KnightLeaves);
        }
    }

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } m && m.IsAlive() ? m : null;

    private void MarkPrey()
    {
        foreach (var role in state.Preys) Living(role)?.AttachLockonVfx(P2Ids.PreyMarker);
    }

    private void HeavensStake()
    {
        foreach (var bearing in Intercardinals)
            charibert?.CastFromHelper(P2Actions.HeavensStake, at: new Placement(At(12f, bearing), 0f));
    }

    private void HiemalStorm()
    {
        foreach (var role in state.IceTargets)
            if (Living(role) is { } target)
            {
                var spot = target.Position with { Y = 0f };
                haumeric?.CastFromHelper(P2Actions.HiemalStorm, target, at: target.Placement());
                world.Events.Add(0.6f, () =>
                {
                    haumeric?.CastFromHelper(IcePuddle, at: new Placement(spot, 0f));
                    world.Events.Add(1.5f, () => puddles.Add((spot, IceReach, "stood in an ice puddle (Frostbite); leave your pair's ice spot as it drops")));
                });
            }
    }

    private void FirePuddles()
    {
        foreach (var bearing in Intercardinals)
        {
            var spot = At(12f, bearing);
            charibert?.CastFromHelper(FirePuddle, at: new Placement(spot, 0f));
            world.Events.Add(0.4f, () => puddles.Add((spot, FireReach, "stood in a fire puddle (Burns); path around the intercardinals")));
        }
    }

    private void FirstTowers()
    {
        foreach (var (_, bearings) in state.OuterTowers)
            foreach (var bearing in bearings)
                noudenet?.CastFromHelper(P2Actions.ConvictionTowerShort, at: new Placement(At(DsrP2SanctityMeteorsState.OuterRadius, bearing), 0f));
        foreach (var bearing in state.InnerTowers)
            noudenet?.CastFromHelper(P2Actions.ConvictionTowerShort, at: new Placement(At(DsrP2SanctityMeteorsState.InnerRadius, bearing), 0f));
    }

    private void SecondTowers()
    {
        foreach (var point in Enumerable.Range(0, 8))
            noudenet?.CastFromHelper(P2Actions.ConvictionTowerSecond, at: new Placement(At(DsrP2SanctityMeteorsState.OuterRadius, point * 45f), 0f));
    }

    private void HolyComet()
    {
        foreach (var role in state.Preys)
        {
            if (Living(role) is not { } prey) continue;
            var spot = prey.Position with { Y = 0f };
            if (meteors.Any(m => Vector3.Distance(m, spot) < MeteorGap))
                noudenet?.CastFromHelper(P2Actions.HolyImpact, at: new Placement(spot, 0f));
            else
                noudenet?.CastFromHelper(P2Actions.HolyComet, at: new Placement(spot, 0f));
            meteors.Add(spot);
        }
    }

    // Burns and Frostbite both kill on their first tick.
    private void BurnWhoeverStandsInAPuddle()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            foreach (var (at, reach, why) in puddles)
                if (Vector3.Distance(member.Position with { Y = 0f }, at) <= reach)
                {
                    member.AddStatus(StatusId.Burns, 30f);
                    member.DieOfStatus(StatusId.Burns, why);
                    break;
                }
    }
}
