# Goku: conjunto visual integrado

A cena Player usa o Goku adulto em três quartos, com 192×192 por quadro,
alpha binário e uma paleta compartilhada de 32 cores. A pose de repouso mede
50×121 px e chega a 122 px na inspiração. Pilaf mantém 36×68 px. A linha de apoio
é y = 159 em todas as poses, com âncora horizontal em x = 96.

| Animação | Asset em uso | Quadros | Reprodução |
|---|---|---|---|
| Parado | [idle_front.png](../../../assets/frame/goku/idle/idle_front.png) e [idle_breath.png](../../../assets/frame/goku/idle/idle_breath.png) | 2 | 2 FPS, loop |
| Movimento | [player_walk_sheet.png](../../../assets/sheets/goku/walk/player_walk_sheet.png) | 4 | 8 FPS, loop |
| Ataque | [attack.png](../../../assets/sheets/goku/attack/attack.png) | 6 | 10 FPS, sem loop |

A sequência de ataque representa dois socos em uma única ação de 0,6 s.
O dano continua sob controle do servidor. Para conferir a cena após a importação,
execute `godot --headless --path . --script res://output/imagegen/goku-complete/check_player.gd`.

## Histórico da versão anterior

Os arquivos de produção, medidas e prévias abaixo registram o conjunto anterior.

- [Prévia animada com comparação de porte](preview.gif).
- [Todos os quadros](overview.png).
- [Medidas e paleta](manifest.json).

O idle anterior tinha área visível de 64×128. As demais poses variam sua área visível
conforme o movimento, com escala fixa por sheet. Todas apoiam os pés na linha
159. As sequências são voltadas para a direita; a cena espelha para a esquerda.
O movimento vertical reutiliza essa apresentação, conforme o comportamento atual.

## Produção

Foi usada a ferramenta integrada de geração de imagens, com a nova referência
frontal e o acabamento do personagem pequeno como entradas. Os prompts e
resultados brutos estão nesta pasta:

- [Movimento](walk-prompt.txt) e [imagem gerada](walk-generated.png).
- [Ataque](attack-prompt.txt) e [imagem gerada](attack-generated.png).
- [Produção da referência frontal](../goku-normal/README.md).

O acabamento por script foi autorizado: remove ruído de alpha, mantém o corpo
conectado, aplica nearest e a paleta da referência sem dithering. O alinhamento
horizontal usa os quadris, evitando recentralizar o personagem quando estende
um braço. O ajuste vertical corrige o arredondamento da sola após a redução.

Para reproduzir, com Pillow instalado, na raiz do repositório:

```bash
python3 output/imagegen/goku-complete/finalize.py
```

A pasta contém `.gdignore`: materiais de produção não são importados pelo jogo.

## Integração e validação

`scenes/Player.tscn` recorta células inteiras de 192×192. `scripts/Player.cs`
usa escala 1 e origem uniforme em todas as animações. Os limites anteriores
do viewport foram preservados explicitamente, para que o novo padding
transparente não altere a área de movimento. A duração do ataque continua
em 0,6 segundo, sem alterar dano, alcance, cooldown, colisões ou RPCs.

Com Godot 4.7.2 Mono disponível, executar na raiz:

```bash
GODOT_BIN=/caminho/para/godot ./scripts/validate.sh
/caminho/para/godot --headless --path . --script output/imagegen/goku-complete/check_player.gd
```

A verificação adicional instancia a cena real e confere os 11 quadros, os pés,
a reprodução, as transições, o espelhamento, a escala e os limites do viewport.
Ela não substitui uma sessão multiplayer com jogadores autenticados.
