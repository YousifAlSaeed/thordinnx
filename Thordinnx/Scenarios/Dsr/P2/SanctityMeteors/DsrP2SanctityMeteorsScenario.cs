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

    // UNVERIFIED: both reaches. The fire puddle must be under 6y: inner towers stand 6y from it.
    private const float FireReach = 3.5f;
    private const float IceReach = 3.5f;
    public const float MeteorGap = 5f;
    public static readonly float[] MeteorDrops = [13.90f, 15.25f, 16.65f, 18.00f, 19.40f, 20.80f, 22.20f];
    // The puddles fade before the second towers, so the inside players can ride the knockback.
    private const float PuddlesLast = 10.5f;
    private static readonly float[] Intercardinals = [45f, 135f, 225f, 315f];

    private SimWorld world = null!;
    private DsrP2SanctityMeteorsState state = null!;
    private SimEnemy? haumeric, noudenet, charibert, grinnaux, hermenost;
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
        world.Events.Add(0.50f, () => Appear([haumeric, noudenet, charibert, hermenost]));
        world.Events.Add(1.00f, MarkPrey);
        world.Events.Add(1.05f, () => noudenet?.Cast(P2Ids.HolyComet, animationLock: 2.1f));
        world.Events.Add(1.05f, () => hermenost?.Cast(P2Ids.SanctityConviction, animationLock: 2.1f));
        world.Events.Add(1.05f, FirstTowers);
        world.Events.Add(1.14f, () => charibert?.Cast(P2Ids.HeavensStake, animationLock: 2.1f));
        world.Events.Add(1.14f, HeavensStake);
        world.Events.Add(1.18f, () => haumeric?.Cast(P2Ids.HiemalStorm, animationLock: 2.1f));
        world.Events.Add(8.26f, HiemalStorm);
        world.Events.Add(8.70f, FirePuddles);
        for (var k = 0; k < 7; k++)
            world.Events.Add(MeteorDrops[k], HolyComet);
        world.Events.Add(15.40f, () => hermenost?.Cast(P2Ids.SanctityConvictionSecond, animationLock: 2.1f));
        world.Events.Add(15.40f, SecondTowers);
        world.Events.Add(18.50f, () => Appear([grinnaux]));
        world.Events.Add(19.40f, () => puddles.Clear());
        world.Events.Add(19.46f, () => grinnaux?.Cast(P2Actions.FaithUnmoving));
        world.Events.Add(28.00f, () => Leave([haumeric, noudenet, charibert, grinnaux, hermenost]));
    }

    public void OnActionResolved(ActionResolved resolved) =>
        Towers.ResolveTower(world, resolved, P2Ids.ConvictionTower, P2Actions.EternalConviction, minSoakers: 1);

    public void Tick(float delta, float elapsed) => BurnWhoeverStandsInAPuddle();

    private void SpawnActors()
    {
        haumeric = Knight(P2Ids.SerHaumericBase, P2Ids.SerHaumericName, 0, null, At(3f, 300f));
        noudenet = Knight(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, At(3f, 60f));
        charibert = Knight(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, At(3f, 180f));
        grinnaux = Knight(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, Vector3.Zero);
        hermenost = Knight(P2Ids.SerHermenostBase, P2Ids.SerHermenostName, 0, P2Appearance.SerHermenost, At(6f, 180f));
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
        charibert?.CastFromHelper(P2Actions.HeavensStakeDonut, at: new Placement(Vector3.Zero, 0f));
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
                    LayPuddle(EObjId.WingsOfSalvationPuddle, spot);
                    world.Events.Add(1.0f, () => puddles.Add((spot, IceReach, "stood in an ice puddle (Frostbite); leave your pair's ice spot as it drops")));
                });
            }
    }

    private void FirePuddles()
    {
        foreach (var bearing in Intercardinals)
        {
            var spot = At(12f, bearing);
            LayPuddle(EObjId.LiquidHeavenPuddle, spot);
            world.Events.Add(0.4f, () => puddles.Add((spot, FireReach, "stood in a fire puddle (Burns); path around the intercardinals")));
        }
    }

    // Stand-in looks: DSR's own ground puddles from later in the fight.
    private void LayPuddle(uint eobj, Vector3 spot)
    {
        var index = (uint)world.Children.OfType<SimEventObject>().Count();
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = eobj,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + index) << 16 | 3,
            }) is { } puddle)
            world.Events.Add(PuddlesLast, () => { puddle.DirectorEObjMod(7); world.Events.Add(3.4f, puddle.Despawn); });
    }

    private void FirstTowers()
    {
        foreach (var (_, bearings) in state.OuterTowers)
            foreach (var bearing in bearings)
                hermenost?.CastFromHelper(P2Actions.ConvictionTowerShort, at: new Placement(At(DsrP2SanctityMeteorsState.OuterRadius, bearing), 0f));
        foreach (var bearing in state.InnerTowers)
            hermenost?.CastFromHelper(P2Actions.ConvictionTowerShort, at: new Placement(At(DsrP2SanctityMeteorsState.InnerRadius, bearing), 0f));
    }

    private void SecondTowers()
    {
        foreach (var point in Enumerable.Range(0, 8))
            hermenost?.CastFromHelper(P2Actions.ConvictionTowerSecond, at: new Placement(At(DsrP2SanctityMeteorsState.OuterRadius, point * 45f), 0f));
    }

    private void HolyComet()
    {
        foreach (var role in state.Preys)
        {
            if (Living(role) is not { } prey) continue;
            var spot = prey.Position with { Y = 0f };
            var tooClose = meteors.Any(m => Vector3.Distance(m, spot) < MeteorGap);
            meteors.Add(spot);
            var comet = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: P2Ids.HolyCometBase,
                NameId: P2Ids.HolyCometName,
                Level: Level,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(spot, 0f)));
            world.Events.Add(0.5f, () =>
            {
                if (tooClose) comet?.Cast(P2Actions.HolyImpact);
                else comet?.Cast(P2Actions.HolyComet);
            });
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
