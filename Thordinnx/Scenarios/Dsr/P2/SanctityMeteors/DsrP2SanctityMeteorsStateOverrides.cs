namespace Thordinnx.Scenarios.Dsr.P2.SanctityMeteors;

// User-forced rolls for DsrP2SanctityMeteorsState; null leaves a field randomized.
public sealed class DsrP2SanctityMeteorsStateOverrides
{
    public PerRoleSetting<PreyPick> Pick { get; set; } = new();
}
