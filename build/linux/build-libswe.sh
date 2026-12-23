#!/bin/bash
#
# build-libswe.sh — compile the Swiss Ephemeris native library for Linux x64
# from the vendored C sources in lib/swisseph/src.
#
# ONE STATE FOR EVERY THREAD — DO NOT REMOVE -DTLSOFF
# ---------------------------------------------------
# The library keeps its state (the ephemeris path, its open files, what it has
# already computed) in variables that sweodef.h makes thread-local on Linux
# unless TLSOFF is defined. On macOS the same sources leave them shared by the
# whole process, as the Windows library does, and the program is written for
# that: EphemerisService sets the ephemeris path once, on the thread that makes
# it, and puts every call to the library behind one lock.
#
# Built without -DTLSOFF, every other thread on Linux finds a library that was
# never given its path. Chiron fails there ("SwissEph file 'seas_18.se1' not
# found in PATH '.:/users/ephe2/:/users/ephe/'"), and the Sun to Pluto are
# answered in silence from the library's built-in Moshier model, near the
# files' values and not equal to them (the Moon at J2000.0 by 0.000024 degree),
# which moves an event's time by seconds. The first run of the tests on Linux
# (2026-12-23) had 654 of 4968 fail, while the build, the checks then in this
# script and the command-line smoke test all passed: each of those works on
# one thread.
#
# With -DTLSOFF the Linux library behaves as the other two do. Two checks below
# hold it: the library has no thread-local segment, and a path set on one
# thread reads Chiron from the files on another.
#
# THE GLIBC FLOOR — DO NOT REMOVE THE PIN
# ---------------------------------------
# A library linked on Linux asks, function by function, for the newest version
# of each C library function that the build machine has. The loader on an older
# system refuses the whole library when one of those versions is missing
# ("version `GLIBC_2.38' not found"). This is the Linux form of the macOS
# deployment target (build/macos/build-libswe.sh): nothing fails on the build
# machine, and the application fails on the older system, when its first
# P/Invoke loads the library.
#
# Built plainly on Ubuntu 24.04 (glibc 2.39), this library asks for:
#
#     fmod            GLIBC_2.38
#     dladdr          GLIBC_2.34
#     exp, log, pow   GLIBC_2.29
#
# so it would load on nothing older than glibc 2.38: not on Ubuntu 22.04
# (2.35), Linux Mint 21 (2.35) or Debian 12 (2.36). The pin below asks instead
# for the fmod that every x86-64 glibc has carried since 2.2.5. fmod is exact,
# and the two versions differ only in how an error is reported, so no result
# changes.
#
# Rebuilding without the pin on a newer machine brings the fault back in
# silence: the goldens pass, because the compiled code is fine. Only the check
# of the versions the library asks for, below, catches it.
#
# WHY 2.34 AND NOT LOWER
# ----------------------
# A floor is a maximum, so lowering this file below the highest floor among the
# native libraries the packages bring buys nothing. Measured from the restored
# packages on 2026-12-23:
#
#     2.14   libHarfBuzzSharp.so, libqpdf.so
#     2.27   libSkiaSharp.so
#     2.29   libQuestPdfSkia.so
#     2.34   libe_sqlite3.so   (SQLitePCLRaw.lib.e_sqlite3 2.1.12)
#
# Those files are not ours to rebuild, so 2.34 is the lowest floor the
# application can reach today, and with the one pin this library sits exactly
# on it (dladdr). If the packages' floor ever drops, lowering GLIBC_FLOOR here
# and adding the pins it then asks for is the follow-up. The .NET runtime's own
# files are not in this list: they are measured when a package is made.
#
# NOTHING IS WRITTEN UNTIL EVERY CHECK PASSES
# -------------------------------------------
# The library is built and checked in a temporary folder and copied to OUTPUT
# only at the end, so a failed check leaves the library already there as it
# was.
#
# USAGE
#   build/linux/build-libswe.sh [-f GLIBC_FLOOR] [-o OUTPUT]
#
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

GLIBC_FLOOR="2.34"
OUTPUT="$REPO_ROOT/lib/swisseph/linux-x64/libswe.so"
SRC="$REPO_ROOT/lib/swisseph/src"
EPHE="$REPO_ROOT/ephe"

# The nine translation units the macOS script established. This is not the
# whole of lib/swisseph/src: swetest.c, swemini.c, obama.c and swevents.c are
# sample programs with their own main(), and sweephe4.c / swephgen4.c belong to
# the separate ephemeris-file-generation tool.
TRANSLATION_UNITS=(
  swecl.c swedate.c swehel.c swehouse.c swejpl.c
  swemmoon.c swemplan.c sweph.c swephlib.c
)

