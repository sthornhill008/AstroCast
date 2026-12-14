using AstroCast.Core.Enums;
using AstroCast.Core.Formatting;
using AstroCast.Core.Models;
using AstroCast.Core.Models.Transit;
using AstroCast.Core.Services;

using AstroCast.Tests.Fixtures;
using AstroCast.Tests.Formatting.Golden;

using FluentAssertions;

using Serilog;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// The transit report and the transit timeline say what a day of their period is (branch PeriodEdges,
/// 1.8.2; Steve's ruling of 2026-12-13): a "**Days:**" line after the Report Period line, and after the
/// calendar line where there is one. The report's line adds that positions at report start or at a heading's
/// date are those at 12:00 UTC (the fix round, Steve's ruling of 2026-12-14): an event's row, a station's or
/// a declination aspect's, gives the position at the event's own instant.
/// </summary>
/// <remarks>
/// Until 1.8.2 neither export said that its days are UTC days, and a reader in another zone took a station
/// of 2026-12-13 00:56 UTC to lie before a period beginning 2026-12-13; nor that the table at report start
/// is the 12:00 UTC one, where a planet that stations that morning is already turned.
/// </remarks>
[Collection("Ephemeris")]
[Trait("Category", "Integration")]
public sealed class TransitDaysLineTests
{
    private const string ReportLine = "**Days:** the period's days are UTC days, and positions at report start or at a heading's date are those at 12:00 UTC";
    private const string TimelineLine = "**Days:** the period's days are UTC days";
    private const string CalendarLine = "**Calendar:** dates before 1582-10-15 are on the Julian calendar";

    private readonly EphemerisFixture _fixture;

    /// <summary>Receives the shared ephemeris fixture.</summary>
    /// <param name="fixture">The shared ephemeris fixture.</param>
    public TransitDaysLineTests(EphemerisFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The report's line follows its Report Period line and ends, as that line does, with a hard break.</summary>
    [Fact]
    public void TransitReport_SaysWhatADayIs_AfterTheReportPeriodLine()
    {
        string[] lines = Lines(TransitMarkdownFormatter.ToMarkdown(Transits(new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 18))));

        int period = Array.IndexOf(lines, "**Report Period:** 2026-12-13 to 2026-12-18  ");
        period.Should().BeGreaterThan(0, "the header holds the Report Period line");
        lines[period + 1].Should().Be(ReportLine + "  ");
        lines[period + 2].Should().StartWith("**Aspects:** ");
        lines.Count(l => l.StartsWith("**Days:**", StringComparison.Ordinal)).Should().Be(1);
    }

    /// <summary>
    /// The timeline's line follows its Report Period line and stops at the days: a timeline gives events,
    /// each with its own time or date, and no table of positions at a date.
    /// </summary>
    [Fact]
    public void TransitTimeline_SaysWhatADayIs_AfterTheReportPeriodLine()
    {
        string[] lines = Lines(TransitTimelineMarkdownFormatter.ToMarkdown(Transits(new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 18))));

        int period = Array.IndexOf(lines, "**Report Period:** 2026-12-13 to 2026-12-18  ");
        period.Should().BeGreaterThan(0, "the header holds the Report Period line");
        lines[period + 1].Should().Be(TimelineLine + "  ");
        lines.Count(l => l.StartsWith("**Days:**", StringComparison.Ordinal)).Should().Be(1);
    }

    /// <summary>
    /// Before the switch of calendars the calendar line keeps its place straight after the Report Period line
    /// (R-D2), and the days' line follows it, in both exports.
    /// </summary>
    [Fact]
    public void BeforeTheSwitch_TheDaysLineFollowsTheCalendarLine()
    {
        TransitResult result = Transits(new DateOnly(1500, 3, 1), new DateOnly(1500, 3, 7));

        string[] report = Lines(TransitMarkdownFormatter.ToMarkdown(result));
        int period = Array.IndexOf(report, "**Report Period:** 1500-03-01 to 1500-03-07  ");
        period.Should().BeGreaterThan(0, "the report's header holds the Report Period line");
        report[period + 1].Should().Be(CalendarLine + "  ");
        report[period + 2].Should().Be(ReportLine + "  ");

        string[] timeline = Lines(TransitTimelineMarkdownFormatter.ToMarkdown(result));
        period = Array.IndexOf(timeline, "**Report Period:** 1500-03-01 to 1500-03-07  ");
        period.Should().BeGreaterThan(0, "the timeline's header holds the Report Period line");
        timeline[period + 1].Should().Be(CalendarLine + "  ");
        timeline[period + 2].Should().Be(TimelineLine + "  ");
    }

    /// <summary>Splits an export into its lines, whatever the system's line ending.</summary>
    /// <param name="markdown">The export's text.</param>
    /// <returns>The lines without their line endings.</returns>
    private static string[] Lines(string markdown) =>
        [.. markdown.Split('\n').Select(l => l.TrimEnd('\r'))];

    /// <summary>The transits to person A over the given dates, major aspects, no progressions or solar arcs.</summary>
    /// <param name="start">The report's first date.</param>
    /// <param name="end">The report's last date.</param>
    /// <returns>The transit result.</returns>
    private TransitResult Transits(DateOnly start, DateOnly end)
    {
        ChartResult natal = GoldenFixtures.CreateChartEngine(_fixture).Calculate(HartwellInput());
        return new TransitService(_fixture.EphemerisService, new LoggerConfiguration().CreateLogger()).Calculate(new TransitInput
        {
            NatalChart = natal,
            ReportStartDate = start,
            ReportEndDate = end,
            IncludeMinorAspects = false,
            IncludeSolarArcs = false,
            IncludeSecondaryProgressions = false,
        });
    }

    /// <summary>
    /// Person A's input (invented), as <c>TransitStationsTests</c> gives it: 1947-10-05 09:30:00 at an
    /// explicit UTC-5, Harrisburg, Pennsylvania (40.2737 N, 76.8844 W), Placidus.
    /// </summary>
    /// <returns>A new <see cref="ChartInput"/> for person A.</returns>
    private static ChartInput HartwellInput() => new()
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
        HouseSystem = HouseSystem.Placidus,
    };
}
