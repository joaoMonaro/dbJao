# Testes

## Validação rápida antes de commit

Na raiz:

```bash
./scripts/validate.sh
```

O script executa:

```text
dotnet build dbjao.csproj
dotnet build backend/GameBackend.sln
dotnet test backend/GameBackend.sln
importação de assets e cena principal em Godot headless, quando disponível
teste headless da integração Sidra → killer → progressão, quando Godot está disponível
teste headless do feedback visual de dano, quando Godot está disponível
teste headless dos comandos de debug de XP, quando Godot está disponível
teste headless do HUD de combate e modal de perfil, quando Godot está disponível
testes headless das fases Bear Thief e Oolong, quando Godot está disponível
git diff --check e git diff --cached --check
```

Para testar o salvamento com as tentativas automáticas do Npgsql, defina
`DBJAO_TEST_POSTGRES` com a string de conexão de um PostgreSQL descartável cujo
banco comece com `dbjao_test`. O teste aplica as migrações, grava XP e fases,
simula uma falha e relê o personagem em outro contexto. Sem a variável, esse teste é pulado.

O build Godot possui atualmente dois warnings `CS0649` preexistentes em
`NetworkManager.Authentication.cs`. Não introduza warnings adicionais. A suíte possui
30 testes neste baseline, mas automações não devem fixar esse número.

Se Godot não for encontrado, o smoke aparece como `SKIP`. Instale Godot 4.7.2 Mono ou
defina `GODOT_BIN=/caminho/para/o/executavel` antes de validar alterações de cenas,
recursos ou networking. Um skip deve ser informado na entrega.

O executável deve ter a mesma versão do `Godot.NET.Sdk` em `dbjao.csproj`. Versões
diferentes também geram `SKIP`, pois o editor pode reescrever o `.csproj` durante a
importação; uma atualização de Godot deve ser uma mudança separada e intencional.

Antes de concluir, a revisão humana/agentic continua obrigatória:

```bash
git status --short
git diff
git diff --cached  # se houver mudanças staged
```

## Smoke test da API

```bash
cd backend
docker compose up -d --build
docker compose ps
docker compose logs --tail=100 api
curl -sS -o /dev/null -w '%{http_code}\n' \
  http://127.0.0.1:5000/swagger/index.html
```

Esperado: `200`.

## Smoke test headless

Com API ativa:

```bash
cd ..
export GAME_API_URL=http://127.0.0.1:5000
export GAME_SERVER_API_KEY='chave-local'
export GAME_SERVER_ID=local-server-01

godot --headless --path . -- --server
```

Confirme:

- três NPCs fixos inicializados em Clean Path e nenhum na Ilha Kame;
- backend configurado;
- servidor na porta 7000;
- nenhuma janela;
- nenhuma exceção;
- nenhum Player sem peer autenticado.

## Login e seleção de personagens

1. Use uma conta descartável. Confira os campos obrigatórios, os comandos de
   mostrar e ocultar senha, o cadastro e a volta ao login.
2. Faça login com a conta vazia. Crie o primeiro personagem e confirme que o
   cartão dele fica selecionado e o botão de entrada é habilitado.
3. Crie outro personagem, selecione o primeiro e clique em Atualizar. Confira
   o nome, lutador ativo, nível, reset, poder e mapa do personagem selecionado.
4. Complete cinco vagas, incluindo um nome com 20 caracteres. Confira que
   todos os cartões estão acessíveis e a criação fica oculta.
5. Entre no jogo e confirme a identidade selecionada. Se a conexão falhar,
   confira se é possível tentar novamente.

## Teste funcional com dois clientes

1. Suba API, banco e servidor.
2. Cadastre duas contas.
3. Crie um personagem em cada conta.
4. Abra dois clientes.
5. Faça login e selecione personagens diferentes.
6. Confirme peerIds diferentes.
7. Confirme dois Players nos dois clientes.
8. Movimente A e observe em B.
9. Movimente B e observe em A.
10. Viaje para Bear Thief, ataque um lobo e confirme vida idêntica nos dois clientes.
11. Mate um NPC e confirme respawn sincronizado.
12. Feche A e confirme remoção em B.
13. Entre novamente com A e confirme posição/vida persistidas.
14. Com A e B conectados, viaje para Clean Path pelo HUD e confirme que ambos veem os jogadores no mapa.
15. Retorne à Kame House e confirme que os dois clientes recebem as posições oficiais.
16. Desconecte em Clean Path e entre novamente para confirmar mapa e posição persistidos.

Para progressão, conceda XP somente por `Player.AddXp` no servidor de teste.
Confirme que dois clientes veem `TotalXp`, `Level`, `Reset` e `BaseBattlePower`
iguais, que uma concessão atravessa o nível 199 e que a reconexão mantém os quatro
valores sem conceder poder novamente. Confirme também que `MaxHealth` acompanha o
BattlePower e que a barra de HP recebe o novo máximo após Level Up.

Para personagem jogável, confirme que os dois clientes recebem `ActiveCharacterId`,
nome e stats iguais, e que o servidor instancia somente cenas registradas em
`CharacterRegistry`.

