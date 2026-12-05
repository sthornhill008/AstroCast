using System.Globalization;
using System.Text;

using AstroCast.Core.Enums;
using AstroCast.Core.Models;
using AstroCast.Core.Models.PrimaryDirections;

namespace AstroCast.Core.Formatting;

/// <summary>
/// The one writer of a Primary Directions section (branch PrimaryExport, 1.5.0): the method, key,
/// significator and promissor lines, the count left out, the birth-time caution, then a sub-heading and a
/// table of hits or a sentence. The whole-life report and the transit report both print it, with their
/// own sub-heading, hits and none sentence.
/// </summary>
internal static class PrimaryDirectionSectionFormatter
{
    /// <summary>Invariant culture for every number and date.</summary>
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>The section's heading.</summary>
    internal const string Heading = "## Primary Directions";

    /// <summary>The Method line: the technique is fixed.</summary>
    internal const string MethodLine = "**Method:** Placidus semi-arc, in zodiaco; direct and converse (traditional)";

    /// <summary>The Promissors line: the promissor points are fixed (rule R4).</summary>
    internal const string PromissorsLine =
        "**Promissors:** the planets and Chiron with the Ptolemaic aspects, the node by conjunction and opposition; "
        + "their antiscia and the 55 fixed stars by conjunction";

    /// <summary>The cell printed for a figure the engine could not give: an em dash (U+2014).</summary>
    internal const string NoFigure = "—";

    /// <summary>
    /// The mark a turning row's figures carry, a dagger (U+2020), after the value and a space (branch
    /// DirectionNotes, 1.7.2; finding A5): <see cref="PrimaryDirectionHit.IsTurning"/>.
    /// </summary>
    internal const string TurningMark = "\u2020";

    /// <summary>
    /// The dagger's footnote when an uncertainty is set. It names no cause (Steve's ruling of 2026-11-28): the
    /// point that crosses the horizon is the promissor of a converse direction and the significator of a direct
    /// one, and the footnote as first built named the promissor alone. "Its dates within the window" since branch
    /// DirectionKeys (1.8.0; Steve's ruling of 2026-12-05), "its date" until then: a row is now marked whose date
    /// turns inside the window while its own date stays inside its Range, so what the Range fails to bound is the
    /// dates the direction takes within the window, not always the row's own.
    /// </summary>
    private const string TurningFootnoteWithWindow =
        TurningMark + " This direction's date turns within the birth-time window. "
        + "Its Range does not bound its dates within the window and its Months/min is not a rate, so the row cannot be used to correct the birth time.";

    /// <summary>
    /// The dagger's footnote when no uncertainty is set: the date turns between the dates a minute either side of
    /// the birth, and the table has no Range to speak of (Steve's ruling of 2026-11-28).
    /// </summary>
    private const string TurningFootnoteWithoutWindow =
        TurningMark + " This direction's date turns within a minute of the recorded birth time. "
        + "Its Months/min is not a rate, so the row cannot be used to correct the birth time.";

    /// <summary>
    /// The mark a missing figure carries when its reason is known, a double dagger (U+2021), after the em dash
    /// and a space (branch DirectionNotes, 1.7.2; finding A5): <see cref="PrimaryDirectionHit.NoRangeReasons"/>
    /// and <see cref="PrimaryDirectionHit.NoMonthsPerMinuteReasons"/>.
    /// </summary>
    internal const string NoFigureMark = "\u2021";

    /// <summary>The double dagger's footnote where a Range is missing, before the reasons.</summary>
    private const string NoRangeFootnoteStart =
        NoFigureMark + " No Range: at one end of the birth-time window this direction ";

    /// <summary>
    /// The double dagger's footnote where only a Months/min is missing, before the reasons: with no uncertainty
    /// set there is no Range, and the figure is taken a minute either side of the birth.
    /// </summary>
    private const string NoMonthsFootnoteStart =
        NoFigureMark + " No Months/min: a minute from the recorded birth time this direction ";

    /// <summary>The words for a reason that is not said in a few plain ones: the general form.</summary>
    private const string NoDateWords = "has no date";

    /// <summary>
    /// The heading of the table of the promissor stars' natures (branch DirectionNotes, 1.7.2; finding A5),
    /// printed after the table of hits and its footnotes when a printed row has a fixed star as its promissor.
    /// </summary>
    internal const string StarNaturesHeading = "### Natures of the Promissor Stars";

    /// <summary>The table's header, before the optional Range column.</summary>
    private const string TableHeader = "| Date (UTC) | Age | D/C | Significator | Aspect | Promissor | Arc | Months/min |";

