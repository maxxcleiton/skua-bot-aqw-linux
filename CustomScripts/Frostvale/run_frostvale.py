#!/usr/bin/env python3
"""Run winter class preparation sequentially; keep account secrets local to Skua."""
import datetime as dt
import fcntl
import json
import os
from pathlib import Path
import signal
import subprocess
import sys
import time

ROOT = Path(__file__).resolve().parent
CONFIG = Path.home() / '.config/Skua'
STATE = CONFIG / 'frostvale_state'
STATE.mkdir(exist_ok=True)
TARGETS = ['Northlands Monk', 'Frostval Barbarian', 'Glacial Berserker']
ROSTER = ['Anonymous3301', 'rafaelxbr999', 'rafaelx99', 'Little_mett',
          'The Borges Warrion', 'LeesDragon Prime', 'Bella of Worlds', 'MrPresident BR']
BIN = '/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua'
child = None
stopping = False


def slug(name):
    return ''.join(c if c.isalnum() else '_' for c in name.lower())


def report(name):
    try:
        return json.loads((STATE / (slug(name) + '.json')).read_text())
    except (OSError, ValueError):
        return {}


def active_names():
    """Include manually logged-in clients by associating their registered TCP listener."""
    try:
        ports = json.loads((CONFIG / 'leader_sync_ports.json').read_text())
    except (OSError, ValueError):
        ports = {}
    listeners = {}
    for line in Path('/proc/net/tcp').read_text().splitlines()[1:]:
        fields = line.split()
        if fields[3] == '0A':
            listeners[fields[9]] = int(fields[1].split(':')[1], 16)
    names = set()
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc / 'comm').read_text().strip() != 'Skua':
                continue
            args = (proc / 'cmdline').read_bytes().split(b'\0')
            if b'-u' in args:
                names.add(args[args.index(b'-u') + 1].decode().casefold())
            else:
                owned = set()
                for fd in (proc / 'fd').glob('*'):
                    try:
                        link = os.readlink(fd)
                        if link.startswith('socket:['):
                            owned.add(listeners.get(link[8:-1]))
                    except OSError:
                        pass
                names.update(n.casefold() for n, port in ports.items() if port in owned)
        except (OSError, ValueError, IndexError):
            pass
    return names


def close_group(proc):
    if proc is None:
        return
    try:
        os.killpg(proc.pid, signal.SIGTERM)
    except ProcessLookupError:
        return
    try:
        proc.wait(timeout=8)
    except subprocess.TimeoutExpired:
        pass
    # The native renderer can survive after its host exits. Only stop this run's group.
    try:
        os.killpg(proc.pid, signal.SIGKILL)
    except ProcessLookupError:
        pass
    proc.wait()


def stop(signum, frame):
    global stopping
    stopping = True
    close_group(child)
    raise SystemExit(0)


if '--status' in sys.argv:
    for account in ROSTER:
        result = report(account)
        print(account + ': ' + json.dumps({k: result.get(k) for k in ['phase', 'status', 'observed_at', 'level', 'targets', 'resources']}, ensure_ascii=False))
    raise SystemExit(0)


signal.signal(signal.SIGTERM, stop)
signal.signal(signal.SIGINT, stop)
lock = (STATE / 'runner.lock').open('w')
fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)


