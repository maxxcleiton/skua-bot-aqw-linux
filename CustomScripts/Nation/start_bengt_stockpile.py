#!/usr/bin/env python3
"""Run Bengt's Nation stockpile using locally saved credentials."""
import json
import os
from pathlib import Path

os.environ.setdefault("DOTNET_ROOT", str(Path.home() / ".dotnet"))
config = Path.home() / ".config/Skua"
accounts = json.loads((config / "Skua.settings.json").read_text())["manager"]["ManagedAccounts"]
account = "bengt of worlds"
profile = accounts.get(account) or accounts.get("Bengt of Worlds") or accounts["MrPresident BR"]
executable = "/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua"
script = Path(__file__).with_name("BengtNulgathStockpile.cs")
for proc in Path("/proc").iterdir():
    if not proc.name.isdigit():
        continue
    try:
        args = (proc / "cmdline").read_bytes().split(b"\0")
        if args and Path(os.fsdecode(args[0])).name == "Skua" and b"-u" in args:
            name = os.fsdecode(args[args.index(b"-u") + 1])
            if name.casefold() == account.casefold():
                raise SystemExit("Bengt already has an active client; leaving it untouched.")
    except (OSError, IndexError):
        pass
with (config / "logs/nulgath_bengt.log").open("a") as log:
    os.dup2(log.fileno(), 1)
    os.dup2(log.fileno(), 2)
os.execv(executable, [executable, "-u", account, "-p", profile["Password"],
                       "-s", "Twig", "--run-script", str(script), "--auto-close"])