    /// <summary>The table's separator row, before the optional Range column.</summary>
    private const string TableSeparator = "|------------|-----|-----|--------------|--------|-----------|-----|------------|";

    /// <summary>The Range column's separator cell.</summary>
    private const string RangeSeparator = "----------------|";

    /// <summary>
    /// Appends the section: the heading, a blank line, the header lines with no blank between them (each but the last ending with two spaces, a hard break), a blank
    /// line, the sub-heading, a blank line, then the table of <paramref name="hits"/> in the order given,
    /// or <paramref name="noneSentence"/> when there is none, and a closing blank line.
    /// </summary>
    /// <param name="sb">The string builder to append to.</param>
    /// <param name="result">The run: its settings, its count left out and its natal chart.</param>
    /// <param name="hits">The hits to tabulate: the whole life, or the period's.</param>
    /// <param name="subheading">The sub-heading, without its heading mark.</param>
    /// <param name="noneSentence">The sentence printed when there is no hit.</param>
    /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
    internal static void AppendSection(
        StringBuilder sb,
        PrimaryDirectionResult result,
        IReadOnlyList<PrimaryDirectionHit> hits,
        string subheading,
        string noneSentence)
    {
        ArgumentNullException.ThrowIfNull(sb);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(hits);
        ArgumentNullException.ThrowIfNull(subheading);
        ArgumentNullException.ThrowIfNull(noneSentence);

        sb.AppendLine(Heading);
        sb.AppendLine();
        sb.AppendLine(MethodLine + "  ");
        sb.AppendLine($"**Key:** {result.Settings.Key.DisplayName}  ");
        sb.AppendLine(SignificatorsLine(result.Settings) + "  ");
        sb.AppendLine(PromissorsLine + "  ");
        if (LeftOutLine(result) is string leftOut)
            sb.AppendLine(leftOut + "  ");
        if (BirthTimeLine(result.NatalChart.Input) is string birthTime)
            sb.AppendLine(birthTime);
        sb.AppendLine();
        sb.AppendLine($"### {subheading}");
        sb.AppendLine();

        AppendTable(sb, result.Settings, hits, noneSentence);
        sb.AppendLine();
    }

    /// <summary>
    /// Appends the table of hits as the section prints it: the header row (with the Range column when the
    /// uncertainty is above 0), the separator row and one row per hit in the order given; or, when there is no
    /// hit, the none sentence. Each line is ended by <see cref="StringBuilder.AppendLine()"/>, and no blank line
    /// follows. The section and <see cref="PrimaryDirectionMarkdownFormatter.FormatTable"/> both draw it from
    /// here (branch PrimaryPanel, 1.5.0), so the Directions panel's list and the report show the same rows.
    /// </summary>
    /// <remarks>
    /// The table's notes follow its rows (branch DirectionNotes, 1.7.2; finding A5), each after a blank line and
    /// only when a row among <paramref name="hits"/> calls for it: the dagger's footnote
    /// (<see cref="TurningFootnote"/>) when a row is turning, then the double dagger's
    /// (<see cref="NoFigureFootnote"/>) when a row's missing figure has its reason, then the natures of the
    /// promissor stars (<see cref="AppendStarNatures"/>) when a row's promissor is a fixed star. Nothing follows
    /// the none sentence.
    /// </remarks>
    /// <param name="sb">The string builder to append to.</param>
    /// <param name="settings">The run's settings: the uncertainty decides the Range column.</param>
    /// <param name="hits">The hits to tabulate.</param>
    /// <param name="noneSentence">The sentence printed when there is no hit.</param>
    /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
    internal static void AppendTable(
        StringBuilder sb,
        PrimaryDirectionSettings settings,
        IReadOnlyList<PrimaryDirectionHit> hits,
        string noneSentence)
    {
        ArgumentNullException.ThrowIfNull(sb);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(hits);
        ArgumentNullException.ThrowIfNull(noneSentence);

        if (hits.Count == 0)
        {
            sb.AppendLine(noneSentence);
            return;
        }

        int uncertainty = settings.BirthTimeUncertaintyMinutes;
        bool withRange = uncertainty > 0;

        sb.Append(TableHeader);
        if (withRange)
            sb.Append(Inv, $" Range (±{uncertainty} min) |");
        sb.AppendLine();

        sb.Append(TableSeparator);
        if (withRange)
            sb.Append(RangeSeparator);
        sb.AppendLine();

        foreach (PrimaryDirectionHit hit in hits)
            sb.AppendLine(FormatRow(hit, withRange));

        if (TurningFootnote(settings, hits) is string turning)
        {
            sb.AppendLine();
            sb.AppendLine(turning);
        }

        if (NoFigureFootnote(settings, hits) is string noFigure)
        {
            sb.AppendLine();
            sb.AppendLine(noFigure);
        }

        AppendStarNatures(sb, hits);
    }

