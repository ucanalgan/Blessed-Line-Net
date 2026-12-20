#!/usr/bin/env python3
"""Repository consistency checks that need no Windows, .NET or display.

Run from anywhere: python3 tests/ci/check_repository.py
Exit code 1 when a check fails. Untranslated strings are only reported.
"""
import json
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
    folder = ROOT / "src/BlessedLine.Desktop/Languages"

    def unique(pairs):
        for key, count in Counter(key for key, _ in pairs).items():
            if count > 1:
                fail(f"{path.name}: duplicate key {key}.")
        return dict(pairs)

    path = folder / "index.json"
    codes = [language["code"] for language in json.loads(path.read_text(encoding="utf-8"))]
    files = sorted(item.stem for item in folder.glob("*.json") if item.name != "index.json")
    if sorted(codes) != files:
        return fail(f"Languages/index.json lists {sorted(codes)}, but the files are {files}.")
    texts = {}
    for code in codes:
        path = folder / f"{code}.json"
        texts[code] = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique)

    placeholders = re.compile(r"\{\d+\}")
    reference, english = texts["tr"], texts["en"]
    for code, entries in texts.items():
        for key in reference.keys() - entries.keys():
            fail(f"{code}.json: {key} is missing.")
        for key in entries.keys() - reference.keys():
            fail(f"{code}.json: {key} does not exist in tr.json.")
        if entries.keys() == reference.keys() and list(entries) != list(reference):
            fail(f"{code}.json: keys are not in the same order as tr.json.")
        for key, value in entries.items():
            if not isinstance(value, str) or not value.strip():
                fail(f"{code}.json: {key} is empty.")
            elif key in reference and sorted(placeholders.findall(value)) != sorted(placeholders.findall(reference[key])):
                fail(f"{code}.json: {key} placeholders differ from tr.json.")
        if code not in ("tr", "en"):
            same = [key for key, value in entries.items() if value == english.get(key) and len(value) > 6]
            print(f"info  {code}: {len(same)} strings still identical to English")
    print(f"ok    Languages: {len(reference)} keys, {len(codes)} languages")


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
