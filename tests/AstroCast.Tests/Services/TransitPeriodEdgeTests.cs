using AstroCast.Core.Enums;
using AstroCast.Core.Formatting;
using AstroCast.Core.Models;
using AstroCast.Core.Models.Transit;
using AstroCast.Core.Services;
using AstroCast.Core.Utilities;

using AstroCast.Tests.Fixtures;
using AstroCast.Tests.Formatting.Golden;

using FluentAssertions;

using Serilog;

namespace AstroCast.Tests.Services;

/// <summary>
/// A range's first and last day belong to it whole (branch PeriodEdges, 1.8.2): a station, a sign ingress
/// and an exact transit-to-transit aspect are found when the UT date of the instant is a day of the range,
/// whatever its hour, and a station is dated by its instant. The expected instants are Tier B: computed
/// outside AstroCast (<c>tierb_edges.py</c>, pyswisseph 2.10.03 over the shipped ephemeris files, each
/// event bracketed on an hourly grid begun at 00:00 UT and bisected), given here to the hundredth of a
/// second and asserted to the engine's second.
/// </summary>
/// <remarks>
/// Until 1.8.2 the three scans compared 12:00 UT samples from the first day's noon to the last day's: an
/// event in the first day's first twelve hours or in the last day's last twelve lay between no two
/// samples, and a range of one day had no pair of samples at all. A transit report of 2026-12-13 to
/// 2026-12-18 read "None during this period." under Stations beside Jupiter's station of 2026-12-13
/// 00:56 UTC in its transit blocks. Of the 222 stations of 2020 to 2030 the scan missed 111 when on a
/// report's first day and the other 111 when on its last.
/// </remarks>
[Collection("Ephemeris")]
[Trait("Category", "Integration")]
public sealed class TransitPeriodEdgeTests
{
    /// <summary>How far an instant may lie from its Tier B value: the engine keeps the second.</summary>
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    /// <summary>Jupiter stations retrograde at 2026-12-13 00:56:40.23 UT, Leo 27 deg 01' (Tier B).</summary>
    private static readonly DateTime JupiterStation = new(2026, 12, 13, 0, 56, 40, DateTimeKind.Utc);

    /// <summary>Neptune stations direct at 2026-12-12 22:17:26.72 UT (Tier B).</summary>
    private static readonly DateTime NeptuneStation = new(2026, 12, 12, 22, 17, 27, DateTimeKind.Utc);

    /// <summary>Mars stations retrograde at 2027-01-10 12:59:17.14 UT, Virgo 10 deg 25' (Tier B).</summary>
    private static readonly DateTime MarsStation = new(2027, 1, 10, 12, 59, 17, DateTimeKind.Utc);

    /// <summary>Mercury stations retrograde at 2071-11-11 00:08:46.73 UT (Tier B).</summary>
    private static readonly DateTime MercuryStationAfterMidnight = new(2071, 11, 11, 0, 8, 47, DateTimeKind.Utc);

    /// <summary>Mercury stations direct at 2075-01-28 23:53:40.84 UT (Tier B).</summary>
    private static readonly DateTime MercuryStationBeforeMidnight = new(2075, 1, 28, 23, 53, 41, DateTimeKind.Utc);

    /// <summary>Saturn enters Aries at 2026-02-14 00:11:39.07 UT (Tier B).</summary>
    private static readonly DateTime SaturnIngress = new(2026, 2, 14, 0, 11, 39, DateTimeKind.Utc);

    /// <summary>Neptune enters Aries at 2026-01-26 17:34:28.95 UT (Tier B).</summary>
    private static readonly DateTime NeptuneIngress = new(2026, 1, 26, 17, 34, 29, DateTimeKind.Utc);

    /// <summary>Uranus is sextile Saturn at 2026-01-20 05:18:45.33 UT (Tier B).</summary>
    private static readonly DateTime UranusSextileSaturn = new(2026, 1, 20, 5, 18, 45, DateTimeKind.Utc);

    /// <summary>Neptune is conjunct Saturn at 2026-02-20 16:54:02.19 UT (Tier B).</summary>
    private static readonly DateTime NeptuneConjunctSaturn = new(2026, 2, 20, 16, 54, 2, DateTimeKind.Utc);

    private readonly EphemerisFixture _fixture;
    private readonly TransitEphemerisHelper _helper;
    private readonly TransitStationDetector _stations;
    private readonly TransitIngressDetector _ingresses;
    private readonly TransitToTransitAspectFinder _pairs;