def run(name, phase):
    global child
    if name.casefold() in active_names():
        print(f'SKIP {name}: account already open outside this queue.', flush=True)
        return False
    accounts = json.loads((CONFIG / 'Skua.settings.json').read_text())['manager']['ManagedAccounts']
    password = accounts.get(name, {}).get('Password')
    if not password:
        print(f'PENDING {name}: no local credentials.', flush=True)
        return False
    started = dt.datetime.now(dt.timezone.utc)
    env = os.environ.copy()
    env['SKUA_FROSTVALE_PHASE'] = phase
    logfile = CONFIG / 'logs' / ('frostvale_' + slug(name) + '.log')
    print(f'START {name}: {phase}', flush=True)
    with logfile.open('a') as output:
        child = subprocess.Popen([BIN, '-u', name, '-p', password, '-s', 'Twig',
                                  '--run-script', str(ROOT / 'FrostvaleAccounts.cs'), '--auto-close'],
                                 env=env, stdout=output, stderr=output, start_new_session=True)
        try:
            while child.poll() is None:
                r = report(name)
                # A final report is enough: do not wait on a crash dialog or renderer shutdown.
                if r.get('phase') == phase and r.get('status') in ['finished', 'failed', 'interrupted']:
                    try:
                        if dt.datetime.fromisoformat(r['observed_at']) > started:
                            break
                    except (ValueError, KeyError):
                        pass
                if phase == 'audit' and (dt.datetime.now(dt.timezone.utc) - started).total_seconds() > 900:
                    print(f'ERROR {name}: audit did not finish in 15 minutes.', flush=True)
                    break
                time.sleep(3)
        finally:
            close_group(child)
            child = None
    r = report(name)
    try:
        fresh = dt.datetime.fromisoformat(r['observed_at']) > started
    except (ValueError, KeyError):
        fresh = False
    ok = fresh and r.get('phase') == phase and r.get('status') == 'finished'
    print(f'END {name}: {phase}; success={ok}; targets={r.get("targets", {})}; resources={r.get("resources", {})}', flush=True)
    try:
        subprocess.run([sys.executable, str(ROOT / 'update_control.py')], check=True, timeout=30)
    except (OSError, subprocess.SubprocessError) as exc:
        print('Control export failed: ' + str(exc), flush=True)
    return ok


def needed(name, targets):
    r = report(name)
    return not all(r.get('targets', {}).get(target, False) for target in targets)


def server_day(stamp=None):
    value = dt.datetime.fromisoformat(stamp) if stamp else dt.datetime.now(dt.timezone.utc)
    return value.astimezone(dt.timezone(dt.timedelta(hours=-5))).date().isoformat()


audits_path = STATE / 'runner-audits.state'
try:
    audits = json.loads(audits_path.read_text())
except (OSError, ValueError):
    audits = {}
if all(not needed(name, TARGETS) for name in ROSTER):
    print('COMPLETE: target classes already recorded for every account.', flush=True)
    raise SystemExit(0)
while not stopping:
    for name in ROSTER:
        r = report(name)
        # Resume a queue restart without repeating successful audits from this server day.
        if r.get('phase') == 'audit' and r.get('status') == 'finished':
            audits[name] = server_day(r['observed_at'])
        if audits.get(name) == server_day():
            continue
        if run(name, 'audit'):
            audits[name] = server_day()
            temp = audits_path.with_suffix('.tmp')
            temp.write_text(json.dumps(audits))
            os.replace(temp, audits_path)
    temp = audits_path.with_suffix('.tmp')
    temp.write_text(json.dumps(audits))
    os.replace(temp, audits_path)
    for name in ROSTER:
        if needed(name, TARGETS[:2]):
            run(name, 'seasonal')
    for name in ROSTER:
        if needed(name, ['Glacial Berserker']):
            run(name, 'glacial')
    pending = [n for n in ROSTER if needed(n, TARGETS)]
    if not pending:
        print('COMPLETE: all configured accounts have the three target winter classes.', flush=True)
        break
    print('PENDING after round: ' + ', '.join(pending), flush=True)
    # Daily quests reset at midnight server time (EST), not midnight UTC.
    # Probe at 06:05 UTC (03:05 Maceio), safely after the server reset.
    now = dt.datetime.now(dt.timezone.utc)
    reset = now.replace(hour=6, minute=5, second=0, microsecond=0)
    if reset <= now:
        reset += dt.timedelta(days=1)
    print('Next daily round: ' + reset.isoformat(), flush=True)
    while not stopping and dt.datetime.now(dt.timezone.utc) < reset:
        time.sleep(min(30, max(1, (reset - dt.datetime.now(dt.timezone.utc)).total_seconds())))
