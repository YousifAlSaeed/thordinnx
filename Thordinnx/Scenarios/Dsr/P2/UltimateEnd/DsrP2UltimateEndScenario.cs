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

namespace Thordinnx.Scenarios.Dsr.P2.UltimateEnd;

// Two of the eight players Thordan turns to, and which front side each Broad Swing starts on.
public sealed class DsrP2UltimateEndState
{
    public IReadOnlyList<PartyRole> SwingAt { get; }
    public IReadOnlyList<bool> RightFirst { get; }

    public DsrP2UltimateEndState(Rng rng)
    {
        SwingAt = [rng.NextRole(), rng.NextRole()];
        RightFirst = [rng.NextBool(), rng.NextBool()];
    }

    // Swing i of Broad Swing: the wedge's centre, in degrees from Thordan's facing.
    public float WedgeCentre(int broadSwing, int swing) => swing switch
    {
        0 => RightFirst[broadSwing] ? 60f : -60f,
        1 => RightFirst[broadSwing] ? -60f : 60f,
        _ => 180f,
    };
}

// DSR P2's end: Ultimate End, then two Broad Swings (three 120° cleaves each, a front side first,
// then the other, then behind) and Aetheric Burst.
public sealed class DsrP2UltimateEndScenario : IScenario
{
    public string Name => "Ultimate End";
    public IPhase Phase => DsrZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2UltimateEndAi()];

    public void DrawSettings()
    {
        if (SettingsGrid.Begin("##dsrp2end"))
        {
            P2Floor.Draw();
            SettingsGrid.End();
        }
    }

    public static readonly float[] BroadSwingCasts = [8.0f, 15.0f];
    public const float CastSeconds = 3.0f;
    public const float FirstSwing = 3.3f;
    public const float SwingGap = 1.2f;

    private SimWorld world = null!;
    private DsrP2UltimateEndState state = null!;
    private SimEnemy? thordan;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2UltimateEndState(world.Rng);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2UltimateEndState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => P2Floor.Apply(world));
        world.Events.Add(0.00f, SpawnThordan);
        world.Events.Add(3.00f, () => thordan?.Cast(P2Ids.UltimateEnd, animationLock: 2.1f));
        world.Events.Add(5.00f, () => thordan?.CastFromHelper(P2Actions.UltimateEnd));
        world.Events.Add(7.50f, () => thordan?.TeleportTo(new Placement(Vector3.Zero, 0f)));
        for (var b = 0; b < 2; b++)
        {
            var broadSwing = b;
            var start = BroadSwingCasts[b];
            world.Events.Add(start, () => BroadSwing(broadSwing));
        }
        world.Events.Add(22.00f, () => thordan?.Cast(P2Ids.AethericBurst, animationLock: 2.1f));
    }

    private void SpawnThordan()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: Facing(At(15f, 0f), Vector3.Zero),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            AnimationState: 0x11));
    }

    private void BroadSwing(int b)
    {
        var faced = world.Party.Get(state.SwingAt[b]) is { } target ? DegreesOf(target.Position) : 180f;
        thordan?.TeleportTo(Facing(Vector3.Zero, At(1f, faced)));
        thordan?.Cast(state.RightFirst[b] ? P2Ids.BroadSwingRight : P2Ids.BroadSwingLeft, animationLock: 3.1f);
        for (var s = 0; s < 3; s++)
        {
            var wedge = faced + state.WedgeCentre(b, s);
            world.Events.Add(FirstSwing + s * SwingGap, () =>
                thordan?.CastFromHelper(P2Actions.BroadSwing, at: Facing(Vector3.Zero, At(1f, wedge))));
        }
    }
}

public sealed class DsrP2UltimateEndAi : IScenarioAi<DsrP2UltimateEndState>
{
    public string Name => "Behind Thordan, then into the first side he swings";

    public void Run(DsrP2UltimateEndState state, SimWorld world)
    {
        var ai = new AiManager(world);
        var faced = new float[2];
        ai.Move(0.3f, () => ByRole(role => At2(8f, 180f) + Form((int)role, 1.2f)));
        for (var b = 0; b < 2; b++)
        {
            var broadSwing = b;
            var start = DsrP2UltimateEndScenario.BroadSwingCasts[b];
            ai.Move(start + 0.05f, () =>
            {
                faced[broadSwing] = world.Party.Get(state.SwingAt[broadSwing]) is { } target ? DegreesOf(target.Position) : 180f;
                return ByRole(role => At2(4f, faced[broadSwing] + 180f) + Form((int)role, 0.7f));
            });
            ai.Move(start + DsrP2UltimateEndScenario.FirstSwing + 0.15f,
                () => ByRole(role => At2(4f, faced[broadSwing] + state.WedgeCentre(broadSwing, 0)) + Form((int)role, 0.7f)));
        }
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(at).ToArray()).NaturalOrder();
}
