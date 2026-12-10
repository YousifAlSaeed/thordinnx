# <img src="images/icon.png" alt="" width="40" height="40" align="top"> Thordinnx

*Solo practice for Dragonsong's Reprise (Ultimate), phase 2*

---

**No game handy? [Try the web version in your browser](https://yousifalsaeed.github.io/thordinnx/).**

Simulate King Thordan's phase client-side and practice it alone. Go to any Inn, open the plugin with `/thordinnx` (or `/tdx`), pick your role and start a pull. The arena loads around you with a full bot party that plays the LPDU strat, so you can learn your spot without waiting in Party Finder.

**WARNING!!!**

**You are cut off from server traffic while in the sim zone.** To keep the fake zone stable, the plugin firewalls incoming packets from the server.
While simulating:
  * Players joining or leaving your party will not appear in the party list until you leave the sim zone.
  * Ready checks will not pop.


## Installation

**Plugin repository link:** [`https://raw.githubusercontent.com/YousifAlSaeed/thordinnx/main/pluginmaster.json`](https://raw.githubusercontent.com/YousifAlSaeed/thordinnx/main/pluginmaster.json)

This link is for Dalamud, not for your browser: opening it only shows a page of text. Copy it (the copy button on the box below, or right-click the link → Copy link) and paste it in game:

```
https://raw.githubusercontent.com/YousifAlSaeed/thordinnx/main/pluginmaster.json
```

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, paste the link into the empty row, press **+**, make sure the box next to it is ticked, then press **Save and Close**.
3. Type `/xlplugins`, search for **Thordinnx** and press **Install**.
4. Go to any Inn room and type `/thordinnx`.

Updates arrive through Dalamud like any other plugin. You can see every version on the [Releases page](https://github.com/YousifAlSaeed/thordinnx/releases).


## Currently implemented

All using the LPDU strat as run in Party Finder:

- Dragonsong's Reprise (Ultimate)
    - P2 Strength of the Ward
      - Ascalon's Mercy Concealed and Ascalon's Might
      - Spiral Thrust lines with the Lightning Storm T-spread (G1 numbers, G2 letters)
      - Heavy Impact rings, second Mercy
      - Dive markers (random free spots), Holy Shield Bash tethers, The Dragon's Rage stack, Dimensional Collapse and the six Conviction towers
    - P2 Sanctity of the Ward: Dashes
      - One and two sword markers with role-partner flex (G1 away from Ser Zephirin, G2 toward)
      - The Dragon's Gaze and The Dragon's Glory
      - Paladin dashes and Brightorbs, four Sacred Severs
    - P2 Sanctity of the Ward: Meteors
      - Heavens' Stake fire and Hiemal Storm pairs, Prey swap to north/south
      - First towers (quadrant rules), Holy Comet meteor run, second towers with Faith Unmoving
      - Option to always get Prey for extra meteor practice
    - P2 Ultimate End and Broad Swing


## Details

* Spawns fake party members and boss NPCs into the live game client.
* Drives their positions, cast bars, tethers and markers so mechanics play out in the arena.
* Your fake party members are bots that do the mechanics correctly, so any death is a mistake to learn from. The death message tells you what went wrong.
* Each scenario's settings let you force rolls: which line is safe, where Thordan or Ser Zephirin lands, and what you get (dive marker, sword, Prey).
* The arena shows King Thordan's round platform. If a patch ever shows a different floor, each scenario's settings have an **Arena floor** choice to switch it.


## Web version

**[Play the web version in your browser](https://yousifalsaeed.github.io/thordinnx/)**: the same drill, no game client or plugin needed. Pick your spot and move with WASD.

Its source is [`web/thordan-drill.html`](web/thordan-drill.html).


## Known issues

* Timings, positions, markers, tethers and objects for Strength of the Ward and Sanctity of the Ward come from real pulls. Ultimate End and Broad Swing have not been captured yet and are still approximate.
* Ser Adelphel, Ser Janlenoux, Ser Hermenost and Ser Haumeric use their own models but may be missing their weapons.
* Still stand-ins: the final size of the Dimensional Collapse puddles, the look and reach of the fire and ice puddles, the inner edge of the Heavens' Stake donut, and how close two meteors must land to cause Holy Impact.
* Damage snapshot timings are best guesses.
* Solo only; the multiplayer lobby has no P2 scenario that supports it.


## Building

Requires the .NET 10 SDK and Dalamud's dev files (installed with XIVLauncher).

```
dotnet build -c Release
dotnet test -c Release --no-build
```

`ScenarioCatalogTests` runs every scenario with the bot party on random seeds and fails if anyone dies. Raise the number of seeds with `-- 'TestRunParameters.Parameter(name="SunnySeeds", value="1000")'`.

To publish a version: bump `<Version>` in `Thordinnx/Thordinnx.csproj`, push, then run **Release plugin** from the Actions tab. It builds the plugin, attaches it to a GitHub release and updates `pluginmaster.json`.


# Acknowledgments

Thordinnx is built on [AnoMech](https://github.com/anomek/AnoMech) by anomek and its contributors: its client-side arena, fake party, boss and AI engine. AnoMech's zone changes are built on **Hyperborea**.


# License

AGPL-3.0-or-later. See [LICENSE.md](LICENSE.md).
