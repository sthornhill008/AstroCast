# P09 Revision History and Extracted Records

Current release: 1.6 (2026-12-06). Previous release: 1.5 (2026-10-15).

Source: P09_AstroCast_PlanetaryCycleTimelineInterp_Prompt_V1_5.md (in Prompts.zip). The source remains unchanged.

## Current changes

The 1.8.0 library run, first half. Source: the exports of AstroCast 1.8.0 (branches Terms, AspectPatterns, Vertex and LabelPairs), the 1.7.2 test pack's findings, the prompt review's part 9, and Steve's rulings of 2026-12-06. The cycle timeline export is unchanged in AstroCast 1.8.0, so this version is for the review's part 9 (the overrides combine; the Mars cycle is no medical timing tool) and for rulings 8a, 9a and 15a (the PDF as a default, a reading that cannot be saved, an invented chart in the example). Line numbers are v1.6's; the replaced v1.5 passages are in the v1.5 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header.** The title reads v1.6, the documentation line links the V1_6 guide and history, the Version line reads 1.6 and the Date line 2026-12-06.
- **:8, Input (CE).** AstroCast 1.8.0; the line says that nothing this prompt relies on is new in 1.8.0's cycle timeline, so older exports read the same, and names the earlier exports, AstroCast 1.3.4 to 1.7.2. It named 1.3.4 alone.
- **:41-42, Prompt Configuration (part 9).** Overrides combine; where two conflict the later wins, as the shared operating rules say. It said "Overrides do not stack", against the prompt's own Override Protocol and the shared rules' "the latest wins".
- **:366-369, the Mars cycle (part 9).** The Mars cycle is read as a cycle of energy and drive, and a medical frame is given only on the operator's request, as the shared operating rules ask. It was called "THE PRIMARY MEDICAL TIMING TOOL" (v1.5 :365), under a rule that a medical reading needs a request.
- **:431, Output File, the example (ruling 15a).** The example's file name uses the invented chart of Daniel Whitfield in place of a public figure.
- **:433-435, Output File, a file that cannot be saved (ruling 9a).** When no file can be saved, the whole reading is given in the chat, or as the file the platform lets the assistant offer, with the file name stated above it; the folder is the operator's to choose.
- **:507, :532-536, PDF Generation Enforcement (ruling 8a).** The PDF is the default, and an "Output as Markdown" or "Respond in chat" request replaces it; what no request changes is the rule against a silent substitution. The paragraph said "PDF output is mandatory" beside the Markdown override, and the safety-gating list named the PDF itself; its item now reads "No silent change of format (the PDF itself yields to an output request)".

Added on 2026-12-06, in the library run's second half; the version number did not change: at :24, Context Fit, "Preserve hedges" becomes "Preserve hedges and who made each claim ("his family says")" (the 1.7.2 test pack's finding, carried into every prompt that has the paragraph).

The User Guide 1.2 says the same for its user: a cycle timeline of AstroCast 1.8.0 reads as an older one does, the options combine, the Mars cycle is read for energy and drive unless a medical reading is asked for, the PDF gives way to a request for another format, and a reading that cannot be saved is given in the chat with its file name.

Unchanged, by instruction: every other rule of v1.5.

## Previous changes — 1.5 (2026-10-15)

Aligned with the AstroCast 1.3.4 exports; the Input line names 1.3.4 (R3). F (T2-2, T5-3): Mercury's cycle runs about a year, as Venus's does, and a cycle's duration is compared with the mean interval between returns; the Return and Next Return rows count their passes, and a Passes of 0 is an estimated date. R2: a header carrying `**Calendar:** dates before 1582-10-15 are on the Julian calendar` means every date is on the calendar in force; nothing to convert. R1 not applied: the cycle export prints no orb. H (R8): the dated windows name the major period when a node's firdaria period is undivided. Older lines made true: the header names the natal planet's longitude and sign only; the Retrograde Passes table labels its passes 1st, 2 and Final, with no direction; a snapshot holds longitudes and signs only; the export carries no time-lord section.

Shared operating rules 1.0 are embedded where applicable. History and operator evaluation material have been extracted. Historical excerpts below are records, not current instructions; older policies, examples, ratings, and version references may be superseded by the active prompt and current guide.

## Previous changes — 1.4 (2026-10-13)

Aligned with the AstroCast 1.3.3 exports; the Input line names 1.3.3. The Phase Points column is "Passes", not "PassCount". The return-row pass counts and the Mercury and Venus cycle lengths await 1.3.4 (branch F).

## Previous changes — 1.3 (2026-09-08)

Resolve the two inheritance paths; distinguish known past context, current phase, and prospective symbolism. Retain per-planet scaling and phase narrative rather than imposing natal sections.

## Extract 1 — Change Log

