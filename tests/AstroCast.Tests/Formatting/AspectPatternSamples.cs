using AstroCast.Core.Enums;
using AstroCast.Core.Models;
using AstroCast.Core.Services;

namespace AstroCast.Tests.Formatting;

/// <summary>
/// Aspect patterns for the export tests (branch AspectPatterns, 1.8.0): one of each kind, found by
/// <see cref="AspectPatternFinder"/> from an aspect list built by hand, since no golden chart holds a yod or a
/// grand cross.
/// </summary>
internal static class AspectPatternSamples
{
    /// <summary>One row of an aspect list.</summary>
    /// <param name="body1">The first body's name.</param>
    /// <param name="type">The aspect.</param>
    /// <param name="body2">The second body's name.</param>
    /// <param name="orb">The orb, in degrees.</param>
    /// <param name="longitude1">The first body's longitude.</param>
    /// <param name="longitude2">The second body's longitude.</param>
    /// <returns>The row.</returns>
    internal static AspectResult Row(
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

    /// <summary>
    /// An aspect list that holds one pattern of each kind and no other. The yod's apex, Mercury, stands at
    /// 192.512345678 degrees, so the point opposite it is 12.512345678, 12 degrees 30 minutes 44 seconds of
    /// Aries; the second quincunx names the apex first. The grand cross's first opposition and the kite's
    /// opposition name the later planet, and the opposed planet, first.
    /// </summary>
    /// <returns>The list: a yod, a T-square, a grand trine, a grand cross and a kite.</returns>
    internal static List<AspectResult> OneOfEachKindAspects() =>
    [
        Row("Sun", AspectType.Sextile, "Moon", 1.0, 10.0, 70.0),
        Row("Sun", AspectType.Quincunx, "Mercury", 1.2, 10.0, 192.512345678),
        Row("Mercury", AspectType.Quincunx, "Moon", 1.67891234, 192.512345678, 70.0),

        Row("Venus", AspectType.Opposition, "Mars", 2.92),
        Row("Venus", AspectType.Square, "Jupiter", 1.49),
        Row("Mars", AspectType.Square, "Jupiter", 4.41),

        Row("Saturn", AspectType.Trine, "Uranus", 3.74),
        Row("Uranus", AspectType.Trine, "Neptune", 2.1),
        Row("Saturn", AspectType.Trine, "Neptune", 0.5),

        Row("Saturn", AspectType.Opposition, "Sun", 1.0),
        Row("Venus", AspectType.Opposition, "Pluto", 2.0),
        Row("Sun", AspectType.Square, "Venus", 3.0),
        Row("Venus", AspectType.Square, "Saturn", 4.0),
        Row("Saturn", AspectType.Square, "Pluto", 5.0),
        Row("Pluto", AspectType.Square, "Sun", 6.5),

        Row("Moon", AspectType.Trine, "Mars", 2.0),
        Row("Mars", AspectType.Trine, "Neptune", 3.0),
        Row("Moon", AspectType.Trine, "Neptune", 1.0),
        Row("Moon", AspectType.Opposition, "Pluto", 5.94),
        Row("Pluto", AspectType.Sextile, "Mars", 0.4),
        Row("Pluto", AspectType.Sextile, "Neptune", 2.6),
    ];

    /// <summary>The five patterns <see cref="OneOfEachKindAspects"/> holds, in the order the exports list them.</summary>
    /// <returns>A yod, a T-square, a grand trine, a grand cross and a kite.</returns>
    internal static IReadOnlyList<AspectPattern> OneOfEachKind() => AspectPatternFinder.Find(OneOfEachKindAspects());

    /// <summary>
    /// A copy of a cast chart with other aspect patterns, every other member kept, so a test can hand a
    /// formatter patterns the chart's own aspects do not form.
    /// </summary>
    /// <param name="chart">The cast chart.</param>
    /// <param name="aspectPatterns">The patterns the copy carries.</param>
    /// <returns>The copy.</returns>
    internal static ChartResult WithAspectPatterns(ChartResult chart, IReadOnlyList<AspectPattern> aspectPatterns) => new()
    {
        Input = chart.Input,
        JulianDay = chart.JulianDay,
        Obliquity = chart.Obliquity,
        UtcDateTime = chart.UtcDateTime,
        Positions = chart.Positions,
        Houses = chart.Houses,
        VertexHouse = chart.VertexHouse,
        VertexContacts = chart.VertexContacts,
        Aspects = chart.Aspects,
        AspectPatterns = aspectPatterns,
        MinorPoints = chart.MinorPoints,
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