O teste `tests/godot/SidraXpIntegrationTest.tscn` valida automaticamente que:

- o ataque do jogador usa Attack derivado contra a Defense 10 do Sidra;
- o ataque de contato do Pilaf usa Attack 17 contra a Defense derivada do jogador;
- o RPC de ataque não aceita um dano final informado pelo cliente;
- dano não fatal não concede XP;
- o peer do golpe fatal recebe a recompensa de XP aplicada pelo Sidra;
- dano repetido durante a mesma morte não duplica a recompensa;
- a recompensa pode causar Level Up e Reset;
- XP excedente é preservado;
- Poder de Luta só aumenta pelos Levels realmente concluídos;
- golpes aceitos geram feedback de dano causado/recebido para o jogador correto;
- golpes rejeitados contra NPC morto não geram feedback visual duplicado;
- o jogador não possui barra de vida no mundo e os NPCs comuns têm uma barra
  compacta, centralizada sob o sprite, que não captura o mouse.

Os testes das fases Bear Thief e Oolong também conferem a barra compacta dos
inimigos e o destaque dos chefes. Verifique no cliente se a barra diminui ao
receber dano, desaparece na morte e deixa o alerta de investida de Oolong legível.

O teste `tests/godot/FloatingDamageNumberTest.tscn` valida o valor exibido, branco para
dano causado, vermelho para dano recebido, fonte e contorno da HUD, posição acima
da barra do chefe, ajuste de valores longos, movimento e remoção após o fade.

O teste `tests/godot/DebugXpCommandsIntegrationTest.tscn` valida `/addxp`, entradas
inválidas, bloqueio quando os comandos estão desabilitados, XP exato do
`/addxpnext`, Reset no Level 199, múltiplos Resets, Poder de Luta por Level,
proteção contra overflow e leitura sem mutação do `/xpinfo`.
Consulte [Comandos de debug de XP](13-comandos-debug-xp.md) para o procedimento
manual e os resultados esperados.

O teste `tests/godot/HudProfileIntegrationTest.tscn` valida o portrait configurável,
o nível junto ao retrato e as barras permanentes de HP/Ki/XP, ausência de stats detalhados no HUD, abertura pelo
portrait, atualização do modal por signals, quatro multiplicadores, fechamento por X
e Esc e ausência de pausa na árvore. Ele também cobre o spawn isolado da Kame House,
os ícones e bônus da mochila, fechamento com Esc, os estados dos cartões da
Bulma, o filtro de coleção completa, o retorno à galeria, a identificação dos marcadores,
a abertura das fases pelo radar e pelo botão do mapa, o seletor horizontal de cinco fases, conteúdo narrativo, estados
atual/disponível/bloqueada, destaque do final da saga e garante que selecionar um
destino não inicia a viagem.

Os testes `PlayableCharacterTests` cobrem o registry, a definição do Goku,
multiplicadores acima e abaixo de 100%, arredondamento para baixo, BattlePower
compartilhado e saturação numérica. O teste Godot dos comandos também verifica Goku
como personagem padrão, stats derivados após Level Up e preservação de
`ActiveCharacterId` na reconexão.

Os testes `PhysicalDamageCalculatorTests` cobrem Attack igual, maior e menor que a
Defense, multiplicador do golpe, arredondamento para baixo, dano mínimo, integração
com os stats do Goku, entradas inválidas e saturação numérica.

`BearThiefStageRulesTests` cobre limite e reposição gradual de Wolves, pausa sem
jogadores, unicidade e cooldown do boss, participação, rota bidirecional e stats das
definições. `BearThiefStageIntegrationTest.tscn` valida as quatro áreas e seus pontos
de entrada, ilha segura, progressão com quatro abates, spawn condicionado, XP de Wolf, boss único,
participantes presentes, conclusão idempotente e respawn após cooldown reduzido no
ambiente de teste.

## Casos de autenticação

### Sem token

Conecte um peer sem enviar token. Após 10 segundos:

- deve ser desconectado;
- nenhum Player deve aparecer.

### Token inválido ou expirado

- deve ser rejeitado;
- servidor não cria Player;
- logs não mostram o token.

### Reutilização

Tente validar a mesma sessão duas vezes:

- primeira: sucesso;
- segunda: `SESSION_ALREADY_CONSUMED`.

### Personagem duplicado

Tente entrar com o mesmo personagem em outro cliente:

```text
CHARACTER_ALREADY_ONLINE
```

A sessão antiga permanece conectada.

### API indisponível

Pare a API antes de autenticar:

```bash
cd backend
docker compose stop api
```

Esperado:

- `AUTH_SERVICE_UNAVAILABLE`;
- nenhum Player;
- servidor e NPCs continuam executando.

## Movimento, combate e respawn

Valide:

- cliente não movimenta jogador remoto;
- servidor limita direção e velocidade;
- ataque fora do alcance não causa dano;
- ataque físico do jogador usa seu Attack derivado e a Defense configurada do NPC;
- contato do Pilaf usa o Attack do NPC contra a Defense derivada do jogador;
- cooldown rejeita spam;
- morto não anda nem ataca;
- respawn aplica snap, sem atravessar o mapa;
- interpolação não altera colisão oficial.