# The functions pinned to the version every x86-64 glibc has (2.2.5). Add a
# name here only when the floor check below names it, and only after reading
# what changed between its versions.
PINNED_FUNCTIONS=(fmod)

# The only shared objects the library may need: the C library and its maths
# library. (A library with thread-local state also needs the loader itself,
# ld-linux-x86-64.so.2; seeing it here means -DTLSOFF was lost.)
ALLOWED_NEEDED=(libm.so.6 libc.so.6)

while [[ $# -gt 0 ]]; do
  case "$1" in
    -f|--floor)  GLIBC_FLOOR="$2"; shift 2 ;;
    -o|--output) OUTPUT="$2"; shift 2 ;;
    -h|--help)   sed -n '/^# USAGE/,/^set -euo/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//' | head -n -1; exit 0 ;;
    *) echo "error: unknown argument '$1'" >&2; exit 2 ;;
  esac
done

fail() { echo "error: $*" >&2; exit 1; }
step() { echo; echo "==> $*"; }

# True when version $1 is at or below version $2 (2.9 is below 2.34).
version_at_most() { [[ "$(printf '%s\n%s\n' "$1" "$2" | sort -V | head -n 1)" == "$1" ]]; }

# The glibc versions a shared object asks for, one a line, lowest first.
glibc_versions() { objdump -T "$1" | { grep -o 'GLIBC_[0-9][0-9.]*' || true; } | sed 's/^GLIBC_//' | sort -uV; }

[[ "$(uname -s)" == "Linux" ]] || fail "this builds a Linux library and must run on Linux (found $(uname -s))"
[[ "$(uname -m)" == "x86_64" ]] || fail "this builds for x86_64 only (found $(uname -m)); the pins name x86-64 symbol versions"
for tool in gcc objdump readelf nm sha256sum; do
  command -v "$tool" >/dev/null || fail "$tool not found; install gcc and binutils"
done
[[ "$GLIBC_FLOOR" =~ ^[0-9]+\.[0-9]+$ ]] || fail "the floor must look like 2.34 (got '$GLIBC_FLOOR')"

for tu in "${TRANSLATION_UNITS[@]}"; do
  [[ -f "$SRC/$tu" ]] || fail "missing translation unit: $SRC/$tu"
done

OUTPUT="$(realpath -m "$OUTPUT")"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
BUILT="$WORK/libswe.so"
PINS="$WORK/glibc-pins.h"

for name in "${PINNED_FUNCTIONS[@]}"; do
  echo "__asm__(\".symver $name,$name@GLIBC_2.2.5\");"
done > "$PINS"

step "Compiling ${#TRANSLATION_UNITS[@]} translation units for x86_64, one state for every thread, glibc floor $GLIBC_FLOOR"
echo "    $(gcc --version | head -n 1)"
echo "    $(ldd --version | head -n 1)"
echo "    pinned             ${PINNED_FUNCTIONS[*]}"

# Compiled from inside the source folder, by bare file name, so that no path
# of the build machine can reach the library.
(
  cd "$SRC"
  gcc -shared -fPIC -O2 \
    -DTLSOFF \
    -include "$PINS" \
    -o "$BUILT" \
    "${TRANSLATION_UNITS[@]}" \
    -lm
)

# ---------------------------------------------------------------------------
# Verify the result rather than trusting the compiler, as the macOS script
# does. The floor check is the one that matters most: nothing else in the
# build or the tests sees a floor that moved.
# ---------------------------------------------------------------------------
step "Verifying"

readelf -h "$BUILT" | grep -q 'Class:.*ELF64' || fail "not a 64-bit ELF file"
readelf -h "$BUILT" | grep -q 'Machine:.*X86-64' || fail "not built for x86-64"
echo "    format             ELF64, x86-64"

# No thread-local segment: the library's state is one for the whole process.
# This is the check that -DTLSOFF took; see the top of this file.
TLS_SEGMENTS="$(readelf -lW "$BUILT" | grep -c '^ *TLS ' || true)"
[[ "$TLS_SEGMENTS" == "0" ]] \
  || fail "the library has a thread-local segment: its state would be separate for each thread (-DTLSOFF did not take)"
echo "    thread-local       none: one state for every thread"

ACTUAL_FLOOR="$(glibc_versions "$BUILT" | tail -n 1)"
[[ -n "$ACTUAL_FLOOR" ]] || fail "no GLIBC version found in the library; objdump output changed"
if ! version_at_most "$ACTUAL_FLOOR" "$GLIBC_FLOOR"; then
  echo "error: the library asks for glibc $ACTUAL_FLOOR, above the floor $GLIBC_FLOOR. The functions above it:" >&2
  for v in $(glibc_versions "$BUILT"); do
    version_at_most "$v" "$GLIBC_FLOOR" || objdump -T "$BUILT" | grep -F "(GLIBC_$v)" >&2
  done
  exit 1
