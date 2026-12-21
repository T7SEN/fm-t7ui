# Team fixtures proof, in-game check, 2026-12-21

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793+dbc82f0. T7UI 1.0.0-beta.2 with a throwaway proof switch, `Dev.FixturesProof`, never committed and taken out after this check. Test save `t7ui-test.fm` (Arsenal, 8 August 2026).

This check asked whether T7UI can read the next match of the club's other teams from the game's data, on any screen, and show it next to the health badge.

## What the proof did

With the switch on, T7UI put plain texts in two places of the top bar: next to the badge, and inside the game's date box. There were three slots, `human.Club.ReservesTeam`, `human.Club.HighestLevelYouthTeam` and `human.Club.SecondHighestLevelYouthTeam`, each with five values: `TeamTypeStringTypeOnly`, `NextFixture.TeamOpponent.AbbreviatedName`, `NextFixture.MatchVenueShort`, `NextMatchDaysText` and `NextFixture.FixtureDate`. Every text pointed straight at its game path, the same way the match tiles do it.

## Results

| Step | Result |
| --- | --- |
| Load the save, Portal home screen (first build) | Failed: nothing showed. A UI dump showed the row next to the badge was there and every text held its path, but none had been bound. A text added under elements the game has already bound waits for their next bind, and the top bar hardly ever binds again. The date box was 18 levels under the top bar layer and the search stopped at 14 |
| Load the save, Portal home screen (fixed build: the proof binds its own texts, as the match tiles do, and searches 24 levels) | Passed in both places: 15 of 15 texts bound on the first try. Reserves slot: Under 21s, COV U21s, A, In 4 days. Top youth slot: Under 21s, the same. Second youth slot: Under 18s, TOT U18s, A, In 7 days |
| Each team's own fixtures screen | Passed: Arsenal U21s next play Coventry U21s away on Wed 12 Aug 2026, Arsenal U18s play Tottenham U18s away on Sat 15 Aug 2026 |
| One Continue to Sun 9 Aug | Passed: In 3 days, In 3 days, In 6 days, with nothing rebuilt by T7UI |
| Main menu, then load the save again | Passed: both rows came back with the same values, no error in the log |
| Switch off while the game runs | Passed: `T7UI fixtures-proof removed` in the log; both rows gone; the badge (`✓ 4/4`) and the date box looked as before |

The session logged no T7UI error.

## What this means for the feature

- The paths resolve in the top bar next to the badge, which shows on every screen, so the date box isn't needed.
- T7UI has to bind its own texts once they are in place. The game won't do it.
- The game gives the U21s for the reserves slot when a club has no reserve team, so the same team can come up twice. A slot whose team is already shown gets dropped.
- `FixtureDate` reads as a raw game date (`GameDate { Data1 = 265609273, Type = FmdateSiDate }`), so the tile needs the date box's own date function to show a real date.
- The opponent name comes with the game's link styling, the same as everywhere else in the game.
- After a reload the badge goes back to the start of its row, in front of anything T7UI added earlier. The tiles have to be placed next to the badge itself, not just at the start of the row.
