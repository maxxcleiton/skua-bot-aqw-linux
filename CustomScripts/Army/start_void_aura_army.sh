#!/usr/bin/env bash
set -euo pipefail

export DISPLAY="${DISPLAY:-:0.0}"
export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/run/user/1000}"
export DOTNET_ROOT="${DOTNET_ROOT:-/home/max/.dotnet}"
export PATH="/home/max/.dotnet:/home/max/.local/bin:$PATH"

SKUA_BIN="/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua"
ARMY_SCRIPT="/home/max/Skua-Linux/CustomScripts/Army/ArmyFarmVoidAuras.cs"
ARMY_SERVER="${SKUA_ARMY_SERVER:-Twig}"
SETTINGS="/home/max/.config/Skua/Skua.settings.json"
LOG_DIR="/home/max/.config/Skua/logs"
SYNC_DIR="/home/max/.config/Skua/Options"
mkdir -p "$LOG_DIR" "$SYNC_DIR"

if [[ ! -x "$SKUA_BIN" || ! -f "$ARMY_SCRIPT" ]]; then
    echo "Skua executable or Army Void Aura script is missing." >&2
    exit 1
fi

# Other farms may run alongside this Army. Only these four accounts must
# be absent before resetting their shared coordination files.
python3 - <<'PYTHON'
from pathlib import Path

army = {"anonymous3301", "the borges warrion", "leesdragon prime", "bella of worlds"}
for process in Path("/proc").glob("[0-9]*"):
    try:
        if (process / "comm").read_text().strip() != "Skua":
            continue
        args = (process / "cmdline").read_bytes().split(b"\0")
        account = args[args.index(b"-u") + 1].decode()
    except (OSError, ValueError, IndexError):
        continue
    if account.lower() in army:
        raise SystemExit(f"Army account already running: {account}. Refusing a duplicate.")
PYTHON

get_password() {
    python3 - "$SETTINGS" "$1" <<'PYTHON'
import json
import sys

with open(sys.argv[1]) as settings:
    accounts = json.load(settings)["manager"]["ManagedAccounts"]
password = accounts.get(sys.argv[2], {}).get("Password")
if not password:
    sys.exit(f"No saved password for {sys.argv[2]}.")
print(password)
PYTHON
}

# This is a fresh shared Army run. Clear only this script's old coordination
# files, and only after confirming that no client from this Army is currently running.
rm -f "$SYNC_DIR"/ArmyFarmVoidAuras*.sync

PIDS=()
cleanup() {
    for pid in "${PIDS[@]:-}"; do
        kill -TERM "$pid" 2>/dev/null || true
    done
    wait 2>/dev/null || true
}
trap cleanup SIGINT SIGTERM EXIT

launch_account() {
    local account="$1"
    local slug="$2"
    local password
    local logfile="$LOG_DIR/void_aura_army_${slug}.log"
    local pid
    local ready=0
    password="$(get_password "$account")"
    echo "Starting Void Aura Army account: $account on $ARMY_SERVER"
    "$SKUA_BIN" -u "$account" -p "$password" -s "$ARMY_SERVER" --run-script "$ARMY_SCRIPT" \
        > "$logfile" 2>&1 &
    pid="$!"
    PIDS+=("$pid")

    # A successful script compile alone does not prove that AQW login worked.
    # Wait until the script reaches Army setup before starting another client.
    for _ in $(seq 1 150); do
        if ! kill -0 "$pid" 2>/dev/null; then
            echo "$account's Skua process exited during startup." >&2
            return 1
        fi
        if grep -aFq "Waiting for army ready" "$logfile"; then
            ready=1
            break
        fi
        sleep 1
    done

    if [[ "$ready" -ne 1 ]]; then
        echo "$account did not finish login and reach Army setup within 150 seconds." >&2
        return 1
    fi
    sleep 8
}

launch_account "Anonymous3301" "anonymous3301"
launch_account "The Borges Warrion" "the_borges_warrion"
launch_account "LeesDragon Prime" "leesdragon_prime"
launch_account "Bella of Worlds" "bella_of_worlds"

echo "Void Aura Army launcher active for four accounts."
health_failure_since=-1
while :; do
    for i in "${!PIDS[@]}"; do
        pid="${PIDS[$i]}"
        if ! kill -0 "$pid" 2>/dev/null; then
            echo "Army client process $pid exited; restarting the complete group through systemd." >&2
            exit 1
        fi
    done
    # Recover logout loops or a member whose stage heartbeat is stale for
    # 30 minutes while peers have moved ahead. Require two minutes of failure.
    if python3 /home/max/Skua-Linux/CustomScripts/Runtime/check_logout_loop.py \
        --stage-sync "$SYNC_DIR/ArmyFarmVoidAuras_stage.sync" \
        "$LOG_DIR/void_aura_army_anonymous3301.log" \
        "$LOG_DIR/void_aura_army_the_borges_warrion.log" \
        "$LOG_DIR/void_aura_army_leesdragon_prime.log" \
        "$LOG_DIR/void_aura_army_bella_of_worlds.log"; then
        health_failure_since=-1
    else
        if ((health_failure_since < 0)); then
            health_failure_since=$SECONDS
        elif ((SECONDS - health_failure_since >= 120)); then
            echo "Army health failure persisted for two minutes; restarting the group."
            exit 1
        fi
    fi
    sleep 10
done
