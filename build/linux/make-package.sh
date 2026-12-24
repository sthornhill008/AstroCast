#!/bin/bash
#
# make-package.sh — build the Debian package of AstroCast for Linux x64.
#
# The package holds the Avalonia head published self-contained, so it carries
# its own .NET runtime and asks the system for a few libraries only. It lays
# the files out as Avalonia's own packaging guide does:
#
#   /usr/lib/astrocast/                  everything dotnet publish wrote,
#                                        with LICENSE, THIRD-PARTY-NOTICES.md,
#                                        the ephemeris files and libswe.so
#   /usr/bin/astrocast                   a two-line starter
#   /usr/share/applications/astrocast.desktop
#   /usr/share/icons/hicolor/<size>/apps/astrocast.png
#   /usr/share/doc/astrocast/copyright
#
# NOTHING OF THE USER'S IS IN THE PACKAGE
# ---------------------------------------
# The Linux head keeps its database, its logs and the optional map key in the
# user's data folder ($XDG_DATA_HOME/AstroCast, else .local/share/AstroCast in
# the home folder; AppPaths), never beside the program. So installing,
# upgrading and removing the package cannot touch a chart, and the package
# needs no maintainer script.
#
# BUILD IT ON LINUX
# -----------------
# The head's project names the window icon only where the build runs on Linux
# (CLAUDE.md, The Avalonia Head on Linux), so a package published on another
# system would have windows without an icon. The script refuses to run
# anywhere else, and checks that the icon is in the published assembly.
#
# NO BUILT-IN MAP KEY
# -------------------
# As on macOS and Windows, a package carries no CARTO key: the publish names a
# key file that does not exist, and the published assembly is checked for the
# resource (CLAUDE.md, Base Map).
#
# THE C LIBRARY FLOOR IS MEASURED, NOT ASSUMED
# --------------------------------------------
# Every native file in the package asks for versions of the C library's
# functions. The newest version any of them asks for is the oldest C library
# the package runs on, and it is written into the package's Depends line. It
# is the Linux form of the macOS bundle's LSMinimumSystemVersion.
#
# USAGE
#   build/linux/make-package.sh [-o OUTPUT_DIR] [-c CONFIGURATION]
#
# Defaults: OUTPUT_DIR=build/linux/dist, CONFIGURATION=Release
#
# It needs dotnet (the version global.json asks for, first in PATH),
# dpkg-deb, objdump, file, desktop-file-validate and python3 with Pillow.
# The built package is checked, without installing it, by
# build/linux/inspect-package.sh.
#
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

CONFIGURATION="Release"
OUTPUT_DIR="$REPO_ROOT/build/linux/dist"

# The package's name is permanent: an upgrade replaces the installed package
# of the same name, and a changed name would install beside it.
PACKAGE="astrocast"
ARCH="amd64"
RID="linux-x64"
APP_NAME="AstroCast"
SUMMARY="astrological chart calculator"
HOMEPAGE="https://www.sthornhill.com/AstroCast/"
# The maintainer's name alone, with no address: so far the package is built
# for the maintainer's own machine (CLAUDE.md, The Linux Package).
MAINTAINER="Steve Thornhill"

# The apphost derives the names of its sidecar files from its own filename, so
# the executable keeps the assembly's name. It is also the window's class
# (WM_CLASS), which the menu entry names so that the taskbar puts the window
# under the entry.
EXECUTABLE_NAME="AstroCast.Avalonia"

while [[ $# -gt 0 ]]; do
  case "$1" in
    -o|--output)        OUTPUT_DIR="$2"; shift 2 ;;
    -c|--configuration) CONFIGURATION="$2"; shift 2 ;;
    -h|--help)
      sed -n '/^# USAGE/,/^#$/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
      exit 0 ;;
    *) echo "error: unknown argument '$1'" >&2; exit 2 ;;
  esac
done

PROJECT="$REPO_ROOT/src/AstroCast.Avalonia/AstroCast.Avalonia.csproj"
PRESENTATION_PROJECT="$REPO_ROOT/src/AstroCast.Presentation/AstroCast.Presentation.csproj"
ICON_FILE="$REPO_ROOT/AstroCast.ico"

