# T7UI beta notes

Numbers where FM27 shows words, built so a patch never crashes your game.

One section per release, newest first.

## 1.0.0-beta.4 (FM27 27.2.1)

Released: 2026-12-23

This version fixes the team fixtures box from 1.0.0-beta.3, plus two bugs in the squad tables. If you use team fixtures, please update: 1.0.0-beta.3 shows home matches as away.

To update, close FM27 and replace the `T7UI` folder in `BepInEx\plugins` with the one from the new zip. Your settings file stays as it is, and there are no new settings. I haven't checked this version on 27.2.0.

### What is new

- **Home and away.** In 1.0.0-beta.3 a home match showed (A). The row now has the game's own word, (Home), (Away) or (Neutral), and a dash while the game's values don't fit the match yet.
- **The box stays.** A row used to disappear when one of its texts was missing, and the box went when no row was left. Now that text is a dash and the row stays. The box only goes when the top bar is off screen, when you switch it off, when T7UI switches it off because of an error, or when the bar has no room for a single row. If you have no club, or your club has no reserve or youth team, you get one row of dashes.
- **No match left.** After the season 1.0.0-beta.3 kept a team's last match on screen. The row now says "No upcoming fixtures", which is the game's own text.
- **Room for three rows.** A club with a separate reserve team should now get all three. When the bar is short of room, T7UI leaves out the date first, then the days, then the last rows.
- **Light top bars.** Opponent names were white, so you couldn't read them on a light club colour. They now have the same colour as the team name.
- **Arabic.** The box now runs from right to left, like the game's top bar.
- **Dates.** If the game's date box is missing or the dates stay empty, you see dashes there. Before, that switched the whole feature off.
- **Health panel.** Team fixtures goes back to "not checked yet" after about ten seconds without a full row, and the log says what is missing.
- **Bench slots in Tactics.** If you put a player into an empty bench slot a while after opening the table, the game's icons stayed. That player now gets numbers too.
- **Column headers.** Condition, Match Sharpness and Morale change with the game's language. They used to stay in the old one.
- **Settings file.** If Windows blocks the file for a moment while you save it, T7UI tries again. Before, that change could get lost until your next save.

### What is switched off

Nothing. Every feature is on by default, and on the tested build the badge reads `T7UI ✓ 5/5`.

### What it was tested on

- Windows 11.
- FM27 27.2.1+2536568 (Game Pass 0.9.2701.0).
- BepInEx 6.0.0-be.793.
- Next to ManagerLife, Ewige Tabelle, FM Manager Photo and Heffem Academy Manager.
- The release zip, on a test save: a first start with a new settings file, both teams' rows through away and home matches, Continue past a match, a twelve-day holiday, the Squad and Tactics tables, a bench slot filled late, a player's profile and hover tooltip, a match, and a save and load.
- Team fixtures, on builds from before this release: home and away matches against the teams' own fixtures screens, a dark and a light top bar, pressing Continue past a match, a holiday to the end of the season, a match, no club after resigning, and the switches while the game runs.
- Three rows, a bar that's short of room and a match on neutral ground were tried on a test build made for that.
- Squad and Tactics tables, also before this release: bench slots filled late, and the headers after changing the language.
- The fail-safe, before this release: a forced error switches features off and the game keeps running.
- Display: 1920×1080 only.
- Steam and Epic: not tested yet.
- Game language: English, with a short check in Arabic (one start in Arabic and one change back to English).

### Known issues

- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.
- In the team fixtures box, home or away can be a dash for a moment after you press Continue, and for longer on holiday. The game is late with that value, and T7UI waits until it fits the match. Right when a team moves on to its next match, the row can still show the last match's word for up to about a second. On neutral ground the dash also stays while the opponent has another match to play first, and the row can say (Home) or (Away) for a while if the late value happens to fit.
- After a team's last match of the season, its row shows a wrong number of days for about a second, then a dash. When another match follows, the days can change about a second before the opponent does.
- In Arabic the top bar has less room. When I tried it, the box showed only the teams and their opponents, without the date and the days.
- In 1.0.0-beta.3 the rows could lose their opponents, and the box went with them. T7UI now asks the game for the names again, but they never went missing while I was testing, so I couldn't test that fix. If an opponent stays a dash for you, please report it.
- Not checked in game yet for team fixtures: a club with a separate reserve team, which should get three rows (I've only seen three on a test build), a youth team's match on neutral ground, and moving to another club. If the box looks wrong for your club, please report it.

## 1.0.0-beta.3 (FM27 27.2.1)

Released: 2026-12-22

This version is for FM27 27.2.1 and adds one feature: the next match of your reserve and youth teams in the top bar. Everything from 1.0.0-beta.2 is still there.

To update, close FM27 and replace the `T7UI` folder in `BepInEx\plugins` with the one from the new zip. Your settings file stays, and the new switch is added to it at the first start. I haven't checked this version on 27.2.0.

### What is new

- **Team fixtures.** A small box next to the badge in the game's top bar shows the next match of your reserve team and your top two youth teams. Each team has a row with the opponent, home or away, the date and the days to go. There's room for two rows at most, taken in that order, and fewer or none when the bar is short of room. It's on by default, and `TeamFixtures = false` under `[Features]` in the settings file takes it out.
- **Badge.** It now counts five features: `T7UI ✓ 5/5`.
- **Self-check report.** If I ever ask you to set `Dev.ThrowInHook` for an issue report, the self-check report from that session now says so, and the next start writes a new one. Before this, the test's errors could stay in the report.

### What is switched off

Nothing. Every feature is on by default, and on the tested build the badge reads `T7UI ✓ 5/5`.

### What it was tested on

- Windows 11.
- FM27 27.2.1+2536568 (Game Pass 0.9.2701.0).
- BepInEx 6.0.0-be.793.
- Next to ManagerLife, Ewige Tabelle, FM Manager Photo and Heffem Academy Manager.
- Checked on 27.2.1 with the zip you download: Condition, Sharpness, Morale and the Fatigue numbers in the Squad table and the pre-match team selection, the merged list in a player's profile and in the tooltip on the Squad screen, the Condition % in the match squad bar (expanded and collapsed), the badge and its panel, your own Condition colours, the `SquadTable` screen switch, and saving a game and loading it again.
- Team fixtures on 27.2.1: each row matches that team's fixtures screen. The box came back with the right rows after loading a save and after a match, and the day after the under 21s had played, their row showed the next match.
- The fail-safe on 27.2.1, tried with team fixtures on a build from before this release: a forced error switches the feature off and the game keeps running.
- Last checked on 27.2.0: the table on the Tactics screen.
- I've also played on 27.2.1 since the update came out, and everything has worked.
- Display: 1920×1080 only. Leaving rows out on a shorter bar is not checked in game.
- Steam and Epic: not tested yet.
- Game language: English only.

### Known issues

- The team fixtures box shows home matches as away. This is fixed in 1.0.0-beta.4.
- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.
- Going by its measured size, the team fixtures box only has room for two rows. A club with a separate reserve team should get the reserves and the top youth team, without the second youth team. That isn't checked in game yet.
- Not checked in game yet for team fixtures: a team with no next match, and a club with a light top bar. If the box looks wrong for your club, please report it.

## 1.0.0-beta.2 (FM27 27.2.0)

Released: 2026-12-09

This version is for FM27 27.2.0. On 27.2.0, 1.0.0-beta.1 loads but its staff numbers no longer show (the game rebuilt its staff attribute cells), so please update.

### What is new

- **FM27 27.2.0.** Squad condition, jadedness, merged technicals and match tiles all work on it, and I checked each one in game. The Morale word and the full column headers needed changes, as the game moved the parts T7UI reads.
- **Staff numbers taken out.** FM27 27.2.0 can show staff attributes as numbers itself, in the game's own colours: tick **Use numbers to display non-player attributes** in Preferences → Detailed → Display. With it ticked, the staff profile, Staff Recruitment, All Staff, Coach Assignments and the staff search filters all show numbers. So T7UI's staff numbers and staff search numbers are gone, with their settings.
- **Presets taken out.** `General.Preset` only changed the colours of the staff numbers, so it is gone too, with `Colours.AttributeThresholds` and `Colours.AttributeColours`. The Condition, Sharpness and Jadedness colour overrides stay.
- **Five screen switches taken out:** `StaffProfile`, `StaffSearch`, `StaffRecruitment`, `ClubStaff` and `ManagerCreation`.
- **Badge.** It now counts four features: `T7UI ✓ 4/4`.

Your settings file keeps any lines for the removed settings. They do nothing, and you can delete them.

### What is switched off

Nothing. Every feature is on by default, and on the tested build the badge reads `T7UI ✓ 4/4`.

### What it was tested on

- Windows 11.
- FM27 27.2.0+2531741 (Game Pass 0.9.2667.0).
- BepInEx 6.0.0-be.793.
- Next to ManagerLife, Ewige Tabelle and Heffem Academy.
- Checked on 27.2.0: the fail-safe (a forced error switches the feature off and the game keeps running) and a save and load with T7UI on.
- Steam and Epic: not tested yet.
- Game language: English only.

### Known issues

- Early in a match, before the game shows the players' body-language faces, the rating in an expanded squad bar tile covers the % of the Condition number. It reads properly once the faces show.
- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: the pre-match team selection (squad condition and jadedness), the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.

## 1.0.0-beta.1 (first public beta)

Released: 2026-11-29

This is the first public beta of T7UI, a BepInEx 6 plugin for Football Manager 27 on Windows. It changes only what the game shows on screen: it never writes your saves, the game's data or the game's files.

### What is new

Everything, as this is the first release.

Staff
- **Staff numbers.** Staff attributes show as numbers from 1 to 20 in place of the game's words: the staff profile and its hover card, My Profile, Training Coach Assignments, the club staff table, the recruitment focus scouts, Scouting Assignments and new career manager creation. The numbers stay correct while you scroll long tables.
- **Staff search numbers.** The staff search result cells on the Staff Recruitment screen show numbers. In the search filters, each staff level shows its number range (for example 15-17). You still pick from the game's own list.

Squad
- **Condition and Sharpness.** The Squad and Tactics tables show Condition and Match Sharpness as coloured percentages in place of the icons. Injured players keep the game's injury icon. The Tactics table during a match keeps the game's look.
- **Morale.** The game's own Morale word, without its icon.
- **Full headers.** Full column headers for Condition, Match Sharpness and Morale.
- **Jadedness.** A coloured number in the game's own Fatigue column of the Squad and Tactics tables. T7UI adds no column: some of the game's views (Reports, Injuries, Risk Assessment) already have it, and anywhere else you add it once through the game's column menu.

Players and matches
- **Merged technicals.** For outfield players, Technical and Set Pieces show as one alphabetical list where the game shows both in one column: the player profile and the player hover tooltip on the Squad and Tactics screens. Goalkeepers keep the game's view.
- **Match tiles.** In the squad bar of the live match screen, expanded and collapsed, the coloured Condition % replaces the condition icon. Injured players keep the game's injury icon.

Colours and settings
- **Presets.** Two colour presets for T7UI's numbers: Game (the game's own colours, the default) and KRoll93Style (staff attributes 16+ orange, 11+ green, 6+ white, below 6 grey). Player attributes keep the colours chosen in the game's Preferences.
- **Colour overrides.** Your own thresholds and colours for staff attributes, Condition, Sharpness and Jadedness, under either preset.
- **Switches.** One switch per feature, ten per-screen switches and a master switch. Every change applies when you save the settings file, without a restart, apart from `Dev.SimulateMissingAnchors` (the patch-day dry run), which applies at the next start.
- **Debug log.** `General.DebugLog` adds extra lines to `LogOutput.log` for issue reports.

