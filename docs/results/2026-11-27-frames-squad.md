# Frame time: squad features, 2026-11-27

Machine and builds as in the P4 in-game checks of the same day, the game's 60 fps cap. Requirement ID: REQ-PERF-01. Method as in P1 and P3: `Dev.FrameTimer` logs the average and worst frame over each 600 frames and, from P3, how often the game's text value callback ran, which T7UI's staff and squad engines both patch for every direct-bound text in the game. Run A had T7UI off from the launch (`General.Enabled = false`, nothing patched, D-036); run B had every feature on, on the final P4 build. Each run scrolled the table with the mouse wheel to the end and back twice.

## Squad table, Selection Info (26 players, the table P4 changes)

| Run | Windows (avg ms, worst ms) | Value callbacks per window |
| --- | --- | --- |
| A, T7UI off, first start | 16.84, 55.01; 17.00, 63.38; 16.88, 48.82; 16.86, 57.33 | 0 |
| A, T7UI off, second start | 16.96, 34.05 | 0 |
| B, T7UI on | 16.93, 53.84 | 81 |

Run B is 0.2% below the second start's run A and inside the first start's range. Result: passed.

## Player Database, Selection Info (38,984 players, a big table P4 does not change)

| Run | Windows while scrolling (avg ms, worst ms) | Value callbacks per window | Mean |
| --- | --- | --- | --- |
| A, T7UI off | 39.08, 297.25; 23.70, 198.01 | 0 | 31.39 |
| B, T7UI on | 36.15, 620.25; 32.42, 554.91 | 4,049; 7,067 | 34.29 |

Windows of run B while not scrolling: 17.11 to 17.19 ms, no value callback. Run B's scroll windows are 9.2% above run A's, within the 10% budget. As in P3, the game loads the table's players while it scrolls and each 600-frame window falls at a different point of the scroll, so these windows are coarse; in P3 the same screen with T7UI off had a 1,402 ms frame. T7SEN saw only the game's own loading stutters. Result: passed.
