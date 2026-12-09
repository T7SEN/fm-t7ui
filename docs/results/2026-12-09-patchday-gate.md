# Patch day 27.2.0, gate runs, 2026-12-09

Built against the interop BepInEx 6.0.0-be.793 generated on FM27 27.2.0+2531741 (180 DLLs). Commands: `dotnet build -c Release -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test -c Release`, `tools/check-boundary.ps1`, then the trace, voice and private scans.

| Run | Build | Format | Tests | Boundary | Scans |
| --- | --- | --- | --- | --- | --- |
| Before the fix, on the regenerated interop | Failed: 7 errors, all on two members (`TranslationID.TranslatedString`, `SIStyleSetter.m_bindingHandler`) | not run | not run | not run | not run |
| 1: the two member fixes, the pending cell removal fix, version 1.0.0-beta.2 | 0 warnings, 0 errors | exit 0 | 1486 of 1486 | holds | 0 hits |
| 2: after the review fix (the removal flag on every branch) | 0 warnings, 0 errors | exit 0 | 1486 of 1486 | holds | 0 hits |
| 3: staff features and presets removed (D-076) | 0 warnings, 0 errors | exit 0 | 1125 of 1125 | holds | trace 1 hit, the beta notes release date placeholder; voice and private 0 |
| 4: after the review of the removal | 0 warnings, 0 errors | exit 0 | 1125 of 1125 | holds | the same |
| 5: after the in-game rounds and the records | 0 warnings, 0 errors | exit 0 | 1125 of 1125 | holds | the same |

The test count falls from 1486 to 1125 because the staff and preset tests left with their code.