Source line 41. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## Change Log

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-04-06 | Initial release. Five-phase narrative arc with planet-specific frameworks. Retrograde triple crossing interpretation. Snapshot integration. Timing technique context. 10-dimension rubric. |
| 1.1 | 2026-04-21 | Nine revisions absorbing library-wide standards plus three spec-specific additions. Seven library standards from twelve preceding specs (EnhancedBirthInterp v2.9 / Eclipse v1.1 / Horary v2.1 / Electional v2.9 / Transit v3.3 / TransitTimeline v2.1 / SynastryInterp v1.7 / CompositeInterp v1.6 / SolarReturnInterp v1.7 / DailyHoroscopeInterp v1.6 / LunarReturnInterp v1.7 / PlanetaryReturnInterp v1.1): (1) Voice Convention promoted to top of preamble with Public-Figure branch, SR inheritance, AND companion-reading inheritance from PlanetaryReturn (new inheritance type — first time the library has two-step inheritance: Cycle Timeline inherits from PlanetaryReturn which inherits from SR). (2) AstroCast Front-Matter block added. (3) Compliance Requirements merged with Output Structure into unified compliance gate. (4) Per-section word targets converted from percentages to explicit per-planet ranges with clarity-over-brevity framing. (5) Glossary revised: topic-grouped (8 groups), self-contained, with Full Glossary / Alphabetical overrides. (6) "Do NOT" style instructions rewritten as positive statements; safety-gating prohibitions preserved (PDF enforcement, no medical diagnoses/prescriptions, no legal/financial predictions, colophon discipline, compliance-checklist-not-in-output). (7) Context Fit Rule — biographical claims must trace to Interpretation Context, operator notes, or natal Notes. Plus three spec-specific additions: (8) Public-Figure Cycle Timeline Protocol with 7 concrete rules and 5 detection triggers (explicit identification, Interpretation Context public-office signals, well-known figure recognition, SR inheritance, companion-reading inheritance from PlanetaryReturn). Harmonizes with SolarReturn v1.7, LunarReturn v1.7, PlanetaryReturn v1.1. (9) Timeline Narrative Discipline with 7 concrete rules — phase dates named as register-markers not event-markers; narrative arc not verdicts; medical/legal/financial boundaries strengthened; consequential-event discipline for public figures; retrograde crossing discipline; current-position honesty; honest naming within the discipline. Always on. (10) Current Position Integration formalized as first-class element — v1.0 mentioned current position in passing; v1.1 makes it structural (past phases in reflective voice, current phase in present-tense, upcoming phases in forward-looking voice). Plus (11) editorial: version header, change log, A/B Test Matrix added (filling a v1.0 gap), rubric dimensions 5 and 7 updated for v1.1. |
| 1.2 | 2026-06-12 | v3.1 library standards adopted from EnhancedBirthInterp v3.1 (items 1-18), per applicability: Unvarnished Mode honesty register; Evidentiary Firewall (incl. mid-conversation context updates with hedge preservation); PDF Design System compact block (full spec in EnhancedBirthInterp Appendix A); generation colophon; Fixed Star Lore Policy; dated timing windows. Propagated via Claude Code, 2026-06-12. |

---
~~~~

## Extract 2 — 9. Evaluation Rubric (10 dimensions, 1–5 scale)

Source line 565. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## 9. Evaluation Rubric (10 dimensions, 1–5 scale)

| Dimension | 1 (Poor) | 3 (Adequate) | 5 (Excellent) |
|-----------|----------|--------------|---------------|
| **Planet Identification** | Wrong planet or generic | Correct but inconsistent | Planet-specific narrative shapes every section |
| **Narrative Arc** | Phases listed without story | Some threading | Five phases form coherent story |
| **Phase Spacing Analysis** | Ignored | Noted but not interpreted | Uneven spacing explicitly analysed |
| **Retrograde Integration** | Triple crossings ignored | Mentioned but not interpreted | Triple crossings explained; single-pass cycles acknowledged |
| **Current Position Integration (v1.1)** | Not noted / passing mention | Mentioned once | Woven throughout; narrative tense appropriate; practical guidance tied to position |
| **Snapshot Integration** | Ignored when present | Some snapshot data | Angular planets and Moon at each phase integrated |
| **Honest Complexity (with Timeline Narrative Discipline)** | Phase dates predicted as events / only positive or only negative | Both acknowledged; occasional predictive drift | Phase dates as register-markers; difficulty framed as register; Discipline observed throughout |
| **Accessible Language** | Heavy jargon | Mixed | Consistently clear |
| **Timing Integration** | Timing data ignored | Some timing noted | Profection, firdaria, ZR woven through |
| **Convergence Quality** | No synthesis | Some grouping | Convergences identified; companion PR noted when paired |

### Scoring Guide
- **40–50:** Publication quality.
- **30–39:** Good draft.
- **20–29:** Adequate but thin.
- **Below 20:** Needs rework.

---
~~~~

## Extract 3 — 10. A/B Test Matrix (NEW in v1.1)

Source line 588. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## 10. A/B Test Matrix (NEW in v1.1)

| Variable | Options | Notes |
|----------|---------|-------|
| Prompt version | v1.1 / v1.0 / future | Track iteration |
| Planet | Saturn / Jupiter / Mars / Venus / Mercury | Cycle length shapes reading |
| Voice convention (v1.1) | 2nd-person / 3rd-person / public-figure | Which voice serves? |
| SR inheritance (v1.1) | With / Without | Does inheritance work cleanly? |
| Companion-reading inheritance (v1.1) | With PR reading / Standalone | Does two-step inheritance work? |
| Current position (v1.1) | Mid-cycle / Prospective / Retrospective | Does tense handling work? |
| Retrograde | Triple crossings present / All single-pass | Triple-crossing interpretation quality |
| Snapshots | With / Without | Snapshot integration value |
| Timing integration | With profection/firdaria/ZR / Without | Relevance improvement |
| Depth setting | Standard / Extended | Length impact |

---
~~~~

## Extract 4 — Historical revision footer

Source line 687. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
*v1.2 (2026-06-12): v3.1 library standards adopted.*
~~~~

## Extract 5 — Historical revision footer

Source line 688. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
*v1.1 (2026-04-21): Library-wide standards absorbed; Public-Figure Cycle Timeline Protocol; Timeline Narrative Discipline; Current Position Integration.*
~~~~
