# Frame time: staff search with a colour preset, 2026-11-28

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, 1920×1080, the game's 60 fps cap. FM27 27.1.1+2511875 (Game Pass), BepInEx 6.0.0-be.755, T7UI 0.0.1 Release (gate run 2). Requirement ID: REQ-PERF-01. Method as in docs/results/2026-11-27-frames-staff-numbers.md: `Dev.FrameTimer` logs the average and worst frame over each 600 frames while T7SEN scrolls the staff search (Recruitment, Staff Recruitment, Coaching view, 18,677 staff found) up and down with the mouse wheel.

| Run | Windows (avg ms) | Mean | Worst frames (ms) | Value callbacks per window |
| --- | --- | --- | --- | --- |
| KRoll93Style, about 20 s | 25.10, 20.73 | 22.92 | 180.96, 88.06 | 9,281; 11,314 |
| Game, about 20 s | 18.17, 23.53, 18.88 | 20.19 | 69.79, 156.90, 95.89 | 6,295; 14,994; 10,146 |
| KRoll93Style, about 40 s | 19.04, 21.95, 21.77, 19.75 | 20.63 | 77.65, 204.24, 126.25, 127.32 | 10,016; 12,913; 11,285; 8,748 |

The first KRoll93Style run had only two windows and the first held a 181 ms frame, so a longer run was made. The 40 s run is 2.2% above the Game preset; all six KRoll93Style windows together are 5.9% above it. Against the P3 run without T7UI on the same table (20.32 ms) the figures are 1.5% and 5.3%. T7SEN saw no stutter. Result: passed, within the 10% budget.
