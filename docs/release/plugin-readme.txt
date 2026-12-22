T7UI for Football Manager 27
============================

Numbers where FM27 shows words, built so a patch never crashes your game.

T7UI shows Condition, Sharpness and Jadedness as coloured numbers, merges
the Technical and Set Pieces lists, and puts the next match of your reserve
and youth teams in the game's top bar. A health badge tells you which
features work. For staff attributes as numbers, tick "Use numbers to
display non-player attributes" in the game's Preferences (Detailed, Display).

Needs
-----
- Windows
- Football Manager 27
- BepInEx 6 IL2CPP, build be.793

New to BepInEx? Step-by-step guide:
https://github.com/T7SEN/fm-t7ui/blob/main/docs/bepinex-guide.md

Install
-------
1. Close FM27.
2. Copy the T7UI folder from this zip into BepInEx\plugins in your game
   folder, so the files sit in BepInEx\plugins\T7UI\T7UI.dll and
   BepInEx\plugins\T7UI\T7UI.Core.dll.
3. Start FM27. The T7UI badge shows on the main menu.

Settings
--------
BepInEx\config\t7sen.fm27.ui.cfg is created on the first start. Edit it
while the game runs; changes apply when you save the file.

The badge
---------
The badge on the main menu and in the game's top bar shows how many
features work. Click it to see each feature and, if one has switched
itself off, why. A broken feature switches itself off; the game keeps
running.

Uninstall
---------
Close FM27 and delete the folder BepInEx\plugins\T7UI.

Source and issues: https://github.com/T7SEN/fm-t7ui
Licence: GPL-3.0 (see LICENSE)
Inspired by K-roll93's skin.
