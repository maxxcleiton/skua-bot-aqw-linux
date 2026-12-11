#!/usr/bin/env python3
"""Launch Rafael's level farm using credentials saved locally by Skua."""
import json
import os
import sys
from pathlib import Path

settings = Path.home() / ".config/Skua/Skua.settings.json"
accounts = json.loads(settings.read_text())["manager"]["ManagedAccounts"]
account = sys.argv[1] if len(sys.argv) > 1 else "rafaelxbr999"
if account not in ("rafaelxbr999", "rafaelx99"):
    raise SystemExit("Unsupported level-farm account")
for process in Path("/proc").glob("[0-9]*"):
    try:
        if (process / "comm").read_text().strip() != "Skua":
            continue
        args = (process / "cmdline").read_bytes().split(b"\0")
        if b"-u" in args and args[args.index(b"-u") + 1].decode().casefold() == account.casefold():
            raise SystemExit(f"Account already running: {account}")
    except (OSError, ValueError, IndexError):
        continue
password = accounts[account]["Password"]
executable = os.environ.get("SKUA_RUNTIME_BIN", "/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua")
script = "/home/max/Skua-Linux/CustomScripts/Farm/RafaelLevel100.cs"
log = Path.home() / ".config/Skua/logs" / ("rafael_level100.log" if account == "rafaelxbr999" else "rafaelx99_level100.log")
with log.open("a") as output:
    os.dup2(output.fileno(), 1)
    os.dup2(output.fileno(), 2)
os.execv(executable, [executable, "-u", account, "-p", password,
                       "-s", os.environ.get("SKUA_SERVER", "Twig"), "--run-script", script])
