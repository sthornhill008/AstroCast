#!/usr/bin/env python3
"""astrocast_wheel.py: draw a standard chart wheel from an AstroCast export.

Run it as::

    python -I astrocast_wheel.py EXPORT OUT [--chart N] [--no-name]
    python -I astrocast_wheel.py --glyph-sheet OUT

EXPORT is a chart's JSON export or any Markdown export of AstroCast that prints a chart in full
(a chart, a return, a relocation, a composite, a Davison chart, a transit or directions report,
an electional report, a synastry report).  OUT ends ``.svg`` or ``.pdf``; a PDF needs the
ReportLab package, an SVG needs nothing but Python 3.9 or later.  A synastry export gives a
bi-wheel, person A inside and person B outside, unless ``--chart 1`` or ``--chart 2`` asks for
one person's own wheel.  Any other export that holds several charts needs ``--chart N``.
``--no-name`` leaves the name out of the drawing.  ``--glyph-sheet`` draws the 29 glyphs.

The script calculates nothing.  Every position, cusp and angle is the export's own value, a label
is the export's printed position with its seconds dropped, and an aspect line is drawn only for a
row of the export's own aspect table.  On success it prints the file it wrote and a table of what
it drew, to hold against the export.  Otherwise it prints one line beginning ``STOP: ``, writes
no file and ends with exit code 1.

The same export gives the same SVG, byte for byte, on every system.

Another Python program that draws with ReportLab can put the wheel on a page of its own.
``wheel_of(EXPORT, chart=None, show_name=True)`` reads an export as the command does and returns
the drawing and the lines of the table; where the command would print its STOP line it raises
``Stop``.  ``place(page, drawing, x, y_top, width)`` draws that drawing on a ReportLab canvas with
its top-left corner at ``(x, y_top)``, in points, ``width`` points wide, the height following the
drawing's own proportion (1000 to 1294), and leaves the canvas's state as it found it.
"""

# MIT License
#
# Copyright (c) 2026 Thornhill Computer Software
#
# Permission is hereby granted, free of charge, to any person obtaining a copy
# of this software and associated documentation files (the "Software"), to deal
# in the Software without restriction, including without limitation the rights
# to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
# copies of the Software, and to permit persons to whom the Software is
# furnished to do so, subject to the following conditions:
#
# The above copyright notice and this permission notice shall be included in all
# copies or substantial portions of the Software.
#
# THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
# IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
# FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
# AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
# LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
# OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
# SOFTWARE.
#
# SPDX-License-Identifier: MIT
#
# The licence covers this script; it makes no claim on the wheels the script draws.

import argparse
import io
import json
import math
import os
import re
import sys

__version__ = "1.1"

SCRIPT_NAME = "astrocast_wheel.py"

DEGREE = chr(0xB0)
PRIME = chr(0x2032)
DOUBLE_PRIME = chr(0x2033)
MINUS = chr(0x2212)
EN_DASH = chr(0x2013)
EM_DASH = chr(0x2014)

SIGNS = ("Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo", "Libra", "Scorpio",
         "Sagittarius", "Capricorn", "Aquarius", "Pisces")
BODIES = ("Sun", "Moon", "Mercury", "Venus", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune",
          "Pluto", "True Node", "Chiron")
MINOR_POINTS = ("Ceres", "Pallas", "Juno", "Vesta", "Lilith")

# The aspects that get a line, by the words the exports use for them.
LINE_ASPECTS = {"opp": "opposition", "opposition": "opposition", "sqr": "square",
                "square": "square", "tri": "trine", "trine": "trine", "sxt": "sextile",
                "sextile": "sextile"}

# The glyphs, drawn for this script on a 24 by 24 box: strokes of M, L, C and Z commands, and
# whole circles (centre x, centre y, radius, 1 when filled).  No font holds any of them.
GLYPHS = {
    "Aries": (("M12 22 L12 9 C12 3 4 3 5 9", "M12 9 C12 3 20 3 19 9"), ()),
    "Taurus": (("M4 3 C5 12.3 19 12.3 20 3",), ((12, 15.5, 5.5, 0),)),
    "Gemini": (("M8 5 L8 19", "M16 5 L16 19", "M4 3 C8 6 16 6 20 3", "M4 21 C8 18 16 18 20 21"),
               ()),
    "Cancer": (("M4.5 7.5 C8 2 17 3 20 7", "M19.5 16.5 C16 22 7 21 4 17"),
               ((7, 9, 3, 0), (17, 15, 3, 0))),
    "Leo": (("M9.5 12.5 C7 4 18 2 17 10 C16.5 14 13 19 16 21 C17.5 22 19 21 20 19",),
            ((7, 14, 3, 0),)),
    "Virgo": (("M3 6 C4 4 6 4 6 7 L6 19", "M6 7 C6 4 11 4 11 7 L11 19",
               "M11 7 C11 4 16 4 16 7 L16 17 C16 20 18 22 21 21", "M16 11 C21 8 22 14 14 21"), ()),
    "Libra": (("M3 20 L21 20", "M3 15 L8 15 C5 6 19 6 16 15 L21 15"), ()),
    "Scorpio": (("M3 6 C4 4 6 4 6 7 L6 19", "M6 7 C6 4 11 4 11 7 L11 19",
                 "M11 7 C11 4 16 4 16 7 L16 17 C16 21 19 21 21 17", "M18 17 L21 17 L21.5 20"),
                ()),
    "Sagittarius": (("M4 20 L20 4", "M11 4 L20 4 L20 13", "M6 10 L14 18"), ()),
    "Capricorn": (("M3 4 L7 16 L10 6 C11 3 14 4 14 8 L14 16 C14 19 12 21 10 21",),
                  ((17, 17, 3, 0),)),
    "Aquarius": (("M3 9 L6.5 6 L10 9 L13.5 6 L17 9 L20.5 6",
                  "M3 16 L6.5 13 L10 16 L13.5 13 L17 16 L20.5 13"), ()),
    "Pisces": (("M5 3 C10 8 10 16 5 21", "M19 3 C14 8 14 16 19 21", "M4 12 L20 12"), ()),
    "Sun": ((), ((12, 12, 8, 0), (12, 12, 1.4, 1))),
    "Moon": (("M8 3 C12.97 3 17 7.03 17 12 C17 16.97 12.97 21 8 21 "
              "C14.23 16.62 14.23 7.38 8 3 Z",), ()),
    "Mercury": (("M7.5 3 C7.5 5.49 9.51 7.5 12 7.5 C14.49 7.5 16.5 5.49 16.5 3",
                 "M12 15.5 L12 22", "M9 19 L15 19"), ((12, 11.5, 4, 0),)),
    "Venus": (("M12 13.5 L12 22", "M8 18 L16 18"), ((12, 8.5, 5, 0),)),
    "Mars": (("M13.5 10.5 L20 4", "M14.5 4 L20 4 L20 9.5"), ((10, 14, 5, 0),)),
    "Jupiter": (("M5 7 C5 3 11 3 11 7 C11 11 7 13 5 16 L19 16", "M15 5 L15 21"), ()),
    "Saturn": (("M8 3 L8 14", "M5 6 L11 6",
                "M8 11 C10 8 16 8 16 12 C16 15 13 16 13 19 C13 21 15 22 17 20"), ()),
    "Uranus": (("M6 3 L6 13", "M18 3 L18 13", "M6 8 L18 8", "M12 8 L12 16"),
               ((12, 19, 3, 0),)),
    "Neptune": (("M5 4 C5 14 19 14 19 4", "M12 4 L12 22", "M8 18 L16 18"), ()),
    "Pluto": (("M8 22 L8 3 L13 3 C19 3 19 12 13 12 L8 12", "M8 22 L18 22"), ()),
    "True Node": (("M8 17 C2 3 22 3 16 17",), ((6.5, 19, 2.5, 0), (17.5, 19, 2.5, 0))),
    "Chiron": (("M12 14 L12 2", "M12 8 L18 3", "M12 8 L18 13"), ((12, 18, 4, 0),)),
    "Ceres": (("M7.5 7.5 C7.5 5.01 9.51 3 12 3 C14.49 3 16.5 5.01 16.5 7.5 "
               "C16.5 9.99 14.49 12 12 12 L12 22", "M8 17.5 L16 17.5"), ()),
    "Pallas": (("M12 2 L17 8.5 L12 15 L7 8.5 Z", "M12 15 L12 22", "M8 18.5 L16 18.5"), ()),
    "Juno": (("M12 2 L12 22", "M7.5 6.5 L16.5 6.5", "M8.8 3.3 L15.2 9.7", "M15.2 3.3 L8.8 9.7",
              "M8 17.5 L16 17.5"), ()),
    "Vesta": (("M8.5 3 L12 10 L15.5 3", "M5 12.5 L19 12.5", "M7.5 12.5 L7.5 20.5",
               "M16.5 12.5 L16.5 20.5", "M4 20.5 L20 20.5"), ()),
    "Lilith": (("M14 2.5 C10.96 2.5 8.5 4.96 8.5 8 C8.5 11.04 10.96 13.5 14 13.5 "
                "C10.44 10.7 10.44 5.3 14 2.5 Z", "M12 13.1 L12 22", "M8.5 18 L15.5 18"), ()),
}

