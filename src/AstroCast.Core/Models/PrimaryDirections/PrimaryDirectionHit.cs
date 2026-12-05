namespace AstroCast.Core.Models.PrimaryDirections;

/// <summary>
/// One primary direction and the date it is exact (branch Primary, 1.5.0): a promissor point carried to a
/// significator, or the significator to the promissor, by the diurnal motion, its arc turned into years by the key.
/// Found by <see cref="Services.PrimaryDirections.PrimaryDirectionService"/>.
/// </summary>
public sealed class PrimaryDirectionHit
{
    /// <summary>
    /// The significator: "Ascendant", "Midheaven", "Descendant", "IC", a body's name ("Sun", "Moon", "Mercury" to
    /// "Pluto") or "Part of Fortune".
    /// </summary>
    public required string Significator { get; init; }

    /// <summary>The body the promissor point is taken from, by its position name ("Mars", "True Node", "Chiron"), or the star's catalog display name ("Regulus", "South Scale").</summary>
    public required string Promissor { get; init; }

    /// <summary>Whether the promissor is a chart body or a fixed star.</summary>
    public required PrimaryDirectionPromissorKind PromissorKind { get; init; }

    /// <summary>The promissor point's relation to its body: its place, an aspect point, an antiscion. A star's is always the conjunction.</summary>
    public required PrimaryDirectionAspect Aspect { get; init; }

    /// <summary>
    /// The aspect point's signed angle from the body's longitude: 0, +60, −60, +90, −90, +120, −120 or 180; 0 for an
    /// antiscion, a contra-antiscion and a conjunction.
    /// </summary>
    public required double AspectAngle { get; init; }

    /// <summary>Direct or converse.</summary>
    public required PrimaryDirectionMotion Motion { get; init; }

    /// <summary>The arc of direction, in degrees of right ascension, from 0° up to 360°.</summary>
    public required double Arc { get; init; }

    /// <summary>The years of life the arc stands for under the key: the age at which the direction is exact.</summary>
    public required double Years { get; init; }

    /// <summary>The instant the direction is exact as a Julian Day (UT): the natal Julian Day plus the years at 365.2422 days a year.</summary>
    public required double JulianDayUt { get; init; }

    /// <summary>
    /// The instant the direction is exact, UTC, to the nearest whole second
    /// (<see cref="Utilities.JulianDayUtility.JulianDayToInstant"/>): proleptic ticks, a label on the calendar in
    /// force being <see cref="Formatting.CalendarDateFormatter"/>'s.
    /// </summary>
    public required DateTime InstantUtc { get; init; }

    /// <summary>
    /// How far the date moves for a minute of birth time, in months of 365.2422 / 12 days, signed: half the
    /// difference between the dates at a minute after and a minute before the birth. Null when the direction does
    /// not exist at either of those instants, or when its significator is the Part of Fortune and the chart is a
    /// day chart at one instant and a night chart at the other.
    /// </summary>
    public double? MonthsPerMinute { get; init; }

    /// <summary>
    /// The earlier of the direction's dates at the birth instant moved by the birth-time uncertainty either way,
    /// UTC. Null when no uncertainty is set, under the conditions that leave <see cref="MonthsPerMinute"/> null, at
    /// those two instants.
    /// </summary>
    public DateTime? RangeStartUtc { get; init; }

    /// <summary>The later of the two dates <see cref="RangeStartUtc"/> is the earlier of; null when it is null.</summary>
    public DateTime? RangeEndUtc { get; init; }

    /// <summary>
    /// Whether the direction's date turns within the tested birth times (branch DirectionNotes, 1.7.2; finding A5):
    /// true when <see cref="MonthsPerMinute"/> has a figure and the direction's own date does not lie between the
    /// dates at a minute before and a minute after the birth, both included, or when the range has its two dates and
    /// the direction's own date does not lie between the dates at the two ends of the birth-time uncertainty, both
    /// included. The date as a function of the birth time has a turning point there, as when the point whose
    /// hemisphere sets the proportion crosses the horizon between the tested birth times; the range then does not
    /// bound the date and <see cref="MonthsPerMinute"/>, a difference across two minutes, is not a rate. The date,
    /// the arc and the two figures are as the engine found them: the flag only says how to read them. The exports
    /// mark such a row with a dagger.
    /// </summary>
    /// <remarks>
    /// Since branch DirectionKeys (1.8.0; Steve's ruling of 2026-12-05) a turn is found a second way, beside the
    /// test of the dates: the governing point, the one whose hemisphere sets the proportion (the promissor point of
    /// a converse direction, the significator of a direct one to a body or the Lot), is on opposite sides of the
    /// horizon at the two instants of a pair, and the direction's date at the instant it crosses lies outside the
    /// dates at those two instants. The pairs are the same two, each tested only where its figure exists: a minute
    /// either side of the birth where <see cref="MonthsPerMinute"/> has a figure, the two ends of the birth-time
    /// uncertainty where the range has its dates. This marks a turn that leaves the direction's own date between the
    /// two dates compared, which the test of the dates cannot see. The crossing alone is not a turn: where the
    /// significator is an angle or the Part of Fortune the date keeps its direction and only changes its rate there,
    /// and such a row is not marked.
    /// </remarks>
    public bool IsTurning { get; init; }

    /// <summary>
    /// Why <see cref="MonthsPerMinute"/> is null (branch DirectionNotes, 1.7.2; finding A5): what happens to the
    /// direction at a minute before the birth or a minute after it. <see cref="PrimaryDirectionGapReasons.None"/>
    /// when the figure is there.
    /// </summary>
    public PrimaryDirectionGapReasons NoMonthsPerMinuteReasons { get; init; }

    /// <summary>
    /// Why the range is null although a birth-time uncertainty is set (branch DirectionNotes, 1.7.2; finding A5):
    /// what happens to the direction at one end of the uncertainty or the other.
    /// <see cref="PrimaryDirectionGapReasons.None"/> when the range has its two dates, and when no uncertainty is
    /// set, where no range is sought.
    /// </summary>
    public PrimaryDirectionGapReasons NoRangeReasons { get; init; }
}
