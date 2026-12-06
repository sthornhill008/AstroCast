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

The entries read from the commit are its stored bytes.  The ``git archive`` call carries
``-c core.autocrlf=input``, because git otherwise writes a checkout's line endings into the
archive (CRLF on Windows, where ``core.autocrlf`` is ``true``).  Every file read is then checked
against the commit: the same paths as ``git ls-tree`` lists there, and each file's bytes giving
its blob's own id.  A difference stops the run before anything is written.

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


def check_against_commit(repo: str, commit: str, entries: dict[str, bytes]) -> None:
    """Stop unless the files read from the archive are the commit's blobs: same paths, same bytes.

    Lists the blobs of ``commit`` under ``prompts`` and ``docs/PROMPT_LIBRARY_GUIDE.md`` with
    ``git ls-tree`` and gives each of ``entries`` git's own object id: the SHA-1 of
    ``blob <length>``, a NUL and the bytes, or the SHA-256 of the same when the commit's ids are
    64 hexadecimal digits.  A path in one and not in the other, or bytes whose id is not the
    blob's, stops the run and names the first such path.
    """
    listed = subprocess.run(
        ["git", "-C", repo, "ls-tree", "-r", "-z", commit, "--",
         "prompts", "docs/PROMPT_LIBRARY_GUIDE.md"],
        check=True, capture_output=True).stdout
    blobs: dict[str, str] = {}
    for record in listed.split(b"\0"):
        if record:
            meta, path = record.split(b"\t", 1)
            kind, object_id = meta.split()[1:3]
            if kind == b"blob":
                blobs[path.decode("utf-8")] = object_id.decode("ascii")
    for name in sorted(set(blobs) | set(entries)):
        if name not in entries:
            stop("the archive lacks a file of the commit: " + name)
        if name not in blobs:
            stop("the archive holds a file the commit does not list: " + name)
        data = entries[name]
        digest = hashlib.sha256 if len(blobs[name]) == 64 else hashlib.sha1
        if digest(b"blob %d\0" % len(data) + data).hexdigest() != blobs[name]:
            stop("an entry is not the commit's stored bytes (its blob id differs): " + name)


def main() -> None:
    """Collect, check against the commit and the pin, write, read back."""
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
    commit = subprocess.run(
        ["git", "-C", args.repo, "rev-parse", "HEAD"],
        check=True, capture_output=True, text=True).stdout.strip()
    tar_bytes = subprocess.run(
        ["git", "-c", "core.autocrlf=input", "-C", args.repo, "archive", "--format=tar", commit,
         "prompts", "docs/PROMPT_LIBRARY_GUIDE.md"],
        check=True, capture_output=True).stdout
    entries: dict[str, bytes] = {}
    with tarfile.open(fileobj=io.BytesIO(tar_bytes)) as tar:
        for member in tar.getmembers():
            if member.isfile():
                entries[member.name] = tar.extractfile(member).read()
    check_against_commit(args.repo, commit, entries)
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
