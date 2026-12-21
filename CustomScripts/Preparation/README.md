# Preparação das alts

A fila `skua-frostvale.service` usa `Frostvale/scheduler.json` para definir os
alvos por conta. Confere inventário e banco antes de iniciar cada etapa, fecha a
sessão ao concluir uma etapa e preserva os checkpoints dos scripts originais.

Configuração de 18/12/2026:
- LeesDragon Prime e Anonymous3301: ArchPaladin.
- Max Cleiton e CorsairMarineer: ArchPaladin → Dragon of Time.
- Rafaels: kit anterior → LoO diária → Legion Revenant. LoO não bloqueia o farm
  de LR entre diárias. A entrada na Legion (quest 793) precisa estar concluída;
  o wrapper não compra a entrada com AC automaticamente.
- Blinxiie, Bella of Worlds, The Borges Warrion e Little_mett: auditoria de
  equipamentos/Forge, sem iniciar automaticamente um farm completo de Forge.

O wrapper próprio está neste diretório e não depende de editar sua cópia no
repositório oficial. Classes de apoio existentes continuam em `vendor/`.
Dragon of Time e CoreLR são dependências oficiais instaladas em
`~/.config/Skua/Scripts/Other/Classes/DragonOfTime.cs` e
`~/.config/Skua/Scripts/Legion/Revenant/CoreLR.cs`; includes transitivos precisam
estar instalados. Não substituir os Core locais durante uma instalação seletiva.

`SKUA_PREPARATION_TARGETS` contém o array JSON dos alvos daquela sessão.
Relatórios ficam em `~/.config/Skua/frostvale_state/`; `update_control.py` gera
JSON e TXT versionados para consulta/OneDrive. Ausência só é confirmada após
carregar o banco. A auditoria Forge registra quests concluídas e não inicia
compras nem desbloqueios.

## Limite de clientes

`scheduler.json`: no máximo 6 clientes no total, com até 4 farms principais.
Ajudantes e Bengt contam no mesmo teto. `CustomScripts/session_slots.py` usa
um lock compartilhado e conta processos vivos antes de abrir cada cliente.
Os launchers Frostvale, BengtProgression e Nation usam essa trava. Um slot é
reservado durante as transições do controlador member da Bengt, inclusive
quando sua versão anterior já estava rodando ao instalar a trava.
Aberturas manuais fora desses launchers não são interceptadas; a fila conta
essas sessões antes das próximas aberturas e cede ajudantes se necessário.

Verificação: `python3 -m unittest discover -s CustomScripts/Frostvale` e
`python3 -m unittest discover -s CustomScripts -p test_session_slots.py`.
O segundo teste disputa a última vaga entre duas threads com processos de
teste, sem abrir contas reais.

## Reposição das vagas — 19/12/2026

Blinxiie, Bella of Worlds e The Borges Warrion têm prioridade na rota Forge
Helm → Vim → Examen → Anima → Pneuma → Forge Cape → Absolution. Depois entram
Max Cleiton, CorsairMarineer, LeesDragon Prime e Anonymous3301, reaproveitando
cada desbloqueio já concluído. Quatro farms principais + Bengt + apoio da
Rafael totalizam seis. As demais contas aguardam vaga e os helpers cedem a
vez às diárias. Quando faltar trabalho autorizado, não manter clientes ociosos.

AltForgePreparation.cs contém essas sete etapas e Vainglory, adaptadas do fonte
oficial UnlockForgeEnhancements.cs instalado. Usa quests concluídas como
checkpoints (não procura enhancements como se fossem itens no banco). Sobe
Blacksmithing pelo método sem compra de vouchers de gold. Compra/rankeia as
classes básicas comuns exigidas, mantém as classes e não vende variantes raras.
Não aplica helms automaticamente a todas as classes: esta fila desbloqueia as
opções; a escolha de uso continua com o SmartEnhance/script de combate.

## Blacksmithing com entrega explícita — 19/12/2026

A rota Forge usa BlacksmithingPreparation.cs em vez de RegisterQuests para a
reputação: quest 2777 até rank 4, depois 8736 até o alvo solicitado. Cada ciclo
aceita a quest, coleta os materiais e chama Bot.Quests.Complete (função nativa
do jogo). Só avança após QuestTurnedIn ou aumento real de reputação; após duas
tentativas sem confirmação, encerra com erro em vez de repetir sem progresso.
A coleta e a entrega têm cronômetros separados. Estados sanitizados ficam em
~/.config/Skua/blacksmith_state/<conta>.json e logs BLACKSMITH_NATIVE.

Diagnóstico: as respostas ccqr observadas no Max chegavam em 0,2–0,4 segundo.
O aviso antigo usava o tempo desde a última entrega, incluindo a coleta, como
se fosse o tempo continuamente pronto. Por exemplo, Creature Shard foi
recebido às 19:01:16.701 UTC e o pedido saiu às 19:01:17.205 UTC (0,504 s),
seguido de confirmação às 19:01:17.456 UTC. Intervalos longos entre entregas
não demonstram atraso da entrega por si só. O CoreBots global foi preservado;
a rota própria deixa de usar esse watchdog nessa atividade.

Atualização aplicada a uma conta por vez, preservando os outros clientes.
O teto compartilhado ignora processos já encerrados (zumbis) que aguardam
reap do supervisor para permitir a substituição sem exceder seis vivos.

## Auditorias e sessões externas — correção de 20/12/2026