# A path that must not exist: publishing with CartoKeyFile naming it embeds no
# key. Checked after the publish below.
NO_KEY_FILE="$REPO_ROOT/build/linux/no-carto-key-here"

fail() { echo "error: $*" >&2; exit 1; }
step() { echo; echo "==> $*"; }

# ---------------------------------------------------------------------------
# Guards: the system, the tools, the sources.
# ---------------------------------------------------------------------------
[[ "$(uname -s)" == "Linux" ]] || fail "this script builds a Linux package and must run on Linux (found $(uname -s))"
[[ "$(uname -m)" == "x86_64" ]] || fail "this script builds for x86_64 and must run on it (found $(uname -m))"

for tool in dotnet dpkg-deb objdump file desktop-file-validate python3 sha256sum; do
  command -v "$tool" >/dev/null 2>&1 || fail "$tool is not installed or not in PATH"
done
python3 -I -c "import PIL" 2>/dev/null || fail "python3 has no Pillow (the python3-pil package); the menu icons are cut with it"

[[ -f "$PROJECT" ]] || fail "no project at $PROJECT"
[[ -f "$ICON_FILE" ]] || fail "no icon file at $ICON_FILE"
[[ ! -e "$NO_KEY_FILE" ]] || fail "$NO_KEY_FILE exists; it must not, or the publish would embed it as the built-in CARTO key"

# ---------------------------------------------------------------------------
# Version. AstroCast.Presentation is the authority, as in the macOS script:
# the window title and the status bar read that assembly's version.
# ---------------------------------------------------------------------------
step "Resolving version"
cd "$REPO_ROOT"
VERSION="$(dotnet msbuild "$PRESENTATION_PROJECT" -getProperty:InformationalVersion -nologo | tr -d '[:space:]')"
AVALONIA_VERSION="$(dotnet msbuild "$PROJECT" -getProperty:InformationalVersion -nologo | tr -d '[:space:]')"
[[ -n "$VERSION" ]] || fail "could not read InformationalVersion from AstroCast.Presentation"
[[ "$VERSION" == "$AVALONIA_VERSION" ]] || fail "version drift: AstroCast.Presentation is $VERSION but AstroCast.Avalonia is $AVALONIA_VERSION"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "version '$VERSION' is not three numbers"
echo "    $APP_NAME $VERSION"

PKG_ROOT="$OUTPUT_DIR/${PACKAGE}_${VERSION}_${ARCH}"
DEB="$OUTPUT_DIR/${PACKAGE}_${VERSION}_${ARCH}.deb"
APP_DIR="$PKG_ROOT/usr/lib/$PACKAGE"

# ---------------------------------------------------------------------------
# A clean staging tree. Only a tree this script made is deleted.
# ---------------------------------------------------------------------------
if [[ -e "$PKG_ROOT" ]]; then
  grep -q "^Package: $PACKAGE\$" "$PKG_ROOT/DEBIAN/control" 2>/dev/null \
    || fail "$PKG_ROOT exists but is not a tree this script produced; refusing to delete it"
  rm -rf "$PKG_ROOT"
fi
rm -f "$DEB"
mkdir -p "$APP_DIR"

# ---------------------------------------------------------------------------
# Publish. Self-contained and untrimmed, as the macOS bundle is. The ephemeris
# files, the Swiss Ephemeris library, LICENSE and the notices reach the output
# through AstroCast.Core's project, and are checked below, not assumed.
# ---------------------------------------------------------------------------
step "Publishing $CONFIGURATION/$RID (self-contained) into the package tree"
dotnet publish "$PROJECT" \
  --configuration "$CONFIGURATION" \
  --runtime "$RID" \
  --self-contained true \
  --output "$APP_DIR" \
  -p:CartoKeyFile="$NO_KEY_FILE" \
  --nologo

