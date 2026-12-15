FROSTVALE — CAMPANHA DE CLASSES (15/12/2026)

Prioridade: Northlands Monk e Frostval Barbarian; depois Glacial Berserker.
São os três alvos do padrão de inverno já definido para as contas.
Cryomancer recebe a diária como preparação extra quando a história já estiver desbloqueada.
Frost SpiritReaver não foi colocado na fila principal: é permanente e não deve atrasar os sazonais.
Prismatic ClawSuit depende de membership e disponibilidade dos presentes; não está incluída na fila gratuita das alts.

Contas com perfil local (12):
Blinxiie, Max Cleiton, CorsairMarineer, Ashanyaa, Anonymous3301, rafaelxbr999,
rafaelx99, Little_mett, The Borges Warrion, LeesDragon Prime, Bella of Worlds, MrPresident BR.
A lista pública fica em roster.json. Novos perfis são validados pela primeira conferência na fila.
Bengt já possui as três classes nos registros e sua sessão manual foi preservada.
Kreitus continua como reserva sem perfil/auditoria e não foi incluída.

Execução:
1. Até 6 sessões ao mesmo tempo, incluindo contas manuais abertas fora da fila.
   Configuração em scheduler.json: até 3 beneficiárias farmando e até 3 ajudantes.
   Diárias podem ocupar as 6 vagas; ajudantes cedem lugar a diárias prioritárias.
   Conferir inventário E banco antes de farmar.
2. Cada conta segue independentemente para a próxima tarefa disponível.
   Priorizar sazonais prontas e fazer Glacial enquanto o Barbarian aguarda tokens.
3. Depois fazer Glacial Berserker em quem ainda não tiver.
4. Se houver pendências, repetir após o reset diário do servidor, verificando às 06h05 UTC
   (03h05 de Maceió). Não é meia-noite UTC. Ao completar os três alvos em todas, a fila encerra.
5. Os ajudantes usam Butler V4, acompanham uma beneficiária e fecham quando ela termina.
   Não refarmar classes já obtidas nem manter clientes ociosos aguardando reset.
6. O supervisor do Army foi desativado; não retomar NSoD sem nova solicitação.

O serviço skua-frostvale.service retoma a fila após reinício do PC.
Parar: systemctl --user stop skua-frostvale.service
Consultar: python3 /home/max/Skua-Linux/CustomScripts/Frostvale/run_frostvale.py --status
Logs: journalctl --user -u skua-frostvale.service
Relatórios atuais: /home/max/.config/Skua/frostvale_state/*.json
Logs por conta: /home/max/.config/Skua/logs/frostvale_<conta>.log
Os relatórios guardam classes, estoques e estado do job, nunca senhas.
As credenciais são lidas somente da configuração local do Skua.

Scripts-base preservados em CustomScripts/Farm/RafaelClasses/ (SOURCES.txt nessa pasta).
A campanha inclui esses scripts sem sobrescrever os scripts oficiais.
Somente classes que faltam são farmadas; o banco é conferido antes.
Não compra classes por ACs nem membership.

Referências:
Frost SpiritReaver permanente (oficial): https://www.aq.com/gamedesignnotes/frostspiritreaverclass-8234
Diárias: reset à meia-noite do servidor: https://www.aq.com/gamedesignnotes/aqw-22mar23-wednesdayupdates-9134
Horário EST do servidor (oficial): https://www.aq.com/gamedesignnotes/aqw-24mar23-malgorultraboss-9135
Prismatic ClawSuit (member): https://aqwwiki.wikidot.com/prismatic-clawsuit-class
