# Spot-check: staff numbers against FMLibreEditor, 2026-11-27

Machine and builds as in the P3 in-game checks of the same day (T7UI 0.0.1, staff-numbers and staff-search on). Test save only. FMLibreEditor 0.5.5, read only, same save and in-game date (13 Jul 2026). Requirement IDs: REQ-STAFF-01, REQ-STAFF-04, REQ-STAFF-06.

## Staff search after scrolling

Recruitment, Staff Recruitment, view Coaching: 19,244 people found, the first 10,000 shown. The list was scrolled more than 500 rows down and back up twice with the mouse wheel, then T7SEN took screenshots at the top, about halfway down and at the end of the 10,000. Five staff at other clubs were chosen from them.

Result: 15 of 15 chosen cells match, and so do all 45 coaching cells of these five rows.

| Page | Staff (club) | Checked cells | T7UI | FMLibreEditor |
| --- | --- | --- | --- | --- |
| Top | Álex Abalde (Celta) | Goalkeeping, Technical, Working with Youngsters | 6, 8, 19 | 6, 8, 19 |
| Top | Jacques Abardonado (Marseille) | Attacking, Defending, Tactical | 12, 13, 11 | 12, 13, 11 |
| Middle | Nello Di Martino (Hertha BSC II) | Goalkeeping, Fitness, Working with Youngsters | 13, 6, 20 | 13, 6, 20 |
| Middle | Facundo Di Nasso (Almagro) | Defending, Possession, Technical | 12, 12, 10 | 12, 12, 10 |
| End | Jorge León (San Lorenzo) | Fitness, Tactical, Working with Youngsters | 10, 6, 19 | 10, 6, 19 |

## Staff profiles

Three of the same people were opened from staff search. Every value on screen was compared with FMLibreEditor (which lists Adaptability under personality).

| Staff (club, tab) | Values compared | Result |
| --- | --- | --- |
| Jacques Abardonado (Marseille, Coaching) | 9 coaching, 5 mental, 5 knowledge | 19 of 19 |
| Facundo Di Nasso (Almagro, Coaching) | 9 coaching, 5 mental, 5 knowledge | 19 of 19 |
| Jorge León (San Lorenzo, Medical) | 2 medical, 5 mental, 5 knowledge | 12 of 12 |

Result: 50 of 50. The preview card that opens on a staff name in staff search showed Abardonado's same 19 numbers.

When staff-numbers was switched off live on another profile, each attribute's word fell in the band of the number it had shown (for example Fitness 14, Good; Negotiating 15, Very Good; Goalkeeping 3, Unsuited).

Screenshots are kept with the project notes, outside the repository.
