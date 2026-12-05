using AstroCast.Core.Enums;
using AstroCast.Core.Formatting;
using AstroCast.Core.Models;
using AstroCast.Core.Models.Astrocartography;
using AstroCast.Core.Models.Transit;
using AstroCast.Core.Services;

using AstroCast.Tests.Fixtures;
using AstroCast.Tests.Formatting.Golden;

using FluentAssertions;

using Serilog;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// The node is "True Node" wherever the program prints the body (branch LabelPairs, 1.8.0; finding N24 of the
/// 1.7.2 code audit, Steve's ruling 1 of 2026-12-05): the transit report, the transit timeline, the daily
/// horoscope and the map export name the transiting node, and the node's lines, as every chart table names
/// the natal one. The Firdaria keep "North Node" and "South Node": there they are the two nodes as period
/// lords, not the computed point. Until 1.8.0 the four exports printed "North Node" for the body.
/// </summary>
/// <remarks>
/// Every export here is J2000 NYC's, made by the engine as the goldens make theirs, so each expected line is
/// the golden's own line with the one name changed.
/// </remarks>
[Collection("Ephemeris")]
[Trait("Category", "Integration")]
public sealed class NodeNameTests
{
    /// <summary>The Firdaria's row for the North Node's period in J2000 NYC's chart.</summary>
    private const string FirdariaNorthNodeRow = "| North Node | 3 | 2070-01-01 | 2073-01-01 |  |";

    /// <summary>The Firdaria's row for the South Node's period in J2000 NYC's chart.</summary>
    private const string FirdariaSouthNodeRow = "| South Node | 2 | 2073-01-01 | 2075-01-01 |  |";

    private readonly EphemerisFixture _fixture;
    private readonly ILogger _logger;

    /// <summary>Receives the shared ephemeris fixture.</summary>
    /// <param name="fixture">xUnit-injected shared ephemeris fixture.</param>
    public NodeNameTests(EphemerisFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
        _logger = new LoggerConfiguration().CreateLogger();
    }

    /// <summary>
    /// The transit report of 2026-04-12 to 18 for J2000 NYC with the five: the node's row of the Transit
    /// Positions and Transit Dignities tables, its line in the transit to Juno and its cell of the house
    /// overlays read "True Node". The embedded natal chart's Firdaria still name the two nodes, and no other
    /// line of the report holds "North Node".
    /// </summary>
    [Fact]
    public void TransitReport_NamesTheTransitingNodeTrueNode_AndKeepsTheFirdariaLords()
    {
        TransitResult result = Transits(new DateOnly(2026, 4, 12), new DateOnly(2026, 4, 18));

        List<string> lines = Lines(TransitMarkdownFormatter.ToMarkdown(result, timeProvider: GoldenFixtures.GoldenClock()));

        lines.Should().Contain("| True Node | Pisces | 8\u00b006' | No | +0.023\u00b0/day |");
        lines.Should().Contain("| True Node | Pisces | Peregrine | 0 | Jupiter |");
        lines.Should().Contain("- **Transit planet:** True Node at 8\u00b006' Pisces (at report start)");
        lines.Should().Contain("| 2nd | True Node |");
        lines.Should().Contain(FirdariaSouthNodeRow);
        lines.Where(l => l.Contains("North Node", StringComparison.Ordinal)).Should().Equal(FirdariaNorthNodeRow);
    }

    /// <summary>
    /// The transit timeline of April 2026 for J2000 NYC with the five: the node's window heading and its
    /// event rows, to a natal point and to a midpoint, read "TR True Node". The Firdaria still name the two
    /// nodes, and no other line holds "North Node".
    /// </summary>
    [Fact]
    public void Timeline_NamesTheTransitingNodeTrueNode_AndKeepsTheFirdariaLords()
    {
        TransitResult result = Transits(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30));

        List<string> lines = Lines(TransitTimelineMarkdownFormatter.ToMarkdown(result, timeProvider: GoldenFixtures.GoldenClock()));

