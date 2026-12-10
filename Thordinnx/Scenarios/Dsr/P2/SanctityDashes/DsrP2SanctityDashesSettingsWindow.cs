using System;
using Dalamud.Bindings.ImGui;

namespace Thordinnx.Scenarios.Dsr.P2.SanctityDashes;

public sealed class DsrP2SanctityDashesSettingsWindow
{
    public DsrP2SanctityDashesStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp2dashes"))
        {
            P2Floor.Draw();
            SettingsGrid.Row("Ser Zephirin:");
            if (ImGui.RadioButton("Auto##zeph", Overrides.Zephirin == null)) Overrides.Zephirin = null;
            foreach (var d in Direction.All)
            {
                ImGui.SameLine();
                if (ImGui.RadioButton($"{d.Name()}##zeph{d.Index()}", Overrides.Zephirin == d)) Overrides.Zephirin = d;
            }
            SettingsGrid.Row("Paladins turn:");
            DrawChoices("turn", ["Clockwise", "Counter-clockwise"], [true, false], Overrides.Clockwise, v => Overrides.Clockwise = v);
            SettingsGrid.PlayerRow("You get:");
            DrawChoices("pick", ["1 sword", "2 swords", "No sword"], [SwordPick.OneSword, SwordPick.TwoSwords, SwordPick.NoSword], Overrides.Pick.Mine, v => Overrides.Pick.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Zephirin = null;
        Overrides.Clockwise = null;
        Overrides.Pick.Clear();
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
