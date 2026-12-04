#!/usr/bin/env python3
"""Run Bengt's custom All Stories using locally saved credentials."""
import json
import os
from pathlib import Path

config = Path.home() / ".config/Skua"
accounts = json.loads((config / "Skua.settings.json").read_text())["manager"]["ManagedAccounts"]
account = "bengt of worlds"
profile = accounts.get(account) or accounts.get("Bengt of Worlds") or accounts["MrPresident BR"]
executable = "/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua"
script = Path("/home/max/Skua-Linux/CustomScripts/Story/BengtAllStories.cs")
with (config / "logs/stories_bengt.log").open("a") as log:
    os.dup2(log.fileno(), 1)
    os.dup2(log.fileno(), 2)
os.execv(executable, [executable, "-u", account, "-p", profile["Password"],
                       "-s", "Twilly", "--run-script", str(script)])
