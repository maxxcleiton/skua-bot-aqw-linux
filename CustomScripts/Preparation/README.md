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

AltForgePreparation.cs contém somente essas sete etapas, adaptadas do fonte
oficial UnlockForgeEnhancements.cs instalado. Usa quests concluídas como
checkpoints (não procura enhancements como se fossem itens no banco). Sobe
Blacksmithing pelo método sem compra de vouchers de gold. Compra/rankeia as
classes básicas comuns exigidas, mantém as classes e não vende variantes raras.
Não aplica helms automaticamente a todas as classes: esta fila desbloqueia as
opções; a escolha de uso continua com o SmartEnhance/script de combate.