# The canvas: a portrait page in the proportions of US Letter, in drawing units.
CANVAS_WIDTH = 1000.0
CANVAS_HEIGHT = 1294.0
CENTRE_X = 500.0
CENTRE_Y = 570.0
PAGE_WIDTH = 612.0
PAGE_HEIGHT = 792.0

# The rings shared by both kinds of wheel.
BAND_OUTER = 390.0
BAND_INNER = 346.0
RIM_GAP = 7.0
RIM_WIDTH = 60.4
RIM_HEIGHT = 15.0
RIM_MINIMUM = 9.5
MARK_WIDTH = 20.0
MARK_HEIGHT = 10.0
MARK_GAP = 4.0

# One ring of stacks: where the tick, the leader and each part of the stack stand and how large
# each part is; then, in degrees, the spacing two stacks are given where there is room, the
# minimum they are ever given, and the clearance a stack keeps from a cusp line.  The mask is
# the white wedge behind a stack: its outer radius, its inner radius without and with an R, and
# its half-width in degrees, less than the clearance, so that it hides a cusp line only under
# a stack that had to be put on one.  The outer ring's lines are the inner chart's four angle
# lines, which cross it as dashed lines, and its clearance is measured from the stack's width
# and not from its centre: the body glyph's box, 20 units square at radius 325, reaches at most
# 14.2 units toward a line through the centre, and 3.4 degrees there are 19.3 units, which
# keeps every part of a stack 5 units clear of such a line whatever its direction.
SINGLE_RING = {"tick": (346.0, 336.0), "leader": 331.0, "glyph": (318.0, 24.0, 1.6),
               "deg": (292.0, 13.0), "sign": (271.0, 14.0, 1.2), "min": (252.0, 12.0),
               "retro": (234.0, 12.0), "mask": (330.0, 243.0, 228.0, 2.25), "spacing": 7.0,
               "minimum": 5.0, "clearance": 2.75}
INNER_RING = {"tick": (244.0, 238.0), "leader": 237.0, "glyph": (226.0, 20.0, 1.4),
              "deg": (204.0, 11.0), "sign": (186.0, 12.0, 1.1), "min": (169.5, 10.5),
              "retro": (154.0, 10.0), "mask": (236.0, 161.5, 149.0, 2.8), "spacing": 7.5,
              "minimum": 6.2, "clearance": 3.3}
OUTER_RING = {"tick": (346.0, 338.0), "leader": 336.0, "glyph": (325.0, 20.0, 1.4),
              "deg": (303.0, 11.0), "sign": (285.0, 12.0, 1.1), "min": (268.5, 10.5),
              "retro": (253.0, 10.0), "mask": (335.0, 260.5, 248.0, 1.8), "spacing": 5.5,
              "minimum": 4.2, "clearance": 3.4}

# The centre of the single wheel and of the bi-wheel: house ring outside, aspect circle inside.
SINGLE_CENTRE = {"house": 224.0, "aspect": 200.0, "number": 11.0}
BIWHEEL_CENTRE = {"house": 146.0, "aspect": 127.0, "number": 9.5, "divide": 244.0}

INK = "#111111"
GREY = "#555555"
LIGHT = "#777777"
LEADER = "#444444"
WHITE = "#ffffff"
RED = "#c0392b"
BLUE = "#2471a3"
RETRO = "#aa0000"
OUTER_INK = "#0a6b5a"
ELEMENT_TINTS = ("#f6c9b8", "#cfe3b4", "#f5eaa6", "#b9d6ee")
ASPECT_COLOURS = {"opposition": RED, "square": RED, "trine": BLUE, "sextile": BLUE}

# Helvetica's advance widths, in thousandths of the size, for the characters of a label.
CHARACTER_WIDTHS = {"0": 556, "1": 556, "2": 556, "3": 556, "4": 556, "5": 556, "6": 556,
                    "7": 556, "8": 556, "9": 556, DEGREE: 400, "'": 191, " ": 278}


class Stop(Exception):
    """A refusal: the message becomes the one ``STOP:`` line and nothing is written."""


def num(value, places=2):
    """Return a number as text with a fixed count of decimals; every drawn number comes here."""
    text = "%.*f" % (places, value)
    if float(text) == 0.0:
        text = text.lstrip("-")
    return text


def text_width(string, size, bold=False):
    """Estimate the width of a line of text in Helvetica at a size."""
    default = 610 if bold else 560
    return sum(CHARACTER_WIDTHS.get(character, default) for character in string) * size / 1000.0


def fitted_size(string, size, bold, room):
    """Return the size, reduced when the estimated width would pass the room there is."""
    width = text_width(string, size, bold)
    if width <= room:
        return size
    return max(7.0, size * room / width)


def separation(first, second):
    """Return the angle between two longitudes, 0 to 180."""
    return abs((first - second + 180.0) % 360.0 - 180.0)


# ---------------------------------------------------------------------------------------------
# Reading the export
# ---------------------------------------------------------------------------------------------

POSITION = re.compile("^(\\d{1,2})" + DEGREE + "(\\d{2})[" + PRIME + "'](\\d{2})["
                      + DOUBLE_PRIME + "\"] ([A-Za-z]+)$")
HEADING = re.compile("^(#{1,6}) (.*?)\\s*$")
LABELLED = re.compile("^\\*\\*(.+?):\\*\\* ?(.*?)\\s*$")
CUSPS_HEADING = re.compile("^## House Cusps \\((.+)\\)\\s*$")
OWNED_HEADING = re.compile("^(Person [AB]|Source Chart [AB]): (.+)$")
INTER_END = re.compile("^([AB]) (.+)$")
SEPARATOR_CELL = re.compile("^:?-+:?$")


def parse_position(text, what):
    """Read a printed position such as 10 22 08 Capricorn into its longitude and its label.

    Returns a dictionary with ``longitude`` (from the degrees, minutes and seconds as printed),
    ``degree``, ``minute`` and ``sign``: the label is the printed position, seconds dropped.
    """
    match = POSITION.match(text.strip())
    if match is None or match.group(4) not in SIGNS:
        raise Stop("%s cannot be read: \"%s\"" % (what, text.strip()))
    degree, minute, second = int(match.group(1)), int(match.group(2)), int(match.group(3))
    if degree > 29 or minute > 59 or second > 59:
        raise Stop("%s cannot be read: \"%s\"" % (what, text.strip()))
    sign = match.group(4)
    longitude = SIGNS.index(sign) * 30.0 + degree + minute / 60.0 + second / 3600.0
    return {"longitude": longitude, "degree": degree, "minute": minute, "sign": sign}


def table_at(lines, start, stop):
    """Return the header cells and the rows of the first table in a span of lines.

    The search ends at the first heading, so a table is only ever taken from its own section.
    Returns ``None`` when the span holds no table before a heading.
    """
    index = start
    while index < stop and not lines[index].startswith("|"):
        if HEADING.match(lines[index]):
            return None
        index += 1
    rows = []
    while index < stop and lines[index].startswith("|"):
        inner = lines[index].strip()
        inner = inner[1:-1] if inner.endswith("|") else inner[1:]
        cells = [cell.strip() for cell in inner.split("|")]
        if not all(SEPARATOR_CELL.match(cell) for cell in cells):
            rows.append(cells)
        index += 1
    if not rows:
        return None
    return rows[0], rows[1:]


def column(header, name, table):
    """Return the index of a column found by its header name, or stop."""
    if name not in header:
        raise Stop("the %s table has no \"%s\" column" % (table, name))
    return header.index(name)


def cell(row, index, table):
    """Return one cell of a row, or stop when the row is shorter than its header."""
    if index >= len(row):
        raise Stop("a row of the %s table cannot be read: %s" % (table, " | ".join(row)))
    return row[index]


def body_rows(table, allowed, table_name, where):
    """Read a positions table into bodies, finding Body, Position and Dir by header name."""
    header, rows = table
    name_at = column(header, "Body", table_name)
    position_at = column(header, "Position", table_name)
    direction_at = column(header, "Dir", table_name)
    bodies = []
    for row in rows:
        name = cell(row, name_at, table_name)
        if name not in allowed or name not in GLYPHS:
            raise Stop("%s: the body \"%s\" has no glyph" % (where, name))
        body = parse_position(cell(row, position_at, table_name),
                              "%s: the position of %s" % (where, name))
        body["name"] = name
        body["retrograde"] = cell(row, direction_at, table_name) == "R"
        bodies.append(body)
    return bodies


