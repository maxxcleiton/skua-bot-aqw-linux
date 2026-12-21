#!/usr/bin/env python3
"""Import sanitized live winter reports into the versioned account control."""
import datetime as dt
import fcntl
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent
CONTROL = ROOT.parent / 'Accounts'
LIVE = Path.home() / '.config/Skua/frostvale_state'
ROSTER = json.loads((ROOT / 'roster.json').read_text())
SCHEDULER = json.loads((ROOT / 'scheduler.json').read_text())
KEYS = {'Northlands Monk': 'northlands', 'Frostval Barbarian': 'frostval', 'Glacial Berserker': 'glacial'}


def write(path, text):
    temp = path.with_suffix(path.suffix + '.tmp')
    temp.write_text(text)
    temp.replace(path)


def update():
    state_path = CONTROL / 'accounts-state.json'
    state = json.loads(state_path.read_text())
    accounts = {a['name'].casefold(): a for a in state['accounts']}
    now = dt.datetime.now(dt.timezone(dt.timedelta(hours=-3))).isoformat()
    audited = []
    for path in sorted(LIVE.glob('*.json')):
        report = json.loads(path.read_text())
        account = accounts.get(report.get('account', '').casefold())
        if not account:
            continue
        source = {'type': 'frostvale_audit', 'path': str(path), 'observed_at': report['observed_at'], 'scope': 'Inventário e banco carregados pelo script'}
        classes = {n.casefold() for n in report['classes']}
        for key in state['standard']['class_keys']:
            entry = account['items'][key]
            owned = entry['name'].casefold() in classes
            entry['status'] = 'confirmado' if owned else 'faltante_confirmado'
            entry['source'] = source
            if owned:
                entry['evidence'] = {'name': entry['name'], 'category': 'Class', 'location': 'Inventário/banco', 'source': source}
            else:
                entry.pop('evidence', None)
        for entry in account['items'].values():
            preparation = dict(report.get('preparation_targets') or {})
            preparation.update((report.get('equipment_audit') or {}).get('gear', {}))
            if entry['name'] not in preparation:
                continue
            owned = preparation[entry['name']]
            entry['status'] = 'confirmado' if owned else 'faltante_confirmado'
            entry['source'] = source
            if owned:
                entry['evidence'] = {'name': entry['name'], 'location': 'Inventário/banco', 'source': source}
            else:
                entry.pop('evidence', None)
        account['level'] = {'value': report['level'], 'status': 'confirmado', 'source': source}
        account['winter_progress'] = report
        account['access']['credentials_validated_this_task'] = True
        account['access']['no_login_attempted'] = False
        account['next_actions'] = ['Army pausado por solicitação de 15/12/2026; priorizar a campanha Frostvale.']
        missing = [name for name, own in report['targets'].items() if not own]
        account['next_actions'] += ['Obter ' + name + ' na fila Frostvale.' for name in missing]
        if not missing:
            account['next_actions'].append('As três classes-alvo já estão prontas; não refarmar.')
        if not report['targets'].get('Frostval Barbarian', False) and not report['resources'].get('Infernal Ice Heart', 0):
            tokens = report['resources'].get('Crypto Token', 0)
            account['next_actions'].append(f'Crypto Tokens: {tokens}/5 observados; fazer a diária até liberar Frostval Barbarian.')
        if account['name'].casefold() == 'rafaelx99' and report['level'] >= 100:
            account['current_request']['status'] = 'Meta de nível 100 concluída; confirmado na conferência de 15/12/2026. Prioridade atual: Frostvale.'
        preparation = report.get('preparation_targets') or {}
        if preparation:
            account['preparation_progress'] = preparation
            account['next_actions'] += ['Preparação autorizada: obter ' + name + '.' for name, owned in preparation.items() if not owned]
        if report.get('equipment_audit'):
            account['equipment_audit'] = report['equipment_audit']
        audited.append(account['name'])
    state['credentials_to_validate'] = [name for name in state.get('credentials_to_validate', []) if name not in audited]
    state['schema_version'] = 2
    instruction = 'Frostvale: ler os relatórios locais em ~/.config/Skua/frostvale_state; importar com CustomScripts/Frostvale/update_control.py. faltante_confirmado indica ausência na conferência de inventário e banco, na data registrada.'
    if instruction not in state['instructions_for_future_updates']:
        state['instructions_for_future_updates'].append(instruction)
    state['updated_at'] = now
    state['active_campaign'] = {'name': 'Frostvale', 'started_at': '2026-12-15', 'army_status': 'pausado e supervisor desativado até nova solicitação', 'targets': list(KEYS), 'queue_service': 'skua-frostvale.service', 'max_online': SCHEDULER['max_online'], 'max_farms': SCHEDULER['max_farms'], 'helpers': SCHEDULER['helpers'], 'runner_status': str(LIVE / 'runner-state.json'), 'audited_accounts': audited, 'remaining': {a['name']: [n for n, owned in a['winter_progress']['targets'].items() if not owned] for a in accounts.values() if a.get('winter_progress')}, 'live_reports': str(LIVE), 'no_access': state['credentials_to_prepare'], 'credentials_pending_validation': state.get('credentials_to_validate', []), 'roster': ROSTER, 'reserve_without_access': ['Kreitus'], 'bengt': 'Já possui as três nos registros; sessão manual preservada.'}
    state['active_campaign']['preparation_accounts'] = SCHEDULER.get('preparation_accounts', [])
    state['active_campaign']['preparation_targets'] = SCHEDULER.get('preparation_targets', {})
    state['active_campaign']['gear_audit_accounts'] = SCHEDULER.get('gear_audit_accounts', [])
    write(state_path, json.dumps(state, ensure_ascii=False, indent=2) + '\n')
    lines = ['FROSTVALE — CONTROLE ATUAL DAS CONTAS', 'Atualizado: ' + dt.datetime.fromisoformat(now).strftime('%d/%m/%Y %Hh%M') + ' (Maceió)', '', 'Army/NSoD pausado; supervisor do Army desativado.', f"Fila: até {SCHEDULER['max_online']} contas online, com até {SCHEDULER['max_farms']} farms e ajudantes Butler. Inventário e banco conferidos antes de farmar.", 'Prioridade: Northlands Monk e Frostval Barbarian, depois Glacial Berserker.', 'Quando faltar Crypto Token, continuar após o reset diário do servidor.', 'Relatórios mais recentes: ' + str(LIVE), '']
    for name in ROSTER:
        account = accounts[name.casefold()]
        report = account.get('winter_progress')
        if report:
            targets = ' | '.join(n + ': ' + ('TEM' if report['targets'].get(n) else 'FALTA') for n in KEYS)
            phase = {'audit': 'conferência', 'seasonal': 'classes sazonais', 'glacial': 'Glacial Berserker'}.get(report['phase'], report['phase'])
            status = {'running': 'em execução', 'finished': 'etapa concluída', 'interrupted': 'interrompido', 'failed': 'falhou', 'waiting_daily': 'aguardando diária'}.get(report['status'], report['status'])
            observed = dt.datetime.fromisoformat(report['observed_at']).astimezone(dt.timezone(dt.timedelta(hours=-3))).strftime('%d/%m/%Y %Hh%M')
            lines += [name + f" — nível {report['level']} — {phase}: {status}", targets, 'Crypto Token: ' + str(report['resources'].get('Crypto Token', 0)) + ' | conferido em ' + observed, '']
            if report.get('preparation_targets'):
                lines += ['Preparação: ' + ' | '.join(n + ': ' + ('TEM' if owned else 'FALTA') for n, owned in report['preparation_targets'].items()), '']
            if report.get('equipment_audit'):
                audit = report['equipment_audit']
                lines += ['Equipamentos: ' + ' | '.join(n + ': ' + ('TEM' if owned else 'FALTA') for n, owned in audit['gear'].items()), 'Forge desbloqueados: ' + (', '.join(n for n, owned in audit['forge'].items() if owned) or 'nenhum dos conferidos'), 'Forge pendentes: ' + (', '.join(n for n, owned in audit['forge'].items() if not owned) or 'nenhum dos conferidos'), '']
        else:
            lines += [name + ' — aguardando conferência na fila.', '']
    lines += ['Bengt of worlds: três classes já registradas como obtidas; sessão manual preservada.', ('Sem perfis/acesso: ' + ', '.join(state['credentials_to_prepare']) + '.') if state['credentials_to_prepare'] else 'Todos os perfis da campanha estão configurados localmente.', 'Acessos novos a validar: ' + (', '.join(state.get('credentials_to_validate', [])) or 'nenhum pendente') + '.', 'Kreitus: reserva sem perfil/auditoria; não tentamos login.', '', 'Os dados acima são fotografias datadas. A fila continua em background.', 'Frost SpiritReaver é permanente e fica fora da prioridade sazonal.', 'Cryomancer: diária extra quando a história já estiver disponível.', 'Prismatic ClawSuit: member/presentes; não incluída na fila gratuita das alts.', '']
    summary = '\n'.join(lines)
    write(ROOT / 'FROSTVALE_CONTAS.txt', summary)
    text_path = CONTROL / 'CONTROLE_CONTAS.txt'
    old = text_path.read_text()
    marker = '===== CONTROLE ANTERIOR / HISTÓRICO DATADO =====\n'
    if marker in old:
        old = old.split(marker, 1)[1]
    write(text_path, summary + '\n' + marker + old)
    print('Updated winter account control:', ', '.join(audited))


def main():
    LIVE.mkdir(exist_ok=True)
    with (LIVE / 'control-export.lock').open('a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        update()


if __name__ == '__main__':
    main()
