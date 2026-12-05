using AstroCast.Core.Enums;
using AstroCast.Core.Formatting;
using AstroCast.Core.Models;
using AstroCast.Core.Services;

using AstroCast.Tests.Fixtures;
using AstroCast.Tests.Formatting.Golden;

using FluentAssertions;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// Tests for <see cref="SynastryMarkdownFormatter"/> verifying document structure,
/// section headings, and content inclusion.
/// </summary>
[Collection("Ephemeris")]
[Trait("Category", "Integration")]
public sealed class SynastryMarkdownFormatterTests
{
    private readonly ChartEngine _engine;
    private readonly SynastryService _synastryService;

    /// <summary>
    /// Receives the shared ephemeris fixture and builds a ChartEngine and SynastryService.
    /// </summary>
    public SynastryMarkdownFormatterTests(EphemerisFixture fixture)
    {
        Serilog.ILogger logger = new Serilog.LoggerConfiguration().CreateLogger();
        AspectService aspects = new(fixture.EphemerisService, logger);
        MidpointService midpoints = new(logger);
        _engine = new ChartEngine(fixture.EphemerisService, aspects, midpoints, new DignityService(), new MoonConditionService(), new ChartContextService(new DignityService(), new SectService()), new FixedStarService(fixture.EphemerisService, logger), new DeclinationAspectService(), new PlanetConditionService(), new MoonMansionService(), new PlanetaryHourCalculator(fixture.EphemerisService), new ArabicPartService(new DignityService()), new AntisciaService(), new StationService(), new ParanService(fixture.EphemerisService, logger), logger);
        _synastryService = new SynastryService(logger);
    }

    /// <summary>
    /// Create a SynastryResult for testing.
    /// </summary>
    private SynastryResult CreateTestSynastryResult()
    {
        ChartResult personA = _engine.Calculate(new ChartInput
        {
            Name = "Alice",
            LocalDateTime = new DateTime(2000, 1, 1, 7, 0, 0),
            TimeZone = "America/New_York",
            Latitude = 40.7128,
            Longitude = -74.006,
            LocationName = "New York City",
            EventType = "Birth",
        });

        ChartResult personB = _engine.Calculate(new ChartInput
        {
            Name = "Bob",
            LocalDateTime = new DateTime(1990, 6, 15, 14, 0, 0),
            TimeZone = "Europe/London",
            Latitude = 51.5074,
            Longitude = -0.1278,
            LocationName = "London, UK",
            EventType = "Birth",
        });

        return _synastryService.Calculate(personA, personB);
    }

    /// <summary>
    /// The inter-chart aspect and cross-chart declination orbs print as truncated D°MM′ through one
    /// function (branch O-D3, 1.3.4): J2000 NYC against the secondary natal, A Neptune trine B Mercury
    /// 0°05′ and A Neptune parallel B Neptune 0°59′ (59′58″). Until 1.3.4 the aspect printed "0°05'"
    /// with an apostrophe and the parallel rounded to "1°00′".
    /// </summary>
    [Fact]
    public void ToMarkdown_J2000AndSecondary_PrintsOrbsAsTruncatedDegreesAndMinutes()
    {
        SynastryResult result = _synastryService.Calculate(
            _engine.Calculate(GoldenFixtures.J2000NycInput()),
            _engine.Calculate(GoldenFixtures.SecondaryNatalInput()));

        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        markdown.Should().Contain("| A Neptune | tri | B Mercury | 0\u00b005\u2032 | exact |");
        markdown.Should().Contain(
            "| A Neptune | -19\u00b012\u203247\u2033 | Par | B Neptune | -18\u00b012\u203249\u2033 | 0\u00b059\u2032 |");
    }

