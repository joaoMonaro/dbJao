---
name: create-character
description: Cria, adapta e revisa a arte de personagens, NPCs, inimigos e chefes do dbJao em pixel art. Use para sprites de mapa, porte, proporções, idle, animação, spritesheets e prévias ao lado do Goku. Para cadastro de conta, atributos, drops ou retratos de interface sem sprite de mapa, use o fluxo da funcionalidade correspondente.
---

# Personagens do dbJao

## Antes de desenhar

1. Leia `docs/14-padroes-de-personagens.md` na raiz. Confira a cena de destino, região do atlas, escala dos pais, posição dos pés, filtro e zoom. Ao implementar mecânicas, combine com `create-feature`.
2. Abra `assets/frame/goku/idle/idle_front.png` e a última referência aprovada do personagem. Compare com o Goku em `scenes/Player.tscn` na ilha. Use o sprite do mapa como referência visual. Retratos do álbum e ilustrações de interface têm outra resolução.
3. Escolha o porte pela estatura e anatomia. Registre a altura visível pretendida em pixels e em relação ao Goku. Consulte o guia para portes pequeno e grande. Para um adulto comum da ilha, use a faixa da Ilha Kame. Só aumente essa diferença com uma justificativa de porte ou direção do usuário.

## Produzir a pose de referência

- Gere uma pose em pé com a referência do Goku anexada. Peça corpo inteiro, fundo transparente, silhueta clara, contorno escuro com degraus de um pixel, sombras em blocos e luz do alto à esquerda. Mantenha a identidade de cada personagem.
- Separe sprite de mapa, retrato e efeitos. Confira olhos, dedos, cabelo, acessórios, borda e solas na grade final. Revise manualmente pixels perdidos, ruído e halos da geração. A imagem gerada é uma matriz de trabalho até passar pelas verificações.
- Exporte a célula final em escala nativa e use nearest no Godot. Preserve a mesma densidade de pixels do Goku. Trate diferenças de porte no desenho e na ocupação do canvas. Evite compensar ilustrações grandes com escala fracionária no nó.

## Conferir antes de integrar

Execute na raiz com Godot Mono. O primeiro comando mede a referência e audita os NPCs atuais. O segundo valida o PNG de uma pose frontal individual, inclusive fora de `res://`.

```bash
"$GODOT_BIN" --headless --path . --script res://.agents/skills/create-character/scripts/check.gd
"$GODOT_BIN" --headless --path . --script res://.agents/skills/create-character/scripts/check.gd -- assets/frame/goku/idle/idle_front.png ilha 121
```

Troque o caminho, o porte (`pequeno`, `normal`, `ilha`, `grande`) e a altura pelo alvo escolhido. A auditoria das cenas é informativa. O teste de PNG retorna código 1 se houver falha de canvas, altura, apoio vertical, transparência ou corte. Ele mede a área com alpha positivo, e imprime também o núcleo de alpha ≥ 50% para diagnosticar halos. Inspecione centralização, espessura, paleta e leitura visualmente.

Mostre uma captura no cenário em 1:1 com Goku e o candidato no mesmo plano, pés no mesmo chão e sem zoom individual. Inclua os vizinhos se houver NPCs próximos. Informe as medidas e identifique a prévia como proposta até a aprovação. Quando o pedido for de prévia, aguarde a escolha do usuário antes de substituir os recursos ou gerar as animações.

## Integração

Registre porte, medidas, âncora, paleta e referência na ficha. Derive todos os quadros da mesma pose aprovada. Confira a transição do último quadro para o primeiro, movimento em profundidade, sombras, colisão, área de conversa, títulos e HUD. Execute `bash scripts/validate.sh` e revise a cena em jogo ao integrar.
