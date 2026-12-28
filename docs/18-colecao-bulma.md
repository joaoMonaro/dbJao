# Coleção da Bulma

Na Ilha Kame, aproxime-se da Bulma à esquerda da casa. Aperte **E** ou clique
nela. Selecione um retrato para ler a ficha. Os filtros mostram todos os personagens,
os coletados ou os que faltam. **Esc**, o botão de fechar e sair do alcance encerram
a conversa. O jogo continua para os demais jogadores durante a consulta.

## Conta e lutador ativo

Toda conta começa com Goku. A migração AccountBattlePowerAndCollection copia
o maior poder entre os saves da conta e reúne seus lutadores sem duplicatas.
Os campos oficiais são `users.BaseBattlePower` e `users.CollectedFighters`.
Os campos antigos de personagem permanecem disponíveis para compatibilidade.
Os níveis concluídos em qualquer slot aumentam o poder da conta. XP, nível, reset,
mapa, etapas concluídas, lutador ativo e mochila continuam no save. Toda a coleção
usa as peças equipadas nesse save. O poder e as peças permanecem ao trocar de lutador.

Na ficha, veja a raridade, o total dos percentuais e os valores finais com equipamento.
Selecione **Jogar com** perto da Bulma para usar um lutador coletado. O servidor preserva
os pontos de vida faltantes e impede trocas que deixariam a vida em zero.
A troca é salva imediatamente e replicada aos demais jogadores.

## Magia exclusiva

Selecione uma carta para conferir sua técnica, custo e tempo de recarga. As fichas
mostram o ataque mágico com os bônus do save. Na luta, use **Q** ou o botão da
magia. Detalhes de alcance e execução em [combate](05-multiplayer-godot.md#magias-e-caça-automática).

## Balanceamento e formas

`scripts/Characters/CharacterRegistry.cs` define o elenco. Atributos recebem
o poder da conta multiplicado pelo coeficiente, arredondado para baixo, depois
os bônus de equipamento. A soma dos quatro percentuais segue o orçamento de
cada raridade. Esses percentuais descrevem atributos, sem relação com chance de drop.

| Raridade | Total | Lutadores |
|---|---:|---|
| Comum | 400% | Goku e Oolong |
| Incomum | 440% | Bear Thief e Bulma |
| Raro | 480% | Yamcha e Monster Carrot |
| Épico | 520% | Imperador Pilaf |
| Lendário | 560% | Mestre Kame |

Cada transformação futura recebe ID, índice de retrato, raridade e multiplicadores
próprios. O catálogo inclui os oito lutadores da saga inicial. Cada nova entrada
precisa de um retrato e um sprite de mapa. A posse é independente das vitórias em
fases. As cápsulas ainda estão pendentes.