def find_line(lines, start, stop, wanted):
    """Return the index of the first line in a span that equals a text, or -1."""
    for index in range(start, stop):
        if lines[index].rstrip() == wanted:
            return index
    return -1


def labelled_value(lines, start, stop, label):
    """Return the value of the first ``**Label:**`` line in a span, or ``None``."""
    for index in range(start, stop):
        match = LABELLED.match(lines[index])
        if match and match.group(1) == label:
            return match.group(2)
    return None


def markdown_chart(lines, start, stop, floor, number, title, report_name):
    """Read the chart whose Planetary Positions heading stands at a line of a Markdown export."""
    where = "chart %d" % number
    table = table_at(lines, start + 1, stop)
    if table is None:
        raise Stop("%s: the Planetary Positions table cannot be read" % where)
    chart = {"bodies": body_rows(table, BODIES, "Planetary Positions", where), "minor": []}
    minor_at = find_line(lines, start, stop, "## Asteroids and Lilith")
    if minor_at >= 0:
        section_end = next((i for i in range(minor_at + 1, stop)
                            if lines[i].startswith("## ")), stop)
        positions_at = find_line(lines, minor_at, section_end, "### Positions")
        table = table_at(lines, positions_at + 1, section_end) if positions_at >= 0 else None
        if table is None:
            raise Stop("%s: the Asteroids and Lilith positions cannot be read" % where)
        chart["minor"] = body_rows(table, MINOR_POINTS, "Asteroids and Lilith", where)
    cusps_at = next((i for i in range(start, stop) if CUSPS_HEADING.match(lines[i])), -1)
    if cusps_at < 0:
        raise Stop("%s has no house cusps" % where)
    chart["system"] = CUSPS_HEADING.match(lines[cusps_at]).group(1)
    table = table_at(lines, cusps_at + 1, stop)
    if table is None:
        raise Stop("%s has no house cusps" % where)
    header, rows = table
    house_at = column(header, "House", "House Cusps")
    cusp_at = column(header, "Cusp", "House Cusps")
    if [cell(row, house_at, "House Cusps") for row in rows] != [str(h) for h in range(1, 13)]:
        raise Stop("%s: the House Cusps table does not hold houses 1 to 12" % where)
    chart["cusps"] = [parse_position(cell(row, cusp_at, "House Cusps"),
                                     "%s: the cusp of house %d" % (where, house + 1))
                      for house, row in enumerate(rows)]
    section_end = next((i for i in range(cusps_at + 1, stop) if HEADING.match(lines[i])), stop)
    for key, label in (("asc", "ASC"), ("mc", "MC")):
        value = labelled_value(lines, cusps_at, section_end, label)
        if value is None:
            raise Stop("%s: the %s line cannot be read" % (where, label))
        chart[key] = parse_position(value, "%s: the %s" % (where, label))
    chart["aspects"] = None
    aspects_at = find_line(lines, cusps_at, stop, "## Aspects")
    if aspects_at >= 0:
        table = table_at(lines, aspects_at + 1, stop)
        if table is not None:
            header, rows = table
            first_at = column(header, "Body 1", "Aspects")
            aspect_at = column(header, "Aspect", "Aspects")
            second_at = column(header, "Body 2", "Aspects")
            chart["aspects"] = [(cell(row, first_at, "Aspects"), cell(row, aspect_at, "Aspects"),
                                 cell(row, second_at, "Aspects")) for row in rows]
    # The header: the labelled lines between the nearest heading above and the chart.
    block_at = next((i for i in range(start - 1, floor - 1, -1) if HEADING.match(lines[i])),
                    floor - 1)
    chart["when"] = labelled_value(lines, block_at + 1, start, "Date/Time")
    chart["place"] = labelled_value(lines, block_at + 1, start, "Location")
    chart["kind"] = labelled_value(lines, block_at + 1, start, "Type")
    chart["julian"] = "Julian" in (labelled_value(lines, block_at + 1, start, "Calendar") or "")
    # The heading the chart stands under: the nearest first- or second-level heading above it.
    heading = None
    for index in range(start - 1, floor - 1, -1):
        match = HEADING.match(lines[index])
        if match and len(match.group(1)) <= 2:
            heading = match
            break
    chart["heading"] = heading.group(2) if heading else (title or "")
    chart["section"] = None
    chart["name"] = report_name or title
    if heading is not None and len(heading.group(1)) == 2:
        owned = OWNED_HEADING.match(heading.group(2))
        if owned:
            chart["section"], chart["name"] = owned.group(1), owned.group(2)
        else:
            chart["section"] = heading.group(2)
    return chart


def read_markdown(text):
    """Read a Markdown export into its charts and, for a synastry, its inter-chart rows."""
    lines = text.splitlines()
    if not any(HEADING.match(line) for line in lines):
        raise Stop("the file is neither a chart JSON export nor a Markdown export of AstroCast")
    starts = [i for i, line in enumerate(lines) if line.rstrip() == "## Planetary Positions"]
    if not starts:
        raise Stop("the export holds no chart (no \"## Planetary Positions\" table)")
    title = next((HEADING.match(line).group(2) for line in lines if line.startswith("# ")),
                 None)
    first_section = next((i for i, line in enumerate(lines) if line.startswith("## ")),
                         len(lines))
    report_name = labelled_value(lines, 0, first_section, "Name")
    export = {"synastry": bool(title) and title.startswith("Synastry:"), "charts": [],
              "inter": None, "lines": lines, "starts": starts, "title": title,
              "report_name": report_name}
    return export


def load_markdown_chart(export, number):
    """Read chart ``number`` (from 1) of a Markdown export."""
    starts, lines = export["starts"], export["lines"]
    start = starts[number - 1]
    stop = starts[number] if number < len(starts) else len(lines)
    floor = starts[number - 2] if number > 1 else 0
    return markdown_chart(lines, start, stop, floor, number, export["title"],
                          export["report_name"])


def markdown_headings(export):
    """Return the heading each chart of a Markdown export stands under, in order."""
    lines, headings = export["lines"], []
    for position, start in enumerate(export["starts"]):
        floor = export["starts"][position - 1] if position else 0
        found = export["title"] or ""
        for index in range(start - 1, floor - 1, -1):
            match = HEADING.match(lines[index])
            if match and len(match.group(1)) <= 2:
                found = match.group(2)
                break
        headings.append(found)
    return headings


def inter_chart_rows(export):
    """Return the rows of a synastry export's Inter-Chart Aspects table, or ``None``."""
    lines = export["lines"]
    at = find_line(lines, 0, len(lines), "## Inter-Chart Aspects")
    if at < 0:
        return None
    table = table_at(lines, at + 1, len(lines))
    if table is None:
        return None
    header, rows = table
    first_at = column(header, "A Body", "Inter-Chart Aspects")
    aspect_at = column(header, "Aspect", "Inter-Chart Aspects")
    second_at = column(header, "B Body", "Inter-Chart Aspects")
    return [(cell(row, first_at, "Inter-Chart Aspects"),
             cell(row, aspect_at, "Inter-Chart Aspects"),
             cell(row, second_at, "Inter-Chart Aspects")) for row in rows]


def json_position(entry, longitude_key, text_key, what):
    """Read one position or cusp of a chart JSON: the number for the geometry, the text for the
    label, and stop when the two disagree by more than 0.0004 degree."""
    longitude, text = entry.get(longitude_key), entry.get(text_key)
    if isinstance(longitude, bool) or not isinstance(longitude, (int, float)) \
            or not isinstance(text, str):
        raise Stop("%s cannot be read" % what)
    position = parse_position(text, what)
    if separation(float(longitude), position["longitude"]) > 0.0004:
        raise Stop("%s: the longitude %s and the printed position \"%s\" disagree"
                   % (what, num(float(longitude), 4), text))
    position["longitude"] = float(longitude) % 360.0
    return position


def json_bodies(entries, allowed, where):
    """Read the positions or the minor points of a chart JSON into bodies."""
    bodies = []
    for entry in entries:
        name = entry.get("body") if isinstance(entry, dict) else None
        if not isinstance(name, str) or name not in allowed or name not in GLYPHS:
            raise Stop("%s: the body \"%s\" has no glyph" % (where, name))
        body = json_position(entry, "longitude", "formattedPosition",
                             "%s: the position of %s" % (where, name))
        body["name"] = name
        body["retrograde"] = entry.get("isRetrograde") is True
        bodies.append(body)
    return bodies


