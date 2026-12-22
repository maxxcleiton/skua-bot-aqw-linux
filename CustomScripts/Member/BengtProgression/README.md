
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
