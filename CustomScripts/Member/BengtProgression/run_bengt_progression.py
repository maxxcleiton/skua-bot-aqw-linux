#!/usr/bin/env python3
"""Finite Bengt class queue: wait for today's dailies, then obtain missing classes."""
import datetime as dt
import fcntl
import json
import os
import signal
from pathlib import Path
import subprocess
import time
import sys

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parents[1]))
from session_slots import launch_when_available
CONFIG = Path.home() / '.config/Skua'
STATE = CONFIG / 'member_state'
STATE.mkdir(exist_ok=True)
BIN = '/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua'
PLAN = [('beastmaster', 'BeastMaster'), ('kings_echo', "King's Echo"), ('lich', 'Lich')]


def read(path):
    try:
        return json.loads(path.read_text())
    except (OSError, ValueError):
        return {}


def save(phase, status, error=''):
    path = STATE / 'runner.json'
    path.with_suffix('.tmp').write_text(json.dumps({
        'observed_at': dt.datetime.now(dt.timezone.utc).isoformat(), 'phase': phase,
        'status': status, 'error': error, 'targets': [n for _, n in PLAN]
    }, indent=2) + '\n')
    path.with_suffix('.tmp').replace(path)
    print(phase + ': ' + status + ('; ' + error if error else ''), flush=True)


def live_accounts():
    result = []
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc / 'comm').read_text().strip() != 'Skua':
                continue
            args = (proc / 'cmdline').read_bytes().split(b'\0')
            result.append(args[args.index(b'-u') + 1].decode().casefold() if b'-u' in args else '')
        except (OSError, ValueError, IndexError):
            continue
    return result


def main():
    lock = (STATE / 'runner.lock').open('w')
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    save('waiting_dailies', 'running')
    while True:
        r = read(CONFIG / 'nation_state/bengt-routine.json')
        try:
            today = dt.datetime.now(dt.timezone(dt.timedelta(hours=-5))).date()
            day = dt.datetime.fromisoformat(r['observed_at']).astimezone(dt.timezone(dt.timedelta(hours=-5))).date()
        except (KeyError, ValueError):
            day = None
        completed = read(CONFIG / 'nation_state/bengt-dailies-completed.json')
        try:
            completed_day = dt.datetime.fromisoformat(completed['observed_at']).astimezone(dt.timezone(dt.timedelta(hours=-5))).date()
        except (KeyError, ValueError):
            completed_day = None
        if completed_day == today and completed.get('phase') == 'all_dailies' and completed.get('status') == 'finished':
            break
        if day == today and r.get('phase') == 'nulgath' and r.get('status') in ['running', 'finished']:
            break
        if day == today and r.get('status') in ['failed', 'interrupted']:
            save('waiting_dailies', 'failed', 'Dailies were interrupted; class queue did not start.')
            return 1
        time.sleep(3)
    # The old wrapper may have entered stockpiling; prioritize the newly requested classes.
    subprocess.run(['systemctl', '--user', 'stop', '--no-block', 'skua-bengt-routine.service'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    for _ in range(15):
        if 'bengt of worlds' not in live_accounts():
            break
        time.sleep(1)
    subprocess.run(['systemctl', '--user', 'kill', '--kill-whom=all', '--signal=SIGKILL', 'skua-bengt-routine.service'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    if 'bengt of worlds' in live_accounts():
        save('startup', 'failed', 'An existing Bengt client is still active; refusing duplicate login.')
        return 1
    accounts = read(CONFIG / 'Skua.settings.json')['manager']['ManagedAccounts']
    profile = accounts.get('bengt of worlds') or accounts.get('Bengt of Worlds') or accounts['MrPresident BR']
    plan = PLAN
    resume_phase = os.environ.get('SKUA_BENGT_RESUME_PHASE')
    if resume_phase:
        index = next((i for i, (phase, _) in enumerate(PLAN) if phase == resume_phase), None)
        confirmed = read(STATE / 'bengt.json').get('targets', {})
        if index is None or any(not confirmed.get(target) for _, target in PLAN[:index]):
            raise RuntimeError('Cannot resume past unconfirmed class prerequisites.')
        plan = PLAN[index:]
    for phase, target in plan:
        # Every stage loads inventory and bank again; old reports never substitute for a live ownership check.
        while len(live_accounts()) >= 6:
            time.sleep(5)
        success = False
        for attempt in range(2):
            save(phase, 'running')
            started = dt.datetime.now(dt.timezone.utc)
            env = os.environ.copy()
            env.update(SKUA_BENGT_MEMBER_PHASE=phase, DOTNET_ROOT=str(Path.home() / '.dotnet'))
            logfile = CONFIG / 'logs' / ('bengt_member_' + phase + '.log')
            with logfile.open('a') as output:
                log_start = output.tell()
                proc = launch_when_available([BIN, '-u', 'bengt of worlds', '-p', profile['Password'],
                    '-s', 'Twig', '--run-script', str(ROOT / 'BengtProgression.cs'), '--auto-close'],
                    cwd='/home/max/Skua-Linux', env=env, stdout=output, stderr=output, start_new_session=True)
                startup_deadline = time.monotonic() + 600
                startup_error = ''
                while proc.poll() is None:
                    result = read(STATE / 'bengt.json')
                    observed = dt.datetime.fromisoformat(result.get('observed_at', '1970-01-01T00:00:00+00:00'))
                    if observed >= started and result.get('phase') == phase:
                        break
                    with logfile.open() as check:
                        check.seek(log_start)
                        if 'Script start failed' in check.read():
                            startup_error = 'Script failed to compile/start; see local stage log.'
                            break
                    if time.monotonic() >= startup_deadline:
                        startup_error = 'No script startup report within 600 seconds.'
                        break
                    time.sleep(2)
                if startup_error:
                    try: os.killpg(proc.pid, signal.SIGTERM)
                    except ProcessLookupError: pass
                    try: proc.wait(timeout=3)
                    except subprocess.TimeoutExpired: pass
                    try: os.killpg(proc.pid, signal.SIGKILL)
                    except ProcessLookupError: pass
                    proc.wait()
                    save(phase, 'failed', startup_error)
                    return 1
                proc.wait()
                # Retire any Ruffle/Zenity children before opening the next account session.
                try: os.killpg(proc.pid, signal.SIGKILL)
                except ProcessLookupError: pass
            r = read(STATE / 'bengt.json')
            fresh = dt.datetime.fromisoformat(r.get('observed_at', '1970-01-01T00:00:00+00:00')) >= started
            if fresh and r.get('phase') == phase and r.get('status') == 'finished' and r.get('targets', {}).get(target):
                success = True
                break
            if fresh and r.get('status') == 'failed':
                save(phase, 'failed', r.get('error', 'Script stage failed'))
                return 1
            if attempt == 0:
                time.sleep(30)
        if not success:
            save(phase, 'failed', 'No confirmed completion after two launches; subsequent stages were not started.')
            return 1
        save(phase, 'finished')
    save('complete', 'finished')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