    [Fact]
    public void ToMarkdown_Should_ContainSynastryHeader_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().StartWith("# Synastry:",
            "document should start with the synastry header");
    }

    [Fact]
    public void ToMarkdown_Should_ContainBothNames_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain("Person A: Alice",
            "document should contain Person A's name");
        markdown.Should().Contain("Person B: Bob",
            "document should contain Person B's name");
    }

    [Fact]
    public void ToMarkdown_Should_ContainInterChartAspects_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain("## Inter-Chart Aspects",
            "document should contain the inter-chart aspects section");
        markdown.Should().Contain("| A Body | Aspect | B Body | Orb | Notes |",
            "document should contain the aspects table header");
    }

    [Fact]
    public void ToMarkdown_Should_ContainHouseOverlays_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain(
            "House Overlays: Alice's Planets in Bob's Houses",
            "document should contain A-in-B house overlays section");
        markdown.Should().Contain(
            "House Overlays: Bob's Planets in Alice's Houses",
            "document should contain B-in-A house overlays section");
    }

    [Fact]
    public void ToMarkdown_Should_ContainNatalPositions_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain("## Planetary Positions",
            "document should include natal positions from both charts");
        markdown.Should().Contain("## House Cusps",
            "document should include house cusps from both charts");
    }

    [Fact]
    public void ToMarkdown_Should_ContainFooter_When_Generated()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain("*Generated by",
            "document should end with a footer containing version info");
    }

    [Fact]
    public void ToMarkdown_Should_ContainRelationshipType_When_Specified()
    {
        // Arrange
        SynastryResult result = CreateTestSynastryResultWithRelationship(
            RelationshipType.Marriage, "married 15 years");

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().Contain("**Relationship:** Marriage",
            "document should contain the relationship type when specified");
        markdown.Should().Contain("**Relationship Notes:** married 15 years",
            "document should contain the relationship notes when provided");
    }

    [Fact]
    public void ToMarkdown_Should_OmitRelationshipType_When_Unspecified()
    {
        // Arrange — default CreateTestSynastryResult uses Unspecified
        SynastryResult result = CreateTestSynastryResult();

        // Act
        string markdown = SynastryMarkdownFormatter.ToMarkdown(result);

        // Assert
        markdown.Should().NotContain("**Relationship:**",
            "document should not contain relationship line when Unspecified");
    }

    /// <summary>
    /// Create a SynastryResult with relationship type and notes for testing.
    /// </summary>
    private SynastryResult CreateTestSynastryResultWithRelationship(
        RelationshipType relationshipType,
        string? relationshipNotes = null)
    {
        ChartResult personA = _engine.Calculate(new ChartInput
        {
            Name = "Alice",
            LocalDateTime = new DateTime(2000, 1, 1, 7, 0, 0),
            TimeZone = "America/New_York",
            Latitude = 40.7128,
            Longitude = -74.006,
            LocationName = "New York City",
            EventType = "Birth",
        });

        ChartResult personB = _engine.Calculate(new ChartInput
        {
            Name = "Bob",
            LocalDateTime = new DateTime(1990, 6, 15, 14, 0, 0),
            TimeZone = "Europe/London",
            Latitude = 51.5074,
            Longitude = -0.1278,
            LocationName = "London, UK",
            EventType = "Birth",
        });

        return _synastryService.Calculate(personA, personB, relationshipType, relationshipNotes);
    }

    #region Asteroids and Lilith (branch AsteroidsExport, 1.6.0)

    /// <summary>
    /// With both charts carrying the five, the export prints <c>## Inter-Chart Aspects: Asteroids and Lilith</c>
    /// directly after the Inter-Chart Aspects section and its rule, with the same spacing and its own rule after,
    /// before the Vertex section, which since branch Vertex (1.8.0) stands between it and the first House Overlays
    /// heading (R6, scoping decision 8): the opening line, the table with the
    /// inter-chart columns, and the ten rows of Tier B's synastry list, A Ceres conjunct B Uranus at 0°12′ first.
    /// </summary>
    [Fact]
    public void ToMarkdown_SwitchOn_PrintsTheMinorPointSection_AfterInterChartAspects_BeforeTheOverlays()
    {
        SynastryResult result = _synastryService.Calculate(
            _engine.Calculate(GoldenFixtures.J2000NycInput(includeMinorPoints: true)),
            _engine.Calculate(GoldenFixtures.SecondaryNatalInput(includeMinorPoints: true)));
        result.MinorPointAspects.Should().HaveCount(10);

        List<string> lines = [.. SynastryMarkdownFormatter.ToMarkdown(result).Split('\n').Select(l => l.TrimEnd('\r'))];

        int aspects = lines.IndexOf("## Inter-Chart Aspects");
        int section = lines.IndexOf("## Inter-Chart Aspects: Asteroids and Lilith");
        int overlays = lines.FindIndex(l => l.StartsWith("## House Overlays:", StringComparison.Ordinal));
        aspects.Should().BeGreaterThan(0);
        section.Should().BeGreaterThan(aspects);
        overlays.Should().BeGreaterThan(section);
        lines.FindIndex(aspects + 1, l => l.StartsWith("## ", StringComparison.Ordinal)).Should().Be(section, "the section follows the Inter-Chart Aspects section directly");
        int vertex = lines.IndexOf("## Inter-Chart Contacts: Vertex");
        lines.FindIndex(section + 1, l => l.StartsWith("## ", StringComparison.Ordinal)).Should().Be(vertex, "the Vertex section follows it");
        lines.FindIndex(vertex + 1, l => l.StartsWith("## ", StringComparison.Ordinal)).Should().Be(overlays, "and the first House Overlays heading follows that");

        lines[section - 2].Should().Be("---");
        lines[section - 1].Should().BeEmpty();
        lines[section + 1].Should().BeEmpty();
        lines[section + 2].Should().Be(
            "Each chart's Ceres, Pallas, Juno, Vesta and Lilith (Black Moon Lilith, the mean lunar apogee) to the other chart's " +
            "Sun to Pluto, Ascendant and Midheaven: the five Ptolemaic aspects at a 2°00′ orb.");
        lines[section + 3].Should().BeEmpty();
        lines[section + 4].Should().Be("| A Body | Aspect | B Body | Orb | Notes |");
        lines[section + 5].Should().Be("|--------|--------|--------|-----|-------|");
        lines[section + 6].Should().Be("| A Ceres | cnj | B Uranus | 0°12′ |  |");
        lines[section + 7].Should().Be("| B Pallas | tri | A Moon | 0°44′ |  |");
        lines[section + 15].Should().Be("| B Vesta | sqr | A Venus | 1°58′ |  |");
        lines[section + 16].Should().BeEmpty();
        lines[section + 17].Should().Be("---");
        lines[section + 18].Should().BeEmpty();
        (section + 19).Should().Be(vertex);
    }

    #endregion

    #region The Vertex (branch Vertex, 1.8.0)

    /// <summary>The heading of the Vertex section, as the export prints it.</summary>
    private const string VertexHeading = "## Inter-Chart Contacts: Vertex";

    /// <summary>The section's opening line.</summary>
    private const string VertexIntroduction =
        "Each person's Vertex with the other's Sun to Pluto, True Node, Chiron, Ascendant and Midheaven: " +
        "conjunction and opposition only, within 2°00′.";

    /// <summary>The line the section prints when neither Vertex has a contact.</summary>
    private const string NoVertexContactLine = "No point of either chart is within 2°00′ of the other's Vertex.";

    /// <summary>The lines of a synastry export, line endings removed.</summary>
    /// <param name="result">The synastry.</param>
    /// <returns>Its lines.</returns>
    private static List<string> Lines(SynastryResult result) =>
        [.. SynastryMarkdownFormatter.ToMarkdown(result).Split('\n').Select(l => l.TrimEnd('\r'))];

    /// <summary>A synastry with other Vertex contacts, every other member kept.</summary>
    /// <param name="result">The synastry.</param>
    /// <param name="vertexContacts">The contacts the copy carries.</param>
    /// <returns>The copy.</returns>
    private static SynastryResult WithVertexContacts(SynastryResult result, IReadOnlyList<InterChartAspect> vertexContacts) => new()
    {
        PersonA = result.PersonA,
        PersonB = result.PersonB,
        InterChartAspects = result.InterChartAspects,
        MinorPointAspects = result.MinorPointAspects,
        VertexContacts = vertexContacts,
        PersonAInPersonBHouses = result.PersonAInPersonBHouses,
        PersonBInPersonAHouses = result.PersonBInPersonAHouses,
        RelationshipType = result.RelationshipType,
        RelationshipNotes = result.RelationshipNotes,
        EngineVersion = result.EngineVersion,
        CalculatedAt = result.CalculatedAt,
    };

    /// <summary>A contact row built by hand.</summary>
    /// <param name="vertex">The Vertex's name, "A Vertex" or "B Vertex".</param>
    /// <param name="type">Conjunction or opposition.</param>
    /// <param name="point">The other chart's point, prefixed.</param>
    /// <param name="orb">The orb, in degrees.</param>
    /// <param name="note">The note, or null.</param>
    /// <returns>The row.</returns>
    private static InterChartAspect VertexContactRow(string vertex, AspectType type, string point, double orb, string? note = null) => new()
    {
        Body1Name = vertex,
        Body1Longitude = 100.0,
        Body2Name = point,
        Body2Longitude = type == AspectType.Conjunction ? 100.0 + orb : 280.0 + orb,
        Aspect = AspectDefinition.All.Single(definition => definition.Type == type),
        Orb = orb,
        Note = note,
    };

    /// <summary>Three contacts built by hand, in the order a result would carry them.</summary>
    /// <returns>The contacts.</returns>
    private static IReadOnlyList<InterChartAspect> ThreeVertexContacts() =>
    [
        VertexContactRow("B Vertex", AspectType.Conjunction, "A MC", 0.09, "exact"),
        VertexContactRow("A Vertex", AspectType.Opposition, "B Uranus", 0.6011),
        VertexContactRow("A Vertex", AspectType.Conjunction, "B True Node", 1.99),
    ];

    /// <summary>
    /// The section is always printed, directly after the Inter-Chart Aspects section and its rule and before
    /// the first House Overlays heading, with the same spacing and its own rule after. The golden pair, J2000
    /// NYC with the Secondary fixture, has no contact either way, so the section is eight lines: the heading, a
    /// blank, the opening line, a blank, the none line, a blank, a rule and a blank.
    /// </summary>
    [Fact]
    public void ToMarkdown_GoldenPair_PrintsTheVertexSection_WithTheNoneLine_BeforeTheOverlays()
    {
        SynastryResult result = _synastryService.Calculate(
            _engine.Calculate(GoldenFixtures.J2000NycInput()),
            _engine.Calculate(GoldenFixtures.SecondaryNatalInput()));
        result.VertexContacts.Should().BeEmpty();

        List<string> lines = Lines(result);

        int aspects = lines.IndexOf("## Inter-Chart Aspects");
        int section = lines.IndexOf(VertexHeading);
        int overlays = lines.FindIndex(l => l.StartsWith("## House Overlays:", StringComparison.Ordinal));
        aspects.Should().BeGreaterThan(0);
        section.Should().BeGreaterThan(aspects);
        lines.FindIndex(aspects + 1, l => l.StartsWith("## ", StringComparison.Ordinal)).Should().Be(section, "the section follows the Inter-Chart Aspects section directly");

        lines.Skip(section - 2).Take(10).Should().Equal(
            "---",
            string.Empty,
            VertexHeading,
            string.Empty,
            VertexIntroduction,
            string.Empty,
            NoVertexContactLine,
            string.Empty,
            "---",
            string.Empty);
        (section + 8).Should().Be(overlays, "the first House Overlays heading follows the section's rule");
        lines.Count(l => l == VertexHeading).Should().Be(1);
        lines.Should().NotContain("| Vertex | Aspect | Point | Orb | Notes |");
    }

    /// <summary>
    /// When both charts carry the five, the Vertex section comes after the asteroids' inter-chart section and
    /// before the house overlays.
    /// </summary>
    [Fact]
    public void ToMarkdown_BothChartsCarryTheFive_VertexSectionFollowsTheAsteroidsSection()
    {
        SynastryResult result = _synastryService.Calculate(
            _engine.Calculate(GoldenFixtures.J2000NycInput(includeMinorPoints: true)),
            _engine.Calculate(GoldenFixtures.SecondaryNatalInput(includeMinorPoints: true)));

        List<string> lines = Lines(result);

        int asteroids = lines.IndexOf("## Inter-Chart Aspects: Asteroids and Lilith");
        int section = lines.IndexOf(VertexHeading);
        int overlays = lines.FindIndex(l => l.StartsWith("## House Overlays:", StringComparison.Ordinal));
        asteroids.Should().BeGreaterThan(0);
        lines.FindIndex(asteroids + 1, l => l.StartsWith("## ", StringComparison.Ordinal)).Should().Be(section, "the section follows the asteroids' section directly");
        lines[section - 2].Should().Be("---");
        lines[section - 1].Should().BeEmpty();
        (section + 8).Should().Be(overlays);
    }

    /// <summary>
    /// With contacts the section prints a table, Vertex, Aspect, Point, Orb, Notes, one row for each contact in
    /// the result's order: the aspect by its abbreviation, the orb truncated to the minute, the note "exact" or
    /// an empty cell. No none line then.
    /// </summary>
    [Fact]
    public void ToMarkdown_VertexContacts_PrintOneRowForEachContact()
    {
        SynastryResult result = WithVertexContacts(CreateTestSynastryResult(), ThreeVertexContacts());

        List<string> lines = Lines(result);

        int section = lines.IndexOf(VertexHeading);
        lines.Skip(section).Take(12).Should().Equal(
            VertexHeading,
            string.Empty,
            VertexIntroduction,
            string.Empty,
            "| Vertex | Aspect | Point | Orb | Notes |",
            "|--------|--------|-------|-----|-------|",
            "| B Vertex | cnj | A MC | 0°05′ | exact |",
            "| A Vertex | opp | B Uranus | 0°36′ |  |",
            "| A Vertex | cnj | B True Node | 1°59′ |  |",
            string.Empty,
            "---",
            string.Empty);
        lines[section + 12].Should().StartWith("## House Overlays:");
        lines.Should().NotContain(NoVertexContactLine);
    }

    /// <summary>
    /// The section's text does not depend on the machine's regional settings: under de-DE, sv-SE and th-TH it is
    /// the text of en-US.
    /// </summary>
    /// <param name="culture">The culture the export is made under.</param>
    [Theory]
    [MemberData(nameof(CultureScope.OtherCultures), MemberType = typeof(CultureScope))]
    public void ToMarkdown_VertexSection_IsTheSameUnderEveryCulture(string culture)
    {
        SynastryResult result = WithVertexContacts(CreateTestSynastryResult(), ThreeVertexContacts());
        List<string> expected = Section(Lines(result));
        expected.Should().HaveCount(12);
        expected.Should().Contain("| A Vertex | opp | B Uranus | 0°36′ |  |");

        using CultureScope scope = new(culture);
        List<string> under = Section(Lines(result));

        under.Should().Equal(expected);

        static List<string> Section(List<string> lines)
        {
            int start = lines.IndexOf(VertexHeading);
            return start < 0 ? [] : [.. lines.Skip(start).Take(12)];
        }
    }

    #endregion
}
