# P16 Revision History and Extracted Records

Current release: 3.9 (2026-12-06). Previous release: 3.8 (2026-10-20).

Source: P16_AstroCast_EventChartInterp_Prompt_V3_8.md (in Prompts.zip). The source remains unchanged.

## Current changes

The 1.8.0 library run, second half. Source: the exports of AstroCast 1.8.0 (branches Terms, AspectPatterns, Vertex, DirectionKeys and LabelPairs), the 1.7.2 test pack's findings, the prompt review's part 9 and Q30, and Steve's rulings of 2026-12-06. This version reads the event chart export of AstroCast 1.8.0, whose dignity table gains the Term column and whose chart gains a `**Vertex:**` line and an `## Aspect Patterns` table, and it reads the kind of event from the request and the Notes before the export's Type line, which on a chart made now prints one of four types. Line numbers are v3.9's; the replaced v3.8 passages are in the v3.8 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header.** The title reads v3.9, the documentation line links the V3_9 guide and history, the Version line reads 3.9 and the Date line 2026-12-06.
- **:10, Compatible Export (CE).** AstroCast 1.8.0; the line says what an older export lacks: the chart's Term column, its `**Vertex:**` line and its `## Aspect Patterns` table print from 1.8.0. The clause on the asteroids and Lilith is kept as it was; the list of earlier exports gains "1.6.0 to 1.7.2".
- **:24, Context Fit (CF).** "Preserve hedges" becomes "Preserve hedges and who made each claim ("his family says")": a claim keeps its speaker as well as its doubt (the 1.7.2 test pack's finding, carried into every prompt that has the paragraph).
- **:26, shared operating rules (TN; S, ruling 1a).** A Time Note names its instant in UTC (an export older than AstroCast 1.8.0 says UT). After "do not silently add a scoring tradition.", the sentence shared by the prompts whose export carries a chart: from 1.8.0 every chart ends its House Cusps with a `**Vertex:**` line and follows its Aspects table with an `## Aspect Patterns` table; a pattern is named only as that table lists it, never one found from the aspect list, and the Vertex is read only where the prompt gives it a place. This prompt gives it none, so the event chart's Vertex is left aside.
- **:56, :137-138, :216, :233, :266, other prompts named without a version (VER).** "MundaneAspectInterp v1.4" becomes the Mundane Aspect prompt (P18) in the configuration table and in Protocol 2, and loses its version in the inheritance diagram; "Relocation v1.6" becomes the Relocation prompt (P11); the tag "NEW in v3.2" goes. The versions named were long passed.
- **:80-95, :106-109, the routing decision tree (part 9, ruling 8a).** Step 1 reads the event's kind from the request, the Notes and the Interpretation Context first, and only then from the export's **Type:** line: a chart made in AstroCast now prints one of four types there (Birth, Event, Horary, Electional), and a named kind only on an older saved chart. The list of the named kinds is kept, and so are the routes; "Event Type" in this prompt is the kind read this way. Step 5 defaults to Route C when the kind is still generic after the request and the Notes have been read.
- **:311-312, Layer 1, the chart ruler's dignity (T).** `term +2` stands between triplicity and face/decan: from AstroCast 1.8.0, the planet in its own Egyptian term.
- **:357-361, :535-537, the Event Significator (part 9, ruling 8a).** Layer 4 says that the Chart Context table prints an Event Significator row only for one of the named types, so only on an older saved chart; with no such row the significator is taken from the event as the request names it, by Layer 4's own list, and the reading says so. Section 5, The Event's Core Theme, says the same.
- **:652-656, PDF Generation Enforcement (PDF, ruling 8a of the first half).** The library's PDF wording: the PDF is the default, an "Output as Markdown" or "Respond in chat" request replaces it, and what no request changes is the rule against a silent substitution.
- **:779-782, the glossary's Essential Dignities group (T).** `Term (+2, the Egyptian terms; the Term column names each term lord)` stands between Triplicity and Face/Decan, in place of "the export scores no terms/bounds".
- **:838-840, Output File (SAVE, ruling 9a of the first half).** After the example: an assistant that cannot save a file where it runs gives the whole reading in the chat, or as the file its platform lets it offer, and states the file name; the folder is the operator's to choose.

Added on 2026-12-06, after the second half's report; the version number did not change: at :836, Output File, the example of the file name is an invented event's, `Hartwell_Bookshop_Opening_EventChart_BusinessLaunch_20260611_EventInterpA_Claude.pdf`, where it named a real country's war; the pattern at :834 is as it was (Steve's decision 1a of 2026-12-06).

The User Guide 1.3 says the same for its user: the kind of event is given in the request or the Notes, the Term column is counted, a pattern is named only as the export's table lists it, the Vertex is left aside, and what happens when a file cannot be saved.

Unchanged, by instruction: every other rule of v3.8.