fi
echo "    glibc needed       $ACTUAL_FLOOR (floor $GLIBC_FLOOR)"

# The nine units must resolve each other completely; anything still undefined
# has to come from the C library. A stray dependency would not fail the build
# but would fail to load on a machine lacking it.
NEEDED="$(readelf -d "$BUILT" | sed -n 's/.*(NEEDED).*\[\(.*\)\]/\1/p')"
for lib in $NEEDED; do
  [[ " ${ALLOWED_NEEDED[*]} " == *" $lib "* ]] || fail "needs $lib, which is not part of the C library:
$NEEDED"
done
echo "    needs              $(echo $NEEDED)"

# No search path of the build machine may be recorded in the library.
if readelf -d "$BUILT" | grep -Eq '\((RPATH|RUNPATH)\)'; then
  fail "the library records a search path:
$(readelf -d "$BUILT" | grep -E '\((RPATH|RUNPATH)\)')"
fi
echo "    search path        none recorded"

EXPORTED="$(nm -D --defined-only "$BUILT" | wc -l)"
SWE_EXPORTED="$(nm -D --defined-only "$BUILT" | grep -c ' swe_' || true)"
echo "    exported symbols   $EXPORTED total, $SWE_EXPORTED swe_*"
[[ "$SWE_EXPORTED" -ge 106 ]] || fail "only $SWE_EXPORTED swe_* symbols exported, expected at least 106"

# The version is compiled in from sweph.h. If this ever changes, the sources
# changed — which is a different review from a flags change.
VERSION="$(python3 -I -c "
import ctypes, sys
lib = ctypes.CDLL(sys.argv[1])
buf = ctypes.create_string_buffer(256)
lib.swe_version(buf)
print(buf.value.decode())
" "$BUILT" 2>/dev/null || echo "?")"
echo "    swe_version()      $VERSION"
[[ "$VERSION" == "2.10.03" ]] \
  || echo "    WARNING: expected Swiss Ephemeris 2.10.03; sources may have changed"

# The same thing seen from outside: the path is set on one thread, and Chiron,
# which has no built-in model, must come from the files on a second thread,
# with the same value. It needs python3 and the repository's ephemeris files;
# without either it is skipped, and the segment check above still holds.
if command -v python3 >/dev/null && [[ -f "$EPHE/seas_18.se1" ]]; then
  THREADS="$(python3 -I -c "
import ctypes, sys, threading
lib = ctypes.CDLL(sys.argv[1])
lib.swe_set_ephe_path.argtypes = [ctypes.c_char_p]
lib.swe_calc_ut.argtypes = [ctypes.c_double, ctypes.c_int, ctypes.c_int,
                            ctypes.POINTER(ctypes.c_double), ctypes.c_char_p]
def chiron(out):
    xx, serr = (ctypes.c_double * 6)(), ctypes.create_string_buffer(256)
    flag = lib.swe_calc_ut(2451545.0, 15, 2 | 256, xx, serr)   # J2000.0, SEFLG_SWIEPH | SEFLG_SPEED
    out.append((flag >= 0 and bool(flag & 2), xx[0]))
lib.swe_set_ephe_path(sys.argv[2].encode())
first, second = [], []
chiron(first)
t = threading.Thread(target=chiron, args=(second,)); t.start(); t.join()
lib.swe_close()
print('same' if first[0][0] and first == second else 'differs: %r on the first thread, %r on the second' % (first[0], second[0]))
" "$BUILT" "$EPHE" 2>&1 || true)"
  [[ "$THREADS" == "same" ]] \
    || fail "a path set on one thread does not hold on another ($THREADS)"
  echo "    second thread      reads Chiron from the files, as the first does"
else
  echo "    second thread      not checked (python3 or $EPHE/seas_18.se1 missing)"
fi

echo "    size               $(stat -c%s "$BUILT") bytes"
echo "    sha256             $(sha256sum "$BUILT" | cut -d' ' -f1)"

mkdir -p "$(dirname "$OUTPUT")"
install -m 755 "$BUILT" "$OUTPUT"

step "Built $OUTPUT"
echo
echo "The application's floor is the highest among all the native files it ships."
echo "After a package is made, list them before believing the floor:"
echo
echo "  find PUBLISH_DIR -type f | while read -r f; do"
echo "    file -b \"\$f\" | grep -q '^ELF' || continue"
echo "    printf '%s\\t%s\\n' \"\$(objdump -T \"\$f\" 2>/dev/null | grep -o 'GLIBC_[0-9][0-9.]*' | sort -uV | tail -n 1)\" \"\$(basename \"\$f\")\""
echo "  done | sort -V"
echo
echo "Match on ELF content, not on a *.so name: the runtime ships files with no"
echo "extension, 'createdump' among them."
