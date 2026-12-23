# The health badge and game patches

Back to the [README](../README.md).

## The health badge

The badge shows how many of the features you switched on are working. A feature counts as working until it fails, so one whose screen has not opened yet this session counts too. The badge itself is not counted.

| Badge | Meaning |
| --- | --- |
| T7UI ✓ 5/5 | No feature has switched itself off |
| T7UI ⚠ 4/5 | Some features have switched themselves off |
| T7UI ✗ 0/5 | Every feature has switched itself off |

The icon and the numbers carry the state, so you can read it without colour. In the game the ✗ shows as ×, because the game's font has no ✗. The badge pulses once when it turns to ✗; nothing else moves.

Click the badge to open the health panel. It has one line per feature with its state:

- **OK:** it found what it needs and has worked.
- **not checked yet:** its screen has not opened this session. Team fixtures can go back to this later on, see [below](#team-fixtures).
- **off:** you switched it off.
- **disabled:** it switched itself off, with the reason.

Under the list is a block for issue reports with the T7UI version, the game build and store, the BepInEx build and each feature's state. **Copy** puts that block on the clipboard. Close the panel with a second click on the badge, its **Close** button or Escape.

T7UI also writes a self-check report to `<game folder>\BepInEx\T7UI\selfcheck-<build>.txt`. It is written again on the first start after a new version of T7UI, the game or BepInEx, and it lists each feature's state and the settings in use.

## Team fixtures

Team fixtures reads **OK** once its box has a full row, which means one with no dash in it. A row that says "No upcoming fixtures" counts too. After about ten seconds without a full row, in a bar that has room for one, it goes back to **not checked yet**, and `LogOutput.log` gets a line that names what is missing. It turns to **OK** again by itself.

The box stays in the top bar the whole time:

| In the box | What it means |
| --- | --- |
| A dash in place of a text | The game hasn't given that text yet. For home or away, the game's value may not fit the match yet, for example after Continue or on holiday |
| "No upcoming fixtures" | The team has no match left. The words are the game's own, in the game's language |
| One row with nothing but dashes | T7UI found no team. You have no club, the club has no reserve or youth team, or a game update moved the data |
| A dash for the date in every row | T7UI couldn't make the dates. It needs the game's own date box for that, and the log has a line about the date |
| No date, or no date and no days | The top bar is short of room. After those two, T7UI leaves out the last rows |

You won't see the box when the top bar itself is off screen, as in a match, when you've switched off team fixtures or all of T7UI, or when the bar has no room for even one row or can't be measured (the log says so). It also goes when team fixtures switches itself off, like any other feature.

If your teams have matches coming up and after a minute the box still shows only dashes, or says "No upcoming fixtures", please report it.

## After a game patch

T7UI finds what it changes by name and checks it at start. If a game patch removed or renamed what a feature needs, that feature switches itself off and the health panel gives the reason. There is one exception: if the patch moved the fixtures themselves, T7UI can't tell. The box then fills with dashes, or says "No upcoming fixtures" for a team that does have matches. The other features keep working, and the badge shows the change at once, for example `T7UI ⚠ 4/5`.

A feature that fails three times in one session also switches itself off for the rest of that session. The game keeps running.

After a game update, BepInEx rebuilds its interop files on the first start, as it did on its very first start. Its setting `UpdateInteropAssemblies` in `BepInEx\config\BepInEx.cfg`, on by default, does this whenever they are out of date.
