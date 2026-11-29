# Self-check report after a BepInEx update, 2026-11-29

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.793+dbc82f0 (D-068), T7UI 0.0.1 with decision D-070. ManagerLife 1.1.10 and Ewige Tabelle 4.1.1 loaded in both sessions. Every Dev key in the settings file off or empty, so neither session was a dry run.

Checks REQ-HEALTH-01 as amended by D-070: the report is written again when its `BepInEx:` line names another build than the one running, and then kept.

## Before

`BepInEx\T7UI\selfcheck-27.1.1-2511875.txt` was written at 02:04:04 on be.755 by T7UI 0.0.1 (`BepInEx: 6.0.0-be.755+3fab71a`, `Badge: T7UI ✓ 5/5`). The be.793 sessions after it left it alone, because the rule of D-064 read only the `T7UI:` and `Dev:` lines.

## Gate

| Command | Run 1 | Run 2 (after the review) |
| --- | --- | --- |
| `dotnet build -c Release -warnaserror --no-incremental` | 0 warnings, 0 errors | 0 warnings, 0 errors |
| `dotnet format --verify-no-changes` | exit 0 | exit 0 |
| `dotnet test -c Release` | 1466 of 1466 passed | 1468 of 1468 passed |
| `tools/check-boundary.ps1` | passed on PowerShell 7 and 5.1 | passed on PowerShell 7 and 5.1 |
| Trace, voice and private scans, changed files | trace 6 hits, all `[FILL]` or `[CONFIRM]` placeholders; voice 0; private 0 | the same |

Written test first: with the new tests in place and the rule still reading only the version line, 27 of 1466 tests failed, every one a new header line or null argument test. The review between the runs found no defect; two test rows were added for values that differ only in letter case.

## Deploy

`tools/deploy-dev.ps1` at 07:36 with `fm.exe` not running: `T7UI.dll` and `T7UI.Core.dll` (Release) copied to `BepInEx\plugins\T7UI\`.

## Step 1: first start after the fix

Start to the main menu, then quit. The report was written again at 07:51:50:

```
T7UI self-check
T7UI: 0.0.1
Game: 27.1.1+2511875
Store: GamePass 0.9.2562.0
BepInEx: 6.0.0-be.793+dbc82f0
Written: 2026-11-29 07:51:50
Badge: T7UI ✓ 6/6
```

The rows list the badge as OK and the six features as not checked yet, since only the main menu was open. `LogOutput.log`: `BepInEx 6.0.0-be.793`, T7UI 0.0.1 loaded, every feature installed, the summary line `T7UI self-check: 6 of 6 working (0 OK, 6 not checked yet, 0 disabled, 0 off), report selfcheck-27.1.1-2511875.txt`, the badge on the main menu, no T7UI warning or error. The one Il2CppInterop warning of every be.793 start showed again (`Class::Init signatures have been exhausted, using a substitute!`). Result: passed.

## Step 2: the next start

Start to the main menu, then quit. The report is byte for byte the file from step 1, still dated 07:51:50. `LogOutput.log` (07:53): every feature installed, the badge on the main menu, no `T7UI self-check:` line (it is logged only with a session's first write), no T7UI warning or error, the same Il2CppInterop warning. Result: passed.
