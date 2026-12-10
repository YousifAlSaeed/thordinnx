using System;
using Dalamud.Bindings.ImGui;

namespace Thordinnx.Scenarios.Dsr.P2.Strength;

public sealed class DsrP2StrengthSettingsWindow
{
    public DsrP2StrengthStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp2strength"))
        {
            P2Floor.Draw();
            SettingsGrid.Row("Safe line:");
            DrawChoices("line", ["A / 1", "B / 2", "C / 3", "D / 4"], [0, 1, 2, 3], Overrides.SafeLine, v => Overrides.SafeLine = v);
            SettingsGrid.Row("Thordan lands:");
            if (ImGui.RadioButton("Auto##thordan", Overrides.Thordan == null)) Overrides.Thordan = null;
            foreach (var d in Direction.All)
            {
                ImGui.SameLine();
                if (ImGui.RadioButton($"{d.Name()}##thordan{d.Index()}", Overrides.Thordan == d)) Overrides.Thordan = d;
            }
            SettingsGrid.PlayerRow("You get:");
            DrawChoices("pick", ["Dive marker", "No marker"], [StrengthPick.DiveMarker, StrengthPick.NoMarker], Overrides.Pick.Mine, v => Overrides.Pick.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.SafeLine = null;
        Overrides.Thordan = null;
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
