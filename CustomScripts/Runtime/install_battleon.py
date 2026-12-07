#!/usr/bin/env python3
"""Install the verified BattleOn engine from an extracted official AppImage."""
import argparse
from datetime import datetime
import hashlib
import json
import os
from pathlib import Path
import shutil

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("binary", type=Path, help="Extracted usr/bin/ruffle_desktop")
args = parser.parse_args()
manifest = json.loads(Path(__file__).with_name("battleon-release.json").read_text())
with args.binary.open("rb") as source:
    digest = hashlib.file_digest(source, "sha256").hexdigest()
if digest != manifest["binary_sha256"]:
    raise SystemExit("Engine checksum differs from the recorded official package.")

repo = Path(__file__).resolve().parents[2]
targets = {
    "tools": repo / ".tools/ruffle/ruffle_desktop",
    "runtime": repo / "Skua.Linux/bin/Debug/net10.0/ruffle_desktop",
}
backup = Path.home() / ".local/share/Skua/ruffle/backups" / datetime.now().strftime("%Y%m%d-%H%M%S")
backup.mkdir(parents=True, exist_ok=False)
for label, target in targets.items():
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists():
        shutil.copy2(target, backup / f"{label}-ruffle_desktop")
    temporary = target.with_name(target.name + ".new")
    shutil.copy2(args.binary, temporary)
    temporary.chmod(0o755)
    os.replace(temporary, target)
shutil.copy2(Path(__file__).with_name("battleon-release.json"), backup / "installed-release.json")
print(f"Installed BattleOn {manifest['package_version']}. Backup: {backup}")
print("Running clients keep their previous engine until restarted.")