    /// <summary>
    /// Appends the natures of the promissor stars (branch DirectionNotes, 1.7.2; finding A5), only when a hit
    /// has a fixed star as its promissor: a blank line, the heading <see cref="StarNaturesHeading"/>, a blank
    /// line, a table of Star and Nature with one row for each such star, once, in name order (ordinal), the
    /// nature exactly as <see cref="FixedStarCatalog"/> holds it and as the natal Fixed Stars table prints it,
    /// then a blank line and the catalog's own words for where its natures come from
    /// (<see cref="FixedStarCatalog.NatureSource"/>) with a full stop. Only stars among the hits given are
    /// listed, so a reading need not take a directed star's nature from memory. No blank line follows.
    /// </summary>
    /// <param name="sb">The string builder to append to.</param>
    /// <param name="hits">The hits the table prints.</param>
    /// <exception cref="ArgumentNullException">Thrown when either argument is null.</exception>
    internal static void AppendStarNatures(StringBuilder sb, IReadOnlyList<PrimaryDirectionHit> hits)
    {
        ArgumentNullException.ThrowIfNull(sb);
        ArgumentNullException.ThrowIfNull(hits);

        // A promissor star is named by its catalog display name; a name the catalog does not hold has no
        // nature to print and is left out
        List<FixedStarEntry> stars = [.. hits
            .Where(hit => hit.PromissorKind == PrimaryDirectionPromissorKind.FixedStar)
            .Select(hit => hit.Promissor)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(name => FixedStarCatalog.Stars.FirstOrDefault(star => string.Equals(star.DisplayName, name, StringComparison.Ordinal)))
            .OfType<FixedStarEntry>()];
        if (stars.Count == 0)
            return;

        sb.AppendLine();
        sb.AppendLine(StarNaturesHeading);
        sb.AppendLine();
        sb.AppendLine("| Star | Nature |");
        sb.AppendLine("|------|--------|");
        foreach (FixedStarEntry star in stars)
            sb.AppendLine($"| {star.DisplayName} | {star.Nature} |");
        sb.AppendLine();
        sb.AppendLine(FixedStarCatalog.NatureSource + ".");
    }

    /// <summary>
    /// The double dagger's footnote, only when a row among the hits carries the mark (branch DirectionNotes,
    /// 1.7.2; finding A5): "\u2021 No Range: at one end of the birth-time window this direction falls before birth or
    /// beyond the age limit.", the reasons those that occur among the rows and no other
    /// (<see cref="ReasonWords"/>). A row whose Months/min is missing takes the same mark and its reasons join
    /// the footnote's. Where no row lacks a Range with a reason, as when no uncertainty is set and the table has
    /// no Range column, the footnote reads "\u2021 No Months/min: a minute from the recorded birth time this
    /// direction falls beyond the age limit.".
    /// </summary>
    /// <param name="settings">The run's settings: the uncertainty decides whether a Range is printed.</param>
    /// <param name="hits">The hits the table prints.</param>
    /// <returns>The footnote, or null when no row carries the mark.</returns>
    /// <exception cref="ArgumentNullException">Thrown when either argument is null.</exception>
    internal static string? NoFigureFootnote(PrimaryDirectionSettings settings, IReadOnlyList<PrimaryDirectionHit> hits)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(hits);

        bool withRange = settings.BirthTimeUncertaintyMinutes > 0;
        PrimaryDirectionGapReasons reasons = PrimaryDirectionGapReasons.None;
        bool rangeMissing = false;
        foreach (PrimaryDirectionHit hit in hits)
        {
            if (hit.MonthsPerMinute is null)
                reasons |= hit.NoMonthsPerMinuteReasons;
            if (withRange && hit.RangeStartUtc is null && hit.NoRangeReasons != PrimaryDirectionGapReasons.None)
            {
                reasons |= hit.NoRangeReasons;
                rangeMissing = true;
            }
        }

        if (reasons == PrimaryDirectionGapReasons.None)
            return null;

