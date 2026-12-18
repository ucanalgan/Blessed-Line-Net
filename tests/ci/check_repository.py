#!/usr/bin/env python3
"""Repository consistency checks that need no Windows, .NET or display.

Run from anywhere: python3 tests/ci/check_repository.py
Exit code 1 when a check fails. Untranslated strings are only reported.
"""
import csv
import re
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
errors = []


def fail(message):
    errors.append(message)
    print(f"FAIL  {message}")


def text(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")


def check_versions():
    project = re.search(r"<Version>([^<]+)</Version>", text("src/BlessedLine.Desktop/BlessedLine.Desktop.csproj"))
    installer = text("installer/BlessedLine.iss")
    app = re.search(r'#define AppVersion "([^"]+)"', installer)
    output = re.search(r"OutputBaseFilename=BlessedLine-([\d.]+)-win-x64", installer)
    if not (project and app and output):
        return fail("Could not read the Desktop project or installer version.")
    if not (project[1] == app[1] == output[1]):
        fail(f"Version mismatch: csproj {project[1]}, installer AppVersion {app[1]}, installer output {output[1]}.")
    print(f"ok    Desktop version {project[1]}")

    # Public download links may lag behind the source version until a release is published,
    # but they must agree with each other.
    seen = {}
    pattern = re.compile(r"releases/download/v(\d+\.\d+\.\d+)-preview/BlessedLine-(\d+\.\d+\.\d+)-(win-x64|win-x86)\.7z")
    for name in ("README.md", "docs/README.en.md", "site/index.html"):
        for tag, file_version, arch in pattern.findall(text(name)):
            if tag != file_version:
                fail(f"{name}: tag v{tag} does not match file version {file_version} ({arch}).")
            seen.setdefault(name, set()).add(tag)
    versions = {tag for tags in seen.values() for tag in tags}
    if len(versions) > 1:
        fail(f"Windows download links disagree between files: {dict(seen)}")
    elif versions:
        print(f"ok    Windows download links all point to v{next(iter(versions))}-preview")


def check_languages():
    path = "src/BlessedLine.Desktop/Languages.tsv"
    with (ROOT / path).open(encoding="utf-8", newline="") as file:
        rows = list(csv.reader(file, delimiter="\t"))
    header, body = rows[0], rows[1:]
    if header[:3] != ["key", "tr", "en"] or len(header) != 12:
        return fail(f"{path}: unexpected header {header}.")
    for key, count in Counter(row[0] for row in body).items():
        if count > 1:
            fail(f"{path}: duplicate key {key}.")
    placeholders = re.compile(r"\{\d+\}")
    for row in body:
        if len(row) != len(header):
            fail(f"{path}: {row[0]} has {len(row)} columns, expected {len(header)}.")
            continue
        for language, value in zip(header[1:], row[1:]):
            if not value.strip():
                fail(f"{path}: {row[0]} is empty for {language}.")
        reference = sorted(placeholders.findall(row[1]))
        for language, value in zip(header[2:], row[2:]):
            if sorted(placeholders.findall(value)) != reference:
                fail(f"{path}: {row[0]} placeholders differ in {language}.")
    english = header.index("en")
    for index, language in enumerate(header):
        if language in ("key", "tr", "en"):
            continue
        same = sum(1 for row in body if len(row) == len(header) and row[index] == row[english] and len(row[english]) > 6)
        print(f"info  {language}: {same} strings still identical to English")
    print(f"ok    Languages.tsv: {len(body)} keys, 11 languages")


def check_workflow_references():
    pattern = re.compile(r"(?:\./)?(tests/[A-Za-z0-9_./-]+\.(?:ps1|py)|installer/[A-Za-z0-9_./-]+\.(?:ps1|iss))")
    for workflow in sorted((ROOT / ".github/workflows").glob("*.yml")):
        for reference in sorted(set(pattern.findall(workflow.read_text(encoding="utf-8")))):
            if not (ROOT / reference).exists():
                fail(f"{workflow.name} refers to missing file {reference}.")
    print("ok    files referenced by workflows exist")


def check_solution():
    solution = text("BlessedLine.slnx")
    for project in sorted(ROOT.glob("**/*.csproj")):
        relative = project.relative_to(ROOT).as_posix()
        if "/bin/" in relative or "/obj/" in relative:
            continue
        if relative not in solution:
            fail(f"{relative} is not in BlessedLine.slnx.")
    print("ok    every project is in the solution")


if __name__ == "__main__":
    for check in (check_versions, check_languages, check_workflow_references, check_solution):
        check()
    sys.exit(1 if errors else 0)
