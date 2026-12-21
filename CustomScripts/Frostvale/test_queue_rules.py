import unittest
from queue_rules import TARGETS, eligible_helper, has_slot, next_phase, server_day, candidate_ready


class QueueRulesTests(unittest.TestCase):
    def report(self, missing=(), tokens=0):
        return {'targets': {n: n not in missing for n in TARGETS}, 'resources': {'Crypto Token': tokens}, 'classes': ['Legion Revenant']}

    def test_daily_blocked_barbarian_does_not_block_glacial(self):
        r = self.report(['Frostval Barbarian', 'Glacial Berserker'], 2)
        self.assertEqual(next_phase(r, '2026-12-15', '2026-12-15'), 'glacial')

    def test_only_daily_blocked_account_stays_closed(self):
        self.assertIsNone(next_phase(self.report(['Frostval Barbarian'], 2), '2026-12-15', '2026-12-15'))

    def test_ready_barbarian_has_seasonal_priority(self):
        self.assertEqual(next_phase(self.report(['Frostval Barbarian', 'Glacial Berserker'], 5), '2026-12-15', '2026-12-15'), 'seasonal')

    def test_missing_monk_is_not_blocked_by_tokens(self):
        self.assertEqual(next_phase(self.report(['Northlands Monk', 'Frostval Barbarian']), '2026-12-15', '2026-12-15'), 'seasonal')

    def test_reset_requires_new_audit_but_finished_accounts_are_skipped(self):
        self.assertEqual(next_phase(self.report(['Frostval Barbarian']), '2026-12-14', '2026-12-15'), 'audit')
        self.assertIsNone(next_phase(self.report(), '2026-12-14', '2026-12-15'))

    def test_external_sessions_and_unobserved_launches_count_toward_cap(self):
        self.assertFalse(has_slot({1, 2, 3, 4, 5}, {4, 5, 6}, 6))
        self.assertTrue(has_slot({1, 2, 3}, {3, 4, 5}, 6))

    def test_helper_must_have_finished_own_targets_and_own_class(self):
        self.assertTrue(eligible_helper(self.report(), 'legion revenant'))
        self.assertFalse(eligible_helper(self.report(['Glacial Berserker']), 'Legion Revenant'))
        self.assertFalse(eligible_helper(self.report(), 'Void Highlord'))

    def test_preparation_is_audited_before_starting(self):
        self.assertEqual(next_phase(self.report(), '2026-12-16', '2026-12-16', True), 'audit')

    def test_pending_gear_runs_while_barbarian_waits_for_tokens(self):
        r = self.report(['Frostval Barbarian'], 2)
        r['preparation_targets'] = {"Archfiend DeathLord": False, "Lord of Order": False}
        self.assertEqual(next_phase(r, '2026-12-16', '2026-12-16', True), 'preparation')

    def test_only_loo_pending_waits_for_next_daily(self):
        r = self.report()
        r['preparation_targets'] = {"Archfiend DeathLord": True, "Lord of Order": False}
        self.assertIsNone(next_phase(r, '2026-12-16', '2026-12-16', True))
        self.assertEqual(next_phase(r, '2026-12-15', '2026-12-16', True), 'audit')

    def test_finished_preparation_does_not_keep_client_online(self):
        r = self.report()
        r['preparation_targets'] = {"Archfiend DeathLord": True, "Lord of Order": True}
        self.assertIsNone(next_phase(r, '2026-12-15', '2026-12-16', True))

    def test_external_account_audit_cannot_preempt_support(self):
        report = self.report()
        report['preparation_targets'] = None  # A changed plan makes the old report require an audit.
        self.assertEqual(next_phase(report, '2026-12-20', '2026-12-20', True), 'audit')
        self.assertFalse(candidate_ready('rafaelxbr999', {'RAFAELXBR999'}, {'rafaelx99'}))
        self.assertFalse(has_slot(set(range(6)), set(), 6))

    def test_managed_launch_not_yet_visible_is_not_a_candidate(self):
        self.assertFalse(candidate_ready('Blinxiie', set(), {'blinxiie'}))

    def test_missing_credentials_cannot_evict_support(self):
        self.assertFalse(candidate_ready('offline-alt', set(), set(), False))
        self.assertTrue(candidate_ready('offline-alt', {'other-alt'}, set(), True))

    def test_daily_blocked_forge_waits_without_reopening_same_day(self):
        r = self.report()
        r['preparation_targets'] = {'Valiance': False}
        r['status'] = 'waiting_daily'
        r['observed_at'] = '2026-12-21T16:00:00+00:00'
        self.assertIsNone(next_phase(r, '2026-12-21', '2026-12-21', True))
        self.assertEqual(next_phase(r, '2026-12-21', '2026-12-22', True), 'audit')
        r['preparation_targets'] = None
        self.assertEqual(next_phase(r, '2026-12-21', '2026-12-21', True), 'audit')

    def test_server_date_boundary(self):
        self.assertEqual(server_day('2026-12-15T04:59:00+00:00'), '2026-12-14')
        self.assertEqual(server_day('2026-12-15T05:01:00+00:00'), '2026-12-15')


if __name__ == '__main__':
    unittest.main()
