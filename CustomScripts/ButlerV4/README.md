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