def read_json(data):
    """Read a chart JSON export into its one chart."""
    if not isinstance(data, dict) or not isinstance(data.get("chart"), dict) \
            or not isinstance(data.get("positions"), list) \
            or not isinstance(data.get("houses"), dict):
        raise Stop("the file is neither a chart JSON export nor a Markdown export of AstroCast")
    where = "chart 1"
    record, houses = data["chart"], data["houses"]
    chart = {"bodies": json_bodies(data["positions"], BODIES, where), "minor": []}
    if isinstance(data.get("minorPoints"), list):
        chart["minor"] = json_bodies(data["minorPoints"], MINOR_POINTS, where)
    cusps = houses.get("cusps")
    if not isinstance(cusps, list) or not cusps:
        raise Stop("%s has no house cusps" % where)
    if [c.get("house") if isinstance(c, dict) else None for c in cusps] != list(range(1, 13)):
        raise Stop("%s: the cusps are not those of houses 1 to 12" % where)
    chart["cusps"] = [json_position(c, "longitude", "formatted",
                                    "%s: the cusp of house %d" % (where, house + 1))
                      for house, c in enumerate(cusps)]
    chart["system"] = str(houses.get("system", ""))
    angles = houses.get("angles") if isinstance(houses.get("angles"), dict) else {}
    for key, name, label in (("asc", "ascendant", "ASC"), ("mc", "midheaven", "MC")):
        value = angles.get(name)
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            raise Stop("%s: the %s cannot be read" % (where, label))
        chart[key] = {"longitude": float(value) % 360.0}
    chart["aspects"] = None
    if isinstance(data.get("aspects"), list):
        chart["aspects"] = [(str(a.get("body1")), str(a.get("aspect")), str(a.get("body2")))
                            for a in data["aspects"] if isinstance(a, dict)]
    chart["name"] = record.get("name") if isinstance(record.get("name"), str) else None
    chart["section"] = None
    chart["heading"] = chart["name"] or ""
    moment = record.get("dateTime")
    zone = record.get("resolvedOffsetLabel") or record.get("timeZone")
    chart["when"] = None
    if isinstance(moment, str):
        chart["when"] = moment[:19].replace("T", " ")
        if isinstance(zone, str) and zone:
            chart["when"] += " " + zone
    chart["place"] = None
    location = record.get("location")
    if isinstance(location, dict) and isinstance(location.get("name"), str):
        chart["place"] = location["name"]
        latitude, longitude = location.get("latitude"), location.get("longitude")
        if isinstance(latitude, (int, float)) and isinstance(longitude, (int, float)):
            chart["place"] += " (%s, %s)" % (num(latitude, 4), num(longitude, 4))
    chart["kind"] = record.get("eventType") if isinstance(record.get("eventType"), str) else None
    chart["julian"] = record.get("calendar") == "Julian"
    return chart


def read_export(path):
    """Read the export file: returns ``("json", chart)`` or ``("markdown", export)``."""
    try:
        with open(path, "rb") as handle:
            raw = handle.read()
    except OSError:
        raise Stop("the export cannot be read: " + path)
    try:
        text = raw.decode("utf-8-sig")
    except UnicodeDecodeError:
        raise Stop("the file is neither a chart JSON export nor a Markdown export of AstroCast")
    if text.lstrip().startswith("{"):
        try:
            data = json.loads(text)
        except ValueError:
            raise Stop("the file is neither a chart JSON export nor a Markdown export of "
                       "AstroCast")
        return "json", read_json(data)
    return "markdown", read_markdown(text)


def chart_lines(chart):
    """Return the lines a single wheel draws: the chart's own aspect rows that are an
    opposition, square, trine or sextile between two of its twelve bodies."""
    present = set(body["name"] for body in chart["bodies"])
    lines = []
    for first, aspect, second in chart["aspects"] or ():
        kind = LINE_ASPECTS.get(aspect.lower())
        if kind and first in BODIES and second in BODIES and first in present \
                and second in present:
            lines.append((first, kind, second))
    return lines


def inter_lines(rows, inner, outer):
    """Return the lines a bi-wheel draws: the inter-chart rows that are an opposition, square,
    trine or sextile between a body of one chart and a body of the other."""
    present = {"A": set(body["name"] for body in inner["bodies"]),
               "B": set(body["name"] for body in outer["bodies"])}
    lines = []
    for first, aspect, second in rows or ():
        kind = LINE_ASPECTS.get(aspect.lower())
        one, two = INTER_END.match(first), INTER_END.match(second)
        if not kind or not one or not two or one.group(1) == two.group(1):
            continue
        if all(end.group(2) in BODIES and end.group(2) in present[end.group(1)]
               for end in (one, two)):
            lines.append((one.group(1), one.group(2), kind, two.group(1), two.group(2)))
    return lines


# ---------------------------------------------------------------------------------------------
# Spreading the stacks
# ---------------------------------------------------------------------------------------------

def spread(longitudes, spacing):
    """Return the longitude each label is shown at, in the order given, on the whole circle.

    A label stands at its true longitude unless a neighbour is nearer than ``spacing`` degrees;
    such neighbours form a group that is laid out evenly, ``spacing`` apart, about the mean of
    their true places.  The answer depends on the values alone, never on their order.
    """
    count = len(longitudes)
    if count == 0:
        return []
    spacing = min(spacing, 360.0 / count)
    order = sorted(range(count), key=lambda i: (longitudes[i] % 360.0, i))
    values = [longitudes[i] % 360.0 for i in order]
    widest, cut = -1.0, 0
    for k in range(count):
        gap = (values[(k + 1) % count] - values[k]) % 360.0 if count > 1 else 360.0
        if gap > widest:
            widest, cut = gap, k
    first = (cut + 1) % count
    sequence, members = [], []
    for k in range(count):
        j = (first + k) % count
        value = values[j]
        if sequence and value < sequence[0]:
            value += 360.0
        sequence.append(value)
        members.append(order[j])

    def bounds(group):
        """Return where the first and the last label of a group stand."""
        centre = sum(sequence[k] for k in group) / len(group)
        half = (len(group) - 1) * spacing / 2.0
        return centre - half, centre + half

    groups = [[k] for k in range(count)]
    changed = True
    while changed:
        changed = False
        merged = [groups[0]]
        for group in groups[1:]:
            if bounds(group)[0] - bounds(merged[-1])[1] < spacing - 1e-9:
                merged[-1] = merged[-1] + group
                changed = True
            else:
                merged.append(group)
        groups = merged
        if len(groups) > 1 \
                and bounds(groups[0])[0] + 360.0 - bounds(groups[-1])[1] < spacing - 1e-9:
            last = groups.pop()
            for k in last:
                sequence[k] -= 360.0
            groups[0] = last + groups[0]
            changed = True
    shown = [0.0] * count
    for group in groups:
        if len(group) == 1:
            shown[members[group[0]]] = sequence[group[0]] % 360.0
            continue
        low = bounds(group)[0]
        for position, k in enumerate(group):
            shown[members[k]] = (low + position * spacing) % 360.0
    return shown


def spread_between(offsets, width, spacing, minimum, clearance):
    """Lay out the stacks of one sector, the span between two neighbouring cusp lines.

    ``offsets`` are the stacks' true places measured from the sector's first line, ascending;
    the answer is where each is shown, measured the same way.  The stacks keep ``clearance``
    degrees from both lines.  Where there is room they stand ``spacing`` apart at least, each
    group of near neighbours evenly about the mean of its true places; in a fuller sector they
    share the room evenly; and when not even ``minimum`` apart will fit, they stand ``minimum``
    apart about the sector's middle and pass its lines.
    """
    count = len(offsets)
    low, high = clearance, width - clearance
    room = high - low
    if room < (count - 1) * minimum or room < 0.0:
        start = width / 2.0 - (count - 1) * minimum / 2.0
        return [start + position * minimum for position in range(count)]
    if room < (count - 1) * spacing:
        step = room / (count - 1)
        return [low + position * step for position in range(count)]
    # Room for the full spacing: the nearest places to the true ones that are spacing apart.
    blocks = []
    for position, offset in enumerate(offsets):
        blocks.append([offset - position * spacing, 1])
        while len(blocks) > 1 and blocks[-2][0] / blocks[-2][1] > blocks[-1][0] / blocks[-1][1]:
            total, size = blocks.pop()
            blocks[-1][0] += total
            blocks[-1][1] += size
    placed = []
    for total, size in blocks:
        level = min(max(total / size, low), high - (count - 1) * spacing)
        for _ in range(size):
            placed.append(level + len(placed) * spacing)
    return placed


def arrange(longitudes, ring, obstacles):
    """Return the longitude each stack of a ring is shown at, in the order given.

    The cusp lines the ring crosses (``obstacles``) divide it into sectors, and each sector's
    stacks are laid out inside it by ``spread_between``, so a stack stands on its own side of
    every line and clear of it.  A last pass over the whole circle holds any two stacks the
    ring's ``minimum`` apart, which only matters where a sector was too full for its stacks.
    """
    count = len(longitudes)
    borders = sorted(set(obstacle % 360.0 for obstacle in obstacles))
    if not borders:
        return spread(longitudes, ring["spacing"])
    shown = [longitude % 360.0 for longitude in longitudes]
    for index, border in enumerate(borders):
        width = (borders[(index + 1) % len(borders)] - border) % 360.0
        if len(borders) == 1:
            width = 360.0
        inside = [i for i in range(count) if (longitudes[i] - border) % 360.0 < width]
        if not inside:
            continue
        inside.sort(key=lambda i: ((longitudes[i] - border) % 360.0, i))
        placed = spread_between([(longitudes[i] - border) % 360.0 for i in inside], width,
                                ring["spacing"], ring["minimum"], ring["clearance"])
        for i, offset in zip(inside, placed):
            shown[i] = (border + offset) % 360.0
    return spread(shown, ring["minimum"])


