import datetime as dt
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from unittest.mock import MagicMock

import run_bengt_support as support


class SupportRecoveryTests(unittest.TestCase):
    def test_existing_credential_profile_convention(self):
        fallback = {'Password': 'dummy'}
        direct = {'Password': 'other-dummy'}
        self.assertIs(support.leader_profile({'MrPresident BR': fallback}), fallback)
        self.assertIs(support.leader_profile({'MrPresident BR': fallback, 'bengt of worlds': direct}), direct)

    def test_stale_completion_does_not_release_helpers(self):
        now = dt.datetime.now(dt.timezone.utc)
        self.assertFalse(support.fresh({'observed_at': (now - dt.timedelta(seconds=1)).isoformat()}, now))
        self.assertTrue(support.fresh({'observed_at': now.isoformat()}, now))
        self.assertFalse(support.fresh({}, now))

    def test_startup_failure_restores_queue_and_interrupted_attempt(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'member_state').mkdir()
            (root / 'logs').mkdir()
            queue = root / 'frostvale_state'
            queue.mkdir()
            (queue / 'runner-state.json').write_text('{"jobs":[{"account":"alt","phase":"preparation","leader":null}]}')
            (queue / 'runner-attempts.state').write_text('{"alt|preparation":{"count":2}}')
            accounts = {name: {'Password': 'dummy'} for name, _ in support.TEAM}
            (root / 'Skua.settings.json').write_text(support.json.dumps({'manager': {'ManagedAccounts': accounts}}))
            with patch.object(support, 'CONFIG', root), patch.object(support, 'STATE', root / 'member_state'), \
                    patch.object(support, 'unit') as unit, patch.object(support.signal, 'signal'), \
                    patch.object(support, 'bounded_launch', side_effect=OSError('simulated launch failure')):
                with self.assertRaises(OSError):
                    support.main()
            self.assertEqual(unit.call_args.args, ('start', 'skua-frostvale.service'))
            self.assertEqual(support.read(queue / 'runner-attempts.state')['alt|preparation']['count'], 1)

    def test_completion_retires_team_before_resuming_lich_and_farms(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            state = root / 'member_state'
            (state / 'support').mkdir(parents=True)
            (root / 'logs').mkdir()
            queue = root / 'frostvale_state'
            queue.mkdir()
            accounts = {name: {'Password': 'dummy'} for name, _ in support.TEAM}
            (root / 'Skua.settings.json').write_text(support.json.dumps({'manager': {'ManagedAccounts': accounts}}))
            for name, _ in support.TEAM:
                slug = ''.join(c if c.isalnum() else '_' for c in name.lower())
                (state / 'support' / (slug + '.json')).write_text('{"map":"moreskulls","cell":"r2"}')
            (state / 'moreskulls.json').write_text('{"status":"finished","pristine":66}')
            events = []
            processes = [MagicMock() for _ in range(len(support.TEAM) + 1)]
            for process in processes:
                process.poll.return_value = None
            with patch.object(support, 'CONFIG', root), patch.object(support, 'STATE', state), \
                    patch.object(support, 'bounded_launch', side_effect=processes), \
                    patch.object(support, 'fresh', return_value=True), \
                    patch.object(support.time, 'sleep'), patch.object(support.signal, 'signal'), \
                    patch.object(support, 'stop_group', side_effect=lambda proc: events.append(('retire', proc))), \
                    patch.object(support, 'unit', side_effect=lambda *args: events.append(args)):
                self.assertEqual(support.main(), 0)
            retired = [event[1] for event in events if event[0] == 'retire']
            self.assertCountEqual(retired, processes)
            last_retirement = max(i for i, event in enumerate(events) if event[0] == 'retire')
            self.assertLess(last_retirement, events.index(('start', 'skua-bengt-progression.service')))
            self.assertEqual(events[-1], ('start', 'skua-frostvale.service'))


if __name__ == '__main__':
    unittest.main()
