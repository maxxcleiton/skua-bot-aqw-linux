"""Exercise a real scheduler iteration without launching any game client."""
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import run_frostvale as runner

class ControllerIterationTest(unittest.TestCase):
    def test_external_account_does_not_restart_support_or_break_loop(self):
        with tempfile.TemporaryDirectory() as directory:
            state = Path(directory)
            report = {'targets': {'Northlands Monk': False}}
            settings = {'manager': {'ManagedAccounts': {'external-alt': {'Password': 'test-placeholder'}}}}
            with patch.multiple(runner, STATE=state, audits_path=state/'audits', audits={}, jobs={},
                                ROSTER=['external-alt'], PREPARATION=set(), GEAR_AUDITS=set(), last_launch=0.0), \
                 patch.object(runner, 'refresh_options'), \
                 patch.object(runner, 'report', return_value=report), \
                 patch.object(runner, 'active_sessions', return_value={1: {'external-alt'}}), \
                 patch.object(runner, 'publish_state'), \
                 patch.object(runner.fcntl, 'flock', side_effect=lambda handle, flags: self.addCleanup(handle.close)), \
                 patch.object(runner, 'load', return_value=settings), \
                 patch.object(runner, 'launch') as launch, \
                 patch.object(runner, 'close_group') as close, \
                 patch.object(runner.signal, 'signal'), \
                 patch.object(runner.sys, 'argv', ['run_frostvale.py']), \
                 patch.object(runner.time, 'sleep', side_effect=StopIteration):
                with self.assertRaises(StopIteration):
                    runner.main()
                launch.assert_not_called()
                close.assert_not_called()

if __name__ == '__main__': unittest.main()
