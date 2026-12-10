namespace Thordinnx.Scenarios.Dsr.P2.Strength;

// User-forced rolls for DsrP2StrengthState; null leaves a field randomized.
public sealed class DsrP2StrengthStateOverrides
{
    // 0 = A/1 line, 1 = B/2, 2 = C/3, 3 = D/4.
    public int? SafeLine { get; set; }
    public Direction? Thordan { get; set; }

    public PerRoleSetting<StrengthPick> Pick { get; set; } = new();
}
