namespace AstroCast.Core.Enums;

/// <summary>
/// The aspect patterns a chart's own aspects form among the ten planets, the Sun to Pluto, in the order
/// the exports list them (branch AspectPatterns, 1.8.0).
/// </summary>
public enum AspectPatternType
{
    /// <summary>Two planets in sextile, both quincunx a third, the apex.</summary>
    Yod,

    /// <summary>Two planets in opposition, both square a third, the focal planet.</summary>
    TSquare,

    /// <summary>Three planets, each trine the other two.</summary>
    GrandTrine,

    /// <summary>Four planets in two oppositions, each square the two it does not oppose.</summary>
    GrandCross,

    /// <summary>A grand trine with a fourth planet opposite one of its planets and sextile the other two.</summary>
    Kite,
}
