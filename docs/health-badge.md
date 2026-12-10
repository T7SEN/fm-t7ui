# The health badge and game patches

Back to the [README](../README.md).

## The health badge

The badge shows how many of the features you switched on are working. A feature counts as working until it fails, so one whose screen has not opened yet this session counts too. The badge itself is not counted.

| Badge | Meaning |
| --- | --- |
| T7UI ✓ 4/4 | No feature has switched itself off |
| T7UI ⚠ 3/4 | Some features have switched themselves off |
| T7UI ✗ 0/4 | Every feature has switched itself off |

The icon and the numbers carry the state, so you can read it without colour. In the game the ✗ shows as ×, because the game's font has no ✗. The badge pulses once when it turns to ✗; nothing else moves.

Click the badge to open the health panel. It has one line per feature with its state:

- **OK:** it found what it needs and has worked.
- **not checked yet:** its screen has not opened this session.
- **off:** you switched it off.
- **disabled:** it switched itself off, with the reason.

The panel footer shows the T7UI version, store, game build and BepInEx build. **Copy** puts all of it on the clipboard for an issue report. Close the panel with a second click on the badge, its **Close** button or Escape.

T7UI also writes a self-check report to `<game folder>\BepInEx\T7UI\selfcheck-<build>.txt`. It is written again on the first start after a new version of T7UI, the game or BepInEx, and it lists each feature's state and the settings in use.

## After a game patch

T7UI finds what it changes by name and checks it at start. If a game patch removed or renamed what a feature needs, that feature switches itself off and the health panel gives the reason. The other features keep working, and the badge shows the change at once, for example `T7UI ⚠ 3/4`.

A feature that fails three times in one session also switches itself off for the rest of that session. The game keeps running.

After a game update, BepInEx rebuilds its interop files on the first start, as it did on its very first start. Its setting `UpdateInteropAssemblies` in `BepInEx\config\BepInEx.cfg`, on by default, does this whenever they are out of date.
