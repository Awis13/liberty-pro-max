#!/usr/bin/env python3
"""Reject stale generated code before building an app with missing hooks."""

from pathlib import Path
import re


def check_hooks(root):
    manifest = (root / "manifest/gtaiv.manifest").read_text()
    required = set(re.findall(r"^\s*hook\s+([\da-fA-F]{8})\b", manifest, re.MULTILINE))
    required = {address.upper() for address in required}
    called = set()
    for source in (root / "generated").glob("gen_*.cpp"):
        # A declaration alone does not put the hook in the lifted path.
        calls = re.findall(rb"hook_([0-9A-F]{8})\(c\)", source.read_bytes())
        called.update(address.decode("ascii") for address in calls)
    if called != required:
        delta = sorted(called ^ required)
        raise SystemExit("Generated hook mismatch at " + ", ".join(delta[:5]) +
                         ". Run tools/lift.sh and rebuild.")


if __name__ == "__main__":
    check_hooks(Path(__file__).resolve().parents[1])