# ---------------------------------------------------------------------------
# No built-in CARTO key. The resource's name is ASCII in the assembly's
# metadata: the count is 1 with a key and 0 without.
# ---------------------------------------------------------------------------
step "Checking that no CARTO key was embedded"
PRESENTATION_DLL="$APP_DIR/AstroCast.Presentation.dll"
[[ -f "$PRESENTATION_DLL" ]] || fail "AstroCast.Presentation.dll did not survive publish"
KEY_COUNT="$(LC_ALL=C grep -a -c 'AstroCast.Presentation.CartoKey' "$PRESENTATION_DLL" || true)"
[[ "$KEY_COUNT" == "0" ]] || fail "AstroCast.Presentation.dll carries the AstroCast.Presentation.CartoKey resource (count ${KEY_COUNT:-unreadable}); a package must ship no key"
echo "    no key resource in AstroCast.Presentation.dll"

# ---------------------------------------------------------------------------
# What must have survived the publish.
# ---------------------------------------------------------------------------
step "Verifying the published files"
[[ -x "$APP_DIR/$EXECUTABLE_NAME" ]] || fail "executable missing or not executable: $APP_DIR/$EXECUTABLE_NAME"
file -b "$APP_DIR/$EXECUTABLE_NAME" | grep -q "^ELF 64-bit" || fail "$EXECUTABLE_NAME is not a 64-bit ELF executable"
[[ -f "$APP_DIR/libswe.so" ]] || fail "libswe.so did not survive publish; the engine cannot compute without it"
[[ -f "$APP_DIR/THIRD-PARTY-NOTICES.md" ]] || fail "THIRD-PARTY-NOTICES.md did not survive publish; the package must ship its third-party notices"
[[ -f "$APP_DIR/LICENSE" ]] || fail "LICENSE did not survive publish; the package must ship AstroCast's licence"
EPHE_COUNT="$(find "$APP_DIR/ephe" -type f 2>/dev/null | wc -l | tr -d ' ')"
[[ "$EPHE_COUNT" == "7" ]] || fail "expected 7 files in ephe/, found $EPHE_COUNT"
[[ -f "$APP_DIR/libcoreclr.so" ]] || fail "libcoreclr.so missing: the publish was not self-contained"

# The window icon: Avalonia's build embeds the file ApplicationIcon names under
# this address, and only where the build runs on Linux.
ICON_COUNT="$(LC_ALL=C grep -a -c '!__AvaloniaDefaultWindowIcon' "$APP_DIR/$EXECUTABLE_NAME.dll" || true)"
[[ "$ICON_COUNT" != "0" ]] || fail "$EXECUTABLE_NAME.dll carries no default window icon; the windows would have none"

DEPS="$APP_DIR/$EXECUTABLE_NAME.deps.json"
[[ -f "$DEPS" ]] || fail "missing $DEPS"
python3 -I - "$DEPS" "$VERSION" <<'PY' || fail "published assembly versions disagree with the package's version"
import json, sys
deps, version = sys.argv[1], sys.argv[2]
data = json.load(open(deps))
found = False
for libs in data["targets"].values():
    for name in libs:
        if name.startswith("AstroCast.Presentation/"):
            found = True
            if name.split("/", 1)[1] != version:
                print(f"  deps.json reports {name}, expected AstroCast.Presentation/{version}", file=sys.stderr)
                sys.exit(1)
sys.exit(0 if found else 1)
PY

echo "    executable   $(file -b "$APP_DIR/$EXECUTABLE_NAME" | cut -d, -f1-2)"
echo "    libswe.so, THIRD-PARTY-NOTICES.md and LICENSE present"
echo "    ephe/        $EPHE_COUNT files"
echo "    self-contained runtime present"
echo "    window icon in $EXECUTABLE_NAME.dll"
echo "    deps.json agrees with version $VERSION"

# ---------------------------------------------------------------------------
# The starter, the menu entry, the icons and the copyright file.
# ---------------------------------------------------------------------------
step "Writing the starter, the menu entry and the icons"
mkdir -p "$PKG_ROOT/usr/bin" "$PKG_ROOT/usr/share/applications" "$PKG_ROOT/usr/share/doc/$PACKAGE"

cat > "$PKG_ROOT/usr/bin/$PACKAGE" <<STARTER
#!/bin/sh
exec /usr/lib/$PACKAGE/$EXECUTABLE_NAME "\$@"
STARTER

