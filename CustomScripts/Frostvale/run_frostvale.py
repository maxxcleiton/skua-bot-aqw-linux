#!/usr/bin/env python3
"""Bounded parallel winter farms with optional Butler support and local credentials."""
import datetime as dt
import fcntl
import json
import os
from pathlib import Path
import signal
import socket
import subprocess
import sys
import time
from dataclasses import dataclass
from types import SimpleNamespace
from queue_rules import TARGETS, campaign_pending, eligible_helper, has_slot, next_phase, server_day, candidate_ready

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent))
from session_slots import bounded_launch, SlotsFull
CONFIG = Path.home() / '.config/Skua'
STATE = CONFIG / 'frostvale_state'
STATE.mkdir(exist_ok=True)
ROSTER = json.loads((ROOT / 'roster.json').read_text())
OPTIONS = json.loads((ROOT / 'scheduler.json').read_text())
PREPARATION = {n.casefold() for n in OPTIONS.get('preparation_accounts', [])}
GEAR_AUDITS = {n.casefold() for n in OPTIONS.get('gear_audit_accounts', [])}
MAX_ONLINE = max(1, min(6, int(OPTIONS.get('max_online', 6))))
MAX_FARMS = max(1, min(MAX_ONLINE, int(OPTIONS.get('max_farms', 3))))
BIN = '/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua'


_options_mtime = None

def refresh_options():
    """Apply a valid changed queue without disrupting any running client."""
    global OPTIONS, PREPARATION, GEAR_AUDITS, MAX_ONLINE, MAX_FARMS, _options_mtime
    path = ROOT / 'scheduler.json'
    try:
        mtime = path.stat().st_mtime_ns
        if mtime == _options_mtime:
            return
        options = json.loads(path.read_text())
        preparation = {n.casefold() for n in options.get('preparation_accounts', [])}
        audits = {n.casefold() for n in options.get('gear_audit_accounts', [])}
        online = max(1, min(6, int(options.get('max_online', 6))))
        farms = max(1, min(online, int(options.get('max_farms', 3))))
        targets = options.get('preparation_targets', {})
        if not isinstance(targets, dict) or any(not isinstance(v, list) or
                any(not isinstance(n, str) for n in v) for v in targets.values()):
            raise ValueError('invalid preparation_targets')
        float(options.get('launch_interval_seconds', 12))
    except (OSError, ValueError, TypeError, AttributeError):
        return  # Preserve the last valid queue during partial writes.
    OPTIONS, PREPARATION, GEAR_AUDITS = options, preparation, audits
    MAX_ONLINE, MAX_FARMS, _options_mtime = online, farms, mtime
    print('Queue configuration loaded', flush=True)


def slug(name):
    return ''.join(c if c.isalnum() else '_' for c in name.lower())


def load(path, default):
    try:
        return json.loads(path.read_text())
    except (OSError, ValueError):
        return default


def save(path, value):
    temp = path.with_suffix('.tmp')
    temp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n')
    temp.replace(path)


def report(name):
    result = load(STATE / (slug(name) + '.json'), {})
    expected = OPTIONS.get('preparation_targets', {}).get(name)
    if expected and set(result.get('preparation_targets') or {}) != set(expected):
        result['preparation_targets'] = None
    return result


def gear_audit_pending(name):
    return name.casefold() in GEAR_AUDITS and not report(name).get('equipment_audit')


def listeners_by_inode():
    listeners = {}
    for line in Path('/proc/net/tcp').read_text().splitlines()[1:]:
        fields = line.split()
        if fields[3] == '0A':
            listeners[fields[9]] = int(fields[1].split(':')[1], 16)
    return listeners


def owned_ports(pid, listeners):
    ports = set()
    for fd in (Path('/proc') / str(pid) / 'fd').glob('*'):
        try:
            link = os.readlink(fd)
            if link.startswith('socket:[') and link[8:-1] in listeners:
                ports.add(listeners[link[8:-1]])
        except OSError:
            pass
    return ports


def active_sessions():
    registry = load(CONFIG / 'leader_sync_ports.json', {})
    listeners = listeners_by_inode()
    sessions = {}
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc / 'comm').read_text().strip() != 'Skua':
                continue
            if (proc / 'stat').read_text().rsplit(') ', 1)[1].split()[0] in ('Z', 'X'):
                continue
            args = (proc / 'cmdline').read_bytes().split(b'\0')
            if b'-u' in args:
                names = {args[args.index(b'-u') + 1].decode().casefold()}
            else:
                ports = owned_ports(int(proc.name), listeners)
                names = {n.casefold() for n, port in registry.items() if port in ports}
            sessions[int(proc.name)] = names
        except (OSError, ValueError, IndexError):
            pass
    return sessions


