# Frame time: staff table scrolling (M0 proof B), 2026-11-26

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, 1920×1080. FM27 Game Pass 0.9.2562.0 (27.1.1+2511875), BepInEx 6.0.0-be.755. T7UI 0.0.1 Release build. Test save only. FM27 caps the frame rate at 60 fps itself.

Method: `Dev.FrameTimer` logs the average and worst frame time every 600 frames. For each run it was switched on just before scrolling and off just after, so the log lines between the two settings reloads belong to that run. Each run: Recruitment, Staff Recruitment, Coaching view (10,000 rows shown), about 40 seconds of mouse-wheel scrolling, then the scrollbar dragged to the end and back to the top twice. Run 1 came first in the session, so no T7UI patch was installed during it.

| Run | T7UI proofs on | Windows (avg ms) | Wheel-scroll windows, mean | Scrollbar-drag windows | Worst frame |
| --- | --- | --- | --- | --- | --- |
| 1 | none (nothing patched) | 16.79, 16.87, 16.83, 18.43, 18.32, 17.46, 17.25, 17.92, 43.02, 34.80 | 17.88 ms | 43.02, 34.80 | 268.36 ms |
| 2 | staff table | 16.80, 16.81, 16.92, 17.36, 19.68, 19.42, 19.12, 23.36 | 18.50 ms (+3.5%) | 23.36 | 117.40 ms |
| 3 | staff table and staff profile | 16.80, 16.93, 17.63, 17.93, 17.76, 21.86 | 17.77 ms (-0.6%) | 21.86 | 117.65 ms |

Windows near 16.8 ms are before the scrolling started (the 60 fps cap). The wheel-scroll windows are compared because the drags were made by hand and differ in length between runs.

Result: with the proofs on, the average while scrolling stays within 10% of the run with nothing patched (+3.5% and -0.6%), and T7SEN saw no stutter in either run. Pass for REQ-PERF-01, with one limit: the 60 fps cap hides any cost that keeps a frame under 16.7 ms, so this check only shows cost in frames that already ran over the cap.
