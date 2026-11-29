# Installing BepInEx for T7UI

This guide is for players who have never used BepInEx. BepInEx is the mod loader T7UI runs on. You install it once, then T7UI goes into its plugins folder.

T7UI is tested with BepInEx 6 IL2CPP build **be.755**. The newest bleeding-edge build, be.793, was also tried: T7UI loaded, its staff, squad and merged list screens worked and nothing logged an error. This guide uses be.755.

In this guide, `<game folder>` means the folder that holds `fm.exe`. Step 3 shows how to find it.

## Contents

1. Before you start
2. Download BepInEx be.755
3. Find your game folder
4. Extract BepInEx into the game folder
5. Start the game once and check the log
6. Install T7UI
7. Uninstall

## 1. Before you start

- Close FM27.
- You need a tool that opens zip files. Windows can open them on its own.
- BepInEx brings its own .NET runtime, so you do not need to install .NET.

## 2. Download BepInEx be.755

1. Open the BepInEx bleeding-edge builds page: https://builds.bepinex.dev/projects/bepinex_be
2. Find build **#755**.
3. Download the **IL2CPP win-x64** file. Its exact name is:

   ```
   BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755+3fab71a.zip
   ```

   Direct link: https://builds.bepinex.dev/projects/bepinex_be/755/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755%2B3fab71a.zip

Pick that file and no other. FM27 is a 64-bit IL2CPP game, and the IL2CPP win-x64 file is the one made for such games.

BepInEx 6 has no stable release. T7UI is tested on bleeding-edge build be.755 from the builds page above. The older BepInEx 6.0.0 pre-releases are not tested with T7UI.

## 3. Find your game folder

Your game folder is the one that holds `fm.exe`.

- **Game Pass (Xbox app):** the folder you chose for the game in the Xbox app, then the `Content` folder inside it. You are in the right place when you see `fm.exe` and `appxmanifest.xml` side by side. If Windows does not let you copy files into this folder: [CONFIRM] (what Game Pass players need to set in the Xbox app).
- **Steam (not tested with T7UI yet):** `steamapps\common\Football Manager 27\` inside your Steam library folder [CONFIRM].
- **Epic (not tested with T7UI yet):** the folder Epic installed the game into. [CONFIRM] (the default path)

## 4. Extract BepInEx into the game folder

1. Open the zip you downloaded.
2. Extract everything in it, as it is, into `<game folder>`, the folder with `fm.exe`. Do not rename any file.
3. Check the result. Right next to `fm.exe` you now have, among others:
   - the `BepInEx` folder
   - the `dotnet` folder
   - `winhttp.dll`, the small loader that starts BepInEx when the game starts
   - `doorstop_config.ini`

If you see a folder named like the zip with `BepInEx` inside it, the files went one level too deep. Move its contents up into `<game folder>`.

**Game Pass players:** T7UI was tested on a Game Pass install where the same loader file is named `version.dll` instead of `winhttp.dll`. Whether `winhttp.dll`, as the zip names it, starts BepInEx on Game Pass is [CONFIRM]. Keep the name from the zip for now; step 5 shows how to tell whether BepInEx started.

## 5. Start the game once and check the log

1. Start FM27 the way you always do.
2. Wait. The first start with BepInEx can take a while, because BepInEx generates the files it needs to load mods. Do not close the game while it looks stuck. This first start needs an internet connection: BepInEx downloads Unity's base libraries for the game's Unity version from unity.bepinex.dev (the `UnityBaseLibrariesSource` setting in `BepInEx\config\BepInEx.cfg`, whose own description says so).
3. When the main menu shows, close the game.
4. Look in `<game folder>\BepInEx\`. It now holds a `config` folder with `BepInEx.cfg` inside, more folders such as `interop` and `cache`, and the log file `LogOutput.log`.
5. Open `LogOutput.log` in a text editor. Near the top you should see BepInEx's own lines, for example:

   ```
   [Message: Preloader] BepInEx 6.0.0-be.755 - fm (...)
   [Message:   BepInEx] Chainloader initialized
   ```

`LogOutput.log` appears only after BepInEx has started once, so it is the sign that BepInEx runs. If the `BepInEx` folder has no `LogOutput.log` after the game has started, BepInEx did not run. Check step 4 again: the `BepInEx` folder and `winhttp.dll` must sit next to `fm.exe`.

On Game Pass, if step 4 looks right and there is still no `LogOutput.log`: close the game, rename `winhttp.dll` to `version.dll`, and start the game again. Do this only when the game folder has no `version.dll` already. `version.dll` is the name in the setup T7UI was tested with; whether the rename fixes a Game Pass install where BepInEx does not start is [CONFIRM].

The BepInEx documentation names the log `LogOutput.txt`; build be.755 writes `LogOutput.log`.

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
   T7UI 0.0.1 loaded on 27.1.1+2511875 (GamePass 0.9.2562.0)
   ```

   On Steam and Epic the store part reads `(Steam/Epic)`.

If you see `T7UI <version> failed to start:` instead, or no T7UI line at all, please report it as the [README](../README.md#reporting-a-problem) explains.

The settings file `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` is written at this first start. The [README](../README.md#settings) explains every setting.

## 7. Uninstall

### T7UI only

1. Close FM27.
2. Delete `<game folder>\BepInEx\plugins\T7UI\`.
3. Optional: delete `<game folder>\BepInEx\config\t7sen.fm27.ui.cfg` (your T7UI settings) and `<game folder>\BepInEx\T7UI\` (the self-check reports).

### BepInEx itself

Removing BepInEx also removes every other BepInEx plugin you have installed.

To turn BepInEx off without deleting anything: open `<game folder>\doorstop_config.ini`, find `enabled = true` under `[General]` and change it to `enabled = false`. Change it back to `true` to turn BepInEx on again.

To remove it completely, close FM27 and delete these from `<game folder>`. They are the files and folders the BepInEx zip put there [CONFIRM] (no official uninstall steps exist for this list):

- the `BepInEx` folder
- the `dotnet` folder
- `doorstop_config.ini`
- `.doorstop_version`
- `winhttp.dll`, or `version.dll` if you renamed it in step 5

Leave every other file alone, `fm.exe` and the game's own folders included.
