namespace AstroCast.Core.Models.PrimaryDirections;

/// <summary>
/// The key that turns a primary direction's arc, in degrees of right ascension, into years of life
/// (branch Primary, 1.5.0, rule R6).
/// </summary>
public enum PrimaryDirectionKey
{
    /// <summary>Naibod's key: the Sun's mean daily motion, 360° over 365.2422 days, a year for each 0°59′08″ of arc.</summary>
    Naibod,

    /// <summary>Ptolemy's key: one degree of arc for each year of life.</summary>
    Ptolemy,

    /// <summary>
    /// The true solar arc in right ascension: the years are the days after birth it takes the Sun's right ascension to
    /// advance by the arc, the Sun read forward for a converse direction as for a direct one.
    /// </summary>
    SolarArcRightAscension,

    /// <summary>
    /// The true solar arc in right ascension read in sidereal days (branch DirectionKeys, 1.8.0): one sidereal day
    /// after birth for a year of life, so the years are <see cref="SolarArcRightAscension"/>'s divided by the mean
    /// sidereal day in solar days, 86164.0905 / 86400, and a date falls a day later for each year of life.
    /// </summary>
    SolarArcRightAscensionSiderealDays,
}