    /// <summary>Receives the shared ephemeris fixture and builds the three scans.</summary>
    /// <param name="fixture">The shared ephemeris fixture.</param>
    public TransitPeriodEdgeTests(EphemerisFixture fixture)
    {
        _fixture = fixture;
        _helper = new TransitEphemerisHelper(fixture.EphemerisService);
        _stations = new TransitStationDetector(_helper);
        _ingresses = new TransitIngressDetector(_helper);
        _pairs = new TransitToTransitAspectFinder(_helper);
    }

    #region Stations

    /// <summary>
    /// The report that showed the fault: Jupiter's station of 2026-12-13 00:56:40 UT lies in the first
    /// hour of a range that begins on 2026-12-13, eleven hours before that day's 12:00 UT sample.
    /// </summary>
    [Fact]
    public void FindStations_InTheFirstDaysFirstTwelveHours_IsFound()
    {
        IReadOnlyList<TransitStation> stations =
            _stations.FindStations(TransitBody.Jupiter, new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 18));

        TransitStation station = stations.Should().ContainSingle("Jupiter stations on the range's first day").Subject;
        station.StationType.Should().Be("Retrograde");
        station.Date.Should().Be(new DateOnly(2026, 12, 13));
        station.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(JupiterStation, Tolerance);
        (station.Sign, station.Degrees, station.Minutes).Should().Be(("Leo", 27, 1));
    }

    /// <summary>
    /// Mars's station of 2027-01-10 12:59:17 UT lies 59 minutes after the last 12:00 UT sample of a range
    /// that ends on 2027-01-10.
    /// </summary>
    [Fact]
    public void FindStations_InTheLastDaysLastTwelveHours_IsFound()
    {
        IReadOnlyList<TransitStation> stations =
            _stations.FindStations(TransitBody.Mars, new DateOnly(2027, 1, 5), new DateOnly(2027, 1, 10));

        TransitStation station = stations.Should().ContainSingle("Mars stations on the range's last day").Subject;
        station.StationType.Should().Be("Retrograde");
        station.Date.Should().Be(new DateOnly(2027, 1, 10));
        station.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(MarsStation, Tolerance);
        (station.Sign, station.Degrees, station.Minutes).Should().Be(("Virgo", 10, 25));
    }

    /// <summary>A range of one day holds that day's station, before 12:00 UT or after it.</summary>
    [Fact]
    public void FindStations_ARangeOfOneDay_FindsThatDaysStation()
    {
        DateOnly jupitersDay = new(2026, 12, 13);
        DateOnly marssDay = new(2027, 1, 10);

        _stations.FindStations(TransitBody.Jupiter, jupitersDay, jupitersDay)
            .Should().ContainSingle().Which.DateTimeUtc.Should().BeCloseTo(JupiterStation, Tolerance);
        _stations.FindStations(TransitBody.Mars, marssDay, marssDay)
            .Should().ContainSingle().Which.DateTimeUtc.Should().BeCloseTo(MarsStation, Tolerance);
        _stations.FindStations(TransitBody.Mars, marssDay.AddDays(1), marssDay.AddDays(1))
            .Should().BeEmpty("Mars does not station on 2027-01-11");
    }

    /// <summary>
    /// The wider scan brackets the neighbouring half-days too, and a station there is not the range's:
    /// Neptune's of 2026-12-12 22:17:27 UT is found by a range that ends that day and by none that begins
    /// the next, and Jupiter's of the next morning the other way about.
    /// </summary>
    [Fact]
    public void FindStations_ADayOutsideTheRange_IsNotFound()
    {
        DateOnly twelfth = new(2026, 12, 12);
        DateOnly thirteenth = new(2026, 12, 13);

        _stations.FindStations(TransitBody.Neptune, thirteenth, thirteenth.AddDays(5))
            .Should().BeEmpty("Neptune stations the evening before the range begins");
        _stations.FindStations(TransitBody.Neptune, twelfth.AddDays(-5), twelfth)
            .Should().ContainSingle().Which.DateTimeUtc.Should().BeCloseTo(NeptuneStation, Tolerance);
        _stations.FindStations(TransitBody.Jupiter, twelfth.AddDays(-5), twelfth)
            .Should().BeEmpty("Jupiter stations the morning after the range ends");
        _stations.FindStations(TransitBody.Mars, new DateOnly(2027, 1, 11), new DateOnly(2027, 1, 16))
            .Should().BeEmpty("Mars stations the afternoon before the range begins");
    }

    /// <summary>
    /// A station is dated by its instant. Until 1.8.2 its date was the slower sample's: Mercury's station of
    /// 2071-11-11 00:08:47 UT was dated 2071-11-10 and that of 2075-01-28 23:53:41 UT 2075-01-29, two of
    /// the 6 stations in 4,054 of 1900 to 2100 dated a day from their instants. Each is the range's by its
    /// instant's date.
    /// </summary>
    [Fact]
    public void FindStations_DatesAStationByItsInstant()
    {
        TransitStation afterMidnight = _stations
            .FindStations(TransitBody.Mercury, new DateOnly(2071, 11, 11), new DateOnly(2071, 11, 16))
            .Should().ContainSingle().Subject;
        afterMidnight.StationType.Should().Be("Retrograde");
        afterMidnight.Date.Should().Be(new DateOnly(2071, 11, 11));
        afterMidnight.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(MercuryStationAfterMidnight, Tolerance);
        _stations.FindStations(TransitBody.Mercury, new DateOnly(2071, 11, 5), new DateOnly(2071, 11, 10))
            .Should().BeEmpty("the station is nine minutes into the next day");

        TransitStation beforeMidnight = _stations
            .FindStations(TransitBody.Mercury, new DateOnly(2075, 1, 23), new DateOnly(2075, 1, 28))
            .Should().ContainSingle().Subject;
        beforeMidnight.StationType.Should().Be("Direct");
        beforeMidnight.Date.Should().Be(new DateOnly(2075, 1, 28));
        beforeMidnight.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(MercuryStationBeforeMidnight, Tolerance);
        _stations.FindStations(TransitBody.Mercury, new DateOnly(2075, 1, 29), new DateOnly(2075, 2, 3))
            .Should().BeEmpty("the station is six minutes before the range's first day");
    }

    #endregion

    #region Ingresses

    /// <summary>
    /// Saturn enters Aries eleven minutes into 2026-02-14 and Neptune at 17:34 UT on 2026-01-26: each is
    /// found on its range's first day, on its last and in a range of that day alone, and not a day outside.
    /// </summary>
    [Fact]
    public void FindIngresses_OnAnEdgeHalfDay_AreFound()
    {
        DateOnly saturnsDay = new(2026, 2, 14);
        DateOnly neptunesDay = new(2026, 1, 26);

        TransitIngress saturn = _ingresses.FindIngresses(TransitBody.Saturn, saturnsDay, saturnsDay.AddDays(6))
            .Should().ContainSingle("Saturn changes sign on the range's first day").Subject;
        (saturn.FromSign, saturn.ToSign, saturn.Date).Should().Be(("Pisces", "Aries", saturnsDay));
        saturn.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(SaturnIngress, Tolerance);

        TransitIngress neptune = _ingresses.FindIngresses(TransitBody.Neptune, neptunesDay.AddDays(-6), neptunesDay)
            .Should().ContainSingle("Neptune changes sign on the range's last day").Subject;
        (neptune.FromSign, neptune.ToSign, neptune.Date).Should().Be(("Pisces", "Aries", neptunesDay));
        neptune.DateTimeUtc.Should().NotBeNull().And.BeCloseTo(NeptuneIngress, Tolerance);

        _ingresses.FindIngresses(TransitBody.Saturn, saturnsDay, saturnsDay).Should().ContainSingle();
        _ingresses.FindIngresses(TransitBody.Neptune, neptunesDay, neptunesDay).Should().ContainSingle();
        _ingresses.FindIngresses(TransitBody.Saturn, saturnsDay.AddDays(-6), saturnsDay.AddDays(-1)).Should().BeEmpty();
        _ingresses.FindIngresses(TransitBody.Neptune, neptunesDay.AddDays(1), neptunesDay.AddDays(7)).Should().BeEmpty();
    }

    #endregion

    #region Transit-to-transit aspects

    /// <summary>
    /// Uranus is sextile Saturn at 05:18 UT on 2026-01-20 and Neptune conjunct Saturn at 16:54 UT on
    /// 2026-02-20: each is found on its range's first day, on its last and in a range of that day alone,
    /// and not a day outside.
    /// </summary>
    [Fact]
    public void FindAspects_ExactOnAnEdgeHalfDay_AreFound()
    {
        DateOnly sextilesDay = new(2026, 1, 20);
        DateOnly conjunctionsDay = new(2026, 2, 20);
        TransitBody[] uranusSaturn = [TransitBody.Uranus, TransitBody.Saturn];
        TransitBody[] neptuneSaturn = [TransitBody.Neptune, TransitBody.Saturn];

        TransitToTransitAspect sextile = _pairs.FindAspects(uranusSaturn, sextilesDay, sextilesDay.AddDays(6))
            .Should().ContainSingle("the sextile is exact on the range's first day").Subject;
        sextile.AspectName.Should().Be("Sextile");
        sextile.ExactDateTimeUtc.Should().BeCloseTo(UranusSextileSaturn, Tolerance);

        TransitToTransitAspect conjunction = _pairs.FindAspects(neptuneSaturn, conjunctionsDay.AddDays(-6), conjunctionsDay)
            .Should().ContainSingle("the conjunction is exact on the range's last day").Subject;
        conjunction.AspectName.Should().Be("Conjunction");
        conjunction.ExactDateTimeUtc.Should().BeCloseTo(NeptuneConjunctSaturn, Tolerance);

        _pairs.FindAspects(uranusSaturn, sextilesDay, sextilesDay).Should().ContainSingle();
        _pairs.FindAspects(neptuneSaturn, conjunctionsDay, conjunctionsDay).Should().ContainSingle();
        _pairs.FindAspects(uranusSaturn, sextilesDay.AddDays(-6), sextilesDay.AddDays(-1)).Should().BeEmpty();
        _pairs.FindAspects(neptuneSaturn, conjunctionsDay.AddDays(1), conjunctionsDay.AddDays(7)).Should().BeEmpty();
    }

    #endregion

    #region Mars's gate and the report

    /// <summary>
    /// Mars is in a report in which it stations, on an edge half-day as on any other: with no natal
    /// target the gate's first condition decides alone.
    /// </summary>
    [Fact]
    public void ShouldIncludeMars_WhenMarsStationsOnAnEdgeHalfDay_IsTrue()
    {
        TransitMarsEvaluator gate = new(_helper, _stations);
        DateOnly marssDay = new(2027, 1, 10);

        gate.ShouldIncludeMars(marssDay.AddDays(-5), marssDay, []).Should().BeTrue("Mars stations on the last day");
        gate.ShouldIncludeMars(marssDay, marssDay, []).Should().BeTrue("Mars stations on the report's one day");
        gate.ShouldIncludeMars(marssDay.AddDays(1), marssDay.AddDays(6), []).Should().BeFalse("the station is the day before");
    }

    /// <summary>
    /// The report of 2026-12-13 to 2026-12-18 lists Jupiter's station in its Stations table and not
    /// Neptune's of the evening before; until 1.8.2 the table read "None during this period.".
    /// </summary>
    [Fact]
    public void Calculate_TheReportOf20261213_ListsJupitersStation()
    {
        TransitResult result = Transits(new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 18));

        TransitStation station = result.Stations.Should().ContainSingle("Jupiter alone stations in the period").Subject;
        station.Planet.Should().Be(TransitBody.Jupiter);
        station.StationType.Should().Be("Retrograde");
        station.Date.Should().Be(new DateOnly(2026, 12, 13));
        TransitMarkdownFormatter.ToMarkdown(result)
            .Should().Contain("| Jupiter | Retrograde | 2026-12-13 | Leo | 27\u00b001' |");
    }

    /// <summary>
    /// A report of one day (allowed since 1.7.2) holds that day's station, ingress and transit-to-transit
    /// aspect; until 1.8.2 its three tables were always empty.
    /// </summary>
    [Fact]
    public void Calculate_AReportOfOneDay_HoldsThatDaysEvents()
    {
        DateOnly marssDay = new(2027, 1, 10);
        DateOnly saturnsDay = new(2026, 2, 14);
        DateOnly conjunctionsDay = new(2026, 2, 20);

        Transits(marssDay, marssDay).Stations
            .Should().ContainSingle(s => s.Planet == TransitBody.Mars && s.StationType == "Retrograde");
        Transits(saturnsDay, saturnsDay).Ingresses
            .Should().ContainSingle(i => i.Planet == TransitBody.Saturn && i.ToSign == "Aries");
        Transits(conjunctionsDay, conjunctionsDay).TransitToTransitAspects
            .Should().ContainSingle(a => a.AspectName == "Conjunction"
                && a.Planet1 == TransitBody.Neptune && a.Planet2 == TransitBody.Saturn)
            .Which.ExactDateTimeUtc.Should().BeCloseTo(NeptuneConjunctSaturn, Tolerance);
    }

    #endregion

    #region The sample days

    /// <summary>
    /// The sample before a range is the day before and the one after it the day after, except where that
    /// day's noon lies outside <see cref="EphemerisSpan"/> or is no day at all: then the range's own day.
    /// The span's first whole sample is the noon of proleptic 1200-01-08 and its last that of 2399-12-31.
    /// </summary>
    [Fact]
    public void SampleDays_AreTheNeighbours_WithinTheSpan()
    {
        _helper.SampleDayBefore(new DateOnly(2026, 12, 13)).Should().Be(new DateOnly(2026, 12, 12));
        _helper.SampleDayAfter(new DateOnly(2026, 12, 18)).Should().Be(new DateOnly(2026, 12, 19));

        DateOnly first = new(1200, 1, 8);
        _helper.DateToJulianDay(first).Should().BeGreaterThan(EphemerisSpan.FirstJulianDay);
        _helper.DateToJulianDay(first.AddDays(-1)).Should().BeLessThan(EphemerisSpan.FirstJulianDay);
        _helper.SampleDayBefore(first).Should().Be(first);
        _helper.SampleDayBefore(first.AddDays(1)).Should().Be(first);

        DateOnly last = new(2399, 12, 31);
        _helper.DateToJulianDay(last).Should().BeLessThan(EphemerisSpan.LastJulianDay);
        _helper.DateToJulianDay(last.AddDays(1)).Should().BeGreaterThan(EphemerisSpan.LastJulianDay);
        _helper.SampleDayAfter(last).Should().Be(last);
        _helper.SampleDayAfter(last.AddDays(-1)).Should().Be(last);

        _helper.SampleDayBefore(DateOnly.MinValue).Should().Be(DateOnly.MinValue);
        _helper.SampleDayAfter(DateOnly.MaxValue).Should().Be(DateOnly.MaxValue);
    }

    /// <summary>
    /// A range on the span's first days or on its last is scanned without a sample outside the span, where
    /// the library fails for Chiron: the three scans run as they did before the samples were widened.
    /// </summary>
    [Fact]
    public void Scans_OnTheSpansFirstAndLastDays_TakeNoSampleOutsideIt()
    {
        TransitBody[] jupiterChiron = [TransitBody.Jupiter, TransitBody.Chiron];
        DateOnly first = new(1200, 1, 8);
        DateOnly last = new(2399, 12, 31);

        Action atTheStart = () =>
        {
            _stations.FindStations(TransitBody.Chiron, first, first.AddDays(3));
            _ingresses.FindIngresses(TransitBody.Chiron, first, first.AddDays(3));
            _pairs.FindAspects(jupiterChiron, first, first.AddDays(3));
        };
        Action atTheEnd = () =>
        {
            _stations.FindStations(TransitBody.Chiron, last.AddDays(-3), last);
            _ingresses.FindIngresses(TransitBody.Chiron, last.AddDays(-3), last);
            _pairs.FindAspects(jupiterChiron, last.AddDays(-3), last);
        };

        atTheStart.Should().NotThrow();
        atTheEnd.Should().NotThrow();
    }

    /// <summary>An instant is on a day of a range from the first second of its first day to the last of its last.</summary>
    [Fact]
    public void IsOnADayOf_ReadsTheUtDateOfTheInstant()
    {
        DateOnly first = new(2026, 12, 13);
        DateOnly last = new(2026, 12, 18);

        TransitEphemerisHelper.IsOnADayOf(new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc), first, last).Should().BeTrue();
        TransitEphemerisHelper.IsOnADayOf(new DateTime(2026, 12, 18, 23, 59, 59, DateTimeKind.Utc), first, last).Should().BeTrue();
        TransitEphemerisHelper.IsOnADayOf(new DateTime(2026, 12, 12, 23, 59, 59, DateTimeKind.Utc), first, last).Should().BeFalse();
        TransitEphemerisHelper.IsOnADayOf(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), first, last).Should().BeFalse();
        TransitEphemerisHelper.IsOnADayOf(new DateTime(2026, 12, 13, 0, 56, 40, DateTimeKind.Utc), first, first).Should().BeTrue();
    }

    #endregion

    #region Helpers

    /// <summary>
    /// The transits to person A over the given dates, major aspects, no progressions or solar arcs; the
    /// stations, ingresses and transit-to-transit aspects are sky events, whatever the natal chart.
    /// </summary>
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

    #endregion
}
