import datetime as dt
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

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


if __name__ == '__main__':
    unittest.main()
