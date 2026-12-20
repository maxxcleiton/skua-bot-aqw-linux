#!/usr/bin/env python3
"""Idempotent morning handoff: Bengt dailies, then unfinished member progression."""
import datetime as dt
import fcntl
import json
from pathlib import Path
import subprocess
import sys
import time
from zoneinfo import ZoneInfo

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parents[1]))
from session_slots import occupied_slots
CONFIG = Path.home() / '.config/Skua'
ROUTINE = 'skua-bengt-routine.service'
PROGRESSION = 'skua-bengt-progression.service'
SERVER_ZONE = ZoneInfo('America/New_York')


def read(path):
    try:
        return json.loads(path.read_text())
    except (OSError, ValueError):
        return {}


def same_server_day(report, now):
    try:
        return dt.datetime.fromisoformat(report['observed_at']).astimezone(SERVER_ZONE).date() == now.astimezone(SERVER_ZONE).date()
    except (KeyError, TypeError, ValueError):
        return False


def daily_done(report, now):
    return same_server_day(report, now) and (
        report.get('phase') == 'all_dailies' and report.get('status') == 'finished'
        or report.get('phase') == 'nulgath' and report.get('status') in ('running', 'finished')
    )


def progression_pending(report):
    return bool(report) and not (report.get('phase') == 'complete' and report.get('status') == 'finished')


def control(action, unit):
    subprocess.run(['systemctl', '--user', action, unit], check=True, stdout=subprocess.DEVNULL)


def active(unit):
    return subprocess.run(['systemctl', '--user', 'is-active', '--quiet', unit]).returncode == 0


def bengt_live():
    result = []
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc / 'comm').read_text().strip() != 'Skua':
                continue
            if (proc / 'stat').read_text().rsplit(') ', 1)[1].split()[0] == 'Z':
                continue
            args = (proc / 'cmdline').read_bytes().split(b'\0')
            if b'-u' in args and args[args.index(b'-u') + 1].decode().casefold() == 'bengt of worlds':
                result.append(int(proc.name))
        except (OSError, IndexError):
            pass
    return result


def publish(status, **details):
    result = {'observed_at': dt.datetime.now(dt.timezone.utc).isoformat(), 'status': status, **details}
    path = CONFIG / 'nation_state/morning-runner.json'
    path.parent.mkdir(exist_ok=True)
    path.with_suffix('.tmp').write_text(json.dumps(result, indent=2) + '\n')
    path.with_suffix('.tmp').replace(path)
    print(json.dumps(result), flush=True)


def main():
    now = dt.datetime.now(dt.timezone.utc)
    report = read(CONFIG / 'nation_state/bengt-routine.json')
    completed = read(CONFIG / 'nation_state/bengt-dailies-completed.json')
    done = daily_done(report, now) or daily_done(completed, now)
    resume = progression_pending(read(CONFIG / 'member_state/runner.json'))
    if '--check' in sys.argv:
        print(json.dumps({'daily_done_today': done, 'progression_pending': resume, 'bengt_clients': len(bengt_live()), 'occupied_slots': occupied_slots()}))
        return 0
    (CONFIG / 'nation_state').mkdir(exist_ok=True)
    with (CONFIG / 'nation_state/morning-runner.lock').open('a') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            publish('already_handling', action='Another morning handoff owns the lock.')
            return 0
        report = read(CONFIG / 'nation_state/bengt-routine.json')
        done = daily_done(report, now) or daily_done(read(CONFIG / 'nation_state/bengt-dailies-completed.json'), now)
        if done:
            if resume and not active(PROGRESSION):
                control('start', PROGRESSION)
            publish('already_done', action='No clients interrupted; today is already confirmed.')
            return 0
        if active(ROUTINE) and same_server_day(report, now) and report.get('phase') == 'all_dailies' and report.get('status') == 'running':
            if resume and not active(PROGRESSION):
                control('start', PROGRESSION)
            publish('already_running', resume_progression=resume)
            return 0
        # Keep the shared launch lock through the handoff. The existing member
        # controller reserves Bengt's slot while it waits, including in older
        # Frostvale processes that already imported the slot-counting module.
        with (CONFIG / 'session-launch.lock').open('a') as launch_lock:
            fcntl.flock(launch_lock, fcntl.LOCK_EX)
            control('stop', PROGRESSION)
            if active(ROUTINE):
                control('stop', ROUTINE)
            if bengt_live():
                raise RuntimeError('An unmanaged Bengt session remains active; refusing a duplicate login.')
            marker = {'account': 'bengt of worlds', 'observed_at': dt.datetime.now(dt.timezone.utc).isoformat(),
                      'phase': 'starting_dailies', 'status': 'running', 'error': ''}
            marker_path = CONFIG / 'nation_state/bengt-routine.json'
            marker_path.with_suffix('.tmp').write_text(json.dumps(marker, indent=2) + '\n')
            marker_path.with_suffix('.tmp').replace(marker_path)
            control('start', PROGRESSION)
            started = dt.datetime.now(dt.timezone.utc)
            control('start', ROUTINE)
        deadline = time.monotonic() + 180
        while time.monotonic() < deadline:
            report = read(CONFIG / 'nation_state/bengt-routine.json')
            try:
                fresh = dt.datetime.fromisoformat(report['observed_at']) >= started
            except (KeyError, TypeError, ValueError):
                fresh = False
            if fresh and (report.get('phase') == 'all_dailies' and report.get('status') == 'running' or daily_done(report, dt.datetime.now(dt.timezone.utc))):
                # The member controller waits for completion, then revalidates
                # its existing finite class queue without repeating owned farms.
                publish('started', resume_progression=resume, occupied_slots=occupied_slots(), daily_report=report)
                return 0
            if fresh and report.get('status') in ('failed', 'interrupted'):
                raise RuntimeError('Daily script failed: ' + report.get('error', report['status']))
            if not active(ROUTINE):
                raise RuntimeError('Daily service exited before a fresh startup report.')
            time.sleep(1)
        raise RuntimeError('No fresh daily script startup report within 180 seconds.')


if __name__ == '__main__':
    try:
        raise SystemExit(main())
    except Exception as exc:
        publish('failed', error=str(exc))
        raise SystemExit(1)
