BENGT — FILA FINITA DE CLASSES APÓS AS DIÁRIAS (18/12/2026)

Pedido: aproveitar o member para obter BeastMaster, Lich e King's Echo.
Ordem operacional: BeastMaster -> King's Echo -> Lich.
A rota Grimgaol do script da Lich exige King's Echo, Dragon of Time e
Legion Revenant/Blaze Binder. Por isso King's Echo foi antecipada.

Controle: skua-bengt-progression.service (iniciado, não habilitado no boot).
O controlador aguarda o relatório de conclusão das diárias do dia atual do
servidor em ~/.config/Skua/nation_state/bengt-routine.json. A fila substitui
novas reposições Nulgath depois das diárias; não abre login duplicado.
Falha/interrupção das diárias impede o início da fila.

Cada classe roda em uma sessão separada e confere inventário+banco novamente.
BeastMaster usa reputação 10 e a compra de 0 AC; não compra a versão de 2000 AC.
King's Echo e Lich usam as quests/merges dos scripts oficiais preservados em
vendor/. Não há compra de acesso, pets ou classes premium adicionada.
Classes possuídas são puladas pelo script ao vivo. Não usa relatório antigo
como prova definitiva de posse. As classes novas são ranqueadas pelo script.

Configuração de combate: ArchMage farm, Verus DoomKnight solo e Yami no Ronin
para o segmento de esquiva. Sala privada 1317 onde o método respeita o Core.
Grimgaol tem estratégia própria e configurações separadas (BengtMemberProgression):
três helms distintos, dois capes distintos e uma NSoD/Dual NSoD como arma para
Elysium. Esses itens vêm do banco/inventário, sem comprar equipamentos em ACs.
O script da dungeon aplica Forge/Wizard/Healer nos helms, Absolution/Penitence
nos capes e Elysium na arma escolhida; requisitos da dungeon continuam ativos.
O farm da Lich pode ser longo e inclui chefes/dungeon; não foi declarado concluído.

Estados sanitizados: ~/.config/Skua/member_state/runner.json e bengt.json.
Logs: ~/.config/Skua/logs/bengt_member_{beastmaster,kings_echo,lich}.log.
Falha de compilação é detectada; a fila encerra e não fica numa janela parada.
Startup sem relatório tem limite de 180s; desconexões têm até duas aberturas
por etapa. Só avança com relatório novo de término e a classe confirmada.
A fila aguarda vaga se já houver seis clientes. Frostvale conta a Bengt como
sessão externa e continua suas próprias diárias sem ser reiniciado.

Instalação: dependencies.json registra os fontes novos instalados seletivamente
sem substituir os Core existentes. Caminhos novos foram normalizados para Linux.
CoreEngine-linux.patch substitui leitura do Registry (Windows) por MachineName
para derivar a sala; a versão Linux está em vendor/CoreEngine.cs, incluída pelas
novas dependências. O fonte upstream não compilava por Microsoft.Win32.Registry.

Para parar a fila antes de iniciar manualmente outras tarefas da Bengt:
systemctl --user stop skua-bengt-progression.service
Para retomar após terminar as diárias do dia:
systemctl --user start skua-bengt-progression.service
Não guarda credenciais neste repositório; lê somente o perfil local autorizado.
