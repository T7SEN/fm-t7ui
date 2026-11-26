# Spot-check: staff table numbers after scrolling (M0 proof B), 2026-11-26

Machine: T7SEN's PC (RTX 4060 Ti), Windows 11, 1920×1080. FM27 Game Pass 0.9.2562.0 (27.1.1+2511875), BepInEx 6.0.0-be.755. T7UI 0.0.1 Release build with `Dev.ProofStaffTable = true`. Test save only. FMLibreEditor 0.5.5, read only, on the same save at the same in-game date (13 Jul 2026).

Steps:

1. Recruitment, Staff Recruitment, view Coaching: 19,244 people found, the first 10,000 shown. The table shows nine coaching attribute columns (GK, Att, Def, Fit, Pos, Tec, TCo, Set, Yng) as words.
2. With the proof switched on, the view was changed away and back: the attribute columns showed numbers in the game's band colours.
3. The list was scrolled with the mouse wheel for about 40 seconds three times, and the scrollbar was dragged to the end of the 10,000 rows and back to the top six times in all. The log counted about 10,000 row binds and as many unbinds.
4. T7SEN took screenshots at the top, the middle, the bottom and the top again. Five staff at other clubs were chosen from them and looked up in FMLibreEditor's Staff view.

Result: 15 of 15 chosen cells match, and so do all 45 cells of the nine coaching columns for these five rows.

| Row | Staff (club) | Checked cells | T7UI | FMLibreEditor |
| --- | --- | --- | --- | --- |
| Top | Marcel Abanoz (RB Leipzig) | Fitness, Possession, Set Pieces | 16, 9, 1 | 16, 9, 1 |
| Middle | Jason Euell (Preston) | Attacking, Possession, Tactical | 13, 11, 13 | 13, 11, 13 |
| Middle | Yannick Euvrard (Brighton) | Defending, Tactical, Set Pieces | 10, 12, 17 | 10, 12, 17 |
| Bottom | Ed Leng (Man Utd) | Fitness, Tactical, Working with Youngsters | 16, 12, 6 | 16, 12, 6 |
| Top again | Antonio Abades (Sevilla) | Goalkeeping, Possession, Working with Youngsters | 9, 8, 15 | 9, 8, 15 |

Row recycling: the first sixteen rows showed the same numbers before and after scrolling, and every number fits the band of the word the game showed before the proof was on (for example Godwin Ababio: Unsuited 3, Average 10, Competent 8 and 7, Reasonable 6). The log reported 297 cells per view set to numbers, none waiting and none skipped.

Screenshots are kept with the project notes, outside the repository.
