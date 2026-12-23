# Decisions

Every departure from the project brief, and every choice later work depends on, with its date and reason. Entries are never deleted: a decision that changes later is marked replaced and a new entry follows.

## D-001 Core tests target net10.0 (2026-11-25)

- **Decision:** `tests/T7UI.Core.Tests` targets net10.0 and builds with .NET SDK 10.0.404.
- **Brief said:** xUnit on .NET 8.
- **Why:** .NET 8 and .NET 9 reached end of support on 2026-11-10. .NET 10 is the long-term support release, supported to 2028-11-14. Decided by T7SEN.
- **Effect:** the plugin and Core still target net6.0, the runtime BepInEx bundles (6.0.7).

## D-002 BepInEx be.755 now, the newest bleeding-edge build before the beta (2026-11-25, replaced by D-068)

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

## D-014 The frame timer has its own Dev switch (2026-11-26)

- **Decision:** `Dev.FrameTimer` (bool, default false) switches the frame-time log on and off on its own. The M0 plan first said the timer logs "while a proof is on".
- **Why:** the frame-time check compares the same scroll with the proof on and with it off (REQ-PERF-01). A timer tied to the proof could not measure the off run. The settings plan (Dev section) already listed `FrameTimer` as its own switch.
- **Effect:** `docs/plans/m0.md` Tasks 4 and 6 are corrected to match; `FrameTimer.cs` arrives with the dev tools in Task 4 instead of with proof B.

## D-015 Dev switches reload when the settings file is saved, from P1 (2026-11-26, replaced by D-025)

- **Decision:** in P1 the plugin watches `t7sen.fm27.ui.cfg` and reloads it on the main thread half a second after the last write, so the Dev switches (proofs, the forced-error switch, the frame timer, the dump key) change without restarting the game.
- **Why:** the M0 checks switch proofs on and off several times (the frame-time check needs the same scroll with the proof on and off). FM27 takes minutes to start and load a save, so a restart per switch costs a lot of test time and adds nothing to the result.
- **Effect:** this is a small, Dev-only part of REQ-SET-02. P2 builds live reload for every section and replaces it. A feature switched off by the fail-safe stays off for the session even if `ThrowInHook` is set back to false; a restart brings it back.

## D-016 The M0 proofs reuse the game's own bindings (2026-11-26)

- **Decision:** proofs A and B do not write numbers into the staff cells on each row bind. They point each staff word cell's text binding at the game's own number before the cell binds: the profile cell from `attributebind.DisplayString` to `attributebind.PropertyValue`, the table cell from the word visual function to the direct path `binding`. The game then binds, updates and recycles the number itself. Each proof installs its patches the first time its Dev switch is on, so with every switch off nothing in the game is patched.
- **Plan said:** set the number when a row is bound to a person and reset it when the row is rebound (M0 Task 6).
- **Why:** the number is already bound next to the word in the same cell, and the game has cells of the same shape that show a plain number (`AttributesValueCell`, `WhiteTextCell`). Reusing the game's binding means no per-person state in T7UI, so a recycled row cannot keep another person's number, and no per-row work while scrolling. Swapping column ids for the game's `-number` columns was rejected, because the table saves custom views and the interop cannot show those ids are never saved.
- **Effect:** row-recycling correctness rests on the game's rebinding, and the spot-check after scrolling is the evidence. A value in the game's lowest band would show as 0 instead of its word; proof A counts such cells, and P3 must keep the word for that band. P3 plans its features from the in-game results.

## D-017 The forced-error switch applies to patched game methods only (2026-11-26)

- **Decision:** `Dev.ThrowInHook` throws only inside guarded bodies that run from patched game methods (`SafeHook.Run`). T7UI's own tools, diagnostics and restores (settings reload, frame timer, dump key, dumps, proof reports and restores) run in the same fail-safe through `SafeHook.RunTool`, which does not take the test throw. The "disabled" line is logged at Info level, as the coding patterns list it.
- **Plan said:** the switch throws at the start of the guarded body, without separating tools from hooks.
- **Why:** with one switch for everything, turning it on would also stop the reload that turns it off again, add "disabled" lines for tools, and could trip a proof from its own per-frame report before any game method ran, so the test would pass without throwing inside game code.
- **Effect:** the forced-error test gives exactly one "disabled" line per proof that is on, and that line comes from inside a game callback.

## D-018 Three errors in a session switch a feature off (2026-11-26)

- **Decision:** the fail-safe counts each feature's errors per session. The first error logs one line, `T7UI <feature> error: <type>: <message>` (warning). The third switches the feature off for the session, logs `T7UI <feature> disabled: <type>: <message>` (info), shows the reason in the health panel and takes the feature's changes out where it safely can. Errors after that are not counted. Decided by T7SEN.
- **Plan said:** the threshold is decided in P2. In P1 the first error switched a proof off.
- **Why:** a real break (an error on every row bind) still reaches three errors within milliseconds, while one rare event, such as a row detached during a bind, does not cost the feature for the session.
- **Effect:** the forced-error test now gives two lines per feature: one error line, then one disabled line.

## D-019 A feature counts as working on the badge until it fails (2026-11-26)

- **Decision:** the badge count is the switched-on features that have not failed (OK or not checked yet) over the switched-on features. The badge shows ✓ when none has failed, ⚠ when some have and ✗ when all have. The health panel and the self-check report show each feature's own state, including "not checked yet" for a feature whose screen has not opened. Decided by T7SEN.
- **The health rule says:** unverified is never shown as OK.
- **Why:** a feature is OK only after it applied once, and most features apply only when their screen opens. Counting only proven features would keep the badge yellow nearly all the time, so yellow would stop meaning that something broke. The badge's ✓ therefore means "nothing has failed", and the panel and report never call an unchecked feature OK.

## D-020 Every settings key is bound from P2 (2026-11-26)

- **Decision:** P2 binds every key of the General (Enabled, Preset), Features (all seven switches), Colours (thresholds and colours for attributes, Condition, Sharpness and Jadedness) and Badge sections, as the build plan says. Screens and General.DebugLog arrive in P6. Decided by T7SEN.
- **Effect:** the switches and colour keys of features built later are in the file but have no effect until their phase. A feature joins the feature table, the badge count and the report only in the phase that builds it. The Colours keys are empty by default, meaning "use the preset"; a value that fails the check keeps the last good value and logs one line naming the key.

## D-021 The P2 feature table: the health badge, and the M0 proofs while their Dev switch is on (2026-11-26)

- **Decision:** in P2 the feature table holds the health badge (`badge`) and the three M0 proofs as Dev entries (`proof-staff-profile`, `proof-staff-table`, `proof-jadedness`). A Dev entry is listed on the badge, the panel and the report only while its Dev switch is on. The proofs' fail-safe ids changed from `staff-profile`, `staff-table` and `jadedness` to these names, because `jadedness` is the id of the P4 feature. The proofs also follow General.Enabled now.
- **Why:** P2 builds no user feature yet. Listing the proofs while they are on gives the badge real game hooks to fail in the forced-error test, so the yellow and red badge and their reasons come from a real error inside a game method, not a simulation.

## D-022 The self-check report is written in the first session on a new game build (2026-11-26)

- **Decision:** when `BepInEx\T7UI\selfcheck-<build>.txt` does not exist at start, that session writes it and keeps it current: it is written again after each health change, at most every two seconds, through a temporary file moved over the report. The summary line goes to the log once, with the first write. A later session on the same build leaves the file alone. If the folder cannot be written, one warning line is logged and the session stops trying.
- **Why:** REQ-HEALTH-01 asks for the report on the first start on a new build. Written only at start, it would list every feature as not checked yet; kept current through that first session, it shows what each screen did on patch day.
- **Partly replaced by D-064 (2026-11-29):** the report is also written again on the first start of a new T7UI version on the same build, and by a patch-day dry run; a report carrying a "Dev: " line is replaced by the next session. The rest of this entry holds.
- **Extended by D-070 (2026-11-29):** the report is also written again when its store build or BepInEx build differs from the running session's.

## D-023 The badge runs as a tool in the fail-safe (2026-11-26)

- **Decision:** the badge's frame step and its click callbacks run through `SafeHook.RunTool("badge", ...)`: they are caught, counted and switched off at the threshold like every feature, and the badge's removal runs when that happens, but `Dev.ThrowInHook` does not throw inside them. This extends D-017.
- **Why:** the forced-error test must show its result on the badge. If the test switch also threw inside the badge, the badge would remove itself and the yellow state could not be seen. The badge's own failure still shows in the report and the log.

## D-024 Escape closes the health panel without taking the key from the game (2026-11-26)

- **Decision:** the panel closes on a second click on the badge, on its Close button, and when Escape is pressed. T7UI only reads Escape; the game still receives it.
- **Plan said:** Escape is left to the game unless the panel can own it safely, decided in P2.
- **Why:** reading the key cannot block the game or ManagerLife, which also reacts to Escape. Owning it would mean stopping the game's own Escape action, which is not safe to do from a plugin.

## D-025 One settings reload for every section, and one frame hook (2026-11-26)

- **Decision:** `Settings/SettingsWatcher.cs` reloads the whole settings file on the main thread half a second after the last write, then checks the values (`T7UISettings.Validate`) and applies the switches (`FeatureTable.ApplySettings`). `PluginBehaviour` is T7UI's one injected MonoBehaviour: each frame it runs the reload, the self-check report, the badge and the dev tools, each in its own fail-safe. The P1 files `Dev/DevConfigWatcher.cs` and `Dev/DevBehaviour.cs` are removed; the dev tools' frame step is the static `Dev/DevTools.cs`. T7SEN agreed to the removal.
- **Replaces:** D-015, which reloaded only the Dev switches.

## D-026 The health panel copies its text to the clipboard only on a click (2026-11-26)

- **Decision:** the health panel shows the version and build block as selectable text and has a Copy button that puts the same text on the Windows clipboard. Nothing else is written. Decided by T7SEN.
- **Why:** the block goes into the GitHub issue form; a button is the quickest way, and it writes only the clipboard, only when the user clicks it. It is not game data, a save or a file.

## D-027 The badge does not count itself (2026-11-26)

- **Decision:** the health badge is listed in the health panel and the self-check report with its own state, but its count covers only the other features. With no other feature switched on it reads 0/0 with a tick. Decided by T7SEN after the P2 review.
- **Why:** a badge on screen is itself working, so counting it kept the count at 1 or more: a real failure of every other feature could only show yellow, never red, and the one pulse on red could come only from the Dev simulation. Leaving it out lets real failures turn the badge red (REQ-HEALTH-02, REQ-HEALTH-04).
- **Effect:** in P2, with one M0 proof switched on and failing, the badge reads red 0/1 and pulses once. From P3 the count is the user features.

## D-028 On the main menu the badge floats just right of the header buttons (2026-11-26)

- **Decision:** on the main menu the badge is the last child of the game's header button row but has absolute position, just past the row's right edge and level with it. It takes no space in the row. Decided by T7SEN after the P2 in-game check.
- **Why:** the header row is only as wide as the left column of cards. With the badge inside the row, the game's own buttons were cut short ("What's Ne...", "Preferenc...", "Q..."); without it they show in full. To the right of the row there is only scenery at every text size.

## D-029 The badge takes the look of the game's buttons next to it (2026-11-26)

- **Decision:** in the top bar the badge uses the game's own top bar button classes (`nonDiegeticButton`, text `nd-flat-black`), like Search: no surface or border of its own, the bar's hover, and text that follows the bar's light or dark club colours. On the main menu it uses the header buttons' classes (`buttons-button-base-default`, `button-size-medium`, text `global-text-primary`). Only the icon keeps its state colour (green, yellow or red). Decided by T7SEN ("Only the icon coloured").
- **Replaces:** the first P2 look, a dark midnight pill with a border, which T7SEN found too prominent on the bar.
- **Effect:** on a club colour close to a state colour the icon can blend in; its shape and the count still carry the state (REQ-HEALTH-07).
- **Partly replaced by D-041 (2026-11-27):** in the top bar the icon keeps its state colour only where that colour stands out from the bar; otherwise it takes the bar's text colour.

## D-030 The health panel sits below the game's overlays (2026-11-26)

- **Decision:** the panel is inserted into the game's UI root just before the game's `Overlay` layer instead of as its last child, so the game's menus, dialogs and loading screens draw over it.
- **Why:** as the last child it stayed on top of the game's "Saving Game" screen and its menu during the P2 in-game check. If a patch renames that layer, the panel goes last as before.

## D-031 One cell engine serves staff numbers and staff search; tables are split by their list (2026-11-26)

