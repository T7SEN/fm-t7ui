# Spot-check: staff profile numbers (M0 proof A), 2026-11-26

Machine and builds as in the staff table spot-check of the same day. T7UI 0.0.1 Release build with `Dev.ProofStaffProfile = true`. Test save only. FMLibreEditor 0.5.5, read only, same save and in-game date (13 Jul 2026).

Steps: T7SEN opened the profiles of three staff at other clubs, Coaching tab, and sent screenshots. The values were compared with FMLibreEditor's Staff view of the same people.

Result: 57 of 57 match (15 required). Each profile shows 19 numbers: nine coaching, five mental and five knowledge attributes. The colours are the game's own bands.

| Staff (club) | Coaching (Att, Def, Fit, GK, Pos, Set, Tac, Tec, Yng) | Mental (Adapt, Auth, Det, Mot, PM) | Knowledge (JPA, JPP, JSA, Neg, TK) | FMLibreEditor |
| --- | --- | --- | --- | --- |
| Jason Euell (Preston) | 13, 6, 5, 1, 11, 10, 13, 12, 15 | 10, 10, 15, 13, 16 | 11, 11, 5, 7, 11 | same |
| Yannick Euvrard (Brighton) | 10, 10, 6, 1, 9, 17, 12, 8, 11 | 14, 8, 10, 9, 12 | 10, 10, 8, 8, 14 | same |
| Ed Leng (Man Utd) | 9, 9, 16, 2, 9, 8, 12, 9, 6 | 10, 13, 11, 14, 14 | 9, 9, 12, 4, 13 | same |

The proof's own check in the log agrees: for each profile, 19 cells were switched to the number and all 19 fit the band class the game gave the word (0 mismatches, none showing 0). Training, Coach Assignments uses the same cell: its 13 attribute cells showed numbers that fit their bands.

Screenshots are kept with the project notes, outside the repository.
