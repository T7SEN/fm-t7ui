# Team fixtures, in-game round, 2026-12-21

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793+dbc82f0. Test save `t7ui-test.fm` (Arsenal, Saturday 8 August 2026), never saved during the round. ManagerLife 1.1.10, Ewige Tabelle 4.1.2, FM Manager Photo 1.0.4 and Heffem Academy Manager 1.3.14 loaded. Settings changed only in `BepInEx\config\t7sen.fm27.ui.cfg`, one line at a time, with `General.DebugLog = true` for the whole round so the log carries the feature's counts line.

Builds:

- Build 1: 1.0.0-beta.2+72f854f, team fixtures as committed before this round. It ran only the first load in step 1.
- Build 2: build 1 plus the room fix below, for every other step. Its DLLs still read +72f854f, as the fix was not committed yet.
- Build 3: the committed code. On top of build 2 the dry-run setting's description lists team-fixtures, the install checks only the text bindings team fixtures uses (not the match tiles' icon members), and a shown tile goes as soon as its texts stop being full, even in a step where T7UI cannot measure the bar. T7SEN ran the short recheck on it at the end.

## Step 1 on build 1: one tile, not two

Loading the save showed one tile, "Under 21s 8/12/2026" over "COV U21s A In 4 days", then the badge at `T7UI ✓ 5/5`. The under 18s tile never showed, and the log had no warning or error.

The counts line told why. The game's top bar shares its free space half and half between the menu and its right part, which holds the badge row. The room only counted the right part's half: 139 px before any tile. As a tile shows, that half shrinks by half the tile's width, so the room only grew to 200 px with the first tile in. Two tiles needed 238 px, so the second could never fit.

The fix: the room divides the right part's free space by its share of the bar's free space. The share is the right part's flex-grow over the flex-grow of the bar's visible children, read from the layout, so here the room is the whole free space, 302 px, and it stays the same as tiles show. The Core tests came first (1228 in all), then the plugin. T7UI still writes nothing to the game's elements.

## Results on build 2

| Step | Result |
| --- | --- |
| 1. Load the save | Passed: "Under 21s 8/12/2026, COV U21s A In 4 days" and "Under 18s 8/15/2026, TOT U18s A In 7 days" just before `T7UI ✓ 5/5`, with a clear gap after LIFE; nothing covered. Both tiles showed in the same step (room 302, share 50%). The dates read in the game's short format, the same as the date box's "8/8/2026". Log: `first tile shown`, `shown 2 tiles`, no warning or error |
| 2. Each tile against its team's fixtures | Passed by comparison: the values equal the fixtures screens T7SEN took earlier the same day for the proof check, on the same save at the same game date, which was never saved in between: under 21s at Coventry U21s on Wednesday 12 August 2026, under 18s at Tottenham U18s on Saturday 15 August 2026. The fixtures screens were not opened again in this round. The reserves slot gives the under 21s again, as the club has no reserve team, and shows once |
| 3. One Continue | Passed: Sunday 9 August, "In 3 days" and "In 6 days", same dates. The Continue played the first team's friendly as an instant result; the game rebuilt its top bar afterwards and the tiles came back on their own within about three seconds |
| 4. Main menu and reload | Passed: quit to the start screen without saving and loaded the save again: both tiles back with "In 4 days" and "In 7 days", no old value, no `shown 0 tiles` line |
| 5. Switches, live | Passed: `Features.TeamFixtures = false` took the tiles out and the badge read `✓ 4/4`; back on, both tiles returned. `General.Enabled = false` took the tiles and the badge out, and the bar looked as the game draws it; back on, both returned |
| 6. Badge hidden | Passed: with `Badge.ShowInGame = false` both tiles sit just before Search, where the badge was, and the menu is untouched |
| 7. Forced error | Passed: with `Dev.ThrowInHook = true` team fixtures threw three test errors within its once-a-second step: one warning line for the first, then `T7UI team-fixtures disabled: InvalidOperationException: T7UI test throw`. The tiles went, the badge read `⚠ 4/5` and the panel showed "Team fixtures: disabled: InvalidOperationException: T7UI test throw". The self-check report was written again with `Dev: forced errors` and that row. While FM27 was quitting, merged technicals and squad condition each logged one test error from their own hooks, as every guarded hook throws in this test; neither reached three |
| 8. Dry run | Passed: after a restart with `Dev.SimulateMissingAnchors = team-fixtures`: `T7UI team-fixtures disabled: anchors not found (simulated by Dev.SimulateMissingAnchors)` at start, no counts line and no tiles, badge `⚠ 4/5`, the same reason in the panel and in the report, which replaced the forced-error report |
| 10. A match | Passed: the match screen hides the game's whole top bar, so there are no tiles and no badge during play, and the log has no line from team fixtures. With no bar the step has nowhere to put the row and does nothing; the date function was ready from the first screen of the session, so the wait for the date box does not run again. After the match the game rebuilt the bar and both tiles came back next to `✓ 5/5` |
| 11. Frame time | Passed on the idle pair, see below |

