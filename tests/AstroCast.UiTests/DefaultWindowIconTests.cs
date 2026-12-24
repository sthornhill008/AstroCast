using Avalonia.Headless.XUnit;
using Avalonia.Platform;

using Xunit;

namespace AstroCast.UiTests;

/// <summary>
/// The window icon on Linux (branch LinuxIcon, 1.8.3). On Linux the Avalonia head's project names the repository's
/// one icon file, <c>AstroCast.ico</c>, as its <c>ApplicationIcon</c>. Avalonia's build embeds that file in the
/// head's assembly under a fixed address, and at run time gives it to every window that sets no icon of its own,
/// so the taskbar and the window switcher show it.
/// </summary>
/// <remarks>
/// A headless test cannot see a window carry the icon: Avalonia looks the resource up in the entry assembly, which
/// here is the test host, and the headless platform keeps no icon. These tests hold what a test can: the resource
/// is in the head's assembly where the head was built on Linux, and in no other build. That the running window
/// carries it is checked on the built program, from the window's <c>_NET_WM_ICON</c> property.
/// </remarks>
public sealed class DefaultWindowIconTests
{
    /// <summary>The address Avalonia's build gives the default window icon in the head's assembly.</summary>
    private static readonly Uri Resource = new("avares://AstroCast.Avalonia/!__AvaloniaDefaultWindowIcon");

    /// <summary>
    /// The head's assembly holds the default window icon where it was built on Linux, and none where it was built
    /// on macOS or Windows: macOS has no window icons, and the head is not shipped on Windows. The tests run on
    /// the system that built them, so the system here stands for the build's.
    /// </summary>
    [AvaloniaFact]
    public void Resource_IsInTheHeadsAssembly_OnLinuxAlone() =>
        Assert.Equal(OperatingSystem.IsLinux(), AssetLoader.Exists(Resource));

    /// <summary>
    /// On Linux the resource is an icon file that names at least one image. An ICO file opens with a reserved
    /// zero, then the type 1, then its count of images, each of the three as two bytes with the low byte first.
    /// </summary>
    [AvaloniaFact]
    public void Resource_IsAnIcoFileWithImages_OnLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using Stream stream = AssetLoader.Open(Resource);
        byte[] header = new byte[6];
        stream.ReadExactly(header);

        Assert.Equal(new byte[] { 0, 0, 1, 0 }, header[..4]);
        Assert.True(header[4] + (header[5] << 8) >= 1, "The icon file names no image.");
    }
}
