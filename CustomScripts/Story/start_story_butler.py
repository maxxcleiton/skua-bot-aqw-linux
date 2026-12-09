#!/usr/bin/env python3
"""Launch a story helper using locally saved credentials."""
import json
import os
from pathlib import Path
import sys

account = sys.argv[1]
if account not in ("MrPresident BR", "Little_mett"):
    raise SystemExit("Unsupported story helper")
config = Path.home() / ".config/Skua"
accounts = json.loads((config / "Skua.settings.json").read_text())["manager"]["ManagedAccounts"]
slug = "mrpresident" if account == "MrPresident BR" else "little_mett"
with (config / f"logs/stories_{slug}.log").open("a") as log:
    os.dup2(log.fileno(), 1)
    os.dup2(log.fileno(), 2)
executable = "/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua"
script = "/home/max/Skua-Linux/CustomScripts/ButlerV4/Butlerv4.cs"
os.execv(executable, [executable, "-u", account, "-p", accounts[account]["Password"],
                       "-s", os.environ.get("SKUA_SERVER", "Twilly"), "--run-script", script])