# ---------------------------------------------------------------------------------------------
# The drawing: a list of shapes that the SVG and the PDF are both written from
# ---------------------------------------------------------------------------------------------

class Drawing:
    """A list of shapes in drawing units, y downward: lines, circles, paths, texts, groups."""

    def __init__(self, width, height):
        """Start an empty drawing of a size."""
        self.width = width
        self.height = height
        self.shapes = []

    def open(self, attrs):
        """Open a group that carries attributes (the PDF ignores groups)."""
        self.shapes.append(("open", attrs))

    def close(self):
        """Close the group opened last."""
        self.shapes.append(("close",))

    def line(self, x1, y1, x2, y2, stroke, width, attrs=None, dash=None):
        """Add a straight line."""
        self.shapes.append(("line", x1, y1, x2, y2, stroke, width, dash, attrs or {}))

    def circle(self, x, y, radius, stroke=None, width=0.0, fill=None, attrs=None):
        """Add a whole circle, stroked, filled or both."""
        self.shapes.append(("circle", x, y, radius, stroke, width, fill, attrs or {}))

    def path(self, commands, stroke=None, width=0.0, fill=None, attrs=None):
        """Add a path of M, L, C and Z commands."""
        self.shapes.append(("path", commands, stroke, width, fill, attrs or {}))

    def text(self, x, y, string, size, anchor="middle", bold=False, fill=INK, attrs=None):
        """Add a line of text whose baseline starts, centres or ends at a point."""
        self.shapes.append(("text", x, y, string, size, anchor, bold, fill, attrs or {}))

    def label(self, x, y, string, size, anchor="middle", bold=False, fill=INK, attrs=None):
        """Add a line of text centred on a point in height as well."""
        self.text(x, y + 0.36 * size, string, size, anchor, bold, fill, attrs)

    def glyph(self, name, x, y, size, colour, width):
        """Add a glyph of the table, centred on a point at a size."""
        strokes, circles = GLYPHS[name]
        scale = size / 24.0
        self.open({"class": "glyph", "data-glyph": name})
        commands = []
        for stroke in strokes:
            for command in glyph_commands(stroke):
                moved = [command[0]]
                for index in range(1, len(command), 2):
                    moved.append(x + (command[index] - 12.0) * scale)
                    moved.append(y + (command[index + 1] - 12.0) * scale)
                commands.append(tuple(moved))
        if commands:
            self.path(commands, stroke=colour, width=width)
        for cx, cy, radius, filled in circles:
            self.circle(x + (cx - 12.0) * scale, y + (cy - 12.0) * scale, radius * scale,
                        stroke=None if filled else colour, width=0.0 if filled else width,
                        fill=colour if filled else None)
        self.close()


def glyph_commands(stroke):
    """Turn one stroke of the glyph table into commands: a letter and its numbers."""
    commands = []
    for letter, numbers in re.findall("([A-Za-z])([^A-Za-z]*)", stroke):
        commands.append((letter,) + tuple(float(value) for value in numbers.split()))
    return commands


def xml_text(value):
    """Escape a text for an SVG element or attribute."""
    return (value.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
            .replace("\"", "&quot;"))


def svg_attributes(attrs):
    """Write a shape's own attributes, in the order they were given."""
    return "".join(" %s=\"%s\"" % (key, xml_text(value)) for key, value in attrs.items())


def svg_paint(stroke, width, fill, dash=None):
    """Write the stroke and fill of a shape."""
    text = ""
    if fill:
        text += " fill=\"%s\"" % fill
    if stroke:
        text += " stroke=\"%s\" stroke-width=\"%s\"" % (stroke, num(width))
    if dash:
        text += " stroke-dasharray=\"%s\"" % " ".join(num(part) for part in dash)
    return text


def to_svg(drawing):
    """Write a drawing as SVG: the same bytes for the same shapes, LF line ends."""
    out = ["<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 %s %s\" width=\"%s\" "
           "height=\"%s\">" % (num(drawing.width, 0), num(drawing.height, 0),
                               num(drawing.width, 0), num(drawing.height, 0)),
           "<g fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\" "
           "font-family=\"Helvetica, Arial, sans-serif\">"]
    for shape in drawing.shapes:
        kind = shape[0]
        if kind == "open":
            out.append("<g%s>" % svg_attributes(shape[1]))
        elif kind == "close":
            out.append("</g>")
        elif kind == "line":
            _, x1, y1, x2, y2, stroke, width, dash, attrs = shape
            out.append("<line%s x1=\"%s\" y1=\"%s\" x2=\"%s\" y2=\"%s\"%s/>"
                       % (svg_attributes(attrs), num(x1), num(y1), num(x2), num(y2),
                          svg_paint(stroke, width, None, dash)))
        elif kind == "circle":
            _, x, y, radius, stroke, width, fill, attrs = shape
            out.append("<circle%s cx=\"%s\" cy=\"%s\" r=\"%s\"%s/>"
                       % (svg_attributes(attrs), num(x), num(y), num(radius),
                          svg_paint(stroke, width, fill)))
        elif kind == "path":
            _, commands, stroke, width, fill, attrs = shape
            data = " ".join(command[0] + " ".join(num(value) for value in command[1:])
                            for command in commands)
            out.append("<path%s d=\"%s\"%s/>"
                       % (svg_attributes(attrs), data, svg_paint(stroke, width, fill)))
        else:
            _, x, y, string, size, anchor, bold, fill, attrs = shape
            out.append("<text%s x=\"%s\" y=\"%s\" font-size=\"%s\" text-anchor=\"%s\"%s "
                       "fill=\"%s\">%s</text>"
                       % (svg_attributes(attrs), num(x), num(y), num(size), anchor,
                          " font-weight=\"bold\"" if bold else "", fill, xml_text(string)))
    out.append("</g>")
    out.append("</svg>")
    return ("\n".join(out) + "\n").encode("utf-8")


def pdf_text(string):
    """Return a text as Helvetica can show it: plain marks for the signs it does not hold."""
    replaced = (string.replace(MINUS, "-").replace(PRIME, "'").replace(DOUBLE_PRIME, "\"")
                .replace(EN_DASH, "-").replace(EM_DASH, "-"))
    return "".join(character if ord(character) < 256 else "?" for character in replaced)


def place(page, drawing, x, y_top, width):
    """Draw a drawing on a ReportLab canvas with its top-left corner at (x, y_top), in points,
    ``width`` points wide; the height follows the drawing's own proportion.  The canvas's state
    is left as it was found."""
    scale = width / drawing.width

    def colour(value):
        """Split a #rrggbb colour into its three parts, 0 to 1."""
        return tuple(int(value[index:index + 2], 16) / 255.0 for index in (1, 3, 5))

    def across(value):
        """Turn a distance from the drawing's left edge into the page's measure."""
        return x + value * scale

    def down(value):
        """Turn a height measured downward into the page's upward measure."""
        return y_top - value * scale

    page.saveState()
    page.setLineCap(1)
    page.setLineJoin(1)
    for shape in drawing.shapes:
        kind = shape[0]
        if kind in ("open", "close"):
            continue
        if kind == "line":
            _, x1, y1, x2, y2, stroke, thick, dash, _ = shape
            page.setStrokeColorRGB(*colour(stroke))
            page.setLineWidth(thick * scale)
            if dash:
                page.setDash([part * scale for part in dash])
            page.line(across(x1), down(y1), across(x2), down(y2))
            if dash:
                page.setDash()
        elif kind == "circle":
            _, cx, cy, radius, stroke, thick, fill, _ = shape
            if stroke:
                page.setStrokeColorRGB(*colour(stroke))
                page.setLineWidth(thick * scale)
            if fill:
                page.setFillColorRGB(*colour(fill))
            page.circle(across(cx), down(cy), radius * scale, stroke=1 if stroke else 0,
                        fill=1 if fill else 0)
        elif kind == "path":
            _, commands, stroke, thick, fill, _ = shape
            if stroke:
                page.setStrokeColorRGB(*colour(stroke))
                page.setLineWidth(thick * scale)
            if fill:
                page.setFillColorRGB(*colour(fill))
            outline = page.beginPath()
            for command in commands:
                if command[0] == "M":
                    outline.moveTo(across(command[1]), down(command[2]))
                elif command[0] == "L":
                    outline.lineTo(across(command[1]), down(command[2]))
                elif command[0] == "C":
                    outline.curveTo(across(command[1]), down(command[2]), across(command[3]),
                                    down(command[4]), across(command[5]), down(command[6]))
                else:
                    outline.close()
            page.drawPath(outline, stroke=1 if stroke else 0, fill=1 if fill else 0)
        else:
            _, tx, ty, string, size, anchor, bold, fill, _ = shape
            page.setFillColorRGB(*colour(fill))
            page.setFont("Helvetica-Bold" if bold else "Helvetica", size * scale)
            if anchor == "start":
                page.drawString(across(tx), down(ty), pdf_text(string))
            elif anchor == "end":
                page.drawRightString(across(tx), down(ty), pdf_text(string))
            else:
                page.drawCentredString(across(tx), down(ty), pdf_text(string))
    page.restoreState()


