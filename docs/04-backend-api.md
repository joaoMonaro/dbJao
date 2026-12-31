# API e PostgreSQL

## Responsabilidade

`backend/GameBackend.Api` contém a API de contas e persistência. Ela não é o
servidor em tempo real.

Estrutura principal:

```text
GameBackend.Api/
├── Authentication/
├── Configuration/
├── Controllers/
├── Data/
├── DTOs/
├── Entities/
├── Extensions/
├── Middleware/
├── Repositories/
└── Services/
```

## Endpoints

| Método | Rota | Autenticação |
|---|---|---|
| POST | `/api/auth/register` | pública |
| POST | `/api/auth/login` | pública |
| POST | `/api/auth/forgot-password` | pública, resposta genérica |
| POST | `/api/auth/reset-password` | pública, token de uso único |
| GET | `/api/characters` | JWT |
| GET | `/api/characters/{id}` | JWT |
| POST | `/api/characters` | JWT |
| POST | `/api/game-sessions` | JWT |
| POST | `/api/internal/game-sessions/validate` | API Key interna |
| PUT | `/api/internal/characters/{id}/state` | API Key interna |

O usuário só consulta personagens da própria conta. O endpoint interno nunca deve
ser exposto sem a chave e proteção de rede.

## Entidades

### User

- `Id`, `Username`, `Email`, `PasswordHash`;
- `IsBlocked`;
- datas de criação e atualização.

### Character

- dono, nome, `TotalXp` histórico (`bigint`), `Level` (0 a 199), `Reset` (`bigint`)
  e `BaseBattlePower` (`bigint`);
- `ActiveCharacterId`, que referencia a definição jogável ativa;
- vida atual e máxima;
- mapa e posição persistida;
- datas de criação e atualização.

### GameSession

- usuário e personagem;
- hash do token;
- criação, expiração e consumo;
- servidor que consumiu.

### CharacterCompletedStage

- relação genérica entre personagem e identificador de fase concluída;
- chave composta por `CharacterId` e `StageId`, impedindo duplicação;
- `CompletedAt` registra a primeira conclusão;
- a lista é carregada na validação da sessão e salva de forma monotônica no snapshot
  autoritativo do personagem.

### CharacterItem

- tabela `character_items` com instâncias independentes de equipamentos e itens;
- chave primária global `Id` (`uuid`), impedindo que dois personagens possuam a mesma instância;
- `CharacterId` (FK `ON DELETE CASCADE`), `DefinitionId`, `Quantity` (`>= 1`), `BagSlot` (`0..19` ou nulo) e `EquipSlot` (`hands`, `body`, `feet`, `accessory` ou nulo);
- check constraint garante exclusividade entre `BagSlot` e `EquipSlot`, e índices únicos parciais evitam colisão de slots por personagem;
- a migration `ReplaceBitmaskWithCharacterItems` converte os antigos bitmasks `OwnedItems` e `EquippedItems` em instâncias reais (`Up`) e reverte de volta aos bits das 3 peças básicas (`Down`).

O salvamento na desconexão e nas operações de inventário usa uma única transação para o personagem, `character_items` (sincronizado com `InventoryRevision` monotônica) e fases concluídas. Em caso de falha transitória, o EF Core repete a transação inteira.

O token puro só é retornado uma vez e nunca é salvo.

## Configuração

As configurações suportam o padrão de variáveis ASP.NET:

```text
ConnectionStrings__DefaultConnection
Jwt__Issuer
Jwt__Audience
Jwt__Secret
Jwt__ExpirationMinutes
GameSession__ExpirationSeconds
GameSession__MaxPendingSessionsPerUser
GameServer__InternalApiKey
GameServer__DefaultHost
GameServer__DefaultPort
Database__ApplyMigrationsOnStartup
Swagger__Enabled
```

## Rate limiting atual

- login: 10 solicitações por minuto por IP;
- criação de sessão: 10 por minuto por usuário/IP;
- endpoints internos: 240 por minuto por IP.

## Migrations

Restaurar ferramenta:

```bash
cd backend
dotnet tool restore
```

Criar:

```bash
dotnet tool run dotnet-ef migrations add NomeDaMigration \
  --project GameBackend.Api/GameBackend.Api.csproj \
  --startup-project GameBackend.Api/GameBackend.Api.csproj \
  --output-dir Data/Migrations
```

Listar:

```bash
dotnet tool run dotnet-ef migrations list \
  --project GameBackend.Api/GameBackend.Api.csproj \
  --startup-project GameBackend.Api/GameBackend.Api.csproj
```

O container aplica migrations pendentes no startup. Revise a migration gerada antes
de versioná-la, principalmente constraints e migração de dados existentes.

`AddCharacterProgression` renomeia a coluna antiga `Experience` para `TotalXp`,
preserva seu valor e reconstrói `Level`/`Reset` com a curva inicial. O estado salvo
pelo servidor inclui os três campos. O banco rejeita níveis fora de 0 a 199,
Reset negativo e TotalXp negativo.

`AddCharacterBattlePower` adiciona o Poder de Luta permanente com valor inicial 10.
Para personagens existentes, a migration executa o backfill
`10 + (((Reset * 200) + Level) * 100)` usando aritmética `numeric` do PostgreSQL e
limita o resultado a `long.MaxValue`. O estado salvo pelo servidor não permite reduzir
`BaseBattlePower`, e o banco rejeita valores abaixo de 10. `MaxHealth` é atualizado
pelo servidor dedicado com o valor derivado do BattlePower e da definição ativa;
`CurrentHealth` continua validado no intervalo de zero até esse máximo.

`AddActivePlayableCharacter` adiciona `ActiveCharacterId` como texto obrigatório com
valor padrão `goku`. O default não nulo faz o backfill dos personagens existentes. O
banco valida que o identificador não seja vazio; a existência da definição é validada
pelo servidor do jogo, que possui o registry de dados de gameplay.

`AddCharacterStageCompletions` cria `character_completed_stages` com chave composta e
remoção em cascata junto ao personagem. Não há colunas específicas por fase.

## Inspecionar PostgreSQL

```bash
cd backend
docker compose exec postgres \
  psql -U game_backend -d game_backend
```

Comandos úteis no `psql`:

```sql
\dt
SELECT * FROM "__EFMigrationsHistory";
SELECT "Id", "Username", "Email" FROM users;
SELECT "Id", "Name", "ActiveCharacterId", "BaseBattlePower", "CurrentHealth", "MapId"
FROM characters;
```

Não publique a porta `5432` em produção sem necessidade.

## Testes

```bash
dotnet test backend/GameBackend.sln
```

Os testes de sessão cobrem expiração, uso único, concorrência, propriedade do
personagem, chave interna e hashing.
