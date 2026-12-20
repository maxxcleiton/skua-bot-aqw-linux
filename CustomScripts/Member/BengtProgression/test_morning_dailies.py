import datetime as dt
import unittest
from run_morning_dailies import daily_done, same_server_day, progression_pending

class MorningRulesTests(unittest.TestCase):
    now = dt.datetime.fromisoformat('2026-12-20T11:00:00+00:00')
    def report(self, phase='nulgath', status='running', stamp='2026-12-20T10:00:00+00:00'):
        return dict(phase=phase, status=status, observed_at=stamp)
    def test_only_a_completed_daily_handoff_counts(self):
        self.assertTrue(daily_done(self.report(), self.now))
        self.assertTrue(daily_done(self.report('all_dailies', 'finished'), self.now))
        for phase, status in [('starting_dailies','running'), ('all_dailies','running'), ('routine','failed'), ('nulgath','interrupted')]:
            self.assertFalse(daily_done(self.report(phase,status), self.now))
    def test_yesterday_does_not_skip_today(self):
        self.assertFalse(daily_done(self.report(stamp='2026-12-19T11:00:00+00:00'), self.now))
    def test_reset_boundary_is_not_local_midnight(self):
        after = dt.datetime.fromisoformat('2026-12-20T05:01:00+00:00')
        self.assertFalse(daily_done(self.report(stamp='2026-12-20T04:59:00+00:00'), after))
    def test_server_timezone_observes_summer_time(self):
        after = dt.datetime.fromisoformat('2027-07-20T04:01:00+00:00')
        self.assertTrue(same_server_day(self.report(stamp='2027-07-20T04:00:00+00:00'), after))
        self.assertFalse(same_server_day(self.report(stamp='2027-07-20T03:59:00+00:00'), after))
    def test_missing_report_never_claims_completion(self):
        self.assertFalse(daily_done({}, self.now))
        self.assertFalse(progression_pending({}))
    def test_finite_class_queue_completion(self):
        self.assertFalse(progression_pending(dict(phase='complete', status='finished')))
        self.assertTrue(progression_pending(dict(phase='lich', status='running')))

if __name__ == '__main__': unittest.main()
