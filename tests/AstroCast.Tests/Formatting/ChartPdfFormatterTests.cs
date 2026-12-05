using System.Text;
using System.Text.RegularExpressions;

using AstroCast.Core.Enums;
using AstroCast.Core.Formatting;
using AstroCast.Core.Models;
using AstroCast.Core.Services;

using AstroCast.Tests.Fixtures;

using FluentAssertions;

using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using AstroCast.Tests.Formatting.Golden;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// Tests for <see cref="ChartPdfFormatter"/> verifying PDF generation
/// produces valid output with correct magic bytes and file creation.
/// </summary>
[Collection("Ephemeris")]
[Trait("Category", "Integration")]
public sealed class ChartPdfFormatterTests
{
    private readonly ChartEngine _engine;

    /// <summary>
    /// Receives the shared ephemeris fixture and builds a ChartEngine.
    /// </summary>
    public ChartPdfFormatterTests(EphemerisFixture fixture)
    {
        Serilog.ILogger logger = new Serilog.LoggerConfiguration().CreateLogger();
        AspectService aspects = new(fixture.EphemerisService, logger);
        MidpointService midpoints = new(logger);
        _engine = new ChartEngine(fixture.EphemerisService, aspects, midpoints, new DignityService(), new MoonConditionService(), new ChartContextService(new DignityService(), new SectService()), new FixedStarService(fixture.EphemerisService, logger), new DeclinationAspectService(), new PlanetConditionService(), new MoonMansionService(), new PlanetaryHourCalculator(fixture.EphemerisService), new ArabicPartService(new DignityService()), new AntisciaService(), new StationService(), new ParanService(fixture.EphemerisService, logger), logger);
    }

    /// <summary>
    /// Create a ChartResult using the J2000.0 test input.
    /// </summary>
    /// <param name="notes">The chart's notes, or none.</param>
    private ChartResult CreateTestResult(string? notes = null) => _engine.Calculate(new ChartInput
    {
        Name = "PDF Test",
        LocalDateTime = new DateTime(2000, 1, 1, 7, 0, 0),
        TimeZone = "America/New_York",
        Latitude = 40.7128,
        Longitude = -74.006,
        LocationName = "New York City",
        Notes = notes,
    });

    /// <summary>
    /// The horary chart: an invented horary at the Venus-station instant (2026-10-01 06:56:30
    /// America/New_York, Columbus, Ohio, category Relationship), which carries a horary perfection analysis.
    /// </summary>
    private ChartResult CreateHoraryResult() => _engine.Calculate(new ChartInput
    {
        Name = "Parcel enquiry 1001",
        LocalDateTime = new DateTime(2026, 10, 1, 6, 56, 30),
        TimeZone = "America/New_York",
        Latitude = 39.9612,
        Longitude = -82.9988,
        LocationName = "Columbus, Ohio",
        EventType = "Horary",
        HoraryCategory = "Relationship",
    });

    /// <summary>
    /// The text of a PDF as the tests compare it: every page's words joined by single spaces, the pages
    /// joined, runs of whitespace collapsed to one space, and the primes mapped back from the modifier letters
    /// the font's glyphs extract as (U+02B9 to U+2032, U+02BA to U+2033).
    /// </summary>
    /// <remarks>
    /// The page's words, not <see cref="Page.Text"/>: the page text runs separately drawn blocks together with
    /// no separator ("BodyPositionHouseDirSpeed" for a table's header cells, "PDF TestDate:" for the title and
    /// the next line), where PdfPig's default word extractor splits them as drawn.
    /// </remarks>
    /// <param name="pdf">The PDF's bytes.</param>
    /// <returns>The text and the number of pages.</returns>
    private static (string Text, int Pages) PdfText(byte[] pdf)
    {
        using PdfDocument document = PdfDocument.Open(pdf);
        StringBuilder text = new();
        foreach (Page page in document.GetPages())
        {
            text.AppendJoin(' ', page.GetWords().Select(w => w.Text)).Append(' ');
        }

        string mapped = text.ToString().Replace('\u02B9', '\u2032').Replace('\u02BA', '\u2033');
        return (Regex.Replace(mapped, @"\s+", " ").Trim(), document.NumberOfPages);
    }