def to_pdf(drawing):
    """Write a drawing as one US Letter page through ReportLab, from the same shapes."""
    try:
        from reportlab.pdfgen import canvas as reportlab_canvas
    except ImportError:
        raise Stop("a PDF needs the ReportLab package, which is not installed here; "
                   "give an OUT ending .svg")
    buffer = io.BytesIO()
    page = reportlab_canvas.Canvas(buffer, pagesize=(PAGE_WIDTH, PAGE_HEIGHT), invariant=1)
    page.setTitle("Chart wheel")
    page.setCreator("%s %s" % (SCRIPT_NAME, __version__))
    place(page, drawing, 0.0, PAGE_HEIGHT, PAGE_WIDTH)
    page.showPage()
    page.save()
    return buffer.getvalue()


# ---------------------------------------------------------------------------------------------
# The wheel
# ---------------------------------------------------------------------------------------------

class Wheel:
    """The wheel's geometry: the Ascendant at nine o'clock, the zodiac counter-clockwise."""

    def __init__(self, ascendant):
        """Turn the wheel so that a longitude, the Ascendant's, stands at nine o'clock."""
        self.ascendant = ascendant

    def angle(self, longitude):
        """Return a longitude's angle in radians, counter-clockwise from three o'clock."""
        return math.radians(180.0 + (longitude - self.ascendant))

    def point(self, radius, longitude):
        """Return the point at a radius on a longitude's ray."""
        angle = self.angle(longitude)
        return (CENTRE_X + radius * math.cos(angle), CENTRE_Y - radius * math.sin(angle))

    def reach(self, longitude, width, height):
        """Return how far a box of a size extends along a longitude's ray."""
        angle = self.angle(longitude)
        return abs(math.cos(angle)) * width + abs(math.sin(angle)) * height

    def arc(self, radius, start, end):
        """Return the C command that draws the arc of a circle between two longitudes."""
        a0, a1 = self.angle(start), self.angle(end)
        kappa = 4.0 / 3.0 * math.tan((a1 - a0) / 4.0) * radius
        x0, y0 = self.point(radius, start)
        x1, y1 = self.point(radius, end)
        return ("C", x0 - kappa * math.sin(a0), y0 - kappa * math.cos(a0),
                x1 + kappa * math.sin(a1), y1 + kappa * math.cos(a1), x1, y1)


def draw_background(drawing):
    """Paint the page white."""
    drawing.path([("M", 0.0, 0.0), ("L", drawing.width, 0.0),
                  ("L", drawing.width, drawing.height), ("L", 0.0, drawing.height), ("Z",)],
                 fill=WHITE, attrs={"class": "background"})


def draw_band(drawing, wheel):
    """Draw the zodiac band: twelve sectors tinted by element, their glyphs, the degree ticks."""
    drawing.open({"class": "band"})
    for index, sign in enumerate(SIGNS):
        start, end = index * 30.0, index * 30.0 + 30.0
        commands = [("M",) + wheel.point(BAND_OUTER, start), wheel.arc(BAND_OUTER, start, end),
                    ("L",) + wheel.point(BAND_INNER, end), wheel.arc(BAND_INNER, end, start),
                    ("Z",)]
        drawing.path(commands, stroke=GREY, width=1.0, fill=ELEMENT_TINTS[index % 4],
                     attrs={"class": "sector", "data-sign": sign,
                            "data-longitude": num(start, 4)})
        x, y = wheel.point((BAND_OUTER + BAND_INNER) / 2.0, start + 15.0)
        drawing.glyph(sign, x, y, 26.0, "#222222", 1.8)
    ticks = []
    for degree in range(360):
        length = 8.0 if degree % 10 == 0 else (5.5 if degree % 5 == 0 else 3.0)
        ticks.append(("M",) + wheel.point(BAND_INNER, float(degree)))
        ticks.append(("L",) + wheel.point(BAND_INNER - length, float(degree)))
    drawing.path(ticks, stroke=LIGHT, width=0.6, attrs={"class": "degree-ticks"})
    drawing.close()


def draw_houses(drawing, wheel, chart, centre, tag):
    """Draw the two centre circles, the twelve cusp lines, the house numbers, the rim labels
    and the AC and MC marks of a chart.  ``tag`` is the chart's letter in a bi-wheel."""
    extra = {"data-chart": tag} if tag else {}
    outer = centre.get("divide", BAND_INNER)
    for radius in (centre["house"], centre["aspect"]) + ((outer,) if tag else ()):
        drawing.circle(CENTRE_X, CENTRE_Y, radius, stroke=GREY, width=1.0,
                       attrs={"class": "ring"})
    cusps = [cusp["longitude"] for cusp in chart["cusps"]]
    for index, longitude in enumerate(cusps):
        angular = index in (0, 3, 6, 9)
        x1, y1 = wheel.point(centre["aspect"], longitude)
        x2, y2 = wheel.point(outer, longitude)
        attrs = {"class": "cusp", "data-house": str(index + 1),
                 "data-longitude": num(longitude, 4)}
        attrs.update(extra)
        drawing.line(x1, y1, x2, y2, "#333333", 2.2 if angular else 0.9, attrs)
        if angular and tag:
            x3, y3 = wheel.point(BAND_INNER, longitude)
            drawing.line(x2, y2, x3, y3, "#333333", 0.9, {"class": "cusp-extension"},
                         dash=(4.0, 3.0))
        turn = (cusps[(index + 1) % 12] - longitude + 180.0) % 360.0 - 180.0
        x, y = wheel.point((centre["house"] + centre["aspect"]) / 2.0, longitude + turn / 2.0)
        drawing.label(x, y, str(index + 1), centre["number"], fill="#444444",
                      attrs={"class": "house", "data-house": str(index + 1)})
    shown = spread(cusps, RIM_MINIMUM)
    for index, cusp in enumerate(chart["cusps"]):
        longitude, place = cusp["longitude"], shown[index]
        drawing.open({"class": "rim", "data-house": str(index + 1)})
        if separation(longitude, place) > 0.01:
            x1, y1 = wheel.point(BAND_OUTER + 1.0, longitude)
            x2, y2 = wheel.point(BAND_OUTER + RIM_GAP - 1.0, place)
            drawing.line(x1, y1, x2, y2, LEADER, 0.9, {"class": "rim-leader"})
        radius = BAND_OUTER + RIM_GAP + wheel.reach(place, RIM_WIDTH, RIM_HEIGHT) / 2.0
        x, y = wheel.point(radius, place)
        drawing.label(x - 10.5, y, "%02d%s" % (cusp["degree"], DEGREE), 13.0, anchor="end",
                      attrs={"class": "rim-deg"})
        drawing.glyph(cusp["sign"], x, y, 15.0, "#222222", 1.3)
        drawing.label(x + 10.5, y, "%02d'" % cusp["minute"], 13.0, anchor="start",
                      attrs={"class": "rim-min"})
        drawing.close()
    for name, key in (("AC", "asc"), ("MC", "mc")):
        longitude = chart[key]["longitude"]
        x1, y1 = wheel.point(BAND_OUTER, longitude)
        x2, y2 = wheel.point(BAND_OUTER + 5.0, longitude)
        drawing.line(x1, y1, x2, y2, INK, 2.2,
                     {"class": "angle-tick", "data-angle": name,
                      "data-longitude": num(longitude, 4)})
        radius = (BAND_OUTER + RIM_GAP + wheel.reach(longitude, RIM_WIDTH, RIM_HEIGHT)
                  + MARK_GAP + wheel.reach(longitude, MARK_WIDTH, MARK_HEIGHT) / 2.0)
        x, y = wheel.point(radius, longitude)
        drawing.label(x, y, name, 13.0, bold=True, attrs={"class": "angle", "data-angle": name})


