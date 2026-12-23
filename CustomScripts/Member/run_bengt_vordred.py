#!/usr/bin/env python3
"""Launch BengtVordred.cs safely using local Skua credentials and shared session slots."""

import json
import os
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path('/home/max/Skua-Linux/CustomScripts')))
from session_slots import launch_when_available, live_accounts

CONFIG = Path.home() / '.config' / 'Skua'
BIN = '/home/max/Skua-Linux/Skua.Linux/bin/Debug/net10.0/Skua'
SCRIPT = Path('/home/max/Skua-Linux/CustomScripts/Member/BengtVordred.cs')
LOG = CONFIG / 'logs' / 'bengt_vordred.log'


def main() -> int:
    if 'bengt of worlds' in live_accounts():
        print('Bengt is already online; refusing duplicate login.', flush=True)
        return 1
    settings = json.loads((CONFIG / 'Skua.settings.json').read_text(encoding='utf-8'))
    accounts = settings['manager']['ManagedAccounts']
    profile = accounts.get('bengt of worlds') or accounts.get('Bengt of Worlds') or accounts['MrPresident BR']
    env = os.environ.copy()
    env['DOTNET_ROOT'] = str(Path.home() / '.dotnet')
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open('a') as output:
        proc = launch_when_available(
            [BIN, '-u', 'bengt of worlds', '-p', profile['Password'],
             '-s', 'Twig', '--run-script', str(SCRIPT), '--auto-close'],
            cwd='/home/max/Skua-Linux', env=env, stdout=output, stderr=output, start_new_session=True,
        )
        return proc.wait()


if __name__ == '__main__':
    raise SystemExit(main())
