#!/usr/bin/env python3
"""Detect logout loops and stale Army members blocking their peers."""
import argparse
from pathlib import Path
import time


def stuck(path: Path) -> bool:
    try:
        if time.time() - path.stat().st_mtime > 60:
            return False
        with path.open("rb") as log:
            log.seek(0, 2)
            log.seek(max(0, log.tell() - 16384))
            tail = log.read()
        return tail.count(b"[Game] logout called") >= 10 and b"[ RECEIVED ]:" not in tail
    except OSError:
        return False


def stalled_members(path: Path) -> list[str]:
    try:
        entries = {}
        for line in path.read_text().splitlines():
            name, stage, timestamp = line.rsplit(":", 2)
            entries[name] = (int(stage), int(timestamp))
        if len(entries) < 4:
            return []  # Startup registration is still incomplete.
        now = time.time()
        return [
            name for name, (stage, timestamp) in entries.items()
            if now - timestamp > 1800
            and sum(other_stage != stage and now - other_time < 180
                    for other_name, (other_stage, other_time) in entries.items()
                    if other_name != name) >= 2
        ]
    except (OSError, ValueError):
        return []


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage-sync", type=Path)
    parser.add_argument("logs", nargs="*", type=Path)
    args = parser.parse_args()
    failures = [p.name for p in args.logs if stuck(p)]
    if args.stage_sync:
        failures.extend("stalled stage: " + name for name in stalled_members(args.stage_sync))
    if failures:
        print("Farm recovery needed: " + ", ".join(failures))
    raise SystemExit(1 if failures else 0)
