using Dalamud.Bindings.ImGui;
using Thordinnx.Core.SimObjects;

namespace Thordinnx.Scenarios.Dsr.P2;

// Which floor the arena shows. Every DSR phase's floor sits in the one layout and the weather picks
// which is drawn; the duty's default is the platform the knights and Thordan fight on. The others
// stay selectable in case a patch moves it. Shared by every P2 scenario.
public static class P2Floor
{
    private static readonly string[] Labels = ["Default", "Weather 44", "Weather 45", "Weather 48", "Weather 67"];
    private static readonly byte?[] Weathers = [null, 44, 45, 48, 67];

    public static int Selected { get; set; }

    public static void Apply(SimWorld world)
    {
        if (Weathers[Selected] is { } weather) world.Map.SetWeather(weather, transition: 0f);
    }

    public static void Draw()
    {
        SettingsGrid.Row("Arena floor:");
        for (var i = 0; i < Labels.Length; i++)
        {
            if (i > 0) ImGui.SameLine();
            if (ImGui.RadioButton($"{Labels[i]}##p2floor", Selected == i)) Selected = i;
        }
    }
}
