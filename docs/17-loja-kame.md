# Loja do Mestre Kame e Mochila

Na Ilha Kame, aproxime-se do Mestre à direita da casa. Use **E** ou clique nele para abrir a loja.
O ícone da mochila e **B** abrem a mochila em qualquer mapa. Use **Esc** para fechar.

Cada personagem começa com `100 Zeni` e possui:

- **20 slots na mochila** (`5×4`) para itens independentes (cada equipamento é uma instância única com `Guid` próprio e campo `Quantity` já previsto para futuros consumíveis/materiais);
- **4 slots equipáveis**: `Mãos` (ataque físico), `Corpo` (defesa), `Pés` (vida máxima) e `Acessório` (ataque de Ki).

Os equipamentos valem para todos os lutadores trocados na Bulma dentro do personagem.
Ao selecionar um item na mochila ou em um slot equipado, estão disponíveis as ações:

- **Equipar / Trocar equipamento**: equipa a peça no slot correspondente (fazendo troca automática se o slot já estiver ocupado);
- **Desequipar**: devolve a peça para o primeiro slot livre da mochila;
- **Dropar no chão**: remove a peça do inventário após salvar no banco e a solta no mapa como `WorldItem`, permitindo que qualquer jogador na mesma sala pegue com **E** ou clique.

As botas preservam a vida faltante: não é permitido desequipar ou dropar uma peça cuja redução de vida máxima causaria morte imediata.

## Loja do Mestre Kame

A compra gera uma nova instância independente na mochila, permitindo comprar mais de uma unidade enquanto houver Zeni e espaço livre.

| Peça | Slot | Zeni | Efeito |
| --- | --- | ---: | --- |
| Luvas de treino | Mãos | 80 | +10% de ataque físico |
| Gi da Tartaruga | Corpo | 140 | +10% de defesa |
| Botas de viagem | Pés | 110 | +20% de vida máxima |
| Faixa de Ki | Acessório | 120 | +10% de ataque de Ki |

## Drops de inimigos e chefes

Os inimigos de fase entregam `floor(XpReward / 5)` Zeni aos participantes que recebem XP e possuem chance de dropar equipamentos no chão (`scripts/Items/EnemyLootTable.cs`):

| Inimigo / Chefe | Chance | Possíveis itens |
| --- | ---: | --- |
| `wolf` | 12% | Luvas Presa de Lobo (+14% ataque físico) |
| `wild_boar` | 14% | Colete de Javali (+14% defesa) |
| `guard_dog` | 15% | Luvas Presa de Lobo / Colete de Javali |
| `bear_thief` | 60% | Manoplas do Bear Thief (+18% ataque físico) |
| `oolong` | 65% | Túnica de Oolong (+18% defesa) / Amuleto do Radar (+18% Ki) |
| `yamcha` | 75% | Botas do Deserto (+28% vida máxima) / Amuleto do Radar (+18% Ki) |

Itens no chão (`WorldItem`) são replicados por `WorldItemSpawner`, ficam visíveis apenas na área correspondente e expiram após `120` segundos se não forem coletados.

## Persistência e anti-duplicação

- A tabela `character_items` substitui os antigos bitmasks `OwnedItems` e `EquippedItems` via migration reversível `ReplaceBitmaskWithCharacterItems` (que converte os equipamentos existentes em linhas reais).
- Cada `ItemInstance.Id` é chave primária global em `character_items`, impedindo que dois personagens possuam a mesma instância.
- O servidor salva na API antes de concluir drop ou coleta no chão e faz rollback em memória se a gravação falhar.
- Na ficha do jogador e na coleção da Bulma, **Itens** exibe os multiplicadores dos 4 slots equipados a partir de `EquippedSignature`.