## Entrada tardia e desconexão

- conecte cliente depois que NPCs já se moveram;
- confirme posição atual, sem partir de `(0,0)`;
- conecte durante morte de NPC;
- confirme estado morto atual;
- desconecte durante validação;
- desconecte jogador morto antes do respawn;
- confirme ausência de referências e exceções.

## Teste de internet

Em VPS:

- teste UDP `7000`;
- use o IP/DNS público retornado pela API;
- acompanhe perda de pacotes e latência;
- teste encerramento do servidor;
- teste API indisponível;
- confirme persistência após desconexão real.

Não considere `telnet` ou teste TCP como validação da porta ENet: o jogo usa UDP.

## Movimento e contato nas salas de lobos e na arena de Bear Thief

O teste headless da fase verifica as bordas da trilha, os spawns dos lobos,
a transição de ida e volta, o golpe frontal e o desvio de uma mordida.
Para conferir a apresentação em rede:

1. Com dois clientes em cada uma das três salas de lobos, cruze o outro personagem por cima e por baixo.
   Ambos devem ver quem está na frente pela posição dos pés e das sombras.
2. Vire apenas um jogador para um lobo ao alcance. O anel dourado é individual.
   Dê um soco e confira se todos observam a mesma perda de vida.
3. Segure cima após iniciar o soco. O personagem pode sair do eixo logo após o
   contato. Tentar golpear durante a recuperação ainda respeita o intervalo.
4. Saia da faixa de 30 px durante a preparação da mordida e confira a vida.
   Atravesse 01 → 02 → 03 → arena e retorne. Confira sombras e anel nas quatro áreas.
5. Na arena, saia da faixa ou passe pelas costas do chefe enquanto ele ergue a espada.
   Confira que a esquiva evita o dano e que ficar na frente gera um único acerto
   no terceiro quadro. Confirme que o atalho H não inicia a caça.

## Equilíbrio da jornada inicial

Na cena principal, confirme que o servidor aceita o contêiner de NPCs com os
três Pilafs de Clean Path e que o jogador pode permanecer parado na Ilha Kame
sem receber dano. No mapa, viaje até Bear Thief com Goku de poder 10. Aproxime-se
do primeiro lobo, receba uma mordida e derrote-o. Confira 1 de dano por mordida,
5 socos, 25 XP e recuperação de até 2 HP. Com quatro abates, confira o primeiro
nível e viaje à segunda área. Compare os valores com a tabela da fase.

## Caça de lobos com dois clientes

1. Entre com A e B na sala 01. Ative a caça pelo botão de A. Confira que o
   botão muda para Caça ativa apenas em A e que ambos veem a perseguição e o dano.
2. Durante a perseguição, toque em uma seta e solte. Confira a parada em ambos
   os clientes e aguarde o próximo lobo. A caça só deve voltar ao pressionar H.
3. Deixe A abater dois lobos seguidos. Se B matar o alvo de A, confira que A
   escolhe outro lobo. Sem alvos, aguarde a reposição.
4. Atravesse a saída com controle manual. Na sala 02, ligue pelo H, interrompa com
   WASD e confira a volta ao manual. Faça o mesmo na sala 03. Na arena do chefe
   e na Ilha Kame o botão deve ficar oculto.
5. Desconecte A em caça e confira que B continua normalmente. Ao reconectar,
   A deve estar em modo manual, inclusive após respawn.


## Vila de Oolong

O teste de integração `OolongStageIntegrationTest.tscn` cobre desbloqueio,
entrada pela direita, caça e XP nas duas áreas, combate manual na praça, esquiva,
dano único por investida, alternância de formas, vulnerabilidade e elegibilidade.

1. Abra Fases com dois personagens, um com Bear Thief concluído e outro sem a vitória.
   Confira que somente o primeiro viaja para a fase 02. Confira também a recusa do
   servidor ao solicitar o destino diretamente com o segundo.
2. Com dois participantes liberados, confira as cinco vagas compartilhadas por sala.
   Ative a caça em um cliente e assuma o controle com uma direção. Cruze os limites
   das salas nos dois sentidos. A caça deve permanecer desligada ao chegar.
3. Entre na praça. Deixe um personagem na faixa vermelha e o outro fora dela.
   Compare forma, direção e vida nas duas telas durante a investida. Apenas o
   primeiro deve tomar dano, uma vez. Confira se a transformação seguinte alterna.
4. Derrote Oolong e reconecte. Confira a conclusão `oolong` para quem causou dano
   e ficou na praça, e a ausência de recompensa para quem apenas observou.

## Deserto de Yamcha

`YamchaStageIntegrationTest` verifica bloqueio, caça nas dunas e no cânion,
esquiva, dano único e crédito pela vitória. Com dois clientes na arena,
confira se ambos veem a mesma faixa. Deixe um personagem na faixa e mova o
outro para fora. Confira o HP nos dois clientes e a conclusão individual.
