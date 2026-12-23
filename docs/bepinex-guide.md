# Installing BepInEx for T7UI

This guide is for players who have never used BepInEx. BepInEx is the mod loader T7UI runs on. You install it once, then T7UI goes into its plugins folder.

T7UI is tested with bleeding-edge build **be.793** of BepInEx 6 IL2CPP, and this guide uses that build.

In this guide, `<game folder>` means the folder that holds `fm.exe`. Step 3 shows how to find it.

## Contents

1. Before you start
2. Download BepInEx be.793
3. Find your game folder
4. Extract BepInEx into the game folder
5. Start the game once and check the log
6. Install T7UI
7. Uninstall

## 1. Before you start

- Close FM27.
- You need a tool that opens zip files. Windows can open them on its own.
- BepInEx brings its own .NET runtime, so you do not need to install .NET.

## 2. Download BepInEx be.793

1. Open the BepInEx bleeding-edge builds page: https://builds.bepinex.dev/projects/bepinex_be
2. Find build **#793**. Newer builds are listed above it.
3. Download the **IL2CPP win-x64** file. Its exact name is:

   ```
   BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip
   ```

   Direct link: https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip

Pick that file and no other. FM27 is a 64-bit IL2CPP game, and the IL2CPP win-x64 file is the one made for such games.

BepInEx 6 has no stable release. T7UI is tested on bleeding-edge build be.793 from the builds page above. This version of T7UI is not tested on any other build, or on the BepInEx 6.0.0 pre-releases.

## 3. Find your game folder

Your game folder is the one that holds `fm.exe`.

- **Game Pass (Xbox app):** the folder you chose for the game in the Xbox app, then the `Content` folder inside it. You are in the right place when you see `fm.exe` and `appxmanifest.xml` side by side.
- **Steam (not tested with T7UI yet):** the folder Steam installed the game into.
- **Epic (not tested with T7UI yet):** the folder Epic installed the game into.

## 4. Extract BepInEx into the game folder

1. Open the zip you downloaded.
2. Extract everything in it, as it is, into `<game folder>`, the folder with `fm.exe`. Do not rename any file; on Game Pass, the note after step 3 renames one.
3. Check the result. Right next to `fm.exe` you now have, among others:
   - the `BepInEx` folder
   - the `dotnet` folder
   - `winhttp.dll`, the small loader that starts BepInEx when the game starts
   - `doorstop_config.ini`

If you see a folder named like the zip with `BepInEx` inside it, the files went one level too deep. Move its contents up into `<game folder>`.

**Game Pass players:** rename `winhttp.dll` to `version.dll` now, before the first start. T7UI was tested on a Game Pass install where the loader has that name. If the game folder already has a `version.dll`, do not rename anything; report it as the [README](../README.md#reporting-a-problem) explains before you go on.

## 5. Start the game once and check the log

1. Start FM27 the way you always do.
2. Wait. The first start with BepInEx can take a while, because BepInEx generates the files it needs to load mods. Do not close the game while it looks stuck. This first start needs an internet connection: BepInEx downloads Unity's base libraries for the game's Unity version from unity.bepinex.dev (the `UnityBaseLibrariesSource` setting in `BepInEx\config\BepInEx.cfg`, whose own description says so).
3. When the main menu shows, close the game.
4. Look in `<game folder>\BepInEx\`. It now holds a `config` folder with `BepInEx.cfg` inside, more folders such as `interop` and `cache`, and the log file `LogOutput.log`.
5. Open `LogOutput.log` in a text editor. Near the top you should see BepInEx's own lines, for example:

   ```
   [Message: Preloader] BepInEx 6.0.0-be.793 - fm (...)
   [Message:   BepInEx] Chainloader initialized
   ```

`LogOutput.log` appears only after BepInEx has started once, so it is the sign that BepInEx runs. If the `BepInEx` folder has no `LogOutput.log` after the game has started, BepInEx did not run. Check step 4 again: the `BepInEx` folder and `winhttp.dll` (`version.dll` on Game Pass) must sit next to `fm.exe`.

The BepInEx documentation names the log `LogOutput.txt`; build be.793 writes `LogOutput.log`.

## 6. Install T7UI

1. Close FM27.
2. Open the T7UI zip and copy its `T7UI` folder into `<game folder>\BepInEx\plugins\`, so you have:

   ```
   <game folder>\BepInEx\plugins\T7UI\T7UI.dll
   <game folder>\BepInEx\plugins\T7UI\T7UI.Core.dll
   ```

3. Start FM27. The T7UI badge shows on the main menu, just right of the header buttons.
4. Open `<game folder>\BepInEx\LogOutput.log` and look for the T7UI line. It reads `T7UI <version> loaded on <game build> (<store>)`, for example:

   ```
   T7UI 1.0.0-beta.4 loaded on 27.2.1+2536568 (GamePass 0.9.2701.0)
   ```

   On Steam and Epic the store part reads `(Steam/Epic)`.

If you see `T7UI <version> failed to start:` instead, or no T7UI line at all, please report it as the [README](../README.md#reporting-a-problem) explains.

The settings file `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` is written at this first start. [Settings](settings.md) explains every setting.

## 7. Uninstall

### T7UI only

1. Close FM27.
2. Delete `<game folder>\BepInEx\plugins\T7UI\`.
3. Optional: delete `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` (your T7UI settings) and `<game folder>\BepInEx\T7UI\` (the self-check reports).

### BepInEx itself

Removing BepInEx also removes every other BepInEx plugin you have installed.

To turn BepInEx off without deleting anything: open `<game folder>\doorstop_config.ini`, find `enabled = true` under `[General]` and change it to `enabled = false`. Change it back to `true` to turn BepInEx on again.

To remove it completely, close FM27 and delete these from `<game folder>`. BepInEx has no official uninstall steps; this list is everything at the top of the be.793 zip:

- the `BepInEx` folder
- the `dotnet` folder
- `doorstop_config.ini`
- `.doorstop_version`
- `changelog.txt`
- `winhttp.dll`, or `version.dll` on Game Pass (renamed in step 4)

Leave every other file alone, `fm.exe` and the game's own folders included.
