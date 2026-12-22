
## Dailies todas as manhãs — 20/12/2026

Automação local do Codex `dailies-matinais-da-bengt`, neste chat, ativa às 08h
(America/Maceio). Usa o comando:

    python3 /home/max/Skua-Linux/CustomScripts/Member/BengtProgression/run_morning_dailies.py

`--check` só mostra se as dailies do dia do servidor já foram feitas, se há
fila pendente e quantas sessões existem. Não escreve credenciais em relatórios.
A unit persistente `CustomScripts/Nation/skua-bengt-routine.service` deve estar
instalada em ~/.config/systemd/user, seguida de daemon-reload. Ela não é
habilitada no boot; não há cron/timer duplicando a automação do Codex.

O comando tem lock próprio, confere o dia do servidor e preserva uma execução
já iniciada/concluída. Para um novo dia, para apenas a fila da Bengt e mantém a
trava compartilhada durante a troca. Publica `starting_dailies` (ainda não é
início ou conclusão do script), coloca o controlador de classes aguardando e
abre All Dailies. A espera reserva uma vaga inclusive nos controladores de
alts que já estavam rodando. A confirmação de início exige relatório novo do
script em até 180 segundos. A fila de classes só continua após término normal
das dailies; classes já possuídas são conferidas e puladas.

O wrapper grava `nation_state/bengt-dailies-completed.json` somente após retorno
normal do All Dailies. Esse comprovante é independente de o estoque Nulgath
ser interrompido depois: evita refazer dailies concluídas naquele dia.
`morning-runner.json` registra a ação do agendador sem confundir início com
conclusão. O launcher usa a trava global de seis clientes e recusa Bengt
manual não gerenciada, para não duplicar login. As alts e ajudantes não são
reiniciados por essa troca.

Verificação: `python3 -m unittest discover -s CustomScripts/Member/BengtProgression -p test_morning_dailies.py`.

Teste do wrapper C# real, com jogo simulado e configuração temporária isolada:

    /home/max/.dotnet/dotnet run --project CustomScripts/Nation/tests/DailyStateTests.csproj

Requer o cliente já compilado (referência à Newtonsoft.Json.dll dele). Verifica
que falha/interrupção das dailies não gera confirmação e que estoque
interrompido depois não apaga a prova de dailies concluídas.

## MoreSkulls sem progresso — diagnóstico de 22/12/2026

A Bengt não progredia no Nicto's Necronomicon: o início da coleta continuava
0/66 Pristine Skulls. Amostra real de08h46–09h20: 32 mortes, 31 recuperações
grandes de HP do boss; HP entre625691 e666321, sem abate. Repetir
isCompletedBefore(10288) nos logs não demonstrava progresso.

O protótipo oficial usado entrava no retângulo anunciado por zoneSet A/B,
que é a área perigosa do Colossal Vordred. Também selecionava a quest inicial
10287 com base na conclusão da repetível10288, em vez da própria10287.
Cópias protegidas em vendor/MoreSkullsBoss.cs e ColossalWaresMerge.cs são usadas
pelo Lich.cs próprio; não altera arquivos oficiais nem os farms das alts.

A versão própria sai da área perigosa sem espera bloqueante por morte do boss,
pausa skills durante Noxious Decay (cura convertida em dano) e seleciona10289
para member após concluir10287. Não repete os pré-requisitos de guerra já
concluídos. Telemetria a cada5s em member_state/moreskulls.json mostra skulls,
pristine, mortes, entregas, HP e idade do último progresso. Dez minutos sem
material/quest nova encerram com erro explícito, em vez de um loop indefinido.

Teste de regras: dotnet run --project moreskulls-tests/RulesTests.csproj.
Cobre passagem da quest inicial à repetível member/free, áreas A/B alternadas
e construtor público exigido pelo descobridor de opções do Skua.


## Apoio temporário para a Bengt — 22/12/2026

`skua-bengt-support.service` executa `run_bengt_support.py`. Pausa o controlador
Frostvale, guarda os jobs em `frostvale_state/bengt-support-resume.json` e monta
um grupo de quatro no Twig, MoreSkulls-1317: Bengt/VDK, MrPresident/LR,
Blinxiie/LoO e Lees/AP. O teto global permanece seis. As classes foram conferidas
nos relatórios locais. A checagem real da MrPresident confirmou acesso sem
member à célula r2 às10h08 de22/12; não houve compra de acesso.

