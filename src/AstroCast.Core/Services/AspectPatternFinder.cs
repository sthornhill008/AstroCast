using AstroCast.Core.Enums;
using AstroCast.Core.Models;

namespace AstroCast.Core.Services;

/// <summary>
/// Finds the aspect patterns in a chart's own aspect list: yods, T-squares, grand trines, grand crosses and
/// kites among the ten planets, the Sun to Pluto (branch AspectPatterns, 1.8.0; Steve's rulings 1a, 2a and 3a
/// of 2026-12-05).
/// </summary>
/// <remarks>
/// <para>
/// A pattern is made only of aspects the list holds, each with the type the pattern needs, so at the chart's
/// own orbs and never with an aspect the chart's table does not print. A row that names the True Node, Chiron,
/// the Ascendant, the Midheaven or any other point is not read (ruling 1a). For planets A, B, C and D:
/// </para>
/// <list type="bullet">
/// <item><description>Yod: A sextile B, both quincunx C, the apex and focal planet; the point opposite C is recorded.</description></item>
/// <item><description>T-square: A opposite B, both square C, the focal planet.</description></item>
/// <item><description>Grand trine: A, B and C each trine the other two; no focal planet.</description></item>
/// <item><description>Grand cross: A opposite C and B opposite D, with the squares A to B, B to C, C to D and D to A; no focal planet.</description></item>
/// <item><description>
/// Kite: a grand trine A, B, C with D opposite A and sextile B and C; D is the focal planet (ruling 3a) and
/// A, the planet it opposes, is recorded.
/// </description></item>
/// </list>
/// <para>
/// Each distinct pattern is found once. A kite is listed and its grand trine is not, so a grand trine with two
/// kites gives two kites and no grand trine; a grand cross is listed and its four T-squares are not; T-squares
/// that share a focal planet are each listed (ruling 2a). The order is by kind, yod, T-square, grand trine,
/// grand cross, kite; within a kind by widest orb, tightest first; and on a tie by the members' body order,
/// the Sun to Pluto.
/// </para>
/// <para>
/// The class is static, keeps no state and reads nothing but its argument: the same list gives the same
/// patterns, whatever the order of its rows and whichever body a row names first.
/// </para>
/// </remarks>
public static class AspectPatternFinder
{
    /// <summary>The ten planets a pattern may hold, in body order.</summary>
    private static readonly string[] Planets =
    [
        "Sun", "Moon", "Mercury", "Venus", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto",
    ];

    /// <summary>A pattern found, with its members' indexes in body order for the sort.</summary>
    /// <param name="Pattern">The pattern.</param>
    /// <param name="Members">The indexes of its planets in <see cref="Planets"/>, ascending.</param>
    private readonly record struct Found(AspectPattern Pattern, int[] Members);

    /// <summary>
    /// Finds the patterns the aspects form among the ten planets.
    /// </summary>
    /// <param name="aspects">The chart's aspect list, <see cref="ChartResult.Aspects"/>.</param>
    /// <returns>
    /// The patterns, by kind (yod, T-square, grand trine, grand cross, kite), each kind by widest orb, tightest
    /// first, a tie by the members' body order; empty when the aspects form none.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="aspects"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<AspectPattern> Find(IReadOnlyList<AspectResult> aspects)
    {
        ArgumentNullException.ThrowIfNull(aspects);

        // The list's rows by pair of planets. A chart's list holds one aspect at most for a pair; were a
        // pair given twice, its first row is the one read.
        int count = Planets.Length;
        AspectResult?[,] rows = new AspectResult?[count, count];
        foreach (AspectResult aspect in aspects)
        {
            int first = Array.IndexOf(Planets, aspect.Body1Name);
            int second = Array.IndexOf(Planets, aspect.Body2Name);
            if (first < 0 || second < 0 || first == second)
            {
                continue;
            }

            rows[first, second] ??= aspect;
            rows[second, first] = rows[first, second];
        }

        AspectResult? Row(int one, int other, AspectType type)
        {
            AspectResult? row = rows[one, other];
            return row is not null && row.Aspect.Type == type ? row : null;
        }

        List<Found> found = [];

        // Grand crosses first, since each hides its four T-squares. A is the first of the four in body
        // order, C the planet it opposes, B the earlier of the other two and D the later.
        List<int> crossMasks = [];
        for (int a = 0; a < count; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                for (int c = b + 1; c < count; c++)
                {
                    for (int d = c + 1; d < count; d++)
                    {
                        (int Opposite, int Earlier, int Later)[] pairings = [(b, c, d), (c, b, d), (d, b, c)];
                        foreach ((int opposite, int earlier, int later) in pairings)
                        {
                            AspectResult?[] six =
                            [
                                Row(a, opposite, AspectType.Opposition),
                                Row(earlier, later, AspectType.Opposition),
                                Row(a, earlier, AspectType.Square),
                                Row(earlier, opposite, AspectType.Square),
                                Row(opposite, later, AspectType.Square),
                                Row(later, a, AspectType.Square),
                            ];
                            if (Array.TrueForAll(six, row => row is not null))
                            {
                                crossMasks.Add((1 << a) | (1 << b) | (1 << c) | (1 << d));
                                found.Add(Make(AspectPatternType.GrandCross, [a, b, c, d], null, six!));
                            }
                        }
                    }
                }
            }
        }

