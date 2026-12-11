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
        world.Events.Add(6.57f, AscalonsMercyConcealed);
        world.Events.Add(9.10f, AscalonsMight);
        world.Events.Add(10.75f, AscalonsMight);
        world.Events.Add(12.40f, AscalonsMight);
        world.Events.Add(21.05f, () => thordan?.Cast(P2Ids.StrengthOfTheWard, animationLock: 3.1f));
        world.Events.Add(25.00f, () => thordan?.SetTargetable(false));
        world.Events.Add(25.05f, () => thordan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(29.50f, DragoonsTakeTheirLines);
        world.Events.Add(31.70f, SpiralThrust);
        world.Events.Add(31.70f, () => thordan?.Cast(ActionId.LightningStorm, animationLock: 2.1f));
        world.Events.Add(31.70f, () => guerrique?.Cast(ActionId.HeavyImpact, animationLock: 3.1f));
        world.Events.Add(31.70f, () => guerrique?.CastFromHelper(Actions.HeavyImpactHit));
        world.Events.Add(37.64f, LightningStorm);
        world.Events.Add(39.18f, () => HeavyImpactRing(0));
        world.Events.Add(39.20f, ThordanReturnsToTheMiddle);
        world.Events.Add(39.76f, () => thordan?.Cast(P2Ids.AscalonsMercyConcealed, animationLock: 2.1f));
        world.Events.Add(40.50f, () => Leave([ignasse, vellguine, paulecrain]));
        world.Events.Add(41.05f, () => HeavyImpactRing(1));
        world.Events.Add(42.84f, AscalonsMercyConcealed);
        world.Events.Add(42.93f, () => HeavyImpactRing(2));
        world.Events.Add(39.87f, KnightsForTheSecondHalf);
        world.Events.Add(44.50f, SendTheDragoonsAway);
        world.Events.Add(45.50f, ThordanLeapsToTheWall);
        world.Events.Add(44.71f, MarkDivers);
        world.Events.Add(44.80f, DimensionalCollapse);
        world.Events.Add(44.80f, () => HeavyImpactRing(3));
        world.Events.Add(45.50f, () => Leave([guerrique]));
        world.Events.Add(46.53f, () => hermenost?.Cast(P2Ids.Conviction, animationLock: 2.1f));
        world.Events.Add(46.53f, RaiseTowers);
        world.Events.Add(48.09f, () => thordan?.Cast(P2Ids.DragonsRage, animationLock: 2.1f));
        world.Events.Add(49.03f, TetherThePaladins);
        world.Events.Add(53.33f, SkywardLeap);
        world.Events.Add(53.69f, DragonsRage);
        world.Events.Add(53.55f, HolyShieldBash);
        world.Events.Add(58.50f, () => Leave([adelphel, janlenoux, hermenost, ignasse, vellguine, paulecrain]));
        world.Events.Add(59.00f, ThordanReturnsToTheMiddle);
        world.Events.Add(59.26f, () => thordan?.Cast(Actions.AncientQuaga));
        world.Events.Add(71.42f, () => thordan?.Cast(P2Ids.HeavenlyHeel, animationLock: 2.1f));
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
        adelphel = Knight(P2Ids.SerAdelphelBase, P2Ids.SerAdelphelName, 0, P2Appearance.SerAdelphel);
        janlenoux = Knight(P2Ids.SerJanlenouxBase, P2Ids.SerJanlenouxName, 0, P2Appearance.SerJanlenoux);
        hermenost = Knight(P2Ids.SerHermenostBase, P2Ids.SerHermenostName, 0, P2Appearance.SerHermenost);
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
        Appear(guerrique, At(7f, state.Guerrique), Vector3.Zero);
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
        thordan?.TeleportTo(Facing(At(23f, state.Thordan), Vector3.Zero));
        thordan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    // With the second Mercy, before Thordan moves: Ser Hermenost 23y out opposite where Thordan will
    // land, the two paladins 10y out at 120° either side of that spot, all facing the middle.
    private void KnightsForTheSecondHalf()
    {
        Appear(adelphel, At(10f, state.AdelphelBearing), Vector3.Zero);
        Appear(janlenoux, At(10f, state.JanlenouxBearing), Vector3.Zero);
        Appear(hermenost, At(23f, state.Thordan + 180f), Vector3.Zero);
    }

    private void SendTheDragoonsAway()
    {
        var dragoons = new[] { ignasse, vellguine, paulecrain };
        for (var i = 0; i < dragoons.Length; i++)
            dragoons[i]?.TeleportTo(new Placement(new Vector3(0f, 0f, -40f), 0f));
    }

    private void MarkDivers()
    {
        foreach (var role in state.Divers)
            Living(role)?.AttachLockonVfx(P2Ids.DiveMarker);
    }

    private void TetherThePaladins()
    {
        if (Living(state.TetherSeeds[0]) is { } a) world.Tether(adelphel, End.Passable(a), P2Ids.HolyShieldBashTether);
        if (Living(state.TetherSeeds[1]) is { } b) world.Tether(janlenoux, End.Passable(b), P2Ids.HolyShieldBashTether);
    }

    private void DimensionalCollapse()
    {
        foreach (var offset in new[] { 45f, -45f, 135f, -135f })
            hermenost?.CastFromHelper(P2Actions.DimensionalCollapse, at: new Placement(At(18f, state.Thordan + offset), 0f));
        foreach (var offset in new[] { 0f, 90f, 180f, 270f })
            hermenost?.CastFromHelper(P2Actions.DimensionalCollapseInner, at: new Placement(At(8.5f, state.Thordan + offset), 0f));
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
        At(12f, thordan + 90f), At(12f, thordan + 180f), At(12f, thordan - 90f),
        At(12f, thordan + 45f), At(12f, thordan), At(12f, thordan - 45f),
    ];
}
