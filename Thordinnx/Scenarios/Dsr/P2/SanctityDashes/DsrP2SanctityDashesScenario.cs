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

namespace Thordinnx.Scenarios.Dsr.P2.SanctityDashes;

// DSR P2 Sanctity of the Ward, first half: the one- and two-sword markers, Thordan's Dragon's Gaze
// and the Eye's Dragon's Glory, the paladins' dashes leaving Brightspheres, and four Sacred Severs,
// Ser Zephirin leaping to the far side for each.
public sealed class DsrP2SanctityDashesScenario : IScenario
{
    public string Name => "Sanctity of the Ward: Dashes";
    public IPhase Phase => DsrZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityDashesLpduAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityDashesSettingsWindow settingsWindow = new();

    public static readonly float[] Severs = [20.51f, 22.29f, 24.08f, 25.86f];

    private SimWorld world = null!;
    private DsrP2SanctityDashesState state = null!;
    private SimEnemy? thordan, zephirin, adelphel, janlenoux;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2SanctityDashesState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2SanctityDashesState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => P2Floor.Apply(world));
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(3.00f, () => thordan?.Cast(P2Ids.SanctityOfTheWard, animationLock: 3.1f));
        world.Events.Add(6.97f, () => thordan?.SetTargetable(false));
        world.Events.Add(7.00f, () => thordan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(7.50f, KnightsAppear);
        world.Events.Add(11.25f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        world.Events.Add(12.40f, MarkSwords);
        world.Events.Add(13.00f, ThordanTakesHisSpot);
        world.Events.Add(15.57f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        world.Events.Add(Severs[0], () => SacredSever(state.OneSword));
        world.Events.Add(20.65f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        world.Events.Add(20.69f, Gazes);
        foreach (var orb in state.Orbs)
            world.Events.Add(orb.LandsAt, () => LandBrightsphere(orb));
        world.Events.Add(21.58f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        world.Events.Add(Severs[1], () => SacredSever(state.TwoSwords));
        world.Events.Add(Severs[2], () => SacredSever(state.OneSword));
        world.Events.Add(Severs[3], () => SacredSever(state.TwoSwords));
        world.Events.Add(28.00f, () => Leave([zephirin, adelphel, janlenoux]));
    }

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
        zephirin = Knight(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin);
        adelphel = Knight(P2Ids.SerAdelphelBase, P2Ids.SerAdelphelName, 0, P2Appearance.SerAdelphel);
        janlenoux = Knight(P2Ids.SerJanlenouxBase, P2Ids.SerJanlenouxName, 0, P2Appearance.SerJanlenoux);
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

    private static void Appear(SimEnemy? knight, Placement at)
    {
        if (knight == null) return;
        knight.TeleportTo(at);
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

    private SimEnemy? Paladin(string side) => side == "away" ? adelphel : janlenoux;

    private void KnightsAppear()
    {
        Appear(zephirin, Facing(At(15f, state.Zephirin), Vector3.Zero));
        foreach (var side in new[] { "away", "toward" })
        {
            var start = At(5f, state.PaladinStart(side));
            Appear(Paladin(side), Facing(start, start + At(1f, state.PaladinStart(side) + state.Turn * 90f)));
        }
    }

    private void MarkSwords()
    {
        world.Party.Get(state.OneSword)?.AttachLockonVfx(P2Ids.SwordOne);
        world.Party.Get(state.TwoSwords)?.AttachLockonVfx(P2Ids.SwordTwo);
    }

    private void ThordanTakesHisSpot()
    {
        thordan?.TeleportTo(Facing(At(25f, state.Thordan), Vector3.Zero));
        thordan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(Actions.DragonsGazeHit);
        thordan?.CastFromHelper(Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -Geometry.P5EyeRadius), 0f)));
    }

    // The paladin dashes onto each spot as its orb lands; the orb sets itself off a moment later.
    private void LandBrightsphere(Brightorb orb)
    {
        var paladin = Paladin(orb.Side);
        paladin?.TeleportTo(Facing(orb.Position, Vector3.Zero));
        var sphere = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2Ids.BrightsphereBase,
            NameId: P2Ids.BrightsphereName,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(orb.Position, 0f)));
        world.Events.Add(0.74f, () => sphere?.Cast(P2Actions.BrightFlare));
        world.Events.Add(2.4f, () => sphere?.Despawn());
    }

    private void SacredSever(PartyRole role)
    {
        if (world.Party.Get(role) is not { } target || !target.IsAlive()) return;
        var farSide = state.Side[role] == "away" ? state.Zephirin : state.Thordan;
        zephirin?.TeleportTo(Facing(At(15f, farSide), target.Position));
        zephirin?.CastFromHelper(P2Actions.SacredSever, target, at: target.Placement());
    }
}
