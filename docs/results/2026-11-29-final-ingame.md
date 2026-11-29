# Final in-game round, 2026-11-29

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), BepInEx 6.0.0-be.755, T7UI 0.0.1 with the final review's fixes (D-067). Test save `t7ui-test.fm`. ManagerLife 1.1.10 and Ewige Tabelle 4.1.1 loaded. Settings changed only in `BepInEx\config\t7sen.fm27.ui.cfg`: `General.DebugLog` on for the round and `Dev.ThrowInHook` for the forced error, one named line at a time; at the end the file matched its copy from before the round line by line.

The round checks the paths the final review changed and runs the three checks required before the beta on the build that is committed.

## Step 1: the icon-plus-word Morale column (REQ-SQUAD-04, D-051, D-067 items 1 and 14)

Squad screen, the game's Dynamics view, which shows the `morale` column (cell PlayerMoraleCell). No earlier round had opened a view with this column.

| Build | Result |
| --- | --- |
| Gate run 2 build | Partly failed. The log showed the column read as MoraleIcon, the game's own bind and its first value reaching T7UI's texts, the full header "Morale", and no T7UI warning or error: the cell kind fix holds (before it, the first bind would have thrown). But the game's Morale icon still showed next to the word, against D-051 item 2 |
| With the icon fix (min-width 0 and visibility hidden) | Passed: only the game's words show (Good, Really Good, Quite Good, Very Good, Extremely Good), no icon; the word stays where the game places it; badge `T7UI ✓ 6/6`; no T7UI warning or error |

## Step 2: value spot-check against FMLibreEditor (REQ-STAFF-01)

Godwin Ababio, Under 21s Head Coach at SC Telstar (another club), staff profile, Coaching tab. Compared from the two screenshots: 19 of 19 values shown match FMLibreEditor (Attacking 10, Defending 8, Fitness 7, Goalkeeping 3, Possession 10, Set Pieces 6, Tactical 10, Technical 10, Working With Youngsters 10; Adaptability 19, Authority 12, Determination 12, Motivating 11, People Management 13; Judging Player Ability 10, Judging Player Potential 11, Judging Staff Ability 11, Negotiating 10, Tactical Knowledge 11). Result: passed.

## Step 3: save and load, then a match (REQ-CORE-08, REQ-MATCH-01)

The test save saved (ManagerLife logged the save), the same save loaded again, then the match of the day (Athletic Club v Arsenal) started. Expanded squad bar: all 11 tiles read Condition %, rating, face (88% to 99%). Collapsed bar: all 11 read position, coloured Condition %, rating. The Squad and Tactics cells and headers applied again after the load; the log's match tile lines show the first expanded and collapsed tile changed and match tiles OK; no T7UI warning or error. Result: passed. This is the first run of match tiles after a reload.

## Step 4: the merged list's culture and the staff screens (REQ-PLAYER-03, D-060, D-067 item 8)

A new session (the game was started again), an outfield player's profile, then Club → Staff and a staff member's hover card. The log has one debug line naming the culture and where it came from: en-US from the game's default culture, game language "english (us)", game default culture "en-US"; the merged list ordered 10 + 4 rows. No "language changed" line. Staff numbers applied on the club staff table and in the profile cells. Result: passed.

## Step 5: forced error (REQ-CORE-03, REQ-CORE-04, D-067 item 4)

`Dev.ThrowInHook = true` while the game ran, then several staff hover cards, a staff profile and the health panel.

| Check | Result |
| --- | --- |
| Log | For merged-technicals, staff-numbers, squad-condition and staff-search: one error line, then the disabled line at the third error with "T7UI test throw"; staff-numbers switched off live (648 table cell visits, 3 profile or scout texts); squad-condition switched off live (26 texts removed); no tool stopped, no other warning |
| Badge | `T7UI ⚠ 2/6` |
| Panel | The four features disabled with their reason; jadedness and match tiles "not checked yet" (their screens were not used); the copy block with the version and the game and BepInEx builds |
| Screens | The staff hover cards opened after the stop, the staff profile and the All Staff table show the game's words |
| The game runs | Yes |

Result: passed.

## Not run in this round

| Check | Why |
| --- | --- |
| Frame time | The fixes add no per-row or per-frame work: one style write per Morale icon, a once-a-second panel check of at most 8 match lists, and less work per dropdown bind |
| The loose cell limit (4096 profile and scout cells) | Not reachable in a short round; covered by reading the code |
| A staff engine tool stopping by itself | The forced-error switch throws only in game methods, never in tools (D-017), so a tool stop cannot be made on demand |
| Coexistence | ManagerLife loaded and tracked the save and load; its panel was not opened |
