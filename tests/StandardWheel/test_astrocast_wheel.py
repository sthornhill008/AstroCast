"""Tests of the standard chart wheel script, prompts/tools/astrocast_wheel.py.

Run them from anywhere with

    python -I -m unittest discover -s tests/StandardWheel -v

Python 3.9 or later and the standard library are all they need; the tests that draw through
ReportLab also need it and are skipped without it.

The fixtures are the goldens of the .NET tests, read where they are and never copied.  Every
expected value comes from a golden through this file's own reader (a few regular expressions on
the export's tables, or the JSON as it stands), never through the script's reader, so the script
is not checked against itself.  The drawing is turned back into numbers from the SVG's own
coordinates and attributes.

The environment variable ASTROCAST_WHEEL_SCRIPT, when it is set, names another copy of the
script to test.  It exists for one use only: showing that a test fails against a copy with a
fault put into it.
"""

import datetime
import getpass
import hashlib
import importlib.util
import io
import json
import math
import os
import platform
import re
import subprocess
import sys
import tempfile
import unittest
from xml.etree import ElementTree

HERE = os.path.dirname(os.path.abspath(__file__))
REPOSITORY = os.path.dirname(os.path.dirname(HERE))
GOLDENS = os.path.join(REPOSITORY, "tests", "AstroCast.Tests", "Formatting", "Golden", "Goldens")
SCRIPT = os.environ.get("ASTROCAST_WHEEL_SCRIPT") or os.path.join(
    REPOSITORY, "prompts", "tools", "astrocast_wheel.py")

# Loading the script must leave no cached bytecode beside it.
sys.dont_write_bytecode = True


def load_script():
    """Load the script under test from its path as a module."""
    spec = importlib.util.spec_from_file_location("astrocast_wheel_under_test", SCRIPT)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


WHEEL = load_script()


def tearDownModule():
    """Remove the bytecode Python cached for this file when it was imported, so that a run of
    the tests leaves the folder as it found it."""
    cache = os.path.join(HERE, "__pycache__")
    if os.path.isdir(cache):
        for name in os.listdir(cache):
            if name.startswith("test_astrocast_wheel.") and name.endswith(".pyc"):
                os.remove(os.path.join(cache, name))
        try:
            os.rmdir(cache)
        except OSError:
            pass


# ---------------------------------------------------------------------------------------------
# The fixtures
# ---------------------------------------------------------------------------------------------

J2000_JSON = "ChartJsonFormatter_ToJson_J2000NYC.golden.json"
J2000_JSON_FIVE = "ChartJsonFormatter_ToJson_J2000NYC_MinorPoints.golden.json"
J2000_MD = "ChartMarkdownFormatter_ToMarkdown_J2000NYC.golden.md"
J2000_MD_FIVE = "ChartMarkdownFormatter_ToMarkdown_J2000NYC_MinorPoints.golden.md"
HARTWELL = "PrimaryDirectionMarkdownFormatter_Hartwell.golden.md"
WHITFIELD_RETURN = "SolarReturnMarkdownFormatter_Whitfield_1966.golden.md"
COMPOSITE = "CompositeMarkdownFormatter_J2000_Secondary.golden.md"
DAVISON = "DavisonMarkdownFormatter_J2000_Secondary.golden.md"
SYNASTRY = "SynastryMarkdownFormatter_J2000_Secondary.golden.md"
SYNASTRY_FIVE = "SynastryMarkdownFormatter_J2000_Secondary_MinorPoints.golden.md"
ELECTION_THREE = "ElectionalMarkdownFormatter_J2000NYC_20260420_5day.golden.md"
ELECTION_TWO = "ElectionalMarkdownFormatter_DoctorVisit_Richmond_20260611_4day.golden.md"
NO_CHART = "LunationFormatter_SeriesToMarkdown_Sample.golden.md"

# Each single wheel: a label, the golden, and the chart asked for with --chart (None: not asked).
SINGLES = (
    ("J2000 NYC, JSON", J2000_JSON, None),
    ("J2000 NYC with the five, JSON", J2000_JSON_FIVE, None),
    ("J2000 NYC, Markdown", J2000_MD, None),
    ("J2000 NYC with the five, Markdown", J2000_MD_FIVE, None),
    ("Eleanor Hartwell", HARTWELL, None),
    ("The Whitfield solar return", WHITFIELD_RETURN, None),
    ("Composite", COMPOSITE, None),
    ("Davison", DAVISON, None),
    ("Synastry, chart 1", SYNASTRY, 1),
    ("Synastry, chart 2", SYNASTRY, 2),
    ("Synastry with the five, chart 1", SYNASTRY_FIVE, 1),
    ("Synastry with the five, chart 2", SYNASTRY_FIVE, 2),
    ("Election of three candidates, chart 1", ELECTION_THREE, 1),
    ("Election of three candidates, chart 2", ELECTION_THREE, 2),
    ("Election of three candidates, chart 3", ELECTION_THREE, 3),
    ("Election of two candidates, chart 1", ELECTION_TWO, 1),
    ("Election of two candidates, chart 2", ELECTION_TWO, 2),
)

# Each bi-wheel: a label and the golden.
BIWHEELS = (
    ("Synastry bi-wheel", SYNASTRY),
    ("Synastry bi-wheel with the five", SYNASTRY_FIVE),
)

# The SHA-256 of each SVG the script must write, the same on every system.  A change of the
# drawing changes these on purpose.
PINS = {
    "Glyph sheet":
        "22db85ccef8fc85fe82d6a960c270ea9d9f7ecd1b4adb6976ec24de5d9d47daf",
    "J2000 NYC, JSON":
        "fc7fd3335b351d1e21baa910e9c0f6e39871f7a651d750e2f54f431c5249028a",
    "J2000 NYC with the five, JSON":
        "3151c2870d0e48bce92adea0d1bd4d0b64e50955f17f0689904571f9499e6b62",
    "J2000 NYC, Markdown":
        "58eea4e33f18c9d5934126f82c8673499bb35f06d86700ead306397df42cb28a",
    "J2000 NYC with the five, Markdown":
        "808d97575bb26d8b94b684e41726835e0446da71c20f74da7d04582ea98d17f4",
    "Eleanor Hartwell":
        "6ebeccc1b5322beaef993169b484941b68864cd778cbd3f1a305f66737ba27f0",
    "The Whitfield solar return":
        "20636006bb233c2fb87109af871ec66182594de4b9784924259542dced4bf309",
    "Composite":
        "511c47b279316b46d86115d8f25b2504af54c4dbf036f116b403cf68b2593d25",
    "Davison":
        "ce59576b556f7af5c1f3e1128422cb7997059a320eae56b54f9eb18bd632be43",
    "Synastry, chart 1":
        "9bb68aea7ba5f14c59c74120251820548aa8e928326be6d1fb95471a88f43e1e",
    "Synastry, chart 2":
        "3fbcc0204232f362e0f170ef0ec13147f97bd866b3234cabdba4f923f7b86427",
    "Synastry with the five, chart 1":
        "fd359c47d20a548d2fa9bbe59cf39c1dd0f64bd1469a26f6fcfb5bab018edb7f",
    "Synastry with the five, chart 2":
        "a582d0b2c4c68cc16a3d309334aeb6348aa145245b324558d9989089d013e691",
    "Election of three candidates, chart 1":
        "f5d6c6bbf17c19187baf6611c3df468d0b521f42a8f676cd77166d182e923d3d",
    "Election of three candidates, chart 2":
        "fd220b9d8d1bd9c1a72131564412164c35b36699ebc2754eedcfb1da1473620f",
    "Election of three candidates, chart 3":
        "4ef8acff07ff1b7b0ea1138fd5886e9f25ee0c4f01c6b526dc493b47def6753c",
    "Election of two candidates, chart 1":
        "46bd785b82d120553ea9201cf5cd80232542ce2f6f24eed4798c84dea85574de",
    "Election of two candidates, chart 2":
        "d208633dae4af956a3829fcbe94dae2e7967972b232dddb62bdd2887611915f8",
    "Synastry bi-wheel":
        "104adcac39c412084665f16fcf4611b7460adb6a4ccd313a8cc482a757e13586",
    "Synastry bi-wheel with the five":
        "587bce529e63ada8dca1790d8002cc38305a71604d052ed51fe4e20d70f16cc4",
}

# The least separation, in degrees, the script gives two stacks of one ring.
SINGLE_MINIMUM = 5.0
INNER_MINIMUM = 6.2
OUTER_MINIMUM = 4.2

# The bi-wheel's outer ring: the radius and the size of the square box the script lays out for
# a stack's body glyph and for its sign glyph; and the least distance, in the drawing's units,
# between the box of any part of an outer-ring stack and one of the inner chart's four angle
# lines, which cross that ring as dashed lines.
OUTER_GLYPH = (325.0, 20.0)
OUTER_SIGN = (285.0, 12.0)
OUTER_LINE_MARGIN = 5.0

# The least distance, in the drawing's units, between the anchors of two labels of a wheel,
# and between the AC or MC mark and any other label.
LABEL_DISTANCE = 14.0
MARK_DISTANCE = 19.0

# How far a tick or a cusp line, turned back into a longitude, may stand from the export's.
TOLERANCE = 0.01

DEGREE = chr(0xB0)
PRIME = chr(0x2032)
DOUBLE_PRIME = chr(0x2033)
SIGN_ORDER = ("Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo", "Libra", "Scorpio",
              "Sagittarius", "Capricorn", "Aquarius", "Pisces")
TWELVE = ("Sun", "Moon", "Mercury", "Venus", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune",
          "Pluto", "True Node", "Chiron")
FIVE = ("Ceres", "Pallas", "Juno", "Vesta", "Lilith")
LINE_CODES = {"opp": "opposition", "sqr": "square", "tri": "trine", "sxt": "sextile"}
LINE_WORDS = {"Opposition": "opposition", "Square": "square", "Trine": "trine",
              "Sextile": "sextile"}
SVG = "{http://www.w3.org/2000/svg}"


# ---------------------------------------------------------------------------------------------
# This file's own reader of the goldens
# ---------------------------------------------------------------------------------------------

PRINTED = re.compile("^(\\d\\d)%s(\\d\\d)%s(\\d\\d)%s ([A-Z][a-z]+)$"
                     % (DEGREE, PRIME, DOUBLE_PRIME))


def golden_path(name):
    """Return the path of a golden."""
    return os.path.join(GOLDENS, name)


def golden_text(name):
    """Return a golden's text with its line ends as plain line feeds."""
    with open(golden_path(name), encoding="utf-8-sig") as handle:
        return handle.read()


def printed_position(text):
    """Split a printed position into what a label must show, and the longitude it stands for."""
    match = PRINTED.match(text.strip())
    if match is None:
        raise AssertionError("not a printed position: %r" % text)
    degree, minute, second = int(match.group(1)), int(match.group(2)), int(match.group(3))
    return {"degree": degree, "minute": minute, "sign": match.group(4),
            "longitude": SIGN_ORDER.index(match.group(4)) * 30.0 + degree + minute / 60.0
            + second / 3600.0}


