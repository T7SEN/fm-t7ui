# T7UI

Numbers where FM27 shows words, built so a patch never crashes your game.

T7UI is a plugin for Football Manager 27 on Windows. It runs on BepInEx 6 and changes only what the game shows on screen: it never writes your saves, the game's data or the game's files.

**Status:** Beta, tested on Game Pass 27.1.1. Version 1.0.0-beta.1.

## Contents

- [Before and after](#before-and-after)
- [What it does](#what-it-does)
- [Requirements](#requirements)
- [Install](#install)
- [Settings](#settings)
- [The health badge](#the-health-badge)
- [After a game patch](#after-a-game-patch)
- [Known issues](#known-issues)
- [Reporting a problem](#reporting-a-problem)
- [Uninstall](#uninstall)
- [Build from source](#build-from-source)
- [Repository layout](#repository-layout)
- [Credits](#credits)
- [Licence](#licence)

## Before and after

Each picture shows the same screen at the same moment, first with T7UI switched off and then with it on. They come from FM27 27.1.1 on Game Pass at 1920×1080, cut to the part that changes; none of the values shown was edited.

**Staff numbers** (a staff profile)

![Staff numbers: a staff profile's coaching, mental and knowledge attributes, first as the game's words, then as numbers from 1 to 20](docs/release/images/01-staff-numbers.png)

**Staff search numbers** (Staff Recruitment, Coaching view)

![Staff search numbers: staff search results, first as the game's words, then as numbers from 1 to 20](docs/release/images/02-staff-search.png)

**Squad condition** (Squad, Selection Info view)

![Squad condition: the Squad table with the game's condition, sharpness and morale icons, then with Condition and Match Sharpness as coloured percentages and the Morale word](docs/release/images/03-squad-condition.png)

**Jadedness** (Squad, Risk Assessment view)

![Jadedness: the game's Fatigue icons in the Squad table, then the same column as coloured numbers](docs/release/images/04-jadedness.png)

**Merged technicals** (a player profile)

![Merged technicals: a player's Technical and Set Pieces lists, then one alphabetical Technical list](docs/release/images/05-merged-technicals.png)

**Match tiles** (the live match squad bar, expanded)

![Match tiles: the match squad bar with the game's condition icons, then with the coloured Condition %](docs/release/images/06-match-tiles.png)

## What it does

Each feature has its own switch, and each screen has its own switch too (see [Settings](#settings)).

- **Staff numbers.** Staff attributes show as numbers from 1 to 20 instead of words: the staff profile and hover card, My Profile, Training Coach Assignments, the club staff table, the recruitment focus scouts, Scouting Assignments and the new career manager creation screens.
- **Staff search numbers.** The result cells of staff search on the Staff Recruitment screen show numbers. In the search filters, each staff level shows its number range (for example 15-17) instead of its word. You still pick from the game's own list; T7UI changes only the text.
- **Squad condition.** In the Squad and Tactics tables: Condition and Match Sharpness as coloured percentages in place of the icons, the game's injury icon for an injured player, the game's Morale word without its icon, and full column headers.
- **Jadedness.** A coloured number in the game's own Fatigue column of the Squad and Tactics tables. T7UI adds no column. Some of the game's views (Reports, Injuries, Risk Assessment) already have it; anywhere else, add the Fatigue column once through the game's column menu.
- **Merged technicals.** For outfield players, Technical and Set Pieces become one alphabetical list where the game shows both in one column: the player profile and the player hover tooltip (on the Squad and Tactics screens). Goalkeepers keep the game's view.
- **Match tiles.** In the squad bar of the live match screen, expanded and collapsed, the coloured Condition % replaces the condition icon. Injured players keep the game's injury icon.
- **Colour presets.** `Game` (the game's own colours) or `KRoll93Style`, plus your own colour bands for staff attributes, Condition, Sharpness and Jadedness. See [Presets](#presets).
- **Per-screen switches.** Turn a feature off on one screen and keep it on the others.
- **Fail-safe and health badge.** A feature that keeps failing switches itself off and the game keeps running. The badge on the main menu and in the top bar shows how many features work. See [The health badge](#the-health-badge).

Mapped from the game's screens but not checked in game yet: job applicants, set-piece coaches and the recruitment focus analysts (staff numbers), the staff shortlist (staff search numbers), the pre-match team selection (squad condition and jadedness), the player hover tooltip on other screens, individual training and the match player report (merged technicals).

T7UI reads the numbers from the game's data, not from the words on screen, so it does not depend on the game's language. It has been tested in English only. T7UI's own text (log lines, the settings file, the health panel) is in English.

## Requirements

- Windows, 64-bit.
- Football Manager 27 from Steam, Epic or Game Pass. Only Game Pass 27.1.1 is tested so far.
- BepInEx 6 IL2CPP, build be.793, the newest bleeding-edge build. T7UI is built against it and checked on it. Older builds are not tested with this version of T7UI.

BepInEx brings its own .NET runtime, so you do not need to install .NET.

## Install

1. Install BepInEx: extract its zip into the game folder as it is, start the game once, and check that `BepInEx\LogOutput.log` has appeared. New to BepInEx, or on Game Pass? Follow the [BepInEx guide](docs/bepinex-guide.md) step by step; it has a note on the loader file name for Game Pass.
2. Close FM27.
3. Download the T7UI zip from the [releases page](https://github.com/T7SEN/fm-t7ui/releases) and open it.
4. Copy its `T7UI` folder into `BepInEx\plugins` inside your game folder, so you end up with:

   ```
   <game folder>\BepInEx\plugins\T7UI\T7UI.dll
   <game folder>\BepInEx\plugins\T7UI\T7UI.Core.dll
   ```

5. Start FM27. The T7UI badge shows on the main menu, just right of the header buttons.

To check the install, open `<game folder>\BepInEx\LogOutput.log` and look for a line like:

```
T7UI 1.0.0-beta.1 loaded on 27.1.1+2511875 (GamePass 0.9.2562.0)
```

## Settings

The first start writes `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg`, with a comment above every key. Open it in any text editor while the game runs; your change applies when you save the file, no restart needed. The one exception is `Dev.SimulateMissingAnchors`, which applies at the next start (see [Dev](#dev)). A value T7UI cannot use is ignored: the last good value stays and one line in `LogOutput.log` names the key.

### General

| Key | Default | Meaning |
| --- | --- | --- |
| Enabled | true | Master switch. `false` removes every T7UI change at once |
| Preset | Game | The colours of T7UI's numbers: `Game` or `KRoll93Style` |
| DebugLog | false | Extra lines in `LogOutput.log` for issue reports |

### Features

Every key defaults to `true`. `false` switches the feature off and takes its changes out.

| Key | Feature |
| --- | --- |
| StaffNumbers | Staff numbers outside staff search |
| StaffSearch | Staff search cells and filter ranges |
| SquadCondition | Condition, Sharpness, injury icon, Morale word, full headers |
| Jadedness | Jadedness in the Fatigue column |
| MergedTechnicals | Technical and Set Pieces in one list |
| MatchTiles | Condition % in the match squad bar |
| HealthBadge | The badge on the main menu and top bar |

### Screens

Every key defaults to `true`. A screen switch works only while its feature is on. A feature whose screens are all off counts as off. Places marked * are mapped from the game's screens but not checked in game yet.

| Key | Where |
| --- | --- |
| StaffProfile | Staff profile, hover card, My Profile, Training Coach Assignments |
| StaffSearch | Staff search, Staff Recruitment, staff shortlist*, filter levels |
| StaffRecruitment | Recruitment focus scouts, recruitment focus analysts*, job applicants*, Scouting Assignments |
| ClubStaff | Club staff tables and other staff tables |
| ManagerCreation | New career manager creation and manager persona |
| SquadTable | The Squad table |
| TacticsTable | The Tactics table and pre-match team selection* |
| PlayerProfile | Player profile, individual training*, match player report* |
| PlayerTooltip | Player attributes hover tooltip on the Squad and Tactics screens, and on other screens* |
| MatchScreen | Squad bar of the live match screen |

### Colours

Every key is empty by default, which means "use the preset". Set a pair together to use your own bands for one value.

| Key pair | Value |
| --- | --- |
| AttributeThresholds, AttributeColours | Staff attributes (1 to 20) |
| ConditionThresholds, ConditionColours | Condition % (0 to 100) |
| SharpnessThresholds, SharpnessColours | Match Sharpness % (0 to 100) |
| JadednessThresholds, JadednessColours | Jadedness (-500 to 1000) |

The format:

- **Thresholds:** 1 to 10 whole numbers going up, comma separated. Each must be above the lowest value of the scale and no higher than its top value.
- **Colours:** one `#RRGGBBAA` colour per band, so one more colour than thresholds.

For example, staff attributes grey below 6, white from 6, green from 11 and orange from 16:

```
AttributeThresholds = 6, 11, 16
AttributeColours = #B7B7B9FF, #FFFFFFFF, #4EEB3DFF, #F58207FF
```

For jadedness a higher number is more jaded. A valid pair replaces the preset's bands for that value under every preset, `Game` included.

### Badge

| Key | Default | Meaning |
| --- | --- | --- |
| ShowOnMainMenu | true | The badge on the main menu |
| ShowInGame | true | The badge in the game's top bar |

### Dev

For diagnostics only; leave these at their defaults unless an issue report asks you to change one. Keys: `DumpKey` and `SimulateMissingAnchors` (empty), `ThrowInHook`, `FrameTimer` and `SimulateAllDisabled` (`false`).

`SimulateMissingAnchors` is a patch-day dry run: it takes feature ids separated by commas, from `staff-numbers`, `staff-search`, `squad-condition`, `jadedness`, `merged-technicals` and `match-tiles`, and each listed feature switches itself off as after a game patch. It is read at start, so a change applies at the next start, not on save. A self-check report written while `SimulateMissingAnchors` or `SimulateAllDisabled` is in use carries a `Dev:` line, and the next start writes the report again.

### Presets

| Preset | Staff attributes | Condition, Sharpness, Jadedness |
| --- | --- | --- |
| Game | The game's own staff level colours | The game's own bands and colours |
| KRoll93Style | Below 6 grey, 6+ white, 11+ green, 16+ orange | As Game |

The game's own player attribute numbers are not coloured by T7UI. They keep the colours chosen in the game's Preferences.

## The health badge

The badge shows how many of the features you switched on are working. A feature counts as working until it fails, so one whose screen has not opened yet this session counts too. The badge itself is not counted.

| Badge | Meaning |
| --- | --- |
| T7UI ✓ 6/6 | No feature has switched itself off |
| T7UI ⚠ 4/6 | Some features have switched themselves off |
| T7UI ✗ 0/6 | Every feature has switched itself off |

The icon and the numbers carry the state, so you can read it without colour. In the game the ✗ shows as ×, because the game's font has no ✗. The badge pulses once when it turns to ✗; nothing else moves.

Click the badge to open the health panel. It has one line per feature with its state:

- **OK:** it found what it needs and has worked.
- **not checked yet:** its screen has not opened this session.
- **off:** you switched it off.
- **disabled:** it switched itself off, with the reason.

The panel footer shows the T7UI version, store, game build and BepInEx build. **Copy** puts all of it on the clipboard for an issue report. Close the panel with a second click on the badge, its **Close** button or Escape.

T7UI also writes a self-check report to `<game folder>\BepInEx\T7UI\selfcheck-<build>.txt`. It is written again on the first start after a new version of T7UI, the game or BepInEx, and it lists each feature's state and the settings in use.

## After a game patch

T7UI finds what it changes by name and checks it at start. After a game patch:

- A feature whose parts are gone or renamed switches itself off, with a reason in the health panel.
- The other features keep working.
- The badge shows it at once, for example `T7UI ⚠ 5/6`.
- A feature that fails three times in one session switches itself off for that session. The game keeps running.

After a game update, BepInEx rebuilds its interop files on the first start, as it did on its very first start. Its setting `UpdateInteropAssemblies` in `BepInEx\config\BepInEx.cfg`, on by default, does this whenever they are out of date.

## Known issues

- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: job applicants, set-piece coaches and the recruitment focus analysts (staff numbers), the staff shortlist (staff search numbers), the pre-match team selection (squad condition and jadedness), the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.

## Reporting a problem

1. Open a GitHub issue with the [bug report form](https://github.com/T7SEN/fm-t7ui/issues/new?template=bug-report.yml) ([form source](.github/ISSUE_TEMPLATE/bug-report.yml)).
2. Paste the text from the health panel's **Copy** button.
3. Attach `<game folder>\BepInEx\LogOutput.log` and your self-check file from `<game folder>\BepInEx\T7UI\`.
4. If asked, set `DebugLog = true`, repeat what went wrong, and attach the new `LogOutput.log`.

## Uninstall

1. Close FM27.
2. Delete `<game folder>\BepInEx\plugins\T7UI\`.
3. Optional: delete `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` and `<game folder>\BepInEx\T7UI\`.

To remove BepInEx as well, see [Uninstall in the BepInEx guide](docs/bepinex-guide.md#7-uninstall).

## Build from source

You need:

- The .NET SDK 10.0.404 exactly (`global.json` pins it with no roll forward).
- FM27 installed with BepInEx 6 IL2CPP be.793, started once so BepInEx has generated its interop assemblies. The build references them from your install; they are never part of this repository or a release.

Steps:

1. Point the build at your game folder (the one that holds `fm.exe` and `BepInEx`):

   ```powershell
   $env:FM27_INSTALL = '<game folder>'
   ```

2. Build:

   ```powershell
   dotnet build -c Release
   ```

   `T7UI.dll` and `T7UI.Core.dll` land in `src\T7UI\bin\Release\net6.0\`.

3. Run the Core tests. They need no game install:

   ```powershell
   dotnet test --project tests/T7UI.Core.Tests/T7UI.Core.Tests.csproj -c Release
   ```

4. For a dev copy, close the game and run:

   ```powershell
   pwsh tools/deploy-dev.ps1
   ```

   It refuses to run while `fm.exe` is running, builds Release, and copies only the two DLLs and their `.pdb` files into `BepInEx\plugins\T7UI\`.

## Repository layout

| Path | What |
| --- | --- |
| `src/T7UI.Core` | Game-free logic, unit tested |
| `src/T7UI` | The BepInEx plugin: hooks, UI and settings |
| `tests/T7UI.Core.Tests` | Unit tests for T7UI.Core |
| `tools` | Dev deploy, the Core boundary check, read-only recon |
| `docs` | Guide, decisions, test log, results, and the release texts and screenshots |
| `.github` | Core tests workflow and the issue form |

## Credits

Inspired by K-roll93's skin.

## Licence

GPL-3.0-only. Every source file carries the SPDX header `GPL-3.0-only`. See [LICENSE](LICENSE).
