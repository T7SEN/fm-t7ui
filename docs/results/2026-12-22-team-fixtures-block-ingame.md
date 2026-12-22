# Team fixtures box, in-game round, 2026-12-22

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793+dbc82f0. Test save `t7ui-test.fm` (Arsenal, Saturday 8 August 2026), never saved during the round. ManagerLife 1.1.10, Ewige Tabelle 4.1.2, FM Manager Photo 1.0.4 and Heffem Academy Manager 1.3.14 loaded. Every settings change went into `BepInEx\config\t7sen.fm27.ui.cfg`, one at a time, with `General.DebugLog = true` for the whole round. At the end the file was byte for byte what it was before the round.

Builds:

- The box with the short date (760d2b2) had its short check earlier the same day: load, main menu and load again, and the switch off and on, all passed (test log).
- Build 1: the box with the weekday date, before its review. Its DLLs read 1.0.0-beta.2+1be5245, as it was not committed yet. It ran the date proof and every step of the round.
- Build 2 is build 1 with the review's fixes. The count for a date that never fills stops once a row has shown a date, the copied date item's index is checked, a date empty from the start gets its debug line, and the install checks two more members. Its DLLs also read +1be5245; its T7UI.dll SHA-256, starting 72bf6a5e99208706, tells it apart. It ran the recheck, from the same source as the commit.

## The date proof

Loading the save showed the box just before `T7UI ✓ 5/5` with "U21 COV U21s (A) Wed Aug 12th In 4 days" over "U18 TOT U18s (A) Sat Aug 15th In 7 days": a weekday and no year, on the right fixtures. With the debug log on, T7UI logged each row's date text when it changed: empty in the first step after the load, then "Wed Aug 12th" for the reserves and top youth slots and "Sat Aug 15th" for the next youth slot. Team fixtures logged no warning and did not switch off.

The order of the words is the game's. The game's own preview of this format reads "Wed 6th Aug", and on this install it showed "Wed Aug 12th". What sets the order (the language, the region or a game setting) was not checked.

## Results on build 1

| Step | Result |
| --- | --- |
| 1. Each row against its team's fixtures | Passed: SQUAD → Arsenal U21s → Fixtures has the next match on Wednesday 12 August 2026 at Coventry U21s, away, and SQUAD → Arsenal U18s → Fixtures has Saturday 15 August 2026 at Tottenham U18s, away. Both rows match in opponent, venue, date and days. The reserves slot gives the under 21s again, as the club has no reserve team, and shows once |
| 2. Continue | Passed for one day: the game stopped on Sunday 9 August with new messages, so the round moved one day instead of a few. Both rows kept their fixture and counted down to "In 3 days" and "In 6 days". The Continue played the first team's friendly, the game rebuilt its top bar, and the box came back by itself, its dates filling one step after the rows bound |
| 3. Start screen and load | Passed twice. The first run closed FM27 and started it again, so it showed a fresh start and load: both rows at "In 4 days" and "In 7 days". The second run stayed in one game session, quitting to the start screen without saving and loading again: the same rows, no old value |
| 4. Switches, live | Passed: `Features.TeamFixtures = false` took the box out, the badge read `✓ 4/4` and the panel showed "Team fixtures: off"; back on, the log showed both rows again. `General.Enabled = false` took out the box and the badge, and the bar looked as the game draws it; back on, the log showed every feature switched on and both rows. Both switch-ons were seen in the log only |
| 5. Badge hidden | Passed: with `Badge.ShowInGame = false` the box sits just before Search, where the badge was, and the menu is untouched; the room grew from 302 to 383 px. Back on, the log showed the room at 302 px again (seen in the log only) |
| 6. Forced error | Passed: with `Dev.ThrowInHook = true` team fixtures threw three test errors within its once-a-second step and switched off with `T7UI team-fixtures disabled: InvalidOperationException: T7UI test throw`. The box went, the badge read `⚠ 4/5`, the panel and its copy block showed the reason, and the self-check report was written again with `Dev: forced errors` and that row |
| 7. Dry run | Passed: after a restart with `Dev.SimulateMissingAnchors = team-fixtures`, the log had `T7UI team-fixtures disabled: anchors not found (simulated by Dev.SimulateMissingAnchors)` at start, before any box work. No box, badge `⚠ 4/5`, the same reason in the panel and in the report, which replaced the forced-error report |
| 8. A match | Passed: T7SEN played the first team's friendly on the match screen (seen at 01:27); the game's instant result panel opened later, so how much of the match ran on screen is not known. The match screen hides the game's whole top bar, so there is no box and no badge during play, and team fixtures logged nothing. After the match the game rebuilt the bar and both rows came back next to `✓ 5/5` with the same dates |
| 9. Frame time | Passed on the idle pair, see below |

T7SEN answered each step with screenshots, which this page describes; the log lines come from the BepInEx log of each session. Apart from the test errors of step 6 and the dry run's line in step 7, T7UI logged no warning or error, and the logs read during the round hold no exception from any plugin.

## Recheck on build 2

| Step | Result |
| --- | --- |
| 1. Load | Passed: both rows with "Wed Aug 12th" and "Sat Aug 15th" next to `✓ 5/5`. The debug log has each row's date once while it was still empty, then filled. No warning, no error, no exception |
| 2. Switch, live | Passed: `Features.TeamFixtures = false` took the box out and the badge read `✓ 4/4`. Back on, the log showed each date empty, then filled, and both rows again (seen in the log only) |

## Frame time

The frame check ran on build 1. Build 2 adds no work to the step beyond a counter, and one check when the date route is built.

`Dev.FrameTimer` logs the average and worst frame every 600 frames. The game ran under a 60 fps cap, so averages sit near 16.7 ms and a small cost can hide under the cap. The worst frame counts too.

| Run | Windows | Average | Worst |
| --- | --- | --- | --- |
| Portal home screen, no input, box off | 6 | 16.82 ms (16.78 to 16.85) | 41.39 ms |
| Portal home screen, no input, box on | 8 | 16.84 ms (16.79 to 16.89) | 45.74 ms in the first window after switching on, then 33.56 to 44.35 ms |

With the box on, the average is 0.1% above the run without it, inside the 10% budget, and the worst frames stay in the same range. The 2026-12-21 round gave 0.4% for the tiles. Team fixtures does no work per table row, only one step a second in the top bar, so the idle pair on a screen that shows the box is the fair test. That is why this check sits on this page and not in a frames file of its own, which is meant for a table scroll.

## Not run in this round

| Check | Why |
| --- | --- |
| Three rows | The test save has no reserve team |
| A team with no next fixture | On the test save every team has a next match within a week |
| The switch-off for a date that never fills | The date filled every time, so nothing was counted in game. The Core tests cover the count: the 60th step in a row, once only, a step with a full row ending the count, and a new start after the feature is switched off |
| A date item whose index is not 1 | Needs a game update. The check is in the code only |
| A game update that removes the text-format function or gives it a new GUID | What the game does with a function it cannot find is not known. The install checks only the GUID's form, not that the game has the function |
| A load that never opens the Portal | Every load in the round opened the Portal first, and the Portal's message tiles use the same function. A session where the game has not loaded that function for its own texts was not seen |
| A club with a light top bar | Arsenal's bar is red (D-040) |
| A second game language | English only. The format is meant to give the player's language |
| Other screen sizes and text scaling | No longer tested (D-081) |
| Steam and Epic | No tester |

The open points of the [2026-12-21 round](2026-12-21-team-fixtures-ingame.md) still hold for the box: a team whose next fixture goes, a data path renamed by a game update, and something placed before the badge's group.
