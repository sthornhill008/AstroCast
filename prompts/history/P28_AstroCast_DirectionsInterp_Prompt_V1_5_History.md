# P28 Revision History and Extracted Records

Current release: 1.5 (2026-11-28). Previous release: 1.4 (2026-10-22).

Source: P28_AstroCast_DirectionsInterp_Prompt_V1_4.md (in Prompts.zip). The source remains unchanged.

## Current changes

The 1.7.2 library run. Source: the 1.7.2 library review of 2026-11-27 and Steve's rulings of 2026-11-27 and 2026-11-28. Two of the review's findings (Q26, Q28) and one change of AstroCast 1.7.2 (code finding A5: the marks, footnotes and natures table of the Primary Directions section). Line numbers are v1.5's; the replaced v1.4 passages are in the v1.4 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header.** The title reads v1.5, the documentation line links the V1_5 guide and history, the Version line reads 1.5 and the Date line 2026-11-28.
- **:9, Compatible Export.** AstroCast 1.7.2; the line says what an older export lacks: the `†` and `‡` marks with their footnotes and the `### Natures of the Promissor Stars` table. The 1.6.0 to 1.7.1 exports join the list of earlier exports.
- **:234-241, the Primary Directions table (A5).** The two marks and what each means, and the natures table that follows the footnotes when a printed row's promissor is a fixed star.
- **:258-260, Seven reports, one prompt (Q28).** The sections come in the order the export prints them: secondary progressions, solar arcs, primary directions. v1.4 gave "solar arcs, progressions, primary directions".
- **:403-408, Antiscia and stars (Q26).** A promissor star's nature is the one the export's table gives; none is stated for an export without it.
- **:750-760, the Primary Directions section under an unconfirmed time (A5).** The Range's `—` is explained by its own conditions (it read "on the same two conditions" as Months/min); from 1.7.2 the `—` carries `‡` with a footnote giving the reason; a row marked `†` is read by its year, with no timing taken from either figure.
- **:847, Section 1 (Q28).** With no hit in the period the reading says so and reads the aspects in orb at the report start; no dated hit is pressed out of a period that has none.
- **:858, Section 10 (Q26).** A promissor star's nature comes from the export's table, or reads "not given in the export".

The User Guide 1.5 describes the marks and the natures table for its user.

Unchanged, by instruction: every other rule of v1.4, among them the listing of an angle direction in Sections 6 and 9 with the export's date, marked "approx.".

The test pack corrections of 2026-11-28. Source: the Library172 test pack run of 2026-11-28 and Steve's rulings of 2026-11-28. The version and the file name are unchanged: the release of 2026-11-28 had not been published. The changes:

- **:259-260, Seven reports, one prompt.** The reading's own sections follow the Authoritative Section List; the order named there is the export's.
- **:761-764, a row marked with a dagger.** The reading says in one sentence why it takes no timing from the row, as the export's footnote does.
- **:853, Section 2A.** The row opens with the one basis note of Layer 7 and no longer closes with "the note repeated".

## Previous changes — 1.4 (2026-10-22)

A ruling carried over from the 1.5.0 library work's leftovers to the 1.7.0 library run (Steve, 2026-10-22: "Primary directions count"). The Sensitive-Period Framing protocol's fourth trigger counted hard directions by Saturn, Uranus, Neptune or Pluto to the luminaries or angles without saying whether a primary direction, which the report holds from AstroCast 1.5.0, is one of them; it is. No other rule changed; this is the whole of the release.

- **:1, :3, :5, :6, header.** The title reads v1.4, the documentation line links the V1_4 guide and history, the Version line reads 1.4 and the Date line 2026-10-22 (Extract 1).
- **:548-551, Sensitive-Period Framing Protocol, trigger 4.** After the midpoint exclusion: a primary direction counts as a solar arc or a progression does, a hit in the period with the outer planet on one side and the luminary or angle on the other, direct or converse, whichever is the significator (Extract 2).

The User Guide 1.4 names the change in its opening paragraph.

Unchanged, by instruction: every other rule of v1.3, among them the seven titles and the routing, the primary directions part, Section 5A, the Techniques-Convergence Synthesis Rule (which already counts a primary direction once), and the asteroids and Lilith rules of v1.3.

Shared operating rules 1.0 are embedded where applicable. Historical excerpts below are records, not current instructions; the active prompt supersedes them.

## Previous changes — 1.3 (2026-10-20)

Aligned with AstroCast 1.6.0 as landed (master `fe6e238`): the progressions and solar arcs to the natal asteroids and Lilith read as minor themes when the report carries them, never counted as a convergence, and primary directions never reaching them (run 2 of 4 of the 1.6.0 library work). Its changes, and the earlier releases', are listed in the 1.3 revision history (in Prompts.zip).

## Extract 1 — Header (v1.3 lines 1-9)

Source lines 1-9 of v1.3; lines 1, 3, 5-6 are replaced by v1.4's lines 1, 3, 5-6.

~~~~text
# AstroCast Directions Interpretation Prompt — v1.3

**Operator documentation:** P28 guide (in Prompts.zip) · Revision history (in Prompts.zip). These are optional references.

**Version:** 1.3
**Date:** 2026-10-20
**Method:** Tyl-centred (Tyl / Ebertin / Hand / Greene / Sasportas / Forrest / Galenic Medical)
**Target Audience:** General audience with basic astrology knowledge
**Compatible Export:** AstroCast Solar Arc Report, Secondary Progressions Report, Solar Arc and Progressions Report, Primary Directions Report, Solar Arc and Primary Directions Report, Progressions and Primary Directions Report, or Solar Arc, Progressions and Primary Directions Report, AstroCast 1.6.0 (older directions reports still read; the asteroids and Lilith appear only in exports from AstroCast 1.6.0 made with the Points switch on) — a report of a period, its header carrying a `**Report Period:**` line, whose `**Techniques:**` line names Solar Arcs, Secondary Progressions, Primary Directions, or any of them, and not Transits (earlier exports: AstroCast 1.5.0, the same reports without the asteroids and Lilith; AstroCast 1.4.0, the first three titles). A report whose Techniques line names Transits is read with P03, the Transit Interpretation prompt; the whole-life Primary Directions Report, whose header carries a `**Span:**` line, is read with P29, the Primary Directions prompt. Neither is read with this one.
~~~~

## Extract 2 — Sensitive-Period Framing Protocol (v1.3 lines 547-548)

Source lines 547-548 of v1.3, replaced by v1.4's lines 547-551.

~~~~text
   Count direct contacts only: a hit to a natal midpoint (a picture),
   even one holding a luminary or an angle, does not count.
~~~~