Cada ajudante usa as mesmas áreas seguras do boss e pausa skills quando algum
jogador recebe Noxious Decay. O líder carrega em paralelo e só inicia o combate após os três confirmarem r2;
o limite global de seis clientes continua obrigatório. Relatórios de apoio
ficam em `member_state/support/`, com mapa completo, instância, classe e HP.

O controlador mantém o apoio até um relatório **novo** confirmar66 Pristine
Skulls. Depois fecha somente os três ajudantes e religa a fila original;
a Bengt continua os próximos passos da Lich. Falha de inicialização, saída de
ajudante, ausência de progresso ou timeout também retiram o grupo e restauram
os farms, em vez de deixar contas morrendo indefinidamente. Uma pausa deliberada
não consome a tentativa diária dos farms interrompidos. Não modifica scheduler.json
nem compras/ACs. A unit é finita, sem reinício automático e sem habilitação no boot.

Instalar a unit em `~/.config/systemd/user/`, executar daemon-reload e iniciar
`skua-bengt-support.service`. Para cancelar, parar essa unit: a fila anterior
é retomada. `ExecStopPost` também religa Frostvale se o processo for encerrado.
Não iniciar outra campanha simultânea: há lock exclusivo e limite de sessões.

`SKUA_BENGT_RESUME_PHASE=lich` permite retomar sem repetir as etapas de classes
já confirmadas no relatório, preservando a verificação viva de posse no wrapper.
Teste de recuperação: `python3 -m unittest discover -s CustomScripts/Member/BengtProgression -p test_bengt_support.py`
(4 testes: perfil de credenciais existente, conclusão antiga rejeitada, retomada
da fila em falha de startup e ordem de encerramento/retomada após sucesso simulado).

A primeira preparação com cinco ajudantes encerrou às10h18 pelo timeout de5min,
antes de todos confirmarem r2. Retomada da fila confirmada no journal; nenhum
progresso de materiais foi atribuído a esse teste. Havendo compilação Rust
concorrente e pressão de memória, o grupo foi reduzido a três ajudantes e a
espera inicial ampliada para10min.

Segundo teste: os três apoios confirmaram MoreSkulls-1317, instância370936,
e Bengt abriu às10h22m23. Antes da entrada dela, os suportes reduziram o
boss a544002 HP (baseline solo nunca abaixo de625691 na amostra original).
Isso ainda não confirma abate nem recebimento de material; validar moreskulls.json.

O teste seguinte encontrou um segundo limite antigo: a fila Lich encerrou Bengt
às10h25m30 por ausência de relatório em180s, apesar de o script ter compilado
e concluído SetOptions às10h25m21. O relatório só ocorre depois do banco.
O limite da fila de classes passou a600s, mantendo detecção imediata de erro
de compilação. A coleta em grupo agora inicia `BengtSkullFarm.cs` diretamente:
carrega apenas MoreSkulls e os cores necessários. Ao confirmar66 itens, o
controlador retoma Lich pela unit normal e devolve as alts à fila. Assim a coleta
não depende de preparar toda a árvore de includes de Lich antes do combate.

Correção adicional validada: esta instalação não mantém perfil chamado Bengt no
ManagedAccounts. A coleta usa a mesma resolução de credenciais locais já usada
pela fila anterior (fallback do perfil MrPresident BR), sem expor senhas.
Credenciais são conferidas antes de interromper farms. A inicialização paralela
do líder aguarda uma confirmação exclusiva da campanha em support-ready.txt,
impedindo um arquivo antigo de liberar combate sem a equipe pronta.

### Validação viva do grupo de quatro

Às10h34m38 iniciou a coleta; às10h34m52 a Bengt concluiu10287, que estava
travada. Às10h36m37 o relatório novo confirmou8/66 Pristine Skulls,6 skulls
temporários,5 entregas (incluindo a missão inicial) e **zero mortes da Bengt**
nessa execução. VDK, LR, LoO e AP confirmados na mesma MoreSkulls-1317,
instância371981, servidor Twig. Antes:0/66 após a amostra de34min e32 mortes.

A coleta ainda está em execução. O retorno real das alts permanece pendente até66;
a ordem de retirar os quatro clientes temporários, retomar Lich e só então
reativar Frostvale passou no teste isolado de conclusão. O controlador finito
permanece ativo para executar essa transição sem depender desta conversa.


## Arena Infernal e retomada da Lich — 22/12/2026

