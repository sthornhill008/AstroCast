# P26 AstroCast_BasicChart_Prompt_3_6 — User Guide

Version: 1.3. Date: 2026-12-06.

Use the [complete current prompt](<../Natal/P26_AstroCast_BasicChart_Prompt_3_6.md>), followed by the matching chart export and your request. All operational rules are embedded in that file. Historical excerpts are retained separately; they are not submission instructions. Version 3.6 tabulates what a chart export of AstroCast 1.8.0 adds: the Term column of the dignity table, the `**Vertex:**` line under the house cusps, and a new section, Aspect Patterns, that prints the export's own table or its `None.`. On request it draws the wheel with the library's own script in place of Kerykeion (see The Standard wheel, below); the revision history lists the changes.

## Producing the export (AstroCast 1.6.0)

On the Chart panel, in the Houses section, tick **Points**, "Include asteroids and Lilith". The box is off at every launch; ticking it recasts the chart on screen without saving it, and Clear Form and Load keep it. Then export the chart's Markdown or JSON (**Save Markdown** under the Chart panel's Actions, or **Export Markdown** or **Export JSON** in the Export & Backup panel's Chart Export group). The Markdown then carries a `## Asteroids and Lilith` section directly after the Out-of-Bounds Planets table, and the JSON a `minorPoints` array after `positions`; the PDF gains an Asteroids and Lilith section after the planetary positions, and the wheel draws the five. A horary chart never carries them. With the box unticked, the default, the export and the PDF are as before.

## The Standard wheel

By default the wheel is drawn with Kerykeion. To have it drawn by the library's own script, put the words `Standard wheel` in your request and supply the script, `astrocast_wheel.py` (version 1.1 or later; it is in the library's `tools/` folder and in its zip), attached or pasted, with the prompt and the export. The script must be supplied: an assistant that does not have it asks for it and writes none of its own. The script takes every value from the export and calculates nothing; the assistant must be able to run Python with ReportLab, places the script's wheel on the document's first page, and prints the tables after it. Before delivery it holds the table the script gives against your export and says in a line that they agree. If Python cannot be run, it hands back the script's name and its one command and says that the document was not made. The script is software under the MIT licence; the prompts are under CC BY-SA 4.0.

## Submission

Supply the complete current prompt and matching export. Specify any page/theme/output variant. The interpretive research preset is not applicable. Validate exact chart time, roles, settings and source-to-renderer agreement.

## Family scope

Data/graphic generation only. No interpretive research preset. Preserve exact chart identity and calculation settings.

## Review

Check technical consistency, subject/voice, synthesis, relevant context, uncertainty, and output separately. Mark unavailable methods N/A. Record prompt version, model when available, input identity, date, resolved settings, and prose word count. Subjective resonance is not factual or scientific validation. Compare defaults, research, explicit voice override, missing data, and format override using the same inputs. Inspect every PDF page for clipping, wrapping, glyphs, stranded headings, and attribution.
