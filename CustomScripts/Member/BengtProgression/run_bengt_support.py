#!/usr/bin/env python3
"""Temporary bounded MoreSkulls team; always return alts to their saved queue."""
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
sys.path.insert(0, str(ROOT.parents[1]))
from session_slots import bounded_launch

CONFIG = Path.home() / '.config/Skua'
STATE = CONFIG / 'member_state'
BIN = '/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua'
TEAM = [('MrPresident BR', 'Legion Revenant'), ('Blinxiie', 'Lord of Order'),
        ('LeesDragon Prime', 'ArchPaladin')]


def read(path):
    try:
        return json.loads(path.read_text())
    except (OSError, ValueError):
        return {}


def fresh(report, started):
    try:
        return dt.datetime.fromisoformat(report['observed_at']) >= started
    except (KeyError, ValueError):
        return False


def unit(*args):
    subprocess.run(['systemctl', '--user', *args], check=True, timeout=40)


def leader_profile(accounts):
    # Same locally verified credential convention as run_bengt_progression.py.
    return accounts.get('bengt of worlds') or accounts.get('Bengt of Worlds') or accounts['MrPresident BR']


def stop_group(proc):
    try:
        os.killpg(proc.pid, signal.SIGTERM)
    except ProcessLookupError:
        return
    try:
        proc.wait(timeout=3)
    except subprocess.TimeoutExpired:
        pass
    try:
        os.killpg(proc.pid, signal.SIGKILL)
    except ProcessLookupError:
        pass
    proc.wait(timeout=5)


def main():
    lock = (STATE / 'support.lock').open('w')
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    signal.signal(signal.SIGTERM, lambda *_: sys.exit(0))
    signal.signal(signal.SIGINT, lambda *_: sys.exit(0))
    started = dt.datetime.now(dt.timezone.utc)
    children = []
    leader = None
    complete = False
    accounts = read(CONFIG / 'Skua.settings.json')['manager']['ManagedAccounts']
    profile = leader_profile(accounts)
    for name, _ in TEAM:
        if not accounts.get(name, {}).get('Password'):
            raise ValueError('Missing local credentials: ' + name)
    if not profile.get('Password'):
        raise ValueError('Missing local Bengt credentials.')
    queue = CONFIG / 'frostvale_state'
    snapshot = read(queue / 'runner-state.json')
    snapshot['saved_at'] = started.isoformat()
    (queue / 'bengt-support-resume.json').write_text(json.dumps(snapshot, indent=2) + '\n')
    try:
        unit('stop', 'skua-frostvale.service', 'skua-bengt-progression.service')
        for name, class_name in TEAM:
            env = os.environ.copy()
            env['SKUA_BENGT_HELPER_CLASS'] = class_name
            slug = ''.join(c if c.isalnum() else '_' for c in name.lower())
            with (CONFIG / 'logs' / ('bengt_support_' + slug + '.log')).open('a') as log:
                proc = bounded_launch([BIN, '-u', name, '-p', accounts[name]['Password'],
                    '-s', 'Twig', '--run-script', str(ROOT / 'BengtBossSupport.cs'), '--auto-close'],
                    env=env, stdout=log, stderr=log, start_new_session=True)
            children.append(proc)
            print('START support: ' + name + ' / ' + class_name, flush=True)
            time.sleep(12)
        env = os.environ.copy()
        env['SKUA_BENGT_SUPPORT_ROOM'] = '1317'
        env['SKUA_BENGT_SUPPORT_TOKEN'] = started.isoformat()
        with (CONFIG / 'logs' / 'bengt_support_leader.log').open('a') as log:
            leader = bounded_launch([BIN, '-u', 'bengt of worlds', '-p', profile['Password'],
                '-s', 'Twig', '--run-script', str(ROOT / 'BengtSkullFarm.cs'), '--auto-close'],
                env=env, stdout=log, stderr=log, start_new_session=True)
        deadline = time.monotonic() + 600
        while True:
            ready = []
            for name, _ in TEAM:
                slug = ''.join(c if c.isalnum() else '_' for c in name.lower())
                r = read(STATE / 'support' / (slug + '.json'))
                ready.append(fresh(r, started) and r.get('map') == 'moreskulls' and r.get('cell') == 'r2')
            if all(ready):
                break
            if leader.poll() is not None or any(p.poll() is not None for p in children) or time.monotonic() > deadline:
                raise RuntimeError('Support did not confirm boss-room access; restoring farms.')
            time.sleep(5)
        (STATE / 'support-ready.txt').write_text(started.isoformat())
        print('All helpers ready; Bengt joining room 1317 on Twig.', flush=True)
        deadline = time.monotonic() + 6 * 3600
        startup_deadline = time.monotonic() + 600
        while time.monotonic() < deadline:
            r = read(STATE / 'moreskulls.json')
            if fresh(r, started) and r.get('status') == 'finished' and r.get('pristine', 0) >= 66:
                complete = True
                print('66 Pristine Skulls confirmed; returning helpers to original farms.', flush=True)
                return 0
            if fresh(r, started) and r.get('status') == 'stalled':
                raise RuntimeError('Boss stalled despite team; restoring farms.')
            if leader.poll() is not None:
                raise RuntimeError('Bengt stopped before skull completion; restoring farms.')
            if not fresh(r, started) and time.monotonic() > startup_deadline:
                raise RuntimeError('No fresh boss telemetry after ten minutes; restoring farms.')
            if any(p.poll() is not None for p in children):
                raise RuntimeError('A helper stopped; restoring farms instead of leaving an incomplete team.')
            time.sleep(5)
        raise RuntimeError('Support campaign exceeded six hours; restoring farms.')
    finally:
        if leader is not None:
            stop_group(leader)
        for proc in children:
            stop_group(proc)
        # A deliberate pause must not consume a failed daily farm attempt.
        attempts = read(queue / 'runner-attempts.state')
        for job in snapshot.get('jobs', []):
            if job.get('leader'):
                continue
            key = job['account'].casefold() + '|' + job['phase']
            if key in attempts:
                attempts[key]['count'] = max(0, attempts[key].get('count', 0) - 1)
        (queue / 'runner-attempts.state').write_text(json.dumps(attempts, indent=2) + '\n')
        if complete:
            unit('set-environment', 'SKUA_BENGT_RESUME_PHASE=lich')
            try:
                unit('start', 'skua-bengt-progression.service')
            finally:
                unit('unset-environment', 'SKUA_BENGT_RESUME_PHASE')
        unit('start', 'skua-frostvale.service')
        print('Original farm scheduler resumed.', flush=True)
        lock.close()


if __name__ == '__main__':
    raise SystemExit(main())