        // Grand trines, each with its kites: a trine with a kite is listed as the kite or kites only.
        for (int a = 0; a < count; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                for (int c = b + 1; c < count; c++)
                {
                    AspectResult? ab = Row(a, b, AspectType.Trine);
                    AspectResult? bc = Row(b, c, AspectType.Trine);
                    AspectResult? ac = Row(a, c, AspectType.Trine);
                    if (ab is null || bc is null || ac is null)
                    {
                        continue;
                    }

                    bool hasKite = false;
                    (int Opposed, int Earlier, int Later)[] corners = [(a, b, c), (b, a, c), (c, a, b)];
                    for (int d = 0; d < count; d++)
                    {
                        if (d == a || d == b || d == c)
                        {
                            continue;
                        }

                        foreach ((int opposed, int earlier, int later) in corners)
                        {
                            AspectResult? opposition = Row(d, opposed, AspectType.Opposition);
                            AspectResult? sextileEarlier = Row(d, earlier, AspectType.Sextile);
                            AspectResult? sextileLater = Row(d, later, AspectType.Sextile);
                            if (opposition is null || sextileEarlier is null || sextileLater is null)
                            {
                                continue;
                            }

                            hasKite = true;
                            found.Add(Make(
                                AspectPatternType.Kite,
                                [a, b, c],
                                d,
                                [ab, bc, ac, opposition, sextileEarlier, sextileLater],
                                opposedPlanet: Planets[opposed]));
                        }
                    }

                    if (!hasKite)
                    {
                        found.Add(Make(AspectPatternType.GrandTrine, [a, b, c], null, [ab, bc, ac]));
                    }
                }
            }
        }

        // T-squares: every opposition with every planet square both its ends, unless the three are part
        // of a grand cross. T-squares that share a focal planet are each listed.
        for (int a = 0; a < count; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                AspectResult? opposition = Row(a, b, AspectType.Opposition);
                if (opposition is null)
                {
                    continue;
                }

                for (int focal = 0; focal < count; focal++)
                {
                    AspectResult? squareEarlier = Row(a, focal, AspectType.Square);
                    AspectResult? squareLater = Row(b, focal, AspectType.Square);
                    if (focal == a || focal == b || squareEarlier is null || squareLater is null)
                    {
                        continue;
                    }

                    int mask = (1 << a) | (1 << b) | (1 << focal);
                    if (crossMasks.Exists(cross => (cross & mask) == mask))
                    {
                        continue;
                    }

                    found.Add(Make(AspectPatternType.TSquare, [a, b], focal, [opposition, squareEarlier, squareLater]));
                }
            }
        }

        // Yods: every sextile with every planet quincunx both its ends. The apex's longitude is read
        // from its own row, and the point opposite it brought into 0 to 360.
        for (int a = 0; a < count; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                AspectResult? sextile = Row(a, b, AspectType.Sextile);
                if (sextile is null)
                {
                    continue;
                }

                for (int apex = 0; apex < count; apex++)
                {
                    AspectResult? quincunxEarlier = Row(a, apex, AspectType.Quincunx);
                    AspectResult? quincunxLater = Row(b, apex, AspectType.Quincunx);
                    if (apex == a || apex == b || quincunxEarlier is null || quincunxLater is null)
                    {
                        continue;
                    }

                    double apexLongitude = string.Equals(quincunxEarlier.Body1Name, Planets[apex], StringComparison.Ordinal)
                        ? quincunxEarlier.Body1Longitude
                        : quincunxEarlier.Body2Longitude;
                    double oppositeApex = (((apexLongitude + 180.0) % 360.0) + 360.0) % 360.0;

                    found.Add(Make(
                        AspectPatternType.Yod,
                        [a, b],
                        apex,
                        [sextile, quincunxEarlier, quincunxLater],
                        oppositeApexLongitude: oppositeApex));
                }
            }
        }

        found.Sort(Compare);

        List<AspectPattern> patterns = new(found.Count);
        foreach (Found item in found)
        {
            patterns.Add(item.Pattern);
        }

        return patterns.AsReadOnly();
    }

    /// <summary>Builds a pattern from its planets and its rows.</summary>
    /// <param name="type">The kind of pattern.</param>
    /// <param name="others">The indexes of the planets that are not the focal planet, in body order.</param>
    /// <param name="focal">The focal planet's index, or <see langword="null"/> when the pattern has none.</param>
    /// <param name="aspects">The pattern's rows, in the order <see cref="AspectPattern.Aspects"/> states.</param>
    /// <param name="oppositeApexLongitude">For a yod, the longitude of the point opposite the apex.</param>
    /// <param name="opposedPlanet">For a kite, the grand-trine planet the focal planet opposes.</param>
    /// <returns>The pattern, with its members' indexes ascending.</returns>
    private static Found Make(
        AspectPatternType type,
        int[] others,
        int? focal,
        AspectResult[] aspects,
        double? oppositeApexLongitude = null,
        string? opposedPlanet = null)
    {
        List<string> names = new(others.Length + 1);
        List<int> members = new(others.Length + 1);
        foreach (int index in others)
        {
            names.Add(Planets[index]);
            members.Add(index);
        }

        if (focal is int focalIndex)
        {
            names.Add(Planets[focalIndex]);
            members.Add(focalIndex);
        }

        members.Sort();

        double widest = 0.0;
        foreach (AspectResult aspect in aspects)
        {
            widest = Math.Max(widest, aspect.Orb);
        }

        AspectPattern pattern = new()
        {
            Type = type,
            Planets = names.AsReadOnly(),
            FocalPlanet = focal is int focalPlanet ? Planets[focalPlanet] : null,
            Aspects = Array.AsReadOnly(aspects),
            WidestOrb = widest,
            OppositeApexLongitude = oppositeApexLongitude,
            OpposedPlanet = opposedPlanet,
        };

        return new Found(pattern, [.. members]);
    }

    /// <summary>
    /// Orders two patterns: by kind, then by widest orb, tightest first, then by the members' body order,
    /// planet by planet.
    /// </summary>
    /// <param name="one">The first pattern.</param>
    /// <param name="other">The second pattern.</param>
    /// <returns>Below zero when <paramref name="one"/> comes first, above zero when it comes second, zero when neither does.</returns>
    private static int Compare(Found one, Found other)
    {
        int byKind = one.Pattern.Type.CompareTo(other.Pattern.Type);
        if (byKind != 0)
        {
            return byKind;
        }

        int byOrb = one.Pattern.WidestOrb.CompareTo(other.Pattern.WidestOrb);
        if (byOrb != 0)
        {
            return byOrb;
        }

        int shared = Math.Min(one.Members.Length, other.Members.Length);
        for (int i = 0; i < shared; i++)
        {
            int byMember = one.Members[i].CompareTo(other.Members[i]);
            if (byMember != 0)
            {
                return byMember;
            }
        }

        return one.Members.Length.CompareTo(other.Members.Length);
    }
}
