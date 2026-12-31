# Multiplayer Godot

## Inicialização

`NetworkManager` está no node raiz de `KameHouse.tscn`.

Servidor:

```bash
godot --headless --path . -- --server
```

Cliente:

```bash
godot --path .
```

No executável exportado, use:

```bash
./server.x86_64 --headless --server
```

## Rede

```text
ENet UDP: 7000
Peer do servidor: 1
Máximo inicial: 32 clientes
Heartbeat de input: 0,1 segundo
```

Constantes: `scripts/Network/NetworkConstants.cs`.

## Jogadores

- o servidor recebe conexão e cria uma entrada pendente;
- o Player não existe antes da autenticação;
- após validar, o servidor instancia `Player.tscn`;
- o nome do node continua baseado no `peerId`;
- identidade da conta e `CharacterId` são propriedades separadas;
- `MultiplayerSpawner` replica criação e remoção;
- o servidor remove e salva o Player na desconexão.

## Movimento

```text
cliente captura direção
  → RPC não confiável
  → servidor valida remetente
  → servidor calcula Velocity
  → MoveAndSlide
  → MultiplayerSynchronizer replica estado
```

O cliente nunca envia posição oficial.

Input Map atual:

- `move_up`;
- `move_down`;
- `move_left`;
- `move_right`;
- `attack`;
- `sprint`.

Movimento possui WASD e setas configurados em `project.godot`. Segurar **Shift**
(`sprint`) durante movimento manual envia somente a intenção booleana em
`SubmitMovementInput(direction, sprinting)`. O servidor aplica `SprintSpeedMultiplier`
autoritativamente e replica `IsSprinting` pelo `MultiplayerSynchronizer` para acelerar
a animação `walk`. Parado, atacando, morto ou em caça automática o personagem não corre.

### Caça automática

O cliente envia somente a intenção booleana por `RequestAutoHunt` confiável. O
servidor valida remetente, propriedade do jogador, estado, ausência de direção
manual e sala de lobos. Ele mantém o alvo vivo da mesma sala até o abate ou
invalidação. Sem alvos, verifica a sala a cada 250 ms. A IA usa os mesmos
limites, colisões, alcance, direção, impacto e cooldown do combate manual.

O `MultiplayerSynchronizer` replica `IsAutoHunting` junto com os estados de
movimento e ataque. O alvo é privado do servidor. Um toque de direção dispara
uma parada confiável pelo cliente local. O servidor também cancela a caça ao
receber movimento válido diferente de zero. O heartbeat neutro preserva o modo.
A caça termina na morte ou ao mudar de mapa e não é salva na desconexão.

## Mapas e viagem

`KameHouse.tscn` mantém o `NetworkManager`, os jogadores e os NPCs durante a viagem.
`CleanPath.tscn` é instanciada como cenário em outra região do mesmo mundo. Os limites,
IDs e pontos de chegada estão em `scripts/WorldMaps.cs`.

O HUD envia somente o ID do destino. O servidor valida o peer autenticado, o estado
do jogador e o destino permitido; então define `MapId`, posição e ponto de respawn.
`MultiplayerSynchronizer` replica `MapId` e posição. A câmera local usa os limites
do mapa atual. Na reconexão, posição e mapa salvos são validados antes do spawn.
Quando o jogador morre, o servidor aguarda o tempo de respawn, restaura a vida e
define `MapId` e posição para o ponto de chegada oficial de `kame_house`, que é o
spawn global. O cliente apenas recebe esse estado replicado.

O radar e o atalho **M** abrem um seletor narrativo horizontal para o arco A Busca
pelas Esferas. Um marcador `Kame House` aparece isolado no início da trilha como
ponto de partida e destino de retorno; ele não recebe número de fase nem conector
com a progressão de bosses. A Fase 01, Bear Thief, envia o jogador somente para
`bear_thief_01`. A Fase 02 permite viajar para `oolong_01` após a conclusão
individual de `bear_thief`. O servidor verifica a conclusão na viagem e ao
restaurar uma posição na vila. Uma sala salva sem esse requisito retorna à Ilha
Kame. O seletor envia apenas o destino inicial ao clicar em **VIAJAR**. As salas
seguintes exigem a travessia das bordas. As fases 03 a 05 continuam como prévias.

