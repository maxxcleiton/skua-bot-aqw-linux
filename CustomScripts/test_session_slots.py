"""Exercise the shared lock with real child processes, without launching game clients."""
import concurrent.futures
import os
import subprocess
from pathlib import Path
import tempfile
import threading
import unittest
from session_slots import bounded_launch, SlotsFull


class SharedSlotsTests(unittest.TestCase):
    def test_concurrent_launches_cannot_both_take_last_slot(self):
        with tempfile.TemporaryDirectory() as temp:
            executable = Path(temp) / 'SkuaSlotTest'
            executable.symlink_to('/bin/sleep')
            barrier = threading.Barrier(2)
            def attempt():
                barrier.wait()
                try:
                    return bounded_launch([str(executable), '30'], limit=1,
                        process_name='SkuaSlotTest', lock_path=Path(temp) / 'launch.lock')
                except SlotsFull:
                    return None
            children = []
            try:
                with concurrent.futures.ThreadPoolExecutor(2) as pool:
                    children = list(pool.map(lambda _: attempt(), range(2)))
                self.assertEqual(sum(p is not None for p in children), 1)
            finally:
                for child in children:
                    if child is not None:
                        child.terminate()
                        child.wait(timeout=3)

    def test_exited_child_awaiting_reap_does_not_block_replacement(self):
        with tempfile.TemporaryDirectory() as temp:
            executable = Path(temp) / 'SkuaSlotTest'
            executable.symlink_to('/bin/sleep')
            old = subprocess.Popen([str(executable), '30'])
            replacement = None
            try:
                old.terminate()
                os.waitid(os.P_PID, old.pid, os.WEXITED | os.WNOWAIT)
                replacement = bounded_launch([str(executable), '30'], limit=1,
                    process_name='SkuaSlotTest', lock_path=Path(temp) / 'launch.lock')
                self.assertIsNotNone(replacement)
            finally:
                old.wait(timeout=3)
                if replacement is not None:
                    replacement.terminate()
                    replacement.wait(timeout=3)

    def test_configuration_cannot_raise_limit_above_six(self):
        with self.assertRaises(ValueError):
            bounded_launch(['/bin/true'], limit=7)


if __name__ == '__main__':
    unittest.main()
