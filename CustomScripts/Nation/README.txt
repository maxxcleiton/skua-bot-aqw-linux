BENGT — ESTOQUE NULGATH

Script próprio: BengtNulgathStockpile.cs
Execução: python3 /home/max/Skua-Linux/CustomScripts/Nation/start_bengt_stockpile.py

Usa CoreNation instalado (mesma base do 0MaxBags oficial), pets já existentes,
ArchMage para farm e Verus DoomKnight para solo, Twig / sala privada 1316.
Metas padrão do CoreNation: Blood Gem 100; Dark Crystal Shard, Diamond,
Gem, Tainted Gem e Unidentified 10: 1000 cada; Totem 100; Unidentified 13: 13;
um Voucher de cada tipo. Refaz o ciclo se uma etapa consumir materiais anteriores.
Nenhuma compra de pet premium é adicionada. Os métodos podem consumir gold e
reagentes nas trocas normais; o objetivo é repor o estoque ao concluir.

Log: ~/.config/Skua/logs/nulgath_bengt.log
Relatório de inventário+banco por etapa: ~/.config/Skua/nation_state/bengt.json
Credenciais são lidas somente da configuração local, nunca deste repositório.
O lançador recusa abrir outra sessão se a Bengt já estiver ativa.
Ao completar todas as metas, encerra o script e fecha o cliente.
Não altera a fila Frostvale nem religa o Army NSoD.

ALL DAILIES -> NULGATH (adicionado em 16/12/2026)
Execução: python3 /home/max/Skua-Linux/CustomScripts/Nation/start_bengt_stockpile.py --dailies-first
Wrapper: BengtDailiesThenNulgath.cs. Executa explicitamente o conjunto All,
incluindo Friendship, e só passa ao estoque após retorno normal das diárias.
Interrupção ou exceção não inicia a etapa seguinte. Mantém a mesma sessão.
Log: ~/.config/Skua/logs/bengt_dailies_nulgath.log
Etapa/estado: ~/.config/Skua/nation_state/bengt-routine.json
Não agenda execuções futuras; o controlador Frostvale segue cuidando das alts.
Vouchers são preservados durante a etapa final de estoque; relatório de estoque
não é sobrescrito com inventário vazio se a conta já estiver desconectada.
