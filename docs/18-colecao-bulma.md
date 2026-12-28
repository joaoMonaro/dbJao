# Coleção da Bulma

Na Ilha Kame, aproxime-se da Bulma à esquerda da casa. Aperte **E** ou clique
nela. Selecione um retrato para ler a ficha. Os filtros mostram todos os personagens,
os coletados ou os que faltam. **Esc**, o botão de fechar e sair do alcance encerram
a conversa. O jogo continua para os demais jogadores durante a consulta.

Cada personagem salvo começa com Goku. O campo `characters.CollectedFighters`
guarda os IDs de posse. A migração AddFighterCollection também inicializa os saves
antigos. A API entrega esses IDs na validação da sessão e o servidor responde
somente ao dono, após confirmar o mapa e a distância. Salvar XP e equipamentos
preserva a coleção.

O catálogo de apresentação em `scripts/ui/CollectionModal.cs` usa os oito primeiros
quadros de `assets/collection/classic.png`. O último quadro contém a Bulma na ilha.
O catálogo inclui os cinco chefes previstos no mapa, Goku e os dois moradores da ilha.
A posse é independente das vitórias em fases. Goku é o único lutador jogável nesta
versão. A conversa serve para consulta e preserva o lutador ativo.
