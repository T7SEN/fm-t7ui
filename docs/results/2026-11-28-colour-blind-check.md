# Colour-blind check of the ColourBlindSafe preset (2026-11-28)

REQ-COL-02, visual system section 6, decision D-057. A computed check; the in-game look is checked separately in docs/results/2026-11-28-p6-ingame.md.

## Method

- Simulation of protanopia, deuteranopia and tritanopia: Machado, Oliveira and Fernandes (2009), severity 1.0, applied in linear sRGB.
- Difference between two colours: CIEDE2000 (dE) between the simulated colours, D65. About 2 is the smallest difference most people see; 10 and above reads as a different colour at a glance.
- What counts: neighbouring bands, because a number sits next to numbers of the next band in a column.
- Contrast: WCAG 2 ratio of each colour against the game's own dark interface colours, read from its style sheets: --colours-ui-deep #0D0E11, --colours-ui-base #16181D, --colours-ui-soft #1E2129, --colours-ui-strong #2E3138, and the data table layers over the base: odd row #FFFFFF0F, hover #FFFFFF1A, selected #AF78FF59.
- Palette, bad to good: #CD6E6B, #E8801D, #FFDE6F, #FAF4E6, #89E9FE, #53B9F7, #4F83FF. Staff attributes use colours 1, 3, 5, 7; Condition 1, 3, 4, 5, 7; Sharpness 1 to 7; Jadedness 7, 5, 4, 3, 1 (higher is more jaded).

## Smallest dE between neighbouring bands

| Scale | Colours | Normal | Protanopia | Deuteranopia | Tritanopia |
| --- | --- | --- | --- | --- | --- |
| Staff attributes | Game (today) | 17.3 | 17.3 | 17.3 | 17.3 |
| Staff attributes | KRoll93Style | 16.5 | 16.4 | 8.5 | 16.4 |
| Staff attributes | ColourBlindSafe | 32.6 | 27.3 | 25.4 | 22.2 |
| Condition | Game (today) | 11.5 | 2.0 | 1.6 | 9.0 |
| Condition | ColourBlindSafe | 20.8 | 18.9 | 20.5 | 12.6 |
| Sharpness | Game (today) | 5.3 | 1.2 | 2.2 | 3.9 |
| Sharpness | ColourBlindSafe | 16.2 | 13.9 | 13.8 | 7.0 |
| Jadedness | Game (today) | 11.5 | 2.0 | 1.6 | 9.0 |
| Jadedness | ColourBlindSafe | 20.8 | 18.9 | 20.5 | 12.6 |

Staff attributes under Game are the game's own staff level colours at four sample values (3, 8, 13, 18); the game uses eight staff bands, so this row is a sample, not the full scale.

## Lowest contrast against the game's interface

| Palette | ui-base | ui-soft | ui-strong | odd row | hover | selected row |
| --- | --- | --- | --- | --- | --- | --- |
| Game (today), Staff attributes | 5.82 | 5.27 | 4.27 | 4.99 | 4.35 | 3.26 |
| KRoll93Style, Staff attributes | 6.83 | 6.19 | 5.01 | 5.85 | 5.11 | 3.82 |
| ColourBlindSafe, Staff attributes | 5.09 | 4.62 | 3.73 | 4.37 | 3.81 | 2.85 |
| Game (today), Condition | 5.53 | 5.01 | 4.05 | 4.74 | 4.14 | 3.09 |
| ColourBlindSafe, Condition | 5.09 | 4.62 | 3.73 | 4.37 | 3.81 | 2.85 |
| Game (today), Sharpness | 5.53 | 5.01 | 4.05 | 4.74 | 4.14 | 3.09 |
| ColourBlindSafe, Sharpness | 5.09 | 4.62 | 3.73 | 4.37 | 3.81 | 2.85 |
| Game (today), Jadedness | 5.53 | 5.01 | 4.05 | 4.74 | 4.14 | 3.09 |
| ColourBlindSafe, Jadedness | 5.09 | 4.62 | 3.73 | 4.37 | 3.81 | 2.85 |

## Result

- The game's own red to green scale is hard to read with the two common red and green deficiencies: neighbouring Condition bands come down to dE 2.0 with protanopia and 1.6 with deuteranopia, and Sharpness to 1.2 and 2.2.
- ColourBlindSafe keeps every pair of neighbouring bands at dE 13.8 or more with protanopia and deuteranopia (Sharpness, the scale with seven bands, is the closest; Condition and Jadedness 18.9 or more; staff attributes 25.4 or more). With tritanopia, which is rare, Sharpness drops to 7.0 between its two warmest bands.
- Contrast: every ColourBlindSafe colour reaches 5.09:1 on the game's base and 4.62:1 on its soft panels, above the 4.5:1 WCAG level for text. On a selected row it drops to 2.85:1, close to the game's own red at 3.09:1 there.
- KRoll93Style is not meant as a colour-blind palette: its green (11 to 15) and orange (16 to 20) staff bands are 8.5 apart with deuteranopia.
- FM27's own Colour Blind Mode is a full-screen filter; it is not combined with this check. The settings text says ColourBlindSafe is meant for players who leave the game's mode off.