Cervus Malus ficou na quest9374 desde11h26, com o protótipo forçando AP.
A arena é individual (regra oficial Artix: https://www.aq.com/gamedesignnotes/aqw-8sept23-infernalarena-9297),
portanto não tentar colocar alts nessa instância. Cópias protegidas de
InfernalArena, InfernalArenaMerge e Grimgaol entram primeiro no wrapper,
preservando-as de updates oficiais e da deduplicação por nome dos includes.

- Cervus: VDK com SmartEnhance/Ravenous. Abate e missão confirmados às15h40m32,
  cerca de64s após início da luta corrigida (antes, mais de4h sem concluir).
- Key: VHL em modo Def, Health Vamp, helm Healer sem penalidade Forge e
  Absolution. Primeira configuração Atk/Anima não sustentou; configuração
  Def concluiu às15h49m23,231,9s e2 mortes. O HP máximo chegou a5160.
- Scythe: LoO com Health Vamp. Quest9376 concluída às15h51m59 em129,3s,
  zero mortes; evita o problema de acerto da lâmina.
- Coleta no merge reutiliza as mesmas configurações; Duo usa VDK.
- Grimgaol reaplica CheckConfig depois dos pré-requisitos: arena modifica
  o mesmo equipamento que o dungeon exige (inclusive a arma Elysium).

Os três combates de história têm limite de10min e estado em
`~/.config/Skua/member_state/infernal-arena.json`. Não confundir esse relógio
com o estado global da classe: Lich só conclui com posse confirmada e rank10.
Validação: scripts reais compilaram no cliente; quests9374 e9375 concluídas
no servidor. Coleta/Grimgaol/Lich continuam sendo acompanhados nesta execução.

A preparação compartilhada para o merge precisa religar Bot.Skills.Start após
carregar a rotação. Sem isso, o HuntMonster genérico fica só no ataque automático.
Correção aplicada e recompilada no cliente, mantendo as quests da arena concluídas.


### Na'al e observabilidade da fila

O merge também pede Champion's Seal x1. Na'al foi concluído às16h09m07:
122,8s,1 morte, selo x1 confirmado e vida3245/3245. VHL com Health Vamp,
Anima/Penitence e rotação `1 | 2 | 4`: não usar Unshackle durante as fases de
DoT, pois ele retira a defesa de Shackle. O estoque existente de Potent
Revitalize Elixir foi reutilizado; não presumir buff ativo só por equipar.
`BengtNaalFarm.cs` permite fazer somente esse requisito sem carregar Grimgaol.
A missão9377 é aceita e concluída juntamente da coleta do selo.

O wrapper agora publica `member_state/bengt-live.json` a cada30s: mapa/célula,
classe, HP/maxHP, alvo/HP, timer de skills, rank/REP Grimskull Trolling e posse/CP
da Lich. Consultar esse arquivo junto do estado da unit; o bengt.json anterior
só indicava início/fim da etapa e ficava horas com timestamp antigo. O monitor
é cancelado no finally e não pode impedir a limpeza se a leitura falhar.
Relatório vivo foi validado no cliente às16h17; REP inicial ainda0.


### Reputação Grimskull Trolling

Primeira rodada concluída às16h34, tempo interno11m21,96s, REP938/rank2.
O CBO da Bengt não tem doRepBoost; ToggleBoost sozinho não o ativa. O buscador
padrão também compara nomes de boost sem ignorar maiúsculas. O helper
BengtOwnedBoosts escolhe consumíveis próprios ServerUse por nome sem diferenciar
maiúsculas, prioriza a pilha maior, retira do banco e usa o gerenciador de boosts.
Rep ativa=True confirmada no jogo às16h38; o wrapper publica esse estado.
Seleciona outra pilha na reentrada; se acabar o estoque, desliga a tentativa
automática em vez de insistir num ID sem unidades. Não compra boosts premium.
O mesmo helper será usado para CP ao elevar a Lich ao rank10.

Antes da entrega, Grimgaol equipa Awescended Omni Wings (rep:1.50),
em vez da Cape of Awe de combate (rep:1.25). Às16h59, o ciclo deu12.000 REP
(repetível + diária), total12.938/rank4; tempo interno13m09,23s. O ganho da
repetível isolada ainda precisa ser medido no ciclo seguinte. O teste de trocar DoT/Absolution para
Healer causou mortes/reset na Empress; revertido ao Wizard do ciclo concluído.
Não repetir essa alteração só porque SmartEnhance genérico prefere Healer.

A compra de Verata consulta Cashfear/2362, resolve o ShopItemID60505 e espera
pelo ID real do item; aceita os nomes Necronomicon e o antigo Necromicon.
Evita esperar indefinidamente por uma grafia divergente após alcançar rank10.
O monitor passou de10 para30s para reduzir chamadas ao cliente (~0,588s por
amostra medidos). Aplicado no começo do ciclo seguinte, preservando a REP.