        lines.Should().Contain("### TR True Node sxt NA JUN");
        lines.Should().Contain("| 2026-04-05 14:42 UTC | TR True Node = Mercury/Uranus | Midpoint exact |  | 0\u00b000\u2032 |");
        lines.Should().Contain("| 2026-04-30 00:15 UTC | TR True Node = Sun/True Node | Midpoint exact |  | 0\u00b000\u2032 |");
        lines.Should().Contain(
            "| 2026-04-16 20:25 UTC | TR True Node sxt NA Juno | Exact pass 1 | 07\u00b059\u203245\u2033 Capricorn | 0\u00b000\u2032 |");
        lines.Should().Contain(FirdariaSouthNodeRow);
        lines.Where(l => l.Contains("North Node", StringComparison.Ordinal)).Should().Equal(FirdariaNorthNodeRow);
    }

    /// <summary>
    /// The daily horoscope of 2026-10-20 to 11-05 for J2000 NYC: the node's backdrop row, its Exact row and
    /// its Exiting orb line read "TR True Node", and the report, which prints no Firdaria, holds no
    /// "North Node".
    /// </summary>
    [Fact]
    public void DailyHoroscope_NamesTheTransitingNodeTrueNode()
    {
        ChartResult natal = GoldenFixtures.J2000Nyc(_fixture);
        TransitResult result = new TransitService(_fixture.EphemerisService, _logger).Calculate(new TransitInput
        {
            NatalChart = natal,
            ReportStartDate = new DateOnly(2026, 10, 20),
            ReportEndDate = new DateOnly(2026, 11, 5),
            IncludeMinorAspects = false,
            IncludeSolarArcs = false,
            IncludeSecondaryProgressions = false,
        });
        string zone = natal.Input.TimeZone;
        IReadOnlyList<DailyHoroscopeDay> days = new DailyHoroscopeService(_fixture.EphemerisService).BuildDays(result, zone);

        string markdown = DailyHoroscopeMarkdownFormatter.ToMarkdown(result, days, null, null, zone);
        List<string> lines = Lines(markdown);

        lines.Should().Contain("| TR True Node | tri | NA MC | 10 | (before) \u2013 2026-10-27 |");
        lines.Should().Contain("| TR True Node | cnj | NA Mars | 2 | 15:09 |");
        lines.Should().Contain("**Exiting orb:** TR True Node tri NA MC (H10) at 00:38");
        markdown.Should().NotContain("North Node");
    }

    /// <summary>
    /// The map of J2000 NYC: the node's four lines are named "True Node" by the service, the export's summary
    /// row, its four coordinate headings and the footer's list of bodies read "True Node", and a place on the
    /// node's IC line (longitude 25.82 E, on the equator) lists the crossing under that name.
    /// </summary>
    [Fact]
    public void Map_NamesTheNodesLinesTrueNode()
    {
        AstrocartographyService service = new(_fixture.EphemerisService, _logger);
        AcgResult result = service.Calculate(GoldenFixtures.J2000Nyc(_fixture));

        result.Lines.Where(l => l.Body == CelestialBodyId.TrueNode).Select(l => $"{l.BodyName} {l.LineType}")
            .Should().BeEquivalentTo("True Node MC", "True Node IC", "True Node ASC", "True Node DSC");

        AcgCrossingReport report = service.GetCrossings(result, 0.0, 25.82, "On the node's IC line");
        report.Crossings.Should().Contain(c => c.Body == CelestialBodyId.TrueNode && c.LineType == AcgLineType.IC)
            .Which.BodyName.Should().Be("True Node");

        string markdown = AstrocartographyFormatter.ToMarkdown(result, report);
        List<string> lines = Lines(markdown);

        lines.Should().Contain("| True Node | -154.18\u00b0 | 25.82\u00b0 | 143 | 143 | -70.74\u00b0 to 70.74\u00b0 |");
        lines.Should().Contain("### True Node MC").And.Contain("### True Node IC")
            .And.Contain("### True Node ASC").And.Contain("### True Node DSC");
        lines.Should().Contain(l => l.EndsWith(
            "Lines for: Sun, Moon, Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune, Pluto, True Node, Chiron.*",
            StringComparison.Ordinal));
        lines.Should().Contain(l => l.StartsWith("| True Node | IC | ", StringComparison.Ordinal));
        markdown.Should().NotContain("North Node");
    }

    /// <summary>
    /// J2000 NYC, 2026-11-10 to 18: on 2026-11-14 the transiting node is parallel the natal Mars (found by
    /// running the engine over 2026 and 2027; orb 0.0796 degree). The transit service names the row's body
    /// "True Node", and the transit report's declination table prints it "TR True Node".
    /// </summary>
    [Fact]
    public void TransitDeclinationRow_NamesTheTransitingNodeTrueNode()
    {
        ChartResult natal = GoldenFixtures.J2000Nyc(_fixture);
        TransitResult result = new TransitService(_fixture.EphemerisService, _logger).Calculate(new TransitInput
        {
            NatalChart = natal,
            ReportStartDate = new DateOnly(2026, 11, 10),
            ReportEndDate = new DateOnly(2026, 11, 18),
            IncludeMinorAspects = false,
            IncludeSolarArcs = false,
            IncludeSecondaryProgressions = false,
        });

        result.TransitDeclinationAspects
            .Where(d => d.NatalPlanetName == "Mars" && d.IsParallel && d.Date == new DateOnly(2026, 11, 14))
            .Select(d => d.TransitPlanetName)
            .Should().Equal("True Node");

        List<string> lines = Lines(TransitMarkdownFormatter.ToMarkdown(result, timeProvider: GoldenFixtures.GoldenClock()));

        lines.Should().Contain(l =>
            l.StartsWith("| TR True Node | ", StringComparison.Ordinal)
            && l.Contains(" | Par | NA Mars | ", StringComparison.Ordinal)
            && l.EndsWith(" | 2026-11-14 |", StringComparison.Ordinal));
        lines.Should().NotContain(l => l.Contains("TR North Node", StringComparison.Ordinal));
    }

    /// <summary>
    /// J2000 NYC's transits over a period, the natal chart carrying the five so that the sections of the
    /// transits to them print; the solar arcs and progressions are off, as they name no transiting body.
    /// </summary>
    /// <param name="start">The report's first date.</param>
    /// <param name="end">The report's last date.</param>
    /// <returns>The transit result.</returns>
    private TransitResult Transits(DateOnly start, DateOnly end)
    {
        ChartResult natal = GoldenFixtures.CreateChartEngine(_fixture).Calculate(GoldenFixtures.J2000NycInput(includeMinorPoints: true));

        return new TransitService(_fixture.EphemerisService, _logger).Calculate(new TransitInput
        {
            NatalChart = natal,
            ReportStartDate = start,
            ReportEndDate = end,
            IncludeMinorAspects = false,
            IncludeSolarArcs = false,
            IncludeSecondaryProgressions = false,
        });
    }

    /// <summary>The export's lines, each without its line terminator or trailing spaces.</summary>
    /// <param name="markdown">A Markdown export.</param>
    /// <returns>The export's lines, in order.</returns>
    private static List<string> Lines(string markdown) => [.. markdown.Split('\n').Select(l => l.TrimEnd('\r', ' '))];
}