DESKTOP_FILE="$PKG_ROOT/usr/share/applications/$PACKAGE.desktop"
cat > "$DESKTOP_FILE" <<DESKTOP
[Desktop Entry]
Type=Application
Name=$APP_NAME
Comment=Astrological chart calculator
Exec=$PACKAGE
Icon=$PACKAGE
Terminal=false
Categories=Education;
StartupWMClass=$EXECUTABLE_NAME
DESKTOP
# One main category: with two, the entry is shown twice in some menus, and the
# validator says so.
VALIDATION="$(desktop-file-validate "$DESKTOP_FILE" 2>&1 || true)"
[[ -z "$VALIDATION" ]] || fail "the menu entry does not pass desktop-file-validate: $VALIDATION"

# The menu's icons are the images the icon file already holds, one PNG a size,
# so Linux shows what Windows shows. For each size the image with the most
# colours is taken.
python3 -I - "$ICON_FILE" "$PKG_ROOT/usr/share/icons/hicolor" "$PACKAGE" <<'PY' || fail "could not cut the menu icons from the icon file"
import os, sys
from PIL import Image
ico_path, hicolor, name = sys.argv[1], sys.argv[2], sys.argv[3]
ico = Image.open(ico_path)
sizes = sorted(ico.ico.sizes())
if not sizes:
    sys.exit(1)
for width, height in sizes:
    if width != height:
        continue
    folder = os.path.join(hicolor, f"{width}x{height}", "apps")
    os.makedirs(folder, exist_ok=True)
    ico.ico.getimage((width, height)).convert("RGBA").save(os.path.join(folder, name + ".png"))
    print(f"    icon         {width} x {height}")
PY

cat > "$PKG_ROOT/usr/share/doc/$PACKAGE/copyright" <<COPYRIGHT
$APP_NAME $VERSION
Copyright (C) 2026 Thornhill Computer Software
Source: https://github.com/sthornhill008/AstroCast

$APP_NAME is free software under the GNU Affero General Public License,
version 3 or (at your option) any later version. It comes with no warranty.

The licence's full text is installed as /usr/lib/$PACKAGE/LICENSE.

The package also carries the .NET runtime, the Swiss Ephemeris and the other
components named in /usr/lib/$PACKAGE/THIRD-PARTY-NOTICES.md, each under the
licence that file gives for it.
COPYRIGHT

# ---------------------------------------------------------------------------
# Modes. A package's files belong to root and are readable by everyone; only
# the programs are executable.
# ---------------------------------------------------------------------------
find "$PKG_ROOT" -type d -exec chmod 755 {} +
find "$PKG_ROOT" -type f -exec chmod 644 {} +
chmod 755 "$PKG_ROOT/usr/bin/$PACKAGE" "$APP_DIR/$EXECUTABLE_NAME"
[[ ! -f "$APP_DIR/createdump" ]] || chmod 755 "$APP_DIR/createdump"

# ---------------------------------------------------------------------------
# The C library floor: the newest GLIBC version any native file asks for.
# ---------------------------------------------------------------------------
step "Measuring the C library floor from the native files"
FLOOR=""
FLOOR_SETTERS=()
ELF_COUNT=0
while IFS= read -r binary; do
  [[ "$(head -c 4 "$binary" | od -An -tx1 | tr -d ' \n')" == "7f454c46" ]] || continue
  ELF_COUNT=$((ELF_COUNT + 1))
  asked="$(objdump -T "$binary" 2>/dev/null | grep -o 'GLIBC_[0-9][0-9.]*' | sed 's/^GLIBC_//' | sort -V | tail -n 1 || true)"
  [[ -n "$asked" ]] || continue
  if [[ -z "$FLOOR" || "$(printf '%s\n%s\n' "$FLOOR" "$asked" | sort -V | tail -n 1)" != "$FLOOR" ]]; then
    FLOOR="$asked"
    FLOOR_SETTERS=("$(basename "$binary")")
  elif [[ "$asked" == "$FLOOR" ]]; then
    FLOOR_SETTERS+=("$(basename "$binary")")
  fi
done < <(find "$APP_DIR" -type f | LC_ALL=C sort)
[[ -n "$FLOOR" ]] || fail "could not determine a C library floor from the published files"
echo "    glibc $FLOOR (of $ELF_COUNT native files; set by ${FLOOR_SETTERS[*]})"