Settings file: `BepInEx\config\t7sen.fm27.ui.cfg`. Every setting is explained in the README: <https://github.com/T7SEN/fm-t7ui#settings>

Safety and health
- **Fail-safe.** After a game patch, a feature that no longer finds what it needs switches itself off at start. A feature that hits three errors in one session switches itself off for the rest of that session, and T7UI takes its changes out where it safely can. The other features keep working, and the game keeps running.
- **The game's word, never a guess.** Where T7UI cannot read a value, the game's own word stays on screen.
- **Health badge.** A small badge on the main menu and in the game's top bar shows how many of the switched-on features work, with a tick, a warning sign or a cross so it reads the same without colour: `T7UI ✓ 6/6`, `T7UI ⚠ 4/6` or `T7UI ✗ 0/6`.
- **Health panel.** Click the badge to see each feature's state (OK, not checked yet, off, or disabled with the reason). The Copy button copies a block for issue reports.
- **Self-check report.** On the first start, and again after a new version of T7UI, the game or BepInEx, T7UI writes `BepInEx\T7UI\selfcheck-<build>.txt`, keeps it current for that session, and writes one summary line in `LogOutput.log`.

### What is switched off

Nothing. Every feature is on by default. On the tested build every feature found what it needs at start (the badge showed `T7UI ✓ 6/6`), and none switched itself off during the checks.

### What it was tested on

- Windows 11.
- FM27 27.1.1+2511875 (Game Pass 0.9.2562.0).
- BepInEx 6.0.0-be.793. T7UI is built against it and checked on it; older BepInEx builds are not tested with this version. On be.793: the load check, a staff value check against FMLibreEditor, a save and load, and a match. The earlier rounds, the fail-safe's forced-error check among them, ran on be.755.
- Display: 1080p, 1440p and 4K (through DSR), at the game's Small and Larger text scaling.
- Steam and Epic: not tested yet.
- Game language: English only. T7UI reads the numbers from the game's data, not from the words on screen, so it does not depend on the game's language.

### Known issues

- The health badge panel is not shown during a match. Open it from the game's top bar before or after the match.
- Mapped from the game's screens but not checked in game yet: job applicants, set-piece coaches and the recruitment focus analysts (staff numbers), the staff shortlist (staff search numbers), the pre-match team selection (squad condition and jadedness), the player hover tooltip on screens other than Squad and Tactics, individual training and the match player report (merged technicals). If one of them looks wrong, please report it.

### How to report a problem

Open an issue at <https://github.com/T7SEN/fm-t7ui/issues> and use the bug report form. Click the T7UI badge, then Copy, and paste the text into the form. Attach `BepInEx\LogOutput.log` and the self-check report from `BepInEx\T7UI\`.
