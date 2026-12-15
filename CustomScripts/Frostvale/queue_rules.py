"""Pure scheduling rules for the bounded Frostvale account queue."""
import datetime as dt

TARGETS = ('Northlands Monk', 'Frostval Barbarian', 'Glacial Berserker')


def server_day(stamp=None):
    value = dt.datetime.fromisoformat(stamp) if stamp else dt.datetime.now(dt.timezone.utc)
    return value.astimezone(dt.timezone(dt.timedelta(hours=-5))).date().isoformat()


def next_phase(report, audited_day, today):
    targets = report.get('targets', {})
    if all(targets.get(name, False) for name in TARGETS):
        return None
    if not targets or audited_day != today:
        return 'audit'
    resources = report.get('resources', {})
    barbarian_ready = resources.get('Crypto Token', 0) >= 5 or resources.get('Infernal Ice Heart', 0) > 0
    if not targets.get('Northlands Monk', False) or (not targets.get('Frostval Barbarian', False) and barbarian_ready):
        return 'seasonal'
    if not targets.get('Glacial Berserker', False):
        return 'glacial'
    return None  # Only missing a daily-gated class: no idle client needed.


def has_slot(live_pids, owned_pids, limit):
    return len(set(live_pids) | set(owned_pids)) < limit


def eligible_helper(report, class_name):
    return all(report.get('targets', {}).get(n, False) for n in TARGETS) and class_name.casefold() in {
        n.casefold() for n in report.get('classes', [])
    }