O controlador exclui contas já online (inclusive abertas fora dele), lançamentos
já gerenciados e perfis sem credencial antes de montar os candidatos. Revalida
as sessões imediatamente antes de ceder um ajudante para uma diária. Caso uma
corrida impeça a abertura após ceder a vaga, adia o apoio; não o reabre na mesma
iteração para fechar novamente na seguinte.

Isso corrige o ciclo provocado por um relatório de preparação com alvos
alterados numa conta externa já online: ele exigia auditoria, o controlador
fechava o apoio para liberar vaga, mas não podia abrir a conta duplicada e
reabria o mesmo apoio. O teste de regressão executa uma iteração real do
controlador em estado temporário e exige que nenhum cliente seja aberto ou
fechado nesse cenário.

## Vagas e Vainglory — 20/12/2026

Corsair concluiu Absolution; seu apoio Blinxiie encerrou junto, deixando quatro
clientes. Blinxiie e Bella receberam Vainglory como próximo alvo: nível90,
Blacksmithing9 e Absolution; coleta dos cinco relics via CoreAwe oficial, com
reuso dos materiais existentes. A auditoria confirma a quest8744 antes de
iniciar a coleta. Desbloquear não muda o enhancement equipado automaticamente.

O controlador relê scheduler.json quando o arquivo muda. Novos alvos entram
na próxima decisão de fila, sem fechar sessões ativas; o plano de uma sessão
já iniciada permanece até sua próxima etapa. Arquivos incompletos/inválidos
preservam a última configuração válida. Instalar essa versão exigiu uma única
reconexão dos clientes sob o serviço; sessões externas foram preservadas.

## Apoio a líder externa — 20/12/2026

`external_support` em scheduler.json associa explicitamente Rafaelxbr999 ao
MrPresident BR (Legion Revenant). Antes o controlador só atribuía ajudantes às
suas próprias sessões; uma líder aberta por fora permanecia sem apoio. Agora
resolve o socket da líder viva, abre cada ajudante configurado uma única vez dentro do teto global e
vincula seu encerramento ao PID dessa líder. Não reinicia a líder externa nem
reabre farms concluídos para ocupar vagas. O apoio encerra se a líder sai.

Para Hydra90 da Rafaelxbr999: MrPresident/LR, Blinxiie/LoO,
Anonymous3301/VHL e Bella/ArchPaladin. Junto da líder e Bengt totalizam seis.
MrPresident sozinho chegou à mesma instância, mas morreu; os outros três
foram atribuídos para acrescentar suporte, mitigação e dano. Revalidar a
sobrevivência e o ganho de Epic Hydra Fangs antes de estimar tempo restante.

## Preparação da entrada Legion — 21/12/2026

Max autorizou juntar 200 Combat Trophies na Rafaelxbr999. O alvo é somente o
estoque dos troféus, sem comprar Undead Warrior, gastar AC ou entregar as quests
de entrada. Saldo observado às 11h25: 1004 ACs, abaixo dos 1200 da compra.
Dragon of Time foi obtida/rank10 às 11h15; é a classe escolhida neste farm.

`LegionEntryTrophies.cs` usa CoreFarms.BludrutBrawlBoss com alvo200, reaproveita
itens existentes e verifica o total antes de declarar conclusão. Relatório:
~/.config/Skua/legion_entry_state/rafaelxbr999.json; log:
~/.config/Skua/logs/rafaelxbr999_legion_trophies.log.
O launcher usa credenciais locais, recusa login duplicado e respeita o teto6.
Unit própria skua-rafael-legion-trophies.service; cliente fecha ao terminar.
As associações external_support da força-tarefa DoT foram retiradas para não
levar ajudantes ao PvP. Bengt e a fila de dailies não foram alteradas.

Resultado validado em 21/12 às 12h38: 203/200 Combat Trophies, relatório
finished sem erro; cliente encerrou normalmente após59min de script.
Nenhuma compra/entrega de iniciação executada.

## Nova fila Forge — 21/12/2026

Autorizada por Max: auditar/liberar Forge Helm, Vim, Examen, Anima, Pneuma,
Forge Cape e Absolution nas duas Rafaels; Vainglory em Borges, Max, Corsair,
Lees e Anonymous; Valiance na Blinxiie. Desbloqueios existentes são pulados.
A LR da Rafaelxbr999 sai da fila executável enquanto falta entrada Legion;
continua pendência no planejamento. Sem compras de entrada com AC. LoO diária
continua no plano dela. DoT rank10 passou à frente de Glacial na escolha de
solo quando a conta possui DoT e não tem VDK/VHL. Bengt permanece em Lich.

Valiance foi adaptada do método HerosValiance instalado, incluindo somente
Fire Champion's Armor, DoT, Eternal Drakath, LoO e os materiais exigidos.
Blacksmithing usa a rota própria de entrega confirmada até rank10. O fonte
original e seus Cores não foram substituídos. A auditoria de preparação usa a
quest8741 como prova. Dage's Scroll Fragment entra na diária da Blinxiie se
Valiance/armadura Drakath ainda precisarem. Espera por fragmentos/diária LoO
produz waiting_daily e cede o cliente; a fila só tenta novamente após o reset.
Testes da fila cobrem essa espera e a reauditoria quando o plano muda.

Prioridade inicial: Rafaelx99, Rafaelxbr999, Blinxiie e Borges; os demais entram
nas vagas seguintes. Até4 farms principais + Bengt +1 Butler, teto global6.
O grafo de includes tem61 fontes instaladas, sem dependências ausentes.
