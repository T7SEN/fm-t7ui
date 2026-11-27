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
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P3 gate run 1 | 482 of 482 passed | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P3 gate run 1 | Passed | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Dump round 0 with the first P3 build: staff search, filter editor | Failed: staff-search switched itself off (generic value read, D-038); the game showed its own words, no crash; dumps of the filter editor taken | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P3 gate run 2 | 549 of 549 passed | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P3 gate run 3 after the review fixes | 581 of 581 passed | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P3 gate run 3 | Passed | [P3 gate](results/2026-11-26-p3-gate.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Dump round 0 with the fixed build: staff search, filter ranges, a profile, scout assignments, new-career manager screens | Passed; Set Pieces not reachable (no tactic) | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Staff search numbers after scrolling 500+ rows twice, FMLibreEditor spot-check | Passed: 15 of 15 (45 of 45 cells) | [spot-check](results/2026-11-27-spotcheck-staff-numbers.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Staff profile numbers and the hover preview, FMLibreEditor spot-check | Passed: 50 of 50 | [spot-check](results/2026-11-27-spotcheck-staff-numbers.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Frame time scrolling staff search, T7UI off then on | Passed: 2.8% faster with T7UI on, no stutter (60 fps cap) | [frames](results/2026-11-27-frames-staff-numbers.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Frame time scrolling Player Database, T7UI off then on | Inconclusive by frame windows; no stutter seen, accepted by T7SEN | [frames](results/2026-11-27-frames-staff-numbers.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Coach Assignments, My Profile, club staff table, recruitment focus scout dialog | Passed | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Staff search filter ranges and the game's threshold (Is At Least 12-14) | Passed: lowest result 12 | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Live switches: StaffSearch, StaffNumbers, General.Enabled, a hidden screen, one feature on | Passed | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Save and load with both staff features on | Passed | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Coexistence: ManagerLife F10, Ewige Tabelle | Passed | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Forced-error test, both staff features (`Dev.ThrowInHook`) | Passed: one error and one disabled line each, yellow then red with one pulse, game's words, no crash | [P3 in game](results/2026-11-27-p3-ingame.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Design review screenshots: 1080p Normal, 1440p and 4K (DSR) at Text Scaling Small and Larger | Done: no overflow, clipping or small target; three findings changed (D-041), one kept (D-035), light skins not tested (D-040) | [Design review](results/2026-11-27-design-review.md) |
| 2026-11-27 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), design review gate run 2 | 602 of 602 passed | [Design review](results/2026-11-27-design-review.md) |
| 2026-11-27 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), design review gate run 2 | Passed on PowerShell 7 and 5.1 | [Design review](results/2026-11-27-design-review.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Design review recheck: top bar colour read, spacing, panel row icons, white cross on the red bar, main menu badge | Passed | [Design review](results/2026-11-27-design-review.md) |
| 2026-11-27 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Red pulse with the badge in the game's row (`Dev.SimulateAllDisabled`, 120 fps recording) | Passed: one pulse, not clipped, green again with no pulse | [Design review](results/2026-11-27-design-review.md) |
