using AstroCast.Core.Enums;
using AstroCast.Core.Models;
using AstroCast.Core.Services;

using FluentAssertions;

namespace AstroCast.Tests.Services;

/// <summary>
/// Tests for <see cref="AspectPatternFinder"/> on aspect lists built by hand (branch AspectPatterns, 1.8.0;
/// Steve's rulings 1a, 2a and 3a of 2026-12-05): the five patterns, what gives none, the overlaps and the
/// order.
/// </summary>
/// <remarks>
/// A test that expects no pattern first finds the pattern in the list it then spoils, so that it cannot pass
/// against a finder that finds nothing.
/// </remarks>
[Trait("Category", "Unit")]
public sealed class AspectPatternFinderTests
{
    #region The lists

    /// <summary>One row of an aspect list, with the definition <see cref="AspectDefinition.All"/> holds for its type.</summary>
    /// <param name="body1">The first body's name.</param>
    /// <param name="type">The aspect.</param>
    /// <param name="body2">The second body's name.</param>
    /// <param name="orb">The orb, in degrees.</param>
    /// <param name="longitude1">The first body's longitude.</param>
    /// <param name="longitude2">The second body's longitude.</param>
    /// <returns>The row.</returns>
    private static AspectResult Row(
        string body1, AspectType type, string body2, double orb, double longitude1 = 0.0, double longitude2 = 0.0) => new()
        {
            Body1Name = body1,
            Body1Longitude = longitude1,
            Body2Name = body2,
            Body2Longitude = longitude2,
            Aspect = AspectDefinition.All.Single(definition => definition.Type == type),
            Orb = orb,
            IsApplying = false,
        };

    /// <summary>A yod: the Sun and Mars in sextile, both quincunx Saturn at 192.5 degrees.</summary>
    private static List<AspectResult> Yod() =>
    [
        Row("Sun", AspectType.Sextile, "Mars", 1.0, 42.5, 102.5),
        Row("Sun", AspectType.Quincunx, "Saturn", 1.2, 42.5, 192.5),
        Row("Mars", AspectType.Quincunx, "Saturn", 1.6667, 102.5, 192.5),
    ];

    /// <summary>A T-square, J2000 NYC's: the Moon and Saturn in opposition, both square Uranus.</summary>
    private static List<AspectResult> TSquare() =>
    [
        Row("Moon", AspectType.Opposition, "Saturn", 2.92),
        Row("Moon", AspectType.Square, "Uranus", 1.49),
        Row("Saturn", AspectType.Square, "Uranus", 4.41),
    ];

    /// <summary>A grand trine: the Moon, Mercury and Jupiter.</summary>
    private static List<AspectResult> GrandTrine() =>
    [
        Row("Moon", AspectType.Trine, "Mercury", 3.74),
        Row("Mercury", AspectType.Trine, "Jupiter", 2.1),
        Row("Moon", AspectType.Trine, "Jupiter", 0.5),
    ];

    /// <summary>
    /// A grand cross: the Sun opposite Mars and the Moon opposite Jupiter, with the four squares. The last
    /// row names the later planet first.
    /// </summary>
    private static List<AspectResult> GrandCross() =>
    [
        Row("Sun", AspectType.Opposition, "Mars", 1.0),
        Row("Moon", AspectType.Opposition, "Jupiter", 2.0),
        Row("Sun", AspectType.Square, "Moon", 3.0),
        Row("Moon", AspectType.Square, "Mars", 4.0),
        Row("Mars", AspectType.Square, "Jupiter", 5.0),
        Row("Jupiter", AspectType.Square, "Sun", 6.5),
    ];

    /// <summary>
    /// A kite, as Eleanor Hartwell's lunar return holds one: the Sun, Uranus and Pluto in grand trine, Neptune
    /// opposite the Sun and sextile the other two.
    /// </summary>
    private static List<AspectResult> Kite() =>
    [
        Row("Sun", AspectType.Trine, "Uranus", 2.0),
        Row("Uranus", AspectType.Trine, "Pluto", 3.0),
        Row("Sun", AspectType.Trine, "Pluto", 1.0),
        Row("Neptune", AspectType.Opposition, "Sun", 5.94),
        Row("Uranus", AspectType.Sextile, "Neptune", 0.4),
        Row("Neptune", AspectType.Sextile, "Pluto", 2.6),
    ];