def table_after(text, heading):
    """Return the rows, as lists of cells, of the table under the first line that matches a
    heading (a regular expression for the whole line), its header and rule left out; and the
    heading's match.  (None, None) when the text has no such table."""
    match = re.search("^%s\\n\\n((?:\\|[^\\n]*\\n)+)" % heading, text, re.M)
    if match is None:
        return None, None
    lines = match.group(match.lastindex).splitlines()
    rows = [[cell.strip() for cell in line.strip().strip("|").split("|")] for line in lines]
    return rows[2:], match


def body_of(cells):
    """Turn a positions row into a body: the retrograde mark is the cell that reads R."""
    body = printed_position(cells[1])
    body["name"] = cells[0]
    body["retrograde"] = "R" in cells[2:]
    return body


def markdown_charts(name):
    """Read every chart of a Markdown golden: one for each Planetary Positions heading."""
    text = golden_text(name)
    starts = [match.start() for match in re.finditer("^## Planetary Positions$", text, re.M)]
    charts = []
    for start, stop in zip(starts, starts[1:] + [len(text)]):
        part = text[start:stop]
        rows, _ = table_after(part, "## Planetary Positions")
        chart = {"bodies": [body_of(cells) for cells in rows], "minor": []}
        five = re.search("^## Asteroids and Lilith$", part, re.M)
        if five is not None:
            section = part[five.start():]
            section = section[:re.search("\\n## ", section).start() + 1]
            rows, _ = table_after(section, "### Positions")
            chart["minor"] = [body_of(cells) for cells in rows]
        rows, match = table_after(part, "## House Cusps \\((.+)\\)")
        chart["system"] = match.group(1)
        chart["cusps"] = [printed_position(cells[1]) for cells in rows]
        after = part[match.end():]
        chart["asc"] = printed_position(
            re.search("^\\*\\*ASC:\\*\\* (.+?) *$", after, re.M).group(1))["longitude"]
        chart["mc"] = printed_position(
            re.search("^\\*\\*MC:\\*\\* (.+?) *$", after, re.M).group(1))["longitude"]
        rows, _ = table_after(after, "## Aspects")
        chart["rows"] = len(rows)
        chart["lines"] = [(cells[0], LINE_CODES[cells[1]], cells[2]) for cells in rows
                          if cells[1] in LINE_CODES and cells[0] in TWELVE
                          and cells[2] in TWELVE]
        charts.append(chart)
    return charts


def json_chart(name):
    """Read the chart of a JSON golden: geometry from its numbers, labels from its text."""
    with open(golden_path(name), encoding="utf-8-sig") as handle:
        data = json.load(handle)

    def body(entry):
        """Turn a positions element into a body."""
        made = printed_position(entry["formattedPosition"])
        made.update(name=entry["body"], longitude=entry["longitude"],
                    retrograde=entry["isRetrograde"])
        return made

    cusps = []
    for entry in data["houses"]["cusps"]:
        cusp = printed_position(entry["formatted"])
        cusp["longitude"] = entry["longitude"]
        cusps.append(cusp)
    return {"bodies": [body(entry) for entry in data["positions"]],
            "minor": [body(entry) for entry in data.get("minorPoints", [])],
            "system": data["houses"]["system"], "cusps": cusps,
            "asc": data["houses"]["angles"]["ascendant"],
            "mc": data["houses"]["angles"]["midheaven"], "rows": len(data["aspects"]),
            "lines": [(row["body1"], LINE_WORDS[row["aspect"]], row["body2"])
                      for row in data["aspects"]
                      if row["aspect"] in LINE_WORDS and row["body1"] in TWELVE
                      and row["body2"] in TWELVE]}


def expected_chart(golden, number):
    """Return what the export says of the chart a fixture draws."""
    if golden.endswith(".json"):
        return json_chart(golden)
    return markdown_charts(golden)[(number or 1) - 1]


def inter_chart_lines(golden):
    """Return the row count of a synastry golden's Inter-Chart Aspects table and the lines its
    rows call for: (chart, body, aspect, chart, body), a body of each chart, a major aspect
    that is no conjunction."""
    rows, _ = table_after(golden_text(golden), "## Inter-Chart Aspects")
    lines = []
    for cells in rows:
        first = re.match("^([AB]) (.+)$", cells[0])
        second = re.match("^([AB]) (.+)$", cells[2])
        if cells[1] in LINE_CODES and first.group(2) in TWELVE and second.group(2) in TWELVE \
                and first.group(1) != second.group(1):
            lines.append((first.group(1), first.group(2), LINE_CODES[cells[1]],
                          second.group(1), second.group(2)))
    return len(rows), lines


# ---------------------------------------------------------------------------------------------
# Running the script and reading what it drew
# ---------------------------------------------------------------------------------------------

_DRAWN = {}


def draw(source, *options, **keywords):
    """Run the script on a file and return the bytes it wrote and the text it printed.  Each
    drawing of a golden is made once and kept."""
    extension = keywords.get("extension", ".svg")
    key = (source,) + options + (extension,)
    if key not in _DRAWN:
        path = source if os.path.isabs(source) else golden_path(source)
        with tempfile.TemporaryDirectory() as folder:
            out = os.path.join(folder, "wheel" + extension)
            code, text = WHEEL.run([path, out] + list(options))
            if code != 0:
                raise AssertionError("the script stopped: " + text)
            with open(out, "rb") as handle:
                data = handle.read()
        made = (data, text)
        if os.path.isabs(source):
            return made
        _DRAWN[key] = made
    return _DRAWN[key]


def options_for(number):
    """Return the command's options that ask for a chart by number."""
    return () if number is None else ("--chart", str(number))


def refused(test, arguments, wanted):
    """Run a command that must be refused: exit 1, one line beginning STOP that holds the
    wanted words, and no file written.  ``arguments`` end with the output's path."""
    code, text = WHEEL.run(list(arguments))
    test.assertEqual(code, 1, text)
    test.assertTrue(text.startswith("STOP: "), text)
    test.assertEqual(text.count("\n"), 1, text)
    test.assertTrue(text.endswith("\n"), text)
    for words in wanted:
        test.assertIn(words, text)
    return text


class Picture:
    """An SVG the script wrote, turned back into numbers."""

    def __init__(self, data, ascendant):
        """Parse the SVG; ``ascendant`` is the longitude the export puts at nine o'clock."""
        self.text = data.decode("utf-8")
        self.root = ElementTree.fromstring(data)
        ring = self.all("circle", "ring")[0]
        self.cx, self.cy = float(ring.get("cx")), float(ring.get("cy"))
        self.ascendant = ascendant

    def all(self, tag, name, parent=None):
        """Return the elements of a tag and class, in the file's order."""
        return [element for element in (self.root if parent is None else parent).iter(SVG + tag)
                if element.get("class") == name]

    def screen_angle(self, x, y):
        """Return a point's angle in degrees, counter-clockwise from three o'clock."""
        return math.degrees(math.atan2(self.cy - y, x - self.cx)) % 360.0

    def longitude(self, x, y):
        """Return the longitude whose ray a point lies on."""
        return (self.ascendant + self.screen_angle(x, y) - 180.0) % 360.0

    def radius(self, x, y):
        """Return a point's distance from the centre."""
        return math.hypot(x - self.cx, y - self.cy)

    def point(self, radius, longitude):
        """Return the point at a radius on a longitude's ray."""
        angle = math.radians(180.0 + longitude - self.ascendant)
        return (self.cx + radius * math.cos(angle), self.cy - radius * math.sin(angle))

    def ends(self, line):
        """Return a line's two ends."""
        return ((float(line.get("x1")), float(line.get("y1"))),
                (float(line.get("x2")), float(line.get("y2"))))

    def ticks(self, chart=None):
        """Return the body ticks of a ring, in the file's order."""
        return [line for line in self.all("line", "body") if line.get("data-chart") == chart]

    def stacks(self, chart=None):
        """Return the stacks of a ring, in the file's order."""
        return [group for group in self.all("g", "stack") if group.get("data-chart") == chart]

    def shown(self, chart=None):
        """Return, for each body of a ring, the longitude its stack is shown at: where its
        leader ends."""
        return dict((line.get("data-body"), self.longitude(*self.ends(line)[1]))
                    for line in self.all("line", "leader") if line.get("data-chart") == chart)

    def wheel_labels(self):
        """Return every text of the wheel itself (not of the header or the key)."""
        wanted = ("deg", "min", "retro", "rim-deg", "rim-min", "angle", "house")
        return [element for element in self.root.iter(SVG + "text")
                if element.get("class") in wanted]


def gap(first, second):
    """Return the angle between two longitudes, 0 to 180."""
    return abs((first - second + 180.0) % 360.0 - 180.0)


# The widths of the characters a wheel's labels use, in parts of the font size (Helvetica's
# published metrics, rounded up).
WIDTHS = {DEGREE: 0.40, "'": 0.20, "A": 0.73, "C": 0.73, "M": 0.84, "R": 0.73}


def box(element):
    """Return the box a label's text covers: left, top, right, bottom."""
    size = float(element.get("font-size"))
    width = sum(WIDTHS.get(character, 0.56) for character in element.text) * size
    x, y = float(element.get("x")), float(element.get("y"))
    left = {"start": x, "end": x - width}.get(element.get("text-anchor"), x - width / 2.0)
    return (left, y - 0.72 * size, left + width, y)


def overlap(first, second):
    """Say whether two boxes overlap."""
    return (first[0] < second[2] and second[0] < first[2]
            and first[1] < second[3] and second[1] < first[3])


def square(centre, size):
    """Return the square box of a size about a point: left, top, right, bottom."""
    return (centre[0] - size / 2.0, centre[1] - size / 2.0,
            centre[0] + size / 2.0, centre[1] + size / 2.0)


def ink(group):
    """Return the box that holds every point a drawn glyph's strokes and circles pass through."""
    across, down = [], []
    for path in group.iter(SVG + "path"):
        numbers = [float(number) for number in re.findall("-?[0-9.]+", path.get("d"))]
        across += numbers[0::2]
        down += numbers[1::2]
    for circle in group.iter(SVG + "circle"):
        x, y, radius = (float(circle.get(name)) for name in ("cx", "cy", "r"))
        across += [x - radius, x + radius]
        down += [y - radius, y + radius]
    return (min(across), min(down), max(across), max(down))


def point_to_line(point, start, end):
    """Return the distance from a point to the nearest point of a straight line's stretch."""
    along = (end[0] - start[0], end[1] - start[1])
    part = ((point[0] - start[0]) * along[0] + (point[1] - start[1]) * along[1]) \
        / (along[0] ** 2 + along[1] ** 2)
    part = max(0.0, min(1.0, part))
    return math.hypot(point[0] - start[0] - part * along[0],
                      point[1] - start[1] - part * along[1])


def box_to_line(area, start, end):
    """Return the least distance between a box and a straight line's stretch: 0 when they
    meet."""
    left, top, right, bottom = area
    corners = ((left, top), (right, top), (right, bottom), (left, bottom))

    def side(first, second, third):
        """Say on which side of the line through two points a third lies."""
        return (second[0] - first[0]) * (third[1] - first[1]) \
            - (second[1] - first[1]) * (third[0] - first[0])

    if any(left <= x <= right and top <= y <= bottom for x, y in (start, end)):
        return 0.0
    for index in range(4):
        one, two = corners[index], corners[(index + 1) % 4]
        if side(one, two, start) * side(one, two, end) < 0.0 \
                and side(start, end, one) * side(start, end, two) < 0.0:
            return 0.0
    nearest = min(point_to_line(corner, start, end) for corner in corners)
    for x, y in (start, end):
        nearest = min(nearest, math.hypot(max(left - x, 0.0, x - right),
                                          max(top - y, 0.0, y - bottom)))
    return nearest


