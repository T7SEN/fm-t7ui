# Building T7UI

Back to the [README](../README.md).

## Build from source

You need:

- The .NET SDK 10.0.405 exactly (`global.json` pins it with no roll forward).
- FM27 installed with BepInEx 6 IL2CPP be.793, started once so BepInEx has generated its interop assemblies. The build references them from your install; they are never part of this repository or a release.

Steps:

1. Point the build at your game folder (the one that holds `fm.exe` and `BepInEx`):

   ```powershell
   $env:FM27_INSTALL = '<game folder>'
   ```

2. Build:

   ```powershell
   dotnet build -c Release
   ```

   `T7UI.dll` and `T7UI.Core.dll` land in `src\T7UI\bin\Release\net6.0\`.

3. Run the Core tests. They need no game install:

   ```powershell
   dotnet test --project tests/T7UI.Core.Tests/T7UI.Core.Tests.csproj -c Release
   ```

4. For a dev copy, close the game and run:

   ```powershell
   pwsh tools/deploy-dev.ps1
   ```

   It refuses to run while `fm.exe` is running, builds Release, and copies only the two DLLs and their `.pdb` files into `BepInEx\plugins\T7UI\`.

## Repository layout

| Path | What |
| --- | --- |
| `src/T7UI.Core` | Game-free logic, unit tested |
| `src/T7UI` | The BepInEx plugin: hooks, UI and settings |
| `tests/T7UI.Core.Tests` | Unit tests for T7UI.Core |
| `tools` | Dev deploy, the Core boundary check, read-only recon |
| `docs` | Guide, settings, health badge, building and design pages, decisions, test log, results, and the release texts and pictures |
| `.github` | Core tests workflow and the issue form |