def draw_stacks(drawing, wheel, bodies, ring, obstacles, colour, tag):
    """Draw one ring of bodies: each tick at its true longitude, each stack (glyph, degree,
    sign glyph, minutes, R) where the spreading puts it, and the leader between the two."""
    extra = {"data-chart": tag} if tag else {}
    shown = arrange([body["longitude"] for body in bodies], ring, obstacles)
    outer, inner, inner_retro, half = ring["mask"]
    for body, place in zip(bodies, shown):
        depth = inner_retro if body["retrograde"] else inner
        drawing.path([("M",) + wheel.point(outer, place - half),
                      ("L",) + wheel.point(outer, place + half),
                      ("L",) + wheel.point(depth, place + half),
                      ("L",) + wheel.point(depth, place - half), ("Z",)],
                     fill=WHITE, attrs={"class": "mask"})
    for body, place in zip(bodies, shown):
        longitude = body["longitude"]
        x1, y1 = wheel.point(ring["tick"][0], longitude)
        x2, y2 = wheel.point(ring["tick"][1], longitude)
        attrs = {"class": "body", "data-body": body["name"],
                 "data-longitude": num(longitude, 4)}
        attrs.update(extra)
        drawing.line(x1, y1, x2, y2, colour, 1.8, attrs)
        x3, y3 = wheel.point(ring["leader"], place)
        attrs = {"class": "leader", "data-body": body["name"]}
        attrs.update(extra)
        drawing.line(x2, y2, x3, y3, LEADER if colour == INK else colour, 0.9, attrs)
        attrs = {"class": "stack", "data-body": body["name"]}
        attrs.update(extra)
        drawing.open(attrs)
        x, y = wheel.point(ring["glyph"][0], place)
        drawing.glyph(body["name"], x, y, ring["glyph"][1], colour, ring["glyph"][2])
        x, y = wheel.point(ring["deg"][0], place)
        drawing.label(x, y, "%02d%s" % (body["degree"], DEGREE), ring["deg"][1], fill=colour,
                      attrs={"class": "deg"})
        x, y = wheel.point(ring["sign"][0], place)
        drawing.glyph(body["sign"], x, y, ring["sign"][1], colour, ring["sign"][2])
        x, y = wheel.point(ring["min"][0], place)
        drawing.label(x, y, "%02d'" % body["minute"], ring["min"][1], fill=colour,
                      attrs={"class": "min"})
        if body["retrograde"]:
            x, y = wheel.point(ring["retro"][0], place)
            drawing.label(x, y, "R", ring["retro"][1], bold=True, fill=RETRO,
                          attrs={"class": "retro"})
        drawing.close()


def draw_header(drawing, left, right):
    """Draw the header: lines at the left and at the right, each (text, size, bold, colour)."""
    drawing.open({"class": "header"})
    for lines, x, anchor, room in ((left, 40.0, "start", 590.0), (right, 960.0, "end", 320.0)):
        y = 22.0
        for string, size, bold, colour in lines:
            y += size + 9.0
            drawing.text(x, y, string, fitted_size(string, size, bold, room), anchor=anchor,
                         bold=bold, fill=colour)
    drawing.close()


