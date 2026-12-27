# Fase Bear Thief

Bear Thief é o primeiro vertical slice de uma fase multiplayer. O conteúdo é
compartilhado no mundo do servidor e usa quatro `MapId`s:

```text
bear_thief_01 -> bear_thief_02 -> bear_thief_03 -> bear_thief_boss
```

As três salas de lobos e a arena usam a trilha `assets/maps/bear_thief_01.png` na cena
`scenes/stages/BearThiefStage.tscn`. Cada sala tem posições de lobos próprias.
Cada área possui `LeftEntrySpawnPoint` e `RightEntrySpawnPoint`; as três áreas
normais também possuem cinco pontos explícitos para Wolves. `StageRoute` define a
sequência e o lado de entrada, enquanto o `Player` detecta o limite do mapa no
movimento autoritativo e aplica a transição.

## Movimento e impacto nas salas de lobos e na arena

No mapa, selecione **Bear Thief → Viajar**. Use WASD ou as setas. Cima e baixo
mudam a profundidade na estrada. O servidor limita os pés a Y 540–760, com
origem 63 px acima do chão. Goku e lobos usam colisão curta nos pés. As sombras
acompanham a interpolação, e a ordem de desenho depende do Y dos pés, inclusive
quando jogadores e lobos pertencem a contêineres diferentes.

Vire para um lobo. O anel dourado indica que o alvo está à frente, a até 80 px
na horizontal e 30 px em profundidade. Aperte Ctrl e segure uma direção para sair
após o primeiro contato. A mordida leva 0,20 s para atingir e permite esquiva.
Avance pela direita até a sala 03 e retorne pela esquerda. Nas três salas, teste
a esquiva e o soco em alturas diferentes da estrada.

### Arena do Bear Thief

Atravesse a saída direita da sala 03 para entrar na arena. O combate é manual.
O soco do Goku acerta aos 0,10 s. O chefe fixa o lado do golpe quando levanta a
espada. No terceiro quadro (0,25 s), ele atinge o alvo original se ainda estiver
à frente, a até 82 px na horizontal e 30 px em profundidade. Saia dessa faixa com
W/S ou as setas antes do contato para esquivar. O intervalo entre ataques é de 1,8 s.

## Caça automática de lobos

Nas salas 01, 02 e 03, solte as direções e clique em **Iniciar caça [H]** abaixo
das barras de vida, Ki e XP ou pressione **H**. O personagem procura o lobo vivo mais próximo da sala,
alinha a posição, vira e ataca até o abate. Quando a sala fica vazia, ele espera o
próximo spawn. XP e recuperação de vida seguem as regras normais do golpe final.

Uma direção (WASD ou seta) desliga a caça e devolve o controle manual. Soltar a
tecla mantém o modo manual. O botão **Caça ativa • Parar [H]** e o atalho H também desligam
a caça. O soco em toda a fase respeita o preparo até o contato. Ao trocar de sala,
morrer ou desconectar, o jogador precisa ativar a caça novamente. O personagem
não atravessa saídas sozinho. O recurso funciona com o cliente conectado.

## Inimigos e spawn

A Ilha Kame é a área segura de entrada e respawn. Os três Pilafs de Clean Path
continuam no mapa separado. O servidor seleciona a definição do inimigo pelo
`EnemyId` e pela área de spawn antes de configurar a vida. Todos os jogadores da
mesma sala enfrentam os mesmos atributos.

| Área | Alvo | Nível sugerido | Poder do Goku | Ataque | Defesa | Vida do alvo | XP | Golpes do Goku | Dano recebido por acerto |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 01 | Lobo | 0 | 10 | 4 | 5 | 30 | 25 | 5 | 1 |
| 02 | Lobo | 1 | 110 | 33 | 66 | 330 | 40 | 5 | 7 |
| 03 | Lobo | 4 | 410 | 123 | 246 | 1.230 | 65 | 5 | 28 |
| Arena | Bear Thief | 8 | 810 | 364 | 486 | 8.100 | 500 | 17 | 112 |

Os números supõem Goku sem bônus e todos os socos acertando. Os níveis são
referências para o primeiro percurso. Com 0 XP, quatro lobos da sala 01 rendem
100 XP. O jogador passa a ter 110 de poder e pode derrotar os lobos iniciais com
um golpe. Os ganhos por nível continuam iguais para personagens novos e antigos.

O golpe final em um lobo recupera 20% da vida máxima do autor do abate, arredondados
para baixo, com mínimo de 1 e limite na vida máxima. Os intervalos de ataque dos
lobos são 2,4 / 2,0 / 1,8 s por sala. Os raios de detecção são 170 / 190 / 210 px.
A recuperação foi dimensionada para uma luta contínua contra um lobo por vez no
nível indicado. Atacar vários juntos ou parar de revidar continua oferecendo risco.

Cada `WolfSpawner` mantém no máximo cinco Wolves. A primeira população aparece
quando há jogador na área; depois de uma morte, cada vaga é reposta separadamente
após três segundos. O timer de reposição não avança enquanto a área está vazia.

`BossSpawner` mantém no máximo um Bear Thief. O primeiro spawn fica disponível ao
entrar na arena. A morte inicia um cooldown em memória de 300 segundos, que avança
mesmo sem jogadores; terminado o prazo, o boss reaparece quando houver alguém na
arena. Reiniciar o servidor reinicia esse estado.

Wolves e boss são adicionados a `StageNPCs`, replicado por `StageNpcSpawner`.
Clientes recebem posição, movimento, animação, área e vida, mas não executam spawn,
IA, dano ou recompensa.

## Recompensa e conclusão

Wolves concedem o XP configurado ao jogador do golpe final. O Bear Thief registra
todo peer que causou dano válido durante sua vida. Na morte, recebe XP integral e
conclusão quem participou e ainda está em `bear_thief_boss`.

`Player.CompletedStageIds` mantém o estado replicado em runtime. A persistência usa
a relação genérica `character_completed_stages`, cuja chave composta
`(CharacterId, StageId)` torna a conclusão idempotente. O servidor envia a lista no
mesmo snapshot autoritativo do personagem e solicita o salvamento imediatamente
quando uma nova conclusão ocorre. Repetir o boss continua concedendo XP, mas não
adiciona outra conclusão.

## Extensão

Uma fase futura pode reutilizar `StageArea`, `StageRoute`, os controladores de vagas,
`EnemyDefinition` e o fluxo de conclusão. Seus dados próprios devem definir áreas,
spawn points, inimigos, boss e recompensas sem condicionais na lógica de combate.
