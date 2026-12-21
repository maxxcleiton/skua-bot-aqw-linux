# Butler TCP: posição fresca do líder

Butlerv4.cs usa LeaderSnapshotReader.cs para consumir continuamente linhas do
líder. O StreamReader pode ter posições em seu buffer mesmo quando o socket
retorna DataAvailable=false; por isso o seguidor não usa essa propriedade para
escolher quando ler. Mantém somente a linha completa mais recente.

EOF, erro de leitura ou dez segundos sem um snapshot válido invalidam a
conexão. O seguidor limpa a posição antiga e reconecta, em vez de continuar
pulando para a sala anterior ou atacar com informações velhas. A abertura da
conexão também valida WELCOME com timeout de três segundos.

O controlador local pode informar SKUA_FROSTVALE_LEADER_PID para vincular o
apoio àquela sessão. Ao encerrar o líder, o script de apoio retorna e o cliente
com auto-close fecha, liberando a vaga. O uso normal do Butler sem essa variável
continua seguindo o nome configurado. Nenhuma classe específica de HDBoN foi
reintroduzida.

Verificação de transporte sem contas reais:

    /home/max/.dotnet/dotnet run --project CustomScripts/ButlerV4/tests/SnapshotTests.csproj

Os testes usam sockets locais reais e cobrem linhas já armazenadas pelo
StreamReader após o handshake, conexão silenciosa, fragmentação de linhas,
dados inválidos, recuperação com snapshot novo e EOF. O teste de EOF verifica
que o leitor terminou, sem depender apenas de expirar o prazo de silêncio.

## Movimento que não fica preso em célula antiga

Em 20/12, uma segunda investigação coletou a pilha gerenciada do helper ativo:
a tarefa TryGotoLeader estava dentro de CoreBots.Jump → ForCellChange. O
Core.Jump repete até alcançar a célula, sem considerar que o líder mudou de
mapa. Uma célula inacessível mantinha _gotoPending=true e impedia as próximas
transferências, mesmo com snapshots TCP atualizados.

O Butler usa agora Map.Jump nos quatro caminhos de seguimento. Essa API faz
uma tentativa limitada, sem o loop externo do Core; quando termina, o próximo
ciclo usa a posição atual do líder. O CoreBots global não foi modificado.

Teste do Butler real com transporte de jogo simulado:

    /home/max/.dotnet/dotnet run --project CustomScripts/ButlerV4/movement-tests/MovementTests.csproj

O teste mantém a célula antiga inacessível, verifica que a tentativa libera o
movimento e então muda o líder para outro mapa/célula. O código anterior falha
nessa regressão; a versão atual passa. A validação no jogo deve conferir a
posição e o combate e acompanhar as mudanças seguintes, não apenas o login.

## Tower of Doom — 21/12/2026

A equipe terminou os 125 Epic Hydra Fangs da Rafaelxbr999: quest7720 Rend
concluída em 20/12 às 22h16m47. No estágio Dragon's Will, a líder chegou ao
Dread Fang em towerofdoom9/r10, mas todos os apoios ficaram em Prison/Right.
O seguimento por JoinPacket/Map.Jump não executava a preparação de entrada
usada pelo DragonOfTime/CoreBots. PrepareLeaderMap agora prepara o progresso
da torre antes do salto, inclusive quando já está na instância correta.
O teste de movimento inclui um bloqueio de torre que só libera r10 após essa
preparação. Saltos continuam limitados, sem reintroduzir Core.Jump.
