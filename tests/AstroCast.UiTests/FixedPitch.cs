using System.Globalization;

using Avalonia.Media;
using Avalonia.Media.TextFormatting;

using Xunit;

namespace AstroCast.UiTests;

/// <summary>
/// Checks that a font family is drawn in a fixed-pitch font on the machine the tests run on (branch
/// LinuxEdges, 1.8.3).
/// </summary>
/// <remarks>
/// A list of family names says what is asked for, not what is drawn: where none of the names is installed,
/// Avalonia falls back to the default font, which is proportional, and nothing fails. Measuring two strings
/// of one length, the narrowest letter's and the widest's, catches that.
/// </remarks>
internal static class FixedPitch
{
    /// <summary>
    /// Asserts that ten letters i and ten letters M, laid out in a family at a size, in the regular weight and
    /// style, are equally wide.
    /// </summary>
    /// <param name="family">The font family, as a control names it.</param>
    /// <param name="fontSize">The font size, in device-independent pixels.</param>
    public static void AssertFixedPitch(FontFamily family, double fontSize)
    {
        double narrow = WidthOf("iiiiiiiiii", family, fontSize);
        double wide = WidthOf("MMMMMMMMMM", family, fontSize);

        Assert.True(
            Math.Abs(wide - narrow) < 0.01,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Ten letters i are {narrow:F2} px wide and ten letters M {wide:F2} px, so the font drawn is not " +
                $"fixed-pitch. The family names: {string.Join(", ", family.FamilyNames)}."));
    }

    /// <summary>The width of a text on one line, as Avalonia lays it out.</summary>
    /// <param name="text">The text.</param>
    /// <param name="family">The font family.</param>
    /// <param name="fontSize">The font size.</param>
    /// <returns>The width, in device-independent pixels.</returns>
    private static double WidthOf(string text, FontFamily family, double fontSize)
    {
        using TextLayout layout = new(text, new Typeface(family, FontStyle.Normal, FontWeight.Normal), fontSize, null);
        return layout.Width;
    }
}
