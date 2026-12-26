#!/usr/bin/env python3
"""Fail when tracked or unignored text files have trailing whitespace or no final newline."""

from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def listed_files() -> list[Path]:
    result = subprocess.run(
        ["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard"],
        cwd=ROOT,
        check=True,
        capture_output=True,
    )
    paths = []
    for raw in result.stdout.split(b"\0"):
        if not raw:
            continue
        paths.append(ROOT / raw.decode("utf-8"))
    return paths


def is_text(data: bytes) -> bool:
    return b"\0" not in data


def main() -> int:
    trailing: list[str] = []
    missing_newline: list[str] = []

    for path in listed_files():
        if not path.is_file():
            continue
        data = path.read_bytes()
        if not is_text(data):
            continue
        try:
            text = data.decode("utf-8")
        except UnicodeDecodeError:
            continue

        rel = path.relative_to(ROOT).as_posix()
        if data and not data.endswith(b"\n"):
            missing_newline.append(rel)

        for number, line in enumerate(text.splitlines(), 1):
            if line.endswith(" ") or line.endswith("\t"):
                trailing.append(f"{rel}:{number}")

    if trailing:
        print("Trailing whitespace:")
        print("\n".join(trailing))
    if missing_newline:
        print("Missing final newline:")
        print("\n".join(missing_newline))

    if trailing or missing_newline:
        return 1

    print("Whitespace check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
