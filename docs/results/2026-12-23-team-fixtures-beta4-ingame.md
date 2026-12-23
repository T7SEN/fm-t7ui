# Team fixtures fixes, in-game round, 2026-12-23

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793+dbc82f0. Saves: `t7ui-test.fm` (Arsenal, 8 August 2026, red bar) and `t7ui-test-may.fm`, a copy of a Man City career at 5 May 2036 (light blue bar). Neither was saved during the round. `General.DebugLog` was on throughout.

T7SEN played every step and sent screenshots and three videos. Settings were changed in the file while the game ran, and the log was read after each step.

All builds read 1.0.0-beta.3+0359932, because nothing was committed yet:

- Build 1: the reworked box. It never showed (step 1).
- Build 2: the box fixed. Steps 3 to 12.
- Build 3: late bench slots and a manager without a club fixed. Steps 13 to 21.
- A throwaway build, never committed, with the first team as an extra row and a bar that could be made narrow. Steps 23 to 25.
- Build 4: build 3 with room for three rows. Steps 27 to 29.
- Build 5: languages read from right to left fixed. Steps 31 to 35.
- Build 6: the fixes from a second review. Steps 37 and 38. This is the code that was committed, apart from the wording of comments.

The steps that only closed the game aren't listed.

## Team fixtures

| Step | Result |
| --- | --- |
| 1. Load the Arsenal save | Failed on build 1: the texts were right in the log, but the box never showed, because its hidden rows measured 0 high |
| 3. Load again | Passed: "U21 COV U21s (Away) Wed Aug 12th In 4 days" over "U18 TOT U18s (Away) Sat Aug 15th In 7 days", badge 5/5 |
| 4. Switches, live | Passed: `Features.TeamFixtures` off took the box out and the badge read 4/4. That switch back on, and `General.Enabled` off and on, were seen in the log only |
| 5. Badge hidden | Passed: the box stays and moves into the badge's place |
| 6. Start screen and load | Passed: both rows again, no old value |
| 8. A match, then the rebuilt bar | Passed: both rows came back after an instant result |
| 9 and 10. Continue to 13 August | Passed: the days count down, and after the Coventry match the under 21s' row moved to "BNT (Away) Tue Aug 18th". Their Fixtures screen has Barnet on 18 August as A |
| 11. Resign | Failed on build 2: with no club both rows ended on "No upcoming fixtures" for the old teams. The old matches stayed up for about eight seconds first |
| 14. Resign again | Passed on build 3: the box ends as one row of dashes |
| 15. Home match, light bar | Passed: "U21 FUL U21s (Home) Mon May 5th Today", where 1.0.0-beta.3 says (A), over "U18 MID U18s (Away) Sat May 10th In 5 days". Dark text, easy to read on the light bar |
| 16 and 17. Continue to 6 May | Passed: the under 21s' row moved to "ARS U21s (Away) Tue May 13th" with no rebuilt bar. For a moment the game still gave "Home" for the new match, and the row had a dash there. Their Fixtures screen has the match as A |
| 18. A match on the light bar | Passed: both rows came back |
| 19. Continue to 11 May | Passed: the under 18s' row moved from an away match to "NOR U18s (Home) Wed May 14th". Their Fixtures screen has it as H |
| 20. Holiday to 5 June | Passed: both rows say "No upcoming fixtures". On the way there the log has dashes for the venue and no wrong word |
| 21. Forced error | Passed: three features switched off with their reason, the badge read ⚠ 2/5 and the game ran on. The next start wrote the self-check report again |
| 23. Three rows (throwaway build) | Passed: three rows fit the bar and the letters stay clear of each other |
| 24. A narrow bar (throwaway build) | Passed: as the room shrinks the date goes, then the days, then the box, and all of it comes back. Each change took one frame of the recording, and nothing else in the bar moved |
| 25. Neutral match (throwaway build, first team) | Passed: a dash while the opponent, Man City, had another match first, then "MCI (Neutral)" from four days before the match. The Portal has it as N |
| 27. Frame time | Passed, see below |
| 28. English to Arabic, live | Failed on build 4: the game mirrors its bar for Arabic. T7UI measured the free space on the wrong side, and the box shrank and disappeared |
| 31. Load in Arabic | Passed on build 5: the box stays, with the team on the right. It leaves out the date and the days, because Arabic texts are longer: it would need 322 px with the days, and the bar has 246 |
| 33. Arabic to English, live | Passed: the box turned back, dates included, and the room was 302 px again, the same as before the change. The dates now read "Wed 12th Aug" instead of "Wed Aug 12th". What changed the order was not checked |
| 35. Dry run | Passed: with `Dev.SimulateMissingAnchors = team-fixtures` there is no box, the badge reads ⚠ 4/5 and the panel gives the reason |

## Squad and Tactics tables

| Step | Result |
| --- | --- |
| 7. A bench slot filled late | Failed on build 2, and 1.0.0-beta.3 has the same code: on the Tactics screen, players put into a bench slot more than ten seconds after the table opened kept the game's icons |
| 13. The same again | Passed on build 3: S1 to S5 show Condition, Sharpness and the Morale word |
| 29. Headers after a change to Arabic | Failed on build 4, and 1.0.0-beta.3 has the same code: the numbers and the Morale words were right, but Condition, Match Sharpness and Morale stayed English in the header |
| 32. Headers, started in Arabic | Passed on build 5: all three in Arabic |
| 33. Headers after a change to English | Passed: all three in English |
| 37 and 38. Switched off and on with an empty bench | Passed on build 6: after `General.Enabled` went off and on, two bench slots were filled and both players got their numbers and the Morale word |

Besides the test errors of step 21 and the dry run's line, T7UI logged one kind of warning, "no full row for 10 seconds" with what is missing: in step 1 for the box that never showed, in step 14 without a club and in step 20 on the holiday. No log has an exception apart from the forced ones.

## Frame time

`Dev.FrameTimer`, windows of 600 frames, Portal, no input, 60 fps cap, build 4.

| Run | Windows | Average | Worst |
| --- | --- | --- | --- |
| Box on | 7 | 16.77 ms (16.73 to 16.81) | 28.31 to 40.45 ms |
| Box off | 7 | 16.80 ms (16.74 to 16.87) | 32.09 to 52.48 ms |

The box went on, off, on and off again, and the window in which it was switched counts for the new state. It costs nothing that can be seen here. The cap hides small costs, as it did in the [2026-12-22 round](2026-12-22-team-fixtures-block-ingame.md).

## Not run in this round

| Check | Why |
| --- | --- |
| English to Arabic, live, on the fixed build | Only the change back was run, and a start in Arabic |
| "No upcoming fixtures" in Arabic | Not reached |
| The empty opponent after a rebuilt bar | It did not happen in this round, with the bar rebuilt after two matches, so the fix was not seen working. T7UI now binds an empty text again, which only the Core tests cover |
| A neutral match of a youth team | None came up. The first team's row on the throwaway build used the same rule |
| Three rows from a club's own teams | Neither club has a separate reserve team, so three rows were seen on the throwaway build only |
| A manager who takes a new club after resigning | Too long for this round. Build 6 looks for the new club's teams about every thirty seconds, and that step has not run in game |
| The frame time of builds 5 and 6 | They add no work to a normal step beyond a few comparisons |
| Steam and Epic | No tester |

## Afterwards

The 1.0.0-beta.3 release went back in, its DLLs byte for byte the ones in the release zip, with the settings file, the self-check report and the other plugins' data from before the round.