Apart from the test errors of step 7 and the dry run's line in step 8, T7UI logged no warning or error, and the three sessions' logs hold no other exception from any plugin.

## Recheck on build 3

| Check | Result |
| --- | --- |
| Load the save | Passed: both tiles as in step 1 just before `T7UI ✓ 5/5`, both in one step (room 302, share 50%); the log has no T7UI warning or error and no exception. The settings file now lists team-fixtures among the dry run's ids |
| `Features.TeamFixtures` off, then on, live | Passed: off, no tiles and `✓ 4/4` on screen; on, `shown 2 tiles` and room 302 in the log (no screenshot) |

## Frame time

`Dev.FrameTimer` logs the average and worst frame every 600 frames. The game ran under a 60 fps cap, so averages sit near 16.7 ms and a small cost can hide under the cap. The worst frame counts too.

| Run | Windows | Average | Worst |
| --- | --- | --- | --- |
| Portal home screen, no input, tiles off | 4 | 17.14 ms (16.92 to 17.52) | 54.56 ms |
| Portal home screen, no input, tiles on | 6 | 17.21 ms (16.90 to 17.71); 17.36 ms for the first four | 73.78 ms in the first window after switching on, then 36.97 to 47.18 ms |

With tiles on, the average is 0.4% above the run without them (1.3% over the first four windows), inside the 10% budget, and the later windows show no stutter. Team fixtures does no work per table row, only one step a second in the top bar, so the idle pair on the screen that shows the tiles is the fair test.

A scroll pair on the Squad table ran first and is not comparable: the run with tiles opened another squad screen and bound 4359 squad values against 62 in the run without, and another plugin's club search ran inside it. It gives no verdict either way.

## Not run in this round

| Check | Why |
| --- | --- |
| Other screen sizes, window sizes and text scaling | No longer tested (D-081). How tiles drop when the bar is short is covered only by the Core tests of the arithmetic; reading the bar's layout and leaving a tile out were not seen in game on build 2 |
| A team with no next fixture | On the test save every team had a next match within a week. The Core tests cover a text that reads empty. Whether the game empties a bound text when a team runs out of fixtures is still open |
| A club with a light top bar | Arsenal's bar is red. The tiles use the badge's text class, which follows a light bar, but that was not seen in game |
| A second game language | As in earlier rounds, English only |
| Steam and Epic | No tester |

## Open points

| Point | State |
| --- | --- |
| The dry-run setting's description | Fixed after the round to list team-fixtures; the settings file showed it at the build 3 start |
| A team whose next fixture goes | The step runs once a second, so for up to a second a tile can show what its texts hold before the step drops it. If the game keeps a text's last value when its path stops leading anywhere, a played fixture could stay. It needs a check on a save where a team runs out of fixtures |
| A data path renamed by a patch | The texts would not bind, no tile would show, and the feature would stay "not checked yet" with the reason only in the debug log. A club without reserve or youth teams looks the same, so T7UI cannot tell the two apart |
| Something placed before the badge's group | Anything another plugin put in the bar's right part before the group would count as free room. Nothing is there on 27.2.1 |
| Log and report after a forced error | At the first test error the log said `self-check: 5 of 5 working`, and the report written with it was then written again when the third error switched the feature off, reading `⚠ 4/5`, without a second log line. The forced-error report has worked this way since D-078 |
| Pre-match team selection | The log shows T7UI's squad cells and full headers on the Tactics table of the pre-match screen. Seen in the log only, no picture, so it stays unchecked in the player docs |
