# Test log

One line per run: date, game build, BepInEx build, T7UI version, check, result and evidence. A result is written only after the check ran. Raw evidence goes in `docs/results/`.

| Date | Game build | BepInEx | T7UI | Check | Result | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P0 gate run 1 | 5 of 5 passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P0 gate run 1 | Passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P0 gate run 2 | 8 of 8 passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P0 gate run 2 | Passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Load check: launch to the main menu, no save loaded | Passed: exact load line; ManagerLife and Ewige Tabelle loaded; no T7UI warning or error | [P0 load](results/2026-11-26-p0-load.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P1 gate run 1 | 135 of 135 passed | [P1 gate](results/2026-11-26-p1-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P1 gate run 1 | Passed | [P1 gate](results/2026-11-26-p1-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | UI tree dumper (M0 Task 4): five screens dumped on the test save | Passed: five dump files, no T7UI warning or error, ErrorLog.log empty | [M0 in game](m0/ingame.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P1 gate run 2 | 135 of 135 passed | [P1 gate](results/2026-11-26-p1-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P1 gate run 2 | Passed | [P1 gate](results/2026-11-26-p1-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Staff table numbers after scrolling, FMLibreEditor spot-check (M0 proof B) | Passed: 15 of 15 (45 of 45 cells of five rows) | [spot-check](results/2026-11-26-spotcheck-staff-table.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Frame time scrolling staff search, proofs off then on | Passed: +3.5% and -0.6%, no stutter (60 fps cap) | [frames](results/2026-11-26-frames-staff-table.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Staff profile numbers, FMLibreEditor spot-check (M0 proof A) | Passed: 57 of 57 | [spot-check](results/2026-11-26-spotcheck-staff-profile.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Jadedness read against FMLibreEditor (M0 proof C) | Passed: Fatigue equals FMLibreEditor's jadedness (-125) for every player | [spot-check](results/2026-11-26-spotcheck-jadedness.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Save and load with all proofs on | Passed: numbers back, no plugin errors | [P1 in game](results/2026-11-26-p1-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Coexistence: ManagerLife F10, Ewige Tabelle, save | Passed: both work, no plugin errors | [P1 in game](results/2026-11-26-p1-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Forced-error test, all three proofs (`Dev.ThrowInHook`) | Passed: one disabled line per proof, game's words, no crash | [P1 in game](results/2026-11-26-p1-ingame.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P2 gate run 1 | 376 of 376 passed | [P2 gate](results/2026-11-26-p2-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P2 gate run 1 | Passed | [P2 gate](results/2026-11-26-p2-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P2 gate run 2 | 380 of 380 passed | [P2 gate](results/2026-11-26-p2-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P2 gate run 2 | Passed | [P2 gate](results/2026-11-26-p2-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Core unit tests (`dotnet test`), P2 gate run 3 after the in-game fixes | 381 of 381 passed | [P2 gate](results/2026-11-26-p2-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Load, self-check report on a new build, settings sections | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Health badge on the main menu, first build | Failed: the badge cut the game's header buttons short (fixed, D-028) | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Health panel: open, rows, Copy, close by click, Close and Escape | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Health badge in the in-game top bar | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Live settings: Badge.ShowOnMainMenu, Badge.ShowInGame, Features.HealthBadge, General.Enabled, each off and on | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Red badge with one pulse (Dev.SimulateAllDisabled) | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Save and load with the badge and panel, first build | Save and load passed; failed on the panel drawing over the saving screen (fixed, D-030) | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Coexistence: ManagerLife F10, Ewige Tabelle | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Forced-error test, two proofs (`Dev.ThrowInHook`) | Passed: one error and one disabled line per proof, game's words, no crash, red badge with reasons | [P2 in game](results/2026-11-26-p2-ingame.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Recheck after D-028 to D-030: main menu badge, panel, yellow badge, top bar look, panel under the game's overlays | Passed | [P2 in game](results/2026-11-26-p2-ingame.md) |
