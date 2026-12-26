#!/usr/bin/env python3
"""Fail when tracked or unignored text files have trailing whitespace or a final newline."""

from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Prettier and npm end these files with one newline, so one is allowed.
SPA_DIR = "src/Web/WebApp.Spa/"
SPA_FORMATTED_SUFFIXES = (".css", ".html", ".js", ".json", ".ts", ".tsx")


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


def has_extra_final_newline(data: bytes, rel: str) -> bool:
    if rel.startswith(SPA_DIR) and rel.endswith(SPA_FORMATTED_SUFFIXES):
        data = data.removesuffix(b"\n").removesuffix(b"\r")
    return data.endswith((b"\n", b"\r"))


def main() -> int:
    trailing: list[str] = []
    final_newline: list[str] = []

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
        if has_extra_final_newline(data, rel):
            final_newline.append(rel)

        for number, line in enumerate(text.splitlines(), 1):
            if line.endswith(" ") or line.endswith("\t"):
                trailing.append(f"{rel}:{number}")

    if trailing:
        print("Trailing whitespace:")
        print("\n".join(trailing))
    if final_newline:
        print("Newline at end of file:")
        print("\n".join(final_newline))

    if trailing or final_newline:
        return 1

    print("Whitespace check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())