# ---------------------------------------------------------------------------
# The control file.
#
# Depends is three lists. The C library, at the floor just measured. What a
# self-contained .NET program needs (Microsoft's list): the C++ and GCC
# support libraries, ICU, OpenSSL, Kerberos, zlib, the certificate store and
# the time-zone data; ICU and OpenSSL are named differently from one release
# of a distribution to the next, so each is a list of alternatives. And what
# Avalonia needs on X11 (its packaging guide's list).
# ---------------------------------------------------------------------------
step "Writing the control file"
mkdir -p "$PKG_ROOT/DEBIAN"
INSTALLED_KB="$(du -sk --exclude=DEBIAN "$PKG_ROOT" | cut -f1)"
cat > "$PKG_ROOT/DEBIAN/control" <<CONTROL
Package: $PACKAGE
Version: $VERSION
Architecture: $ARCH
Maintainer: $MAINTAINER
Installed-Size: $INSTALLED_KB
Depends: libc6 (>= $FLOOR), libgcc-s1, libstdc++6, libicu78 | libicu76 | libicu74 | libicu72 | libicu70, libssl3t64 | libssl3, libgssapi-krb5-2, zlib1g, ca-certificates, tzdata, libx11-6, libice6, libsm6, libfontconfig1
Recommends: libgtk-3-0t64 | libgtk-3-0
Section: science
Priority: optional
Homepage: $HOMEPAGE
Description: $SUMMARY
 AstroCast casts charts on the Swiss Ephemeris in the tropical zodiac,
 analyses them with the traditional and modern techniques of Western
 astrology, and writes every result out as a Markdown report.
 .
 The package carries its own .NET runtime. Charts, logs and the optional
 map key are kept in the user's data folder, never beside the program.
CONTROL
chmod 755 "$PKG_ROOT/DEBIAN"
chmod 644 "$PKG_ROOT/DEBIAN/control"

# ---------------------------------------------------------------------------
# Build the package. --root-owner-group gives every file to root without
# fakeroot. xz is named because every dpkg reads it: left to itself, Ubuntu's
# dpkg-deb packs with zstd, which an older dpkg refuses.
# ---------------------------------------------------------------------------
step "Building the package"
dpkg-deb --root-owner-group -Zxz --build "$PKG_ROOT" "$DEB" >/dev/null

[[ -f "$DEB" ]] || fail "dpkg-deb wrote no package"
[[ "$(dpkg-deb -f "$DEB" Package)" == "$PACKAGE" ]] || fail "the package's name is not $PACKAGE"
[[ "$(dpkg-deb -f "$DEB" Version)" == "$VERSION" ]] || fail "the package's version is not $VERSION"
[[ "$(dpkg-deb -f "$DEB" Architecture)" == "$ARCH" ]] || fail "the package's architecture is not $ARCH"
NOT_ROOT="$(dpkg-deb --contents "$DEB" | awk '$2 != "root/root"' | wc -l | tr -d ' ')"
[[ "$NOT_ROOT" == "0" ]] || fail "$NOT_ROOT entries of the package do not belong to root"

FILE_COUNT="$(dpkg-deb --contents "$DEB" | grep -c -v '/$' || true)"
DEB_SIZE="$(du -h "$DEB" | cut -f1 | tr -d ' ')"
DEB_SHA="$(sha256sum "$DEB" | cut -d' ' -f1)"

step "Built $DEB"
echo "    version      $VERSION"
echo "    files        $FILE_COUNT"
echo "    installed    $INSTALLED_KB KiB"
echo "    package      $DEB_SIZE"
echo "    sha256       $DEB_SHA"
echo "    C library    glibc $FLOOR or later"
echo "    base map     no built-in key; the user supplies carto-key.txt"
echo
echo "Check it, without installing it, with:"
echo "    $SCRIPT_DIR/inspect-package.sh $DEB WORK_DIR"
echo "    (WORK_DIR: a folder that does not exist yet)"
echo "The package is unsigned. Install it with:"
echo "    sudo apt install $DEB"
echo "Remove it with:"
echo "    sudo apt remove $PACKAGE"
echo "Neither touches the charts, which stay in the user's data folder."