- **Decision:** the staff-numbers feature (feature 1) and the staff-search feature (feature 5) share one engine in `src/T7UI/Features/StaffCells/`. A staff table whose list binding ends with `personsearch.PersonList` (staff search, also the staff shortlist, which shows the same search results block) belongs to staff-search; every other staff table (club staff, job applicants, the recruitment focus scouts and analysts) and every profile-style cell belongs to staff-numbers. A table is classified once and the result is kept with it. The classification runs inside the staff-numbers fail-safe, so if staff-numbers is switched off by the fail-safe, new staff search tables keep the game's words for the session.
- **Partly replaced by D-065 (2026-11-29):** while staff-numbers is not on, new staff tables are classified by a tool of their own, staff-classify-off, so staff search tables still show numbers. The rest of this entry holds.
- **Plan said:** a feature module per folder (`Features/StaffNumbers`).
- **Why:** both features change the same two kinds of cell through the same game hooks. Two engines would patch the same methods twice. The list binding comes from the game's templates and is the most reliable name a table carries; the table's element name is shared by unrelated tables (P3 recon).

## D-032 A number only for a whole 1 to 20; any other value keeps the game's word (2026-11-26)

- **Decision:** a staff cell shows a number only when the bound value is a whole number from 1 to 20. For any other value (0 or below, above 20, a fraction, not a number) it shows the game's own word, read from the game's data: the data collection `NonPlayerAttributeDataCollection`, its band for the value, and its translation column `TranslationNonGendered`. If that word cannot be read, the cell goes back to the game's own word binding at the next frame. A missing value leaves the cell as the game shows it. The check runs in a postfix on the game's callback that passes a direct-bound value to its text, the only place the value can be seen; for every text that is not a T7UI cell it does one lookup and returns. A feature shows OK once a real number has shown, not when a cell was first changed.
- **Plan said:** D-016 noted that a value in the lowest band would show as 0 and that P3 must keep the word for it (a missing value shows the game's word, never 0).
- **Why:** pointing a cell at the number removes the game's mapping to a word, so the guard puts the word back only where the number would mislead. The callback runs for every direct-bound text in the game, so its cost is measured in game (staff search scroll in P3; the match screen in P5).
- **Effect:** if the callback cannot be found after a game patch, both staff features stay off with that reason, because without it a 0 could show.

## D-033 Live switches without a list of every changed cell (2026-11-26)

- **Decision:** T7UI keeps one saved copy of the game's word binding per cell shape, not one per cell. It tracks the staff tables that are live and drops each one when the game detaches it. When a staff feature is switched off or on, or the fail-safe stops it, one walk sets every cell of that feature's tracked tables (pooled rows included) and, for staff-numbers, the profile-style cells in the live panels. A profile-style cell also takes the current state each time it binds. A removal that starts inside a game method waits for the next frame, so no binding changes inside a game callback.
- **Plan said:** the M0 proofs kept every changed cell until switch-off (bounded at 4,096 and 10,000 cells; flagged for P3).
- **Why:** the per-cell lists held cells of closed screens for the whole session. A table word cell's original binding has only fixed arguments (its column enters through the table), so one saved copy restores any cell of that shape.

## D-034 The staff proofs are removed (2026-11-26)

- **Decision:** `src/T7UI/Dev/Proofs/StaffProfileProof.cs` and `StaffTableProof.cs` and their Dev switches `ProofStaffProfile` and `ProofStaffTable` are removed; the staff features replace them. The jadedness proof stays until P4. Decided by T7SEN.
- **Effect:** an existing cfg keeps the two old lines, which nothing reads. The Core helpers the proofs used stay: `StaffWordColumns`, `StaffAttributeBinding` and `CoachingRatingBands` serve the features; `RowTally` and `CoachingRatingBands.Check` are now used only by their tests and stay until T7SEN decides whether to remove them.
- **Partly replaced by D-066 (2026-11-29):** `RowTally` and `CoachingRatingBands.Check` were removed with their tests.

## D-035 Staff levels beyond the brief's list are covered (2026-11-26)

- **Decision:** staff-numbers also covers the staff levels P3 recon found outside the brief's list: Recruitment, Scouting Assignments (a scout's judging ability and potential), Tactics, Set Pieces, Responsibilities, and the new-career manager creation and persona screens (REQ-STAFF-07). Decided by T7SEN ("Include now"). These cells use shapes P1 never tested, so they are optional: T7UI recognises them by the cell's own visual function and its data collection (read through the interop references `SI.VisualScripting` and `Unity.Addressables`), never by a column id alone, because the id `ability` is also used by unrelated tables. If they cannot be recognised after a patch, those places keep the game's words with one warning line and the rest of the feature runs.
- **Effect:** on Scouting Assignments the game's function also sets the text colour class; with the number bound directly that class is not set. In game (2026-11-27) the two values show light text inside the game's coloured badge; the look goes to the design review. The set-piece coach block was not found on the test save. Design review (2026-11-27): kept as it is. The values measured 11.2:1 and 9.0:1 against the badge, and the badge's tint still shows the band. Decided by T7SEN ("Accept, note in D-035").

## D-036 A feature's game patches are installed when it is first switched on (2026-11-26)

- **Decision:** `src/T7UI/Features/FeatureHost.cs` installs the staff cell engine's patches the first time staff-numbers or staff-search is switched on, from T7UI's frame step, not in `Load()`. Patches stay installed after a switch-off; every patch body checks its feature's switch first. A failed install switches both staff features off with its reason.
- **Partly replaced by D-065 (2026-11-29):** the installs test whether a feature is on (switched on and not stopped by the fail-safe or a dry run), not only whether it is switched on. The rest of this entry holds.
- **Why:** with every feature switched off from the start nothing in the game is patched, so the frame-time run "without T7UI" is the game's own, and `Load()` stays short.

## D-037 Staff search filter levels show number ranges (2026-11-26)

- **Decision:** in the staff search filter editor (the attribute rules of Edit Search and the Pick Attributes tab), each staff attribute level shows its range from the game's band table instead of its word: 1-3, 4-6, 7-9, 10-11, 12-14, 15-17, 18-19 and 20. The user still chooses in the game's own dropdown; T7UI changes only the text shown and never the filter's selection, choices or stored value. A level's band comes from matching its word, exactly, against the game's own band words read at runtime from its data collection in both translation columns, so the match works in any game language; a word that matches no band, or more than one, keeps the game's word. The ranges are built at runtime from the game's own bands (its data collection's `Quantise` for every value from 1 to 20); the band table copied in Core is only a cross-check that logs one line if the game's bands differ. Bands that do not form unbroken runs keep every level's word. Decided by T7SEN ("Number ranges").
- **Plan said:** REQ-STAFF-05, staff search filters show and accept numbers.
- **Why:** the P3 dump round showed that FM27 offers a staff level only as one of 8 bands in a dropdown, with no number field, and stores the band. Accepting a typed number would mean T7UI choosing a band in the game's filter itself, which the read-only rule forbids.
- **Effect:** REQ-STAFF-05 is amended. Only dropdowns whose own selection binding is a staff level (the rule rows under `Filter.AttributeRules`, and `personsearch.AttributesMinValue` and `AttributesMaxValue`) and the rows of their open lists are changed; the compare, role, employment and reputation dropdowns keep their words.

## D-038 One interop getter is not used: value-type fields of generic classes (2026-11-26)

- **Decision:** T7UI never reads a value-type field of a generic game class through its generated interop getter. Such a value is boxed once from the field's own offset instead.
- **Why:** in the dump round the staff-search feature switched itself off with "Length cannot be less than zero". The bundled Il2CppInterop 1.5.1 getter calls `PointerToValueGeneric` with a field pointer and no boxed value, which boxes the struct twice, so the `BindingPath` inside a visual function argument was read from the first box's header. The fail-safe did its job: three errors, the feature off with its reason, the game's words back.
- **Effect:** the optional visual function reads also stop after their first failure and log one line, so an unreadable argument never costs a feature.

## D-039 Fixes from the P3 review (2026-11-26)

- **Decision:** the fail-safe itself knows when it runs inside a game method: `SafeHook.Run` raises a depth counter for the whole call, its error handling included, and `SafeHook.RunTool` does not. A staff feature switched off by the fail-safe from inside any game method, the filter hooks included, puts its words back at the next frame step instead of inside the game's callback (D-033). Table bookkeeping (forgetting a table that leaves the screen, tracking one that returns) runs as a tool whatever the feature's state, a returning table that needs changes is walked at the next frame step, and a new table of a feature already switched off by the fail-safe is not tracked. Data-table word bindings are saved per binding path. A cell whose word cannot be read yet shows nothing for that frame instead of the raw value. The search for the game's word table backs off after failures (from every 2 seconds to about every 2 minutes) instead of retrying every 2 seconds for the session.
- **Why:** the P3 gate review found that a fail-safe stop inside a filter hook would have changed bindings inside the game's own callback, and that table tracking depended on the fail-safe state in ways that could keep closed tables alive or leave a returning table unguarded.
- **Effect:** the deferral no longer depends on each feature marking its own hooks.

## D-040 Light skins and light modes are not tested (2026-11-27)

- **Decision:** T7UI is not checked against a light skin or a light mode, in the design review or before the beta, unless FM27 itself adds an official light mode. Decided by T7SEN: "We will never test anything related to light mode, unless it's an official part of the game."
- **Plan said:** the design review looks at colour on dark and light skins (the design review checklist).
- **Why:** FM27 27.1.1 has no light mode of its own. The light skins players share replace the game's files and its catalog, the kind of change that broke bundle-patching skins on 27.1.1, and the one checked was made for 27.1.0. Installing one would also run a mod author's installer on the test machine.
- **Effect:** the review checklist drops light skins. REQ-COL-04 is unchanged: numbers still take the game's own classes. The health panel keeps its fixed copies of the game's dark colours. If FM27 adds an official light mode, the panel and the badge are checked against it then.

## D-041 Fixes from the design review (2026-11-27)

- **Decision:** three changes, each chosen by T7SEN from the review's findings.
  1. In the top bar the badge's icon keeps its state colour only where that colour stands out from the bar by at least 3:1 (the WCAG 2 minimum for graphics); otherwise the icon has no colour of its own and takes the bar's text colour from the game's class, like the count beside it. The game paints the bar's club colour with its gradient element (`SIGradient`) in a layer named `Gradients`, which sits behind the bar's rows rather than above the badge, bound to the club's title bar colour. So the colour behind the badge is built from the background colours of the badge's host and its ancestors, nearest first, and, at each ancestor, from that gradient layer when it is among the children drawn before the walk's path; each of the gradient's two end colours is weighted by the layer's opacity, and the layers are added until both ends are solid (`T7UI.Core.Badge.Backdrop`). The state colour is kept only if it reads at 3:1 against both ends. A gradient that cannot be read, a bar not yet coloured, or layers that never add up to a solid colour make the colour unknown, and the icon then takes the bar's text colour. It is read with every host check (twice a second), so a bar coloured after the badge arrived is still seen, and an Info line names the colour read (at most four lines a session). The first version walked the ancestors only; the review found that it would have read the dark panel behind the bar (`--colours-ui-deep`) on every club, so it was changed before any in-game run. The main menu badge keeps the state colours, which all read on the game's button surface (3.9:1 to 11.6:1).
  2. In the top bar the badge goes first in the game's own row of bar buttons (`NonDiageticMenu`, the game's spelling), before Search, without the extra gap class, so it is spaced like the game's own bar buttons. If a patch renames that row, or it is not built yet, the badge goes just before the group as before, with the game's regular gap, and moves into the row at the next host check once the row is there.
  3. Each health panel row draws its icon in the state colour (green OK, red disabled, the soft text colour for not checked yet and off), beside the text, which wraps.
- **Plan said:** D-029: only the icon is coloured, always in its state colour.
- **Why:** measured from the review's screenshots: on the test save's red club bar the red cross reads at 1.8:1 against the bar. Computed with the same icon colours, on a white bar the tick and the warning sign read at 1.6:1 and 1.1:1, and on a yellow bar at 1.2:1, so the icon REQ-HEALTH-07 relies on could vanish. At 1080p the gap from the badge to Search was about 36 px against 23 to 24 px between the bar's other items.
- **Effect:** in the top bar the state shows by the icon's shape and the count on every club colour, and by colour where it reads. The bar's background colour comes from the game at runtime; on 27.1.1 it is not in a style class, so the in-game recheck confirms the read.

## D-042 The jadedness proof is removed (2026-11-27)

