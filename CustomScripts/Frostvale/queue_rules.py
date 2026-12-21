"""Pure scheduling rules for the bounded Frostvale account queue."""
import datetime as dt

TARGETS = ('Northlands Monk', 'Frostval Barbarian', 'Glacial Berserker')


def server_day(stamp=None):
    value = dt.datetime.fromisoformat(stamp) if stamp else dt.datetime.now(dt.timezone.utc)
    return value.astimezone(dt.timezone(dt.timedelta(hours=-5))).date().isoformat()


def preparation_pending(report):
    targets = report.get('preparation_targets')
    return not targets or not all(targets.values())


def campaign_pending(report, preparation=False):
    return not all(report.get('targets', {}).get(n, False) for n in TARGETS) or (preparation and preparation_pending(report))


def next_phase(report, audited_day, today, preparation=False):
    targets = report.get('targets', {})
    if not campaign_pending(report, preparation):
        return None
    if not targets or audited_day != today or (preparation and not report.get('preparation_targets')):
        return 'audit'
    if report.get('status') == 'waiting_daily' and server_day(report.get('observed_at')) == today:
        return None
    resources = report.get('resources', {})
    barbarian_ready = resources.get('Crypto Token', 0) >= 5 or resources.get('Infernal Ice Heart', 0) > 0
    if not targets.get('Northlands Monk', False) or (not targets.get('Frostval Barbarian', False) and barbarian_ready):
        return 'seasonal'
    if not targets.get('Glacial Berserker', False):
        return 'glacial'
    if preparation and any(not owned for name, owned in report.get('preparation_targets', {}).items() if name != 'Lord of Order'):
        return 'preparation'
    return None  # Only daily-gated classes remain: no idle client needed.


def has_slot(live_pids, owned_pids, limit):
    return len(set(live_pids) | set(owned_pids)) < limit


def eligible_helper(report, class_name):
    return all(report.get('targets', {}).get(n, False) for n in TARGETS) and class_name.casefold() in {
        n.casefold() for n in report.get('classes', [])
    }


def candidate_ready(name, live_names, managed_names, credentials_available=True):
    """An occupied or unlaunchable account must not evict a working helper."""
    occupied = {n.casefold() for n in live_names} | {n.casefold() for n in managed_names}
    return bool(credentials_available) and name.casefold() not in occupied
