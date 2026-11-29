# Frame time: match tiles, 2026-11-28

Machine and build as in the P5 in-game checks of the same day, the game's 60 fps cap, so no window can average below 16.67 ms. Requirement ID: REQ-PERF-01. `Dev.FrameTimer` logs the average and worst frame over each 600 frames, with the value callbacks and, from P5, the match tile value callbacks and the object list binds. Run A had match tiles off from the launch (`Features.MatchTiles = false`, its patches not installed, D-036): the match ran 30 seconds with the bar expanded and 30 seconds collapsed. Match tiles were then switched on live, and run B ran 30 seconds collapsed and 30 seconds expanded.

| Run | Windows while playing (avg ms) | Mean | Worst frames (ms) |
| --- | --- | --- | --- |
| A, match tiles off | 16.74, 16.79, 16.71, 17.02 | 16.82 | 38.9, 63.8, 29.8, 60.6 |
| B, match tiles on | 16.75, 16.78, 16.67, 16.68, 16.75, 16.67, 16.97, 18.69, 16.72 | 16.96 | up to 83.0, and one of 1,208.8 |

Run B's mean is 0.8% above run A's, within the 10% budget; without the window that holds the long frame it is 16.75 ms. The one 1,208.8 ms frame came at about the first expand of the bar in that match. Four later switches between expanded and collapsed, with match tiles on, had worst frames of 80, 47, 23, 27, 74 and 30 ms, so the long frame did not repeat. Whose it was (the game building the expanded bar, or T7UI's first expanded tiles) is not known. Result: passed on averages.

In the two rechecks (match tiles on from the launch) the first mid-match expand had a worst frame of 225.7 ms and then 40.1 ms, and the windows around it averaged 16.67 to 17.48 ms. The 1.2 s frame did not come back, so it is recorded as seen once and not reproduced.

Follow-up 2026-11-29 (P7): the same match from the same save, the bar collapsed at kick-off and first expanded at minute 10, gave a worst frame of 677.26 ms with match tiles off and 172.47 ms with them on, so the long first-expand frame is the game's own work ([P7 in game](2026-11-29-p7-ingame.md)).
