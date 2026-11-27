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
- **Plan said:** set the number when a row is bound to a person and reset it when the row is rebound (M0 Task 6, coding patterns section 4).
- **Why:** the number is already bound next to the word in the same cell, and the game has cells of the same shape that show a plain number (`AttributesValueCell`, `WhiteTextCell`). Reusing the game's binding means no per-person state in T7UI, so a recycled row cannot keep another person's number, and no per-row work while scrolling. Swapping column ids for the game's `-number` columns was rejected, because the table saves custom views and the interop cannot show those ids are never saved.
- **Effect:** row-recycling correctness rests on the game's rebinding, and the spot-check after scrolling is the evidence. A value in the game's lowest band would show as 0 instead of its word; proof A counts such cells, and P3 must keep the word for that band. P3 plans its features from the in-game results.

## D-017 The forced-error switch applies to patched game methods only (2026-11-26)

- **Decision:** `Dev.ThrowInHook` throws only inside guarded bodies that run from patched game methods (`SafeHook.Run`). T7UI's own tools, diagnostics and restores (settings reload, frame timer, dump key, dumps, proof reports and restores) run in the same fail-safe through `SafeHook.RunTool`, which does not take the test throw. The "disabled" line is logged at Info level, as the coding patterns list it.
- **Plan said:** the switch throws at the start of the guarded body (coding patterns section 3), without separating tools from hooks.
- **Why:** with one switch for everything, turning it on would also stop the reload that turns it off again, add "disabled" lines for tools, and could trip a proof from its own per-frame report before any game method ran, so the test would pass without throwing inside game code.
- **Effect:** the forced-error test gives exactly one "disabled" line per proof that is on, and that line comes from inside a game callback.

## D-018 Three errors in a session switch a feature off (2026-11-26)

- **Decision:** the fail-safe counts each feature's errors per session. The first error logs one line, `T7UI <feature> error: <type>: <message>` (warning). The third switches the feature off for the session, logs `T7UI <feature> disabled: <type>: <message>` (info), shows the reason in the health panel and takes the feature's changes out where it safely can. Errors after that are not counted. Decided by T7SEN.
- **Plan said:** the threshold is decided in P2 (coding patterns section 3). In P1 the first error switched a proof off.
- **Why:** a real break (an error on every row bind) still reaches three errors within milliseconds, while one rare event, such as a row detached during a bind, does not cost the feature for the session.
- **Effect:** the forced-error test now gives two lines per feature: one error line, then one disabled line.

## D-019 A feature counts as working on the badge until it fails (2026-11-26)

- **Decision:** the badge count is the switched-on features that have not failed (OK or not checked yet) over the switched-on features. The badge shows ✓ when none has failed, ⚠ when some have and ✗ when all have. The health panel and the self-check report show each feature's own state, including "not checked yet" for a feature whose screen has not opened. Decided by T7SEN.
- **Rule A11 says:** unverified is never shown as OK.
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
- **Plan said:** a feature module per folder (`Features/StaffNumbers`).
- **Why:** both features change the same two kinds of cell through the same game hooks. Two engines would patch the same methods twice. The list binding comes from the game's templates and is the most reliable name a table carries; the table's element name is shared by unrelated tables (P3 recon).

## D-032 A number only for a whole 1 to 20; any other value keeps the game's word (2026-11-26)

- **Decision:** a staff cell shows a number only when the bound value is a whole number from 1 to 20. For any other value (0 or below, above 20, a fraction, not a number) it shows the game's own word, read from the game's data: the data collection `NonPlayerAttributeDataCollection`, its band for the value, and its translation column `TranslationNonGendered`. If that word cannot be read, the cell goes back to the game's own word binding at the next frame. A missing value leaves the cell as the game shows it. The check runs in a postfix on the game's callback that passes a direct-bound value to its text, the only place the value can be seen; for every text that is not a T7UI cell it does one lookup and returns. A feature shows OK once a real number has shown, not when a cell was first changed.
- **Plan said:** D-016 noted that a value in the lowest band would show as 0 and that P3 must keep the word for it (rule A11).
- **Why:** pointing a cell at the number removes the game's mapping to a word, so the guard puts the word back only where the number would mislead. The callback runs for every direct-bound text in the game, so its cost is measured in game (staff search scroll in P3; the match screen in P5).
- **Effect:** if the callback cannot be found after a game patch, both staff features stay off with that reason, because without it a 0 could show.

