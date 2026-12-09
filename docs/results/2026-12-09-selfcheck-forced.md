# Self-check report after the forced-error test, 2026-12-09

Checks REQ-HEALTH-01 as amended by D-078: a report written in a session where `Dev.ThrowInHook` threw carries `Dev: forced errors`, and the next normal start writes it again.

## Before

The forced-error test left no mark in the report. `SelfCheckReport.ShouldWrite` keeps a report whose `T7UI:`, `Game:`, `Store:` and `BepInEx:` lines match the running session and that has no `Dev:` line (D-070), so the next normal start kept a report written during the test, and it listed the features the test had switched off as disabled.

## Gate

| Command | Result |
| --- | --- |
| `dotnet build -c Release -warnaserror` | 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | exit 0 |
| `dotnet test -c Release` | 1133 of 1133 passed (1125 before, 8 new) |
| `tools/check-boundary.ps1` | passed |
| Trace, voice, private, ls-files and git log scans | 0 hits |

## Deploy

`tools/deploy-dev.ps1` at 22:57 with `fm.exe` not running: `T7UI.dll` and `T7UI.Core.dll` (Release) copied to `BepInEx\plugins\T7UI\`. The report in the install before the check was written at 21:52:36 with badge `T7UI ✓ 4/4` and no `Dev:` line.

## Step 1: forced error on the test save

`Dev.ThrowInHook = true` set in the settings file before the start (the only change). Start, Load Game → `t7ui-test`, Squad, wait for the badge, quit to desktop.

The report in the install matched the session and had no `Dev:` line, so the session kept it at start. At the first forced error the session took it over: the summary line `T7UI self-check: 4 of 4 working (0 OK, 4 not checked yet, 0 disabled, 0 off)` comes right after the first `merged-technicals error` line. The report written at 23:01:12:

```
T7UI self-check
T7UI: 1.0.0-beta.2
Game: 27.2.0+2531741
Store: GamePass 0.9.2667.0
BepInEx: 6.0.0-be.793+dbc82f0
Written: 2026-12-09 23:01:12
Badge: T7UI ⚠ 2/4
Dev: forced errors
Colour overrides: none
Screens off: none
Debug log: off

OK: badge (Health badge)
disabled: squad-condition (Squad condition): InvalidOperationException: T7UI test throw
not checked yet: jadedness (Jadedness)
disabled: merged-technicals (Merged technicals): InvalidOperationException: T7UI test throw
not checked yet: match-tiles (Match tiles)
```

The log has one error line and one disabled line each for `squad-condition` and `merged-technicals`, and both features went back to the game's own display. Passed. `Dev.ThrowInHook` set back to false afterwards; the settings file then equal to its copy from before.

## Step 2: normal start

Every Dev key off. Start to the main menu, wait for the badge, quit; no save loaded.

The session found the `Dev:` line and wrote the report again at 23:04:28:

```
T7UI self-check
T7UI: 1.0.0-beta.2
Game: 27.2.0+2531741
Store: GamePass 0.9.2667.0
BepInEx: 6.0.0-be.793+dbc82f0
Written: 2026-12-09 23:04:28
Badge: T7UI ✓ 4/4
Colour overrides: none
Screens off: none
Debug log: off

OK: badge (Health badge)
not checked yet: squad-condition (Squad condition)
not checked yet: jadedness (Jadedness)
not checked yet: merged-technicals (Merged technicals)
not checked yet: match-tiles (Match tiles)
```

No `Dev:` line and no disabled feature; the log has the usual summary line and no T7UI error. Passed. A third start, which should keep this report, wasn't run in game; the Core tests cover it.
