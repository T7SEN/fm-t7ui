# T7UI design

Approved 2026-11-25, with the project brief's corrections applied (docs/decisions.md, D-004). Later changes are applied here with the decision that made each one; docs/decisions.md keeps the full record. Licence: GPL-3.0-only.

## 1. Intent

T7UI is a UI mod for Football Manager 27 that its owner controls. After a game patch it can be fixed the same day, without waiting for anyone else. That ownership is the reason the project exists. It is published as a public beta after version 1.

Why now: on 27.1.1 (Game Pass 0.9.2562.0) FM27 rejects changed UI bundles by CRC, and a bundle-patching skin crashed the game at load.

Pitch: "Numbers where FM27 shows words, built so a patch never crashes your game."

## 2. Goals

### Version 1

| # | Feature | Where | Done when |
| --- | --- | --- | --- |
| 1 | Staff attributes as numbers (1–20) instead of words | Staff profile; Training, Coach Assignments; staff recruitment tables (GK, Att, Def, Fit, Pos, Tec, TCo, Set, Yng and the rest); also Scouting Assignments, Tactics set pieces, Responsibilities and the new-career manager screens (D-035) | Removed in 1.0.0-beta.2, because FM27 27.2.0 shows these numbers itself (D-076). Before that: every staff attribute word in those views shows its 1–20 number, coloured as feature 6 says. A value that is not a whole 1 to 20 keeps the game's word (D-032) |
| 2 | Technical and Set Pieces merged into one alphabetical list for outfield players | Wherever the game shows both lists in one column: the player profile and the player hover tooltip on every screen, Tactics included (FM27's Tactics screen has no player side panel; D-052) | One heading, sorted at runtime by the displayed (localised) names in the culture of the game's own language, so it is correct in any game language (D-053). Goalkeepers and the recruitment carousel keep the game's view |
| 3 | Condition and Match Sharpness as coloured 0–100 % in place of their icons; the game's injury icon instead of "-1%"; Morale as the game's own word with its icon hidden (D-051); full column headers (Condition, Match Sharpness, Morale) | Squad and Tactics tables | As described, in both tables. The in-match Tactics table keeps the game's look (D-046) |
| 4 | Match screen squad tiles: the coloured Condition % in place of the condition icon, in the expanded and the collapsed squad bar | Match screen | In the expanded tile the line reads Condition %, rating, face, and nothing else moves (D-056); injured players keep the game's injury icon |
| 5 | Numbers in staff search | Staff search filters and cells | Removed in 1.0.0-beta.2 with feature 1 (D-076). Before that: staff search cells show numbers. The filter levels show their number ranges from the game's own bands (1-3 up to 20) and are chosen in the game's own dropdown; FM27 has no number field for staff levels (D-037) |
| 6 | Colours | T7UI's own numbers above | The game's own colours by default. The presets, Game and K-roll93-style (D-063), were removed in 1.0.0-beta.2 (D-076). Thresholds and RGBA values in the settings file. Player attributes keep the colours chosen in the game's Preferences (D-057) |
| 9 | Jadedness as a number | The game's own Fatigue column in the Squad and Tactics tables; T7UI adds no column (D-045) | Wherever the Fatigue column shows, each player's jadedness value shows in place of the fatigue icon, coloured by the game's fatigue bands. The value runs from about -500 to 1000, higher is more jaded (M0) |
| 12 | Switches per feature and per screen | Settings file | Each feature and each screen has its own switch. Saving the file applies the change live |
| 13 | Fail-safe | Whole mod | A feature that cannot find what it needs switches itself off with one log line; a feature that throws logs its first error and switches itself off at the third in a session, with one more line (D-018). The game never crashes or freezes because of T7UI |
| 14 | Self-check and health badge | Whole mod; main menu and in-game top bar | On the first start, and again after a new version of T7UI, the game or BepInEx, a report lists each feature as OK, disabled (with its reason) or unverified, with one summary line in the log. A badge ("T7UI ✓ 5/5", "T7UI ⚠ 4/5", "T7UI ✗ 0/5") shows the state, and clicking it opens a panel listing each feature with its reason |

Version 1 also has a debug log switch.

### Version 1.1

Settings export and import.

### Version 2: hidden game data

| # | Feature |
| --- | --- |
| 7 | Current and potential ability numbers in the player profile and scouting tables |
| 8 | Hidden attributes and personality as numbers in the profile |
| 10 | Promises countdown (days left per promise) as a column or widget |
| 11 | Squad rows coloured for players listed for sale or loan, and for contracts ending this season |

### Version 3: scouting and editing

- Scouting: a screen of its own that reads all players and gives search and transfer analysis. Read-only.
- Editing: the first time T7UI writes game data. The route is chosen when v3 starts: per-build profiles of where the game keeps players, staff and clubs (FMLibreEditor works this way under GPL-3.0, so its code may be reused under our licence), or the game's In-Game Editor functions for players who own that add-on. Copying the game's own code is excluded.
- Required protections: no writes on an unchecked game build, a save backup before edits, and a change list with undo.
- Whether editing is released publicly is decided at v3.

### Public beta, after version 1

- Source in this repository under GPL-3.0. Releases on GitHub and sortitoutsi. FM Scout is paused since 2026-12-09 (D-077).
- Works on every Windows store version of FM27 (Steam, Epic, Game Pass). Anchors are found by name, never by fixed memory offsets. Testing is on Game Pass; Steam and Epic reports come from early users.
- Works in any game language. In-game checks run at 1920×1080 only, and other resolutions and text sizes are not tested (D-081). The mod's own text (log, self-check report, settings comments, panel) is English.
- Install is copying one folder into `BepInEx\plugins`. No installer, scripts, network access, auto-updater or telemetry.
- Clear logs and a debug switch, so users can report problems. A README, a BepInEx guide and a GitHub issue form.

### Team fixtures, since 1.0.0-beta.3

| # | Feature | Where | Done when |
| --- | --- | --- | --- |
| 15 | The next match of the club's reserve and youth teams | One dark box just before the badge in the game's top bar, wherever the game shows the bar | A row per team with its short name, the opponent with home, away or neutral, the date with its weekday and no year, and the days to go, all read from the game. The first team and B teams are left out, and a team shows once. The box stays while the bar is on screen: a text that is missing or can't be trusted is a dash, and a team with no match left says so in the game's words. A tight bar loses the date first, then the days, then rows. At 1920×1080 the bar has room for three rows, seen on a test build. Its own switch and health row (D-080, D-082, D-085) |

## 3. Non-goals

- No changes to game data or saves before v3. T7UI only reads and displays.
- No patching of the game's own files (bundles, catalog).
- No Mac version: BepInEx IL2CPP does not support macOS.
- No in-game settings screen in v1. The settings file is the control.
- No default hotkeys.

## 4. Anti-goals (failure even if it "works")

- Crashing FM27, freezing it, or blocking a save from loading.
- Noticeable lag when opening profiles or scrolling large tables (staff search, squad).
- Breaking or degrading ManagerLife or Ewige Tabelle.
- Needing anyone else's update to work again after a patch.

## 5. Constraints

- Developed and tested on FM27 from Game Pass, one build per release: 27.1.1+2511875 for 1.0.0-beta.1, 27.2.0+2531741 for 1.0.0-beta.2 (D-075), and 27.2.1+2536568 for 1.0.0-beta.3 (D-083) and 1.0.0-beta.4. Unity 6000.3.18f1, IL2CPP, 1920×1080, English UI. The code must not depend on any of these.
- BepInEx 6.0.0-be.793 IL2CPP (D-068; be.755 until 2026-11-29), which runs plugins on its bundled .NET 6.0.7 runtime. The plugin and Core target net6.0; the Core unit tests target net10.0 (D-001).
- The plugin builds against `<install>\BepInEx\core` and `<install>\BepInEx\interop` and ships none of those files.
- GPL-3.0 `LICENSE` from the first commit.
- Dev builds are copied by `tools/deploy-dev.ps1` into `<install>\BepInEx\plugins\T7UI\` only, and only while the game is closed. Runtime files (settings, report, logs) are not tracked.
- In-game tests use a separate test save. The career save is backed up before the first in-game test and is never loaded with a dev build (D-005).
- K-roll93's skin is not installed at the same time, because it changes the same screens.

## 6. Approaches considered

| | Approach | Trade-offs | Decision |
| --- | --- | --- | --- |
| A | A BepInEx plugin that changes the live screens at runtime | No game files are touched, so the game's file checks do not apply. A fail-safe and a switch per feature are natural. Covers v2 with the same code. Hardest to build: large tables build only the visible rows, so changes must follow row recycling, and staff numbers need values from the game's data layer | Chosen, with M0 as a go/no-go proof |
| B | Patch the UI bundles after each game patch | No runtime cost. But FM27 rejects changed bundles by CRC (seen on 27.1.1), settings change only on a re-run and restart, a bad bundle still crashes or blanks a screen, and it cannot do v2 | Not planned: a non-goal. Reopened only by T7SEN's decision if M0 fails |
| C | A hybrid of A and B | Two systems to maintain, with both failure modes | Rejected |

Evidence for A: FM2FC (BepInEx 6 IL2CPP) adds columns to player search, squad, shortlists and tactics, and switches itself off with one log line after an incompatible update. Player Attributes Visualizer (FM26) replaces attribute numbers across the main screens. ManagerLife and Ewige Tabelle add their own screens and read the game's FM.UI data references (`PersonReference`, `ClubReference` and others).

## 7. Structure

- One plugin: T7UI, GUID `t7sen.fm27.ui`, shipped as `T7UI.dll` and `T7UI.Core.dll`.
- `T7UI.Core` holds the game-free logic and its unit tests; it references no BepInEx, Unity, interop or game assembly. `T7UI` is a thin adapter to the game.
- Each feature is a module with three parts. **Resolve** finds the game types, members, templates and elements it needs, by name. **Apply** makes its change, and a matching Remove undoes it. **Guard** runs every hook body inside the fail-safe, never rethrows into game code, and switches the feature off after repeated errors in one session.
- Settings: `BepInEx\config\t7sen.fm27.ui.cfg`, with sections General (Enabled, DebugLog), Features, Screens, Colours, Badge and Dev (off by default).
- Self-check report: `BepInEx\T7UI\selfcheck-<game build>.txt`. The game build comes from the product version of `game_plugin.dll` and, on Game Pass, `appxmanifest.xml`. A summary line goes to `BepInEx\LogOutput.log`.
- Values are read through the game's FM.UI references and bindings, the layer ManagerLife and Ewige Tabelle use, and never from displayed words.

## 8. Look

- Numbers use FM27's own font, sizes and attribute colours, so they look built in and work with any USS skin. No custom font.
- The badge takes the look of the game's own buttons next to it, with no surface or border of its own (D-029): an icon and a count, green ✓, yellow ⚠ or red ✗. The icons keep it readable without colour; in the top bar the icon takes the bar's text colour where its state colour would not stand out (D-041).
- Motion: one pulse when the badge turns red, nothing else. No sound.

## 9. Budgets

- Frame time at most 10% above the game without T7UI while scrolling big tables, with no visible stutter.
- Correct at 1920×1080. Other resolutions and FM27's text scaling are not tested (D-081).

## 10. Milestones

- **P0 Scaffold:** repository, build, Core tests, CI, dev deploy, and a plugin that loads and logs the game build.
- **P1 M0 proof (go/no-go):** staff profile attributes show as numbers; one staff recruitment or search table shows numbers and keeps the right ones while scrolling, with no visible lag; one jadedness value is read and its scale understood. All three pass: GO with approach A. Otherwise the work stops and T7SEN decides.
- **P2 Framework:** feature table and health state, fail-safe threshold, settings with live reload, logging, self-check, badge and panel.
- **P3 Staff numbers:** features 1 and 5.
- **P4 Squad:** features 3 and 9. P0 to P4 make the Day-1 slice, with no date (D-003).
- **P5 Player and match:** features 2 and 4.
- **P6 Colours, presets, per-screen switches and the debug log.**
- **P7 Hardening and docs:** patch-day dry run, display checks, the newest BepInEx build check, README, BepInEx guide, issue form.
- Then the public beta, followed by v1.1, v2 and v3.

## 11. Testing

- Three in-game checks are required before the beta: the forced-error fail-safe test, a spot-check of values against FMLibreEditor on other clubs' staff, and a save and load with the mod on. The spot-check went with the staff numbers in 1.0.0-beta.2, so two are left (D-076).
- The Core unit tests run in every build check and in CI.
- In-game checks run at 1920×1080 on the test save; P7 checked 1440p and 4K through NVIDIA DSR once (D-081).
- Coexistence with ManagerLife and Ewige Tabelle (their screens, F10, save and load) is checked in P1, P4 and P7.

## 12. Left to the build

- Hook strategy per screen (Harmony on binding or table-factory code, or a watch on the visual tree): from the P1 findings. Answered: patches on the game's binding code, the cell's own binding pointed at the number (D-016).
- Jadedness scale and direction: P1. Answered: about -500 to 1000, higher is more jaded (docs/m0-findings.md).
- The fail-safe error threshold and settings reload details: P2. Answered: three errors per feature per session (D-018); one reload of the whole file on the main thread after the last write (D-025).
- Default colour bands for Condition, Sharpness and Jadedness: P4, final in P6. Answered: the game's own bands under every preset (D-044, D-063).
- Exact elements for features 3 to 5: found in game in their phases.

## 13. Risks

- Staff attribute values may not be reachable through FM.UI references. Then M0 fails and T7SEN decides.
- Reused table rows: changes must follow row recycling, or a number shows on the wrong person.
- Each FM27 patch regenerates BepInEx interop and may rename types or elements. The self-check and fail-safe contain this; the fix is a same-day update.
- BepInEx itself can lag behind a game patch.
