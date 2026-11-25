# Test log

One line per run: date, game build, BepInEx build, T7UI version, check, result and evidence. A result is written only after the check ran. Raw evidence goes in `docs/results/`.

| Date | Game build | BepInEx | T7UI | Check | Result | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P0 gate run 1 | 5 of 5 passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P0 gate run 1 | Passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core unit tests (`dotnet test`), P0 gate run 2 | 8 of 8 passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | not used | not used | 0.0.1 | Core boundary (`tools/check-boundary.ps1`), P0 gate run 2 | Passed | [P0 gate](results/2026-11-26-p0-gate.md) |
| 2026-11-26 | 27.1.1+2511875 (GamePass 0.9.2562.0) | 6.0.0-be.755 | 0.0.1 | Load check: launch to the main menu, no save loaded | Passed: exact load line; ManagerLife and Ewige Tabelle loaded; no T7UI warning or error | [P0 load](results/2026-11-26-p0-load.md) |
