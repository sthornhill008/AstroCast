using AstroCast.Core.Enums;
using AstroCast.Core.Models;
using AstroCast.Core.Services;

using AstroCast.Tests.Formatting;

using FluentAssertions;

namespace AstroCast.Tests.Services;

/// <summary>
/// Tests for <see cref="VertexContactFinder"/> on positions built by hand (branch Vertex, 1.8.0; Steve's
/// ruling 2a of 2026-12-05): a conjunction or an opposition within 2 degrees, inclusive, of one of the twelve
/// bodies, tightest first.
/// </summary>
/// <remarks>
/// A test that expects a body not to be found puts another body in contact beside it, so that it cannot pass
/// against a finder that finds nothing.
/// </remarks>
[Trait("Category", "Unit")]
public sealed class VertexContactFinderTests
{
    /// <summary>The Vertex most tests use, far from 0 and 360 degrees.</summary>
    private const double Vertex = 100.0;

    /// <summary>How closely an orb computed from two longitudes is compared.</summary>
    private const double OrbTolerance = 1e-9;

    #region What is found

    /// <summary>The orb is 2 degrees.</summary>
    [Fact]
    public void Orb_IsTwoDegrees()
    {
        VertexContactFinder.Orb.Should().Be(2.0);
    }

    /// <summary>
    /// A body within the orb of the Vertex is a conjunction, and one within the orb of the point opposite it
    /// an opposition, each with its own orb and the name its position carries.
    /// </summary>
    [Fact]
    public void Find_AConjunctionAndAnOpposition_AreFoundWithTheirOrbs()
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(CelestialBodyId.Sun, "Sun", 101.25),
            VertexSamples.Position(CelestialBodyId.Moon, "Moon", 279.5),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Should().HaveCount(2);
        contacts[0].Body.Should().Be("Moon");
        contacts[0].Aspect.Should().Be(AspectType.Opposition);
        contacts[0].Orb.Should().BeApproximately(0.5, OrbTolerance);
        contacts[1].Body.Should().Be("Sun");
        contacts[1].Aspect.Should().Be(AspectType.Conjunction);
        contacts[1].Orb.Should().BeApproximately(1.25, OrbTolerance);
    }

    /// <summary>
    /// Each of the twelve bodies is read: the Sun to Pluto, the True Node and Chiron, each named as its
    /// position names it.
    /// </summary>
    [Fact]
    public void Find_ReadsEachOfTheTwelveBodies_ByThePositionsName()
    {
        List<PlanetPosition> positions = [];
        for (int i = 0; i < VertexSamples.Twelve.Length; i++)
        {
            (CelestialBodyId body, string name) = VertexSamples.Twelve[i];
            positions.Add(VertexSamples.Position(body, name, Vertex + (0.125 * (i + 1))));
        }

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Select(contact => contact.Body).Should().Equal(
            "Sun", "Moon", "Mercury", "Venus", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "True Node", "Chiron");
        contacts.Should().OnlyContain(contact => contact.Aspect == AspectType.Conjunction);
        contacts[11].Orb.Should().BeApproximately(1.5, OrbTolerance);
    }

    /// <summary>An orb of exactly 2 degrees is in orb, either side of the Vertex and either side of the point opposite it.</summary>
    /// <param name="longitude">The body's longitude.</param>
    /// <param name="expected">The contact expected.</param>
    [Theory]
    [InlineData(102.0, AspectType.Conjunction)]
    [InlineData(98.0, AspectType.Conjunction)]
    [InlineData(282.0, AspectType.Opposition)]
    [InlineData(278.0, AspectType.Opposition)]
    public void Find_AnOrbOfExactlyTwoDegrees_IsIncluded(double longitude, AspectType expected)
    {
        List<PlanetPosition> positions = [VertexSamples.Position(CelestialBodyId.Mars, "Mars", longitude)];

        VertexContact contact = VertexContactFinder.Find(Vertex, positions).Should().ContainSingle().Subject;

        contact.Body.Should().Be("Mars");
        contact.Aspect.Should().Be(expected);
        contact.Orb.Should().Be(2.0);
    }

    /// <summary>An orb a little over 2 degrees is out of orb, either side of the Vertex and either side of the point opposite it.</summary>
    /// <param name="longitude">The body's longitude, a ten-thousandth of a degree beyond the orb.</param>
    [Theory]
    [InlineData(102.0001)]
    [InlineData(97.9999)]
    [InlineData(282.0001)]
    [InlineData(277.9999)]
    public void Find_AnOrbALittleOverTwoDegrees_IsExcluded(double longitude)
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(CelestialBodyId.Mars, "Mars", longitude),
            VertexSamples.Position(CelestialBodyId.Venus, "Venus", 100.5),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Should().ContainSingle().Which.Body.Should().Be("Venus", "Mars is a ten-thousandth of a degree out of orb");
    }

    /// <summary>
    /// The separation is the shorter way round the circle: a Vertex and a body either side of 0 degrees are in
    /// conjunction, and an opposition is found whichever of the two is past 180 degrees from the other, the body
    /// short of the opposite point or beyond it.
    /// </summary>
    /// <param name="vertex">The Vertex's longitude.</param>
    /// <param name="longitude">The body's longitude.</param>
    /// <param name="expected">The contact expected.</param>
    /// <param name="orb">Its orb.</param>
    [Theory]
    [InlineData(359.5, 0.5, AspectType.Conjunction, 1.0)]
    [InlineData(0.5, 359.5, AspectType.Conjunction, 1.0)]
    [InlineData(359.0, 180.5, AspectType.Opposition, 1.5)]
    [InlineData(1.0, 179.5, AspectType.Opposition, 1.5)]
    [InlineData(0.25, 181.75, AspectType.Opposition, 1.5)]
    [InlineData(100.0, 279.0, AspectType.Opposition, 1.0)]
    [InlineData(100.0, 281.0, AspectType.Opposition, 1.0)]
    [InlineData(280.0, 99.0, AspectType.Opposition, 1.0)]
    [InlineData(280.0, 101.0, AspectType.Opposition, 1.0)]
    public void Find_WrapsPastZero_AndFindsAnOppositionEitherSideOf180(
        double vertex, double longitude, AspectType expected, double orb)
    {
        List<PlanetPosition> positions = [VertexSamples.Position(CelestialBodyId.Saturn, "Saturn", longitude)];

        VertexContact contact = VertexContactFinder.Find(vertex, positions).Should().ContainSingle().Subject;

        contact.Aspect.Should().Be(expected);
        contact.Orb.Should().BeApproximately(orb, OrbTolerance);
    }

    #endregion

    #region What is not found

    /// <summary>Only a conjunction and an opposition are contacts: a body in sextile, square or trine to the Vertex is not one.</summary>
    [Fact]
    public void Find_ASextileSquareOrTrine_IsNoContact()
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(CelestialBodyId.Sun, "Sun", 160.0),
            VertexSamples.Position(CelestialBodyId.Moon, "Moon", 190.0),
            VertexSamples.Position(CelestialBodyId.Mercury, "Mercury", 220.0),
            VertexSamples.Position(CelestialBodyId.Venus, "Venus", 10.0),
            VertexSamples.Position(CelestialBodyId.Jupiter, "Jupiter", 280.0),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Should().ContainSingle().Which.Body.Should().Be("Jupiter", "only Jupiter stands on the Vertex's axis");
    }

    /// <summary>
    /// A minor point is never read, whatever list it stands in: Ceres, Pallas, Juno, Vesta or the mean apogee
    /// exactly on the Vertex is no contact, while a planet beside it is.
    /// </summary>
    /// <param name="minorPoint">The minor point.</param>
    [Theory]
    [InlineData(CelestialBodyId.Ceres)]
    [InlineData(CelestialBodyId.Pallas)]
    [InlineData(CelestialBodyId.Juno)]
    [InlineData(CelestialBodyId.Vesta)]
    [InlineData(CelestialBodyId.MeanApogee)]
    public void Find_AMinorPoint_IsNeverRead(CelestialBodyId minorPoint)
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(minorPoint, "The minor point", Vertex),
            VertexSamples.Position(minorPoint, "The minor point opposite", Vertex + 180.0),
            VertexSamples.Position(CelestialBodyId.Pluto, "Pluto", 101.0),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Should().ContainSingle().Which.Body.Should().Be("Pluto");
    }

    /// <summary>A null list is refused; an empty one, and one with no body in orb, holds no contact.</summary>
    [Fact]
    public void Find_ANullListIsRefused_AndAnEmptyOneHoldsNone()
    {
        Action act = () => VertexContactFinder.Find(Vertex, null!);

        act.Should().Throw<ArgumentNullException>();
        VertexContactFinder.Find(Vertex, []).Should().BeEmpty();
        VertexContactFinder.Find(Vertex, VertexSamples.TwelvePositions()).Should().BeEmpty();
    }

    #endregion

    #region The order

    /// <summary>
    /// The contacts run tightest first, and contacts of one orb stand in the order of the positions given,
    /// conjunctions and oppositions alike.
    /// </summary>
    [Fact]
    public void Find_OrdersTightestFirst_AndATieByThePositionsOrder()
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(CelestialBodyId.Mars, "Mars", 101.0),
            VertexSamples.Position(CelestialBodyId.Sun, "Sun", 100.5),
            VertexSamples.Position(CelestialBodyId.Venus, "Venus", 281.0),
            VertexSamples.Position(CelestialBodyId.Moon, "Moon", 99.0),
            VertexSamples.Position(CelestialBodyId.Chiron, "Chiron", 278.25),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Select(contact => $"{contact.Body} {contact.Aspect}").Should().Equal(
            "Sun Conjunction", "Mars Conjunction", "Venus Opposition", "Moon Conjunction", "Chiron Opposition");
        contacts.Select(contact => contact.Orb).Should().Equal(0.5, 1.0, 1.0, 1.0, 1.75);
    }

    /// <summary>The same positions in another order give the same contacts, a tie following the new order.</summary>
    [Fact]
    public void Find_ATie_FollowsTheOrderGiven()
    {
        List<PlanetPosition> positions =
        [
            VertexSamples.Position(CelestialBodyId.Moon, "Moon", 99.0),
            VertexSamples.Position(CelestialBodyId.Venus, "Venus", 281.0),
            VertexSamples.Position(CelestialBodyId.Mars, "Mars", 101.0),
        ];

        IReadOnlyList<VertexContact> contacts = VertexContactFinder.Find(Vertex, positions);

        contacts.Select(contact => contact.Body).Should().Equal("Moon", "Venus", "Mars");
    }

    #endregion
}
