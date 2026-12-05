using AstroCast.Core.Enums;
using AstroCast.Core.Models;

namespace AstroCast.Core.Services;

/// <summary>
/// Finds the contacts of a chart's Vertex with the chart's own bodies: a conjunction or an opposition within
/// 2 degrees, inclusive, of the Sun to Pluto, the True Node or Chiron (branch Vertex, 1.8.0; Steve's ruling 2a
/// of 2026-12-05).
/// </summary>
/// <remarks>
/// <para>
/// The Vertex is one end of an axis, so only the two aspects along it are read: a body whose angular
/// separation from the Vertex is at most <see cref="Orb"/> is in conjunction, with that separation as its orb,
/// and one whose separation from the point opposite is at most <see cref="Orb"/> is in opposition, with 180
/// degrees less its separation from the Vertex as its orb. No other aspect is a contact, and no other point
/// is read: never a minor point (Ceres, Pallas, Juno, Vesta, the mean apogee), whatever list it stands in.
/// </para>
/// <para>
/// The contacts run tightest first, and contacts of one orb in the order of the positions given. The class is
/// static, keeps no state and reads nothing but its arguments. The Vertex is listed and never a timing target:
/// no transit, progression, direction or return reads it.
/// </para>
/// </remarks>
public static class VertexContactFinder
{
    /// <summary>The orb of a contact, in degrees, inclusive: 2.</summary>
    internal const double Orb = 2.0;

    /// <summary>
    /// Finds the Vertex's contacts among a chart's positions.
    /// </summary>
    /// <param name="vertex">The Vertex's ecliptic longitude, in degrees (<see cref="HouseData.Vertex"/>).</param>
    /// <param name="positions">The chart's positions, <see cref="ChartResult.Positions"/>.</param>
    /// <returns>
    /// The contacts, tightest first, a tie in the order of <paramref name="positions"/>; empty when no body is
    /// in orb.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="positions"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<VertexContact> Find(double vertex, IReadOnlyList<PlanetPosition> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);

        List<VertexContact> contacts = [];
        foreach (PlanetPosition position in positions)
        {
            if (IsContactBody(position.Body)
                && TryGetContact(vertex, position.Longitude, out AspectType aspect, out double orb))
            {
                contacts.Add(new VertexContact { Body = position.Name, Aspect = aspect, Orb = orb });
            }
        }

        // OrderBy is a stable sort, so contacts of one orb keep the positions' order.
        return contacts.OrderBy(contact => contact.Orb).ToList().AsReadOnly();
    }

    /// <summary>
    /// Whether a body may make a contact: the Sun to Pluto (Swiss Ephemeris numbers 0 to 9), the True Node and
    /// Chiron, the twelve bodies of a chart; never a minor point. The synastry service reads it for the other
    /// chart's bodies.
    /// </summary>
    /// <param name="body">The body.</param>
    /// <returns><see langword="true"/> for one of the twelve.</returns>
    internal static bool IsContactBody(CelestialBodyId body) =>
        (body >= CelestialBodyId.Sun && body <= CelestialBodyId.Pluto)
        || body == CelestialBodyId.TrueNode
        || body == CelestialBodyId.Chiron;

    /// <summary>
    /// Whether a point is in contact with a Vertex, and how: within <see cref="Orb"/> of it, a conjunction;
    /// within <see cref="Orb"/> of the point opposite it, an opposition. The one rule for a chart's own
    /// contacts and for the synastry service's.
    /// </summary>
    /// <param name="vertex">The Vertex's longitude, in degrees.</param>
    /// <param name="longitude">The point's longitude, in degrees.</param>
    /// <param name="aspect">The contact, <see cref="AspectType.Conjunction"/> or <see cref="AspectType.Opposition"/>.</param>
    /// <param name="orb">Its orb, in degrees, never negative.</param>
    /// <returns><see langword="true"/> when the point is in contact.</returns>
    internal static bool TryGetContact(double vertex, double longitude, out AspectType aspect, out double orb)
    {
        double separation = AspectService.AngularSeparation(vertex, longitude);
        if (separation <= Orb)
        {
            aspect = AspectType.Conjunction;
            orb = separation;
            return true;
        }

        double fromOpposite = 180.0 - separation;
        if (fromOpposite <= Orb)
        {
            aspect = AspectType.Opposition;
            orb = fromOpposite;
            return true;
        }

        aspect = default;
        orb = 0.0;
        return false;
    }
}
