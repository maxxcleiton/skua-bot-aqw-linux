#!/usr/bin/env python3
"""Finite Legion pre-farm using local credentials and the global six-client cap."""
import json
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from session_slots import bounded_launch

CONFIG = Path.home() / '.config/Skua'
ACCOUNT = 'rafaelxbr999'

def main():
    report = CONFIG / 'legion_entry_state/rafaelxbr999.json'
    if report.exists():
        state = json.loads(report.read_text())
        if state.get('status') == 'finished' and state.get('quantity', 0) >= 200:
            print('Legion entry trophies already prepared.', flush=True)
            return
    for proc in Path('/proc').glob('[0-9]*'):
        try:
            if (proc/'comm').read_text().strip() != 'Skua': continue
            if (proc/'stat').read_text().rsplit(') ', 1)[1].split()[0] in ('Z', 'X'): continue
            args = (proc/'cmdline').read_bytes().split(b'\0')
            if b'-u' in args and args[args.index(b'-u')+1].decode().casefold() == ACCOUNT:
                raise RuntimeError('Rafael is already running; refusing duplicate login.')
        except (OSError, IndexError, UnicodeError):
            continue
    profiles = json.loads((CONFIG/'Skua.settings.json').read_text())['manager']['ManagedAccounts']
    with (CONFIG/'logs/rafaelxbr999_legion_trophies.log').open('a') as output:
        proc = bounded_launch(['/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua',
            '-u', ACCOUNT, '-p', profiles[ACCOUNT]['Password'], '-s', 'Twig',
            '--run-script', str(Path(__file__).with_name('LegionEntryTrophies.cs')), '--auto-close'],
            stdout=output, stderr=output)
        print('Legion trophy farm started.', flush=True)
        code = proc.wait()
    state = json.loads(report.read_text()) if report.exists() else {}
    if code or state.get('status') != 'finished' or state.get('quantity', 0) < 200:
        raise RuntimeError('Trophy farm did not confirm 200; inspect the scoped report/log.')

if __name__ == '__main__': main()
