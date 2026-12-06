# P25 Revision History and Extracted Records

Current release: 1.8 (2026-12-06). Previous release: 1.7 (2026-10-15).

Source: P25_AstroCast_DecumbitureInterp_Prompt_V1_7.md (in Prompts.zip). The source remains unchanged.

## Current changes

The 1.8.0 library run, second half. Source: the exports of AstroCast 1.8.0 (branches Terms, AspectPatterns, Vertex, DirectionKeys and LabelPairs), the 1.7.2 test pack's findings, the prompt review's part 9 and Q30, and Steve's rulings of 2026-12-06. This version reads the event chart export of AstroCast 1.8.0 and computes nothing outside it: the house system is the export's own, and a lunar contact is read only from an export that prints it. Line numbers are v1.8's; the replaced v1.7 passages are in the v1.7 prompt (in Prompts.zip, and in the repository's history). The changes:

- **:1, :3, :5, :6, header.** The title reads v1.8, the documentation line links the V1_8 guide and history, the Version line reads 1.8 and the Date line 2026-12-06.
- **:7, Compatible Export (CE).** AstroCast 1.8.0; the line says what an older export lacks: the dignity table's Term column, the `**Vertex:**` line and the `## Aspect Patterns` table print from 1.8.0, and an export of 1.3.4 to 1.7.2 reads the same otherwise.
- **:19, Context Fit (CF).** "Preserve hedges" becomes "Preserve hedges and who made each claim ("his family says")" (the 1.7.2 test pack's finding, carried into every prompt that has the paragraph).
- **:21, shared operating rules (TN; S, ruling 1a).** A Time Note names its instant in UTC (an export older than AstroCast 1.8.0 says UT). After "do not silently add a scoring tradition.", the sentence shared by the prompts whose export carries a chart: a pattern is named only as the chart's `## Aspect Patterns` table lists it, and the Vertex is read only where the prompt gives it a place. This prompt gives it none.
- **:35, Configuration and use (EDU, ruling 10a).** After the sentence that asks for an explicit educational research request: "Without that request, write no reading: say in two sentences what this prompt is for, and ask for the request."
- **:47, under the configuration table (SAVE, ruling 9a of the first half).** An assistant that cannot save a file where it runs gives the whole reading in the chat, or as the file its platform lets it offer, and states the file name; the folder is the operator's to choose.
- **:59, Event identity and house system (part 9, item 9; ruling 11a).** The house system is the export's own, named in its House Cusps heading: the cusps it prints are read, never recalculated or relabelled. For a Regiomontanus chart the operator casts the chart in AstroCast with that system chosen in its Houses list and supplies that export; `HouseSystem = Regiomontanus` with an export in another system is answered by asking for that export. Until now the setting "requested a genuinely recalculated chart", which no assistant can make from an export. The `R` suffix and the two output overrides are kept.
- **:72, Timing and synthesis (ruling 11a).** Nothing is computed outside the export: an actual lunar contact is read only from an export that prints it, the decumbiture's own or a chart export the operator supplies for a later day. With no export for a later day the day is named as nominal, no contact is given for it, and the gap is identified. Until now the layer allowed contacts calculated "with a supported ephemeris".
- **:87, the output structure (ruling 11a).** Section 6 reads "Lunar Timing Milestones — nominal days, and a dated contact only from an export supplied for that day."

The User Guide 1.2 says the same for its user: the education request is needed for a reading at all, a Regiomontanus chart is cast in AstroCast and exported, a later day's contact needs that day's export, and what happens when a file cannot be saved.

Unchanged, by instruction: every other rule of v1.7.

## Previous changes — 1.7 (2026-10-15)

Aligned with the AstroCast 1.3.4 exports; a Compatible Export line names 1.3.4 (R3). O-D3 (R1): every orb prints as truncated degrees and minutes with the prime; a compact `147'` or a decimal belongs to an older export. R2: a header carrying `**Calendar:** dates before 1582-10-15 are on the Julian calendar` means every date is on the calendar in force; nothing to convert.

Shared operating rules 1.0 are embedded where applicable. History and operator evaluation material have been extracted. Historical excerpts below are records, not current instructions; older policies, examples, ratings, and version references may be superseded by the active prompt and current guide.

## Previous changes — 1.6 (2026-10-13)

Aligned with the AstroCast 1.3.3 export. F5 (D17): the Time Note sentences; the event instant is taken from the export's Julian Day, UTC Offset and Time Note.

## Previous changes — 1.5 (2026-09-08)

Retain third-person historical analysis. Reconcile crisis/prognosis/death-severity language with stated limits; do not use event-chart status as a workaround. Separate retrospective case illustration from validation and actual lunar contacts from nominal day offsets.

## Extract 1 — Evaluation Rubric (13 dimensions, 1–5 scale)

Source line 727. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## Evaluation Rubric (13 dimensions, 1–5 scale)

| Dimension | 1 (Poor) | 3 (Adequate) | 5 (Excellent) |
|-----------|----------|--------------|---------------|
| **Significator Completeness** | Major significators missed | Most assessed, some thin | All 7 significators assessed with appropriate depth; significator collapses (L1=L6, L6=L7, L8=L10) named explicitly when present |
| **Illness Identification** | 6th house not assessed | 6th cusp sign noted but not developed | 6th cusp zodiacal anatomy fully applied; L6 condition shapes illness assessment; anaretic-cusp transitions read structurally if present |
| **Moon Prominence** | Moon buried | Moon assessed but not central | Moon is the primary dynamic indicator; phase, speed, and applying aspects drive the prognosis |
| **Critical Days** | Not calculated | Dates listed without analysis | All 4 critical days calculated with transit conditions and severity assessment when transit data is available; absence of transit data reported explicitly without fabrication |
| **Danger Assessment** | Skipped or alarmist | Some indicators noted | Favorable and unfavorable indicators systematically tallied; proportional assessment |
| **Medical Disclaimer** | Missing or minimal | Present once | Prominent on title page AND at end; properly frames the entire interpretation |
| **Classical Framework Fidelity** | Modern astrology applied instead | Mixed classical/modern | Consistent classical method (Culpeper/Saunders/Cornell); traditional rulerships; decumbiture-specific reasoning |
| **Context Integration** | Context ignored | Context mentioned once | Illness context woven throughout; chart testimony cross-referenced with stated condition |
| **Narrative Coherence** | Disconnected observations | Some flow | All layers build toward a unified prognosis |
| **Accessible Language** | Heavy jargon | Mixed | Consistently clear; classical terms explained in context |
| **Honest Proportionality** | Only dire or only positive | Both mentioned superficially | Favorable and unfavorable indicators balanced honestly; severity proportional to chart testimony |
| **Sect Integration** | Sect ignored | Sect mentioned | Out-of-sect malefic identified as primary aggravator; in-sect benefic as primary healer; house placements interpreted; sect-as-significator-modifier surfaced when sect bodies coincide with role-significators |
| **House System Fidelity** | House system not identified or methodologically inappropriate (e.g., Whole-Sign for a chart where intermediate cusps materially shape the L6/L8 reading) | House system identified; default applied without consideration | House system identified explicitly; system selection appropriate to decumbiture tradition (Regiomontanus preferred on historical-fidelity grounds, with Placidus or other systems used as deliberate operator choice); cusp degrees and ruler assignments traced to the system in use |

### Scoring
- **52–65:** Publication quality
- **39–51:** Good draft
- **26–38:** Adequate but thin
- **Below 26:** Needs rework

---
~~~~

## Extract 2 — Version History

Source line 753. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-04-06 | Initial release. Classical decumbiture framework (Culpeper/Saunders/Cornell). Seven significators, critical day theory, six analytical layers. Medical disclaimer mandatory. 12-dimension rubric. |
| 1.1 | 2026-04-22 | Opus 4.7 audit campaign: absorbed library-wide standards (Front-Matter, Topic-Grouped Glossary, Content Discipline, Context Fit Rule, Unified Compliance Gate, per-section word targets); Medical Branch Collision resolution via lightweight Public-Figure caution (Option c). |
| 1.2 | 2026-05-05 | Opus 4.7 audit findings (5 action items closed): House System recommendation (Regiomontanus on historical-fidelity grounds, Placidus retained as overridable default); Significator Collapse subsection added to Layer 1 with worked examples; Ascendant degree convention refined to four stages; absent-transit-data handling for Critical Days; Test-mode override added; Dimension 13 (House System Fidelity) added to evaluation rubric; sect-as-significator-modifier worked example added. Empirical worked case (a 2026-04-28 sore-throat decumbiture, ten-feature validation profile) referenced in companion audit document. No functional astrological methodology changes. |
| 1.3 | 2026-06-10 | Reception Explanation Standard adopted from EnhancedBirthInterp v3.1 item 16: (1) both halves of any mutual reception named in plain terms on first mention; (2) same-sign receptions always explicitly explained with shared-ground framing ("exchange places" reserved for cross-sign domicile-domicile); (3) convention note: extended reception is dignity-placement-based, no aspect required (Lilly's stricter definition acknowledged). Propagated via Claude Code, 2026-06-10. |
| 1.4 | 2026-06-12 | v3.1 library standards adopted from EnhancedBirthInterp v3.1 (items 1-18), per applicability: Unvarnished Mode honesty register; Evidentiary Firewall (incl. mid-conversation context updates with hedge preservation); PDF Design System compact block (full spec in EnhancedBirthInterp Appendix A); generation colophon; Fixed Star Lore Policy; dated timing windows. Propagated via Claude Code, 2026-06-12. |

---
~~~~

## Extract 3 — Change Log

Source line 765. Operational method, output requirements, and essential definitions are retained in the active prompt or explicitly reconciled by its shared/family rules.

~~~~text
## Change Log

### v1.4 (2026-06-12)
- **v3.1 library standards adopted from EnhancedBirthInterp v3.1 (items 1-18), per applicability:** Unvarnished Mode honesty register (front-matter row, override-list entry, Voice and Tone block); Evidentiary Firewall anchored immediately after the Context Fit Rule; PDF Design System compact block and generation colophon (with compliance-gate checkbox) at the end of Output Structure; Fixed Star Lore Policy in Content Discipline; dated timing windows for Critical Day Theory. Propagated via Claude Code, 2026-06-12.
- **No functional astrological methodology changes.** Safety gates (no diagnoses, no treatment recommendations, no death predictions, mandatory disclaimer) unchanged and never lifted by the honesty register.

### v1.3 (2026-06-10)
- **Reception Explanation Standard adopted from EnhancedBirthInterp v3.1 item 16:** (1) both halves of any mutual reception named in plain terms on first mention; (2) same-sign receptions always explicitly explained with shared-ground framing ("exchange places" reserved for cross-sign domicile-domicile); (3) convention note: extended reception is dignity-placement-based, no aspect required (Lilly's stricter definition acknowledged). Inserted in the significator framework under Significator 5 (The 7th House and its Ruler), anchored to the L7-in-mutual-reception-with-L1 bullet. This spec's glossary has no Mutual Reception entry, so no glossary change was required. Propagated via Claude Code, 2026-06-10.
- **No functional astrological methodology changes.**

### v1.2 (2026-05-05)
- **Action Item 1 — Critical-day transit data handling:** Layer 6 and Output Structure Section 6 updated with explicit handling for absent forward-ephemeris data. AI states absence as a methodology limitation, calculates dates from lunar geometry alone, and does not invent transit positions. Engine-side counterpart (AstroCast adding a Critical-Day Transits section to Event-chart exports when EventType=Event and Notes contain "decumbiture") remains a separate engine-side TODO.
- **Action Item 2 — Test-mode output override:** Added `"Test mode — chat output, then PDF if requested"` to Override Protocol. Distinguishes audit-campaign runs from production runs without weakening the production PDF default. Flagged as candidate for library-wide promotion across all AstroCast interpretation prompts.
- **Action Item 3 — Significator Collapse subsection:** Added to Layer 1 (Patient). Names common collapses (L1=L6, L6=L7, L8=L10, L1=L7) and gives the classical reading for each. Worked example: L1=L6 from the empirically-validated sore-throat case under Regiomontanus. Compliance gate updated to verify collapses are named explicitly when present.
- **Action Item 4 — Ascendant degree convention:** Refined from two-tier (early ≤5°, late ≥25°) to four-tier (nascent 0°–5°, early-established 6°–14°, mid-established/advanced 15°–24°, late/chronic 25°–30°). Same convention applied to MC degree where used.
- **Action Item 5 — House System recommendation (headline):** Added "House System and Methodology" subsection to front-matter explaining the historical-fidelity argument for Regiomontanus in decumbiture (Lilly's system; Culpeper was Lilly-adjacent; Placidus's adoption postdates the founding decumbiture authorities). Front-matter table includes new HouseSystem row with Regiomontanus override syntax. Filename convention extended to suffix the date with a system identifier when non-default systems are used (e.g., `20260428R` for Regiomontanus). Default house system unchanged (Placidus retained for AstroCast cross-library consistency); recommendation will be revisited when accumulated cases support a default change. Empirical worked case (2026-04-28 sore-throat decumbiture) supports the recommendation: under Regiomontanus, the 6th cusp shifted from Taurus (Placidus) to anaretic Aries, moving L6 from peregrine Venus to Mars-in-domicile and surfacing an interpretively meaningful L1=L6 collapse not present under Placidus, with the Mars-as-L6 reading materially better matching the empirical course on illness-character and severity dimensions.
- **Sect-as-significator-modifier:** Worked example added to Layer 1 sect discussion. When a sect-relevant body (in-sect benefic, out-of-sect malefic, in-sect malefic, out-of-sect benefic) is also a role-significator (L1, L6, L7, L8, L10), the sect assignment becomes interpretively load-bearing and must be named explicitly.
- **Anaretic degree:** Added to glossary topic group "Classical Severity Indicators." Convention for anaretic house cusps codified ("the matters of that house are about to transition into the energies of the next sign").
- **Evaluation Rubric — Dimension 13 (House System Fidelity):** Added to surface house-system selection as a deliberate audit dimension. Scoring brackets adjusted from /60 to /65 (publication-quality threshold raised proportionally from 48 to 52).
- **Length target framing:** Updated from "standard" to "guideline; clarity over brevity" in front-matter. Compliance gate updated correspondingly. The 2,000-3,500 word range remains a reference, but expansion is explicitly permitted where the chart genuinely warrants it.
- **Companion document reference:** Header updated to reference the companion audit document (`AstroCast_Prompt_Audit_Opus47_Continuity.md`), which holds empirical validation logs and the worked-case study for the v1.2 methodology decisions.
- **No functional astrological methodology changes.** All v1.2 changes are spec refinements, gap closures, methodology framing improvements, and an audit-derived recommendation. The classical decumbiture framework (Culpeper / Saunders / Cornell) is unchanged.

### v1.1 (2026-04-22)
- Absorbed library-wide standards (Opus 4.7 audit campaign):
  - Added AstroCast Front-Matter Configuration block
  - Added Topic-Grouped Glossary with Full / Alphabetical / Skip / **N/A with justification** overrides (replacing the Section 9 colophon reference)
  - Converted "What NOT to Include" into positive Content Discipline with safety-gated prohibitions
  - Added named Context Fit Rule with vacuous-when-only-illness-description clause
  - Unified Mandatory Deliverables + Self-Audit Checklist into a single internal-only Compliance Gate
  - Added per-section word-count targets within the existing 2,000-3,500w global range
- Medical Branch Collision resolution (Opus 4.7 audit, Option c): Decumbiture is ALLOWED for public figures with a lightweight caution section (no psychological profiling, no prognosis beyond classical framework, no biographical extrapolation). Decumbiture reads an event chart (illness onset), not a natal chart; the Public-Figure Natal Protocol's core protection is not implicated. Operator may override this resolution in a future run by editing the Public-Figure Handling section.
- No functional astrological methodology changes; existing decumbiture framework (Culpeper / Saunders / Cornell) preserved.

---

*Paste the AstroCast Event chart Markdown export below this line.*
~~~~