        return $"{(rangeMissing ? NoRangeFootnoteStart : NoMonthsFootnoteStart)}{ReasonWords(reasons)}.";
    }

    /// <summary>
    /// The reasons a figure is missing, in plain words joined with "or", in the enumeration's order: "falls
    /// before birth", "falls beyond the age limit" (together "falls before birth or beyond the age limit"), "is
    /// to a Part of Fortune whose formula changes between day and night", and for a direction that has no arc
    /// at that birth time the general form, "has no date".
    /// </summary>
    /// <param name="reasons">The reasons that occur.</param>
    /// <returns>The words, without a full stop.</returns>
    internal static string ReasonWords(PrimaryDirectionGapReasons reasons)
    {
        List<string> words = [];

        bool beforeBirth = reasons.HasFlag(PrimaryDirectionGapReasons.BeforeBirth);
        bool beyondAgeLimit = reasons.HasFlag(PrimaryDirectionGapReasons.BeyondAgeLimit);
        if (beforeBirth && beyondAgeLimit)
            words.Add("falls before birth or beyond the age limit");
        else if (beforeBirth)
            words.Add("falls before birth");
        else if (beyondAgeLimit)
            words.Add("falls beyond the age limit");

        if (reasons.HasFlag(PrimaryDirectionGapReasons.SectChange))
            words.Add("is to a Part of Fortune whose formula changes between day and night");
        if (reasons.HasFlag(PrimaryDirectionGapReasons.NoSemiArc))
            words.Add(NoDateWords);

        return string.Join(" or ", words);
    }

    /// <summary>
    /// The dagger's footnote, only when a row among the hits is turning (branch DirectionNotes, 1.7.2; finding
    /// A5): the dagger and "This direction's date turns within the birth-time window. Its Range does not bound
    /// its dates within the window and its Months/min is not a rate, so the row cannot be used to correct the
    /// birth time." ("its dates within the window" since branch DirectionKeys, 1.8.0; "its date" until then);
    /// with no uncertainty set, where the table has no Range, the dagger and "This direction's date turns within
    /// a minute of the recorded birth time. Its Months/min is not a rate, so the row cannot be used to correct
    /// the birth time.". Neither names a cause (Steve's rulings of 2026-11-28 on decisions 2 and 7).
    /// </summary>
    /// <param name="settings">The run's settings: the uncertainty decides the words.</param>
    /// <param name="hits">The hits the table prints.</param>
    /// <returns>The footnote, or null when no row is turning.</returns>
    /// <exception cref="ArgumentNullException">Thrown when either argument is null.</exception>
    internal static string? TurningFootnote(PrimaryDirectionSettings settings, IReadOnlyList<PrimaryDirectionHit> hits)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(hits);

        if (!hits.Any(hit => hit.IsTurning))
            return null;

        return settings.BirthTimeUncertaintyMinutes > 0 ? TurningFootnoteWithWindow : TurningFootnoteWithoutWindow;
    }

    /// <summary>
    /// The Significators line: the angles, the lights and the Lot, with Mercury to Pluto when the setting adds
    /// them, then the Descendant and IC by the conjunctions of bodies and stars (rule R5 as amended on 2026-10-18).
    /// </summary>
    /// <param name="settings">The run's settings.</param>
    /// <returns>The line.</returns>
    internal static string SignificatorsLine(PrimaryDirectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string planets = settings.PlanetsAsSignificators ? ", Mercury to Pluto" : "";
        return $"**Significators:** Ascendant, Midheaven, Sun, Moon, Part of Fortune{planets}; the Descendant and IC by the conjunctions of bodies and stars";
    }

    /// <summary>
    /// The Left out line, only when the count is above 0: the directions whose point never rises or sets at
    /// the chart's latitude, printed as the electional export prints a latitude, F4 with N or S.
    /// </summary>
    /// <param name="result">The run.</param>
    /// <returns>The line, or null when nothing was left out.</returns>
    internal static string? LeftOutLine(PrimaryDirectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        int count = result.LeftOutCount;
        if (count <= 0)
            return null;

        double latitude = result.NatalChart.Input.Latitude;
        string noun = count == 1 ? "direction" : "directions";
        return string.Create(Inv,
            $"**Left out:** {count} {noun} whose point never rises or sets at {Math.Abs(latitude):F4}° {(latitude >= 0 ? "N" : "S")} (no semi-arc)");
    }

    /// <summary>
    /// The Birth time caution, only when the chart's birth-time source is null, blank or "Unknown" in any
    /// case: every date moves with the birth time, by the Months/min column.
    /// </summary>
    /// <param name="input">The natal chart's input.</param>
    /// <returns>The line, or null when the source is given.</returns>
    internal static string? BirthTimeLine(ChartInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        string? source = input.SourceNotes;

        string? state = null;
        if (string.IsNullOrWhiteSpace(source))
            state = "not specified";
        else if (string.Equals(source.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase))
            state = "Unknown";

        return state is null
            ? null
            : $"**Birth time:** unconfirmed (Birth Time Source {state}): every date below moves with the birth time; see Months/min";
    }

    /// <summary>
    /// A hit's table row: the UT date on the calendar in force, the age to two decimals, D or C, the
    /// significator and promissor by name, the aspect label, the arc as D°MM′, the months per minute signed
    /// to one decimal, and, when asked, the range as two dates; a missing figure prints an em dash.
    /// </summary>
    /// <remarks>
    /// A turning row (<see cref="PrimaryDirectionHit.IsTurning"/>) carries <see cref="TurningMark"/> after each
    /// of the two figures it has, a space between ("+0.8 \u2020"); the values are the hit's own (branch
    /// DirectionNotes, 1.7.2; finding A5). A figure that is missing for a recorded reason
    /// (<see cref="PrimaryDirectionHit.NoMonthsPerMinuteReasons"/>, <see cref="PrimaryDirectionHit.NoRangeReasons"/>)
    /// prints the em dash and <see cref="NoFigureMark"/>; one missing with no reason recorded, the em dash alone.
    /// </remarks>
    /// <param name="hit">The hit.</param>
    /// <param name="withRange">Whether the Range column is printed.</param>
    /// <returns>The row.</returns>
    internal static string FormatRow(PrimaryDirectionHit hit, bool withRange)
    {
        ArgumentNullException.ThrowIfNull(hit);

        string motion = hit.Motion == PrimaryDirectionMotion.Direct ? "D" : "C";
        string months = FormatMonthsPerMinute(hit.MonthsPerMinute);
        if (hit.MonthsPerMinute is not null && hit.IsTurning)
            months = $"{months} {TurningMark}";
        else if (hit.MonthsPerMinute is null && hit.NoMonthsPerMinuteReasons != PrimaryDirectionGapReasons.None)
            months = $"{months} {NoFigureMark}";

        string row = string.Create(Inv,
            $"| {CalendarDateFormatter.Date(hit.InstantUtc)} | {hit.Years:F2} | {motion} | {hit.Significator} | {AspectLabel(hit)} | {hit.Promissor} | {PositionFormatter.FormatArc(hit.Arc)} | {months} |");

        if (!withRange)
            return row;

        string range;
        if (hit.RangeStartUtc is DateTime start && hit.RangeEndUtc is DateTime end)
        {
            range = $"{CalendarDateFormatter.Date(start)} to {CalendarDateFormatter.Date(end)}";
            if (hit.IsTurning)
                range = $"{range} {TurningMark}";
        }
        else
        {
            range = hit.NoRangeReasons != PrimaryDirectionGapReasons.None ? $"{NoFigure} {NoFigureMark}" : NoFigure;
        }

        return $"{row} {range} |";
    }

    /// <summary>
    /// The aspect label: cnj, opp, sxt sin or dex, sqr sin or dex, tri sin or dex (sin for the positive angle,
    /// dex for the negative), antiscion, contra-antiscion.
    /// </summary>
    /// <param name="hit">The hit.</param>
    /// <returns>The label.</returns>
    internal static string AspectLabel(PrimaryDirectionHit hit)
    {
        ArgumentNullException.ThrowIfNull(hit);
        string side = hit.AspectAngle >= 0.0 ? "sin" : "dex";
        return hit.Aspect switch
        {
            PrimaryDirectionAspect.Conjunction => "cnj",
            PrimaryDirectionAspect.Opposition => "opp",
            PrimaryDirectionAspect.Sextile => $"sxt {side}",
            PrimaryDirectionAspect.Square => $"sqr {side}",
            PrimaryDirectionAspect.Trine => $"tri {side}",
            PrimaryDirectionAspect.Antiscion => "antiscion",
            PrimaryDirectionAspect.ContraAntiscion => "contra-antiscion",
            _ => hit.Aspect.ToString(),
        };
    }

    /// <summary>The months per minute, signed to one decimal ("+0.0;-0.0;0.0"), or an em dash when null.</summary>
    /// <param name="monthsPerMinute">The figure, or null.</param>
    /// <returns>The cell.</returns>
    internal static string FormatMonthsPerMinute(double? monthsPerMinute) =>
        monthsPerMinute is double months ? months.ToString("+0.0;-0.0;0.0", Inv) : NoFigure;
}