- **Decision:** proof C and everything only it used are removed: `src/T7UI/Dev/Proofs/JadednessProof.cs`, `src/T7UI/Dev/ProofHost.cs`, `src/T7UI.Core/Jadedness/` (five files) and their tests, and the Dev switch `ProofJadedness`. The jadedness feature replaces it. Decided by T7SEN ("Delete both", then "Delete them too").
- **Effect:** an existing cfg keeps the old `ProofJadedness` line, which nothing reads (as D-034). The proof's own native binding call, the riskiest code in the repo (P4 recon), goes with it: the squad features let the game bind their values.

## D-043 The squad features have their own cell engine (2026-11-27)

- **Decision:** squad-condition and jadedness share one engine, `src/T7UI/Features/SquadCells/`, with its own game patches, cell book, switches and table tracking, beside the staff cell engine rather than inside it. It shares only the fail-safe, the feature table, the feature host, the Core settings types and the lookup of the game's text value callback. `FeatureHost` installs it the first time either squad feature is switched on (as D-036), with its own tried and ready flags; a failed install switches both squad features off with the reason and leaves the staff features alone, and the other way round.
- **Why:** the staff engine's types and patch bodies are gated on staff state and send every non-search cell to staff-numbers (D-031), so squad cells inside it would count their errors against staff-numbers and stop when staff-numbers stopped. Separate engines keep each feature's fail-safe its own.

## D-044 Default colour bands for Condition, Sharpness and Jadedness (2026-11-27)

- **Decision:** the game's own band tables and its own red to green colour scale (`--colours-linear-scale-strong`, read from the game's style sheets): Condition 0-50 #FD5353, 51-65 #F58207, 66-75 #FCD110, 76-85 #B5ED28, 86-100 #4EEB3D (the game's condition icon bands 50, 65, 75, 85); Match Sharpness cuts at 15, 30, 45, 61, 73 and 85 with #FD5353, #F96A2F, #F58207, #FCD110, #D4F021, #B5ED28, #4EEB3D (the game's sharpness text colours); Jadedness up to 0 #4EEB3D, 1-399 #B5ED28, 400-599 #FCD110, 600-799 #F58207, 800 and up #FD5353 (the game's fatigue bands 0, 399, 599, 799). Decided by T7SEN ("Game's own bands"). Until P6 every preset uses these bands for the three squad values; the Colours section's overrides still apply. Finalised in P6 with the colour-blind palette.
- **Partly replaced by D-063 (2026-11-29):** the colour-blind palette was removed; every preset keeps these bands for the three squad values.
- **Why:** the numbers then agree with the game's own icons and words for the same player.

## D-045 How the squad values show (2026-11-27)

- **Decision:**
  1. Condition and Match Sharpness: the coloured percentage replaces the game's icon in the Squad and Tactics tables; an injured player (the game's Condition -1) keeps the game's own injury icon, so "-1%" never shows. The percentage is written the way the game writes its own percentages, the digits then "%" with no space, which the game's templates use as a constant in every language.
  2. Jadedness: the coloured number replaces the game's icon in the game's own Fatigue column (the same value the game draws there as a fatigue icon). T7UI adds no column: the game's own code for adding a column may write the user's saved table views, which the read-only rule forbids. The Fatigue column is already in three of the game's own Squad views and in the column menu of both tables, so the user adds it there once where a view lacks it.
  3. (Replaced by D-051 item 2: no Morale icons.) Morale: where a table uses the game's icon-only Morale column (the default Squad view and every Tactics view), the game's own Morale word, from the game's data, goes next to its icon. The other Morale column already shows both and is left as it is.
  4. Full headers: the changed columns' headers show the game's own full column name, the name its column menu uses, from its translations. Narrow columns cut it with the game's own ellipsis; T7UI never changes column widths or views. Full headers are an optional part of squad-condition: if their game anchors are missing after a patch, one warning line is logged and the cells go on.
  5. Any value T7UI cannot show truthfully (missing, not a whole number, outside its scale) keeps the game's own icon, never a wrong number.
- **Decided by:** T7SEN was asked on 2026-11-27 and sent the round 0 results instead; the recommended option of each question was taken and named to him, to be changed if he wants.
- **Plan said:** design table feature 9: an extra column if the table allows it, otherwise inside an existing cell.

## D-046 In-match Tactics tables keep the game's look in P4 (2026-11-27)

- **Decision:** during a match the Tactics table is built from another table factory with other cells (`PlayerConditionCellInMatch`, `PlayerSharpnessCellInMatch`) and the same column ids. T7UI recognises a cell by its column id and its cell template's name together, so those in-match cells, and any other cell it does not know, stay as the game shows them.
- **Why:** P4 covers the Squad and Tactics tables named in the brief outside a match; the in-match cells were never dumped in game. The match screen is P5's.

## D-047 How the squad cells show T7UI's values (2026-11-27)

- **Decision:** when the game creates a cell of a changed column (`StreamedTable.CreateRowCell`), T7UI adds one of the game's own text elements (`SIText`) right after the game's icon in that cell and points its text binding at the same value the icon binds (`player.Condition`, `binding.Sharpness`, the Fatigue column's `binding`, `binding.MoraleString`). The game then binds, updates and recycles that text with its row, as it does its own texts (as D-016). A guard on the game's value callback turns each value into the shown state: a number from `SquadValueRule` becomes the percentage or the jadedness number in its band colour and hides the icon; anything else empties the text and shows the game's icon again. Before the game binds one of these texts (a prefix on `SIText.BindToData`), T7UI puts it back to the game's icon, so a recycled row never shows the previous player's value even when the new value does not arrive. The morale word needs no guard: the game's word is the text. A cell is recognised by its table's list binding, its column id and its cell template's name, read from the column's own definition in the game's table factory; the interop has no getter for that template, so its backing field is read. Numbers use the classes of the game's own centred percentage cell, so they keep the game's font and size and are not cut in the 32 px Tactics columns; the morale word uses the classes of the game's own Morale word. Squad and tactics tables are tracked even while both features are off, so a live switch-on reaches tables already on screen. Colours are worked out once per settings check (the user's Colours override, else D-044) and cached as one colour per band.
- **Why:** it needs no work per row and no binding call of T7UI's own (the proof's native call, D-042), and switching off gives back exactly the game's cell.
- **Effect:** whether the game binds a text T7UI adds is the decisive in-game check; the log says so once per kind ("the game sent a value to an inserted ... text"). If it does not, the cells keep the game's icons and the features stay "not checked yet", never OK.

## D-048 Full headers (2026-11-27)

- **Decision:** a postfix on `StreamedTable.BindHeader`, and one on `StreamedTable.Header.SetText` for the headers T7UI changes, writes the game's full column name through the game's own `Header.SetText`, and remembers the game's own text, which goes back on a switch-off, a fail-safe stop, a table leaving the screen, or a newer header for the same column. A newer text the game sets later is kept as the game's text and the full name shown again, without a loop. The full names cover Condition, Match Sharpness and Morale (REQ-SQUAD-05): the Squad `condition-icon`, `match-sharpness` (and their large forms), `morale-icon-only` and `morale` columns, and the Tactics `condition`, `condition-icon`, `sharpness`, `match-sharpness` and `morale-icon-only` columns. The Fatigue columns keep the game's header, because they belong to the jadedness feature and are not in REQ-SQUAD-05; the Tactics `morale` column keeps it too, because the in-match table uses the same cell (D-046). The Tactics ids for `condition` and `sharpness` (26889 and 26856, the Overview tab's column menu) are confirmed by the log line in game.
- **Why:** `Header.OnBindingChanged`, named first by the recon, has no callers in the interop and is probably inlined, so a patch there might never run; `BindHeader` is a real call, and the target columns have no label binding, so their text is set there.
- **Effect:** the header hooks run under squad-condition's fail-safe, so repeated header errors switch off the squad-condition cells too; the install alone is optional (one warning line, the cells go on). Kept on purpose: a header hook runs inside a game method, and squad-condition is the only feature it belongs to.

## D-049 Fixes from the P4 review (2026-11-27)

- **Decision:**
  1. Squad failures reach health. A changed column is recognised under the feature that owns it (jadedness for the Fatigue columns, squad-condition for the others); while that feature is switched off, its columns are still recognised, under a tool no feature's health depends on, so a live switch-on reaches tables already on screen. When the fail-safe stops one of the squad cells' shared tools (table bookkeeping, live switch walks, binds, colours, the frame step), both squad features are switched off at the next frame step with the reason "<tool> stopped after repeated errors", so the badge, panel and report show it. When it stops a full-header tool, only the full headers stop, with one warning, and the cells go on.
  2. No stale number over a hidden icon. A table that leaves the screen puts its texts back to the game's icon before T7UI stops watching them, and every removal first hides and empties the text, then unbinds it, then takes it out of the tree, each step on its own. T7UI shows the game's icon again only where it hid it.
  3. The cell template of a column is read the same way by the cells and the headers: the column's loaded template, else the asset its reference has loaded; a column whose template cannot be read keeps the game's look with one warning per column.
  4. After the squad cells install, and on a live switch-on before any squad table was seen, one walk of the open screens hands every table to the cells, so a table already on screen changes at once. The walk is shared with the headers, once per frame.
  5. Full headers queue only their target columns while a template loads; at their table limit they first forget tables that left the screen.
  6. The morale word is an optional place of squad-condition: if its game anchor is missing after a patch, one warning, and the other squad cells, jadedness included, go on.
  7. A settings save recolours shown numbers only when a squad band changed. The band rule lives once in Core (`ColourBands.IndexOf`); the header log lines moved to Core (`SquadHeaderLines`) with tests; a Core test checks that every value the rule shows as a number has a text. The Jadedness switch's description says where the number shows.
- **Why:** the P4 gate review found these with no blocker; all its points were taken except that header hook failures count against squad-condition, which D-048 keeps.

## D-050 Fixes from the first P4 in-game round (2026-11-27)

- **Decision:**
  1. The cell template of a column is named from its asset GUID when neither the loaded template nor the reference's loaded asset is there, through a fixed list in Core of the eight cell templates the squad features know (the six they change and the two in-match cells they leave alone). In game on 27.1.1 the column keeps only the reference, so this is the source that works; one log line names the source used.
  2. A cell the table makes before its content (the game fills a new cell from its template after it is made, for example when a view is switched) is looked at again at each frame step for about ten seconds and gets its text as soon as the game's element is there; a cell still empty after that keeps the game's look and is counted in one warning line.
  3. (Word next to the icon replaced by D-051 item 2; the ellipsis stays.) The Morale word in the game's icon-only Morale column takes the game's own ellipsis class, so a word too long for the column ends with an ellipsis instead of running into the next column; the user widens the column to read it whole. Decided by T7SEN ("Keep the word, end it with …"), amending D-045 item 3.
- **Why:** in the first in-game round the template could not be read, so no cell changed; after the fix the numbers, colours, word and full headers showed and 22 of 22 values matched FMLibreEditor, but a view switch rebuilt the table with empty cells and they kept the game's icons, and the Morale word was cut to three letters in the narrow column.

## D-051 The squad look after the in-game recheck (2026-11-27)

- **Decision:**
  1. A game icon T7UI hides gets an inline maximum width of 0 as well as no display. On a cell the game fills after making it, the game's icon code shows the icon again when its own value arrives after T7UI's; the zero width keeps it hidden then. Clearing both gives the game's icon back.
  2. No Morale icons: in every Morale column of the Squad and Tactics tables, the game's icon-only column and its icon-plus-word column alike, T7UI hides the game's Morale icon and only the game's own word shows, with the game's ellipsis where the column is narrow. Decided by T7SEN ("I don't want the icons to show in the players morals, condition, etc.", then "All Morale columns"). This replaces D-045 item 3 and D-050 item 3 (word next to the icon) and amends REQ-SQUAD-04.
  3. Injured players keep the game's own injury icon in the Condition column (REQ-SQUAD-03), the one icon left; confirmed by T7SEN ("Keep the injury icon").
  4. Every Condition header shows the game's "Condition" (the Tactics column menu's name), the Squad table's included, instead of the Squad column menu's "Overall Physical Condition". Decided by T7SEN ("Condition").
  5. A cell whose game element never appears (an empty Tactics substitute row has no Morale content) is reported in one info line, not a warning, so a normal screen does not log a warning.
- **Plan said:** REQ-SQUAD-04, Morale as an icon plus the game's own wording.
- **Effect:** the Squad and Tactics tables show the coloured numbers and the game's Morale words with no icons except the injury cross. Also raised by T7SEN and not part of P4: the Overall Risk column and the Player Database's own Condition and Sharpness columns, both left as the game shows them; candidates for a later version.

## D-052 What P5 changes, from T7SEN's answers (2026-11-27)