## NPCs

Os três Pilafs de Clean Path ficam diretamente em
`KameHouse/NPCs`.

- IA e aleatoriedade rodam somente no servidor;
- movimento e colisão são oficiais no servidor;
- posição, velocidade, direção e estado são sincronizados;
- conexão de jogador não recria NPC;
- morte e respawn mantêm o mesmo node.

## Progressão

`Player.AddXp(long amount)` é a entrada para futuras recompensas. Ela executa
somente no servidor dedicado e recebe a quantidade final de XP; o cliente não
possui RPC para conceder XP. A origem da recompensa fica fora da progressão.

`CharacterProgression` aplica os níveis e resets; `ExponentialXpCurve` calcula o
custo do próximo nível. `XpCurveSettings.Default` centraliza `BaseXp = 100`,
`GrowthRate = 1.01` e `LevelsPerReset = 200`. Uma mudança em `LevelsPerReset`
também exige ajustar a validação e a constraint do banco em nova migration.

`TotalXp` é histórico e não é consumido. O XP dentro do nível é derivado de
`TotalXp`; `Level` e `Reset` são reconstruídos desse total no login. O servidor
replica os três campos pelo `MultiplayerSynchronizer` e os salva junto com o
estado do personagem na desconexão. O Player expõe os sinais `XpGained`,
`LevelUp` e `ResetCompleted` para reações à progressão.

### Poder de Luta

`BaseBattlePower` é o Poder de Luta permanente e persistido. A configuração fica em
`BattlePowerSettings.Default`, com `InitialBattlePower = 10` e
`BattlePowerPerLevel = 100`. `BattlePowerProgression` concentra os cálculos com
aritmética verificada contra overflow.

`Player.AddXp` conta os Levels realmente concluídos em `ProgressionResult.Steps` e
aplica um incremento para cada item. Assim, XP insuficiente não altera o poder, uma
concessão que atravessa vários Levels aplica todos os incrementos e a passagem de
Level 199 para o próximo Reset aplica somente o incremento daquele Level. Reset não
possui multiplicador ou bônus próprio.

O servidor calcula o novo valor antes de modificar XP, Level, Reset ou poder; se o
cálculo exceder `long`, a operação inteira é rejeitada. `BaseBattlePower` segue o
mesmo snapshot de persistência do personagem e é replicado pelo
`MultiplayerSynchronizer`. O sinal `BattlePowerChanged` atualiza o HUD do jogador
local. Sincronização, reconexão e eventos de apresentação não concedem poder.

### Magias e caça automática

**Q** ou o botão no HUD solicita a magia do lutador atual. Na ficha da Bulma,
confira o nome, o efeito, o custo de Ki e o tempo de recarga. O soco usa Ataque
e a magia usa Ataque mágico (`KiAttack`). A barra de Ki tem 100 pontos por padrão
e recupera 5 por segundo enquanto o jogador está vivo. A troca na coleção mantém
o Ki e a recarga da sessão. Uma sessão nova começa com a barra cheia.

O RPC `RequestSkill` recebe apenas a intenção. O servidor valida o dono do peer,
a posição oficial, a sala, o estado da ação, a recarga e os alvos vivos no alcance.
A mira prioriza o inimigo mais próximo da mesma faixa nas fases com profundidade.
O Disparo do Radar também alcança faixas vizinhas. A magia só consome Ki após o
primeiro impacto aceito. Os golpes adicionais respeitam o limite da técnica, a
sala e a participação na luta. A caça automática usa a magia disponível contra
monstros comuns e mantém o ataque básico durante a recarga. Chefes exigem uso manual.

A ficha de cada forma fica em `scripts/Characters/CharacterRegistry.cs`. Adicione
uma técnica com custo, recarga, distância, multiplicador de dano, cor e padrão.
O servidor seleciona as vítimas e envia apenas os impactos para os efeitos visuais.
`SkillIntegrationTest` verifica as oito técnicas. O teste da fase Bear Thief valida
também o consumo de Ki na caça automática.

### Personagem jogável ativo e atributos derivados

