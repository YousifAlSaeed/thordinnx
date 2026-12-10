namespace Thordinnx.Scenarios.Dsr.P2.SanctityDashes;

// User-forced rolls for DsrP2SanctityDashesState; null leaves a field randomized.
public sealed class DsrP2SanctityDashesStateOverrides
{
    public Direction? Zephirin { get; set; }
    public bool? Clockwise { get; set; }

    public PerRoleSetting<SwordPick> Pick { get; set; } = new();
}
