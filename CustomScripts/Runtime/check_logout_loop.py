#!/usr/bin/env python3
"""Return 1 when a live client log shows a persistent logout-only loop."""
from pathlib import Path
import sys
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


if __name__ == "__main__":
    failures = [Path(p).name for p in sys.argv[1:] if stuck(Path(p))]
    if failures:
        print("Logout loop: " + ", ".join(failures))
    raise SystemExit(1 if failures else 0)
