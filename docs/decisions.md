# Decisions

Every departure from the project brief, and every choice later work depends on, with its date and reason. Entries are never deleted: a decision that changes later is marked replaced and a new entry follows.

## D-001 Core tests target net10.0 (2026-11-25)

- **Decision:** `tests/T7UI.Core.Tests` targets net10.0 and builds with .NET SDK 10.0.404.
- **Brief said:** xUnit on .NET 8.
- **Why:** .NET 8 and .NET 9 reached end of support on 2026-11-10. .NET 10 is the long-term support release, supported to 2028-11-14. Decided by T7SEN.
- **Effect:** the plugin and Core still target net6.0, the runtime BepInEx bundles (6.0.7).

## D-002 BepInEx be.755 now, the newest bleeding-edge build before the beta (2026-11-25)

- **Decision:** development runs on BepInEx 6.0.0-be.755. Before the public beta, T7UI is tested on the newest bleeding-edge build (be.793 at setup).
- **Brief said:** test be.788 before the beta.
- **Why:** be.788 is no longer the newest build, and the other plugins installed on the test machine are tested on be.755. Decided by T7SEN.

## D-003 The Day-1 slice has no date (2026-11-25)

- **Decision:** the Day-1 slice is phases P0 to P4 and has no target date.
- **Brief said:** the Day-1 slice was planned for 2026-11-25.
- **Why:** decided by T7SEN.

## D-004 The design and the M0 plan enter the repository as clean rewrites (2026-11-25)

- **Decision:** `docs/design.md` and `docs/plans/m0.md` are rewrites of the approved design and M0 plan, with the brief's corrections applied: a public beta after version 1 (the original design said after version 2), the health badge, switches per screen, colour presets, the three required in-game checks, and a failed M0 that stops the work for a decision.
- **Why:** the originals hold local paths and working notes that do not belong in a public repository. Decided by T7SEN.

## D-005 A separate test save for in-game tests (2026-11-25)

- **Decision:** every in-game test uses a separate test save copied from a backup. The career save is backed up before the first in-game test and is never loaded with a dev build.
- **Brief said:** back up the active save before the first in-game test.
- **Why:** a dev build must never touch the save that matters. Decided by T7SEN.

## D-006 No game-derived files in the repository (2026-11-25)

- **Decision:** interop assemblies, game files, decompiled code and template dumps never enter the repository or a release. Raw recon output is kept outside the repository; only our own written findings go into `docs/`. Visual checks of game screens are screenshots taken in game.
- **Original M0 plan said:** write template dumps and interop listings under `docs/m0/`.
- **Why:** that output is derived from the game's code and cannot be published. Decided by T7SEN.

## D-007 Recorded fact: no .NET SDK was installed at setup (2026-11-25)

- **Brief said:** a .NET 8 SDK is installed.
- **Fact:** no .NET SDK was installed. .NET SDK 10.0.404 was installed for this project, matching D-001.

## D-008 The solution file is T7UI.slnx (2026-11-26)

- **Decision:** the solution is `T7UI.slnx`, the XML solution format.
- **Why:** it is what `dotnet new sln` creates on .NET SDK 10.0.404, and `dotnet build`, `dotnet test` and `dotnet format` on that SDK read it.

## D-009 Source files carry SPDX GPL-3.0-only (2026-11-25)

- **Decision:** every source file starts with `SPDX-License-Identifier: GPL-3.0-only`. For C# files, `.editorconfig` sets it as the file header and `dotnet format` enforces it (IDE0073).
- **Brief said:** GPL-3.0, without choosing "only" or "or later".
- **Why:** decided by T7SEN.

## D-010 Packages come from nuget.org only, set in the repository (2026-11-26)

- **Decision:** `nuget.config` clears every machine-wide package source and names nuget.org as the only source, with package source mapping.
- **Why:** the development machine had no package source configured, so restore failed. A source set in the repository makes restore behave the same on every machine and in CI, and no package can come from another feed. Lock files (`packages.lock.json`) and `--locked-mode` in CI keep the resolved versions fixed.

## D-011 dotnet test runs on Microsoft.Testing.Platform (2026-11-26)

- **Decision:** `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`. Tests run with `dotnet test` at the repository root, or `dotnet test --project <path>` for one project.
- **Why:** xunit.v3 4.0.3 makes the test project a Microsoft.Testing.Platform application, and Microsoft.Testing.Platform 2.5.2 refuses the older VSTest mode of `dotnet test` on .NET SDK 10 ("Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later"). The opt-in is the route that error names.
- **Effect:** `Microsoft.NET.Test.Sdk` 18.12.0 and `xunit.runner.visualstudio` 4.0.1 stay pinned as set up, but `dotnet test` no longer needs them.

## D-012 A package security advisory fails the build (2026-11-26)

- **Decision:** NuGet audit warnings (NU1901 to NU1904) stay errors under `TreatWarningsAsErrors`, locally and in CI.
- **Why:** versions change only when T7SEN decides (a pin refresh). A new advisory against a pinned package should stop the build loudly and lead to that decision, rather than scroll past as a warning.
- **Effect:** a build can start failing without a code change. The fix is a pin refresh or a recorded exception, never a silent suppression.

## D-013 An unreadable Game Pass manifest reads "GamePass unknown" (2026-11-26)

- **Decision:** the store is "Steam/Epic" only when the game folder has no `appxmanifest.xml`. When the manifest exists but cannot be read or has no version, the store is "GamePass unknown". Before the plugin has read the build, it holds no build at all instead of a default.
- **Why:** a failed read must show "unknown", never a wrong value (REQ-CORE-02).
