using AstroCast.Core.Enums;
using AstroCast.Core.Models;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// Positions, houses and chart copies for the Vertex tests (branch Vertex, 1.8.0), so a test can put a body or
/// an angle where it wants it against a Vertex it chose: no golden pair holds an inter-chart Vertex contact,
/// and no golden chart holds two contacts of its own.
/// </summary>
internal static class VertexSamples
{
    /// <summary>The twelve bodies a Vertex contact may name, with the names their positions carry, in body order.</summary>
    internal static readonly (CelestialBodyId Body, string Name)[] Twelve =
    [
        (CelestialBodyId.Sun, "Sun"),
        (CelestialBodyId.Moon, "Moon"),
        (CelestialBodyId.Mercury, "Mercury"),
        (CelestialBodyId.Venus, "Venus"),
        (CelestialBodyId.Mars, "Mars"),
        (CelestialBodyId.Jupiter, "Jupiter"),
        (CelestialBodyId.Saturn, "Saturn"),
        (CelestialBodyId.Uranus, "Uranus"),
        (CelestialBodyId.Neptune, "Neptune"),
        (CelestialBodyId.Pluto, "Pluto"),
        (CelestialBodyId.TrueNode, "True Node"),
        (CelestialBodyId.Chiron, "Chiron"),
    ];

    /// <summary>A position built by hand: a body at a longitude, on the ecliptic and standing still.</summary>
    /// <param name="body">The body.</param>
    /// <param name="name">The name the position carries.</param>
    /// <param name="longitude">The ecliptic longitude, in degrees.</param>
    /// <returns>The position.</returns>
    internal static PlanetPosition Position(CelestialBodyId body, string name, double longitude) => new()
    {
        Body = body,
        Name = name,
        Longitude = longitude,
        Latitude = 0.0,
        Distance = 1.0,
        SpeedInLongitude = 0.0,
        SpeedInLatitude = 0.0,
        SpeedInDistance = 0.0,
    };

    /// <summary>
    /// The twelve bodies, each at a longitude of its own: the one given for its name, else 150 degrees plus its
    /// place in body order (150 to 161), far from the Vertices the tests choose and from the points opposite them.
    /// </summary>
    /// <param name="placed">The bodies the test places, by name, with their longitudes.</param>
    /// <returns>The twelve positions, in body order.</returns>
    internal static List<PlanetPosition> TwelvePositions(params (string Name, double Longitude)[] placed)
    {
        List<PlanetPosition> positions = new(Twelve.Length);
        for (int i = 0; i < Twelve.Length; i++)
        {
            (CelestialBodyId body, string name) = Twelve[i];
            double longitude = 150.0 + i;
            foreach ((string placedName, double placedLongitude) in placed)
            {
                if (string.Equals(placedName, name, StringComparison.Ordinal))
                {
                    longitude = placedLongitude;
                }
            }

            positions.Add(Position(body, name, longitude));
        }

        return positions;
    }

    /// <summary>A chart's houses with another Vertex, and another Ascendant and Midheaven where given.</summary>
    /// <param name="source">The houses to copy.</param>
    /// <param name="vertex">The Vertex's longitude.</param>
    /// <param name="ascendant">The Ascendant's longitude, or <see langword="null"/> to keep the source's.</param>
    /// <param name="midheaven">The Midheaven's longitude, or <see langword="null"/> to keep the source's.</param>
    /// <returns>The houses, the cusps and every other member kept.</returns>
    internal static HouseData Houses(HouseData source, double vertex, double? ascendant = null, double? midheaven = null) => new()
    {
        Cusps = source.Cusps,
        Ascendant = ascendant ?? source.Ascendant,
        Midheaven = midheaven ?? source.Midheaven,
        Armc = source.Armc,
        Vertex = vertex,
        Obliquity = source.Obliquity,
        GeographicLatitude = source.GeographicLatitude,
    };

    /// <summary>
    /// A copy of a cast chart with other houses, positions, minor points, Vertex house and Vertex contacts,
    /// every other member kept, so a test can hand a service or a formatter a Vertex the chart was not cast
    /// with.
    /// </summary>
    /// <param name="chart">The cast chart.</param>
    /// <param name="houses">The copy's houses, or <see langword="null"/> to keep the chart's.</param>
    /// <param name="positions">The copy's positions, or <see langword="null"/> to keep the chart's.</param>
    /// <param name="minorPoints">The copy's minor points, or <see langword="null"/> to keep the chart's.</param>
    /// <param name="vertexHouse">The copy's Vertex house.</param>
    /// <param name="vertexContacts">The copy's Vertex contacts, or <see langword="null"/> for none.</param>
    /// <returns>The copy.</returns>
    internal static ChartResult With(
        ChartResult chart,
        HouseData? houses = null,
        IReadOnlyList<PlanetPosition>? positions = null,
        IReadOnlyList<PlanetPosition>? minorPoints = null,
        int? vertexHouse = null,
        IReadOnlyList<VertexContact>? vertexContacts = null) => new()
        {
            Input = chart.Input,
            JulianDay = chart.JulianDay,
            Obliquity = chart.Obliquity,
            UtcDateTime = chart.UtcDateTime,
            Positions = positions ?? chart.Positions,
            Houses = houses ?? chart.Houses,
            VertexHouse = vertexHouse,
            VertexContacts = vertexContacts ?? [],
            Aspects = chart.Aspects,
            AspectPatterns = chart.AspectPatterns,
            MinorPoints = minorPoints ?? chart.MinorPoints,
            MinorPointAspects = chart.MinorPointAspects,
            Midpoints = chart.Midpoints,
            MidpointActivations = chart.MidpointActivations,
            Dignities = chart.Dignities,
            MoonCondition = chart.MoonCondition,
            ChartContext = chart.ChartContext,
            FixedStarConjunctions = chart.FixedStarConjunctions,
            DeclinationAspects = chart.DeclinationAspects,
            PlanetConditions = chart.PlanetConditions,
            MoonMansion = chart.MoonMansion,
            PlanetaryHour = chart.PlanetaryHour,
            ArabicParts = chart.ArabicParts,
            AntisciaPoints = chart.AntisciaPoints,
            AntisciaConnections = chart.AntisciaConnections,
            Stations = chart.Stations,
            HoraryPerfection = chart.HoraryPerfection,
            Parans = chart.Parans,
            ResolvedUtcOffsetHours = chart.ResolvedUtcOffsetHours,
            ResolvedOffsetLabel = chart.ResolvedOffsetLabel,
            LocalTimeMapping = chart.LocalTimeMapping,
            ResolvedLocalDateTime = chart.ResolvedLocalDateTime,
            EarlierUtcDateTime = chart.EarlierUtcDateTime,
            TimeNote = chart.TimeNote,
            TimeZoneRules = chart.TimeZoneRules,
            HouseSystemName = chart.HouseSystemName,
            EngineVersion = chart.EngineVersion,
            CalculatedAt = chart.CalculatedAt,
        };
}