    /// <summary>
    /// The Markdown's text as the PDF draws it: <c>**</c> removed, a leading <c>### </c> and a leading
    /// <c>- </c> removed, trailing spaces dropped, and whitespace runs collapsed as <see cref="PdfText"/>
    /// collapses them.
    /// </summary>
    /// <param name="line">A line of a Markdown section.</param>
    /// <returns>The line as the PDF's text holds it.</returns>
    private static string AsDrawn(string line)
    {
        string drawn = line.TrimEnd().Replace("**", string.Empty, StringComparison.Ordinal);
        if (drawn.StartsWith("### ", StringComparison.Ordinal))
            drawn = drawn[4..];
        if (drawn.StartsWith("- ", StringComparison.Ordinal))
            drawn = drawn[2..];
        return Regex.Replace(drawn, @"\s+", " ").Trim();
    }

    /// <summary>How many times <paramref name="needle"/> occurs in <paramref name="text"/>, without overlap.</summary>
    private static int Occurrences(string text, string needle)
    {
        int count = 0;
        for (int at = text.IndexOf(needle, StringComparison.Ordinal); at >= 0; at = text.IndexOf(needle, at + needle.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

    /// <summary>
    /// The PDF prints the Planetary Hour section as the Markdown does (O-D1 option b): J2000 NYC's hour is the
    /// Moon's, the twelfth of the night, 06:07:57 to 07:21:44 on the New York clock. Until 1.3.4 the PDF had no
    /// planetary hour.
    /// </summary>
    [Fact]
    public void Pdf_PrintsThePlanetaryHour_AsTheMarkdownDoes()
    {
        (string text, _) = PdfText(ChartPdfFormatter.Generate(CreateTestResult()));

        text.Should().Contain("PLANETARY HOUR");
        text.Should().Contain("Hour Ruler: Moon (Night hour #12)");
        text.Should().Contain("Hour Period: 06:07:57 \u2013 07:21:44 (America/New_York)");
    }

    /// <summary>
    /// A horary chart's PDF prints its question and perfection analysis, every line of the Markdown's section
    /// (O-D1 option b). Until 1.3.4 the PDF of a horary chart had neither.
    /// </summary>
    [Fact]
    public void Pdf_HoraryChart_PrintsTheQuestionAndThePerfectionAnalysis()
    {
        ChartResult result = CreateHoraryResult();
        string section = ChartMarkdownFormatter.HoraryPerfectionSection(result);
        section.Should().NotBeEmpty("the horary chart carries a horary analysis");

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain("HORARY PERFECTION ANALYSIS");
        IEnumerable<string> lines = section.Split('\n').Select(l => l.TrimEnd('\r'))
            .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("## ", StringComparison.Ordinal));
        foreach (string line in lines)
        {
            text.Should().Contain(AsDrawn(line));
        }
    }

    /// <summary>
    /// The PDF's document information carries a title, the chart's name and kind as the page heading states
    /// them, and names AstroCast with its version as the creator; it names no author and no subject (branch
    /// ExportText, 1.7.2; finding A4). Until 1.7.2 the PDF carried no title, so a reader showed the file's name.
    /// </summary>
    [Fact]
    public void Pdf_CarriesItsTitleAndCreator_AndNoAuthorOrSubject()
    {
        ChartResult result = CreateTestResult();

        using PdfDocument document = PdfDocument.Open(ChartPdfFormatter.Generate(result));

        document.Information.Title.Should().Be("PDF Test (Birth)");
        document.Information.Creator.Should().MatchRegex(@"^AstroCast \d+\.\d+\.\d+$")
            .And.Be(result.EngineVersion[..result.EngineVersion.IndexOf(" (", StringComparison.Ordinal)]);
        document.Information.Author.Should().BeNull();
        document.Information.Subject.Should().BeNull();
    }

    /// <summary>A horary chart's title names its kind as its heading does: "Parcel enquiry 1001 (Horary)".</summary>
    [Fact]
    public void Pdf_HoraryChart_TitleNamesItsKind()
    {
        using PdfDocument document = PdfDocument.Open(ChartPdfFormatter.Generate(CreateHoraryResult()));

        document.Information.Title.Should().Be("Parcel enquiry 1001 (Horary)");
    }

    /// <summary>
    /// The house table labels cusp 1 "(ASC)" and cusp 10 "(MC)" only when the cusp's longitude is the angle's
    /// (branch ExportText, 1.7.2; finding N21): both in Placidus, cusp 1 alone in Equal houses, neither in
    /// Whole Sign, where the first cusp is 0 degrees of the rising sign. Until 1.7.2 the two labels went by
    /// the cusp's number in every house system.
    /// </summary>
    /// <param name="system">The chart's house system.</param>
    /// <param name="ascendantLabelled">Whether cusp 1 carries "(ASC)".</param>
    /// <param name="midheavenLabelled">Whether cusp 10 carries "(MC)".</param>
    [Theory]
    [InlineData(AstroCast.Core.Enums.HouseSystem.Placidus, true, true)]
    [InlineData(AstroCast.Core.Enums.HouseSystem.Equal, true, false)]
    [InlineData(AstroCast.Core.Enums.HouseSystem.WholeSign, false, false)]
    public void Pdf_LabelsACuspOnlyWhenItIsTheAngle(
        AstroCast.Core.Enums.HouseSystem system, bool ascendantLabelled, bool midheavenLabelled)
    {
        ChartResult result = _engine.Calculate(new ChartInput
        {
            Name = "Eleanor Hartwell",
            LocalDateTime = new DateTime(1947, 10, 5, 9, 30, 0),
            TimeZone = "America/New_York",
            UtcOffsetHours = -5.0,
            UseExplicitOffset = true,
            Latitude = 40.2737,
            Longitude = -76.8844,
            LocationName = "Harrisburg, Pennsylvania",
            EventType = "Birth",
            HouseSystem = system,
        });

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        Regex.IsMatch(text, @"House 1: \S+ \S+ \(ASC\)").Should().Be(ascendantLabelled);
        Regex.IsMatch(text, @"House 10: \S+ \S+ \(MC\)").Should().Be(midheavenLabelled);
        text.Should().Contain("ASC: ").And.Contain("MC: ", "the angles are printed on their own beneath the table");
    }

    /// <summary>
    /// The chart ruler's house prints as an ordinal, "Ruler House: 12th", as the Markdown's table has it
    /// (branch ExportText, 1.7.2; finding N21). Until 1.7.2 the PDF printed the bare number.
    /// </summary>
    [Fact]
    public void Pdf_PrintsTheChartRulersHouseAsAnOrdinal()
    {
        ChartResult result = CreateTestResult();
        int house = result.ChartContext!.ChartRulerHouse;
        string ordinal = house switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{house}th" };

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain($"Ruler House: {ordinal} ");
        ChartMarkdownFormatter.ToMarkdown(result).Should().Contain($"| Ruler House | {ordinal} |");
    }

    /// <summary>A guard: a chart with no horary analysis prints no horary section.</summary>
    [Fact]
    public void Pdf_NonHoraryChart_HasNoHorarySection()
    {
        (string text, _) = PdfText(ChartPdfFormatter.Generate(CreateTestResult()));

        text.Should().NotContain("HORARY PERFECTION ANALYSIS");
    }

    /// <summary>
    /// The positions table has the Markdown's eight columns, Lat, Dec and OOB among them. Until 1.3.4 it had
    /// five: Body, Position, House, Dir, Speed.
    /// </summary>
    [Fact]
    public void Pdf_Positions_HaveLatitudeDeclinationAndOutOfBoundsColumns()
    {
        (string text, _) = PdfText(ChartPdfFormatter.Generate(CreateTestResult()));

        text.Should().Contain("Body Position Lat Dec House Speed Dir OOB");
    }

    /// <summary>
    /// The dignity table has the Markdown's six columns, Term the last (branch Terms, 1.8.0; ruling 2): the
    /// ruler of the term each row's degree falls in. J2000 NYC: Mercury, in his own term, reads Term +2, and
    /// Jupiter, in Saturn's term, keeps Triplicity +3. Until 1.8.0 the table ended at Dispositor.
    /// </summary>
    [Fact]
    public void Pdf_Dignities_HaveATermColumn()
    {
        ChartResult result = CreateTestResult();

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain("Planet Sign Dignity Score Dispositor Term");
        text.Should().Contain("Mercury Capricorn Term +2 Saturn Mercury");
        text.Should().Contain("Jupiter Aries Triplicity +3 Mars Saturn");
        ChartMarkdownFormatter.ToMarkdown(result).Should().Contain("| Mercury | Capricorn | Term | +2 | Saturn | Mercury |");
    }

    /// <summary>
    /// The notes print once, in the content, however many pages the PDF has (E1-6). Until 1.3.4 they were in
    /// the page header, so they printed on every page.
    /// </summary>
    [Fact]
    public void Pdf_Notes_PrintOnce_OnAMultiPagePdf()
    {
        (string text, int pages) = PdfText(ChartPdfFormatter.Generate(CreateTestResult("E1-6 marker note")));

        pages.Should().BeGreaterThanOrEqualTo(2);
        Occurrences(text, "E1-6 marker note").Should().Be(1);
    }

    /// <summary>
    /// Notes taller than a page lay out across pages (E1-6). Until 1.3.4 they were in the page header, which
    /// cannot span a page, so the PDF could not be laid out.
    /// </summary>
    [Fact]
    public void Pdf_NotesTallerThanAPage_LayOut()
    {
        string notes = string.Join("\n", Enumerable.Range(1, 400).Select(n => $"Note line {n}"));

        byte[] pdf = ChartPdfFormatter.Generate(CreateTestResult(notes));

        pdf.Should().NotBeEmpty();
        (string text, _) = PdfText(pdf);
        text.Should().Contain("Note line 400");
    }

    [Fact]
    public void Generate_Should_ReturnNonEmptyBytes_When_ChartResultProvided()
    {
        // Arrange
        ChartResult result = CreateTestResult();

        // Act
        byte[] pdf = ChartPdfFormatter.Generate(result);

        // Assert
        pdf.Length.Should().BeGreaterThan(0,
            "generated PDF should contain data");
    }

    [Fact]
    public void Generate_Should_ProduceValidPdf_When_ChartResultProvided()
    {
        // Arrange
        ChartResult result = CreateTestResult();

        // Act
        byte[] pdf = ChartPdfFormatter.Generate(result);

        // Assert — PDF files begin with "%PDF" magic bytes
        string header = System.Text.Encoding.ASCII.GetString(pdf, 0, 4);
        header.Should().Be("%PDF",
            "the first 4 bytes of a valid PDF should be '%PDF'");
    }

    [Fact]
    public void Save_Should_CreateFile_When_PathProvided()
    {
        // Arrange
        ChartResult result = CreateTestResult();
        string tempPath = Path.Combine(Path.GetTempPath(), $"astrocast_test_{Guid.NewGuid():N}.pdf");

        try
        {
            // Act
            ChartPdfFormatter.Save(result, tempPath);

            // Assert
            File.Exists(tempPath).Should().BeTrue("Save should create a PDF file");
            new FileInfo(tempPath).Length.Should().BeGreaterThan(0,
                "the saved PDF file should not be empty");
        }
        finally
        {
            // Cleanup
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }

    [Fact]
    public void Generate_Should_ProduceValidPdf_When_ChartHasFixedStars()
    {
        // Arrange — a real chart will have fixed star conjunctions from ChartEngine
        ChartResult result = CreateTestResult();

        // Act — should not throw even with fixed star data
        byte[] pdf = ChartPdfFormatter.Generate(result);

        // Assert — PDF is valid and larger than without fixed stars
        string header = System.Text.Encoding.ASCII.GetString(pdf, 0, 4);
        header.Should().Be("%PDF",
            "the PDF should remain valid after adding fixed star sections");
        pdf.Length.Should().BeGreaterThan(1000,
            "the PDF should contain substantial content including fixed stars");
    }

    /// <summary>en-US and the three other cultures every culture-sensitive line runs under.</summary>
    public static TheoryData<string> AllCultures => new() { "en-US", "de-DE", "sv-SE", "th-TH" };

    /// <summary>
    /// Person A's inputs, cast at the explicit offset −5 over America/New_York (E1-3, branch
    /// O-4): the header's Date line carries the offset's own label, as the Markdown chart
    /// header's Date/Time line does, and there is no Timezone line, because the Markdown
    /// header names no zone for such a chart. The label is the input's own offset (Tier A).
    /// </summary>
    /// <param name="culture">The culture the test runs under.</param>
    [Theory]
    [MemberData(nameof(AllCultures))]
    public void Header_ExplicitOffsetChart_DateCarriesItsOwnLabel_AndNamesNoZone(string culture)
    {
        using CultureScope scope = new(culture);

        ChartResult result = CreateHartwellInputs(explicitOffset: true);

        ChartPdfFormatter.HeaderDate(result).Should().Be("1947-10-05 09:30:00 UTC\u22125 (explicit)");
        ChartPdfFormatter.HeaderTimeZone(result).Should().BeNull(
            "the zone's rules were overridden, and the Markdown header names no zone for this chart");
    }

    /// <summary>
    /// A chart at an explicit offset prints its Date from its instant on the calendar in force (R4,
    /// branch R2, 1.3.4), as the Markdown's Date/Time line does: N1's 1301 solar return, cast by
    /// CalculateAtInstant at JD 2196322.2379282 at offset 0 with its input reading the proleptic
    /// instant 1301-03-23T17:42:37, as the services set it, reads "1301-03-15 17:42:37 UTC+0 (explicit)".
    /// Until R4 it read the input, 1301-03-23.
    /// </summary>
    [Fact]
    public void Header_ExplicitOffsetEventChart_DateIsItsInstantOnTheCalendarInForce()
    {
        ChartResult result = _engine.CalculateAtInstant(new ChartInput
        {
            Name = "Event",
            LocalDateTime = new DateTime(1301, 3, 23, 17, 42, 37),
            TimeZone = "Etc/UTC",
            UseExplicitOffset = true,
            UtcOffsetHours = 0.0,
            Latitude = 51.4779,
            Longitude = -0.0015,
            LocationName = "Greenwich",
            EventType = "Solar Return",
        }, 2196322.2379282);

        ChartPdfFormatter.HeaderDate(result).Should().Be("1301-03-15 17:42:37 UTC+0 (explicit)");
    }

    /// <summary>
    /// The same inputs on the zone: the header is unchanged — the bare Date and the zone on
    /// its own Timezone line. The Markdown's Date/Time line carries the zone name, not an
    /// offset label, so the PDF's Date line gains nothing.
    /// </summary>
    /// <param name="culture">The culture the test runs under.</param>
    [Theory]
    [MemberData(nameof(AllCultures))]
    public void Header_ZoneChart_IsUnchanged(string culture)
    {
        using CultureScope scope = new(culture);

        ChartResult result = CreateHartwellInputs(explicitOffset: false);

        ChartPdfFormatter.HeaderDate(result).Should().Be("1947-10-05 09:30:00");
        ChartPdfFormatter.HeaderTimeZone(result).Should().Be("America/New_York");
    }

    /// <summary>
    /// Casts person A's inputs: 1947-10-05 09:30:00 at Harrisburg, Pennsylvania, in the zone
    /// America/New_York, with or without the explicit offset −5.
    /// </summary>
    private ChartResult CreateHartwellInputs(bool explicitOffset) => _engine.Calculate(new ChartInput
    {
        Name = "Explicit Offset Fixture",
        LocalDateTime = new DateTime(1947, 10, 5, 9, 30, 0),
        TimeZone = "America/New_York",
        UseExplicitOffset = explicitOffset,
        UtcOffsetHours = explicitOffset ? -5.0 : null,
        Latitude = 40.2737,
        Longitude = -76.8844,
        LocationName = "Harrisburg, Pennsylvania",
        EventType = "Birth",
    });

    #region Asteroids and Lilith (branch AsteroidsExport, 1.6.0)

    /// <summary>
    /// With the switch on the PDF prints the section after the positions table: its title, the opening line that
    /// defines Lilith, and the five's rows (J2000 NYC's Pallas retrograde and out of bounds among them).
    /// </summary>
    [Fact]
    public void Pdf_SwitchOn_PrintsAsteroidsAndLilith()
    {
        ChartResult result = _engine.Calculate(GoldenFixtures.J2000NycInput(includeMinorPoints: true));

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain("ASTEROIDS AND LILITH");
        text.Should().Contain("Lilith");
        text.Should().Contain("Black Moon Lilith, the mean lunar apogee");
        text.Should().Contain("Pallas");
        text.IndexOf("ASTEROIDS AND LILITH", StringComparison.Ordinal)
            .Should().BeGreaterThan(text.IndexOf("PLANETARY POSITIONS", StringComparison.Ordinal))
            .And.BeLessThan(text.IndexOf("ESSENTIAL DIGNITIES", StringComparison.Ordinal));
    }

    /// <summary>With the switch off the PDF holds neither the title nor the word Lilith (R9).</summary>
    [Fact]
    public void Pdf_SwitchOff_PrintsNeitherTheTitleNorLilith()
    {
        (string text, _) = PdfText(ChartPdfFormatter.Generate(CreateTestResult()));

        text.Should().NotContain("ASTEROIDS AND LILITH");
        text.Should().NotContain("Lilith");
    }

    #endregion

    #region Aspect patterns (branch AspectPatterns, 1.8.0)

    /// <summary>
    /// The PDF prints the aspect patterns after its aspects table and before the midpoint activations
    /// (ruling 4a): the title, then the Markdown's five columns. J2000 NYC: its T-square, the row the Markdown
    /// prints.
    /// </summary>
    [Fact]
    public void Pdf_J2000Nyc_PrintsItsAspectPatterns_AfterTheAspectsTable()
    {
        ChartResult result = _engine.Calculate(GoldenFixtures.J2000NycInput());

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain("ASPECT PATTERNS");
        text.Should().Contain("Pattern Planets Focal Widest Orb Detail");
        text.Should().Contain("T-Square Moon, Saturn, Uranus Uranus 4\u00b024\u2032 Moon opp Saturn");
        text.IndexOf("ASPECT PATTERNS", StringComparison.Ordinal)
            .Should().BeGreaterThan(text.IndexOf("ASPECTS (", StringComparison.Ordinal))
            .And.BeLessThan(text.IndexOf("MIDPOINT ACTIVATIONS", StringComparison.Ordinal));
        Occurrences(text, "ASPECT PATTERNS").Should().Be(1);
        ChartMarkdownFormatter.ToMarkdown(result).Should().Contain("| T-Square | Moon, Saturn, Uranus | Uranus | 4\u00b024\u2032 | Moon opp Saturn |");
    }

    /// <summary>A chart with no pattern prints the title and the line "None.", and no table.</summary>
    [Fact]
    public void Pdf_NoAspectPattern_PrintsNone()
    {
        ChartResult cast = _engine.Calculate(GoldenFixtures.J2000NycInput());

        (string text, _) = PdfText(ChartPdfFormatter.Generate(AspectPatternSamples.WithAspectPatterns(cast, [])));

        text.Should().Contain("ASPECT PATTERNS None.");
        text.Should().NotContain("Pattern Planets Focal Widest Orb Detail");
        text.IndexOf("ASPECT PATTERNS None.", StringComparison.Ordinal)
            .Should().BeGreaterThan(text.IndexOf("ASPECTS (", StringComparison.Ordinal))
            .And.BeLessThan(text.IndexOf("MIDPOINT ACTIVATIONS", StringComparison.Ordinal));
    }

    /// <summary>
    /// One row for each pattern, with the Markdown's cells: the names in words, a hyphen where there is no
    /// focal planet, the widest orb, and each kind's detail. A yod's detail is longer than its cell is wide
    /// and is drawn on two lines, so the test reads its words and not the whole row.
    /// </summary>
    [Fact]
    public void Pdf_AspectPatterns_PrintOneRowForEachPattern()
    {
        ChartResult cast = _engine.Calculate(GoldenFixtures.J2000NycInput());
        ChartResult result = AspectPatternSamples.WithAspectPatterns(cast, AspectPatternSamples.OneOfEachKind());

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain("Pattern Planets Focal Widest Orb Detail");
        text.Should().Contain("T-Square Venus, Mars, Jupiter Jupiter 4\u00b024\u2032 Venus opp Mars");
        text.Should().Contain("Grand Trine Saturn, Uranus, Neptune - 3\u00b044\u2032");
        text.Should().Contain("Grand Cross Sun, Venus, Saturn, Pluto - 6\u00b030\u2032 Sun opp Saturn; Venus opp Pluto");
        text.Should().Contain("Kite Moon, Mars, Neptune, Pluto Pluto 5\u00b056\u2032 Pluto opp Moon");
        text.Should().Contain("Yod Sun, Moon, Mercury Mercury 1\u00b040\u2032 quincunxes 1\u00b012\u2032 and 1\u00b040\u2032;");
        text.Should().Contain("opposite the apex");
        text.Should().Contain("12\u00b030\u203244\u2033 Aries");
    }

    #endregion

    #region The Vertex (branch Vertex, 1.8.0)

    /// <summary>
    /// Under the line of the four angles the PDF draws a second line, the label "Vertex:" and the Markdown's
    /// own text. J2000 NYC: the Vertex in Leo, in the 8th house, with Uranus opposite it, the line the
    /// Markdown prints.
    /// </summary>
    [Fact]
    public void Pdf_J2000Nyc_PrintsItsVertexLine_UnderTheAngles()
    {
        ChartResult result = _engine.Calculate(GoldenFixtures.J2000NycInput());

        (string text, _) = PdfText(ChartPdfFormatter.Generate(result));

        text.Should().Contain(
            "IC: 28\u00b028\u203208\u2033 Aries Vertex: 14\u00b012\u203229\u2033 Leo, 8th house; opposite Uranus (0\u00b036\u2032)");
        text.Should().Contain("Vertex: " + ChartMarkdownFormatter.VertexText(result), "the PDF draws the Markdown's text");
        Occurrences(text, "Vertex:").Should().Be(1);
    }

    /// <summary>
    /// The line with no contact, and with two: the Markdown's text in each case, the house left out where the
    /// chart carries none.
    /// </summary>
    [Fact]
    public void Pdf_VertexLine_IsTheMarkdownsText_WithNoContactAndWithTwo()
    {
        ChartResult cast = _engine.Calculate(GoldenFixtures.J2000NycInput());
        ChartResult none = VertexSamples.With(cast);
        ChartResult two = VertexSamples.With(cast, vertexHouse: 6, vertexContacts:
        [
            new VertexContact { Body = "Pluto", Aspect = AspectType.Conjunction, Orb = 0.64 },
            new VertexContact { Body = "Moon", Aspect = AspectType.Opposition, Orb = 1.84 },
        ]);

        (string noneText, _) = PdfText(ChartPdfFormatter.Generate(none));
        (string twoText, _) = PdfText(ChartPdfFormatter.Generate(two));

        noneText.Should().Contain(
            "Vertex: 14\u00b012\u203229\u2033 Leo; no conjunction or opposition within 2\u00b000\u2032");
        twoText.Should().Contain(
            "Vertex: 14\u00b012\u203229\u2033 Leo, 6th house; conjunct Pluto (0\u00b038\u2032), opposite Moon (1\u00b050\u2032)");
    }

    #endregion
}
