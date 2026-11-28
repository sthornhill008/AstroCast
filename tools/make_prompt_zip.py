#!/usr/bin/env python3
"""Build AstroCast_Prompt_Library_<date>.zip: the prompt library on its own, for a release.

Usage::

    python3 -I make_prompt_zip.py REPO_ROOT GUIDE_PDF READ_ME_FIRST OUT_ZIP [--pin FILE]

The zip holds one top folder, ``AstroCast_Prompt_Library_<date>/``, with:

* ``READ_ME_FIRST.txt`` (the file given, its first line carrying the library's release date),
* ``AstroCast_Prompt_Library_Guide.pdf`` (the file given),
* ``docs/PROMPT_LIBRARY_GUIDE.md`` and every tracked file of ``prompts/``, read from the
  commit at ``HEAD`` of REPO_ROOT with ``git archive`` (so the work tree's state cannot leak in).

``<date>`` is the library's release date, read from the ``**Release date:**`` line of
``prompts/MANIFEST.md`` in that commit.  OUT_ZIP's name must end with it
(``AstroCast_Prompt_Library_2026-11-28.zip``), every entry is stamped with it, and the first line
of READ_ME_FIRST is written with it: the line must read ``... (library release of {date})`` or
``... (library release of YYYY-MM-DD)``, and the script puts the manifest's date there.  The rest
of READ_ME_FIRST is taken as given, with its line endings made LF, so the zip is the same on
Windows and macOS.

Entries are sorted and carry that one timestamp, so the same inputs give the same zip.  ``--pin``
names a ``sha256  path`` list that every entry except the PDF must equal.  The zip is read back
and compared before the script prints its entry count and SHA-256.
"""

from __future__ import annotations

import argparse
import hashlib
import io
import os
import re
import subprocess
import sys
import tarfile
import zipfile

PDF_NAME = "AstroCast_Prompt_Library_Guide.pdf"
MANIFEST = "prompts/MANIFEST.md"
RELEASE_DATE = re.compile(r"^\*\*Release date:\*\*\s*(\d{4})-(\d{2})-(\d{2})\s*$", re.MULTILINE)
READ_ME_DATE = re.compile(r"\(library release of (?:\{date\}|\d{4}-\d{2}-\d{2})\)")


def stop(message: str) -> None:
    """Print a STOP line and exit non-zero."""
    print("STOP: " + message)
    sys.exit(1)


def release_date(manifest: bytes) -> str:
    """Return the manifest's release date, ``YYYY-MM-DD``; stop when it has none or more than one."""
    found = RELEASE_DATE.findall(manifest.decode("utf-8").replace("\r\n", "\n"))
    if len(found) != 1:
        stop(f"{MANIFEST} holds {len(found)} '**Release date:**' lines, expected 1")
    return "-".join(found[0])


def read_me_first(raw: bytes, date: str) -> bytes:
    """Return READ_ME_FIRST with LF line endings and the release date written into its first line."""
    text = raw.decode("utf-8").replace("\r\n", "\n")
    first, separator, rest = text.partition("\n")
    if len(READ_ME_DATE.findall(first)) != 1:
        stop("the first line of READ_ME_FIRST does not read '... (library release of {date})'")
    first = READ_ME_DATE.sub("(library release of " + date + ")", first)
    return (first + separator + rest).encode("utf-8")


def main() -> None:
    """Collect, check against the pin, write, read back."""
    parser = argparse.ArgumentParser()
    parser.add_argument("repo")
    parser.add_argument("pdf")
    parser.add_argument("readme")
    parser.add_argument("out")
    parser.add_argument("--pin")
    args = parser.parse_args()
    if os.path.exists(args.out):
        stop("the output exists: " + args.out)
    top = os.path.splitext(os.path.basename(args.out))[0]
    tar_bytes = subprocess.run(
        ["git", "-C", args.repo, "archive", "--format=tar", "HEAD",
         "prompts", "docs/PROMPT_LIBRARY_GUIDE.md"],
        check=True, capture_output=True).stdout
    entries: dict[str, bytes] = {}
    with tarfile.open(fileobj=io.BytesIO(tar_bytes)) as tar:
        for member in tar.getmembers():
            if member.isfile():
                entries[member.name] = tar.extractfile(member).read()
    if MANIFEST not in entries:
        stop("the commit holds no " + MANIFEST)
    date = release_date(entries[MANIFEST])
    if not top.endswith(date):
        stop(f"the output's name does not end with the manifest's release date, {date}: {top}")
    stamp = (int(date[0:4]), int(date[5:7]), int(date[8:10]), 0, 0, 0)
    with open(args.readme, "rb") as handle:
        entries["READ_ME_FIRST.txt"] = read_me_first(handle.read(), date)
    listing = "".join(f"{hashlib.sha256(entries[n]).hexdigest()}  {n}\n" for n in sorted(entries))
    if args.pin:
        with open(args.pin, encoding="utf-8") as handle:
            if handle.read().replace("\r\n", "\n") != listing:
                stop("the entries differ from the pinned list " + args.pin)
    with open(args.pdf, "rb") as handle:
        entries[PDF_NAME] = handle.read()
    if not entries[PDF_NAME].startswith(b"%PDF-"):
        stop("the guide PDF is not a PDF")
    with zipfile.ZipFile(args.out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for name in sorted(entries):
            info = zipfile.ZipInfo(top + "/" + name, date_time=stamp)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            archive.writestr(info, entries[name])
    with zipfile.ZipFile(args.out) as archive:
        if archive.testzip() is not None or len(archive.namelist()) != len(entries):
            stop("the zip does not read back")
        for name, data in entries.items():
            if archive.read(top + "/" + name) != data:
                stop("an entry differs on read-back: " + name)
    with open(args.out, "rb") as handle:
        blob = handle.read()
    prompts = sum(1 for n in entries if n.startswith("prompts/"))
    print(f"{os.path.basename(args.out)}: {len(entries)} entries ({prompts} in prompts/), "
          f"{len(blob)} bytes, release date {date}")
    print("SHA-256 " + hashlib.sha256(blob).hexdigest())
    print(listing, end="")


if __name__ == "__main__":
    main()
