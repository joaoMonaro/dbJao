# Fase 02 · Oolong, o terror da vila

Para liberar **Fases → Oolong → Viajar**, cause dano ao Bear Thief e esteja
na arena quando ele for derrotado. O servidor verifica a conclusão individual
`bear_thief` ao viajar e reconectar. Viajar leva à entrada esquerda dos campos.

## Percurso

| Área | Cenário | Inimigo | Poder de referência | Vida do inimigo | XP |
| --- | --- | --- | ---: | ---: | ---: |
| `oolong_01` | Campos | Javali | 1.010 | 3.030 | 95 |
| `oolong_02` | Vila | Cão de guarda | 1.410 | 4.230 | 125 |
| `oolong_boss` | Praça | Oolong | 1.810 | 14.480 | 850 |

Avance pela direita ou retorne pela esquerda. Os três cenários usam a mesma
faixa de profundidade e o mesmo tempo de contato do soco de Bear Thief.
Cada sala de caça mantém até cinco inimigos compartilhados, com reposição
gradual a cada 3 s enquanto ocupada. O autor do abate recupera 20% da vida máxima.

Pressione **H** nos campos ou na vila para iniciar a caça. Uma direção ou **H**
desliga o modo. Trocar de sala, morrer ou desconectar também encerra a caça.
A praça exige controle manual.

## Transformação

Oolong persegue o jogador mais próximo e, ao se alinhar a até 420 px, alterna
entre javali e cão. Ele fixa a direção e sinaliza a faixa por 0,85 s. Mova-se
para cima ou para baixo até ficar a mais de 30 px do eixo da investida.
Oolong avança até 420 px em 0,6 s, respeita os limites e atinge cada jogador
no máximo uma vez. O servidor verifica o trecho percorrido a cada passo de física.

Na preparação e na investida, Oolong sofre 25% do dano físico normal. Depois
ele volta à forma original, para por 2,5 s e recebe 150% do dano. Aproveite o
aviso **VULNERÁVEL**. Na forma normal, ele pode se aproximar e atacar em corpo
a corpo antes da próxima transformação.

## Vitória

O servidor concede 850 XP a cada jogador que causou dano e ainda está na praça
na vitória. A conclusão `oolong` é individual e usa o mesmo salvamento de
Bear Thief. Repetir a vitória concede XP novamente. O chefe reaparece depois de
300 s se houver alguém na praça. A vitória libera a viagem ao deserto de Yamcha pelo menu Fases.
