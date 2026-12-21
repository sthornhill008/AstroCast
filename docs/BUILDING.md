# Building AstroCast

How to build, test and package AstroCast on Windows and macOS, and how to make the prompt
library's zip. Every step here is one a script or a project file in this repository carries
out; the scripts' own comments say why each step is as it is. The conventions a change must
keep are in [CONTRIBUTING.md](../CONTRIBUTING.md), and every rule the engine follows is in
[CLAUDE.md](../CLAUDE.md).

## What you need

- The .NET 10 SDK. `global.json` names 10.0.300 and accepts a later feature band of it.
- On Windows, Visual Studio 2026 or the command line; on macOS, the command line or Rider.
- Nothing else for a build: the Swiss Ephemeris native libraries (`lib/swisseph/`), its data
  files (`ephe/`) and the time-zone database (inside the NodaTime package) come with the
  repository and its packages.

## Building

The root holds two solution files, so a bare `dotnet build` stops with MSB1011. Name one:

| System  | Command                                  | Builds                          |
|---------|------------------------------------------|---------------------------------|
| Windows | `dotnet build AstroCast.slnx`            | every project                   |
| macOS   | `dotnet build AstroCast.Mac.slnx`        | every project but the WPF head  |

Add `-c Release` for a Release build. To run a head from the source tree:

- `dotnet run --project src/AstroCast` (the WPF head, Windows)
- `dotnet run --project src/AstroCast.Avalonia` (the Avalonia head, the one shipped on macOS)
- `dotnet run --project src/AstroCast.Cli` (a smoke test: it takes no arguments, casts one
  chart and writes its JSON, Markdown and PDF beside the executable)

**The base map's key.** The map's background tiles need a CARTO key (the
[User Guide](USER_GUIDE.md) says how a user supplies one). A build embeds the key file named by
the `CartoKeyFile` property, by default `.astrocast/carto-key.txt` under your profile folder,
only when that file exists; without it the build succeeds, says so in one message, and the
program has no base map until a `carto-key.txt` is put where its message says. To build without
a key whatever your profile holds, pass `-p:CartoKeyFile=` a path that does not exist. Both
packaging scripts below do that, and stop if the published program carries a key. Never commit
a key.

## Testing

Two test projects, run separately:

```
dotnet test tests/AstroCast.Tests
dotnet test tests/AstroCast.UiTests
```

The first holds the engine's and the view models' tests; the second the Avalonia head's
headless UI tests, which run on both systems. `--filter Category=Unit` and
`--filter Category=Integration` narrow the first. Keep the two totals apart: they are separate
runs, and a sum hides which one moved. `CLAUDE.md` (*Current Status*) records the totals at
each branch.