- **Decision:**
  1. The brief's "Tactics player panel" is the player hover tooltip: FM27's Tactics screen has no player side panel, and hovering the small icon next to a player's name opens the same attributes block the game uses on every screen. Merged technicals apply wherever the game shows an outfield player's Technical and Set Pieces lists in one column: the player profile, the hover tooltip on every screen (Tactics included), individual training and the match player report. The recruitment carousel (Set Pieces in another column) and goalkeepers keep the game's view. Decided by T7SEN ("You can't open a side panel", then "Everywhere they sit together"); REQ-PLAYER-02 amended.
  2. (Expanded tile layout replaced by D-056 item 1.) Match tiles are the squad bar at the bottom of the live match screen, expanded and collapsed. Expanded tiles (starters and substitutes) show the rating then the coloured Condition % on one centred line, with the game's body-language face centred on its own line below; injured players keep the game's injury icon; the collapsed bar changes only its condition icon to the coloured Condition %. The in-match Tactics table keeps the game's look (D-046). Decided by T7SEN ("Expanded and collapsed", "Rating, then Condition %"); REQ-MATCH-01 detailed.
  3. The "mood face" is the body-language face the tile already shows, moved to its own line. T7SEN was not sure; this recommended option was taken and named to him, to be changed if he wants. The Morale face would need a new kind of binding on the tile.
  4. The merged list in a second game language is recorded as not run (T7SEN's answer).
- **Plan said:** design features 2 and 4: the profile and the Tactics player panel; match tiles with name, rating, Condition %, mood face below, centred.

## D-053 How merged technicals change the lists (2026-11-28)

- **Decision:** T7UI hands the Technical list one list of the game's own items, Technical then Set Pieces, ordered by the displayed names, through the game's own `StreamedObjectList.SetList`, and hides the Set Pieces heading, divider and list with an inline style. The game draws, binds and recycles every row; T7UI never moves a row and never writes game data, files or saved views.
  1. Finding the pair: a postfix on `StreamedObjectList.SetList` notes each list the game fills. A list is recognised by the exact end of its list binding path (`.AttributesTechnical`, `.AttributesSetPieces`). A pair is accepted only when each list sits in its own container, the two containers are siblings under one parent with Technical first, exactly one such Set Pieces sibling exists, and both paths have the same prefix. So the goalkeeper lists and the recruitment carousel keep the game's view by construction, with one log line.
  2. Timing: every change happens in the frame step, outside the game's methods; a patch body only notes what the game did.
  3. Order: from the rows' displayed names (read from the row's name text, never parsed into a value), compared ignoring case in the culture of the game's own language: the game's language string if it names a culture, else the game's default culture, else the invariant culture's linguistic comparison with one log line. Never ordinal and never the Windows culture. The order is worked out from the game's two lists the first time, once every row shows a name that stays the same over two polls (at most ten seconds), then remembered for the same list sizes until the language changes. After every merge the rows are checked to be in order, corrected once if not, and otherwise given back to the game with a reason.
  4. (Loop rule replaced by D-055 item 3.) Switching off, the fail-safe and a list leaving the screen give back the game's own list and look, and T7UI forgets the pair (REQ-CORE-08). Loops are bounded: a pair the game keeps refilling quickly, or that keeps changing just after it shows, is given back to the game with a reason.
- **Plan said:** design feature 2: Technical and Set Pieces merged into one alphabetical list (REQ-PLAYER-01 to REQ-PLAYER-03).
- **Why:** the game has no property that holds both lists, and `VisualElement.Sort` cannot be used because the method it calls is missing from the interop. Moving rows between lists breaks the virtualised list's ownership of its rows, and copied rows lose their tooltips and clicks. Merging the data keeps every row the game's own, so switching off gives back exactly the game's two lists.
- **Effect:** the game's two lists can show for one frame after each bind, and on the first pair of a session until the names have shown. The in-game round confirms from the log that the game fills these lists through `SetList` and accepts T7UI's list, that the Technical list shows every row once Set Pieces is hidden, and which culture is used. If any fails, the pair keeps the game's look with one log line and the feature stays "not checked yet", never OK.

## D-054 How the match tiles show T7UI's values (2026-11-28)

- **Decision:** match-tiles has its own engine with its own patches, book, tools and fail-safe, as D-043 asks: postfixes on the object list row binds (`StreamedObjectList.OnBindItem`, `OnRebindItem`, and `OnElementReady` when present) and on `StreamedListView.OnAttachToPanel` and `OnDetachFromPanel`, and its own prefix on `SIText.BindToData` and postfix on the game's text value callback. The player lists of the expanded and collapsed bars are recognised by the last part of their list binding, `SquadOverviewPlayerInformation`; the substitutes' own lists beside them are recognised as D-055 item 6 says.
  1. In each tile T7UI adds one of the game's own `SIText` elements with the rating text's classes: in the expanded tile right after the rating's background, in the collapsed tile right after the condition switch in the switch's own container, never inside the switch. Its binding is set through the game's `TextBinding` setter to the path the condition icon itself binds, read at runtime from the icon's binding and used only when it ends with `Condition`.
  2. A whole Condition from 0 to 100 shows as the coloured "NN%" with the squad rule and bands (`SquadValueRule`, D-044) and the icon is hidden; anything else shows the game's icon. Before the game binds one of these texts, T7UI puts it back to the game's icon.
  3. (Replaced by D-056 item 1 after in-game round 1.) The expanded tile is laid out with inline styles T7UI clears on removal: the line wraps and centres, so the rating and Condition % sit centred on one line, and the body-language face takes the full width of the next line, centred. The word the game flashes on a body-language change is not touched. The collapsed tile changes only its condition icon.
- **Departure from D-051:** the condition icon is hidden with a maximum width of 0 and hidden visibility, not with no display. In a match an injured player keeps a normal Condition (the 2026-11-27 dump showed a 66 to 75 icon beside the injury image), so only the condition switch tells an injury. T7UI never sets the icon's display, and reads it back with the switch's other children to decide: while the game shows another icon in the switch, the tile shows that icon and no number. Tiles with a value decide again every 30 frames, so an injury during the match is seen.
- **Why:** the squad tables' approach (D-047) needs no binding call of T7UI's own, and a switch-off gives back exactly the game's tile. Reading the icon's own binding keeps the number on the value the game draws, found by name.
- **Effect:** the decisive in-game check is the log line "the game sent a value to an inserted match tile text"; until it appears match-tiles stays "not checked yet", never OK. The per-screen switch `Screens.MatchScreen` is left to P6.

## D-055 Fixes from the P5 review (2026-11-28)

- **Decision:**
  1. What merged technicals compare by address they also hold. The merged lists T7UI made, what the Technical list keeps as its data after T7UI's `SetList`, the Set Pieces list's data at a merge, and the first and last items of the game's lists are held through their interop wrappers, whose GC handle keeps the object alive (Il2CppInterop 1.5.1). So a remembered address is never taken for another object, such as the next player's list.
  2. The game's own items go back only while the Technical list still shows T7UI's merged list; if the game gave it newer items by a route the patch does not see, those stay and only T7UI's style is cleared. Each restore step clears its own mark only after it went through, so a failed step is tried again at the next restore of a pair still held.
  3. Loops are bounded without stopping normal browsing. Only what can feed a loop counts: a bind that hands a list the same items it already had (same count, same first and last item) or T7UI's own list, and a change by another route that brings no new data. Ten such binds in a row, each less than half a second apart, or three such changes in a row, each less than two seconds after the merge showed, give the pair back to the game with a reason. Browsing to the next player brings new data and never counts. A pair given back this way merges again after two quiet seconds, at most three times while it stays on screen. This replaces D-053 item 4's loop rule.
  4. The game language is read again at every bind, before a remembered order is used, and a change drops every remembered order. A list's rows count as shown when every item index is realised exactly once; spare elements with an index out of range are ignored. Every 15 frames a shown pair also compares the game's own two lists by count and first and last item, so the merge follows the game if it changes a list in place. The merged list stays an `ArrayList`: the list's data is read and written only inside the game's list classes, and every member there is typed as the non-generic `IList`; the first merge's log line says which list the game keeps.
  5. A match tile's text is linked and known to the book before it joins the tile, and every removal takes a text out of the book and the links before it is unbound, so a value the game sends during an insert or an unbind always finds the right state. A tile a value or a bind has just reached decides again at the next two frame steps, because the switch's resolved styles can lag a frame behind a rebind. Every 60 frames, texts in rows a list no longer shows while the list stays on screen are taken out, at most 32 at a time, so rows the list destroys during a match do not fill its limit of 64 texts.
  6. The substitutes' own lists beside the bar's player lists (`SubsPlayersList`, `SubsPlayersListSmall`, `subscollapsedlist`, `subscollapsedlistsmall`) bind the squad overview's remapped key `sublist` itself, not a path ending in `SquadOverviewPlayerInformationSubsOnly` (template outline, recon 2026-11-26). Each is recognised by its exact element name together with that exact list binding; both must match, and every tile shape check still applies.
  7. The reasons tiles kept the game's look are counted per tile and logged with their real count at the end of each walk, when lists leave the screen and before a switch-off, never per frame. An unused layout field and its test were removed.
- **Why:** the P5 gate review found that a bare address could be reused after the game dropped T7UI's list, which could show the previous player's values; that a restore could write older items back; and that the first loop guard counted every bind, so fast browsing ended the merge for the rest of the panel visit. The other points were smaller gaps of the same kind. Two were left on purpose: the pointer caches for list paths, which only ever leave a list as the game shows it, and the frame-time note, which became part of the in-game check.

## D-056 Match tiles after in-game round 1 (2026-11-28)

- **Decision:**
  1. In both tile shapes T7UI's number goes right after the condition switch, in the icon's place, and nothing else in the tile moves. The expanded tile reads Condition %, rating, face on the game's one line; the line's own space-between spacing gives the gaps, so the number carries no margin class. T7SEN chose this layout ("B: %, rating, face") from mockups made from the round's screenshots. This replaces D-054 item 3 and the expanded part of D-052: the bar does not grow, so a face on its own line was cut in half at the bar's bottom edge.
  2. The game's icon is hidden by width, height and visibility. In the collapsed tile the icon's container stacks its children, so a hidden icon that kept its 16 px height pushed the number below it and moved the position label and rating out of line.
  3. A text with no value yet that is still unbound while its tile's icon is bound is bound by T7UI at the next frame step; the periodic check finds such texts. In round 1 and again in the recheck, 9 of 10 expanded tiles made at a mid-match expand kept the game's heart: the recheck's dump showed T7UI's text in every one of them, empty, and the log never saw the game bind one, so they had never been bound. T7UI adds the text inside the game's row bind and, until now, bound it itself only when the icon was already bound; the switch binds its icon only when it shows it, so at that moment it was not, and the game does not bind the row again. At a match start the walk path binds the texts after the icons, which is why the first recheck step passed. A first guess, that T7UI read an icon the switch had replaced, did not hold: the check added for it (the icon must still be the switch's child, else the current one is used, with one fact line) never fired in the recheck; it stays as a guard. One fact line per reason says why a tile keeps the game's look (another icon shows, the game hides the icon, the game fades it, no icon at the moment), and one says when texts were bound late.
  4. The feature texts in the settings file name only places seen in game: merged technicals "such as the player profile and the player hover tooltip (Tactics included)"; match tiles "coloured Condition % in place of the condition icon, in the expanded and the collapsed bar". Individual training and the match player report were not checked (round 1 step 6 not run).
- **Why:** in-game round 1 (docs/results/2026-11-28-p5-ingame.md). Values, colours, the injury rule, substitutions, live switching, live colours and the fail-safe all passed on the collapsed bar; the layout in both bars and the numbers in the expanded bar did not.
- **Effect:** the expanded-tile layout code, its Core plan and its tests are removed. REQ-MATCH-01 is amended to match. The second recheck passed at the match start (100% included), after a mid-match expand and in the subs view.

## D-057 What P6 changes, from T7SEN's answers (2026-11-28)

