PREPARAÇÃO DAS DUAS RAFAELS — 16/12/2026

Contas: rafaelx99 e rafaelxbr999. Coordenadas pelo skua-frostvale.service,
com o limite global de seis clientes (inclui Bengt e sessões manuais).

A cada dia do servidor: Crypto Token/Cryomancer pendentes e uma etapa da
Lord of Order onde a classe ainda falta. A rafaelx99 já possui LoO.
Depois, uma etapa permanente por sessão, pulando itens já presentes no banco
ou inventário e verificando a obtenção antes de seguir para a próxima:
1. Hollowborn Reaper's Scythe (+40% contra todos).
2. Archfiend DeathLord (somente a armadura, não todas as recompensas).
3. StoneCrusher.
4. ArchPaladin.
Cape of Awe excluída por correção explícita de Max: manter Dark Star Cape,
que já tem +25% XP/CP/rep/gold.
LightCaster não foi incluída; não há compra nova de acesso em ACs.

A foice e a armadura ficam disponíveis para seleção de equipamento pelo Core.
Os farms usam as melhores classes já possuídas conforme a escolha da fila.
Butler segue o socket do processo líder vivo. Ajudantes também podem apoiar
as auditorias longas de LoO após dois minutos, cedendo vaga às diárias.

Farms permanentes cedem ao próximo reset para as diárias e são retomados
usando o inventário atual. O sucesso de uma etapa libera a tentativa da próxima;
falhas continuam limitadas pelo controle de tentativas diário.

Fontes de entrada preservadas em vendor/, evitando Update do repo oficial
sobrescrever nosso fluxo. Demais bibliotecas Core seguem as instaladas.
dependencies.json registra a origem e os arquivos ausentes instalados sem
sobrescrever arquivos existentes. Há um erro upstream de capitalização no
include AgeofRuin/CoreAOR: no Linux, copiar o fonte de AgeOfRuin para esse
caminho literal quando instalar as dependências.

Controle: ~/.config/Skua/frostvale_state/<conta>.json (preparation_targets).
Logs: ~/.config/Skua/logs/frostvale_<conta>.log.
A importação atualiza CustomScripts/Accounts/accounts-state.json e os TXT.
Nenhuma credencial fica neste diretório.

Correção de seguimento em 16/12/2026:
FrostvaleHelper força UseGoto=false apenas nas opções separadas da campanha.
Usa o full-map e a instância do socket da líder para JoinPacket + Jump.
Foi observado /goto deixando ajudantes presas em shadowattack Enter/After
quando as líderes já tinham ido para shadowrealm. Validar mapa/instância,
célula e skills; simplesmente ter o processo aberto não comprova apoio.
