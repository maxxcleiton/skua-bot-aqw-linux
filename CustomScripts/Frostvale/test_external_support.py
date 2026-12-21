"""Explicit external leaders receive one owned helper, tied to their live PID."""
import time
import tempfile
from pathlib import Path
import unittest
from types import SimpleNamespace
from unittest.mock import patch
import run_frostvale as runner

class ExternalSupportTest(unittest.TestCase):
    def test_launch_uses_live_leader_port_and_pid(self):
        config = {'external_support': [{'leader': 'outside', 'account': 'support', 'class': 'Legion Revenant'}]}
        with patch.multiple(runner, OPTIONS=config, jobs={}, retry_after={}), \
             patch.object(runner, 'eligible_helper', return_value=True), \
             patch.object(runner, 'report', return_value={}), \
             patch.object(runner, 'leader_port', return_value=1313), \
             patch.object(runner, 'launch', return_value=True) as launch:
            self.assertFalse(runner.external_support({}))
            self.assertTrue(runner.external_support({77: {'outside'}}))
            launch.assert_called_once_with('support', 'helper', {77: {'outside'}},
                                          'outside', 'Legion Revenant', 1313, leader_pid=77)

    def test_existing_support_prevents_duplicates(self):
        config = {'external_support': [{'leader': 'outside', 'account': 'support', 'class': 'Legion Revenant'}]}
        with patch.multiple(runner, OPTIONS=config, jobs={'support': SimpleNamespace(parent='outside')}, retry_after={}), \
             patch.object(runner, 'launch') as launch:
            self.assertFalse(runner.external_support({77: {'outside'}}))
            launch.assert_not_called()

    def test_live_external_parent_keeps_helper_in_real_loop(self):
        with tempfile.TemporaryDirectory() as directory:
            state = Path(directory)
            helper = SimpleNamespace(name='support', phase='helper', parent='outside',
                                     proc=SimpleNamespace(pid=88, poll=lambda: None))
            with patch.multiple(runner, STATE=state, audits_path=state/'audits', audits={},
                    jobs={'support': helper}, ROSTER=['outside'], PREPARATION=set(),
                    GEAR_AUDITS=set(), last_launch=time.monotonic()), \
                 patch.object(runner, 'refresh_options'), \
                 patch.object(runner, 'report', return_value={}), \
                 patch.object(runner, 'active_sessions', return_value={77: {'outside'}, 88: {'support'}}), \
                 patch.object(runner, 'publish_state'), \
                 patch.object(runner.fcntl, 'flock', side_effect=lambda h, flags: self.addCleanup(h.close)), \
                 patch.object(runner.signal, 'signal'), \
                 patch.object(runner.sys, 'argv', ['run_frostvale.py']), \
                 patch.object(runner, 'finish') as finish, \
                 patch.object(runner.time, 'sleep', side_effect=StopIteration):
                with self.assertRaises(StopIteration):
                    runner.main()
                finish.assert_not_called()

if __name__ == '__main__': unittest.main()
