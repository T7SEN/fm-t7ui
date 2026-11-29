# Pin refresh in-game round, 2026-11-29

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.793+dbc82f0 (D-068), T7UI 0.0.1 built against the be.793 interop (pin refresh gate run 1). ManagerLife 1.1.10 and Ewige Tabelle 4.1.1 loaded.

The round checks that the build made against be.793 loads, then runs the three checks required before the beta on be.793.

## Step 1: load check

Launch to the main menu, no save loaded. `LogOutput.log`: `BepInEx 6.0.0-be.793`, ManagerLife, Ewige Tabelle and T7UI loaded, the load line `T7UI 0.0.1 loaded on 27.1.1+2511875 (GamePass 0.9.2562.0)`, every feature installed, `T7UI badge shown on the main menu`, no T7UI warning or error. The one Il2CppInterop warning of every be.793 start showed again right after ManagerLife loaded (`Class::Init signatures have been exhausted, using a substitute!`). T7SEN's screenshot: badge `T7UI ✓ 6/6` on the main menu; the health panel lists the badge OK and the six features "not checked yet", and its copy block reads `T7UI 0.0.1`, `Game 27.1.1+2511875 (GamePass 0.9.2562.0)`, `BepInEx 6.0.0-be.793+dbc82f0`. Result: passed.

## Step 2: value spot-check against FMLibreEditor (REQ-STAFF-01)

Test save `t7ui-test.fm`, Recruitment → Staff Recruitment, then Godwin Ababio, Under 21s Head Coach at Telstar (another club; the same coach as the final round), staff profile, Coaching tab, against FMLibreEditor 0.5.5's Staff tab. Compared from the two screenshots: 19 of 19 values shown match (Attacking 10, Defending 8, Fitness 7, Goalkeeping 3, Possession 10, Set Pieces 6, Tactical 10, Technical 10, Working With Youngsters 10; Adaptability 19, Authority 12, Determination 12, Motivating 11, People Management 13; Judging Player Ability 10, Judging Player Potential 11, Judging Staff Ability 11, Negotiating 10, Tactical Knowledge 11). Top bar badge `T7UI ✓ 6/6`. The log shows staff-search applied on the staff search table and staff-numbers applied on the profile cells, no T7UI warning or error. Result: passed.

## Step 3: save and load, then a match (REQ-CORE-08, REQ-MATCH-01)

The log, in order: the Squad table with its full headers (Condition, Match Sharpness, Morale) and its texts added, then the merged list (10 + 4 rows); ManagerLife logged the save of `t7ui-test` and the same save loading again; after the reload, the Tactics table's full headers (Condition, Sharpness, Morale) and its texts added, then the first expanded and the first collapsed match tile changed. No T7UI warning or error in the whole session. T7SEN's screenshots: an outfield player's profile with Technical and Set Pieces as one alphabetical list of 14 rows; the Squad table with coloured Condition and Match Sharpness percentages, the game's injury icon for the injured player and the Morale word without its icon (narrow headers end in the game's own ellipsis, D-051); the match of the day (Athletic Club v Arsenal) with all 11 expanded tiles reading Condition %, rating, face (89% to 99%) and all 11 collapsed tiles reading position, coloured Condition %, rating. Badge `T7UI ✓ 6/6`. Result: passed.

## Step 4: forced error, not run

Not run on be.793. T7SEN stopped the round after step 3: the move did not break the plugin, so the rest needs no repeat ("There is no need to test everything again"). The forced-error check last passed on be.755 with the final build (2026-11-29-final-ingame.md, step 5). The settings file was not changed in this round; it matches its copy from before the round byte for byte.

## Summary

On be.793: the load check, the staff value spot check (19 of 19) and the save and load with a match passed, with no T7UI warning or error. Not run on be.793: the forced error.