The golden files under `tests/AstroCast.Tests` hold whole exports, compared with what the
program writes once the line endings and the values that change with each run (the time a
report was generated, the engine's version) are set aside. A change that moves a golden must
be able to say why each line moved.

The prompt library's chart wheel script, `prompts/tools/astrocast_wheel.py`, has tests of its
own in Python, which read the same golden files where they are:

```
python -I -m unittest discover -s tests/StandardWheel
```

They need Python 3.9 or later and no packages; the four tests that draw through ReportLab need it
and are skipped without it. Their count is a third figure, kept apart from the two above. They pin the SHA-256
of each wheel's SVG, which must be the same on Windows and macOS.

## The Windows installer

`BuildInstaller.ps1`, at the root, makes the MSI with the WiX 6 command-line tools. Install
them once:

```
dotnet tool install --global wix
wix extension add -g WixToolset.UI.wixext
```

Then run `.\BuildInstaller.ps1`. It:

1. clears the previous publish;
2. publishes the WPF head for `win-x64`, Release and self-contained (so the installed program
   needs no .NET on the machine), with no CARTO key, and checks that the licence and the
   third-party notices reached the output and that no key did;
3. copies the ephemeris files and the Swiss Ephemeris library into the publish folder;
4. writes `Components.wxs` by walking the whole publish folder, so nothing in it is left out;
5. builds the MSI from `Package.wxs`, `Directories.wxs` and `Components.wxs` in
   `src/AstroCast.Installer/`.

The result is `dist\AstroCast_<version>.msi`, the version read from the published program.
`dist\` is ignored by git. The MSI is not signed.

Try an installer in Windows Sandbox, or on a machine that holds no AstroCast charts of your
own: on Windows the program keeps its database beside itself, in the folder the installer
writes to.

## The macOS application and disk image

On a Mac with the Xcode command-line tools, three scripts in `build/macos/`:

1. `build-libswe.sh` compiles the Swiss Ephemeris library, `lib/swisseph/osx-arm64/libswe.dylib`,
   from the C sources in `lib/swisseph/src`, for macOS 15.0 and later. The library is in the
   repository already; run this only to rebuild it.
2. `make-bundle.sh [-o OUTPUT_DIR] [-c CONFIGURATION] [-r RID]` publishes the Avalonia head
   self-contained (by default Release, `osx-arm64`, into `build/macos/dist`), with no CARTO
   key, makes the icon, writes `Info.plist`, and checks that the library, the licence and the
   third-party notices are in `AstroCast.app`.
3. `package-macos.sh` signs, notarizes and packages the application that `make-bundle.sh`
   made; it never builds one. Each of its passes first runs both test projects.
   - With no argument it checks the bundle and stops, asking you to open the application and
     see that it works before anything is signed.
   - `--notarize` signs the bundle, has Apple notarize it, makes the disk image
     `AstroCast-v<version>-macOS-arm64.dmg` and verifies it.
   - `--dmg` makes and verifies the disk image again from an application already notarized.
   - `--sign-only` signs the bundle and stops, for trying it without a notarization.

`build/macos/SIGNING.md` is the signing and notarization procedure, with what each step is
for. Signing needs an Apple Developer ID certificate of your own.

## The prompt library's zip

A release carries the prompt library on its own, as `AstroCast_Prompt_Library_<date>.zip`,
where `<date>` is the library's release date in `prompts/MANIFEST.md`. `tools/make_prompt_zip.py`
(Python 3, no packages) makes it:

```
python3 -I tools/make_prompt_zip.py . GUIDE_PDF tools/READ_ME_FIRST.txt OUT_ZIP
```

On Windows the command is `python`, as in the tests' command above.

- It reads `prompts/` and `docs/PROMPT_LIBRARY_GUIDE.md` from the commit at `HEAD`, not from
  the working folder, so commit first. `prompts/tools/` is part of `prompts/`, so the zip
  carries the chart wheel script.
- The entries read from the commit are its stored bytes, the same on Windows and macOS whatever
  git's line-ending settings are; the script checks every one against its blob in the commit
  and stops if one differs.
- `GUIDE_PDF` is the Prompt Library Guide as a PDF, which goes into the zip as
  `AstroCast_Prompt_Library_Guide.pdf`.
- `OUT_ZIP` must not exist, and its name must end with the manifest's release date; the script
  stops otherwise. It writes that date into the first line of `READ_ME_FIRST.txt` and stamps
  every entry with it, so the same commit and the same PDF give the same zip.
- It reads the zip back, then prints the number of entries, the size and the SHA-256.

## The guides as PDFs

Markdown is the source of record for both guides (`docs/USER_GUIDE.md`,
`docs/PROMPT_LIBRARY_GUIDE.md`); their PDFs are renders of it. The scripts and the stylesheet
that make the PDFs are not in this repository.

## A release

- Versions: every versioned project carries the same version in four fields. The script and
  the steps for a bump and for the release's tag are in `.claude/skills/release-bump/`
  (`SKILL.md`); the tag goes on the release's last commit.
- The runtime: both packages are self-contained, and each carries the .NET runtime of the SDK
  that built it. No project file or script names the runtime's patch level, and `global.json`
  accepts any .NET 10 SDK from 10.0.300 on, an old patch as readily as the newest. Before a
  release, bring the SDK on the Windows machine and on the Mac to the newest .NET 10 patch, so
  that the MSI and the disk image carry the same runtime. A published program's
  `runtimeconfig.json` names its runtime, under `includedFrameworks`.
- The three files of a release are the MSI, the disk image and the prompt library's zip.
- The problem form: `.github/ISSUE_TEMPLATE/bug_report.yml` gives a version as the example in
  its version field. Move it to the release's version with the release's documents.
- The website: `website/Update-WebsiteRelease.ps1 -Version <version> -ReleaseFolder <folder>`
  writes the release's version, file names, sizes, addresses and checksums into the pages from
  those three files (`-WhatIf` shows the changes without writing). It runs under Windows
  PowerShell 5.1 and under PowerShell 7. `website/README.md` says how the site is built, checked
  and uploaded, and `website/tools/Build-Samples.ps1` renders its sample pages.
