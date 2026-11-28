# Third preset removed, gate and in-game check, 2026-11-29

Decision D-063. Machine: Windows 11, .NET SDK 10.0.404, repo root. Game: FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.755, T7UI 0.0.1. Test save `t7ui-test`, game date Sat 8/8/2026.

## Gate

Run 1, 00:44, and run 2 after the review fixes, 00:46, the same results:

- `dotnet build -c Release -warnaserror --no-incremental`: 0 warnings, 0 errors.
- `dotnet format --verify-no-changes`: exit 0.
- `dotnet test -c Release`: 1412 of 1412 passed (1429 before; the 17 tests of the removed preset went with it).
- `tools/check-boundary.ps1`: passed on PowerShell 7 and Windows PowerShell 5.1.
- Trace, voice, private, ls-files and git log scans: 0 hits.

## Review

One fresh-context review of every changed file: no blocker or major point. Fixed: D-063 and the settings schema now say what BepInEx does with an old settings line (below); the final newline of docs/decisions.md; one test renamed to match what it checks. Left on purpose: the preset parameter of `PresetBands.SquadDefault`, now unused (D-063).

## In game

The build of gate run 2 deployed with FM27 closed; before the start the settings file was set to `Preset = ColourBlindSafe`, the value the build no longer knows.

| Step | What was done | Result |
| --- | --- | --- |
| 1 | Start, load the test save, open a coach at another club | Passed. One BepInEx warning: `Config value of setting "General.Preset" could not be parsed and will be ignored. Reason: Requested value 'ColourBlindSafe' was not found.` T7UI loaded with all six features installed; the profile showed the game's staff colours; badge ✓ 6/6; BepInEx rewrote the line to `Preset = Game` with "Acceptable values: Game, KRoll93Style" |
| 2 | `Preset = KRoll93Style` while the profile was open | Passed. Log: settings reloaded, 19 shown numbers recoloured |
| 3 | The profile under KRoll93Style | Passed. 19 orange, 11 to 13 green, 6 to 10 white, 3 grey, no box behind any number |
| 4 | `Preset = Game`, then the Squad table | Passed. Condition and Match Sharpness in the game's own colours, Morale words, full headers, the injury cross kept |
| 5 | `Preset = ColourBlindSafe` typed in during play, then the profile again | Passed. One BepInEx warning on that reload, the preset stayed Game, nothing recoloured, no T7UI warning or error |

No T7UI warning or error in the session; ErrorLog.log empty. After the round the settings file is back to `Preset = Game`.