def leader_port(job):
    # Old discovery files can contain stale/case-duplicate entries. Resolve only
    # sockets owned by this live leader process, excluding its Flash bridge.
    ports = owned_ports(job.proc.pid, listeners_by_inode())
    for directory in (CONFIG / 'Sessions').glob(str(job.proc.pid) + '_*'):
        try:
            ports.discard(int(directory.name.rsplit('_', 1)[1]))
        except ValueError:
            pass
    for port in sorted(ports):
        try:
            with socket.create_connection(('127.0.0.1', port), timeout=0.5) as connection:
                connection.settimeout(0.5)
                connection.sendall(('HELLO|frostvale-controller|' + job.name + '\n').encode())
                welcome = connection.makefile('r', encoding='utf-8-sig').readline(256).strip()
                if welcome == 'WELCOME':
                    return port
        except (OSError, UnicodeError):
            pass
    return None


@dataclass
class Job:
    name: str
    phase: str
    proc: subprocess.Popen
    started: dt.datetime
    parent: str = ''


jobs = {}
audits_path = STATE / 'runner-audits.state'
attempts_path = STATE / 'runner-attempts.state'
audits = load(audits_path, {})
attempts = load(attempts_path, {})
retry_after = {}
last_launch = 0.0
last_state = 0.0


def close_group(proc):
    try:
        os.killpg(proc.pid, signal.SIGTERM)
    except ProcessLookupError:
        return
    try:
        proc.wait(timeout=2)
    except subprocess.TimeoutExpired:
        pass
    try:
        os.killpg(proc.pid, signal.SIGKILL)
    except ProcessLookupError:
        pass
    proc.wait()


def stop(signum, frame):
    # Signal every owned group first so service shutdown never waits once per client.
    for job in list(jobs.values()):
        try:
            os.killpg(job.proc.pid, signal.SIGTERM)
        except ProcessLookupError:
            pass
    time.sleep(1)
    for job in list(jobs.values()):
        close_group(job.proc)
    jobs.clear()
    publish_state()
    raise SystemExit(0)


def export():
    try:
        subprocess.run([sys.executable, str(ROOT / 'update_control.py')], check=True, timeout=30)
    except (OSError, subprocess.SubprocessError) as exc:
        print('Control export failed: ' + str(exc), flush=True)


def fresh_result(job):
    result = report(job.name)
    try:
        if result.get('phase') == job.phase and dt.datetime.fromisoformat(result['observed_at']) > job.started:
            return result
    except (KeyError, ValueError):
        pass
    return {}


def launch(name, phase, sessions, parent='', class_name='', port=None, leader_pid=None):
    global last_launch
    owned = {j.proc.pid for j in jobs.values() if j.proc.poll() is None}
    names = set().union(*sessions.values()) if sessions else set()
    if name.casefold() in names or name.casefold() in jobs or not has_slot(sessions, owned, MAX_ONLINE):
        return False
    accounts = load(CONFIG / 'Skua.settings.json', {})['manager']['ManagedAccounts']
    password = accounts.get(name, {}).get('Password')
    if not password:
        print('PENDING credentials: ' + name, flush=True)
        retry_after[name.casefold()] = time.monotonic() + 300
        return False
    env = os.environ.copy()
    env['SKUA_FROSTVALE_PHASE'] = phase
    env['SKUA_FROSTVALE_PREPARATION'] = '1' if name.casefold() in PREPARATION and not parent else '0'
    env['SKUA_EQUIPMENT_AUDIT'] = '1' if name.casefold() in GEAR_AUDITS else '0'
    env['SKUA_PREPARATION_TARGETS'] = json.dumps(OPTIONS.get('preparation_targets', {}).get(name))
    script = ROOT / 'FrostvaleAccounts.cs'
    if phase == 'helper':
        script = ROOT / 'FrostvaleHelper.cs'
        env.update(SKUA_FROSTVALE_LEADER=parent, SKUA_FROSTVALE_HELPER_ACCOUNT=name,
                   SKUA_FROSTVALE_HELPER_CLASS=class_name, SKUA_BUTLER_LEADER_PORT=str(port))
    if leader_pid is not None:
        env['SKUA_FROSTVALE_LEADER_PID'] = str(leader_pid)
    logfile = CONFIG / 'logs' / ('frostvale_' + slug(name) + ('_helper' if parent else '') + '.log')
    try:
        with logfile.open('a') as output:
            proc = bounded_launch([BIN, '-u', name, '-p', password, '-s', 'Twig',
                                 '--run-script', str(script), '--auto-close'],
                                env=env, stdout=output, stderr=output, start_new_session=True, limit=MAX_ONLINE)
    except SlotsFull:
        return False
    jobs[name.casefold()] = Job(name, phase, proc, dt.datetime.now(dt.timezone.utc), parent)
    last_launch = time.monotonic()
    if not parent:
        key = name.casefold() + '|' + phase
        old = attempts.get(key, {})
        count = old.get('count', 0) if old.get('day') == server_day() else 0
        attempts[key] = {'day': server_day(), 'count': count + 1}
        save(attempts_path, attempts)
    print(f'START {name}: {phase}' + (f' -> {parent} as {class_name}' if parent else ''), flush=True)
    publish_state()
    return True