- **Decision:**
  1. (Replaced by D-063: the preset was removed.) The ColourBlindSafe preset is an orange to blue palette, bad to good #CD6E6B, #E8801D, #FFDE6F, #FAF4E6, #89E9FE, #53B9F7, #4F83FF: staff attributes take colours 1, 3, 5 and 7 at 6, 11 and 16; Condition 1, 3, 4, 5 and 7 on the game's bands; Sharpness all seven on the game's seven bands; Jadedness 7, 5, 4, 3 and 1, because a higher value is more jaded. Neighbouring bands stay at least dE 13.8 apart with protanopia and deuteranopia, against 1.2 to 2.2 for the game's own scale (docs/results/2026-11-28-colour-blind-check.md). Decided by T7SEN ("Orange to blue, 7").
  2. Presets colour the numbers T7UI shows: staff numbers, Condition, Sharpness, Jadedness and the match tiles. The game's own player attribute numbers keep the colours chosen in the game's Preferences (its colour schemes, its Custom colours and its seven thresholds). Decided by T7SEN ("T7UI's numbers"); REQ-COL-02 amended, the settings text for the attribute override says "staff attributes".
  3. The Screens section has ten keys, one per place T7UI can tell apart (D-059). Decided by T7SEN ("10 keys T7UI can tell apart").
- **Plan said:** the settings plan: colours for staff and player attributes, and nine planned screen keys.
- **Why:** FM27 writes player attribute colours inline from its own colour settings and rewrites them on every row bind; changing them would need a hook on the game's colour setters across about forty templates, against the frame budget and patch safety, and the game already lets the player choose those colours. The game's own red to green scale is the hardest case for the common red and green colour deficiencies.

## D-058 How the presets colour T7UI's numbers (2026-11-28)

