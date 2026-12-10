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

// DSR P2 Sanctity of the Ward, first half: Ser Zephirin at the wall with the one- and two-sword
// markers, Thordan's Dragon's Gaze and the Eye's Dragon's Glory, the paladins dashing out and back
// along the wall leaving Brightorbs, and four Sacred Severs alternating between the sword holders.
public sealed class DsrP2SanctityDashesScenario : IScenario
{
    public string Name => "Sanctity of the Ward: Dashes";
    public IPhase Phase => DsrZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityDashesLpduAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityDashesSettingsWindow settingsWindow = new();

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
        world.Events.Add(7.00f, () => thordan?.SetTargetable(false));
        world.Events.Add(7.05f, () => thordan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(7.50f, KnightsAppear);
        world.Events.Add(7.50f, MarkSwords);
        world.Events.Add(7.60f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        world.Events.Add(8.00f, ThordanTakesHisSpot);
        world.Events.Add(10.00f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        world.Events.Add(14.20f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        world.Events.Add(14.30f, Gazes);
        world.Events.Add(15.20f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        world.Events.Add(DsrP2SanctityDashesState.DashStart, PaladinsDash);
        foreach (var orb in state.Orbs)
            world.Events.Add(orb.DroppedAt, () => DropOrb(orb));
        world.Events.Add(16.00f, () => SacredSever(state.OneSword));
        world.Events.Add(18.50f, () => SacredSever(state.TwoSwords));
        world.Events.Add(21.00f, () => SacredSever(state.OneSword));
        world.Events.Add(23.50f, () => SacredSever(state.TwoSwords));
        world.Events.Add(27.50f, () => Leave([zephirin, adelphel, janlenoux]));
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
        // Placeholder models: the paladins wear other knights' bodies under their own names.
        adelphel = Knight(BNpcBaseId.SerCharibert, P2Ids.SerAdelphelName, 0, Appearance.SerCharibert);
        janlenoux = Knight(BNpcBaseId.SerGrinnaux, P2Ids.SerJanlenouxName, 0, Appearance.SerGrinnaux);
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
        Appear(zephirin, Facing(At(21.5f, state.Zephirin), Vector3.Zero));
        foreach (var side in new[] { "away", "toward" })
        {
            var start = state.PaladinStart(side);
            Appear(Paladin(side), Facing(At(3f, start), At(3f, start) + At(1f, start + state.Turn * 90f)));
        }
    }

    private void MarkSwords()
    {
        world.Party.Get(state.OneSword)?.AttachLockonVfx(P2Ids.SwordOne);
        world.Party.Get(state.TwoSwords)?.AttachLockonVfx(P2Ids.SwordTwo);
    }

    private void ThordanTakesHisSpot()
    {
        thordan?.TeleportTo(Facing(At(21f, state.Thordan), Vector3.Zero));
        thordan?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(Actions.DragonsGazeHit);
        thordan?.CastFromHelper(Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -Geometry.P5EyeRadius), 0f)));
    }

    private void PaladinsDash()
    {
        const float speed = DsrP2SanctityDashesState.OrbSpacing / DsrP2SanctityDashesState.OrbInterval;
        foreach (var side in new[] { "away", "toward" })
        {
            var paladin = Paladin(side);
            var g = state.SideBearing(side);
            var beta = state.PaladinStart(side);
            var wall = At(21f, beta);
            var end = At(21f, g + state.Turn * 5f);
            paladin?.MoveTo(wall, speed);
            world.Events.Add(Vector3.Distance(At(3f, beta), wall) / speed, () => paladin?.MoveTo(end, speed));
        }
    }

    private void DropOrb(Brightorb orb) =>
        Paladin(orb.Side)?.CastFromHelper(P2Actions.BrightFlare, at: new Placement(orb.Position, 0f));

    private void SacredSever(PartyRole role)
    {
        if (world.Party.Get(role) is { } target && target.IsAlive())
            zephirin?.CastFromHelper(P2Actions.SacredSever, target, at: target.Placement());
    }
}
