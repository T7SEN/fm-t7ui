# T7UI beta notes

Numbers where FM27 shows words, built so a patch never crashes your game.

## [FILL] (first public beta)

This is the first public beta of T7UI, a BepInEx 6 plugin for Football Manager 27 on Windows.

### What is new

Everything, as this is the first release.

Staff
- **Staff numbers.** Staff attributes show as numbers from 1 to 20 in place of the game's words: the staff profile and its hover card, My Profile, Coach Assignments, the club staff table, the recruitment focus scouts, Scouting Assignments and new career manager creation. The numbers stay correct while you scroll long tables.
- **Staff search numbers.** The staff search result cells show numbers, and the search filters show the number range behind each of the game's levels.

Squad
- **Condition and Sharpness.** The Squad and Tactics tables show Condition and Match Sharpness as coloured percentages. Injured players keep the game's injury icon.
- **Morale.** The game's own Morale word, without its icon.
- **Full headers.** Full column headers in the Squad and Tactics tables.
- **Jadedness.** Jadedness as a number in the game's own Fatigue column of the Squad and Tactics tables.

Players and matches
- **Merged technicals.** For outfield players, Technical and Set Pieces attributes show as one alphabetical list where the game shows both in one column, such as the player profile and the player hover tooltip.
- **Match tiles.** In the live match squad bar, a coloured Condition % replaces the condition icon, in both the expanded and the collapsed bar.

Colours and settings
- **Presets.** Two colour presets for T7UI's numbers: Game (the game's own colours, the default) and KRoll93Style (staff attributes 16+ orange, 11+ green, 6+ white, below 6 grey). Player attributes keep the colours chosen in the game's Preferences.
- **Colour overrides.** Your own thresholds and colours for staff attributes, Condition, Sharpness and Jadedness, under either preset.
- **Switches.** One switch per feature, ten per-screen switches and a master switch. Every change applies when you save the settings file, without a restart, apart from the Dev dry run key, which applies at the next start.
- **Debug log.** `General.DebugLog` adds extra lines to `LogOutput.log` for issue reports.

Safety and health
- **Fail-safe.** If a feature hits three errors in a session, it switches itself off for the rest of that session and T7UI takes its changes out where it safely can. The game keeps running.
- **Health badge.** A small badge on the main menu and in the game's top bar shows how many of the switched-on features work, with a tick, a warning sign or a cross so it reads the same without colour.
- **Health panel.** Click the badge to see each feature's state and, for a disabled feature, the reason. The Copy button copies a block for issue reports.
- **Self-check report.** On the first start on a new game build or a new T7UI version, T7UI writes `BepInEx\T7UI\selfcheck-<build>.txt` and one summary line in `LogOutput.log`.

Settings file: `BepInEx\config\t7sen.fm27.ui.cfg`.

### What is switched off

Nothing. Every feature passed its checks on the tested build.

### What it was tested on

- Windows 11
- FM27 27.1.1+2511875 (Game Pass 0.9.2562.0)
- BepInEx 6.0.0-be.793. On this build: the load check, a staff value check against FMLibreEditor, a save and load, and a match. The earlier rounds, the fail-safe's forced-error check among them, ran on be.755.
- Steam and Epic: not tested yet.
- Game language: English only. T7UI reads the numbers from the game's data, not from the words on screen, so it does not depend on the game's language.

Not checked in game yet (mapped from the game's screens): job applicants, set-piece coaches and the recruitment focus analysts (staff numbers), the staff shortlist (staff search numbers), the pre-match team selection (squad condition and jadedness), the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals).

### Known issues

- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- [FILL]

### How to report a problem

Open an issue at https://github.com/T7SEN/fm-t7ui/issues and use the bug report form. Click the T7UI badge, then Copy, and paste the text into the form.