# ---------------------------------------------------------------------------------------------
# The tests
# ---------------------------------------------------------------------------------------------

class GeometryTests(unittest.TestCase):
    """Test 1: every tick and cusp line stands at the export's longitude."""

    def check_ring(self, picture, bodies, chart):
        """Hold a ring's ticks to the bodies the export gives, in its order."""
        ticks = picture.ticks(chart)
        self.assertEqual([tick.get("data-body") for tick in ticks],
                         [body["name"] for body in bodies])
        for tick, body in zip(ticks, bodies):
            outer, inner = picture.ends(tick)
            self.assertLess(gap(picture.longitude(*outer), body["longitude"]), TOLERANCE,
                            body["name"])
            self.assertLess(gap(picture.longitude(*inner), body["longitude"]), TOLERANCE,
                            body["name"])
            self.assertLess(gap(float(tick.get("data-longitude")), body["longitude"]),
                            0.00011, body["name"])

    def check_houses(self, picture, chart, tag):
        """Hold the cusp lines, the two angles and the zodiac's direction to the export."""
        cusps = picture.all("line", "cusp")
        self.assertEqual([cusp.get("data-house") for cusp in cusps],
                         [str(house) for house in range(1, 13)])
        for cusp, wanted in zip(cusps, chart["cusps"]):
            self.assertEqual(cusp.get("data-chart"), tag)
            for end in picture.ends(cusp):
                self.assertLess(gap(picture.longitude(*end), wanted["longitude"]), TOLERANCE,
                                "cusp " + cusp.get("data-house"))
            self.assertLess(gap(float(cusp.get("data-longitude")), wanted["longitude"]),
                            0.00011)
        marks = dict((tick.get("data-angle"), tick) for tick in picture.all("line",
                                                                            "angle-tick"))
        self.assertEqual(sorted(marks), ["AC", "MC"])
        for end in picture.ends(marks["AC"]):
            self.assertAlmostEqual(end[1], picture.cy, delta=0.01)
            self.assertLess(end[0], picture.cx)
        for end in picture.ends(marks["MC"]):
            self.assertLess(gap(picture.longitude(*end), chart["mc"]), TOLERANCE)
        sectors = picture.all("path", "sector")
        self.assertEqual([sector.get("data-sign") for sector in sectors], list(SIGN_ORDER))
        angles = []
        for index, sector in enumerate(sectors):
            start = re.match("^M(\\S+) (\\S+) ", sector.get("d"))
            angles.append(picture.screen_angle(float(start.group(1)), float(start.group(2))))
            self.assertLess(gap(angles[-1], 180.0 + index * 30.0 - chart["asc"]), TOLERANCE)
        for index in range(12):
            self.assertAlmostEqual((angles[(index + 1) % 12] - angles[index]) % 360.0, 30.0,
                                   delta=0.02)

    def test_single_wheels_stand_at_the_exports_longitudes(self):
        """Each body's tick and each cusp line of every single wheel, turned back from its
        coordinates, is the export's longitude; the Ascendant is at nine o'clock and the signs
        run counter-clockwise."""
        for label, golden, number in SINGLES:
            with self.subTest(fixture=label):
                chart = expected_chart(golden, number)
                picture = Picture(draw(golden, *options_for(number))[0], chart["asc"])
                self.assertEqual(len(chart["bodies"]), 12)
                self.check_ring(picture, chart["bodies"] + chart["minor"], None)
                self.check_houses(picture, chart, None)

    def test_biwheels_stand_at_the_exports_longitudes(self):
        """In a bi-wheel both rings' ticks and the inner chart's cusp lines are the export's
        longitudes, all turned by person A's Ascendant."""
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner, outer = markdown_charts(golden)
                picture = Picture(draw(golden)[0], inner["asc"])
                self.check_ring(picture, inner["bodies"] + inner["minor"], "A")
                self.check_ring(picture, outer["bodies"] + outer["minor"], "B")
                self.check_houses(picture, inner, "A")

    def test_the_five_are_drawn_only_when_the_export_carries_them(self):
        """The fixtures with the five minor points draw seventeen bodies, the others twelve."""
        self.assertEqual(len(expected_chart(J2000_JSON_FIVE, None)["minor"]), 5)
        self.assertEqual(len(expected_chart(J2000_MD_FIVE, None)["minor"]), 5)
        self.assertEqual(len(expected_chart(J2000_JSON, None)["minor"]), 0)
        self.assertEqual([body["name"] for body in expected_chart(J2000_MD_FIVE, None)["minor"]],
                         list(FIVE))
        for golden in (SYNASTRY_FIVE,):
            inner, outer = markdown_charts(golden)
            self.assertEqual((len(inner["minor"]), len(outer["minor"])), (5, 5))

    def test_whole_sign_houses_put_the_marks_at_the_angles_not_the_cusps(self):
        """Where cusp 1 is not the Ascendant (here the J2000 NYC JSON with its cusps moved to
        the starts of the signs), AC and MC stand at the angles themselves."""
        with open(golden_path(J2000_JSON), encoding="utf-8-sig") as handle:
            data = json.load(handle)
        first = int(data["houses"]["angles"]["ascendant"] // 30)
        for index, cusp in enumerate(data["houses"]["cusps"]):
            sign = (first + index) % 12
            cusp["longitude"] = sign * 30.0
            cusp["formatted"] = "00%s00%s00%s %s" % (DEGREE, PRIME, DOUBLE_PRIME,
                                                     SIGN_ORDER[sign])
        data["houses"]["system"] = "Whole Sign"
        with tempfile.TemporaryDirectory() as folder:
            source = os.path.join(folder, "whole-sign.json")
            with open(source, "w", encoding="utf-8") as handle:
                json.dump(data, handle)
            picture = Picture(draw(source)[0], data["houses"]["angles"]["ascendant"])
        marks = dict((tick.get("data-angle"), tick) for tick in picture.all("line",
                                                                            "angle-tick"))
        for end in picture.ends(marks["AC"]):
            self.assertAlmostEqual(end[1], picture.cy, delta=0.01)
            self.assertLess(end[0], picture.cx)
        for end in picture.ends(marks["MC"]):
            self.assertLess(gap(picture.longitude(*end), data["houses"]["angles"]["midheaven"]),
                            TOLERANCE)
        cusp = picture.all("line", "cusp")[0]
        self.assertLess(gap(picture.longitude(*picture.ends(cusp)[1]), first * 30.0), TOLERANCE)
        self.assertGreater(gap(first * 30.0, data["houses"]["angles"]["ascendant"]), 1.0)
        self.assertIn("Tropical zodiac, Whole Sign houses", picture.text)


class LabelTests(unittest.TestCase):
    """Test 2: every label is the export's printed position with its seconds dropped."""

    def check_stacks(self, picture, bodies, chart):
        """Hold a ring's stacks to the export: glyph, degree, sign, minutes, and R."""
        stacks = picture.stacks(chart)
        self.assertEqual([stack.get("data-body") for stack in stacks],
                         [body["name"] for body in bodies])
        marked = []
        for stack, body in zip(stacks, bodies):
            glyphs = [glyph.get("data-glyph") for glyph in picture.all("g", "glyph", stack)]
            self.assertEqual(glyphs, [body["name"], body["sign"]])
            degree = picture.all("text", "deg", stack)
            minute = picture.all("text", "min", stack)
            self.assertEqual([element.text for element in degree],
                             ["%02d%s" % (body["degree"], DEGREE)])
            self.assertEqual([element.text for element in minute], ["%02d'" % body["minute"]])
            retro = picture.all("text", "retro", stack)
            self.assertEqual([element.text for element in retro],
                             ["R"] if body["retrograde"] else [])
            if retro:
                marked.append(body["name"])
        self.assertEqual(marked, [body["name"] for body in bodies if body["retrograde"]])

    def check_rim(self, picture, chart):
        """Hold the rim labels to the export's cusps."""
        rims = picture.all("g", "rim")
        self.assertEqual(len(rims), 12)
        for rim, cusp in zip(rims, chart["cusps"]):
            self.assertEqual([element.text for element in picture.all("text", "rim-deg", rim)],
                             ["%02d%s" % (cusp["degree"], DEGREE)])
            self.assertEqual([glyph.get("data-glyph") for glyph in picture.all("g", "glyph",
                                                                               rim)],
                             [cusp["sign"]])
            self.assertEqual([element.text for element in picture.all("text", "rim-min", rim)],
                             ["%02d'" % cusp["minute"]])

    def test_single_wheels_labels_are_the_exports_positions(self):
        """Each body's and cusp's degree, sign and minutes are the export's printed position
        with the seconds dropped, and R stands on exactly the export's retrograde rows."""
        for label, golden, number in SINGLES:
            with self.subTest(fixture=label):
                chart = expected_chart(golden, number)
                picture = Picture(draw(golden, *options_for(number))[0], chart["asc"])
                self.check_stacks(picture, chart["bodies"] + chart["minor"], None)
                self.check_rim(picture, chart)

    def test_biwheels_labels_are_the_exports_positions(self):
        """Both rings of a bi-wheel carry the export's positions, and the rim person A's
        cusps."""
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner, outer = markdown_charts(golden)
                picture = Picture(draw(golden)[0], inner["asc"])
                self.check_stacks(picture, inner["bodies"] + inner["minor"], "A")
                self.check_stacks(picture, outer["bodies"] + outer["minor"], "B")
                self.check_rim(picture, inner)

    def test_a_label_drops_the_seconds_and_never_rounds(self):
        """J2000 NYC's Mercury, 01 degrees 53 minutes 21 seconds, reads 53 minutes; a second
        of 59 still drops (the composite's cusp or body with the largest seconds is checked
        against its own printed minute by the tests above)."""
        chart = expected_chart(J2000_JSON, None)
        mercury = [body for body in chart["bodies"] if body["name"] == "Mercury"][0]
        self.assertEqual((mercury["degree"], mercury["minute"], mercury["sign"]),
                         (1, 53, "Capricorn"))
        seconds = []
        for label, golden, number in SINGLES:
            if golden.endswith(".md"):
                text = golden_text(golden)
                seconds.extend(int(value) for value in re.findall(
                    "\\d\\d%s\\d\\d%s(\\d\\d)%s " % (DEGREE, PRIME, DOUBLE_PRIME), text))
        self.assertGreaterEqual(max(seconds), 59)

    def test_the_header_holds_what_the_export_prints(self):
        """The header gives the date and time and the place as the export prints them, the
        chart's type, the zodiac with the house system, and the node."""
        text = golden_text(J2000_MD)
        picture = Picture(draw(J2000_MD)[0], 0.0)
        header = [element.text for element in picture.all("g", "header")[0].iter(SVG + "text")]
        self.assertIn("Golden Test Chart", header)
        for name in ("Date/Time", "Location"):
            value = re.search("^\\*\\*%s:\\*\\* (.+?) *$" % name, text, re.M).group(1)
            self.assertIn(value, header)
        kind = re.search("^\\*\\*Type:\\*\\* (.+?) *$", text, re.M).group(1)
        self.assertIn("Chart type: " + kind, header)
        self.assertIn("Tropical zodiac, Placidus houses", header)
        self.assertIn("True Node", header)
        self.assertNotIn("Julian calendar", header)

    def test_the_header_says_julian_calendar_only_when_the_export_does(self):
        """A Calendar line in the Markdown, or the JSON's calendar member, puts "Julian
        calendar" in the header."""
        with tempfile.TemporaryDirectory() as folder:
            text = golden_text(J2000_MD)
            line = re.search("^\\*\\*Date/Time:\\*\\* .*$", text, re.M)
            text = (text[:line.end()] + "\n**Calendar:** dates before 1582-10-15 are on the "
                    "Julian calendar  " + text[line.end():])
            source = os.path.join(folder, "julian.md")
            with open(source, "w", encoding="utf-8", newline="\n") as handle:
                handle.write(text)
            self.assertIn(">Julian calendar<", draw(source)[0].decode("utf-8"))
            with open(golden_path(J2000_JSON), encoding="utf-8-sig") as handle:
                data = json.load(handle)
            data["chart"]["calendar"] = "Julian"
            source = os.path.join(folder, "julian.json")
            with open(source, "w", encoding="utf-8") as handle:
                json.dump(data, handle)
            self.assertIn(">Julian calendar<", draw(source)[0].decode("utf-8"))
        self.assertNotIn("Julian calendar", draw(J2000_JSON)[0].decode("utf-8"))

    def test_the_key_names_every_glyph_drawn(self):
        """The key names the twelve signs and the twelve bodies, and the five only when the
        wheel draws them; its last line names the script and its version."""
        for golden, five in ((J2000_JSON, False), (J2000_JSON_FIVE, True)):
            picture = Picture(draw(golden)[0], 0.0)
            key = picture.all("g", "key")[0]
            names = [element.text for element in key.iter(SVG + "text")]
            wanted = list(SIGN_ORDER) + list(TWELVE) + (list(FIVE) if five else [])
            self.assertEqual(names[:len(wanted)], wanted)
            self.assertEqual([glyph.get("data-glyph") for glyph in picture.all("g", "glyph",
                                                                               key)], wanted)
            self.assertIn("astrocast_wheel.py %s" % WHEEL.__version__, names[-1])
            self.assertTrue(any("red for an opposition or a square" in name for name in names))


class LineTests(unittest.TestCase):
    """Test 3: the lines drawn are the export's qualifying rows, no more and no fewer."""

    def drawn_lines(self, picture):
        """Return the lines of a single wheel as (from, aspect, to)."""
        return [(line.get("data-from"), line.get("data-aspect"), line.get("data-to"))
                for line in picture.all("line", "aspect")]

    def test_single_wheels_draw_the_exports_qualifying_rows(self):
        """Each single wheel draws one line for each row of the export's own aspect table that
        is an opposition, square, trine or sextile between two of the twelve bodies; each
        line runs between the two bodies' true longitudes."""
        for label, golden, number in SINGLES:
            with self.subTest(fixture=label):
                chart = expected_chart(golden, number)
                picture = Picture(draw(golden, *options_for(number))[0], chart["asc"])
                lines = self.drawn_lines(picture)
                self.assertEqual(sorted(lines), sorted(chart["lines"]))
                self.assertEqual(len(set(lines)), len(lines))
                places = dict((body["name"], body["longitude"]) for body in chart["bodies"])
                for line in picture.all("line", "aspect"):
                    first, second = picture.ends(line)
                    self.assertLess(gap(picture.longitude(*first),
                                        places[line.get("data-from")]), TOLERANCE)
                    self.assertLess(gap(picture.longitude(*second),
                                        places[line.get("data-to")]), TOLERANCE)

    def test_the_counts_part_a_gave(self):
        """J2000 NYC draws its lines from 37 rows, Eleanor Hartwell 15 lines, and the synastry
        golden 34 lines of its 67 rows."""
        j2000 = expected_chart(J2000_MD, None)
        self.assertEqual((j2000["rows"], len(j2000["lines"])), (37, 15))
        self.assertEqual(len(expected_chart(J2000_JSON, None)["lines"]), 15)
        self.assertEqual(len(Picture(draw(J2000_MD)[0], 0.0).all("line", "aspect")), 15)
        self.assertEqual(expected_chart(J2000_JSON, None)["rows"], 37)
        self.assertEqual(len(expected_chart(HARTWELL, None)["lines"]), 15)
        self.assertEqual(len(Picture(draw(HARTWELL)[0], 0.0).all("line", "aspect")), 15)
        rows, lines = inter_chart_lines(SYNASTRY)
        self.assertEqual((rows, len(lines)), (67, 34))
        self.assertEqual(len(Picture(draw(SYNASTRY)[0], 0.0).all("line", "aspect")), 34)

    def test_no_line_touches_a_minor_point_or_an_angle(self):
        """No line of any wheel names one of the five, ASC or MC, though the exports' tables
        hold rows that do; and no line is a conjunction or a minor aspect."""
        sources = [(golden, options_for(number)) for _, golden, number in SINGLES]
        sources += [(golden, ()) for _, golden in BIWHEELS]
        for golden, options in sources:
            picture = Picture(draw(golden, *options)[0], 0.0)
            for line in picture.all("line", "aspect"):
                self.assertIn(line.get("data-from"), TWELVE)
                self.assertIn(line.get("data-to"), TWELVE)
                self.assertIn(line.get("data-aspect"),
                              ("opposition", "square", "trine", "sextile"))
        text = golden_text(J2000_MD_FIVE)
        self.assertIn("| Ceres | sqr | ASC |", text)
        self.assertIn("| Sun | cnj | ASC |", text)

    def test_biwheels_draw_the_inter_chart_rows_that_qualify(self):
        """A bi-wheel draws one line for each row of Inter-Chart Aspects that is an
        opposition, square, trine or sextile between a body of one chart and a body of the
        other, from each body's own ring's longitude."""
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner, outer = markdown_charts(golden)
                picture = Picture(draw(golden)[0], inner["asc"])
                _, wanted = inter_chart_lines(golden)
                drawn = [(line.get("data-from-chart"), line.get("data-from"),
                          line.get("data-aspect"), line.get("data-to-chart"),
                          line.get("data-to")) for line in picture.all("line", "aspect")]
                self.assertEqual(sorted(drawn), sorted(wanted))
                self.assertEqual(len(set(drawn)), len(drawn))
                places = {"A": dict((body["name"], body["longitude"])
                                    for body in inner["bodies"]),
                          "B": dict((body["name"], body["longitude"])
                                    for body in outer["bodies"])}
                for line in picture.all("line", "aspect"):
                    first, second = picture.ends(line)
                    self.assertNotEqual(line.get("data-from-chart"), line.get("data-to-chart"))
                    self.assertLess(gap(picture.longitude(*first), places[
                        line.get("data-from-chart")][line.get("data-from")]), TOLERANCE)
                    self.assertLess(gap(picture.longitude(*second), places[
                        line.get("data-to-chart")][line.get("data-to")]), TOLERANCE)

    def test_line_colours(self):
        """An opposition and a square are one colour, a trine and a sextile another."""
        picture = Picture(draw(J2000_JSON)[0], 0.0)
        colours = {}
        for line in picture.all("line", "aspect"):
            colours.setdefault(line.get("data-aspect"), set()).add(line.get("stroke"))
        self.assertEqual(len(colours), 4)
        self.assertEqual(colours["opposition"], colours["square"])
        self.assertEqual(colours["trine"], colours["sextile"])
        self.assertEqual(len(colours["square"]), 1)
        self.assertNotEqual(colours["square"], colours["trine"])


class AgreementTests(unittest.TestCase):
    """Test 4: the JSON export and the Markdown export of one chart draw the same wheel."""

    def summary(self, golden):
        """Return what a wheel shows: ticks, labels, cusps, rim labels and lines."""
        picture = Picture(draw(golden)[0], 0.0)
        ticks = [(tick.get("data-body"), float(tick.get("data-longitude")))
                 for tick in picture.ticks()]
        labels = [[element.text for element in stack.iter(SVG + "text")]
                  + [glyph.get("data-glyph") for glyph in picture.all("g", "glyph", stack)]
                  for stack in picture.stacks()]
        cusps = [float(cusp.get("data-longitude")) for cusp in picture.all("line", "cusp")]
        rims = [[element.text for element in rim.iter(SVG + "text")]
                + [glyph.get("data-glyph") for glyph in picture.all("g", "glyph", rim)]
                for rim in picture.all("g", "rim")]
        lines = sorted((line.get("data-from"), line.get("data-aspect"), line.get("data-to"))
                       for line in picture.all("line", "aspect"))
        return ticks, labels, cusps, rims, lines

    def test_json_and_markdown_agree(self):
        """J2000 NYC from the JSON golden and from the Markdown golden give the same ticks,
        labels, cusps and lines, with and without the five."""
        for first, second in ((J2000_JSON, J2000_MD), (J2000_JSON_FIVE, J2000_MD_FIVE)):
            with self.subTest(json=first):
                one, two = self.summary(first), self.summary(second)
                self.assertEqual([name for name, _ in one[0]], [name for name, _ in two[0]])
                for (name, left), (_, right) in zip(one[0], two[0]):
                    self.assertLess(gap(left, right), TOLERANCE, name)
                self.assertEqual(one[1], two[1])
                self.assertEqual(len(one[2]), 12)
                for left, right in zip(one[2], two[2]):
                    self.assertLess(gap(left, right), TOLERANCE)
                self.assertEqual(one[3], two[3])
                self.assertEqual(one[4], two[4])


class SpreadingTests(unittest.TestCase):
    """Test 5: the stacks keep apart, the ticks keep their places, and no label sits on
    another or on the AC and MC marks."""

    def rings(self):
        """Yield every ring of stacks drawn: a label, its picture, its chart letter, the
        bodies the export gives and the least separation stated for the ring."""
        for label, golden, number in SINGLES:
            chart = expected_chart(golden, number)
            picture = Picture(draw(golden, *options_for(number))[0], chart["asc"])
            yield label, picture, None, chart["bodies"] + chart["minor"], SINGLE_MINIMUM
        for label, golden in BIWHEELS:
            inner, outer = markdown_charts(golden)
            picture = Picture(draw(golden)[0], inner["asc"])
            yield label + ", inner", picture, "A", inner["bodies"] + inner["minor"], \
                INNER_MINIMUM
            yield label + ", outer", picture, "B", outer["bodies"] + outer["minor"], \
                OUTER_MINIMUM

    def test_no_two_stacks_are_nearer_than_the_minimum(self):
        """In every ring of every fixture any two stacks are at least the ring's minimum
        apart, and at least two bodies of some fixture were moved to make it so."""
        moved = 0
        for label, picture, chart, bodies, minimum in self.rings():
            with self.subTest(ring=label):
                shown = picture.shown(chart)
                self.assertEqual(sorted(shown), sorted(body["name"] for body in bodies))
                names = sorted(shown)
                for index, first in enumerate(names):
                    for second in names[index + 1:]:
                        self.assertGreaterEqual(gap(shown[first], shown[second]),
                                                minimum - 0.005, (first, second))
                moved += sum(1 for body in bodies
                             if gap(shown[body["name"]], body["longitude"]) > 0.5)
        self.assertGreater(moved, 2)

    def test_a_moved_stack_keeps_its_tick_at_the_true_place(self):
        """A stack that was moved has its tick at the export's longitude all the same, and a
        leader that starts at the tick's inner end."""
        for label, picture, chart, bodies, _ in self.rings():
            with self.subTest(ring=label):
                ticks = dict((tick.get("data-body"), tick) for tick in picture.ticks(chart))
                leaders = dict((line.get("data-body"), line)
                               for line in picture.all("line", "leader")
                               if line.get("data-chart") == chart)
                for body in bodies:
                    tick = ticks[body["name"]]
                    self.assertLess(gap(picture.longitude(*picture.ends(tick)[0]),
                                        body["longitude"]), TOLERANCE)
                    self.assertEqual(picture.ends(tick)[1],
                                     picture.ends(leaders[body["name"]])[0])

    def test_a_stack_stays_in_its_own_house(self):
        """Every stack is shown between the same two cusp lines as its true place: on a
        single wheel and in a bi-wheel's inner ring, between the chart's twelve cusps."""
        for label, golden, number in SINGLES:
            with self.subTest(fixture=label):
                chart = expected_chart(golden, number)
                picture = Picture(draw(golden, *options_for(number))[0], chart["asc"])
                self.check_houses_kept(picture, chart, None)
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner = markdown_charts(golden)[0]
                picture = Picture(draw(golden)[0], inner["asc"])
                self.check_houses_kept(picture, inner, "A")

    def check_houses_kept(self, picture, chart, tag):
        """Hold each stack of a ring to the sector its body's true longitude lies in."""
        cusps = [cusp["longitude"] for cusp in chart["cusps"]]

        def house(longitude):
            """Return the sector, by the cusps' own order, a longitude lies in."""
            for index in range(12):
                width = (cusps[(index + 1) % 12] - cusps[index]) % 360.0
                if (longitude - cusps[index]) % 360.0 < width:
                    return index + 1
            return 0

        shown = picture.shown(tag)
        for body in chart["bodies"] + chart["minor"]:
            self.assertEqual(house(shown[body["name"]]), house(body["longitude"]), body["name"])

    def test_no_label_sits_on_another_or_on_the_marks(self):
        """In every wheel no two labels' anchors are nearer than the stated distance, the AC
        and MC marks are farther still from every other label, and no two labels' boxes
        overlap."""
        sources = [(label, golden, options_for(number)) for label, golden, number in SINGLES]
        sources += [(label, golden, ()) for label, golden in BIWHEELS]
        for label, golden, options in sources:
            with self.subTest(fixture=label):
                picture = Picture(draw(golden, *options)[0], 0.0)
                labels = picture.wheel_labels()
                marks = [element for element in labels if element.get("class") == "angle"]
                self.assertEqual(sorted(mark.text for mark in marks), ["AC", "MC"])
                for index, first in enumerate(labels):
                    for second in labels[index + 1:]:
                        distance = math.hypot(float(first.get("x")) - float(second.get("x")),
                                              float(first.get("y")) - float(second.get("y")))
                        pair = (first.get("class"), first.text, second.get("class"),
                                second.text)
                        self.assertGreaterEqual(distance, LABEL_DISTANCE, pair)
                        if first in marks or second in marks:
                            self.assertGreaterEqual(distance, MARK_DISTANCE, pair)
                        self.assertFalse(overlap(box(first), box(second)), pair)


class BiwheelTests(unittest.TestCase):
    """Test 6: the bi-wheel's houses are person A's and its outer ring person B's."""

    def test_the_houses_and_angles_are_person_a(self):
        """The cusp lines, the rim and the two marks are person A's, and person B's cusps
        are not drawn."""
        inner, outer = markdown_charts(SYNASTRY)
        picture = Picture(draw(SYNASTRY)[0], inner["asc"])
        cusps = picture.all("line", "cusp")
        self.assertEqual(len(cusps), 12)
        self.assertEqual(set(cusp.get("data-chart") for cusp in cusps), {"A"})
        self.assertGreater(gap(inner["asc"], outer["asc"]), 5.0)
        marks = dict((tick.get("data-angle"), float(tick.get("data-longitude")))
                     for tick in picture.all("line", "angle-tick"))
        self.assertLess(gap(marks["AC"], inner["asc"]), 0.00011)
        self.assertLess(gap(marks["MC"], inner["mc"]), 0.00011)
        self.assertIn("Tropical zodiac, Placidus houses of the inner chart", picture.text)

    def test_the_outer_ring_holds_person_b_and_only_person_b(self):
        """Person B's ticks and stacks stand outside the circle that divides the rings, person
        A's inside it, each in its own colour."""
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner, outer = markdown_charts(golden)
                picture = Picture(draw(golden)[0], inner["asc"])
                divide = max(float(ring.get("r")) for ring in picture.all("circle", "ring"))
                for chart, bodies, outside in (("A", inner, False), ("B", outer, True)):
                    ticks = picture.ticks(chart)
                    self.assertEqual([tick.get("data-body") for tick in ticks],
                                     [body["name"] for body in bodies["bodies"]
                                      + bodies["minor"]])
                    for tick in ticks:
                        for end in picture.ends(tick):
                            if outside:
                                self.assertGreater(picture.radius(*end), divide + 1.0)
                            else:
                                self.assertLess(picture.radius(*end), divide + 0.01)
                    for stack in picture.stacks(chart):
                        for element in stack.iter(SVG + "text"):
                            radius = picture.radius(float(element.get("x")),
                                                    float(element.get("y")))
                            self.assertEqual(radius > divide, outside, stack.get("data-body"))
                colours = [set(tick.get("stroke") for tick in picture.ticks(chart))
                           for chart in ("A", "B")]
                self.assertEqual([len(found) for found in colours], [1, 1])
                self.assertNotEqual(colours[0], colours[1])
                self.assertEqual(len(picture.ticks(None)), 0)

    def test_the_outer_ring_stands_clear_of_the_inner_charts_angle_lines(self):
        """The inner chart's four angle lines cross the outer ring as dashed lines, and no
        part of an outer-ring stack (the body's glyph, the degrees, the sign's glyph, the
        minutes, the R), each taken as the box the script lays out for it, comes nearer to
        one of them than the stated margin."""
        for label, golden in BIWHEELS:
            with self.subTest(fixture=label):
                inner, outer = markdown_charts(golden)
                picture = Picture(draw(golden)[0], inner["asc"])
                divide = max(float(ring.get("r")) for ring in picture.all("circle", "ring"))
                dashed = picture.all("line", "cusp-extension")
                self.assertEqual(len(dashed), 4)
                lines = {}
                for line, house in zip(dashed, (1, 4, 7, 10)):
                    self.assertTrue(line.get("stroke-dasharray"))
                    start, end = picture.ends(line)
                    cusp = inner["cusps"][house - 1]["longitude"]
                    for place in (start, end):
                        self.assertLess(gap(picture.longitude(*place), cusp), TOLERANCE)
                    self.assertLess(abs(picture.radius(*start) - divide), 0.01)
                    self.assertGreater(picture.radius(*end), OUTER_GLYPH[0] + OUTER_GLYPH[1])
                    lines[house] = (start, end)
                shown = picture.shown("B")
                retrograde = dict((body["name"], body["retrograde"])
                                  for body in outer["bodies"] + outer["minor"])
                stacks = picture.stacks("B")
                self.assertEqual(sorted(stack.get("data-body") for stack in stacks),
                                 sorted(retrograde))
                for stack in stacks:
                    name = stack.get("data-body")
                    glyphs = [group for group in stack.iter(SVG + "g")
                              if group.get("class") == "glyph"]
                    self.assertEqual(len(glyphs), 2, name)
                    parts = []
                    for part, group, (radius, size) in (("glyph", glyphs[0], OUTER_GLYPH),
                                                        ("sign", glyphs[1], OUTER_SIGN)):
                        laid_out = square(picture.point(radius, shown[name]), size)
                        drawn = ink(group)
                        self.assertTrue(laid_out[0] - 0.02 <= drawn[0]
                                        and laid_out[1] - 0.02 <= drawn[1]
                                        and drawn[2] <= laid_out[2] + 0.02
                                        and drawn[3] <= laid_out[3] + 0.02, (name, part))
                        parts.append((part, laid_out))
                    texts = [(element.get("class"), box(element))
                             for element in stack.iter(SVG + "text")]
                    self.assertEqual([part for part, _ in texts],
                                     ["deg", "min"] + (["retro"] if retrograde[name] else []),
                                     name)
                    for part, area in parts + texts:
                        for house, (start, end) in sorted(lines.items()):
                            self.assertGreaterEqual(
                                box_to_line(area, start, end), OUTER_LINE_MARGIN,
                                "%s, its %s, and the line of cusp %d" % (name, part, house))

    def test_the_header_and_key_name_both_inner_and_outer(self):
        """The header labels person A inner and person B outer, and the key says which colour
        is whose."""
        text = draw(SYNASTRY)[0].decode("utf-8")
        self.assertIn(">Inner: J2000 NYC Fixture<", text)
        self.assertIn(">Outer: Secondary Fixture<", text)
        self.assertIn("Inner ring, black: J2000 NYC Fixture", text)
        self.assertIn("Outer ring, green: Secondary Fixture", text)

    def test_chart_n_of_a_synastry_export_is_that_persons_own_wheel(self):
        """--chart 1 and --chart 2 of a synastry export are single wheels, each byte for byte
        the wheel drawn from that person's own section of the export standing alone."""
        for golden in (SYNASTRY, SYNASTRY_FIVE):
            text = golden_text(golden)
            first = re.search("^## Person A: .*$", text, re.M).start()
            second = re.search("^## Person B: .*$", text, re.M).start()
            end = re.search("^## Inter-Chart Aspects$", text, re.M).start()
            sections = (text[first:second], text[second:end])
            for number, section in enumerate(sections, 1):
                with self.subTest(golden=golden, chart=number):
                    with tempfile.TemporaryDirectory() as folder:
                        source = os.path.join(folder, "section.md")
                        with open(source, "w", encoding="utf-8", newline="\n") as handle:
                            handle.write(section)
                        alone = draw(source)[0]
                    chosen = draw(golden, "--chart", str(number))[0]
                    self.assertEqual(chosen, alone)
                    self.assertNotIn(b'data-chart="', chosen)


class ByHeaderNameTests(unittest.TestCase):
    """Test 7: a composite and a Davison chart are read by their tables' header names."""

    def test_the_composites_tables_have_their_own_columns(self):
        """The composite's positions table has no Dec and no OOB column and its Aspects table
        no Ap/Sp, and the natal table has all three: the fixtures do differ."""
        composite = golden_text(COMPOSITE)
        self.assertIn("| Body | Position | Lat | House | Speed | Dir |\n", composite)
        self.assertIn("| Body 1 | Aspect | Body 2 | Orb |\n", composite)
        natal = golden_text(J2000_MD)
        self.assertIn("| Body | Position | Lat | Dec | House | Speed | Dir | OOB |\n", natal)
        self.assertIn("| Body 1 | Aspect | Body 2 | Orb | Ap/Sp |\n", natal)

    def test_the_composite_and_the_davison_chart_are_read_whole(self):
        """Each draws its twelve bodies with the retrograde marks of its own Dir column, its
        twelve cusps and its lines; the composite has a retrograde body and a direct one."""
        for golden in (COMPOSITE, DAVISON):
            with self.subTest(golden=golden):
                chart = expected_chart(golden, None)
                picture = Picture(draw(golden)[0], chart["asc"])
                marked = [stack.get("data-body") for stack in picture.stacks()
                          if picture.all("text", "retro", stack)]
                wanted = [body["name"] for body in chart["bodies"] if body["retrograde"]]
                self.assertEqual(marked, wanted)
                self.assertTrue(0 < len(wanted) < 12)
                self.assertEqual(len(picture.all("line", "cusp")), 12)
                self.assertEqual(len(picture.all("line", "aspect")), len(chart["lines"]))
                self.assertGreater(len(chart["lines"]), 0)
        text = golden_text(COMPOSITE)
        row = re.search("^\\| True Node \\|.*$", text, re.M).group(0)
        self.assertEqual([cell.strip() for cell in row.strip("|").split("|")][5], "R")


class RefusalTests(unittest.TestCase):
    """Test 8: every refusal exits 1 with one STOP line and leaves no file."""

    def setUp(self):
        """Make a folder for the files a test writes."""
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.out = os.path.join(self.folder.name, "wheel.svg")

    def write(self, name, text):
        """Write a file into the test's folder and return its path."""
        path = os.path.join(self.folder.name, name)
        with open(path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(text)
        return path

    def stop(self, arguments, *wanted):
        """Hold a command to a refusal that leaves nothing behind."""
        text = refused(self, arguments, wanted)
        self.assertEqual([name for name in os.listdir(self.folder.name)
                          if name.endswith((".svg", ".pdf"))], [])
        return text

    def test_a_file_that_is_neither(self):
        """A file that is no chart JSON and no AstroCast Markdown is refused."""
        self.stop([self.write("words.txt", "nothing of a chart\n"), self.out], "neither")
        self.stop([self.write("other.json", "{\"positions\": []}"), self.out], "neither")
        self.stop([self.write("broken.json", "{\"chart\": "), self.out], "neither")
        self.stop([os.path.join(self.folder.name, "absent.md"), self.out], "cannot be read")

    def test_an_export_that_holds_no_chart(self):
        """A Markdown export with no chart in it is refused."""
        self.stop([golden_path(NO_CHART), self.out], "holds no chart")

    def test_a_chart_with_no_house_cusps(self):
        """A chart whose House Cusps section is gone is refused."""
        text = golden_text(J2000_MD)
        start = re.search("^## House Cusps .*$", text, re.M).start()
        end = re.search("^## Aspects$", text, re.M).start()
        self.stop([self.write("no-cusps.md", text[:start] + text[end:]), self.out],
                  "no house cusps")
        with open(golden_path(J2000_JSON), encoding="utf-8-sig") as handle:
            data = json.load(handle)
        data["houses"]["cusps"] = []
        self.stop([self.write("no-cusps.json", json.dumps(data)), self.out], "no house cusps")

    def test_a_body_with_no_glyph(self):
        """A body the script has no glyph for is refused by name."""
        text = golden_text(J2000_MD).replace("| Chiron | 11", "| Eris | 11", 1)
        self.stop([self.write("eris.md", text), self.out], "Eris", "glyph")
        with open(golden_path(J2000_JSON), encoding="utf-8-sig") as handle:
            data = json.load(handle)
        data["positions"][11]["body"] = "Eris"
        self.stop([self.write("eris.json", json.dumps(data)), self.out], "Eris", "glyph")

    def test_a_position_or_a_cusp_that_cannot_be_read(self):
        """A position without its seconds, and a cusp that is no position, are refused by
        row."""
        text = golden_text(J2000_MD)
        sun = re.search("^\\| Sun \\| (\\S+ \\w+) \\|", text, re.M)
        broken = text[:sun.start(1)] + "10 Capricorn" + text[sun.end(1):]
        self.stop([self.write("sun.md", broken), self.out], "Sun", "cannot be read")
        cusp = re.search("^\\| 7 \\| (\\S+ \\w+) \\|", text, re.M)
        broken = text[:cusp.start(1)] + "the seventh" + text[cusp.end(1):]
        self.stop([self.write("cusp.md", broken), self.out], "house 7", "cannot be read")

    def test_a_json_whose_number_and_text_disagree(self):
        """A longitude more than 0.0004 degree from its printed position is refused by row;
        one within it is drawn."""
        with open(golden_path(J2000_JSON), encoding="utf-8-sig") as handle:
            data = json.load(handle)
        data["positions"][1]["longitude"] += 0.01
        self.stop([self.write("moon.json", json.dumps(data)), self.out], "Moon", "disagree")
        data["positions"][1]["longitude"] -= 0.01
        data["houses"]["cusps"][4]["longitude"] += 0.01
        self.stop([self.write("cusp.json", json.dumps(data)), self.out], "house 5", "disagree")
        data["houses"]["cusps"][4]["longitude"] -= 0.01
        data["positions"][1]["longitude"] += 0.0002
        code, text = WHEEL.run([self.write("near.json", json.dumps(data)), self.out])
        self.assertEqual(code, 0, text)

    def test_chart_n_out_of_range(self):
        """--chart beyond the charts an export holds, or below 1, is refused."""
        self.stop([golden_path(WHITFIELD_RETURN), self.out, "--chart", "2"],
                  "--chart 2 is out of range", "holds 1 chart")
        self.stop([golden_path(SYNASTRY), self.out, "--chart", "3"], "out of range",
                  "holds 2 charts")
        self.stop([golden_path(ELECTION_THREE), self.out, "--chart", "0"], "out of range")
        self.stop([golden_path(J2000_JSON), self.out, "--chart", "2"], "out of range")
        self.stop([golden_path(J2000_JSON), self.out, "--chart", "two"], "--chart")

    def test_several_charts_and_no_chart_named_lists_them(self):
        """An export of several charts that is no synastry export stops with the numbered
        list of its charts, each with the heading it stands under."""
        for golden, count in ((ELECTION_THREE, 3), (ELECTION_TWO, 2)):
            headings = re.findall("^## (Candidate instant \\d .*)$", golden_text(golden), re.M)
            self.assertEqual(len(headings), count)
            text = self.stop([golden_path(golden), self.out], "holds %d charts" % count,
                             "--chart N")
            for number, heading in enumerate(headings, 1):
                self.assertIn("%d = %s" % (number, heading), text)

    def test_the_output_is_never_overwritten_and_must_be_svg_or_pdf(self):
        """An output that exists is refused and left as it was; one that ends neither .svg
        nor .pdf is refused; a command without its two files is refused."""
        with open(self.out, "w", encoding="utf-8") as handle:
            handle.write("kept")
        refused(self, [golden_path(J2000_JSON), self.out], ("exists",))
        with open(self.out, encoding="utf-8") as handle:
            self.assertEqual(handle.read(), "kept")
        os.remove(self.out)
        self.stop([golden_path(J2000_JSON), os.path.join(self.folder.name, "wheel.png")],
                  ".svg or .pdf")
        self.stop([golden_path(J2000_JSON)], "EXPORT and OUT")
        self.stop([], "EXPORT and OUT")
        self.stop([golden_path(J2000_JSON), self.out, "--glyph-sheet", self.out],
                  "--glyph-sheet")
        self.stop([golden_path(J2000_JSON), self.out, "--colour"], "--colour")
        self.assertEqual(os.listdir(self.folder.name), [])


class CommandTests(unittest.TestCase):
    """The command itself: what it prints, its exit codes, and --no-name (test 9)."""

    def test_the_table_printed_is_what_was_drawn(self):
        """On success the script prints the file it wrote, then each body with its label and
        R, each cusp, the two angles and each line as "A aspect B"."""
        for golden in (J2000_MD_FIVE, HARTWELL, COMPOSITE):
            with self.subTest(golden=golden):
                chart = expected_chart(golden, None)
                lines = draw(golden)[1].splitlines()
                self.assertTrue(lines[0].startswith("Wrote "))
                self.assertTrue(lines[0].endswith("wheel.svg"))
                self.assertEqual(lines[1], "Single wheel; %s houses" % chart["system"])
                for body in chart["bodies"] + chart["minor"]:
                    wanted = "%-12s%02d%s%02d' %s%s" % (
                        body["name"], body["degree"], DEGREE, body["minute"], body["sign"],
                        " R" if body["retrograde"] else "")
                    self.assertIn(wanted, lines)
                for house, cusp in enumerate(chart["cusps"], 1):
                    wanted = "%-12s%02d%s%02d' %s" % ("Cusp %d" % house, cusp["degree"], DEGREE,
                                                     cusp["minute"], cusp["sign"])
                    self.assertIn(wanted, lines)
                self.assertEqual(len([line for line in lines if line.startswith("ASC ")]), 1)
                self.assertEqual(len([line for line in lines if line.startswith("MC ")]), 1)
                at = lines.index("Lines: %d" % len(chart["lines"]))
                self.assertEqual(sorted(lines[at + 1:]),
                                 sorted("%s %s %s" % line for line in chart["lines"]))

    def test_the_biwheels_table(self):
        """A bi-wheel's table names the inner and the outer chart and each line with its two
        charts."""
        _, wanted = inter_chart_lines(SYNASTRY)
        lines = draw(SYNASTRY)[1].splitlines()
        self.assertEqual(lines[1], "Synastry bi-wheel; Placidus houses of the inner chart")
        self.assertIn("Inner chart (A): J2000 NYC Fixture", lines)
        self.assertIn("Outer chart (B): Secondary Fixture", lines)
        at = lines.index("Lines: %d" % len(wanted))
        self.assertEqual(sorted(lines[at + 1:]),
                         sorted("%s %s %s %s %s" % line for line in wanted))

    def test_the_command_run_as_a_program(self):
        """Run as a program the script exits 0 and prints UTF-8 with plain line feeds; a
        refusal exits 1 with its one line, nothing on standard error and no file."""
        with tempfile.TemporaryDirectory() as folder:
            out = os.path.join(folder, "wheel.svg")
            done = subprocess.run([sys.executable, "-I", SCRIPT, golden_path(J2000_JSON), out],
                                  stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            self.assertEqual(done.returncode, 0, done.stdout)
            self.assertEqual(done.stderr, b"")
            self.assertNotIn(b"\r", done.stdout)
            text = done.stdout.decode("utf-8")
            self.assertIn("Sun         10%s22' Capricorn\n" % DEGREE, text)
            with open(out, "rb") as handle:
                self.assertEqual(handle.read(), draw(J2000_JSON)[0])
            again = subprocess.run([sys.executable, "-I", SCRIPT, golden_path(J2000_JSON), out],
                                   stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            self.assertEqual(again.returncode, 1)
            self.assertTrue(again.stdout.startswith(b"STOP: the output exists"))
            self.assertEqual(again.stdout.count(b"\n"), 1)
            self.assertEqual(again.stderr, b"")
            other = os.path.join(folder, "other.svg")
            listed = subprocess.run([sys.executable, "-I", SCRIPT, golden_path(ELECTION_TWO),
                                     other], stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            self.assertEqual(listed.returncode, 1)
            self.assertIn(" %s " % chr(0x2014), listed.stdout.decode("utf-8"))
            self.assertFalse(os.path.exists(other))

    def test_no_name_leaves_the_name_out_everywhere(self):
        """With --no-name the name appears nowhere in the file, in the header or in the key,
        and nowhere in what is printed; without it the name is in the file."""
        cases = ((J2000_JSON, None, ("Golden Test Chart",)),
                 (HARTWELL, None, ("Eleanor Hartwell", "Hartwell")),
                 (COMPOSITE, None, ("J2000 NYC Fixture", "Secondary Fixture")),
                 (DAVISON, None, ("J2000 NYC Fixture", "Secondary Fixture")),
                 (SYNASTRY, None, ("J2000 NYC Fixture", "Secondary Fixture")),
                 (SYNASTRY, 2, ("Secondary Fixture",)))
        for golden, number, names in cases:
            with self.subTest(golden=golden, chart=number):
                options = options_for(number)
                named, told = draw(golden, *options)
                bare, said = draw(golden, *(options + ("--no-name",)))
                self.assertIn(names[0], named.decode("utf-8"))
                self.assertTrue(told.startswith("Wrote "))
                for name in names:
                    self.assertNotIn(name, bare.decode("utf-8"))
                    self.assertNotIn(name, said)
                self.assertNotEqual(named, bare)

    def test_no_name_changes_nothing_else(self):
        """--no-name changes the header and the key's notes only: the wheel itself is the
        same, element for element."""
        for golden in (HARTWELL, SYNASTRY):
            named = draw(golden)[0].decode("utf-8")
            bare = draw(golden, "--no-name")[0].decode("utf-8")
            start, end = "<g class=\"band\">", "<g class=\"key\">"
            self.assertEqual(named[named.index(start):named.index(end)],
                             bare[bare.index(start):bare.index(end)])


class GlyphTests(unittest.TestCase):
    """Test 10: the glyph table."""

    def test_the_table_holds_the_29(self):
        """The table names the twelve signs, the twelve bodies and the five minor points, and
        nothing else."""
        self.assertEqual(sorted(WHEEL.GLYPHS), sorted(SIGN_ORDER + TWELVE + FIVE))
        self.assertEqual(len(WHEEL.GLYPHS), 29)

    def test_every_glyph_is_lines_curves_and_whole_circles_inside_its_box(self):
        """Every stroke is made of M, L, C and Z commands alone, every circle is whole, and
        every coordinate lies inside the 24 by 24 box."""
        for name, (strokes, circles) in sorted(WHEEL.GLYPHS.items()):
            with self.subTest(glyph=name):
                self.assertTrue(strokes or circles)
                for stroke in strokes:
                    self.assertTrue(re.match("^(?:[MLCZ][0-9. ]*)+$", stroke), stroke)
                    self.assertTrue(stroke.startswith("M"), stroke)
                    for command, numbers in re.findall("([MLCZ])([0-9. ]*)", stroke):
                        numbers = [float(word) for word in numbers.split()]
                        self.assertEqual(len(numbers), {"M": 2, "L": 2, "C": 6, "Z": 0}[command],
                                         stroke)
                        for number in numbers:
                            self.assertTrue(0.0 <= number <= 24.0, stroke)
                for circle in circles:
                    x, y, radius = circle[0], circle[1], circle[2]
                    self.assertGreater(radius, 0.0)
                    self.assertTrue(0.0 <= x - radius and x + radius <= 24.0, circle)
                    self.assertTrue(0.0 <= y - radius and y + radius <= 24.0, circle)

    def test_the_svg_draws_glyphs_with_those_commands_alone(self):
        """No path of a written wheel uses an arc or any command but M, L, C and Z."""
        for golden in (J2000_JSON_FIVE, SYNASTRY_FIVE):
            root = ElementTree.fromstring(draw(golden)[0])
            for path in root.iter(SVG + "path"):
                self.assertTrue(re.match("^[MLCZ0-9. -]+$", path.get("d")), path.get("d"))

    def test_the_glyph_sheet_draws_all_29_with_their_names(self):
        """--glyph-sheet draws each of the 29 large and again at the size a wheel uses, with
        its name under it."""
        with tempfile.TemporaryDirectory() as folder:
            out = os.path.join(folder, "glyphs.svg")
            code, text = WHEEL.run(["--glyph-sheet", out])
            self.assertEqual(code, 0, text)
            with open(out, "rb") as handle:
                data = handle.read()
        root = ElementTree.fromstring(data)
        wanted = list(SIGN_ORDER + TWELVE + FIVE)
        drawn = [group.get("data-glyph") for group in root.iter(SVG + "g")
                 if group.get("class") == "glyph"]
        self.assertEqual(drawn, [name for name in wanted for _ in range(2)])
        names = [element.text for element in root.iter(SVG + "text")]
        for name in wanted:
            self.assertIn(name, names)
        self.assertEqual(text.splitlines()[1], "Glyph sheet: 29 glyphs")
        self.assertEqual(text.splitlines()[2:], wanted)
        self.assertEqual(hashlib.sha256(data).hexdigest(), PINS["Glyph sheet"])


class SameBytesTests(unittest.TestCase):
    """Tests 11 and 12: the same bytes on every run and system, and nothing of the machine."""

    def sources(self):
        """Yield every drawing a fixture makes: its label, golden and options."""
        for label, golden, number in SINGLES:
            yield label, golden, options_for(number)
        for label, golden in BIWHEELS:
            yield label, golden, ()

    def test_two_runs_give_equal_files(self):
        """A second run of the script on the same export writes the same bytes."""
        for label, golden, options in self.sources():
            with self.subTest(fixture=label):
                with tempfile.TemporaryDirectory() as folder:
                    out = os.path.join(folder, "again.svg")
                    code, text = WHEEL.run([golden_path(golden), out] + list(options))
                    self.assertEqual(code, 0, text)
                    with open(out, "rb") as handle:
                        self.assertEqual(handle.read(), draw(golden, *options)[0])

    def test_every_svg_is_the_pinned_one(self):
        """Each fixture's SVG has the SHA-256 pinned in this file, so every system must
        write the same bytes."""
        found = {}
        for label, golden, options in self.sources():
            found[label] = hashlib.sha256(draw(golden, *options)[0]).hexdigest()
        found["Glyph sheet"] = PINS["Glyph sheet"]
        self.assertEqual(found, PINS)

    def test_the_svg_is_plain_text_with_line_feeds_and_fixed_decimals(self):
        """An SVG is UTF-8 without a byte order mark, its lines end with a line feed alone,
        and every coordinate has two decimals."""
        for label, golden, options in self.sources():
            data = draw(golden, *options)[0]
            self.assertTrue(data.startswith(b"<svg xmlns="), label)
            self.assertTrue(data.endswith(b"</svg>\n"), label)
            self.assertNotIn(b"\r", data, label)
            text = data.decode("utf-8")
            for value in re.findall(" (?:x|y|x1|y1|x2|y2|cx|cy|r)=\"([^\"]*)\"", text):
                self.assertTrue(re.match("^-?\\d+\\.\\d\\d$", value), value)
            for value in re.findall(" data-longitude=\"([^\"]*)\"", text):
                self.assertTrue(re.match("^\\d+\\.\\d{4}$", value), value)

    def test_nothing_private_or_local_is_in_the_svg(self):
        """An SVG holds no date of today, no path and no name of the machine or its user."""
        today = datetime.date.today()
        dates = set()
        for day in (today, today - datetime.timedelta(days=1)):
            dates.update((day.strftime("%Y-%m-%d"), day.strftime("%Y%m%d"),
                          day.strftime("%Y/%m/%d"), day.strftime("%d/%m/%Y"),
                          day.strftime("%m/%d/%Y"), day.strftime("%d.%m.%Y")))
        places = set()
        for path in (REPOSITORY, HERE, os.path.dirname(SCRIPT), tempfile.gettempdir(),
                     os.path.expanduser("~"), os.getcwd()):
            places.update((path, path.replace("\\", "/"), path.replace("/", "\\")))
        names = set(name for name in (platform.node(), self.user()) if len(name) > 2)
        for label, golden, options in self.sources():
            with self.subTest(fixture=label):
                text = draw(golden, *options)[0].decode("utf-8")
                for date in dates:
                    self.assertNotIn(date, text)
                for place in places:
                    self.assertNotIn(place.lower(), text.lower())
                for name in names:
                    self.assertNotIn(name.lower(), text.lower())
                self.assertNotIn("\\", text)
                self.assertIsNone(re.search("(?<![A-Za-z])[A-Za-z]:[\\\\/]", text))
                self.assertEqual(text.count("://"), 1)
                self.assertNotIn("<!--", text)
                self.assertNotIn("<desc", text)
                self.assertNotIn("<metadata", text)

    def user(self):
        """Return the name of the user running the tests, or nothing when it is unknown."""
        try:
            return getpass.getuser()
        except Exception:
            return ""


@unittest.skipIf(importlib.util.find_spec("reportlab") is None,
                 "ReportLab is not installed: the PDF output cannot be tested")
class PdfTests(unittest.TestCase):
    """Test 13: the PDF page."""

    def test_a_pdf_is_one_page_and_the_same_bytes_twice(self):
        """A wheel, a bi-wheel and the glyph sheet written as PDF each begin %PDF-, hold one
        page, carry no date of today, and are the same bytes on a second run."""
        today = datetime.date.today().strftime("%Y%m%d").encode("ascii")
        with tempfile.TemporaryDirectory() as folder:
            cases = (("wheel", [golden_path(J2000_JSON_FIVE)]),
                     ("biwheel", [golden_path(SYNASTRY)]),
                     ("glyphs", ["--glyph-sheet"]))
            for name, arguments in cases:
                with self.subTest(pdf=name):
                    files = []
                    for run in ("one", "two"):
                        out = os.path.join(folder, "%s-%s.pdf" % (name, run))
                        code, text = WHEEL.run(arguments + [out])
                        self.assertEqual(code, 0, text)
                        with open(out, "rb") as handle:
                            files.append(handle.read())
                    self.assertTrue(files[0].startswith(b"%PDF-"))
                    self.assertEqual(len(re.findall(b"/Type\\s*/Page(?![s])", files[0])), 1)
                    self.assertEqual(files[0], files[1])
                    self.assertNotIn(today, files[0])
                    self.assertIn(b"/Helvetica", files[0])

    def test_a_pdf_is_refused_as_an_svg_is(self):
        """A refusal with a PDF output leaves no file either."""
        with tempfile.TemporaryDirectory() as folder:
            out = os.path.join(folder, "wheel.pdf")
            refused(self, [golden_path(NO_CHART), out], ("holds no chart",))
            self.assertEqual(os.listdir(folder), [])


class Recorder:
    """A stand-in for a ReportLab canvas: it keeps the order of the calls place() makes and
    every measure it is handed, so the tests of place() need no ReportLab."""

    def __init__(self):
        """Start with nothing recorded."""
        self.calls = []
        self.extents = []
        self.sizes = []
        self.font = None

    def saveState(self):
        """Record the call."""
        self.calls.append("saveState")

    def restoreState(self):
        """Record the call."""
        self.calls.append("restoreState")

    def setLineCap(self, value):
        """Record the call."""
        self.calls.append("setLineCap")

    def setLineJoin(self, value):
        """Record the call."""
        self.calls.append("setLineJoin")

    def setStrokeColorRGB(self, red, green, blue):
        """Record the call."""
        self.calls.append("setStrokeColorRGB")

    def setFillColorRGB(self, red, green, blue):
        """Record the call."""
        self.calls.append("setFillColorRGB")

    def setLineWidth(self, width):
        """Keep a line's width."""
        self.calls.append("setLineWidth")
        self.sizes.append(width)

    def setDash(self, array=(), phase=0):
        """Keep a dash's parts."""
        self.calls.append("setDash")
        self.sizes.extend(array)

    def setFont(self, name, size):
        """Keep the font for the text that follows."""
        self.calls.append("setFont")
        self.font = (name, size)
        self.sizes.append(size)

    def line(self, x1, y1, x2, y2):
        """Keep a line's two ends."""
        self.calls.append("line")
        self.extents.append((min(x1, x2), min(y1, y2), max(x1, x2), max(y1, y2)))

    def circle(self, x, y, radius, stroke=1, fill=0):
        """Keep a circle's box."""
        self.calls.append("circle")
        self.sizes.append(radius)
        self.extents.append((x - radius, y - radius, x + radius, y + radius))

    def beginPath(self):
        """Hand out a path that keeps its points here."""
        return RecorderPath()

    def drawPath(self, outline, stroke=1, fill=0):
        """Keep the box of a path's points, control points included."""
        self.calls.append("drawPath")
        xs = outline.points[0::2]
        ys = outline.points[1::2]
        self.extents.append((min(xs), min(ys), max(xs), max(ys)))

    def text(self, x, y, string, anchor):
        """Keep a text's box: its width by Helvetica's own measures, as the script reckons it."""
        name, size = self.font
        width = WHEEL.text_width(string, size, name.endswith("Bold"))
        left = {"start": x, "end": x - width}.get(anchor, x - width / 2.0)
        self.extents.append((left, y, left + width, y + 0.72 * size))

    def drawString(self, x, y, string):
        """Keep a text that starts at a point."""
        self.calls.append("drawString")
        self.text(x, y, string, "start")

    def drawRightString(self, x, y, string):
        """Keep a text that ends at a point."""
        self.calls.append("drawRightString")
        self.text(x, y, string, "end")

    def drawCentredString(self, x, y, string):
        """Keep a text centred on a point."""
        self.calls.append("drawCentredString")
        self.text(x, y, string, "middle")


class RecorderPath:
    """The path a Recorder hands out: the numbers of its commands, in order."""

    def __init__(self):
        """Start with no point."""
        self.points = []

    def moveTo(self, x, y):
        """Keep a point."""
        self.points.extend((x, y))

    def lineTo(self, x, y):
        """Keep a point."""
        self.points.extend((x, y))

    def curveTo(self, x1, y1, x2, y2, x3, y3):
        """Keep a curve's three points."""
        self.points.extend((x1, y1, x2, y2, x3, y3))

    def close(self):
        """A closed path adds no point."""


class PlacingTests(unittest.TestCase):
    """Test 14: the two functions another program calls, wheel_of and place."""

    def test_wheel_of_gives_the_drawing_and_the_table_the_command_gives(self):
        """wheel_of returns the drawing the command writes and the lines it prints after
        "Wrote ...", for a chart, a named chart of several, a bi-wheel and --no-name."""
        cases = ((J2000_JSON_FIVE, None, True), (HARTWELL, None, False), (SYNASTRY, None, True),
                 (SYNASTRY, 2, True), (ELECTION_TWO, 1, True), (COMPOSITE, None, False))
        for golden, number, named in cases:
            with self.subTest(golden=golden, chart=number, named=named):
                options = options_for(number) + (() if named else ("--no-name",))
                data, text = draw(golden, *options)
                drawing, lines = WHEEL.wheel_of(golden_path(golden), chart=number,
                                                show_name=named)
                self.assertEqual(WHEEL.to_svg(drawing), data)
                self.assertEqual(lines, text.splitlines()[1:])
                self.assertEqual((drawing.width, drawing.height), (1000.0, 1294.0))

    def test_wheel_of_raises_stop_where_the_command_stops(self):
        """Where the command prints its STOP line wheel_of raises Stop with the same words:
        several charts and none named, a chart out of range, an export with no chart."""
        cases = ((ELECTION_THREE, None, "holds 3 charts; choose one with --chart N"),
                 (SYNASTRY, 3, "--chart 3 is out of range"),
                 (NO_CHART, None, "holds no chart"))
        with tempfile.TemporaryDirectory() as folder:
            for golden, number, words in cases:
                with self.subTest(golden=golden, chart=number):
                    with self.assertRaises(WHEEL.Stop) as caught:
                        WHEEL.wheel_of(golden_path(golden), chart=number)
                    self.assertIn(words, str(caught.exception))
                    out = os.path.join(folder, "wheel.svg")
                    code, text = WHEEL.run([golden_path(golden), out]
                                           + list(options_for(number)))
                    self.assertEqual(code, 1)
                    self.assertEqual(text, "STOP: %s\n" % caught.exception)
            self.assertEqual(os.listdir(folder), [])

    def test_place_keeps_every_shape_inside_its_rectangle(self):
        """Placed at any corner and width, every line, circle, path and text of a wheel lies
        inside the rectangle that width gives, and the white background is the rectangle."""
        for golden in (J2000_JSON_FIVE, SYNASTRY_FIVE):
            drawing = WHEEL.wheel_of(golden_path(golden))[0]
            for x, y_top, width in ((0.0, 792.0, 612.0), (54.0, 738.0, 504.0),
                                    (300.5, 480.25, 120.0)):
                with self.subTest(golden=golden, x=x, y_top=y_top, width=width):
                    page = Recorder()
                    WHEEL.place(page, drawing, x, y_top, width)
                    height = width * drawing.height / drawing.width
                    self.assertGreater(len(page.extents), 300)
                    for left, bottom, right, top in page.extents:
                        self.assertGreaterEqual(left, x - TOLERANCE)
                        self.assertLessEqual(right, x + width + TOLERANCE)
                        self.assertGreaterEqual(bottom, y_top - height - TOLERANCE)
                        self.assertLessEqual(top, y_top + TOLERANCE)
                    for found, wanted in zip(page.extents[0],
                                             (x, y_top - height, x + width, y_top)):
                        self.assertAlmostEqual(found, wanted, places=6)

    def test_place_moves_and_scales_the_whole_drawing(self):
        """Twice the width doubles every distance from the corner, every line width, radius
        and font size; another corner moves every point by the same step and no size."""
        drawing = WHEEL.wheel_of(golden_path(SYNASTRY))[0]
        base, wide, moved = Recorder(), Recorder(), Recorder()
        WHEEL.place(base, drawing, 0.0, 0.0, 250.0)
        WHEEL.place(wide, drawing, 0.0, 0.0, 500.0)
        WHEEL.place(moved, drawing, 36.0, 700.0, 250.0)
        self.assertEqual(base.calls, wide.calls)
        self.assertEqual(base.calls, moved.calls)
        for one, two in zip(base.sizes, wide.sizes):
            self.assertAlmostEqual(two, 2.0 * one, places=6)
        self.assertEqual(base.sizes, moved.sizes)
        for one, two, three in zip(base.extents, wide.extents, moved.extents):
            for index in range(4):
                self.assertAlmostEqual(two[index], 2.0 * one[index], places=6)
                self.assertAlmostEqual(three[index], one[index] + (36.0, 700.0)[index % 2],
                                       places=6)

    def test_place_draws_inside_one_saved_state(self):
        """place saves the canvas's state before its first mark and restores it after its
        last, once each."""
        page = Recorder()
        WHEEL.place(page, WHEEL.wheel_of(golden_path(J2000_JSON))[0], 54.0, 738.0, 504.0)
        self.assertEqual(page.calls[0], "saveState")
        self.assertEqual(page.calls[-1], "restoreState")
        self.assertEqual(page.calls.count("saveState"), 1)
        self.assertEqual(page.calls.count("restoreState"), 1)


@unittest.skipIf(importlib.util.find_spec("reportlab") is None,
                 "ReportLab is not installed: placing on a real page cannot be tested")
class PlacingOnAPageTests(unittest.TestCase):
    """Test 14 on a ReportLab canvas."""

    def test_place_at_the_pages_own_corner_and_width_gives_the_page_to_pdf_gives(self):
        """A canvas made as to_pdf makes its own, with the wheel placed at the page's top-left
        corner and the page's width, saves the bytes to_pdf returns and the command writes."""
        from reportlab.pdfgen import canvas
        for golden in (J2000_JSON_FIVE, SYNASTRY):
            with self.subTest(golden=golden):
                drawing = WHEEL.wheel_of(golden_path(golden))[0]
                buffer = io.BytesIO()
                page = canvas.Canvas(buffer, pagesize=(WHEEL.PAGE_WIDTH, WHEEL.PAGE_HEIGHT),
                                     invariant=1)
                page.setTitle("Chart wheel")
                page.setCreator("%s %s" % (WHEEL.SCRIPT_NAME, WHEEL.__version__))
                WHEEL.place(page, drawing, 0.0, WHEEL.PAGE_HEIGHT, WHEEL.PAGE_WIDTH)
                page.showPage()
                page.save()
                self.assertEqual(buffer.getvalue(), WHEEL.to_pdf(drawing))
                self.assertEqual(buffer.getvalue(), draw(golden, extension=".pdf")[0])

    def test_place_leaves_the_canvas_as_it_found_it(self):
        """After place the canvas holds the font, line width, cap, join and colours it held
        before, its stack of saved states is as deep, and the page's own text that follows is
        written outside the wheel's saved state."""
        from reportlab.pdfgen import canvas
        drawing = WHEEL.wheel_of(golden_path(SYNASTRY_FIVE))[0]
        buffer = io.BytesIO()
        page = canvas.Canvas(buffer, pagesize=(612.0, 792.0), invariant=1, pageCompression=0)
        page.setFont("Times-Roman", 7.0)
        page.setLineWidth(3.0)
        page.setLineCap(2)
        page.setLineJoin(2)
        page.setFillColorRGB(0.1, 0.2, 0.3)
        page.setStrokeColorRGB(0.4, 0.5, 0.6)
        before = dict((name, repr(getattr(page, name, None)))
                      for name in page.STATE_ATTRIBUTES)
        depth = len(page.state_stack)
        WHEEL.place(page, drawing, 54.0, 738.0, 504.0)
        after = dict((name, repr(getattr(page, name, None))) for name in page.STATE_ATTRIBUTES)
        self.assertEqual(after, before)
        self.assertEqual(len(page.state_stack), depth)
        self.assertEqual((page._fontname, page._fontsize, page._lineWidth),
                         ("Times-Roman", 7.0, 3.0))
        page.drawString(54.0, 30.0, "the page's own footer")
        page.showPage()
        page.save()
        lines = buffer.getvalue().split(b"\n")
        self.assertEqual(lines.count(b"q"), 1)
        self.assertEqual(lines.count(b"Q"), 1)
        footer = [index for index, line in enumerate(lines) if b"the page's own footer" in line]
        self.assertEqual(len(footer), 1)
        self.assertGreater(footer[0], lines.index(b"Q"))


if __name__ == "__main__":
    unittest.main()