def finish(key, ok):
    job = jobs[key]
    for helper_key, helper in list(jobs.items()):
        if helper.parent.casefold() == key:
            close_group(helper.proc)
            del jobs[helper_key]
    close_group(job.proc)
    del jobs[key]
    if job.phase == 'preparation' and ok:
        attempts.pop(job.name.casefold() + '|preparation', None)
        save(attempts_path, attempts)
    if job.phase == 'audit' and ok:
        audits[job.name] = server_day(job.started.isoformat())
        save(audits_path, audits)
    if not ok:
        retry_after[key] = time.monotonic() + 60
    print(f'END {job.name}: {job.phase}; success={ok}; targets={report(job.name).get("targets", {})}', flush=True)
    publish_state()


def publish_state():
    global last_state
    sessions = active_sessions()
    save(STATE / 'runner-state.json', {
        'observed_at': dt.datetime.now(dt.timezone.utc).isoformat(), 'max_online': MAX_ONLINE,
        'max_farms': MAX_FARMS, 'online_clients': len(sessions),
        'jobs': [{'account': j.name, 'phase': j.phase, 'leader': j.parent or None,
                  'pid': j.proc.pid, 'started_at': j.started.isoformat()} for j in jobs.values()],
        'external_clients': [pid for pid in sessions if pid not in {j.proc.pid for j in jobs.values()}]
    })
    last_state = time.monotonic()


def can_retry(name, phase):
    item = attempts.get(name.casefold() + '|' + phase, {})
    return (item.get('day') != server_day() or item.get('count', 0) < 2) and time.monotonic() >= retry_after.get(name.casefold(), 0)


def external_support(sessions):
    """Support an explicitly configured leader opened outside this controller."""
    for entry in OPTIONS.get('external_support', []):
        leader, name, class_name = entry['leader'], entry['account'], entry['class']
        if leader.casefold() in jobs or any(j.parent.casefold() == leader.casefold() for j in jobs.values()):
            continue
        pid = next((pid for pid, names in sessions.items() if leader.casefold() in names), None)
        if pid is None or time.monotonic() < retry_after.get(name.casefold(), 0):
            continue
        if not eligible_helper(report(name), class_name):
            continue
        port = leader_port(SimpleNamespace(name=leader, proc=SimpleNamespace(pid=pid)))
        if port and launch(name, 'helper', sessions, leader, class_name, port, leader_pid=pid):
            return True
    return False