    /// <summary>The list that holds one pattern of a kind and nothing else.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The list.</returns>
    private static List<AspectResult> ListFor(AspectPatternType kind) => kind switch
    {
        AspectPatternType.Yod => Yod(),
        AspectPatternType.TSquare => TSquare(),
        AspectPatternType.GrandTrine => GrandTrine(),
        AspectPatternType.GrandCross => GrandCross(),
        AspectPatternType.Kite => Kite(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Every kind with the index of each of its aspects: 3, 3, 3, 6 and 6 rows, 21 cases.</summary>
    public static TheoryData<AspectPatternType, int> EachAspectOfEachKind()
    {
        TheoryData<AspectPatternType, int> cases = [];
        foreach (AspectPatternType kind in Enum.GetValues<AspectPatternType>())
        {
            for (int index = 0; index < ListFor(kind).Count; index++)
            {
                cases.Add(kind, index);
            }
        }

        return cases;
    }

    /// <summary>
    /// One list that holds one pattern of each kind and no other: a kite, a grand cross, a grand trine, a
    /// T-square and a yod, given in that order, the reverse of the order they are listed in, with the widest
    /// orbs falling from the yod's side to the kite's so that neither the list's order nor the orbs give the
    /// order of the kinds.
    /// </summary>
    private static List<AspectResult> OneOfEachKind() =>
    [
        Row("Moon", AspectType.Trine, "Mars", 0.1),
        Row("Mars", AspectType.Trine, "Neptune", 0.1),
        Row("Moon", AspectType.Trine, "Neptune", 0.1),
        Row("Pluto", AspectType.Opposition, "Moon", 0.1),
        Row("Pluto", AspectType.Sextile, "Mars", 0.1),
        Row("Pluto", AspectType.Sextile, "Neptune", 0.1),

        Row("Sun", AspectType.Opposition, "Saturn", 5.0),
        Row("Venus", AspectType.Opposition, "Pluto", 1.0),
        Row("Sun", AspectType.Square, "Venus", 1.0),
        Row("Venus", AspectType.Square, "Saturn", 1.0),
        Row("Saturn", AspectType.Square, "Pluto", 1.0),
        Row("Pluto", AspectType.Square, "Sun", 1.0),

        Row("Saturn", AspectType.Trine, "Uranus", 0.2),
        Row("Uranus", AspectType.Trine, "Neptune", 0.2),
        Row("Saturn", AspectType.Trine, "Neptune", 0.2),

        Row("Venus", AspectType.Opposition, "Mars", 6.0),
        Row("Venus", AspectType.Square, "Jupiter", 1.0),
        Row("Mars", AspectType.Square, "Jupiter", 1.0),

        Row("Sun", AspectType.Sextile, "Moon", 1.0, 10.0, 70.0),
        Row("Sun", AspectType.Quincunx, "Mercury", 1.9, 10.0, 220.0),
        Row("Moon", AspectType.Quincunx, "Mercury", 1.5, 70.0, 220.0),
    ];

    /// <summary>What a list of patterns says, kind by kind, for comparing two findings.</summary>
    /// <param name="patterns">The patterns.</param>
    /// <returns>One line for each pattern.</returns>
    private static List<string> Describe(IReadOnlyList<AspectPattern> patterns) =>
        patterns
            .Select(pattern => string.Join(
                " | ",
                pattern.Type,
                string.Join(", ", pattern.Planets),
                pattern.FocalPlanet ?? "-",
                pattern.WidestOrb.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                pattern.OppositeApexLongitude?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? "-",
                pattern.OpposedPlanet ?? "-"))
            .ToList();

    #endregion

    #region The five patterns

    /// <summary>
    /// A yod: the two outer planets in body order and the apex last, the apex the focal planet, the widest of
    /// the three orbs, and the point opposite the apex, 192.5 + 180 = 12.5 degrees; its aspects are the list's
    /// own rows, the sextile first.
    /// </summary>
    [Fact]
    public void Find_Yod_NamesTheApexLast_WithThePointOppositeIt()
    {
        List<AspectResult> aspects = Yod();

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        AspectPattern yod = patterns.Should().ContainSingle().Subject;
        yod.Type.Should().Be(AspectPatternType.Yod);
        yod.Planets.Should().Equal("Sun", "Mars", "Saturn");
        yod.FocalPlanet.Should().Be("Saturn");
        yod.WidestOrb.Should().Be(1.6667);
        yod.OppositeApexLongitude.Should().BeApproximately(12.5, 1e-9);
        yod.OpposedPlanet.Should().BeNull("only a kite names an opposed planet");
        yod.Aspects.Should().Equal(aspects[0], aspects[1], aspects[2]);
    }

    /// <summary>
    /// The apex's longitude is read from its own rows, whichever body a row names first, and the point
    /// opposite it is brought into 0 to 360: 250 + 180 is 70, and 180 + 180 is 0.
    /// </summary>
    /// <param name="apexLongitude">The apex's longitude.</param>
    /// <param name="apexFirst">Whether the quincunx rows name the apex first.</param>
    /// <param name="expected">The longitude of the point opposite the apex.</param>
    [Theory]
    [InlineData(192.5, false, 12.5)]
    [InlineData(192.5, true, 12.5)]
    [InlineData(250.0, false, 70.0)]
    [InlineData(250.0, true, 70.0)]
    [InlineData(180.0, false, 0.0)]
    [InlineData(20.0, true, 200.0)]
    public void Find_Yod_ReadsTheApexFromItsOwnRows_AndWrapsPast360(double apexLongitude, bool apexFirst, double expected)
    {
        List<AspectResult> aspects = apexFirst
            ?
            [
                Row("Jupiter", AspectType.Sextile, "Pluto", 0.5, 1.0, 2.0),
                Row("Moon", AspectType.Quincunx, "Jupiter", 0.7, apexLongitude, 1.0),
                Row("Moon", AspectType.Quincunx, "Pluto", 0.9, apexLongitude, 2.0),
            ]
            :
            [
                Row("Jupiter", AspectType.Sextile, "Pluto", 0.5, 1.0, 2.0),
                Row("Jupiter", AspectType.Quincunx, "Moon", 0.7, 1.0, apexLongitude),
                Row("Pluto", AspectType.Quincunx, "Moon", 0.9, 2.0, apexLongitude),
            ];

        AspectPattern yod = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        yod.Type.Should().Be(AspectPatternType.Yod);
        yod.Planets.Should().Equal(["Jupiter", "Pluto", "Moon"], "the apex is last though the Moon comes first in body order");
        yod.FocalPlanet.Should().Be("Moon");
        yod.OppositeApexLongitude.Should().BeApproximately(expected, 1e-9);
    }

    /// <summary>
    /// A T-square, J2000 NYC's: the ends of the opposition in body order and the focal planet last, the
    /// widest orb the square's 4.41; its aspects the opposition, then the two squares.
    /// </summary>
    [Fact]
    public void Find_TSquare_NamesTheFocalPlanetLast()
    {
        List<AspectResult> aspects = TSquare();

        AspectPattern square = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        square.Type.Should().Be(AspectPatternType.TSquare);
        square.Planets.Should().Equal("Moon", "Saturn", "Uranus");
        square.FocalPlanet.Should().Be("Uranus");
        square.WidestOrb.Should().Be(4.41);
        square.OppositeApexLongitude.Should().BeNull("only a yod has an apex");
        square.OpposedPlanet.Should().BeNull();
        square.Aspects.Should().Equal(aspects[0], aspects[1], aspects[2]);
    }

    /// <summary>
    /// The focal planet is last even when it comes first in body order, as Mercury does in Eleanor Hartwell's
    /// lunar return: "Mars, Pluto, Mercury". The rows are given squares first and name the later body first.
    /// </summary>
    [Fact]
    public void Find_TSquare_AFocalPlanetEarlierInBodyOrder_IsStillLast()
    {
        List<AspectResult> aspects =
        [
            Row("Pluto", AspectType.Square, "Mercury", 1.17),
            Row("Mercury", AspectType.Square, "Mars", 0.3),
            Row("Pluto", AspectType.Opposition, "Mars", 0.9),
        ];

        AspectPattern square = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        square.Type.Should().Be(AspectPatternType.TSquare);
        square.Planets.Should().Equal("Mars", "Pluto", "Mercury");
        square.FocalPlanet.Should().Be("Mercury");
        square.WidestOrb.Should().Be(1.17);
        square.Aspects.Should().Equal(
            [aspects[2], aspects[1], aspects[0]], "the opposition, then the square of the earlier end, Mars, then Pluto's");
    }

    /// <summary>A grand trine: its three planets in body order, no focal planet, the widest of the three orbs.</summary>
    [Fact]
    public void Find_GrandTrine_HasNoFocalPlanet()
    {
        List<AspectResult> aspects = GrandTrine();

        AspectPattern trine = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        trine.Type.Should().Be(AspectPatternType.GrandTrine);
        trine.Planets.Should().Equal("Moon", "Mercury", "Jupiter");
        trine.FocalPlanet.Should().BeNull();
        trine.WidestOrb.Should().Be(3.74);
        trine.OppositeApexLongitude.Should().BeNull();
        trine.OpposedPlanet.Should().BeNull();
        trine.Aspects.Should().Equal(aspects[0], aspects[1], aspects[2]);
    }

    /// <summary>
    /// A grand cross is found once, whatever planet the search starts from, and its four T-squares are not
    /// listed (ruling 2a): four planets in body order, no focal planet, the widest of the six orbs, the two
    /// oppositions first among its aspects.
    /// </summary>
    [Fact]
    public void Find_GrandCross_IsFoundOnce_AndHidesItsFourTSquares()
    {
        List<AspectResult> aspects = GrandCross();

        AspectPattern cross = AspectPatternFinder.Find(aspects).Should().ContainSingle(
            "the cross is one row: not four crosses, and none of its four T-squares").Subject;

        cross.Type.Should().Be(AspectPatternType.GrandCross);
        cross.Planets.Should().Equal("Sun", "Moon", "Mars", "Jupiter");
        cross.FocalPlanet.Should().BeNull();
        cross.WidestOrb.Should().Be(6.5);
        cross.OppositeApexLongitude.Should().BeNull();
        cross.OpposedPlanet.Should().BeNull();
        cross.Aspects.Should().Equal(aspects[0], aspects[1], aspects[2], aspects[3], aspects[4], aspects[5]);
    }

    /// <summary>
    /// A kite is listed and its grand trine is not (ruling 2a). Its focal planet is the fourth planet, which
    /// makes the opposition and both sextiles, and the pattern names the grand-trine planet it opposes
    /// (ruling 3a): the trine's planets in body order, then the focal planet.
    /// </summary>
    [Fact]
    public void Find_Kite_NamesTheFourthPlanetAsFocal_AndThePlanetItOpposes_AndHidesItsGrandTrine()
    {
        List<AspectResult> aspects = Kite();

        AspectPattern kite = AspectPatternFinder.Find(aspects).Should().ContainSingle(
            "the kite is listed and its grand trine is not").Subject;

        kite.Type.Should().Be(AspectPatternType.Kite);
        kite.Planets.Should().Equal("Sun", "Uranus", "Pluto", "Neptune");
        kite.FocalPlanet.Should().Be("Neptune");
        kite.OpposedPlanet.Should().Be("Sun");
        kite.WidestOrb.Should().Be(5.94);
        kite.OppositeApexLongitude.Should().BeNull();
        kite.Aspects.Should().Equal(aspects[0], aspects[1], aspects[2], aspects[3], aspects[4], aspects[5]);
    }

    /// <summary>One grand trine with two kites gives two kites and no grand trine.</summary>
    [Fact]
    public void Find_OneGrandTrineWithTwoKites_GivesTwoKitesAndNoGrandTrine()
    {
        List<AspectResult> aspects =
        [
            Row("Sun", AspectType.Trine, "Mars", 1.0),
            Row("Mars", AspectType.Trine, "Saturn", 1.0),
            Row("Sun", AspectType.Trine, "Saturn", 1.0),
            Row("Moon", AspectType.Opposition, "Sun", 4.0),
            Row("Moon", AspectType.Sextile, "Mars", 1.0),
            Row("Moon", AspectType.Sextile, "Saturn", 1.0),
            Row("Mars", AspectType.Opposition, "Jupiter", 2.0),
            Row("Sun", AspectType.Sextile, "Jupiter", 1.0),
            Row("Jupiter", AspectType.Sextile, "Saturn", 1.0),
        ];

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        patterns.Should().HaveCount(2);
        patterns.Should().OnlyContain(pattern => pattern.Type == AspectPatternType.Kite);
        patterns[0].Planets.Should().Equal(["Sun", "Mars", "Saturn", "Jupiter"], "its widest orb, 2.0, is the tighter");
        patterns[0].FocalPlanet.Should().Be("Jupiter");
        patterns[0].OpposedPlanet.Should().Be("Mars");
        patterns[1].Planets.Should().Equal("Sun", "Mars", "Saturn", "Moon");
        patterns[1].FocalPlanet.Should().Be("Moon");
        patterns[1].OpposedPlanet.Should().Be("Sun");
    }

    /// <summary>
    /// T-squares that share a focal planet are each listed (ruling 2a), as in Daniel Whitfield's 1966 solar
    /// return: Saturn opposite the Moon, Uranus and Pluto in turn, all four square Venus. Three rows, the
    /// tightest first.
    /// </summary>
    [Fact]
    public void Find_ThreeTSquaresOnOneFocalPlanet_GivesThreeRows()
    {
        List<AspectResult> aspects =
        [
            Row("Moon", AspectType.Opposition, "Saturn", 6.92),
            Row("Saturn", AspectType.Opposition, "Uranus", 3.72),
            Row("Saturn", AspectType.Opposition, "Pluto", 2.57),
            Row("Moon", AspectType.Square, "Venus", 5.0),
            Row("Venus", AspectType.Square, "Saturn", 1.9),
            Row("Venus", AspectType.Square, "Uranus", 1.8),
            Row("Venus", AspectType.Square, "Pluto", 0.7),
        ];

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        patterns.Should().HaveCount(3);
        patterns.Should().OnlyContain(pattern => pattern.Type == AspectPatternType.TSquare && pattern.FocalPlanet == "Venus");
        patterns[0].Planets.Should().Equal("Saturn", "Pluto", "Venus");
        patterns[0].WidestOrb.Should().Be(2.57);
        patterns[1].Planets.Should().Equal("Saturn", "Uranus", "Venus");
        patterns[1].WidestOrb.Should().Be(3.72);
        patterns[2].Planets.Should().Equal("Moon", "Saturn", "Venus");
        patterns[2].WidestOrb.Should().Be(6.92);
    }

    #endregion

    #region What gives no pattern

    /// <summary>
    /// A pattern needs every one of its aspects: with any one of them missing from the list, no pattern of
    /// that kind is found.
    /// </summary>
    /// <param name="kind">The kind of pattern.</param>
    /// <param name="index">The index of the aspect taken out of its list.</param>
    [Theory]
    [MemberData(nameof(EachAspectOfEachKind))]
    public void Find_WithOneAspectMissing_FindsNoPatternOfThatKind(AspectPatternType kind, int index)
    {
        List<AspectResult> aspects = ListFor(kind);
        AspectPatternFinder.Find(aspects).Should().ContainSingle(pattern => pattern.Type == kind, "the whole list holds the pattern");

        aspects.RemoveAt(index);

        AspectPatternFinder.Find(aspects).Should().NotContain(pattern => pattern.Type == kind);
    }

    /// <summary>
    /// Each aspect must be in the list with its own type: with any one of them of another type, the pair in
    /// the list all the same, no pattern of that kind is found.
    /// </summary>
    /// <param name="kind">The kind of pattern.</param>
    /// <param name="index">The index of the aspect whose type is changed.</param>
    [Theory]
    [MemberData(nameof(EachAspectOfEachKind))]
    public void Find_WithOneAspectOfTheWrongType_FindsNoPatternOfThatKind(AspectPatternType kind, int index)
    {
        List<AspectResult> aspects = ListFor(kind);
        AspectPatternFinder.Find(aspects).Should().ContainSingle(pattern => pattern.Type == kind, "the whole list holds the pattern");

        AspectResult row = aspects[index];
        AspectType other = row.Aspect.Type switch
        {
            AspectType.Opposition => AspectType.Conjunction,
            AspectType.Square => AspectType.Trine,
            AspectType.Trine => AspectType.Square,
            AspectType.Sextile => AspectType.Trine,
            _ => AspectType.Sextile,
        };
        aspects[index] = Row(row.Body1Name, other, row.Body2Name, row.Orb, row.Body1Longitude, row.Body2Longitude);

        AspectPatternFinder.Find(aspects).Should().NotContain(pattern => pattern.Type == kind);
    }

    /// <summary>
    /// A kite that lacks its opposition or one of its sextiles is its grand trine, which is then listed.
    /// </summary>
    /// <param name="index">The index of the kite's aspect taken out: 3 the opposition, 4 and 5 the sextiles.</param>
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Find_AKiteWithoutItsOppositionOrASextile_IsItsGrandTrine(int index)
    {
        List<AspectResult> aspects = Kite();
        aspects.RemoveAt(index);

        AspectPattern trine = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        trine.Type.Should().Be(AspectPatternType.GrandTrine);
        trine.Planets.Should().Equal("Sun", "Uranus", "Pluto");
        trine.WidestOrb.Should().Be(3.0);
    }

    /// <summary>
    /// A grand cross that lacks one square is no cross, and the two T-squares that do not need that square
    /// are listed, the tighter first.
    /// </summary>
    [Fact]
    public void Find_AGrandCrossWithoutOneSquare_IsItsTwoRemainingTSquares()
    {
        List<AspectResult> aspects = GrandCross();
        aspects.RemoveAt(2);

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        patterns.Should().HaveCount(2);
        patterns.Should().OnlyContain(pattern => pattern.Type == AspectPatternType.TSquare);
        patterns[0].Planets.Should().Equal("Moon", "Jupiter", "Mars");
        patterns[0].WidestOrb.Should().Be(5.0);
        patterns[1].Planets.Should().Equal("Sun", "Mars", "Jupiter");
        patterns[1].WidestOrb.Should().Be(6.5);
    }

    /// <summary>
    /// Only the ten planets, the Sun to Pluto, form a pattern (ruling 1a): an aspect with the True Node,
    /// Chiron, the Ascendant, the Midheaven or a minor point is never read, as the focal planet of a
    /// T-square, as an end of its opposition or as a planet of a grand trine. The same lists with Pluto in
    /// the point's place hold the pattern.
    /// </summary>
    /// <param name="point">The point that is not one of the ten planets.</param>
    [Theory]
    [InlineData("True Node")]
    [InlineData("Chiron")]
    [InlineData("ASC")]
    [InlineData("MC")]
    [InlineData("Ceres")]
    [InlineData("Lilith")]
    public void Find_AnAspectWithAPointThatIsNotOneOfTheTenPlanets_IsNeverRead(string point)
    {
        static List<AspectResult> AsFocal(string name) =>
        [
            Row("Moon", AspectType.Opposition, "Saturn", 2.0),
            Row("Moon", AspectType.Square, name, 1.0),
            Row("Saturn", AspectType.Square, name, 3.0),
        ];
        static List<AspectResult> AsAnEnd(string name) =>
        [
            Row("Moon", AspectType.Opposition, name, 2.0),
            Row("Moon", AspectType.Square, "Uranus", 1.0),
            Row("Uranus", AspectType.Square, name, 3.0),
        ];
        static List<AspectResult> InATrine(string name) =>
        [
            Row("Sun", AspectType.Trine, "Mars", 2.0),
            Row("Mars", AspectType.Trine, name, 1.0),
            Row("Sun", AspectType.Trine, name, 3.0),
        ];

        AspectPatternFinder.Find(AsFocal("Pluto")).Should().ContainSingle(pattern => pattern.Type == AspectPatternType.TSquare);
        AspectPatternFinder.Find(AsAnEnd("Pluto")).Should().ContainSingle(pattern => pattern.Type == AspectPatternType.TSquare);
        AspectPatternFinder.Find(InATrine("Pluto")).Should().ContainSingle(pattern => pattern.Type == AspectPatternType.GrandTrine);

        AspectPatternFinder.Find(AsFocal(point)).Should().BeEmpty();
        AspectPatternFinder.Find(AsAnEnd(point)).Should().BeEmpty();
        AspectPatternFinder.Find(InATrine(point)).Should().BeEmpty();
    }

    /// <summary>
    /// Rows with other points, and rows of other aspects, beside a pattern's own leave it as it is: the list
    /// is J2000 NYC's T-square among rows with the True Node, Chiron and the angles.
    /// </summary>
    [Fact]
    public void Find_RowsWithOtherPoints_DoNotDisturbAPattern()
    {
        List<AspectResult> aspects =
        [
            Row("Sun", AspectType.Trine, "Saturn", 0.03),
            Row("Pluto", AspectType.Conjunction, "Chiron", 0.16),
            Row("Neptune", AspectType.Opposition, "True Node", 0.75),
            Row("Moon", AspectType.Square, "Uranus", 1.49),
            Row("Moon", AspectType.Opposition, "Saturn", 2.92),
            Row("Jupiter", AspectType.Opposition, "MC", 3.2),
            Row("Saturn", AspectType.Square, "Uranus", 4.41),
            Row("Neptune", AspectType.Square, "MC", 4.72),
            Row("True Node", AspectType.Square, "MC", 5.49),
            Row("Saturn", AspectType.Square, "True Node", 6.44),
        ];

        AspectPattern square = AspectPatternFinder.Find(aspects).Should().ContainSingle().Subject;

        square.Type.Should().Be(AspectPatternType.TSquare);
        square.Planets.Should().Equal("Moon", "Saturn", "Uranus");
        square.Aspects.Should().Equal(aspects[4], aspects[3], aspects[6]);
    }

    /// <summary>A list that is not given is refused, and an empty one holds no pattern.</summary>
    [Fact]
    public void Find_ANullListIsRefused_AndAnEmptyOneHoldsNone()
    {
        Action act = () => AspectPatternFinder.Find(null!);

        act.Should().Throw<ArgumentNullException>();
        AspectPatternFinder.Find([]).Should().BeEmpty();
    }

    #endregion

    #region The order

    /// <summary>
    /// The kinds are listed in the order yod, T-square, grand trine, grand cross, kite, whatever the list's
    /// order and whatever their orbs.
    /// </summary>
    [Fact]
    public void Find_ListsTheKindsInOrder_YodTSquareGrandTrineGrandCrossKite()
    {
        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(OneOfEachKind());

        patterns.Select(pattern => pattern.Type).Should().Equal(
            AspectPatternType.Yod,
            AspectPatternType.TSquare,
            AspectPatternType.GrandTrine,
            AspectPatternType.GrandCross,
            AspectPatternType.Kite);
        patterns[0].Planets.Should().Equal("Sun", "Moon", "Mercury");
        patterns[0].OppositeApexLongitude.Should().BeApproximately(40.0, 1e-9);
        patterns[1].Planets.Should().Equal("Venus", "Mars", "Jupiter");
        patterns[2].Planets.Should().Equal("Saturn", "Uranus", "Neptune");
        patterns[3].Planets.Should().Equal("Sun", "Venus", "Saturn", "Pluto");
        patterns[4].Planets.Should().Equal("Moon", "Mars", "Neptune", "Pluto");
        patterns[4].OpposedPlanet.Should().Be("Moon");
        patterns.Select(pattern => pattern.WidestOrb).Should().Equal(1.9, 6.0, 0.2, 5.0, 0.1);
    }

    /// <summary>Within a kind the pattern with the tightest widest orb comes first.</summary>
    [Fact]
    public void Find_WithinAKind_TheTightestWidestOrbComesFirst()
    {
        List<AspectResult> aspects =
        [
            Row("Sun", AspectType.Trine, "Moon", 6.0),
            Row("Moon", AspectType.Trine, "Mercury", 1.0),
            Row("Sun", AspectType.Trine, "Mercury", 1.0),
            Row("Venus", AspectType.Trine, "Mars", 2.0),
            Row("Mars", AspectType.Trine, "Jupiter", 0.5),
            Row("Venus", AspectType.Trine, "Jupiter", 0.5),
            Row("Saturn", AspectType.Trine, "Uranus", 4.0),
            Row("Uranus", AspectType.Trine, "Neptune", 3.0),
            Row("Saturn", AspectType.Trine, "Neptune", 3.5),
        ];

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        patterns.Select(pattern => pattern.WidestOrb).Should().Equal(2.0, 4.0, 6.0);
        patterns[0].Planets.Should().Equal("Venus", "Mars", "Jupiter");
        patterns[1].Planets.Should().Equal("Saturn", "Uranus", "Neptune");
        patterns[2].Planets.Should().Equal("Sun", "Moon", "Mercury");
    }

    /// <summary>
    /// A tie on the widest orb goes by the members' body order, the Sun to Pluto, as in the golden Davison
    /// chart, whose two T-squares share their widest aspect: the Moon's comes before Mars's, though the list
    /// gives Mars's rows first.
    /// </summary>
    [Fact]
    public void Find_ATieOnTheWidestOrb_GoesByTheMembersBodyOrder()
    {
        List<AspectResult> aspects =
        [
            Row("Mars", AspectType.Opposition, "Pluto", 2.0),
            Row("Mars", AspectType.Square, "Jupiter", 4.0),
            Row("Jupiter", AspectType.Square, "Pluto", 5.49),
            Row("Moon", AspectType.Opposition, "Pluto", 1.0),
            Row("Moon", AspectType.Square, "Jupiter", 3.0),
        ];

        IReadOnlyList<AspectPattern> patterns = AspectPatternFinder.Find(aspects);

        patterns.Should().HaveCount(2);
        patterns.Select(pattern => pattern.WidestOrb).Should().Equal(5.49, 5.49);
        patterns[0].Planets.Should().Equal("Moon", "Pluto", "Jupiter");
        patterns[1].Planets.Should().Equal("Mars", "Pluto", "Jupiter");
    }

    /// <summary>
    /// Each distinct pattern is found once, and the same patterns are found in the same order, whatever the
    /// list's order and whichever body a row names first.
    /// </summary>
    [Fact]
    public void Find_DoesNotDependOnTheListsOrder_NorOnWhichBodyARowNamesFirst()
    {
        List<AspectResult> aspects = OneOfEachKind();
        List<AspectResult> turned = aspects
            .AsEnumerable()
            .Reverse()
            .Select(row => Row(row.Body2Name, row.Aspect.Type, row.Body1Name, row.Orb, row.Body2Longitude, row.Body1Longitude))
            .ToList();

        IReadOnlyList<AspectPattern> found = AspectPatternFinder.Find(aspects);
        IReadOnlyList<AspectPattern> foundTurned = AspectPatternFinder.Find(turned);

        found.Should().HaveCount(5);
        Describe(foundTurned).Should().Equal(Describe(found));
    }

    #endregion
}
