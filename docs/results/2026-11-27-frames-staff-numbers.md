# Frame time: staff numbers on and off, 2026-11-27

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, 1920×1080, the game's 60 fps cap. FM27 27.1.1+2511875 (Game Pass), BepInEx 6.0.0-be.755, T7UI 0.0.1 Release. Requirement ID: REQ-PERF-01. Method as in the P1 frame check (docs/results/2026-11-26-frames-staff-table.md): `Dev.FrameTimer` logs the average and worst frame over each 600 frames; the run without T7UI came first, with `General.Enabled = false` from the launch, so no game method was patched (D-036). Each run scrolled the table with the mouse wheel to the end and back twice. From P3 the timer line also counts the calls of T7UI's value callback, which runs for every direct-bound text in the game.

## Staff search, Coaching view (the table the budget is set for)

| Run | Windows (avg ms) | Mean | Worst frames (ms) | Value callbacks per window |
| --- | --- | --- | --- | --- |
| A, T7UI off | 21.00, 23.12, 22.56, 21.06, 18.87, 18.75, 18.69, 18.53 | 20.32 | 146.48, 108.00, 607.28, 99.62, 47.73, 62.10, 76.14, 53.23 | 0 |
| B, T7UI on | 18.06, 19.06, 18.87, 18.47, 19.05, 18.37 | 18.65 | 59.34, 54.12, 67.29, 64.03, 95.55, 55.47 | 6,724 to 11,184 |

Ewige Tabelle ran its own club search during run A's first three windows (about 500 log lines between them), which explains the 607 ms frame. Against the five windows after it (mean 19.18 ms), run B is 2.8% faster; against all eight, 8.2% faster. Result: passed, within the 10% budget, no stutter seen.

## Player Database (a busy player table with no staff cells)

| Run | Windows (avg ms, worst ms) | Value callbacks per window |
| --- | --- | --- |
| A, T7UI off | 72.45, 1402.25 (one full window) | 0 |
| B, T7UI on | 96.29, 996.39; 35.46, 295.34 | 27,181; 13,493 |

The game's own loading of 40,427 players dominates this table, and the 600-frame windows fall at different points of each run, so the windows cannot be compared fairly (the first windows differ by 33%; the mean of run B's two windows is 9% below run A). Idle windows on the same screen with T7UI on averaged 16.95 to 17.24 ms with 0 to 4 value callbacks. T7SEN saw no stutter and accepted the result without a longer repeat. Result: no visible stutter; the frame windows are inconclusive.