- **Decision:**
  1. Game: staff numbers keep the game's own staff level colour classes, which is how the game colours the same staff level words; Condition, Sharpness and Jadedness keep D-044. The game's attribute colour schemes and thresholds do not drive staff levels in the game either, so following them would make T7UI's numbers disagree with the game's own words.
  2. KRoll93Style: staff attributes 6, 11 and 16 with colours from the game's own palette: grey #B7B7B9 (`--colours-ui-text-soft`), white #FFFFFF, green #4EEB3D and orange #F58207 (`--colours-linear-scale-strong-10` and `-3`). Condition, Sharpness and Jadedness keep the game's bands.
  3. A valid Colours override replaces the preset's bands for its value kind under every preset, Game included.
  4. (Tint replaced by D-062: T7UI sets only the text colour.) A staff number that takes a T7UI colour gets it as an inline text colour, set where its value arrives and cleared for a band word, a missing value, a rebind, a switch-off and a table that leaves the screen, so a recycled row never keeps another person's colour. Where the game draws a band tint behind the number (the profile pill), the tint takes the same band colour at the game's own alpha (0x29). Scout assignment cells keep their look from the design review (light text in the game's badge). Under Game with no override no T7UI colour is set and no lookup is made.
  5. (The reading of the game's mode replaced by D-062: removed; the preset replaced by D-063: removed.) FM27's own Colour Blind Mode is a full-screen filter over the whole picture, T7UI's numbers included, so the Game preset does nothing for it. ColourBlindSafe is meant for players who leave that mode off: its settings text says so, and while both are on the log says so once. T7UI reads the game's mode by name for that line and for the self-check report; if the read fails, the line says "unknown" and nothing else changes.
- **Decided without asking:** conventional defaults, named to T7SEN with the P6 report, to be changed if he wants.

## D-059 The Screens section (2026-11-28)

- **Decision:** ten per-screen switches, default on, one per place T7UI can tell apart (T7SEN, "10 keys T7UI can tell apart"):
  1. StaffProfile: profile-style staff cells: the staff profile, the staff hover card, My Profile and Training Coach Assignments. These cells carry no list or panel T7UI reads, so they cannot be told apart without a walk up the tree at every bind.
  2. StaffSearch: the staff search table, which is also the Staff Recruitment screen and the staff shortlist (one table bound to `personsearch.PersonList`), and the search filter levels.
  3. StaffRecruitment: the recruitment focus scouts and analysts, job applicants and the Scouting Assignments cells.
  4. ClubStaff: club staff tables and every other staff table. 5. ManagerCreation: the new career manager creation and persona tables.
  6. SquadTable and 7. TacticsTable: the Squad table, and the Tactics table on the Tactics screen and the pre-match team selection (in-match tables keep the game's look, D-046); each gates squad-condition with its full headers and jadedness.
  8. PlayerProfile: merged lists hosted in a panel (the player profile, and by the templates individual training and the match player report). 9. PlayerTooltip: merged lists under the game's floating element, the attributes hover tooltip on every screen. 10. MatchScreen: the live match squad bar.
- **How:** a table, list or pair takes its screen once, when T7UI first classifies it: staff tables by their list path and table factory, profile and scout cells by their shape, squad tables by their kind, merged pairs by one walk of at most 64 ancestors, match tiles by the feature. A screen check never runs per row. Each engine keeps the screen switches as it last applied them and compares them at its frame step: a screen switched off gives that screen's cells, headers or lists back to the game at once; a screen switched on walks what is open. One Info line per feature and screen says so. A feature whose screens are all off counts as switched off: the panel shows it as off and the badge stops counting it. The master switch and the Features switch still win.
- **Plan said:** the settings plan: StaffProfile, CoachAssignments, StaffRecruitment, StaffSearch, SquadTable, TacticsTable, PlayerProfile, TacticsPlayerPanel, MatchScreen.
- **Why:** a key that cannot be told apart in the game would promise a switch that does not work. Tactics has no player side panel (D-052).
- **Effect:** individual training and the match player report fall under PlayerProfile from the templates; neither was seen in game. The Squad screen's hover tooltip is taken to sit under the same floating element as the Tactics one, which the in-game round checks.

## D-060 The debug log (2026-11-28)

- **Decision:** `General.DebugLog`, off by default, applies on save. Its lines are written at Info level, because BepInEx drops Debug lines by default, and start "T7UI <feature> debug: ", with the text built in Core (`DebugLines`). While it is on T7UI writes: "T7UI debug log on" and "off" at each change (always written); a settings snapshot after each save (master switch, preset, colour overrides in use, features off, screens off, badge places); one counts line per engine after each save (tables, links, failed and similar counters it already keeps); a line when a feature's shown health really changes; the full text of each counted error of the fail-safe and of a failed install, at most 4,000 characters; the list path of a squad or tactics table T7UI does not recognise, at most 32 a session; and the research lines that until now always went to the log (the first value of a kind, the game's first bind, template sources, culture choice), at most once each. No line is written per row or per frame.
- **Also:** the build maps source paths in the debug symbols to the repository root (`PathMap` in Directory.Build.props), so a stack trace never shows a folder on the machine that built the release; the start failure line is kept on one line without T7UI.Core.
- **Plan said:** design: "a debug log switch"; the logging rules: debug lines only when DebugLog is on.
- **Why:** an issue report needs the second and third error, the stack trace and what was on screen, and the normal log must stay one short line per event. The research lines were for the build phases; issue reports turn them on with DebugLog.
- **Effect:** later in-game checklists that need a research line set `General.DebugLog = true` first.

## D-061 Fixes from the P6 review (2026-11-28)

- **Decision:**
  1. A staff number text gets a colour only after T7UI checks it is still one of its own number cells; until a feature has shown OK, a shown number gets the same check. An entry whose address now holds another game text is forgotten instead of coloured, so a reused address is never painted and never marks a feature OK.
  2. When the cell book forgets its loose cells at its limit, every loose colour is cleared and let go too; when a staff table leaves the screen, colours of profile texts that are on no panel are cleared and let go, so closed profile screens are not kept in memory.
  3. When the colour cache is full (16,384 texts), it is marked full and the game's value callback does no search for room; T7UI looks for room again after colours are let go or at most once every 600 frames, and new numbers keep the game's colour meanwhile, with one warning.
  4. A staff table that comes back on screen (a tab switch) while a colour preset or override is in use is bound again once at the next frame step, in its own guarded tool, so its numbers take their colour again. A table walk that fails on one table counts it, logs once and goes on with the others.
  5. (Replaced by D-062: the reader was removed.) The game's Colour Blind Mode is read in its own method, compiled only when called inside the reader's catch, and the report writer falls back to "unknown" if that line fails, so a game patch that renames the field cannot stop the self-check report. The reader keeps a version that goes up when it reads a different word, and the delayed first read runs whatever the preset, so the report shows the mode the game set.
  6. Each feature's screen bits are worked out from its screen list; merged pairs and profile and scout cells take their screens from the same Core rules their tests check; three unused helpers were removed. Full headers react only to the SquadTable and TacticsTable switches.
- **Why:** the P6 gate review (no blocker, two major, six minor, four suspected): a reused address could colour an unrelated game text, and a renamed game field could have stopped the self-check report on a new build. The suspected tab-switch loss of colours is fixed without waiting for the in-game check. Left to the in-game round: whether the game writes its Colour Blind Mode field on a change, and the Squad screen tooltip's host.

## D-062 P6 after in-game round 1 (2026-11-28)

- **Decision:**
  1. T7UI sets only the text colour of a staff number, never a background. Under a colour preset the band tint T7UI drew (D-058 item 4) showed as a box behind every profile number, and the game shows no such box there under its own colours, although its staff level classes do name a background. The numbers now look as the game's own do, in the preset's colour. Seen by T7SEN in round 1 step 2; the recheck showed the profile with no box.
  2. (Settings text sentence replaced by D-063: the preset was removed.) The reading of FM27's own Colour Blind Mode is removed (D-058 item 5, D-061 item 5): with the game's mode set to Protanopia, T7UI's field still read as off, so its log line never came and the report line would have been wrong. Decided by T7SEN ("Remove it"). The settings text keeps saying that ColourBlindSafe is meant for players who leave the game's mode off. Round 1 confirmed that the game's mode is a filter over the whole picture: with Protanopia at intensity 0.25 every pixel of the screen shifted, T7UI's numbers included.
- **Effect:** the self-check report lists the preset, the colour overrides in use, the screens switched off and the debug log; it no longer has a line for the game's Colour Blind Mode. 19 tests of the removed code went with it.

## D-063 The colour-blind preset removed (2026-11-29)

- **Decision:** the ColourBlindSafe preset is removed, with its palette, its bands, its settings text and its tests. General.Preset accepts Game and KRoll93Style. Condition, Sharpness and Jadedness use the game's own bands under every preset (D-044). Decided by T7SEN on 2026-11-29: "Anything regrading colorblind is gone. Make sure it's purged from everywhere." The history stays as it happened: D-057 item 1 and D-058 item 5 are marked replaced, and the P6 evidence (docs/results/2026-11-28-colour-blind-check.md, the P6 gate and in-game results, the test log rows) records what ran then. A departure from the brief, which asks for a colour-blind safe preset; the brief itself is left as written.
- **Why:** T7SEN's choice. FM27's own Colour Blind Mode is a filter over the whole picture that already covers T7UI's numbers (seen in P6 round 1 step 12), so players who need it keep the game's own route.
- **Effect:** a settings file that still says `Preset = ColourBlindSafe` gets one BepInEx warning at the first start ("Config value of setting ... could not be parsed and will be ignored"), keeps Game, and BepInEx rewrites the line to `Preset = Game` when it saves the file after binding (BepInEx be.755 `ConfigEntryBase.SetSerializedValue` catches the parse error and keeps the value). The name typed in during play keeps the last good preset, and BepInEx warns again at each save of the file while the line stays. `PresetBands.SquadDefault` keeps its preset parameter, now unused, so its callers stay as they are. REQ-COL-02, the settings and colour notes and docs/design.md updated. 17 tests of the removed preset went with it (1412 Core tests).

## D-064 The self-check report is keyed on the game build and the T7UI version (2026-11-29)

- **Decision:** a session writes `BepInEx\T7UI\selfcheck-<build>.txt` and keeps it current as D-022 describes (written again after each health or settings change, at most every two seconds, through a temporary file moved over the report, the summary line once with the first write) when no report exists for the build, when the report's `T7UI: <version>` header line is missing or names another version, when the report's header has a line that starts with `Dev: ` (the dry-run line `Dev: simulated missing anchors: ...` of D-065, or `Dev: simulated all disabled`), or when the session is a dry run itself. Otherwise the report is left alone. Only the header is read (up to the first blank line, at most 4,096 characters); a report that cannot be read is left alone for the session with one warning, "T7UI self-check report not read: <message>". The rule is `SelfCheckReport.ShouldWrite` in Core, with unit tests. Decided by T7SEN on 2026-11-29: "Key on build + version". This replaces D-022's rule that a later session on the same build never writes the report again.
- **Why:** after a T7UI update on the same game build, the old report would have gone on describing the old version, so a report attached to an issue could come from a version no longer installed. A dry run's report must never stay as the record of a build.
- **Effect:** each game build still has one report under the same name; it shows the first session of the T7UI version now installed. The frame hook now runs the features before the report, so the first write and the summary line come after the features' first install pass, a dry run and any failed resolve included. Any header line that starts with "Dev: " marks a report as not a record: a report written while Dev.SimulateAllDisabled is on carries the line "Dev: simulated all disabled" (after the dry-run line when both apply) and is replaced by the next session. REQ-HEALTH-01 amended.
- **Extended by D-070 (2026-11-29):** the report is kept only while its `Game:`, `Store:` and `BepInEx:` header lines also match the running session, so a BepInEx update or a store package update writes it again.

## D-065 The patch-day dry run: Dev.SimulateMissingAnchors (2026-11-29)

- **Decision:** a Dev key `SimulateMissingAnchors` (string, empty by default, REQ-SET-06) lists feature ids separated by commas. It is read once at start, so a change applies at the next start. Core parses it (`SimulatedAnchors`): names trimmed, matched to the six user feature ids without regard to case, repeats counted once, order kept; the badge and unknown names are left out with one warning, "T7UI dev: SimulateMissingAnchors ignores unknown feature ids: ...". At the first frame step, before any feature installs, each listed feature goes through `FeatureTable.ResolveFailed` with the reason "anchors not found (simulated by Dev.SimulateMissingAnchors)", the same path a real missing anchor takes. The log line "T7UI <id> disabled: <reason>", the yellow badge, the panel and the report all show it. The report gets one header line, "Dev: simulated missing anchors: <ids>", after the "Badge:" line and before the settings lines, and a dry-run session writes the report even when one exists (D-064). The feature installs now test whether a feature is on instead of whether it is switched on: a listed feature with its own engine (merged-technicals, match-tiles) patches nothing, and a shared engine (staff cells, squad cells) installs only for a neighbour that is on. Decided by T7SEN on 2026-11-29: "staff-search + match-tiles, report marked".
- **Why:** patch day is when the badge, the panel and the report matter most, and a real broken anchor cannot be made on demand. The reason says "simulated", so a dry run can never pass for a real failure. SimulateAllDisabled (P2) only changes what the badge shows and does not take the failure path.
- **Effect:** a listed feature keeps the game's own display for the session. Its neighbour in a shared engine keeps working, because every patch body and frame step checks its own feature: staff-numbers with staff-search listed, jadedness with squad-condition listed. Listing staff-numbers no longer leaves staff search tables unclassified: while staff-numbers is not on (switched off, stopped by the fail-safe, a failed resolve or a dry run), new staff tables are classified by a tool of their own, staff-classify-off, so staff search tables still show numbers and staff-numbers' own tables keep the game's words. While staff-numbers is on, a classification error still counts against it. With the key empty, the cost is one bool test per frame.

## D-066 Unused proof helpers removed (2026-11-29)

- **Decision:** `RowTally`, the counters of the staff table proof, is removed with its 6 tests. `CoachingRatingBands` keeps only `BandOf`; `Check`, the `BandCheck` enum, `TryParseShown`, `BandOfClass`, `IsBandClass`, `ClassPrefix` and the band names are removed with their 25 tests. `BandOf` stays for the cross-check of the staff search level ranges (`StaffLevelRanges.MatchesFixedTable`) and its tests. Decided by T7SEN on 2026-11-29: "Remove in P7" and "Remove them too".
- **Why:** the M0 proofs they served were removed in P3 (D-034), and a search of the source and the tests found no other caller.
- **Effect:** 31 tests went with them. With the 44 new tests for D-064 and D-065 and 15 more for the Dev lines of the report, the Core suite has 1440 tests (1412 before P7).
- **Extended by D-067 (2026-11-29):** four more proof-era members with only test callers were removed.

## D-067 Fixes from the final review (2026-11-29)

- **Decision:**
  1. The squad value guard keeps one log slot per cell kind. The `morale` column (icon and word, D-051) makes a text of a kind that had no slot, so its first bind threw and three binds would have stopped squad-condition. No in-game round had opened a view with that column.
  2. A stopped staff frame step (staff-cells-tick, staff-filters-tick) and every staff engine tool now reach health as the squad, merged technicals and match tiles tools do: the feature or features the tool serves are switched off with a reason naming it, and their removers run (`StaffTools`). Before, a stopped staff tool left the badge on OK while live switches no longer reached the cells.
  3. A stopped full headers frame step takes the headers' own stop path: the game's header texts come back and the headers stop for the session with one warning; the cells go on.
  4. After the fail-safe stops staff-numbers, a profile or scout cell the restore walk could not reach (off the panel then) gets the game's word back at its next bind, as after a switch-off in the settings (D-033).
  5. When the staff cell book reaches its limit of loose cells and forgets them, the next frame step walks the live panels once, so the value guard sees every profile and scout cell still on screen.
  6. The staff search filter levels read a dropdown's list path at bind time only when its selection needs it, or while General.DebugLog is on.
  7. Match tiles check every second whether a followed bar list is still on a panel, whatever detach events came before, so a match screen taken down without one is still let go (REQ-CORE-08).
  8. Merged technicals: the first culture read from the game's own language strings after the install is the session's first pick and is written as debug facts only (D-060); the Info line "language changed" stays for a real change between two cultures.
  9. The Core boundary check accepts only .NET framework assemblies in the built Core and refuses any reference by file path.
  10. The build files, `nuget.config` and the issue form carry the SPDX line (D-009). Data files that take no comment or need none (the JSON files, `.editorconfig`, `.gitattributes`, `.gitignore`, `tools/recon/requirements.txt`) carry none.
  11. `StaffAttributeBinding.IsWordCell`, `IsNumberCell` and `NameElementName` and `StaffLevelRanges.SampleValue`, left from the M0 proofs with only test callers, are removed with their tests, as D-066 did for the others. Decided by T7SEN ("Remove them").
  12. `docs/design.md` describes what ships: features 2, 3, 4, 5, 6, 9, 13 and 14 and the badge's look follow the decisions that changed them, each cited. Decided by T7SEN ("Update to current").
  13. Code comments and docs say what a project rule means in plain words instead of citing internal labels or notes by name. Decided by T7SEN ("Replace now").
  14. A Morale icon T7UI always hides (D-051 item 2) also gets an inline minimum width of 0 and a hidden visibility, both cleared again on removal. In the final in-game round the icon of the icon-plus-word column still showed: its element is an image whose own class gives it a minimum width, which beats the zero maximum width, and the game shows it again when its value arrives. With the fix only the word shows.
- **Why:** the final review read every file built in P0 to P7; each finding was checked against the code or the docs before a change. Item 14 comes from the final in-game round.
- **Effect:** 9 new Core tests and 11 removed with the helpers (1438 in all). The final in-game round passed on this build: the Morale column, 19 of 19 staff values, save and load then a match, the merged list's culture line, the forced error (docs/results/2026-11-29-final-ingame.md).

## D-068 BepInEx be.793 from the pin refresh (2026-11-29)

- **Decision:** T7UI moves from BepInEx 6.0.0-be.755 to 6.0.0-be.793+dbc82f0, the newest bleeding-edge build on the builds page on 2026-11-29. Decided by T7SEN ("Move to be.793").
- **Why:** the 29 builds after be.755 are fixes and small additions, and their changelog lists no change to what T7UI uses (`BasePlugin.Load`, `ConfigFile`, Harmony, Il2CppInterop type injection). Several of them keep the game starting where an earlier build stopped: be.761 carries on without the interop assemblies instead of crashing, be.763 starts when the config file cannot be written, be.786 and be.787 keep the chainloader running when Unity members are stripped. T7UI 0.0.1, built against be.755, ran on be.793 in one session with every feature, ManagerLife and Ewige Tabelle (test log, 2026-11-29).
- **What changes with it:** be.793 bundles Il2CppInterop 1.5.3 (be.755: 1.5.1-ci.829) and Doorstop 4.6.0 (4.5.0). HarmonyX stays 2.10.2: be.793 ships the same `0Harmony.dll`. The trial install left the `dotnet` folder as it was, so be.793 ran on the bundled .NET 6.0.7 runtime; the reinstall found the zip's `dotnet` folder the same as the installed one (187 files, the same hashes; docs/results/2026-11-29-pins-gate.md). The interop assemblies are generated again on the first start, and T7UI is built against them.
- **Effect:** T7UI is built against the be.793 interop (it references Il2CppInterop 1.5.3), so the release needs be.793; whether it loads on be.755 is not checked. On be.793 the gate passed, then the load check, the staff value spot check against FMLibreEditor, and a save and load followed by a match (docs/results/2026-11-29-pins-gate.md and 2026-11-29-pins-ingame.md). The forced-error check was not run again on be.793: T7SEN judged the move did not break the plugin ("There is no need to test everything again"); it last passed on be.755 with the final build. The README, the BepInEx guide, the release drafts, the plugin readme, the issue form example and the design name be.793. The test packages, the .NET SDK, ilspycmd, UnityPy and the pinned Actions were already the newest versions on 2026-11-29 and do not change; .NET SDK 11 and Python 3.15 are not taken.

## D-069 The listing names the full tested builds (2026-11-29)

- **Decision:** the release listing's status line reads "Beta, tested on FM27 27.1.1+2511875 (Game Pass) with BepInEx 6.0.0-be.793." and the listing names the version 1.0.0-beta.1. Decided by T7SEN ("Full build numbers", "1.0.0-beta.1").
- **Brief said:** Beta, tested on Game Pass 27.1.1 (with a dash in place of the comma).
- **Why:** the line names the exact builds behind the test log: every in-game check ran on FM27 27.1.1+2511875 (Game Pass 0.9.2562.0), and the release needs be.793 (D-068), where the load check, the staff value spot check and a save and load with a match passed. The comma replaces the brief's dash, as the writing rules ask.
- **Effect:** `docs/release/listing.md` carries the line and the version. The release step must give the code and the tag the same version. The README and the beta notes keep their own status lines until they are revised.

## D-070 The self-check report is also keyed on the store build and the BepInEx build (2026-11-29)

- **Decision:** a session keeps `BepInEx\T7UI\selfcheck-<build>.txt` only while the first header lines that start with `T7UI: `, `Game: `, `Store: ` and `BepInEx: ` equal the running T7UI version, game build, store build and BepInEx build, and no header line starts with `Dev: `. In every other case it writes the report and keeps it current as D-022 and D-064 describe; a missing line counts as different. Lines are compared exactly, after a trailing carriage return is trimmed, and only the header is read, as before. The rule is `SelfCheckReport.ShouldWrite` in Core, with unit tests; `SelfCheckWriter` passes the game build and the BepInEx build that the report itself shows. Decided by T7SEN on 2026-11-29: "Yes, all four lines". This extends D-064.
- **Why:** D-064 read only the `T7UI:` line and the `Dev:` lines. After the move to be.793 (D-068), the report in the install still named be.755 and the feature states of its first session, while the health panel showed be.793. A report attached to an issue must describe the setup that is installed. The store line counts because a Game Pass package update can keep the same game build number. The game line counts because the file name turns characters such as `+` into `-`, so two game builds could share one file.
- **Effect:** each game build still has one report under the same name; it now shows the first session of the T7UI version, store build and BepInEx build now installed. Reports written by T7UI 0.0.1 already carry all four lines, so only a report from another setup is written again. 30 new Core tests; the suite has 1468 tests (1438 before). In game on be.793, the first start rewrote the report that still named be.755, and the next start left it alone (docs/results/2026-11-29-selfcheck-bepinex.md). REQ-HEALTH-01 amended.

## D-071 How the before and after pictures are taken and kept (2026-11-29)

- **Decision:** each feature's pair is the same screen at the same moment with T7UI switched off and then on through the master switch `General.Enabled`, changed live while the game runs, in a session started with T7UI on. The repository keeps one picture per feature in `docs/release/images/`, cut from the full 1920×1080 screenshots at 1:1 pixels to the part that changes, with "Without T7UI" and "With T7UI" labels. The full screenshots are kept outside the repository for the download sites. The 1280×640 share image (`docs/release/images/share-card.png`) shows two of the pairs side by side, staff numbers and squad Condition, cut at 1:1, on T7SEN's brand: background #111114, his purple T7 mark next to the T7UI name, the "With T7UI" label in #a855f7, text in Segoe UI. The health badge and panel picture is taken during the release's live check, from the release zip, so it shows the release version. Decided by T7SEN on 2026-11-29: "Master switch, I edit", "Six cropped pairs + card", "At 6.5's live check", "C: two features", "Purple mark".
- **Brief said:** before and after screenshots per feature, from an unedited save, and a 1280×640 before and after share image used as GitHub's preview and the listing cover.
- **Why:** with only one feature switched off, the "before" picture would still show the T7UI badge, so it would not show the game as it is; the master switch removes every change and the badge. A session started with T7UI off installs nothing, and switching it on then needed the screen rebuilt (docs/results/2026-11-27-p3-ingame.md, step 3), so the round starts with T7UI on. Twelve full screenshots would add about 14 MB to the repository for good, and at the README's width the changed numbers are too small to read; the cut pictures add about 2 MB. The health panel prints the T7UI version, which is set at the release. The share image is shown small in link previews, so it carries few rows and no full screens; Microsoft's font FAQ allows images of text made with Windows fonts.
- **Effect:** six pictures, the README's Before and after section and the share image (REQ-DOC-06), evidence in docs/results/2026-11-29-screenshots.md. One club's staff in the test data have edited values, so none of them appears; the other values shown are the game's own. The share image is 138 KB, under GitHub's 1 MB limit for a social preview; it is set in the repository settings once the repository is public. The listing's picture places stay open until the upload, and the badge picture is still to come (the six picture places name their pictures since D-072; the badge picture stays open).
- **Added for 1.0.0-beta.3 (2026-12-22):** picture 08, team fixtures, is a pair from two sessions on the same day, one with T7UI switched off through `General.Enabled` and one with it on. This departs from the rule above, and the two sessions ran two dev builds. Both show the same screen on the same day in the save, and the cut parts are the same pixels everywhere T7UI draws nothing ([pictures](results/2026-12-22-beta3-pictures.md)). Picture 07 for this version is shot before the release (D-084).
- **For 1.0.0-beta.4 (2026-12-23):** picture 08 is one pair from one session again. Picture 07 is shot before the release, as D-084 has it ([pictures](results/2026-12-23-beta4-pictures.md)).

## D-072 The BepInEx guide follows the tested setup; four release day facts stay open until the release (2026-11-29)

- **Decision:** the guide tells Game Pass players to rename `winhttp.dll` to `version.dll` before the first start, the name on the tested install. It names no exact Steam or Epic path, only the folder the launcher installed the game into, and drops the line on what Game Pass players set in the Xbox app. Its BepInEx uninstall list is the top level of the be.793 zip, `changelog.txt` included. The release check accepts exactly four open placeholders, each a fact that exists only on release day: the release date in the beta notes, the two site page links and the badge picture in the listing. The release fills them, and its own scan must find none before the tag.
- **Brief said:** the guide shows the path for each store (REQ-DOC-02).
- **Why:** no Steam or Epic install has been checked and no early user has reported, so an exact path would be a guess. The only Game Pass install checked starts BepInEx through `version.dll`; whether `winhttp.dll` works there is unknown, so the guide gives the name known to work. The uninstall list was compared with the be.793 zip on 2026-11-29 and missed `changelog.txt`. The release date and the site pages do not exist before the release, and the badge picture is taken in its live checks.
- **Effect:** the README and the guide hold no placeholder. REQ-DOC-02 is met for Game Pass with its path, and for Steam and Epic without an exact path until a user or an official page confirms one. Evidence in docs/results/2026-11-29-release-check.md.
- **Partly replaced by D-073 (2026-11-29):** the release date is still filled before the tag; the badge picture and the two site page links are added in a docs commit after the uploads, and before the tag the listing holds no placeholder in their place.

## D-073 The release tag marks the commit the release files are built from (2026-11-29)

- **Decision:** the tag `v1.0.0-beta.1` goes on the docs commit that fills the release date, the commit both release zips are built from. In that commit the listing's two site page lines read "added after the upload" and the badge picture line is taken out, so the tagged files hold no placeholder. After the live checks of the release zip and the uploads, one docs commit adds the badge and panel picture, the two site page links and the release's check records. Decided by T7SEN.
- **Brief said:** nothing on the order. D-072 said the release fills all four release day facts and finds none before the tag.
- **Why:** both DLLs carry the commit they were built from in their product version, so the tag and the DLLs name the same commit only if nothing is committed between the build and the tag. The badge picture is taken from the release zip in its live checks, after the build, and the site pages exist only after the uploads, which come after the repository is public and the GitHub release exists.
- **Effect:** the tagged commit and the source zip hold no placeholder, and the release's DLLs name the tagged commit. The listing on `main` gains the picture and the links in the commit after the release.
- **For 1.0.0-beta.3 (2026-12-22):** the badge picture is already in the listing before the release (D-084). The tag rule holds.

## D-074 FM Scout's page title leaves out " for FM27"; FM Scout gets smaller copies of two pictures (2026-11-29)

- **Decision:** on FM Scout the page title is the listing title without its closing " for FM27" (54 characters). sortitoutsi and the listing keep the full title. FM Scout's file space takes at most 358.4 kB per file, so it holds a 256-colour PNG copy of picture 02 and a JPEG copy of picture 04; the pictures in `docs/release/images/` are unchanged. Decided by T7SEN.
- **Brief said:** the listing title `T7UI – Numeric Staff Attributes, Condition & Jadedness for FM27` on both sites.
- **Why:** FM Scout's title box takes 60 characters and the full title has 63. The page sits under FM Scout's Football Manager 2027 Mods, so the game is still named. Picture 02 is 405,879 bytes and picture 04 909,104; the copies are 269,239 and 343,543 bytes and look the same side by side.
- **Effect:** the two listings differ only in that title and in how FM Scout stores the pictures. Evidence in docs/results/2026-11-29-release.md.

## D-075 1.0.0-beta.2 is for FM27 27.2.0 only (2026-12-09)

- **Decision:** T7UI 1.0.0-beta.2 is built against the interop of FM27 27.2.0+2531741 (Game Pass 0.9.2667.0) on BepInEx be.793 and is checked on that build only. Whether it loads on 27.1.1 is not checked. Decided by T7SEN.
- **Brief said:** T7SEN fixes T7UI after every FM27 patch; nothing on older game builds.
- **Why:** BepInEx regenerates the interop after a game update, and T7UI is built against it. Two members T7UI read were renamed or moved in 27.2.0: `TranslationID.TranslatedString` became `GetTranslatedString()`, and `SIStyleSetter.m_bindingHandler` moved into `SIStyleSetterCore`. A build that reads the new members cannot run on the old ones. Players update the game through their store, so the older build is not worth a second set of checks.
- **Effect:** the README, the guide, the listing and the issue form name 27.2.0. The Morale word reads the binding handler through `SIStyleSetter.m_core`, in its own method that is never inlined, so a later move of that member stops only the Morale word and not the other squad cells.

## D-076 The staff features and the colour presets are removed; FM27 27.2.0 shows staff numbers itself (2026-12-09)

- **Decision:** `staff-numbers` and `staff-search` are removed with their code, Core types, tests, feature switches (`Features.StaffNumbers`, `Features.StaffSearch`) and the five staff screen switches (`StaffProfile`, `StaffSearch`, `StaffRecruitment`, `ClubStaff`, `ManagerCreation`). `General.Preset`, `Colours.AttributeThresholds` and `Colours.AttributeColours` are removed too. The README and the listing point players to the game's own option. Decided by T7SEN ("Retire them", "Remove it", "Remove them too").
- **Brief said:** staff attributes as numbers 1 to 20 on every staff screen and in staff search (REQ-STAFF-01 to REQ-STAFF-07); two colour presets (REQ-COL-02).
- **Why:** FM27 27.2.0 added "Use numbers to display non-player attributes" in Preferences, Detailed, Display, off by default. With it ticked, the staff profile, Staff Recruitment, All Staff, the Coach Assignments panel and the staff search filters show numbers in the game's own colours; Godwin Ababio's 19 values equal those checked against FMLibreEditor on 27.1.1. The same patch rebuilt the staff attribute cells (a new template, `AttributeBadgeNonPlayer`, holds a word badge and a number badge and the option picks one), so T7UI's staff cells stopped applying. Rebuilding them would repeat the game's option and give each patch two more features to break. Code that never runs still has to build on every patch, and this patch's build errors were partly in it. With the staff numbers gone the presets changed nothing, since Condition, Sharpness and Jadedness use the game's bands under every preset (D-044, D-063).
- **Effect:** four user features remain and the badge counts them (`T7UI ✓ 4/4`). REQ-STAFF-01 to REQ-STAFF-07 and REQ-COL-02 are retired. Old lines for the removed settings stay in players' settings files and do nothing. Pictures 01 and 02 leave the README, the listing and `docs/release/images/`, and the share image is made again from the Squad table pictures (T7SEN's pick). The listing title becomes `T7UI – Condition, Sharpness & Jadedness Numbers for FM27` (56 characters; FM Scout's without " for FM27", 47, D-074); T7SEN changes the two site pages. Of the three required beta checks, the FMLibreEditor spot-check of staff values no longer applies, as T7UI shows no staff values; T7SEN chose to drop it for 1.0.0-beta.2 rather than check squad values instead. Evidence in docs/results/2026-12-09-patchday-ingame.md.

## D-077 FM Scout is paused; T7UI is listed on GitHub and sortitoutsi only (2026-12-09)

- **Decision:** T7UI leaves FM Scout for now. The listing, the release steps and the release records name GitHub and sortitoutsi only. This is a pause and not a rejection: FM Scout can come back with a new decision. Decided by T7SEN ("Remove FM scout from now on", "we might add it back in the future").
- **Brief said:** releases on GitHub, sortitoutsi and FM Scout (R9).
- **Why:** the 1.0.0-beta.1 page sent to FM Scout on 2026-11-29 was still waiting for a moderator on 2026-12-09, and a page that waits has no edit option, so it could not take the 1.0.0-beta.2 text and zip.
- **Effect:** the listing drops its FM Scout line, and the 1.0.0-beta.2 release record shows FM Scout as paused. D-074 and the 1.0.0-beta.1 records stay as the history of that upload. The FM Scout copies of the text and pictures stay in the maintainer's notes for a later return.

## D-078 A report written after a forced error is marked and replaced at the next start (2026-12-09)

- **Decision:** once `Dev.ThrowInHook` has thrown in a session, the self-check report written in that session gets the header line `Dev: forced errors`, after the other `Dev:` lines. The mark stays for the rest of the session, even after the switch goes back off, because the features the test switched off stay off until the game restarts. As with every `Dev:` line, the next start writes the report again (D-064, D-070). A session that kept the report at start takes it over at its first forced error, so the report shows the test's result, with the mark. This extends D-064 and D-070.
- **Why:** the forced-error test left no mark in the report. A report written in that session, for example the first one after a new T7UI version, named the same T7UI version, game build, store build and BepInEx build as the next normal session, so that session kept it. The report then listed working features as disabled. A dev build carries the same version, so it didn't help either.
- **Effect:** nothing changes for players with the Dev section off. The rule is `SelfCheckReport.Text` and the `ForcedErrorsLine` in Core, with 8 new Core tests (1133 in all); the plugin reads `SafeHook.ForcedErrorThrown`. REQ-HEALTH-01 amended.

## D-079 The .NET SDK pin moves to 10.0.405 (2026-12-21)

- **Decision:** `global.json` pins SDK 10.0.405, still with no roll forward. T7SEN chose this over installing 10.0.404 again ("Move it", 2026-12-21).
- **Why:** 10.0.405 replaced 10.0.404 on the development machine, so nothing built against the old pin. 10.0.405 ships with the 10.0.16 runtime, a security release from 2026-12-08, and is the newest SDK in the official 10.0 release feed on 2026-12-21.
- **Effect:** the plugin and Core still target net6.0 and the tests net10.0; only the SDK used to build changes. CI reads the pin from `global.json`. The building page names 10.0.405, and older results files keep the SDK they ran on.

## D-080 Team fixtures: the next match of the club's other teams in the top bar (2026-12-21)

- **Decision:** a fifth user feature, `team-fixtures` (switch `Features.TeamFixtures`, on by default), shows the next match of the club's reserve team and its two youth teams as small tiles just before T7UI's badge in the game's top bar: the team, the date in the game's short format, the opponent, home or away, and the days to go. The first team is left out, as the game's date box already shows its next match. A team shows only once: for a club with no reserve team the game gives the under 21s in the reserve slot too, and that club gets one under 21s tile. B teams are left out, as in FM a B team is its own club, linked to the parent club. T7SEN asked for the feature and approved its design.
- **Why:** T7SEN wants the next match of the club's other teams on screen all the time, without opening each team's fixtures.
- **How it works:**
  - Every value comes from the game's data. T7UI adds its own texts and binds them itself to the game's paths (`human.Club.ReservesTeam`, `HighestLevelYouthTeam` and `SecondHighestLevelYouthTeam`, then the team's label, the next fixture's opponent, venue and date, and the days text), because the game never binds a text T7UI adds under elements it has already bound.
  - The date goes through T7UI's own copy of the date box's date function, with only the path swapped, so it reads as the game writes dates. T7UI changes none of the game's elements.
  - A tile shows only when all its texts hold a value and that value held on the step before. A text still holding one of the game's format placeholders does not count.
  - The tiles take only room the bar has free, and drop from the last. The bar shares its free space between the menu and its right part; the room counts all of it, from the layout's own flex-grow values, less a margin, so it stays the same as tiles show. A tile that does not show is hidden but stays in the layout, so it is still measured.
  - The tile texts use the badge's text class, so they follow the bar's text colour.
  - The feature runs one step a second inside its own fail-safe: its errors and the forced-error test count against team fixtures, and the third switches it off and takes the tiles out.
  - The date function comes from the date box. While the date box's place in the bar is missing, the feature waits and stays not checked yet, with one log line after about a minute. If the place shows up without the date box for 60 steps in all (about a minute), or the date box has another shape, the feature switches off with the reason "date not formatted".
- **Effect:** the badge counts five features, and the patch-day dry run takes `team-fixtures`. The settings page, the health badge page and the README change in the release that carries the feature. Checked in game on 27.2.1+2536568 ([results](results/2026-12-21-team-fixtures-ingame.md)).
- **Partly replaced by D-082 (2026-12-22):** one box with a row per team in place of the tiles, the date with its weekday through the game's text-format function in place of the copied date box function, and a second switch-off for a date that never fills. The data paths, the room, the fail-safe and the date box rules hold.
- **Partly replaced by D-085 (2026-12-23):** a text that is missing no longer hides the row, the venue has a new source, and the date box rules no longer switch the feature off.

## D-081 Other screen sizes and text scaling are no longer tested (2026-12-21)

- **Decision:** in-game checks run at 1920×1080 only. Other resolutions, sizes through NVIDIA DSR, window sizes and FM27's Text Scaling are not tested, for team fixtures or any later change. Decided by T7SEN ("I don't care about other resolutions and scaling", 2026-12-21).
- **Brief said:** correct at 1080p, 1440p and 4K at every FM27 text size, with 1440p and 4K tested through DSR.
- **Why:** decided by T7SEN.
- **Effect:** the P7 display check for 1.0.0-beta.1 (2026-11-29) stays the last run at 1440p, 4K and both text sizes. When the top bar is too short for every team fixtures tile, the last ones are left out. The Core unit tests cover only the arithmetic behind that; reading the bar's layout and leaving a tile out are not checked in game at any other size.

## D-082 Team fixtures: one box with a row per team, and the date with its weekday (2026-12-22)

- **Decision:** team fixtures shows one dark box just before T7UI's badge, styled like the game's date box, with a row per team and four columns lined up: the team's short name ("U21"), the opponent with home or away in brackets ("COV U21s (A)"), the date with its weekday and no year ("Wed Aug 12th"), and the days text ("In 4 days"). It replaces the tiles and the short date of D-080. T7SEN picked the box from four mockups, asked for the short team names ("U18s, and U21s is enough") and approved the design on 2026-12-21.
- **Why:** T7SEN wanted the fixtures to look different and gave no reason. The design's reading is that one box looks like part of the game's bar, where the tiles read as loose text beside the badge. The weekday date is part of the design he approved.
- **What changes from D-080:**
  - The box takes the date box's own classes, background and text colours, read from the date box in the bar. A new look goes on only when two steps in a row read the same. The date box's 1 px border is not copied.
  - Each column is as wide as its widest row. Rows drop from the last when the box does not fit the room, in width or in height. The room is the one D-080 describes.
  - The date no longer goes through a copy of the date box's function. Each row's date goes through the game's text-format function, named by its asset GUID (`aeb3536b8c3b6e64b8690d740a14587c`), with the format `[%date#1-short_day_month]` first and a copy of the date box's date item second, bound to the team's next fixture date. The game's Portal message tiles call the function the same way on 27.2.1. T7UI still reads the date item from the date box and still changes none of the game's elements.
  - Until a row has shown a date, T7UI counts the steps in which a row's other texts fill but its date stays empty or unformatted. Sixty in a row (about a minute) switch the feature off with the reason "the date format [%date#1-short_day_month] gave no date". Every row goes through the same function and format, so once a row has shown a date the count stops, and a row whose date stays empty after that just does not show. The count starts again each time the box comes out of the bar: when the feature is switched off, and when the game takes the bar away with the box, as at the start screen.
  - The copied date item must carry the index "1" that the format's "#1" names, or the date route fails with its own reason. D-080's rules for the date box itself stay, with the reason "date not formatted".
  - The log gets one info line for each team whose texts never bind. With `General.DebugLog` on, it also gets a line each time a row's date text changes.
- **Effect:** checked in game on 27.2.1+2536568 ([results](results/2026-12-22-team-fixtures-block-ingame.md)). The game showed "Wed Aug 12th", while its own preview of the format reads "Wed 6th Aug", so the order of the words comes from the game; what sets it was not checked. The install does not catch a game update that gives the function a new GUID or drops it, because `AssetGUID.IsValid` checks only the GUID's form; the count above is what switches the feature off. The settings page, the health badge page and the README change in the release that carries the feature, as D-080 says.
- **Found since (2026-12-22):** the third row never fits at 1920×1080. The bar gives the box 48 units of height in every logged step, a row takes 17 and the padding 3, so three rows need about 54. The design had counted on 63. At a club whose reserve team is separate from its youth teams, the second youth team is always left out. This comes from the logged sizes and has not been seen in game, because the test save's club has no reserve team. The README, the listing, the beta notes and the settings page say two rows at most.
- **Partly replaced by D-085 (2026-12-23):** the box stays when a text is missing, the venue is the game's full word, three rows fit, and the switch-off for a date that never fills is gone. The box, its columns and the date format hold.

## D-083 1.0.0-beta.3 is for FM27 27.2.1, with no patch-day round (2026-12-22)

- **Decision:** T7UI 1.0.0-beta.3 is built against the interop of FM27 27.2.1+2536568 (Game Pass 0.9.2701.0) on BepInEx be.793, and names that build as the tested one. No patch-day round ran for 27.2.1. Decided by T7SEN: "I have been using the app for days since the game patch came out and everything worked fine ever on my main build. So there is no need to run any tests for patch 27.2.1".
- **Why:** T7SEN has used T7UI on 27.2.1 since the update and saw no problem. The team fixtures rounds also ran on 27.2.1 ([2026-12-21](results/2026-12-21-team-fixtures-ingame.md), [2026-12-22](results/2026-12-22-team-fixtures-block-ingame.md)).
- **What those rounds recorded on 27.2.1:** team fixtures, the badge and panel, loading a save (also through the start screen), the forced error and the dry run. Squad cells and full headers were seen in the log. The two results pages don't mention match tiles, but T7SEN's match screenshots from both rounds show their Condition %, and the self-check report of 2026-12-22 has the feature as OK.
- **What rests on T7SEN's report alone:** jadedness and merged technicals on their screens, and a save written with T7UI on. The self-check report of 2026-12-22 has both features as not checked yet, and the test save was never saved during the rounds. T7SEN's report names no T7UI version and no screens. The live check from the release zip is there to cover all three before the release goes out.
- **Not checked on 27.2.1:** colour overrides and the per-screen switches. The rounds left both at their defaults, and T7SEN's report doesn't name them. They are in the full live check.
- **Effect:** the README, the guide and the issue form name 27.2.1. The listing and the beta notes follow before the release. The lines about the game's own staff numbers keep 27.2.0, the build that brought them (D-076). Whether 1.0.0-beta.3 loads on 27.2.0 is not checked.
- **Seen since (2026-12-22):** jadedness and merged technicals, both on their screens on 27.2.1 (D-084). The live check from the release zip then covered them again, with a save and load, own Condition colours and the `SquadTable` switch ([release](results/2026-12-22-release.md)). The other colour settings and screen switches were not tried on 27.2.1.

## D-084 The health badge picture for 1.0.0-beta.3 comes from the build before the release (2026-12-22)

- **Decision:** `07-health-badge.png` is shot on a development build of 1.0.0-beta.3 (7112016) before the release, and the listing is finished with it. D-071 and D-073 take this picture from the release zip's live check and add it in a commit after the release. The shot was made on T7SEN's PC with the test save.
- **Why:** the listing needs a picture that names 1.0.0-beta.3 and shows five features, and this way it is complete when the release is published. The panel prints the version, the game build and the BepInEx build, and all three are the ones the release uses.
- **Effect:** the panel shows every feature as OK, because each one's screen was opened first ([session](results/2026-12-22-beta3-pictures.md)). It is also the first recorded look at jadedness and merged technicals on 27.2.1, which D-083 left to T7SEN's report. A save written with T7UI on is still not checked on 27.2.1. The live check from the release zip stays as it is, and the picture is shot again if the panel looks different there.
- **Checked since (2026-12-22):** a save written with T7UI on, and loaded again, in the live check from the release zip. The panel looked the same there, so the picture stays ([release](results/2026-12-22-release.md)).
- **The same for 1.0.0-beta.4 (2026-12-23):** the picture comes from a development build with that version, on the same game and BepInEx builds ([pictures](results/2026-12-23-beta4-pictures.md)). It is shot again if the panel looks different with the release zip.

## D-085 Team fixtures: the box stays on screen, and the venue is the game's word (2026-12-23)

- **Decision:** the team fixtures box no longer disappears because a value is missing. T7SEN's rule: "The box should never disappear unless if it's off in the settings or the top bar isn't visible like in a match or something." It ships in 1.0.0-beta.4. T7SEN approved the plan on 2026-12-23.
- **Why:** T7SEN found four faults in the released 1.0.0-beta.3 in his own save. A home match showed (A), the box went away when the game rebuilt its top bar, opponent names were white on a light bar, and the log had no line when no row showed. The proof that followed found a fifth: a team with no match left keeps its last one ([proof](results/2026-12-23-team-fixtures-venue-proof.md)).
- **What a row shows:**
  - The venue is the game's full word in brackets, from the team's `NextMatchLocationString`. The number behind it, `NextMatchLocation` (1 home, 2 away, 3 neutral), can stay on an earlier match for a while. So T7UI shows the word only when that number agrees with the fixture's listed home team and the opponent's own number doesn't rule it out (`VenueRule`).
  - A text that is missing or can't be trusted is a dash, and the row stays. An empty text is bound again.
  - A team with no match left has its name and the game's own "No upcoming fixtures". With no team at all the box has one row of dashes.
- **Room:** three rows fit at 1920×1080, because rows may move up to 28% of a row's height closer together. On a tight bar the rows move closer first, then the date goes, then the days, then rows from the last.
- **When there is no box:** `Features.TeamFixtures` or `General.Enabled` is off, the feature switched itself off (a failed install or the third error), the top bar is not on screen or can't be measured yet, or not even one row fits. The last two write a log line.
- **Dates:** a missing date no longer switches the feature off. D-080's and D-082's switch-off rules for the date box and for a date that never fills are gone. The rows have a dash there, and the log says that the date box is missing, that the date could not be set up, or that no row is full.
- **Health:** OK once a row is complete or says there is no match. After ten seconds without such a row the feature goes back to not checked yet, with a log line that names what is missing. A bar without room for even one row does not change the health. After a patch that takes the fixtures data away altogether, a row can say there is no match and the health stays OK; T7UI can't tell the two apart.
- **Look:** opponent names have the same colour as the team names, so they can be read on a light bar, and the box mirrors with the game in a right to left language.
- **Accepted, the venue:** by the code, a match on neutral ground can say (Home) or (Away) while the number is still on an earlier match and that match's side fits the listed home team. The opponent's number can't tell the two apart, because it can be on another match too. It was not seen in game, and it is in the known issues.
- **Found in the release check, the venue at a match change:** T7UI looks at the texts once a second, and the game changes the opponent in between. Until the next look the row keeps showing the venue, so the last match's word can stand beside the new opponent for up to about a second ([release check](results/2026-12-23-release.md)). The next version should fix it.
- **Accepted, the days:** after a team's last match the game's days text counts from 1 January, and T7UI looks once a second, so a wrong count is on screen for about a second (1.1 and 1.4 s measured). When another match follows, the days can also change a step before the opponent does.
- **Effect:** checked in game on 27.2.1+2536568 on builds before the release ([results](results/2026-12-23-team-fixtures-beta4-ingame.md)). Three rows, the narrow bar and the neutral match (a first team's) were seen on a throwaway build only. In Arabic the bar had room for the team and the opponent only. The empty opponent did not come back during the round, so binding it again was not seen working. A new club after a resignation and a direct move between clubs were not run. The README, the listing, the settings page and the health badge page change with 1.0.0-beta.4.