def main():
    global last_launch
    if '--status' in sys.argv:
        print('RUNNER ' + json.dumps(load(STATE / 'runner-state.json', {}), ensure_ascii=False))
        for name in ROSTER:
            r = report(name)
            print(name + ': ' + json.dumps({k: r.get(k) for k in ['phase', 'status', 'level', 'targets', 'resources']}, ensure_ascii=False))
        return
    lock = (STATE / 'runner.lock').open('w')
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    signal.signal(signal.SIGTERM, stop)
    signal.signal(signal.SIGINT, stop)
    for name in ROSTER:
        r = report(name)
        if r.get('phase') == 'audit' and r.get('status') == 'finished':
            audits[name] = server_day(r['observed_at'])
    save(audits_path, audits)
    publish_state()
    while True:
        refresh_options()
        changed = False
        live_names = set().union(*active_sessions().values())
        for key, job in list(jobs.items()):
            if key not in jobs:
                continue
            if job.parent:
                if job.proc.poll() is not None or (job.parent.casefold() not in jobs and job.parent.casefold() not in live_names):
                    finish(key, False)
                    changed = True
                continue
            # Long permanent farms yield to the next server day's daily gates.
            now = dt.datetime.now(dt.timezone.utc)
            safe_daily_window = not 300 <= now.hour * 60 + now.minute < 365
            if job.phase == 'preparation' and audits.get(job.name) != server_day() and safe_daily_window:
                print('YIELD permanent farm to new-day dailies: ' + job.name, flush=True)
                item = attempts.get(job.name.casefold() + '|preparation', {})
                item['count'] = max(0, item.get('count', 0) - 1)
                attempts[job.name.casefold() + '|preparation'] = item
                save(attempts_path, attempts)
                finish(key, True)
                changed = True
                continue
            r = fresh_result(job)
            done = r.get('status') in ['finished', 'failed', 'interrupted']
            expired = job.phase == 'audit' and (dt.datetime.now(dt.timezone.utc) - job.started).total_seconds() > (7200 if job.name.casefold() in PREPARATION else 900)
            if done or expired or job.proc.poll() is not None:
                finish(key, done and r.get('status') == 'finished')
                changed = True
        if changed:
            export()  # Serialized: concurrent workers never write the shared account control.
        sessions = active_sessions()
        if len(set(sessions) | {j.proc.pid for j in jobs.values() if j.proc.poll() is None}) > MAX_ONLINE:
            helper_key = next((key for key, j in jobs.items() if j.parent), None)
            if helper_key is not None:
                helper = jobs.pop(helper_key)
                print('YIELD support slot to external session: ' + helper.name, flush=True)
                close_group(helper.proc)
        pending = [n for n in ROSTER if campaign_pending(report(n), n.casefold() in PREPARATION) or gear_audit_pending(n)]
        if not pending and not jobs:
            print('COMPLETE: all configured winter and account-preparation targets are owned.', flush=True)
            publish_state()
            export()
            return
        if time.monotonic() - last_state >= 10:
            publish_state()
        if time.monotonic() - last_launch >= OPTIONS.get('launch_interval_seconds', 12):
            sessions = active_sessions()
            farm_count = sum(not j.parent and j.phase != 'audit' for j in jobs.values())
            candidates = []
            live_names = set().union(*sessions.values()) if sessions else set()
            credentials = load(CONFIG / 'Skua.settings.json', {}).get('manager', {}).get('ManagedAccounts', {})
            now = dt.datetime.now(dt.timezone.utc)
            for index, name in enumerate(ROSTER):
                if not candidate_ready(name, live_names, jobs, credentials.get(name, {}).get('Password')):
                    continue
                phase = next_phase(report(name), audits.get(name), server_day(), name.casefold() in PREPARATION)
                optional_audit = phase is None and gear_audit_pending(name)
                if optional_audit:
                    phase = 'audit'
                # Defer reset-sensitive repeat audits to the configured safe daily window.
                if phase == 'audit' and 300 <= now.hour * 60 + now.minute < 365:
                    continue
                if phase and can_retry(name, phase) and (phase == 'audit' or farm_count < MAX_FARMS):
                    index = OPTIONS.get('preparation_priority', []).index(name) if name in OPTIONS.get('preparation_priority', []) else 100 + index
                    candidates.append((4 if optional_audit else {'audit': 0, 'seasonal': 1, 'glacial': 2, 'preparation': 3}[phase], index, name, phase))
            # Required dailies can preempt support, never a beneficiary's active farm.
            # Recheck live accounts immediately before evicting support: manual
            # or other controller launches may have occurred since candidate selection.
            sessions = active_sessions()
            live_names = set().union(*sessions.values()) if sessions else set()
            candidates = [item for item in candidates if candidate_ready(item[2], live_names, jobs, credentials.get(item[2], {}).get('Password'))]
            preempted = None
            owned = {j.proc.pid for j in jobs.values() if j.proc.poll() is None}
            if any(priority == 0 for priority, _, _, _ in candidates) and not has_slot(sessions, owned, MAX_ONLINE):
                helper_key = next((key for key, j in jobs.items() if j.parent), None)
                if helper_key is not None:
                    helper = jobs.pop(helper_key)
                    preempted = helper.name
                    print('YIELD support slot to daily audit: ' + helper.name, flush=True)
                    close_group(helper.proc)
                    sessions = active_sessions()
            launched = False
            for _, _, name, phase in sorted(candidates):
                if launch(name, phase, sessions):
                    launched = True
                    break
            if not launched and preempted:
                retry_after[preempted.casefold()] = time.monotonic() + 60
                last_launch = time.monotonic()
                print('Daily launch did not acquire the freed slot; support restart deferred.', flush=True)
                time.sleep(3)
                continue
            if not launched:
                launched = external_support(sessions)
            if not launched:
                # A completed account helps one beneficiary instead of re-farming its own classes.
                for worker in [j for j in jobs.values() if not j.parent and (j.phase != 'audit' or (j.name.casefold() in PREPARATION and (now - j.started).total_seconds() > 120))]:
                    if any(j.parent.casefold() == worker.name.casefold() for j in jobs.values()):
                        continue
                    if not fresh_result(worker):
                        continue
                    port = leader_port(worker)
                    if not port:
                        continue
                    for helper in OPTIONS.get('helpers', []):
                        name = helper['account']
                        if time.monotonic() < retry_after.get(name.casefold(), 0) or not eligible_helper(report(name), helper['class']):
                            continue
                        if launch(name, 'helper', sessions, worker.name, helper['class'], port):
                            launched = True
                            break
                    if launched:
                        break
        time.sleep(3 if jobs else 30)


if __name__ == '__main__':
    main()
