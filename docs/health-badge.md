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
- **not checked yet:** its screen has not opened this session.
- **off:** you switched it off.
- **disabled:** it switched itself off, with the reason.

Under the list is a block for issue reports with the T7UI version, the game build and store, the BepInEx build and each feature's state. **Copy** puts that block on the clipboard. Close the panel with a second click on the badge, its **Close** button or Escape.

T7UI also writes a self-check report to `<game folder>\BepInEx\T7UI\selfcheck-<build>.txt`. It is written again on the first start after a new version of T7UI, the game or BepInEx, and it lists each feature's state and the settings in use.

## Team fixtures in the panel

Team fixtures stays at **not checked yet** until its box shows a first row. If your club has no reserve or youth teams, or none of them has a next match, there is no row to show. The box also needs free room in the top bar: when there isn't enough, it leaves out the last rows, or all of them. And it waits while the part of the bar that holds the game's own date box is missing.

A game update that changes where the game keeps the fixtures looks the same to T7UI. If your teams have matches coming up and the bar has room, but no box shows, please report it.

The dates come from the game. If T7UI can't get one before the first row shows, team fixtures switches itself off, and the panel gives one of these reasons:

- **date not formatted:** the game's own date box has changed, or it's gone from its place in the top bar.
- **the date format ... gave no date:** the other texts in a row came in, but no date did for about a minute.

## After a game patch

T7UI finds what it changes by name and checks it at start. If a game patch removed or renamed what a feature needs, that feature switches itself off and the health panel gives the reason. There is one exception: if the patch moved the fixtures themselves, team fixtures stays at **not checked yet**, as described above. The other features keep working, and the badge shows the change at once, for example `T7UI ⚠ 4/5`.

A feature that fails three times in one session also switches itself off for the rest of that session. The game keeps running.

After a game update, BepInEx rebuilds its interop files on the first start, as it did on its very first start. Its setting `UpdateInteropAssemblies` in `BepInEx\config\BepInEx.cfg`, on by default, does this whenever they are out of date.