def draw_key(drawing, minor, notes):
    """Draw the key under the wheel: each glyph with its name, then the lines of notes."""
    drawing.open({"class": "key"})
    y = 1040.0
    for names in (SIGNS, BODIES) + ((MINOR_POINTS,) if minor else ()):
        for index, name in enumerate(names):
            x = 70.0 + (index % 6) * 150.0
            row_y = y + (index // 6) * 24.0
            drawing.glyph(name, x, row_y, 16.0, "#222222", 1.2)
            drawing.label(x + 16.0, row_y, name, 12.5, anchor="start", fill="#222222")
        y += ((len(names) + 5) // 6) * 24.0 + 8.0
    y += 6.0
    for note in notes:
        drawing.label(CENTRE_X, y, note, fitted_size(note, 11.5, False, 920.0), fill=GREY)
        y += 18.0
    drawing.close()


def header_right(kind, system, julian, biwheel):
    """Return the header's right-hand lines: the type, the zodiac and houses, the node."""
    lines = []
    if kind:
        lines.append(("Chart type: " + kind, 14.0, False, INK))
    houses = "Tropical zodiac, %s houses" % system
    lines.append((houses + (" of the inner chart" if biwheel else ""), 14.0, False, INK))
    lines.append(("True Node", 14.0, False, INK))
    if julian:
        lines.append(("Julian calendar", 14.0, False, INK))
    return lines


CREDIT = ("Drawn from the AstroCast export's own values by %s %s; nothing is recalculated."
          % (SCRIPT_NAME, __version__))


def draw_single(chart, show_name):
    """Draw the single wheel of a chart and return the drawing and the lines it holds."""
    drawing = Drawing(CANVAS_WIDTH, CANVAS_HEIGHT)
    wheel = Wheel(chart["asc"]["longitude"])
    draw_background(drawing)
    left = []
    if show_name and chart["name"]:
        left.append((chart["name"], 22.0, True, INK))
    # The heading the chart stands under, unless it only repeats the name shown above it or
    # would bring back a name that is not to be shown.
    name, section = chart["name"], chart["section"]
    if section and not (name and (section in name if show_name else name in section)):
        left.append((section, 14.0, False, INK))
    for value in (chart["when"], chart["place"]):
        if value:
            left.append((value, 14.0, False, INK))
    draw_header(drawing, left,
                header_right(chart["kind"], chart["system"], chart["julian"], False))
    draw_band(drawing, wheel)
    draw_houses(drawing, wheel, chart, SINGLE_CENTRE, None)
    cusps = [cusp["longitude"] for cusp in chart["cusps"]]
    draw_stacks(drawing, wheel, chart["bodies"] + chart["minor"], SINGLE_RING, cusps, INK,
                None)
    lines = chart_lines(chart)
    places = dict((body["name"], body["longitude"]) for body in chart["bodies"])
    for first, kind, second in lines:
        x1, y1 = wheel.point(SINGLE_CENTRE["aspect"], places[first])
        x2, y2 = wheel.point(SINGLE_CENTRE["aspect"], places[second])
        drawing.line(x1, y1, x2, y2, ASPECT_COLOURS[kind], 1.1,
                     {"class": "aspect", "data-from": first, "data-to": second,
                      "data-aspect": kind})
    notes = ["Lines, from the export's own aspect table: red for an opposition or a square, "
             "blue for a trine or a sextile.",
             "A line joins two of the twelve bodies; a conjunction, a minor aspect and an "
             "aspect to ASC or MC have none.", CREDIT]
    draw_key(drawing, bool(chart["minor"]), notes)
    return drawing, lines


def draw_biwheel(inner, outer, rows, show_name):
    """Draw the synastry bi-wheel: person A inside with A's houses, person B's bodies in a
    ring of their own outside, and the inter-chart lines.  Returns the drawing and the lines."""
    drawing = Drawing(CANVAS_WIDTH, CANVAS_HEIGHT)
    wheel = Wheel(inner["asc"]["longitude"])
    draw_background(drawing)
    left = []
    for chart, word, colour, fallback in ((inner, "Inner", INK, "person A"),
                                          (outer, "Outer", OUTER_INK, "person B")):
        name = chart["name"] if show_name and chart["name"] else fallback
        left.append(("%s: %s" % (word, name), 17.0, True, colour))
        detail = ", ".join(value for value in (chart["when"], chart["place"]) if value)
        if detail:
            left.append((detail, 12.5, False, colour))
    draw_header(drawing, left, header_right("Synastry", inner["system"],
                                            inner["julian"] or outer["julian"], True))
    draw_band(drawing, wheel)
    draw_houses(drawing, wheel, inner, BIWHEEL_CENTRE, "A")
    cusps = [cusp["longitude"] for cusp in inner["cusps"]]
    draw_stacks(drawing, wheel, outer["bodies"] + outer["minor"], OUTER_RING,
                [cusps[index] for index in (0, 3, 6, 9)], OUTER_INK, "B")
    draw_stacks(drawing, wheel, inner["bodies"] + inner["minor"], INNER_RING, cusps, INK, "A")
    lines = inter_lines(rows, inner, outer)
    places = {"A": dict((body["name"], body["longitude"]) for body in inner["bodies"]),
              "B": dict((body["name"], body["longitude"]) for body in outer["bodies"])}
    for one, first, kind, two, second in lines:
        x1, y1 = wheel.point(BIWHEEL_CENTRE["aspect"], places[one][first])
        x2, y2 = wheel.point(BIWHEEL_CENTRE["aspect"], places[two][second])
        drawing.line(x1, y1, x2, y2, ASPECT_COLOURS[kind], 0.9,
                     {"class": "aspect", "data-from": first, "data-from-chart": one,
                      "data-to": second, "data-to-chart": two, "data-aspect": kind})
    names = [chart["name"] if show_name and chart["name"] else fallback
             for chart, fallback in ((inner, "person A"), (outer, "person B"))]
    notes = ["Inner ring, black: %s, with the houses, cusps and angles. Outer ring, green: %s."
             % (names[0], names[1]),
             "Lines, from the export's Inter-Chart Aspects table, between a body of one and a "
             "body of the other:",
             "red for an opposition or a square, blue for a trine or a sextile; none for a "
             "conjunction, a minor aspect, ASC or MC.", CREDIT]
    draw_key(drawing, bool(inner["minor"] or outer["minor"]), notes)
    return drawing, lines


def draw_glyph_sheet():
    """Draw the sheet of all the glyphs, each with its name, large enough to judge."""
    drawing = Drawing(CANVAS_WIDTH, CANVAS_HEIGHT)
    draw_background(drawing)
    drawing.text(CENTRE_X, 60.0, "The %d glyphs of %s %s" % (len(GLYPHS), SCRIPT_NAME,
                                                             __version__), 22.0, bold=True)
    drawing.text(CENTRE_X, 86.0, "Each is drawn for this script on a 24 by 24 box, from "
                 "straight lines, curves and circles; no font holds any of them.", 12.5,
                 fill=GREY)
    y = 180.0
    for title, names in (("Signs", SIGNS), ("Bodies", BODIES), ("Minor points", MINOR_POINTS)):
        drawing.text(60.0, y - 62.0, title, 15.0, anchor="start", bold=True)
        for index, name in enumerate(names):
            x = 125.0 + (index % 6) * 150.0
            row_y = y + (index // 6) * 150.0
            drawing.glyph(name, x, row_y, 84.0, INK, 3.6)
            drawing.glyph(name, x + 62.0, row_y + 28.0, 24.0, INK, 1.6)
            drawing.text(x, row_y + 66.0, name, 13.0)
        y += ((len(names) + 5) // 6) * 150.0 + 60.0
    return drawing


# ---------------------------------------------------------------------------------------------
# The table of what was drawn, and the command
# ---------------------------------------------------------------------------------------------

def printed(position):
    """Return a position as its label reads: degrees, minutes, sign; or the bare longitude
    when the export gives a number alone (the angles of a chart JSON)."""
    if "sign" not in position:
        return num(position["longitude"], 4)
    return "%02d%s%02d' %s" % (position["degree"], DEGREE, position["minute"],
                               position["sign"])


def describe(chart, bodies_only=False):
    """Return the lines of the table for one chart: bodies, then cusps and the two angles."""
    out = []
    for body in chart["bodies"] + chart["minor"]:
        out.append("%-12s%s%s" % (body["name"], printed(body),
                                  " R" if body["retrograde"] else ""))
    if not bodies_only:
        for index, cusp in enumerate(chart["cusps"]):
            out.append("%-12s%s" % ("Cusp %d" % (index + 1), printed(cusp)))
        out.append("%-12s%s" % ("ASC", printed(chart["asc"])))
        out.append("%-12s%s" % ("MC", printed(chart["mc"])))
    return out


def build(arguments):
    """Read, draw and write: returns the text to print after a wheel was written."""
    out = arguments.glyph_sheet or arguments.out
    if out is None or (arguments.glyph_sheet is None and arguments.export is None):
        raise Stop("give EXPORT and OUT, or --glyph-sheet OUT (see --help)")
    if arguments.glyph_sheet is not None and (arguments.export is not None
                                              or arguments.chart is not None):
        raise Stop("--glyph-sheet takes OUT alone")
    extension = os.path.splitext(out)[1].lower()
    if extension not in (".svg", ".pdf"):
        raise Stop("OUT must end .svg or .pdf: " + out)
    if os.path.lexists(out):
        raise Stop("the output exists: " + out)
    report = ["Wrote " + out]
    if arguments.glyph_sheet is not None:
        drawing = draw_glyph_sheet()
        report.append("Glyph sheet: %d glyphs" % len(GLYPHS))
        report.extend(SIGNS + BODIES + MINOR_POINTS)
    else:
        drawing = draw_export(arguments, report)
    data = to_pdf(drawing) if extension == ".pdf" else to_svg(drawing)
    try:
        with open(out, "xb") as handle:
            handle.write(data)
    except OSError:
        try:
            os.remove(out)
        except OSError:
            pass
        raise Stop("the output cannot be written: " + out)
    return "\n".join(report) + "\n"


def wheel_of(export, chart=None, show_name=True):
    """Read an export as the command does and return its drawing and the lines of the table
    the command prints after "Wrote ...".  ``export`` is the file's path, ``chart`` the number
    --chart takes, and ``show_name=False`` is --no-name.  A refusal is raised as Stop."""
    report = []
    drawing = draw_chart(export, chart, show_name, report)
    return drawing, report


def draw_export(arguments, report):
    """Draw what a command asks for of its export and add its table to a report."""
    return draw_chart(arguments.export, arguments.chart, not arguments.no_name, report)


def draw_chart(path, wanted, show_name, report):
    """Choose the chart or the bi-wheel of an export, draw it and add its table to a report."""
    kind, export = read_export(path)
    if kind == "json":
        if wanted not in (None, 1):
            raise Stop("--chart %d is out of range: the export holds 1 chart" % wanted)
        charts, synastry = [export], False
    else:
        count = len(export["starts"])
        synastry = export["synastry"] and count == 2
        if wanted is not None and not 1 <= wanted <= count:
            raise Stop("--chart %d is out of range: the export holds %d chart%s"
                       % (wanted, count, "" if count == 1 else "s"))
        if wanted is None and count > 1 and not synastry:
            listed = "; ".join("%d = %s" % (index + 1, heading)
                               for index, heading in enumerate(markdown_headings(export)))
            raise Stop("the export holds %d charts; choose one with --chart N: %s"
                       % (count, listed))
        if wanted is None and synastry:
            charts = [load_markdown_chart(export, 1), load_markdown_chart(export, 2)]
        else:
            charts, synastry = [load_markdown_chart(export, wanted or 1)], False
    if synastry:
        inner, outer = charts
        rows = inter_chart_rows(export)
        drawing, lines = draw_biwheel(inner, outer, rows, show_name)
        report.append("Synastry bi-wheel; %s houses of the inner chart" % inner["system"])
        report.append("Inner chart (A)" + (": " + inner["name"] if show_name else ""))
        report.extend(describe(inner))
        report.append("Outer chart (B)" + (": " + outer["name"] if show_name else ""))
        report.extend(describe(outer, bodies_only=True))
        report.append("Lines: %d%s" % (len(lines), "" if rows is not None else
                                       " (the export has no Inter-Chart Aspects table)"))
        report.extend("%s %s %s %s %s" % line for line in lines)
    else:
        chart = charts[0]
        drawing, lines = draw_single(chart, show_name)
        report.append("Single wheel; %s houses" % chart["system"])
        heading = chart["heading"] if show_name else (chart["section"] or "")
        if heading and (show_name or not (chart["name"] and chart["name"] in heading)):
            report.append("Chart: " + heading)
        report.extend(describe(chart))
        report.append("Lines: %d%s" % (len(lines), "" if chart["aspects"] is not None else
                                       " (the export has no Aspects table)"))
        report.extend("%s %s %s" % line for line in lines)
    return drawing


class Parser(argparse.ArgumentParser):
    """The command's parser: a mistake in the command is a STOP line, not a usage error."""

    def error(self, message):
        """Refuse the command with the parser's own message."""
        raise Stop(message)


def parser():
    """Build the command's parser."""
    made = Parser(prog=SCRIPT_NAME, description="Draw a standard chart wheel from an AstroCast "
                  "export: a chart's JSON, or a Markdown export that prints a chart in full. "
                  "Nothing is calculated; every value drawn is the export's own.",
                  epilog="On success the file is written and a table of what was drawn is "
                  "printed. Otherwise one line beginning 'STOP: ' is printed, no file is "
                  "written and the exit code is 1.")
    made.add_argument("export", nargs="?", metavar="EXPORT",
                      help="the AstroCast export: chart JSON or Markdown")
    made.add_argument("out", nargs="?", metavar="OUT",
                      help="the file to write, ending .svg or .pdf (a PDF needs ReportLab); "
                      "it must not exist")
    made.add_argument("--chart", type=int, metavar="N",
                      help="which chart of an export that holds several, counted from 1; "
                      "for a synastry export, one person's own wheel in place of the bi-wheel")
    made.add_argument("--no-name", action="store_true",
                      help="leave the name out of the drawing")
    made.add_argument("--glyph-sheet", metavar="OUT",
                      help="draw the sheet of the 29 glyphs to OUT and nothing else")
    made.add_argument("--version", action="version", version="%(prog)s " + __version__)
    return made


def run(argv):
    """Carry out one command: returns the exit code and the text for standard output."""
    try:
        return 0, build(parser().parse_args(argv))
    except Stop as stop:
        return 1, "STOP: %s\n" % stop


def main():
    """Run the command line and write its output as UTF-8 whatever the console."""
    code, text = run(sys.argv[1:])
    data = text.encode("utf-8")
    stream = getattr(sys.stdout, "buffer", None)
    if stream is not None:
        sys.stdout.flush()
        stream.write(data)
        stream.flush()
    else:
        sys.stdout.write(text)
    return code


if __name__ == "__main__":
    sys.exit(main())
