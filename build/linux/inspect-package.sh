#!/bin/bash
#
# inspect-package.sh — describe a built AstroCast Debian package and check it,
# without installing it.
#
# USAGE
#   build/linux/inspect-package.sh PACKAGE.deb WORK_DIR
#
#   PACKAGE.deb  the package build/linux/make-package.sh built
#   WORK_DIR     a folder that does not exist yet; the package's files are
#                unpacked into it to be read, and nothing is installed
#
# It only reads the package. It prints the control fields, the layout, the
# program folder's files by kind, each native file with the newest C library
# version it asks for, and the system libraries the native files name. Each
# of its nine checks prints a line that begins "ok:" or "FAIL:".
#
# One check asks the loader of the machine it runs on which libraries it
# cannot find, so it speaks for that machine: on another system, a library
# the package depends on may be missing until the package is installed.
#
# Exit codes: 0 every check passed; 1 a check failed; 2 the inspection could
# not be made (the reason is on a line that begins "STOP:").
#
set -u

stop() { echo "STOP: $*"; exit 2; }
[ "$#" -eq 2 ] || stop "usage: build/linux/inspect-package.sh PACKAGE.deb WORK_DIR"
DEB=$1; WORK=$2
[ -f "$DEB" ] || stop "no package at $DEB"
[ -e "$WORK" ] && stop "$WORK exists already"
for tool in dpkg-deb objdump ldd desktop-file-validate awk sort; do
    command -v "$tool" >/dev/null || stop "$tool is not installed"
done
mkdir -p "$WORK" || stop "cannot make $WORK"
dpkg-deb -x "$DEB" "$WORK/files" || stop "the package could not be unpacked"
dpkg-deb --contents "$DEB" > "$WORK/contents.txt" || stop "the package's contents could not be listed"
APP="$WORK/files/usr/lib/astrocast"
FAILED=0
check() { if [ "$1" = "0" ]; then echo "ok: $2"; else echo "FAIL: $2"; FAILED=1; fi; }

echo "== The control fields"
dpkg-deb -f "$DEB"
echo
echo "== The package: $(stat -c %s "$DEB") bytes, $(grep -c -v '/$' "$WORK/contents.txt") files"

echo
echo "== Everything outside the program's own folder"
awk '{print $1, $2, $3, $6}' "$WORK/contents.txt" | grep -v ' ./usr/lib/astrocast/.'
OUTSIDE=$(awk '$1 !~ /^d/ {print $6}' "$WORK/contents.txt" | grep -v '^./usr/lib/astrocast/' \
    | grep -v -E '^\./usr/(bin/astrocast|share/applications/astrocast\.desktop|share/doc/astrocast/copyright|share/icons/hicolor/[0-9]+x[0-9]+/apps/astrocast\.png)$' | wc -l)
check "$OUTSIDE" "outside the program's folder the package holds only the starter, the menu entry, the icons and the copyright file"
NOTROOT=$(awk '$2 != "root/root"' "$WORK/contents.txt" | wc -l)
check "$NOTROOT" "every entry belongs to root"
WRITABLE=$(awk '$1 ~ /^.....w/ || $1 ~ /^........w/' "$WORK/contents.txt" | wc -l)
check "$WRITABLE" "no entry is writable by group or others"

echo
echo "== The program's folder, by kind of file"
awk '$1 !~ /^d/ && $6 ~ /^\.\/usr\/lib\/astrocast\// {n=$6; sub(/.*\//,"",n); e="(no extension)"; if (n ~ /\./) {e=n; sub(/.*\./,".",e)}; c[e]++; s[e]+=$3}
     END {for (e in c) printf "%5d files %8.1f MB  %s\n", c[e], s[e]/1048576, e}' "$WORK/contents.txt" | sort -k3,3nr
echo "subfolders: $(awk '$1 ~ /^d/ && $6 ~ /^\.\/usr\/lib\/astrocast\/./ {print $6}' "$WORK/contents.txt" | sed 's#^./usr/lib/astrocast/##' | tr '\n' ' ')"
UNWANTED=$(awk '{print $6}' "$WORK/contents.txt" | grep -c -i -E 'carto-key|no-carto-key|\.db$|/logs/|\.log$')
check "$UNWANTED" "the package holds no key file, no database and no log"

echo
echo "== The native files, and the newest C library version each asks for"
FLOOR=""
: > "$WORK/needed.txt"
while IFS= read -r f; do
    [ "$(head -c 4 "$f" | od -An -tx1 | tr -d ' \n')" = "7f454c46" ] || continue
    asked=$(objdump -T "$f" 2>/dev/null | grep -o 'GLIBC_[0-9][0-9.]*' | sed 's/^GLIBC_//' | sort -V | tail -n 1)
    printf '%-52s %7s KB  glibc %s\n' "${f#"$APP"/}" "$(( $(stat -c %s "$f") / 1024 ))" "${asked:--}"
    [ -n "$asked" ] && FLOOR=$(printf '%s\n%s\n' "$FLOOR" "$asked" | sort -V | tail -n 1)
    objdump -p "$f" 2>/dev/null | awk '$1 == "NEEDED" {print $2}' >> "$WORK/needed.txt"
    ldd "$f" 2>/dev/null | awk -v f="${f#"$APP"/}" '/not found/ {print f ": " $1}' >> "$WORK/unresolved.txt"
done < <(find "$APP" -type f | LC_ALL=C sort)
DECLARED=$(dpkg-deb -f "$DEB" Depends | sed -n 's/.*libc6 (>= \([0-9][0-9.]*\)).*/\1/p')
echo "newest version asked for: $FLOOR; the package's Depends line says libc6 (>= $DECLARED)"
[ "$FLOOR" = "$DECLARED" ]; check "$?" "the Depends line names the C library floor that was measured"

echo
echo "== System libraries the native files name, that the package does not carry"
sort -u "$WORK/needed.txt" | while IFS= read -r so; do [ -e "$APP/$so" ] || echo "$so"; done
echo
echo "== Names the loader cannot resolve on this machine"
touch "$WORK/unresolved.txt"
sort -u "$WORK/unresolved.txt"
OTHER=$(sort -u "$WORK/unresolved.txt" | grep -c -v 'liblttng-ust')
check "$OTHER" "nothing is unresolved but the optional tracing library, liblttng-ust"

echo
echo "== The menu entry"
cat "$WORK/files/usr/share/applications/astrocast.desktop"
VALID=$(desktop-file-validate "$WORK/files/usr/share/applications/astrocast.desktop" 2>&1)
[ -z "$VALID" ]; check "$?" "desktop-file-validate has nothing to say about it"
[ -n "$VALID" ] && echo "$VALID"
grep -q '^StartupWMClass=AstroCast\.Avalonia$' "$WORK/files/usr/share/applications/astrocast.desktop"
check "$?" "the menu entry names the window's class, AstroCast.Avalonia"

echo
echo "== The starter"
cat "$WORK/files/usr/bin/astrocast"
[ -x "$WORK/files/usr/bin/astrocast" ] && [ -x "$APP/AstroCast.Avalonia" ]
check "$?" "the starter and the program are executable"

echo
if [ "$FAILED" = "0" ]; then echo "result: every check passed"; else echo "result: a check FAILED"; fi
exit "$FAILED"
