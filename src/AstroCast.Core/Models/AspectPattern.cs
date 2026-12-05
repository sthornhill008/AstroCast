using AstroCast.Core.Enums;

namespace AstroCast.Core.Models;

/// <summary>
/// One aspect pattern among a chart's planets: a yod, a T-square, a grand trine, a grand cross or a kite,
/// made only of aspects in the chart's own aspect list (branch AspectPatterns, 1.8.0).
/// </summary>
/// <remarks>
/// Found by <c>AspectPatternFinder.Find</c> from <see cref="ChartResult.Aspects"/>: the ten planets, the Sun
/// to Pluto, only, at the chart's own orbs. A pattern never names an aspect the chart's list does not hold.
/// </remarks>
public sealed class AspectPattern
{
    /// <summary>The kind of pattern.</summary>
    public required AspectPatternType Type { get; init; }

    /// <summary>
    /// The pattern's planets by name, in body order, the Sun to Pluto, with the focal planet last when the
    /// pattern has one: "Mars", "Pluto", "Mercury" for a T-square whose focal planet is Mercury.
    /// </summary>
    public required IReadOnlyList<string> Planets { get; init; }

    /// <summary>
    /// The focal planet: a yod's apex, the planet of a T-square that squares both ends of the opposition, a
    /// kite's fourth planet, which makes the opposition and both sextiles. <see langword="null"/> for a grand
    /// trine and a grand cross, which have none.
    /// </summary>
    public string? FocalPlanet { get; init; }

    /// <summary>
    /// The pattern's aspects, the rows of the chart's own list, in this order. A yod: the sextile, then the
    /// quincunx of the earlier outer planet in body order, then the later's. A T-square: the opposition, then
    /// the square of the earlier end, then the later's. A grand trine of planets 1, 2 and 3 in body order:
    /// 1 to 2, 2 to 3, 1 to 3. A grand cross, A the first planet in body order, C the planet it opposes, B the
    /// earlier of the other two and D the later: A to C, B to D, then the squares A to B, B to C, C to D and
    /// D to A. A kite: its grand trine's three, then the opposition, then the sextile to the earlier of the
    /// other two trine planets, then the later's.
    /// </summary>
    public required IReadOnlyList<AspectResult> Aspects { get; init; }

    /// <summary>The widest orb, in degrees: the largest orb among <see cref="Aspects"/>.</summary>
    public required double WidestOrb { get; init; }

    /// <summary>
    /// For a yod, the longitude of the point opposite the apex, the apex's longitude plus 180 degrees, in
    /// 0 to 360; the apex's longitude is read from its own aspect rows. <see langword="null"/> for every
    /// other pattern.
    /// </summary>
    public double? OppositeApexLongitude { get; init; }

    /// <summary>
    /// For a kite, the grand-trine planet the focal planet opposes. <see langword="null"/> for every other
    /// pattern.
    /// </summary>
    public string? OpposedPlanet { get; init; }
}
