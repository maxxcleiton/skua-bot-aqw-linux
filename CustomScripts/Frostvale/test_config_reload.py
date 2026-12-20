"""Queue additions become visible without closing an active farm."""
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import run_frostvale as runner

class ConfigReloadTest(unittest.TestCase):
    def test_new_target_applies_and_partial_write_preserves_valid_queue(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            path = root / 'scheduler.json'
            path.write_text(json.dumps({'preparation_accounts': ['Alt'],
                'preparation_targets': {'Alt': ['Vainglory']}, 'max_online': 99, 'max_farms': 8}))
            with patch.multiple(runner, ROOT=root, OPTIONS={}, PREPARATION=set(), GEAR_AUDITS=set(),
                                MAX_ONLINE=6, MAX_FARMS=3, _options_mtime=None), \
                 patch.object(runner, 'close_group') as close, \
                 patch.object(runner, 'launch') as launch:
                runner.refresh_options()
                self.assertIn('alt', runner.PREPARATION)
                self.assertEqual(runner.OPTIONS['preparation_targets']['Alt'], ['Vainglory'])
                self.assertEqual((runner.MAX_ONLINE, runner.MAX_FARMS), (6, 6))
                valid = runner.OPTIONS
                for contents in ['{', '{"preparation_targets": []}', '{"preparation_accounts": 9}']:
                    path.write_text(contents)
                    runner.refresh_options()
                    self.assertIs(runner.OPTIONS, valid)
                close.assert_not_called()
                launch.assert_not_called()

if __name__ == '__main__': unittest.main()
