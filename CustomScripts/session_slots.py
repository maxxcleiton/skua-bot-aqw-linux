"""Serialize Skua launches across local controllers and enforce their shared cap."""
import fcntl
from pathlib import Path
import subprocess
import time


class SlotsFull(RuntimeError):
    pass


def occupied_slots(process_name='Skua', launching_bengt=False):
    clients = 0
    bengt_present = False
    member_runner = False
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc / 'stat').read_text().rsplit(') ', 1)[1].split()[0] in ('Z', 'X'):
                continue  # Exited children awaiting their supervisor's wait() do not occupy a client slot.
            comm = (proc / 'comm').read_text().strip()
            args = (proc / 'cmdline').read_bytes().split(b'\0')
            if comm == process_name:
                clients += 1
                if b'-u' in args:
                    bengt_present |= args[args.index(b'-u') + 1].decode().casefold() == 'bengt of worlds'
            if process_name == 'Skua' and any(a.endswith(b'/run_bengt_progression.py') for a in args):
                member_runner = True
        except (OSError, ValueError, IndexError, UnicodeError):
            continue
    # Reserve the member runner's one slot between stages, including while an
    # already-running older controller has not yet loaded this shared module.
    return clients + int(member_runner and not bengt_present and not launching_bengt)


def bounded_launch(args, *, limit=6, process_name='Skua', lock_path=None, **kwargs):
    if not 1 <= limit <= 6:
        raise ValueError('Skua session limit must be between one and six')
    path = Path(lock_path) if lock_path else Path.home() / '.config/Skua/session-launch.lock'
    path.parent.mkdir(parents=True, exist_ok=True)
    launching_bengt = '-u' in args and args[args.index('-u') + 1].casefold() == 'bengt of worlds'
    with path.open('a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        if occupied_slots(process_name, launching_bengt) >= limit:
            raise SlotsFull('All configured Skua slots are occupied')
        return subprocess.Popen(args, **kwargs)


def launch_when_available(args, **kwargs):
    while True:
        try:
            return bounded_launch(args, **kwargs)
        except SlotsFull:
            time.sleep(3)
