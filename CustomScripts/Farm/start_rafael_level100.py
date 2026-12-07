#!/usr/bin/env python3
"""Launch Rafael's level farm using credentials saved locally by Skua."""
import json
import os
from pathlib import Path

settings = Path.home() / ".config/Skua/Skua.settings.json"
accounts = json.loads(settings.read_text())["manager"]["ManagedAccounts"]
account = "rafaelxbr999"
password = accounts[account]["Password"]
executable = os.environ.get("SKUA_RUNTIME_BIN", "/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua")
script = "/home/max/Skua-Linux/CustomScripts/Farm/RafaelLevel100.cs"
log = Path.home() / ".config/Skua/logs/rafael_level100.log"
with log.open("a") as output:
    os.dup2(output.fileno(), 1)
    os.dup2(output.fileno(), 2)
os.execv(executable, [executable, "-u", account, "-p", password,
                       "-s", os.environ.get("SKUA_SERVER", "Twig"), "--run-script", script])