`scripts/Characters/CharacterRegistry.cs` é a fonte central das definições jogáveis.
Cada ID representa um lutador ou forma independente, com retrato, raridade e quatro
multiplicadores. O spawner registra uma vez cada cena distinta. A cena compartilhada
`Player.tscn` usa o ID replicado para trocar os quadros do corpo e o retrato.

A sessão carrega o poder e a coleção de `users`. Só uma conexão por conta pode
jogar enquanto houver um save em andamento ou um jogador online. O cliente pede
a troca pelo ID. O servidor verifica remetente, conversa, alcance da Bulma, posse
e estado de combate. O save mantém `ActiveCharacterId` por slot. Fichas bloqueadas
permitem comparar os atributos. Consulte [a coleção](18-colecao-bulma.md).

`CombatStatsCalculator` recebe o `BaseBattlePower`, que nesta etapa também representa
o Poder de Luta efetivo, e a definição ativa. Ele calcula separadamente:

```text
Attack   = floor(BaseBattlePower * AttackMultiplier)
Defense  = floor(BaseBattlePower * DefenseMultiplier)
KiAttack = floor(BaseBattlePower * KiAttackMultiplier)
MaxHealth = floor(BaseBattlePower * MaxHealthMultiplier)
```

Os resultados usam `long` e são saturados em `long.MaxValue` quando necessário.
`MaxHealth` é limitado a `int.MaxValue` ao entrar no `HealthComponent`. Uma mudança de
Poder de Luta ou personagem ativo recalcula os quatro atributos; quando o máximo de
vida aumenta, o componente preserva a quantidade de HP que estava faltando.
`ActiveCharacterId` é replicado pelo `MultiplayerSynchronizer`; cada cliente resolve
a mesma definição e exibe os detalhes no modal de perfil. O BattlePower permanece no
Player e não é copiado para a definição.

O perfil, a mochila, a loja do Mestre Kame, a coleção da Bulma e as fases compartilham molduras, títulos e botões de
`ModalArt`. A mochila destaca o equipamento em uso com a faixa EQUIPADO.
Na loja, a moldura laranja destaca os itens que o saldo permite comprar. Os cartões
da coleção mostram a raridade, a posse e o lutador em campo. A ficha usa a
mesma tabela de atributos do perfil para comparar os bônus de itens e lutadores.
O seletor reaproveita o sprite de cada chefe no marcador e na prévia da fase.
`StagePreview` usa o cenário quando disponível e centraliza a arte dos chefes
das fases futuras. A seleção é local até o jogador confirmar a viagem.

O HUD usa o retrato do lutador ativo, o nível, HP e Ki no canto superior.
O retrato ou **P** abre o perfil. O radar mostra posições replicadas da área
atual, com inimigos em vermelho e aliados em azul. Clique no radar ou use **M**
para abrir as fases. Na base ficam XP e os atalhos de ataque (**Ctrl**),
técnica (**Q**), caça (**H**), mochila (**B**) e fases (**M**). A técnica e
a caça ficam escurecidas nas áreas onde estão indisponíveis.
O clique abre `PlayerProfileModal.tscn`, uma camada de UI centralizada que não pausa a
árvore. O modal mostra Level, Reset, BattlePower, XP, CombatStats, MaxHealth e os
multiplicadores da definição ativa. HUD e modal reagem aos signals do Player, sem
polling por frame. O MaxHealth exibido e utilizado no gameplay vem do cálculo derivado
do servidor e seu valor atual é persistido com o restante do snapshot de vida.

Ataques físicos usam `PhysicalDamageCalculator`, que recebe o Attack efetivo do
atacante, a Defense efetiva do alvo e o multiplicador do golpe:

```text
Damage = floor(Attack * (Attack / (Attack + Defense)) * AttackMultiplier)
```

Depois que alcance, direção, cooldown e estado confirmam um acerto, o dano mínimo é
1. O cálculo usa `decimal`, valida stats e multiplicador, evita soma inteira com
overflow e satura em `long.MaxValue` se o resultado exceder o tipo. `DamageInfo`
transporta o resultado como `long`; `HealthComponent` mantém HP como `int` e elimina
o alvo com segurança quando o dano é maior ou igual à vida restante.