## Previous changes — 3.8 (2026-10-20)

Aligned with AstroCast 1.6.0 as landed (master `fe6e238`): an event chart is a chart export, and with the Points switch on it carries a `## Asteroids and Lilith` section (branches Asteroids and AsteroidsExport). This is run 4 of 4 of the 1.6.0 library work, which it completes (Steve's decision L1: P12, P13, P16 and P17 here; runs 1 to 3 accepted). The decision it rests on: topic 6d's families (Steve, 2026-10-20), P16 and P17 get one line setting the section aside and no shared block. The truth, at fe6e238, under `tests\AstroCast.Tests\Formatting\Golden\Goldens\`: the golden `ChartMarkdownFormatter_ToMarkdown_J2000NYC_MinorPoints.golden.md` (CMG); and CLAUDE.md's *Minor points (asteroids and Lilith)* entry and its exports part (CL); every quoted export value below is on the line cited, and a script checked each against its line. Line numbers are v3.8's; the replaced v3.7 passages follow as extracted records with their v3.7 line numbers. The changes:

- **:1, :3, :5, :6, header.** The title reads v3.8, the documentation line links the V3_8 guide and history, the Version line reads 3.8 and the Date line 2026-10-20 (Extract 1).
- **:10, Compatible Export.** AstroCast 1.6.0, in runs 1 to 3's words: older event chart exports still read, and the asteroids and Lilith appear only in exports from 1.6.0 made with the Points switch on (CL :227-229; CL :354-361); the earlier exports are kept, with 1.3.4, 1.4.0 and 1.5.0 named (Extract 1).
- **:274, Instructions for Use.** P16's family line as Steve wrote it, one paragraph directly after the paragraph that begins "Paste the complete AstroCast event chart export after this": the section `## Asteroids and Lilith` (CMG :49), printed by the chart export with the Points switch on (CL :262-263) and never for a horary chart (CL :231), with Ceres, Pallas, Juno, Vesta and Black Moon Lilith, the mean lunar apogee (CMG :51), set aside, the prompt reading the event's own techniques. Nothing was replaced.

The User Guide 1.2 gains *Producing the export (AstroCast 1.6.0)*: an event chart exported with Points ticked on the Chart panel's Houses section ("Include asteroids and Lilith", `src\AstroCast\MainWindow.xaml` :634 at fe6e238; CL :355-356) carries the section (CMG :49), which this prompt sets aside.

Unchanged, by instruction: every other line of v3.7. No shared block is added.

Shared operating rules 1.0 are embedded where applicable. Historical excerpts below are records, not current instructions; the active prompt supersedes them.

## Previous changes — 3.7 (2026-10-15)

Aligned with the AstroCast 1.3.4 exports; the Compatible Export line names 1.3.4 (R3). O-D3 (R1): every orb prints as truncated degrees and minutes with the prime; a compact `147'` or a decimal belongs to an older export. R2: a header carrying `**Calendar:** dates before 1582-10-15 are on the Julian calendar` means every date is on the calendar in force; nothing to convert. R8: the event significators are the engine's (Sun: Political; Moon: RealEstate, Relocation; Mercury: Contract, TechnologyLaunch, Education; Venus: Wedding, CreativeProject; Mars: Surgery; Jupiter: BusinessLaunch, Travel, LegalFiling, Investment; Saturn: JobStart, Organization; none for Birth, Event, Horary, Electional, Other). Older lines made true: the **Type:** line prints the engine's event types, the military and other named kinds arriving as Event or Other (the routing tree and the Combat/Military trigger); the Markdown has no joy column; the export scores no terms and prints Exalted and Face; the paran angle prints Anti-Culm.; an aspect to the ASC or MC is applying with the angle held still.

Its changes, and the earlier releases', are listed in the 3.7 revision history (in Prompts.zip).

## Extract 1 — Header (v3.7 lines 1-10)

Source lines 1-10 of v3.7; lines 1, 3, 5-6 and 10 are replaced by v3.8's lines 1, 3, 5-6 and 10.

~~~~text
# AstroCast Event Chart Interpretation Prompt (Type A) — v3.7

**Operator documentation:** P16 guide (in Prompts.zip) · Revision history (in Prompts.zip). These are optional references.

**Version:** 3.7
**Date:** 2026-10-15
**Derived From:** AstroCast Event Chart Interpretation Prompt v3.1
**Method:** Eight-layer Standalone Event Chart (Brennan / Lilly / Forrest / Ebertin / Robson / Brady / Classical Electional & Sect)
**Target Audience:** General audience with basic astrology knowledge
**Compatible Export:** AstroCast Event Chart Export, AstroCast 1.3.4 (earlier exports: Phases 1–6 + Fixed Stars + Parans with declination data v1.0.42+, parans v1.0.61+, techniques data v1.0.101+)
~~~~
