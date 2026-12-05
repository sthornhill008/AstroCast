using AstroCast.Core.Enums;

namespace AstroCast.Core.Models;

/// <summary>
/// One contact of a chart's Vertex with one of the chart's own bodies: a conjunction or an opposition within
/// 2 degrees (branch Vertex, 1.8.0; Steve's ruling 2a of 2026-12-05).
/// </summary>
/// <remarks>
/// Found by <c>VertexContactFinder.Find</c> from the Vertex's longitude (<see cref="HouseData.Vertex"/>) and
/// <see cref="ChartResult.Positions"/>: the Sun to Pluto, the True Node and Chiron only. The Vertex is listed
/// and never a timing target: no transit, progression, direction or return reads it.
/// </remarks>
public sealed class VertexContact
{
    /// <summary>The body, by the name its position carries: "Uranus", "True Node".</summary>
    public required string Body { get; init; }

    /// <summary>
    /// The contact: <see cref="AspectType.Conjunction"/> when the body stands with the Vertex,
    /// <see cref="AspectType.Opposition"/> when it stands with the point opposite. Never another aspect.
    /// </summary>
    public required AspectType Aspect { get; init; }

    /// <summary>
    /// The orb, in degrees, never negative: the body's angular separation from the Vertex for a conjunction,
    /// 180 less that separation for an opposition.
    /// </summary>
    public required double Orb { get; init; }
}