O jogador obtém Attack e Defense de `CurrentCombatStats`. O RPC `RequestAttack` não
recebe dano, Attack ou Defense: ele continua sendo somente a intenção de atacar, e o
servidor calcula o valor após validar o remetente e o alvo. O ataque básico usa
multiplicador `1.0`.

Quando o servidor aceita um golpe, ele envia ao cliente envolvido somente o feedback
visual correspondente. O atacante recebe o valor e a posição do dano causado, exibido
em branco; a vítima recebe o dano sofrido, exibido em vermelho. O cliente não informa
nem recalcula o dano. `FloatingDamageNumber.tscn` usa a fonte e o contorno da HUD.
O dano causado recebe um traço dourado e o recebido, vermelho. Os valores crescem
no impacto, sobem na diagonal e desaparecem. Nas arenas do Bear Thief e do Oolong,
o dano causado aparece acima da barra e do aviso de investida.
A cena remove o número ao fim da animação. Golpes rejeitados e dano repetido em alvos mortos não
geram números.

A Ilha Kame não possui inimigos. O servidor valida apenas os três Pilafs de
Clean Path no contêiner de NPCs fixos. O Sidra permanece disponível como cena
isolada para os testes de XP. Os atributos e as recompensas dos inimigos da fase
estão em [Fase Bear Thief](15-fase-bear-thief.md). O servidor resolve o peer do
golpe fatal e aplica XP e cura uma única vez para cada lobo derrotado.

### Mochila, itens independentes e drops no chão

- `WorldItems` e `WorldItemSpawner` replicam `scenes/WorldItem.tscn` (itens dropados por jogadores ou por `EnemyLootTable` ao derrotar inimigos/chefes).
- `Player.tscn` replica apenas `EquippedSignature` (`hands|body|feet|accessory`, `replication_mode = 2`) para que todos calculem stats de combate sem expor a mochila ou o saldo de Zeni.
- `RequestGear(action, targetId, revision)` e `RequestPickupItem(itemInstanceId)` são RPCs confiáveis validados no servidor (posse, distância, slot livre, sobrevivência de HP, revisão monotônica e reivindicação atômica em `WorldItem.TryBeginClaim()`).
- Compras, trocas, drops e coletas salvam na API antes de confirmar e fazem rollback em memória se a persistência falhar, evitando duplicação ou perda de itens. Consulte [Loja do Mestre Kame e Mochila](17-loja-kame.md).

### Comandos de debug de XP

Builds debug exibem um botão `XP` recolhido no canto superior direito do HUD. O botão
ou a tecla `/` abre a entrada para `/addxp <quantidade>`, `/addxpnext` e `/xpinfo`;
`Esc` recolhe o painel. O cliente envia somente o texto do comando por RPC confiável
no seu próprio `Player`. O servidor confirma o remetente com
`GetRemoteSenderId()`, `OwnerPeerId`, o node autenticado e `CharacterId`.

O servidor aceita os comandos apenas quando roda em build debug e a variável
`DEBUG_COMMANDS_ENABLED=true` está definida. `scripts/dev-server.sh` ativa essa
variável por padrão; ela permanece desabilitada quando ausente. `/addxp` e
`/addxpnext` chamam `Player.AddXp`, preservando a mesma progressão usada pelos lobos.
`/xpinfo` apenas consulta o snapshot reconstruído de `TotalXp` e exibe também o
`BaseBattlePower` atual.

Instruções de uso, respostas, validações e solução de problemas estão no guia
[Comandos de debug de XP](13-comandos-debug-xp.md).

## Combate e vida

- cliente solicita ataque;
- servidor valida peer, estado, cooldown, direção e alcance;
- servidor identifica NPCs atingidos;
- servidor resolve Attack e Defense e calcula o dano físico;
- dano e vida só mudam no servidor;
- morte bloqueia movimento, IA e ataque;
- respawn é controlado pelo servidor.

### Ataque em profundidade em Bear Thief

O servidor guarda a direção recebida durante a preparação e fixa o lado do soco
ao iniciar. No primeiro punho estendido (0,10 s), reavalia mapa, vida, alcance
e profundidade. Um alvo recebe dano no máximo uma vez por ação. O segundo soco
é visual. A partir de 0,15 s um passo interrompe a recuperação, preservando o
intervalo mínimo de 0,60 s entre ataques. Morte ou troca de área cancela o impacto
pendente. O lobo revalida o alvo original após 0,20 s de preparação.

