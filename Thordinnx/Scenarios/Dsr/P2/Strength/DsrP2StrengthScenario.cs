using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Thordinnx.Core.Game;
using Thordinnx.Core.Game.Ai;
using Thordinnx.Core.Game.Party;
using Thordinnx.Core.SimObjects;
using static Thordinnx.Scenarios.Dsr.DsrConstants;
using static Thordinnx.Scenarios.Dsr.P2.P2Geo;
using Actions = Thordinnx.Scenarios.Dsr.DsrActions;

namespace Thordinnx.Scenarios.Dsr.P2.Strength;

// DSR P2 from the pull to Heavenly Heel: Ascalon's Mercy Concealed and Ascalon's Might, Strength of the
// Ward's dragoon charges with Lightning Storm and Heavy Impact, a second Mercy, then Thordan at the
// wall with dive markers, the paladins' Holy Shield Bash tethers, The Dragon's Rage, Dimensional
// Collapse and the six Conviction towers, and Ancient Quaga.
public sealed class DsrP2StrengthScenario : IScenario
{
    public string Name => "Strength of the Ward";
    public IPhase Phase => DsrZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2StrengthLpduAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2StrengthSettingsWindow settingsWindow = new();

    private SimWorld world = null!;
    private DsrP2StrengthState state = null!;
    private SimEnemy? thordan, ignasse, vellguine, paulecrain, guerrique, adelphel, janlenoux, hermenost;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2StrengthState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2StrengthState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => P2Floor.Apply(world));
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(3.50f, () => thordan?.Cast(P2Ids.AscalonsMercyConcealed, animationLock: 2.1f));
        world.Events.Add(6.30f, AscalonsMercyConcealed);
        world.Events.Add(8.60f, AscalonsMight);
        world.Events.Add(10.00f, () => thordan?.Cast(P2Ids.StrengthOfTheWard, animationLock: 3.1f));
        world.Events.Add(14.00f, () => thordan?.SetTargetable(false));
        world.Events.Add(14.05f, () => thordan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(14.50f, DragoonsTakeTheirLines);
        world.Events.Add(16.20f, SpiralThrust);
        world.Events.Add(16.20f, () => thordan?.Cast(ActionId.LightningStorm, animationLock: 2.1f));
        world.Events.Add(16.20f, () => guerrique?.Cast(ActionId.HeavyImpact, animationLock: 3.1f));
        world.Events.Add(16.20f, () => guerrique?.CastFromHelper(Actions.HeavyImpactHit));
        world.Events.Add(22.35f, LightningStorm);
        world.Events.Add(24.13f, () => HeavyImpactRing(0));
        world.Events.Add(25.50f, () => Leave([ignasse, vellguine, paulecrain]));
        world.Events.Add(26.00f, () => HeavyImpactRing(1));
        world.Events.Add(27.00f, ThordanReturnsToTheMiddle);
        world.Events.Add(27.50f, () => thordan?.Cast(P2Ids.AscalonsMercyConcealed, animationLock: 2.1f));
        world.Events.Add(27.87f, () => HeavyImpactRing(2));
        world.Events.Add(29.77f, () => HeavyImpactRing(3));
        world.Events.Add(30.30f, () => Leave([guerrique]));
        world.Events.Add(30.80f, AscalonsMercyConcealed);
        world.Events.Add(33.50f, ThordanLeapsToTheWall);
        world.Events.Add(33.60f, KnightsForTheSecondHalf);
        world.Events.Add(33.70f, MarkDivers);
        world.Events.Add(33.70f, TetherThePaladins);
        world.Events.Add(33.80f, DimensionalCollapse);
        world.Events.Add(37.60f, () => thordan?.Cast(P2Ids.DragonsRage, animationLock: 2.1f));
        world.Events.Add(38.00f, () => hermenost?.Cast(P2Ids.Conviction, animationLock: 2.1f));
        world.Events.Add(38.60f, RaiseTowers);
        world.Events.Add(42.30f, DragonsRage);
        world.Events.Add(42.30f, SkywardLeap);
        world.Events.Add(42.50f, HolyShieldBash);
        world.Events.Add(47.50f, () => Leave([adelphel, janlenoux, hermenost, ignasse, vellguine, paulecrain]));
        world.Events.Add(48.00f, ThordanReturnsToTheMiddle);
        world.Events.Add(48.50f, () => thordan?.Cast(Actions.AncientQuaga));
        world.Events.Add(55.00f, () => thordan?.Cast(P2Ids.HeavenlyHeel, animationLock: 2.1f));
    }

    public void OnActionResolved(ActionResolved resolved) =>
        Towers.ResolveTower(world, resolved, P2Ids.ConvictionTower, P2Actions.EternalConviction, minSoakers: 1);

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            AnimationState: 0x11));
        ignasse = Knight(BNpcBaseId.SerIgnasse, BNpcNameId.SerIgnasse, LayoutId.SerIgnasse, Appearance.SerIgnasse);
        vellguine = Knight(BNpcBaseId.SerVellguine, BNpcNameId.SerVellguine, LayoutId.SerVellguine, Appearance.SerVellguine);
        paulecrain = Knight(BNpcBaseId.SerPaulecrain, BNpcNameId.SerPaulecrain, LayoutId.SerPaulecrain, Appearance.SerPaulecrain);
        guerrique = Knight(BNpcBaseId.SerGuerrique, BNpcNameId.SerGuerrique, LayoutId.SerGuerrique, Appearance.SerGuerrique);
        // Placeholder models: the paladins and Ser Hermenost wear other knights' bodies under their own names.
        adelphel = Knight(BNpcBaseId.SerCharibert, P2Ids.SerAdelphelName, 0, Appearance.SerCharibert);
        janlenoux = Knight(BNpcBaseId.SerGrinnaux, P2Ids.SerJanlenouxName, 0, Appearance.SerGrinnaux);
        hermenost = Knight(BNpcBaseId.SerNoudenet, P2Ids.SerHermenostName, 0, Appearance.SerNoudenet);
    }

    private SimEnemy? Knight(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance? appearance)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(0f, 0f, -30f), 0f),
            LayoutId: layoutId,
            Appearance: appearance));

    private static void Appear(SimEnemy? knight, Vector3 at, Vector3 facing)
    {
        if (knight == null) return;
        knight.TeleportTo(Facing(at, facing));
        knight.PlayActionTimeline(TimelineId.KnightAppears);
        knight.SetVisibleInEnemyList(true);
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

    private IEnumerable<SimCharacter> LivingMembers() => world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList();

    private void AscalonsMercyConcealed()
    {
        var centre = thordan?.Placement() ?? new Placement(Vector3.Zero, MathF.PI);
        foreach (var member in LivingMembers())
            thordan?.CastFromHelper(P2Actions.AscalonsMercyConcealedHit, at: centre.Face(member.Position));
    }

    private void AscalonsMight()
    {
        if (Living(PartyRole.MainTank) is { } mt) thordan?.Cast(P2Actions.AscalonsMight, mt);
    }

    private void DragoonsTakeTheirLines()
    {
        var dragoons = new[] { ignasse, vellguine, paulecrain };
        for (var i = 0; i < dragoons.Length; i++)
            Appear(dragoons[i], At(22f, state.KnightBearings[i]), Vector3.Zero);
        Appear(guerrique, Vector3.Zero, At(1f, 180f));
    }

    private void SpiralThrust()
    {
        foreach (var dragoon in new[] { ignasse, vellguine, paulecrain })
            dragoon?.Cast(P2Actions.SpiralThrust);
    }

    private void LightningStorm()
    {
        foreach (var member in LivingMembers())
            thordan?.CastFromHelper(Actions.LightningStormHit, originator: member);
    }

    private void HeavyImpactRing(int ring) => guerrique?.CastFromHelper(Actions.HeavyImpactRings[ring]);

    private void ThordanReturnsToTheMiddle()
    {
        thordan?.TeleportTo(new Placement(Vector3.Zero, MathF.PI));
        thordan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        thordan?.SetTargetable(true);
    }

    private void ThordanLeapsToTheWall()
    {
        thordan?.SetTargetable(false);
        thordan?.TeleportTo(Facing(At(21f, state.Thordan), Vector3.Zero));
        thordan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void KnightsForTheSecondHalf()
    {
        Appear(adelphel, At(2.6f, state.Thordan + 150f), At(10f, state.Thordan));
        Appear(janlenoux, At(2.6f, state.Thordan + 210f), At(10f, state.Thordan));
        Appear(hermenost, At(4f, state.Thordan + 180f), Vector3.Zero);
        var dragoons = new[] { ignasse, vellguine, paulecrain };
        for (var i = 0; i < dragoons.Length; i++)
            dragoons[i]?.TeleportTo(new Placement(new Vector3(0f, 0f, -40f), 0f));
    }

    private void MarkDivers()
    {
        foreach (var role in state.Divers)
            Living(role)?.AttachLockonVfx(LockonId.SkywardLeap);
    }

    private void TetherThePaladins()
    {
        if (Living(state.TetherSeeds[0]) is { } a) world.Tether(adelphel, End.Passable(a), P2Ids.HolyShieldBashTether);
        if (Living(state.TetherSeeds[1]) is { } b) world.Tether(janlenoux, End.Passable(b), P2Ids.HolyShieldBashTether);
    }

    private void DimensionalCollapse()
    {
        foreach (var offset in new[] { 60f, -60f, 150f, -150f })
            hermenost?.CastFromHelper(P2Actions.DimensionalCollapse, at: new Placement(At(17f, state.Thordan + offset), 0f));
        foreach (var offset in new[] { 0f, 90f, 180f, 270f })
            hermenost?.CastFromHelper(P2Actions.DimensionalCollapseInner, at: new Placement(At(7f, state.Thordan + offset), 0f));
    }

    private void RaiseTowers()
    {
        foreach (var bearing in DsrP2StrengthTowers.All(state.Thordan))
            hermenost?.CastFromHelper(P2Actions.ConvictionTower, at: new Placement(bearing, 0f));
    }

    private void DragonsRage()
    {
        if (Living(state.Rage) is { } target) thordan?.CastFromHelper(P2Actions.DragonsRage, target, at: target.Placement());
    }

    private void SkywardLeap()
    {
        var dragoons = new[] { ignasse, vellguine, paulecrain };
        for (var i = 0; i < state.Divers.Count; i++)
            if (Living(state.Divers[i]) is { } marked)
            {
                dragoons[i]?.TeleportTo(new Placement(marked.Position with { Y = 0f }, 0f));
                dragoons[i]?.Cast(P2Actions.SkywardLeap, marked);
            }
    }

    private void HolyShieldBash()
    {
        foreach (var tether in world.Children.OfType<SimTether>().Where(t => t.TetherId == P2Ids.HolyShieldBashTether && t.IsActive).ToList())
        {
            if (tether.A is SimEnemy paladin && tether.B is { } holder && holder.IsAlive()) paladin.Cast(P2Actions.HolyShieldBash, holder);
            tether.Despawn();
        }
    }
}

public static class DsrP2StrengthTowers
{
    public static IEnumerable<Vector3> All(float thordan) =>
    [
        At(13f, thordan + 90f), At(13f, thordan + 180f), At(13f, thordan - 90f),
        At(12f, thordan + 35f), At(12f, thordan), At(12f, thordan - 35f),
    ];
}
