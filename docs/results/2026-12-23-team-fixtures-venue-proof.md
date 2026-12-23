# Team fixtures venue proof, in-game check, 2026-12-23

Machine: Windows 11, RTX 4060 Ti, 1920×1080. FM27 27.2.1+2536568 (Game Pass 0.9.2701.0), BepInEx 6.0.0-be.793+dbc82f0. T7UI 1.0.0-beta.3 with a throwaway probe, never committed and taken out after this check. Saves: `t7ui-test.fm` (Arsenal, 8 August 2026) and `t7ui-test-may.fm`, a copy of a Man City career at 5 May 2036.

In 1.0.0-beta.3 the team fixtures box shows (A) for a home match. This check looked for a value in the game's data that gives the right venue, and for what the game gives when a team has no match left.

## What the probe did

It added hidden texts to the top bar and wrote every change of their values to the log. For the reserve, youth and first teams they covered `NextFixture.MatchVenueShort`, `NextFixture.MatchVenue`, `NextFixture.HomeTeam.Name`, `NextMatchLocation`, `NextMatchLocationString`, the opponent's own `NextMatchLocationString` and the values the box uses now. A second build bound three of the venue values again on every new date and every 2 seconds.

T7SEN ran the steps in the Man City save. The Arsenal save was only loaded, with all its teams away.

## Venue

| Next match | The game's screen | `MatchVenueShort` | `NextMatchLocation` | `NextMatchLocationString` |
| --- | --- | --- | --- | --- |
| Man City U21s v Fulham U21s, 5 May 2036 | H (Fixtures) | A, wrong | 1 | Home |
| Man City U18s v Middlesbrough U18s, 10 May | A (Fixtures) | A | 2 | Away |
| Man City U18s v Norwich U18s, 14 May | H (Fixtures) | A, wrong | 1 | Home |
| Man City v PSG, 6 May | H (Portal) | H | 1 | Home |
| Man City v Hull, 11 May | A (Portal) | A | 2 | Away |
| Man City v Everton, 17 May | N (Portal) | N | 3 | Neutral |

`NextMatchLocation` was right for all six. A neutral match was seen for the first team only; no youth team had one coming up.

## When the value changes

- On a normal Continue to 11 May the under 18s' next match became Norwich, and `NextMatchLocation` went from 2 to 1 about 5 seconds after the opponent and the date. That change was seen once.
- On a holiday from 5 May to 5 June it kept its value of 5 May for every team, whatever the next match was, and changed when the holiday ended. Binding it again didn't help. At the end of an earlier holiday, on 15 May, it changed 0.8 seconds before the first team's opponent did, so it can also run ahead.
- `HomeTeam.Name` followed each new match in under a second, on the holiday too. So did the first team's `MatchVenueShort`. The youth teams' `MatchVenueShort` read A for every match, home or away.
- The opponent's own `NextMatchLocationString` followed just as fast on both holidays. Turned round (their Home is our Away), it fitted all ten matches whose venue was on a screenshot: the six above, Tottenham U21s at home, Leeds and Ipswich away, and Newcastle on neutral ground. It is about the opponent's next match, though. If they play someone else first it could be wrong, and that never came up.

## No match left

On 5 June 2036 no team had a match left, and the game's date box said "No upcoming fixtures". The team fixtures box still showed the last matches: "TOT U21s (A) Wed May 21st In 156 days" and "SOU U18s (A) Sat May 17th In 156 days". The texts under `NextFixture` keep their last value when the match goes away, and `NextMatchDaysText` keeps counting up. `MatchVenueShort` came back empty when it was bound again; no other text was tried. `NextMatchLocation` was empty for all three teams once the holiday was over.

The game's own "No upcoming fixtures" text also filled in a text of T7UI's.

## The other two bugs

- **Opponent empty after the top bar is rebuilt:** not reproduced. The bar was built seven times over two game starts, and both rows filled in six of them. The seventh came right after a match and was gone again after 0.3 seconds. By then the youth teams had their name, days and venue, but nothing under `NextFixture`. The probe was set to bind the opponent again when it was empty next to a date. That never happened, so the fix is untested.
- **White opponent names on a light bar:** seen in the Man City save. With `IgnoreEmbeddedDataStyling` on, the same text came without the game's colour tag. How it looks in the box is not checked yet.

## What the fix needs

- Read the venue from `NextMatchLocation`: 1 is home, 2 away, 3 neutral. It is a number, so the game's language doesn't matter.
- Don't show the old letter while that number is behind or ahead of the match. `HomeTeam.Name` tells home from away at once, but not neutral. The opponent's value tells all three, if their next match is the same one.
- Bind a row's texts again when its match goes away, and show the game's own text instead.
