using System.Xml.Linq;

using FluentAssertions;

namespace AstroCast.Tests.Installer;

/// <summary>
/// The installer's default folder and the searches that keep an earlier install's folder (branch InstallFolder,
/// 1.8.1; Steve's ruling of 2026-12-08): a fresh install offers <c>%LOCALAPPDATA%\Programs\AstroCast</c>, where
/// through 1.8.0 it offered <c>%LOCALAPPDATA%\Thornhill Computer Software\AstroCast</c>, and an AstroCast installed
/// before keeps its folder. The installer has no test project of its own, so its WiX sources are read from the
/// repository.
/// </summary>
/// <remarks>
/// WiX generates each file component's GUID from the default install path when the MSI is built, so the new default
/// gave every file component a new GUID. The component search that finds 1.7.1, which recorded no folder, keeps
/// 1.7.1's GUID as a literal: changed to a later build's GUID it would no longer find 1.7.1, and an upgrade from 1.7.1
/// would leave its folder and the database in it behind.
/// </remarks>
public sealed class InstallerFolderTests
{
    /// <summary>The namespace of the WiX v4 schema, which both installer sources declare.</summary>
    private static readonly XNamespace Wix = "http://wixtoolset.org/schemas/v4/wxs";

    /// <summary>
    /// The default install folder is <c>AstroCast</c> in a folder named <c>Programs</c> under the standard directory
    /// <c>LocalAppDataFolder</c>, and no directory is named after the company, as the folder offered before 1.8.1
    /// was.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Directories_DefaultInstallFolder_IsProgramsAstroCastUnderLocalAppData()
    {
        XDocument directories = LoadInstallerSource("Directories.wxs");

        XElement installFolder = directories.Descendants(Wix + "Directory")
            .Should().ContainSingle(element => (string?)element.Attribute("Id") == "INSTALLFOLDER").Which;
        ((string?)installFolder.Attribute("Name")).Should().Be("AstroCast");

        installFolder.Parent.Should().NotBeNull("INSTALLFOLDER sits in the folder above it");
        XElement programs = installFolder.Parent!;
        programs.Name.Should().Be(Wix + "Directory");
        ((string?)programs.Attribute("Name")).Should().Be("Programs");

        programs.Parent.Should().NotBeNull("the Programs folder sits under a standard directory");
        XElement root = programs.Parent!;
        root.Name.Should().Be(Wix + "StandardDirectory");
        ((string?)root.Attribute("Id")).Should().Be("LocalAppDataFolder");

        directories.Descendants(Wix + "Directory")
            .Should().NotContain(element => (string?)element.Attribute("Name") == "Thornhill Computer Software");
    }

    /// <summary>
    /// The component search that finds the folder of 1.7.1, which recorded none, keeps the GUID 1.7.1 gave the
    /// component holding <c>AstroCast.exe</c>, <c>2DB7EFBE-419D-5180-B965-3571232245F2</c>, and puts that folder in
    /// <c>FOUNDINSTALLFOLDER</c>. A build from 1.8.1 gives that component another GUID; this literal must not follow
    /// it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Package_ComponentSearch_KeepsThe171ExecutableGuid()
    {
        XDocument package = LoadInstallerSource("Package.wxs");

        XElement search = package.Descendants(Wix + "ComponentSearch")
            .Should().ContainSingle(element => (string?)element.Attribute("Id") == "InstalledAstroCastExe").Which;
        ((string?)search.Attribute("Guid")).Should().Be("2DB7EFBE-419D-5180-B965-3571232245F2");
        ((string?)search.Attribute("Type")).Should().Be("file");

        search.Parent.Should().NotBeNull("the search sets a property");
        XElement property = search.Parent!;
        property.Name.Should().Be(Wix + "Property");
        ((string?)property.Attribute("Id")).Should().Be("FOUNDINSTALLFOLDER");
    }

    /// <summary>
    /// The directory search <c>OLDDEFAULTFOLDER</c> looks in the folder versions before 1.8.1 offered,
    /// <c>[LocalAppDataFolder]Thornhill Computer Software\AstroCast</c>, and no deeper; and
    /// <c>SetInstallFolderFromOldDefault</c> gives that folder to <c>INSTALLFOLDER</c> after the record and the
    /// component search, only while <c>INSTALLFOLDER</c> is unset and only if the folder was found.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Package_DirectorySearch_LooksInTheFolderVersionsBefore181Offered()
    {
        XDocument package = LoadInstallerSource("Package.wxs");

        XElement search = package.Descendants(Wix + "DirectorySearch")
            .Should().ContainSingle(element => (string?)element.Attribute("Id") == "OldDefaultFolder").Which;
        ((string?)search.Attribute("Path")).Should().Be(@"[LocalAppDataFolder]Thornhill Computer Software\AstroCast");
        ((string?)search.Attribute("Depth")).Should().Be("0");

        search.Parent.Should().NotBeNull("the search sets a property");
        XElement property = search.Parent!;
        property.Name.Should().Be(Wix + "Property");
        ((string?)property.Attribute("Id")).Should().Be("OLDDEFAULTFOLDER");

        XElement setter = package.Descendants(Wix + "SetProperty")
            .Should().ContainSingle(element => (string?)element.Attribute("Action") == "SetInstallFolderFromOldDefault").Which;
        ((string?)setter.Attribute("Id")).Should().Be("INSTALLFOLDER");
        ((string?)setter.Attribute("Value")).Should().Be("[OLDDEFAULTFOLDER]");
        ((string?)setter.Attribute("After")).Should().Be("SetInstallFolderFromSearch");
        ((string?)setter.Attribute("Sequence")).Should().Be("first");
        ((string?)setter.Attribute("Condition")).Should().Be("NOT INSTALLFOLDER AND OLDDEFAULTFOLDER");
    }

    /// <summary>Loads one of the installer's WiX sources from <c>src/AstroCast.Installer</c> in the repository.</summary>
    /// <param name="fileName">The source's file name, such as <c>Package.wxs</c>.</param>
    /// <returns>The source, parsed.</returns>
    /// <exception cref="DirectoryNotFoundException">No folder above the test's output holds <c>AstroCast.slnx</c>.</exception>
    private static XDocument LoadInstallerSource(string fileName) =>
        XDocument.Load(Path.Combine(RepositoryRoot(), "src", "AstroCast.Installer", fileName));

    /// <summary>The repository root: the nearest folder above the test's output that holds <c>AstroCast.slnx</c>.</summary>
    /// <returns>The repository root's full path.</returns>
    /// <exception cref="DirectoryNotFoundException">No folder above the output holds <c>AstroCast.slnx</c>.</exception>
    private static string RepositoryRoot()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AstroCast.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No folder above {AppContext.BaseDirectory} holds AstroCast.slnx.");
    }
}
