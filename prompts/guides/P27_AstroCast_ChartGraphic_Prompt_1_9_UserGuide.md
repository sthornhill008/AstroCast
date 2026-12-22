# P27 AstroCast_ChartGraphic_Prompt_1_9 — User Guide

Version: 1.5. Date: 2026-12-22.

Use the [complete current prompt](<../Chart Wheel/P27_AstroCast_ChartGraphic_Prompt_1_9.md>), followed by the matching chart export and your request. All operational rules are embedded in that file. Historical excerpts are retained separately; they are not submission instructions. Version 1.9 reads the `**Days:**` line that a report of a period carries from AstroCast 1.8.2: asked for the wheel at the report's start, it takes 12:00 UTC of that day. From version 1.8 the prompt has a Standard wheel on request, drawn by the library's own script in place of Kerykeion (see The Standard wheel, below), it draws a Davison chart as the real chart it is, and it answers a request for Markdown or for a reply in the chat by saying that neither can carry a chart and asking which output you want; the revision history lists the changes.

## Producing the export (AstroCast 1.6.0)

On the Chart panel, in the Houses section, tick **Points**, "Include asteroids and Lilith". The box is off at every launch; ticking it recasts the chart on screen without saving it, and Clear Form and Load keep it. Then export the chart's Markdown or JSON (**Save Markdown** under the Chart panel's Actions, or **Export Markdown** or **Export JSON** in the Export & Backup panel's Chart Export group). The Markdown then carries a `## Asteroids and Lilith` section directly after the Out-of-Bounds Planets table, and the JSON a `minorPoints` array after `positions`. For a relocation, return, synastry, composite or transit graphic, tick the box before you calculate on that panel: the other panels take the new chart at their next Calculate, and each chart whose export section carries the five is drawn with them. A horary chart never carries them. With the box unticked, the default, the exports and the graphics are as before.

## The Standard wheel

By default the chart is drawn with Kerykeion. To have it drawn by the library's own script, put the words `Standard wheel` in your request and supply the script, `astrocast_wheel.py` (it is in the library's `tools/` folder and in its zip), attached or pasted, with the prompt and the export. The script must be supplied: an assistant that does not have it asks for it and writes none of its own. It needs only Python, and ReportLab for a PDF; without ReportLab the wheel is an SVG. The script takes every value from the export and calculates nothing, and what you receive is its own page, one for each chart: there is no second page and no single image with this option. For an export that holds several charts (an electional export, for one) the assistant shows you the script's numbered list and asks which chart you want. A synastry export gives the bi-wheel, or one person's own wheel; a return export gives the return chart alone and a transit report the natal chart alone. Before delivery the assistant holds the table the script prints against your export and says in a line that they agree. If Python cannot be run, it gives you the script's name and the one command to run yourself, and says that the wheel was not drawn. The script is software under the MIT licence; the prompts are under CC BY-SA 4.0.

## Submission

Supply the complete current prompt and matching export. Specify any page/theme/output variant. The default is a two-page PDF in black and white. Ask for a "Single image" to get instead one square PNG (1600 × 1600 pixels, sized for forums and social sites) of the full chart with coloured aspect lines, the chart's name above it and a small credit line below; add "no name" to leave the name off. An assistant that cannot run the drawing tools should give you a script to run or say plainly that it cannot draw the chart: a wheel drawn freehand or by an image generator is not a chart, and the prompt forbids both. The interpretive research preset is not applicable. Validate exact chart time, roles, settings and source-to-renderer agreement.

## Family scope

Data/graphic generation only. No interpretive research preset. Preserve exact chart identity and calculation settings.

## Review

Check technical consistency, subject/voice, synthesis, relevant context, uncertainty, and output separately. Mark unavailable methods N/A. Record prompt version, model when available, input identity, date, resolved settings, and prose word count. Subjective resonance is not factual or scientific validation. Compare defaults, research, explicit voice override, missing data, and format override using the same inputs. Inspect every PDF page for clipping, wrapping, glyphs, stranded headings, and attribution.
