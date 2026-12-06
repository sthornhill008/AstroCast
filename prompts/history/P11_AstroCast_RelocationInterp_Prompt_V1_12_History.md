# P11 Revision History and Extracted Records

Current release: 1.12 (2026-12-06). Previous release: 1.11 (2026-11-28).

Source: P11_AstroCast_RelocationInterp_Prompt_V1_11.md (in Prompts.zip). The source remains unchanged.

## Current changes

The 1.8.0 library run, first half. Source: the exports of AstroCast 1.8.0 (branches Terms, AspectPatterns, Vertex and LabelPairs), the 1.7.2 test pack's findings, the prompt review's part 9, and Steve's rulings of 2026-12-06. This version reads the relocation export of AstroCast 1.8.0, whose relocated chart prints a Term column, a `**Vertex:**` line and an `## Aspect Patterns` table, and it settles what the 1.7.2 test pack left open for a reading that asks for the medical correspondences. Line numbers are v1.12's; the replaced v1.11 passages are in the v1.11 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header (HDR).** The title reads v1.12, the documentation line links the V1_12 guide and history, the Version line reads 1.12 and the Date line 2026-12-06.
- **:9, Compatible Export (CE).** AstroCast 1.8.0. The relocated chart's Term column, `**Vertex:**` line and `## Aspect Patterns` table print from AstroCast 1.8.0, and an older export has none of the three. The clause on the Event and Question labels of AstroCast 1.6.1 is kept, and the 1.7.2 export joins the list of earlier exports.
- **:25, Shared operating rules (S, ruling 1a).** One sentence after "do not silently add a scoring tradition.": from AstroCast 1.8.0 every chart in an export ends its House Cusps with a `**Vertex:**` line and follows its Aspects table with an `## Aspect Patterns` table; a pattern is named only as that table lists it, and the Vertex is read only where the prompt gives it a place.
- **:172-176, Protocol 3 (R6, ruling 6a).** Where the export's medical correspondences are brought in, they are copied as printed: the rows the section reads, with no value changed and none added. The export's own disclaimer stays with them verbatim and the basis note follows it, once, as before. v1.11 did not say whether a triggered reading copies the export's tables or may summarise them (the 1.7.2 test pack's re-run of 2026-11-28, finding 4).
- **:403-411, the Health houses list (R6x, ruling 7a).** By default the list reads vitality and energy: the 1st as constitution and vitality, the 6th as daily routines, the Sun's house as vitality, the Moon's house as emotional wellbeing, Mars angular as physical energy and drive, Chiron angular as a wound made visible. Its illness readings (the 6th's acute illness, the 8th's chronic conditions and surgery, the 12th's hidden illness and immunity, Mars angular as risk) and the medical correspondences data stand only for a reading in which the Medical Correspondence Safety Protocol is triggered. Section 5's opening sentence (:493-496) is unchanged and now agrees with the list it names.
- **:579-583, PDF Generation Enforcement (PDF, ruling 8a).** The PDF is the default, and an "Output as Markdown" or "Respond in chat" request replaces it; what no request changes is the rule against a silent substitution.
- **:683, :689, :696-697, :702, Data Cross-Reference Table (P9, the review's part 9, item 18; ruling 2a).** The Essential Dignities row says the Term column is IDENTICAL too. Four rows are new: the Lot of Spirit, printed twice, the natal one by sign in the releasing section and the relocated one in the Arabic Parts / Lots table; the Aspect Patterns, IDENTICAL, being built from the planets alone; the Vertex, DIFFERENT, which moves with the place and prints for the relocated chart only; and the Midpoint Activations, DIFFERENT for the rows that hold the ASC or MC and IDENTICAL for the planets' rows.
- **:780-782, Output File (SAVE, ruling 9a).** When no file can be saved, the whole reading goes in the chat, or as the file the platform lets the assistant offer, with the file name stated; the folder is the operator's to choose.

Added on 2026-12-06, in the library run's second half; the version number did not change: at :23, Context Fit, "Preserve hedges" becomes "Preserve hedges and who made each claim ("his family says")" (the 1.7.2 test pack's finding, carried into every prompt that has the paragraph).

The User Guide 1.5 says the same for its user: the three new parts of the relocated chart, the two Lots of Spirit, and the medical tables copied as printed when a health or medical reading is asked for.

Unchanged, by instruction: every other rule of v1.11.

## Previous changes — 1.11 (2026-11-28)

The 1.7.2 library run. Source: the 1.7.2 library review of 2026-11-27 and Steve's rulings of 2026-11-27 and 2026-11-28. One of the review's findings (Q20). Line numbers are v1.11's; the replaced v1.10 passages are in the v1.10 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header.** The title reads v1.11, the documentation line links the V1_11 guide and history, the Version line reads 1.11 and the Date line 2026-11-28.
- **:9, Compatible Export (Q20).** AstroCast 1.7.2. The header's Event and Question labels began in AstroCast 1.6.1 (v1.10 named 1.6.0 for them); an export of 1.6.0 or earlier reads Birth for every chart, and the chart's kind is then taken from the relocated chart's `**Type:**` line.
- **:441, Title Page.** The same sentence for the subject line's word (Born, Event, Asked).
- **:489-502, Section 5, Health and Vitality (Q20).** The section keeps to vitality and energy unless the Medical Correspondence Safety Protocol is triggered by an operator's request. "Overexertion risk" and "12th house planets = hidden health factors" are gone; the medical correspondences data is read only when the protocol is triggered. Protocol 3 (:153-157) already made the medical layer request-only, yet v1.10 wrote these into every reading.
- **:619, :629, Compliance Gate (Q20).** The protocol's line and §5's content line follow Section 5. The first is not among the lines the review cited: it applied the protocol "if medical data present in export", and the export always holds that block, so the change to Section 5 could not stand without it.

AstroCast 1.7.2 no longer prints a second title or a second footer under `## Relocated Chart`; no sentence of the prompt described either, so nothing changed for it.

The User Guide 1.4 names the Relocation export (it said "the matching chart export") and says the same for its user.

Unchanged, by instruction: every other rule of v1.10, among them the Health houses list of the life-domain framework (:401-407), which a triggered reading still uses.

The test pack corrections of 2026-11-28. Source: the Library172 test pack run of 2026-11-28 and Steve's rulings of 2026-11-28. The version and the file name are unchanged: the release of 2026-11-28 had not been published. The changes:

- **:172-174, Protocol 3; :500-501, Section 5; :619, checklist.** Where the medical correspondences are brought in, the export's own disclaimer stays with them verbatim and the prompt's basis note follows it, once. Protocol 3 named only the basis note, while Section 5 and the checklist kept the export's disclaimer; the three now say the same.

## Previous changes — 1.10 (2026-10-22)

A ruling carried over from the 1.5.0 library work's leftovers to the 1.7.0 library run (Steve, 2026-10-22). The relocation export's header lines read **Birth Location** and **Birth Date/Time** for a Birth chart, **Event Location** and **Event Date/Time** for an event chart, and **Question Location** and **Question Date/Time** for a horary (`src\AstroCast.Core\Formatting\RelocationMarkdownFormatter.cs` :47-57 and :133-136 at 9e227eb), but the prompt's title page line read "Born" for every chart. It now follows the export's word. No other rule changed; this is the whole of the release.

- **:1, :3, :5, :6, header.** The title reads v1.10, the documentation line links the V1_10 guide and history, the Version line reads 1.10 and the Date line 2026-10-22 (Extract 1).
- **:208-210, Instructions for Use.** The header bullet names the chart's location and date/time lines as reading Birth, Event or Question by the chart's type (Extract 2).
- **:439, Title Page / Header.** The subject line reads Born for a Birth chart as before; for an Event chart `**Subject:** {Name} — Event {date/time} at {location}`, for a horary `**Subject:** {Name} — Asked {date/time} at {location}`, after the export's own lines (Extract 3).

The User Guide 1.3 names the change in its opening paragraph.

Unchanged, by instruction: every other rule of v1.9, among them the Relocation Principles, the life-domain sections and their word targets, the Data Cross-Reference Table, and the asteroids and Lilith rules of v1.9.

Shared operating rules 1.0 are embedded where applicable. Historical excerpts below are records, not current instructions; the active prompt supersedes them.

## Previous changes — 1.9 (2026-10-20)

Aligned with AstroCast 1.6.0 as landed (master `fe6e238`): the relocated houses of the asteroids and Lilith, and any angular placement, read as minor colour when the export carries them (run 3 of 4 of the 1.6.0 library work). Its changes, and the earlier releases', are listed in the 1.9 revision history (in Prompts.zip).

## Extract 1 — Header (v1.9 lines 1-9)

Source lines 1-9 of v1.9; lines 1, 3, 5-6 are replaced by v1.10's lines 1, 3, 5-6.

~~~~text
# AstroCast Relocation Chart Interpretation Prompt — v1.9

**Operator documentation:** P11 guide (in Prompts.zip) · Revision history (in Prompts.zip). These are optional references.

**Version:** 1.9
**Date:** 2026-10-20
**Method:** Life-domain relocation framework (Locational astrology / Jim Lewis tradition / Classical dignity integration)
**Target Audience:** General audience with basic astrology knowledge
**Compatible Export:** AstroCast Relocation Markdown Export, AstroCast 1.6.0 (older relocation exports still read; the asteroids and Lilith appear only in exports from AstroCast 1.6.0 made with the Points switch on; earlier exports: AstroCast 1.3.4, 1.4.0 and 1.5.0; v1.0.115+)
~~~~

## Extract 2 — Instructions for Use (v1.9 lines 208-209)

Source lines 208-209 of v1.9, replaced by v1.10's lines 208-210.

~~~~text
- **Header:** Birth location, relocation target, birth date/time,
  UTC moment, Julian Day
~~~~

## Extract 3 — Title Page / Header (v1.9 line 438)

Source line 438 of v1.9, replaced by v1.10's line 439.

~~~~text
- **Native:** {Name} — Born {birth date/time} at {birth location}
~~~~
