# Loja do Mestre Kame

Na Ilha Kame, aproxime-se do Mestre à direita da casa. Use **E** ou clique nele.
O ícone da mochila e **B** permitem equipar ou retirar peças em qualquer mapa.
Use **Esc** para fechar. A compra guarda a peça na mochila. O bônus começa ao equipar.

Cada personagem começa com 100 Zeni. Os inimigos de fase entregam 1 Zeni a cada
5 pontos da recompensa de XP, com arredondamento para baixo, aos participantes
que recebem XP. O conjunto acompanha a troca de lutador dentro do personagem.

| Peça | Zeni | Efeito |
| --- | ---: | --- |
| Luvas de treino | 80 | +10% de ataque físico |
| Gi da Tartaruga | 140 | +10% de defesa |
| Botas de viagem | 110 | +20% de vida máxima |

O servidor verifica proximidade, conversa, saldo e posse. Cada peça pode ser comprada
uma vez. Os bônus incidem sobre os atributos calculados para o lutador ativo.
As botas preservam a vida faltante. Para retirá-las, o jogador precisa sobreviver à redução.

A migração AddEquipmentInventory inicializa os personagens existentes com 100 Zeni.
O servidor salva compras e trocas imediatamente e inclui o saldo nas gravações de
progresso. Cada mudança incrementa a revisão da mochila. Os bits 0, 1 e 2 representam
luvas, traje e botas nos campos de posse e equipamento. Preserve esses índices ao
ampliar o catálogo e atualize os limites de validação no servidor e na API.
