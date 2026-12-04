#!/usr/bin/env python3
"""Continue Bengt's current dailies run with All Stories and two Butler V4 clients."""
import json
import os
from pathlib import Path
import signal
import subprocess
import time

REPO = Path("/home/max/Skua-Linux")
CONFIG = Path.home() / ".config/Skua"
LOGS = CONFIG / "logs"
LEADER = "bengt of worlds"
HELPERS = ("MrPresident BR", "Little_mett")
BIN = REPO / "Skua.Linux/bin/Debug/net10.0/Skua"


def find_account(name):
    for process in Path("/proc").glob("[0-9]*"):
        try:
            if (process / "comm").read_text().strip() != "Skua":
                continue
            args = (process / "cmdline").read_bytes().split(b"\0")
            if args[args.index(b"-u") + 1].decode().lower() == name.lower():
                return int(process.name), args
        except (OSError, ValueError, IndexError):
            continue
    return None


def stop_account(name):
    found = find_account(name)
    if not found:
        return
    pid, _ = found
    children = []
    for process in Path("/proc").glob("[0-9]*"):
        try:
            stat = (process / "stat").read_text().rsplit(")", 1)[1].split()
            if int(stat[1]) == pid:
                children.append(int(process.name))
        except (OSError, ValueError, IndexError):
            continue
    for target in children + [pid]:
        try:
            os.kill(target, signal.SIGTERM)
        except ProcessLookupError:
            pass
    time.sleep(5)
    for target in children + [pid]:
        try:
            os.kill(target, 0)
            os.kill(target, signal.SIGKILL)
        except ProcessLookupError:
            pass


def launch(account, script, slug):
    settings = json.loads((CONFIG / "Skua.settings.json").read_text())
    profiles = settings["manager"]["ManagedAccounts"]
    profile = profiles.get(account) or profiles.get(account.lower())
    if not profile and account == LEADER:
        profile = profiles["MrPresident BR"]
    if not profile or not profile.get("Password"):
        raise RuntimeError(f"Missing saved credentials for {account}")
    with (LOGS / f"stories_{slug}.log").open("a") as output:
        child = subprocess.Popen(
            [str(BIN), "-u", account, "-p", profile["Password"],
             "-s", "Twilly", "--run-script", str(script)],
            stdout=output, stderr=subprocess.STDOUT,
        )
    print(f"Started {account}, PID {child.pid}", flush=True)
    return child


found = find_account(LEADER)
if not found or b"--run-script" not in found[1] or not any(b"0AllDailies.cs" in a for a in found[1]):
    raise RuntimeError("Bengt is not running the expected dailies script")
watched_pid = found[0]
log = LOGS / "dailies_bengt.log"
# Read only the latest run, so an older successful run cannot trigger the switch.
content = log.read_bytes()
run_start = content.rfind(b"Bot Started [")
if run_start < 0:
    raise RuntimeError("No dailies start marker found")
print(f"Waiting for current dailies run, PID {watched_pid}", flush=True)
position = run_start
buffer = b""
while True:
    current = find_account(LEADER)
    if not current or current[0] != watched_pid:
        raise RuntimeError("Dailies process changed before completion")
    with log.open("rb") as handle:
        handle.seek(position)
        buffer += handle.read()
        position = handle.tell()
    if b'"All" Dailies finished!' in buffer or b"Recommended Dailies finished!" in buffer:
        break
    buffer = buffer[-8192:]
    time.sleep(10)

print("Dailies completion confirmed. Starting All Stories group.", flush=True)
time.sleep(15)
for name in (LEADER, *HELPERS):
    stop_account(name)
options = CONFIG / "options/Butler1.cfg"
lines = options.read_text().splitlines()
lines = [
    "Options:Leader1Name=" + LEADER if line.startswith("Options:Leader1Name=")
    else "Options:Leader1Butlers=" + ",".join(HELPERS) if line.startswith("Options:Leader1Butlers=")
    else line
    for line in lines
]
options.write_text("\n".join(lines) + "\n")
children = []
try:
    children.append(launch(LEADER, REPO / "CustomScripts/Story/BengtAllStories.cs", "bengt"))
    time.sleep(30)
    for name, slug in zip(HELPERS, ("mrpresident", "little_mett")):
        children.append(launch(name, REPO / "CustomScripts/ButlerV4/Butlerv4.cs", slug))
        time.sleep(10)
    print("All Stories and both Butler V4 clients launched.", flush=True)
    for child in children:
        child.wait()
finally:
    for child in children:
        if child.poll() is None:
            child.terminate()