Na arena, o servidor fixa o lado do corte do chefe ao iniciar a animação. Aos
0,25 s revalida o alvo original, a sala, a vida, o alcance frontal e a profundidade.
O servidor replica o lado pelo campo de direção já usado pelo NPC.

O anel de alcance usa a mesma regra geométrica do servidor sobre as últimas
posições recebidas. É uma previsão local e pode divergir do contato por latência.
Os RPCs e o estado replicado continuam iguais.

## Fases compartilhadas

A primeira fase completa é Bear Thief. Os `MapId`s `bear_thief_01`,
`bear_thief_02`, `bear_thief_03` e `bear_thief_boss` ocupam áreas distintas do mesmo
mundo do servidor. As quatro áreas usam a mesma trilha com profundidade. O seletor envia o jogador para a
Área 01; os limites laterais avançam ou retornam usando spawn points explícitos.

`StageNPCs` possui um `MultiplayerSpawner` próprio. Somente o servidor instancia
inimigos das duas fases, executa IA, resolve dano e controla os timers. Todos os jogadores
na mesma área observam as mesmas instâncias. O boss registra peers que causaram dano
e filtra os participantes pelo `MapId` da arena no momento da morte.

Oolong replica a forma e o animal pelo sincronizador da cena. Direção, transformação,
colisões da investida, vulnerabilidade e recompensas são resolvidas no servidor.
O cliente desenha a faixa do ataque no chão. Veja [Vila de Oolong](16-fase-oolong.md).

Consulte [Fase Bear Thief](15-fase-bear-thief.md) para conteúdo, configurações e
ciclo de respawn.

`CombatStatsCalculator` calcula os stats do jogador, `PhysicalDamageCalculator`
calcula somente o dano, e `HealthComponent` aplica esse dano. Morte e recompensa
continuam fora dos calculadores. `HealthComponent` é reutilizado por jogadores e NPCs.
O jogador consulta sua vida pelo HUD e não possui barra sobre o sprite. Os NPCs usam
`VisualRoot/HealthBar`, um `ProgressBar` alimentado pelo sinal de vida do NPC.
Inimigos comuns exibem a faixa compacta abaixo dos pés. Chefes de fase usam uma
faixa dourada acima do sprite com o HP atual e máximo. O aviso de transformação
do Oolong fica acima dessa faixa. A HUD e os NPCs usam o mesmo preenchimento
inclinado de `HudArt`, sem replicar outro valor de vida.

## Interpolação

O node físico permanece na posição oficial. `NetworkInterpolation2D` suaviza
`VisualRoot` apenas nos clientes.

```text
raiz física oficial
├── CollisionShape2D
├── NetworkInterpolation
└── VisualRoot interpolado
```

Morte, respawn, teleporte e correções grandes limpam a interpolação e aplicam snap.
O servidor headless não interpola.

## Regras para novas funcionalidades

- toda alteração persistente ou competitiva deve ser validada no servidor;
- não aceite `peerId`, dano, vida ou posição como verdade enviada pelo cliente;
- obtenha o remetente por `Multiplayer.GetRemoteSenderId()`;
- eventos pontuais importantes usam `Reliable`;
- estado frequente de movimento usa mecanismo não confiável;
- mantenha paths determinísticos;
- não execute física remota nos clientes.

## Guardrails automatizáveis no futuro

O código já possui verificações runtime de `RunningAsServer`, `Multiplayer.IsServer()`,
autoridade do peer `1` e remetente de RPC. Ainda não existe análise arquitetural
automatizada. Bons primeiros guardrails seriam:

- localizar RPCs `AnyPeer` sem validação de `GetRemoteSenderId()`;
- testar que movimento e ataque enviados por um peer não controlam outro Player;
- testar que dano, morte e respawn são rejeitados fora do servidor;
- impedir que o cliente chame endpoints internos de persistência;
- testar que Player só nasce após consumo válido e único da sessão.

Esses guardrails devem começar como testes focados; não crie um analisador estático
próprio antes de existir um caso que justifique sua manutenção.