## D-033 Live switches without a list of every changed cell (2026-11-26)

- **Decision:** T7UI keeps one saved copy of the game's word binding per cell shape, not one per cell. It tracks the staff tables that are live and drops each one when the game detaches it. When a staff feature is switched off or on, or the fail-safe stops it, one walk sets every cell of that feature's tracked tables (pooled rows included) and, for staff-numbers, the profile-style cells in the live panels. A profile-style cell also takes the current state each time it binds. A removal that starts inside a game method waits for the next frame, so no binding changes inside a game callback.
- **Plan said:** the M0 proofs kept every changed cell until switch-off (bounded at 4,096 and 10,000 cells; flagged for P3).
- **Why:** the per-cell lists held cells of closed screens for the whole session. A table word cell's original binding has only fixed arguments (its column enters through the table), so one saved copy restores any cell of that shape.

## D-034 The staff proofs are removed (2026-11-26)

- **Decision:** `src/T7UI/Dev/Proofs/StaffProfileProof.cs` and `StaffTableProof.cs` and their Dev switches `ProofStaffProfile` and `ProofStaffTable` are removed; the staff features replace them. The jadedness proof stays until P4. Decided by T7SEN.
- **Effect:** an existing cfg keeps the two old lines, which nothing reads. The Core helpers the proofs used stay: `StaffWordColumns`, `StaffAttributeBinding` and `CoachingRatingBands` serve the features; `RowTally` and `CoachingRatingBands.Check` are now used only by their tests and stay until T7SEN decides whether to remove them.

## D-035 Staff levels beyond the brief's list are covered (2026-11-26)

- **Decision:** staff-numbers also covers the staff levels P3 recon found outside the brief's list: Recruitment, Scouting Assignments (a scout's judging ability and potential), Tactics, Set Pieces, Responsibilities, and the new-career manager creation and persona screens (REQ-STAFF-07). Decided by T7SEN ("Include now"). These cells use shapes P1 never tested, so they are optional: T7UI recognises them by the cell's own visual function and its data collection (read through the interop references `SI.VisualScripting` and `Unity.Addressables`), never by a column id alone, because the id `ability` is also used by unrelated tables. If they cannot be recognised after a patch, those places keep the game's words with one warning line and the rest of the feature runs.
- **Effect:** on Scouting Assignments the game's function also sets the text colour class; with the number bound directly that class is not set. In game (2026-11-27) the two values show light text inside the game's coloured badge; the look goes to the design review. The set-piece coach block was not found on the test save. Design review (2026-11-27): kept as it is. The values measured 11.2:1 and 9.0:1 against the badge, and the badge's tint still shows the band. Decided by T7SEN ("Accept, note in D-035").

## D-036 A feature's game patches are installed when it is first switched on (2026-11-26)

- **Decision:** `src/T7UI/Features/FeatureHost.cs` installs the staff cell engine's patches the first time staff-numbers or staff-search is switched on, from T7UI's frame step, not in `Load()`. Patches stay installed after a switch-off; every patch body checks its feature's switch first. A failed install switches both staff features off with its reason.
- **Why:** with every feature switched off from the start nothing in the game is patched, so the frame-time run "without T7UI" is the game's own (performance budgets section 2), and `Load()` stays short.

## D-037 Staff search filter levels show number ranges (2026-11-26)

