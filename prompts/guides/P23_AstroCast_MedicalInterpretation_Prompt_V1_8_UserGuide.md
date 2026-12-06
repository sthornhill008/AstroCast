# P23 AstroCast_MedicalInterpretation_Prompt_V1_8 — User Guide

Version: 1.3. Date: 2026-12-06.

Use the [complete current prompt](<../Medical/P23_AstroCast_MedicalInterpretation_Prompt_V1_8.md>), followed by the Medical export (Medical panel, **Export Medical Report (Markdown)**) and your request. A plain chart export is not enough: the prompt reads the Medical export's own sections. All operational rules are embedded in that file. Historical excerpts are retained separately; they are not submission instructions. Version 1.8 reads the Medical export of AstroCast 1.8.0. Your request must ask for an educational study in so many words (for example "an educational study of the traditional medical correspondences"): without that request the prompt writes no reading, says in two sentences what it is for, and asks for the request. It counts a planet in its own term (the chart's Term column), names an aspect pattern only as the chart's own `## Aspect Patterns` table lists it, leaves the `**Vertex:**` line aside, and reads an empty cell of the Hard Aspects table as "none printed". An assistant that cannot save a file gives the reading in the chat or as a file it can offer; the revision history lists the changes.

## Submission

Specify the subject, report period where relevant, context, focus, and any output override. For personal research use `Context: unvarnished and honest`. This does not permit external biography or activate medical analysis. An explicit voice instruction overrides the preset. For a blind test, remove names and biography while retaining chart settings and birth-time reliability.

## Family scope

Educational medical-correspondence study only. Retain the public-figure restriction: do not produce a personalized medical reading of an identifiable public figure. Offer a nonmedical chart reading or a genuinely anonymized historical-method example; an event chart is not an exception. Research does not lift this restriction.

## Review

Check technical consistency, subject/voice, synthesis, relevant context, uncertainty, and output separately. Mark unavailable methods N/A. Record prompt version, model when available, input identity, date, resolved settings, and prose word count. Subjective resonance is not factual or scientific validation. Compare defaults, research, explicit voice override, missing data, and format override using the same inputs. Inspect every PDF page for clipping, wrapping, glyphs, stranded headings, and attribution.
