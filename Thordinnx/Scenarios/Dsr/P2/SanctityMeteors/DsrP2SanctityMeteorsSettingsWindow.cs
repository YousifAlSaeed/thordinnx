using Dalamud.Bindings.ImGui;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityMeteors;

public sealed class DsrP2SanctityMeteorsSettingsWindow
{
    public DsrP2SanctityMeteorsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.Pick.Clear();
        if (SettingsGrid.Begin("##dsrp2meteors"))
        {
            P2Floor.Draw();
            SettingsGrid.PlayerRow("Prey (meteors):");
            if (ImGui.RadioButton("Auto##prey", Overrides.Pick.Mine == null)) Overrides.Pick.Mine = null;
            ImGui.SameLine();
            if (ImGui.RadioButton("Always me##prey", Overrides.Pick.Mine == PreyPick.Prey)) Overrides.Pick.Mine = PreyPick.Prey;
            ImGui.SameLine();
            if (ImGui.RadioButton("Never me##prey", Overrides.Pick.Mine == PreyPick.NoPrey)) Overrides.Pick.Mine = PreyPick.NoPrey;
            SettingsGrid.End();
        }
    }
}