- **Decision:** in the staff search filter editor (the attribute rules of Edit Search and the Pick Attributes tab), each staff attribute level shows its range from the game's band table instead of its word: 1-3, 4-6, 7-9, 10-11, 12-14, 15-17, 18-19 and 20. The user still chooses in the game's own dropdown; T7UI changes only the text shown and never the filter's selection, choices or stored value. A level's band comes from matching its word, exactly, against the game's own band words read at runtime from its data collection in both translation columns, so the match works in any game language; a word that matches no band, or more than one, keeps the game's word. The ranges are built at runtime from the game's own bands (its data collection's `Quantise` for every value from 1 to 20); the band table copied in Core is only a cross-check that logs one line if the game's bands differ. Bands that do not form unbroken runs keep every level's word. Decided by T7SEN ("Number ranges").
- **Plan said:** REQ-STAFF-05, staff search filters show and accept numbers.
- **Why:** the P3 dump round showed that FM27 offers a staff level only as one of 8 bands in a dropdown, with no number field, and stores the band. Accepting a typed number would mean T7UI choosing a band in the game's filter itself, which the read-only pillar forbids.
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
- **Plan said:** the design review looks at colour on dark and light skins (visual system review checklist).
- **Why:** FM27 27.1.1 has no light mode of its own. The light skins players share replace the game's files and its catalog, the kind of change that broke bundle-patching skins on 27.1.1, and the one checked was made for 27.1.0. Installing one would also run a mod author's installer on the test machine.
- **Effect:** the review checklist drops light skins. REQ-COL-04 is unchanged: numbers still take the game's own classes. The health panel keeps its fixed copies of the game's dark colours. If FM27 adds an official light mode, the panel and the badge are checked against it then.

## D-041 Fixes from the design review (2026-11-27)

- **Decision:** three changes, each chosen by T7SEN from the review's findings.
  1. In the top bar the badge's icon keeps its state colour only where that colour stands out from the bar by at least 3:1 (the WCAG 2 minimum for graphics); otherwise the icon has no colour of its own and takes the bar's text colour from the game's class, like the count beside it. The game paints the bar's club colour with its gradient element (`SIGradient`) in a layer named `Gradients`, which sits behind the bar's rows rather than above the badge, bound to the club's title bar colour. So the colour behind the badge is built from the background colours of the badge's host and its ancestors, nearest first, and, at each ancestor, from that gradient layer when it is among the children drawn before the walk's path; each of the gradient's two end colours is weighed with the layer's opacity, and the layers are added until both ends are solid (`T7UI.Core.Badge.Backdrop`). The state colour is kept only if it reads at 3:1 against both ends. A gradient that cannot be read, a bar not yet coloured, or layers that never add up to a solid colour make the colour unknown, and the icon then takes the bar's text colour. It is read with every host check (twice a second), so a bar coloured after the badge arrived is still seen, and an Info line names the colour read (at most four lines a session). The first version walked the ancestors only; the fresh review found that it would have read the dark panel behind the bar (`--colours-ui-deep`) on every club, so it was changed before any in-game run. The main menu badge keeps the state colours, which all read on the game's button surface (3.9:1 to 11.6:1).
  2. In the top bar the badge goes first in the game's own row of bar buttons (`NonDiageticMenu`, the game's spelling), before Search, without the extra gap class, so it is spaced like the game's own bar buttons. If a patch renames that row, or it is not built yet, the badge goes just before the group as before, with the game's regular gap, and moves into the row at the next host check once the row is there.
  3. Each health panel row draws its icon in the state colour (green OK, red disabled, the soft text colour for not checked yet and off), beside the text, which wraps.
- **Plan said:** D-029: only the icon is coloured, always in its state colour.
- **Why:** measured from the review's screenshots: on the test save's red club bar the red cross reads at 1.8:1 against the bar. Computed with the same icon colours, on a white bar the tick and the warning sign read at 1.6:1 and 1.1:1, and on a yellow bar at 1.2:1, so the icon REQ-HEALTH-07 relies on could vanish. At 1080p the gap from the badge to Search was about 36 px against 23 to 24 px between the bar's other items.
- **Effect:** in the top bar the state shows by the icon's shape and the count on every club colour, and by colour where it reads. The bar's background colour comes from the game at runtime; on 27.1.1 it is not in a style class, so the in-game recheck confirms the read.
