using Godot;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

public partial class BearThiefStageIntegrationTest : NetworkManager
{
    private Node2D _players = null!;
    private Node2D _stageNpcs = null!;
    private StageGroup _stage = null!;
    private Player _playerA = null!;
    private Player _playerB = null!;
    private Player _playerWithoutDamage = null!;
    private Player _playerWhoLeft = null!;
    private HuntSpawner _wolfSpawner = null!;
    private BossSpawner _bossSpawner = null!;

    public override void _Ready()
    {
        _players = new() { Name = "Players" };
        _stageNpcs = new() { Name = "StageNPCs" };
        AddChild(_players);
        AddChild(_stageNpcs);

        _playerA = CreatePlayer(2, "character-a", WorldMaps.BearThief01);
        _playerB = CreatePlayer(3, "character-b", WorldMaps.KameHouse);
        _playerWithoutDamage = CreatePlayer(4, "character-c", WorldMaps.KameHouse);
        _playerWhoLeft = CreatePlayer(5, "character-d", WorldMaps.KameHouse);

        _stage = GD.Load<PackedScene>("res://scenes/stages/BearThiefStage.tscn")
            .Instantiate<StageGroup>();
        _wolfSpawner = _stage.GetNode<HuntSpawner>("BearThief01/WolfSpawner");
        _wolfSpawner.RespawnDelay = 0.08f;
        _bossSpawner = _stage.GetNode<BossSpawner>("BearThiefBoss/BossSpawner");
        _bossSpawner.RespawnCooldown = 0.12f;
        AddChild(_stage);

        _ = RunTestsAsync();
    }

    private async Task RunTestsAsync()
    {
        try
        {
            await WaitFrames(3);
            Assert(RunningAsServer && Multiplayer.IsServer(),
                "O teste precisa executar com autoridade do servidor.");
            Node island = GD.Load<PackedScene>("res://scenes/KameHouse.tscn").Instantiate();
            try
            {
                NpcBase[] fixedNpcs = island.GetNode("NPCs").GetChildren().OfType<NpcBase>().ToArray();
                Assert(fixedNpcs.Length == 3 && fixedNpcs.All(npc =>
                    WorldMaps.CleanPathBounds.HasPoint(npc.Position)),
                    "A Ilha Kame deve estar segura e Clean Path deve manter seus três NPCs.");
            }
            finally
            {
                island.Free();
            }
            ValidateAreasAndTransitions();

            Assert(EnemiesInArea(WorldMaps.BearThief01).Length == 5,
                "Área 01 não preencheu exatamente cinco Wolves.");
            Assert(EnemiesInArea(WorldMaps.BearThief02).Length == 0
                && EnemiesInArea(WorldMaps.BearThief03).Length == 0,
                "Spawner gerou Wolves sem jogadores na área.");
            Assert(_wolfSpawner.AliveCount == 5,
                "Contagem autoritativa do WolfSpawner divergiu.");

            StageEnemy wolf = EnemiesInArea(WorldMaps.BearThief01).First();
            var wolfBar = wolf.GetNode<EnemyHealthBar>("VisualRoot/HealthBar");
            float wolfWidth = wolfBar.Size.X;
            Assert(!wolfBar.BossStyle && wolfBar.Position.Y > 0, "Barra do lobo fora de posição.");
            Assert(wolf.Attack == 4 && wolf.Defense == 5 && wolf.MaxHealth == 30,
                "Stats configurados do Wolf não foram aplicados.");
            _playerA.BaseBattlePower = BattlePowerSettings.Default.InitialBattlePower;
            _playerA.Health.CurrentHealth = _playerA.MaxHealth;
            Assert(_playerA.MaxHealth == 10, "Vida inicial inesperada.");
            ValidateLaneCombat(wolf);
            _playerA.Health.CurrentHealth = 6;
            // Advancing a fixed clock avoids frame-time spikes refilling the slot early.
            _wolfSpawner.SetProcess(false);
            long xpBeforeWolf = _playerA.TotalXp;
            for (int punch = 1; punch <= 5; punch++)
            {
                Assert(_playerA.TryApplyServerPhysicalAttack(wolf, 1.0m, out long damage)
                    && damage == 7 && wolf.Health.CurrentHealth == Math.Max(0, 30 - 7 * punch),
                    $"Golpe {punch} do Goku inicial divergiu.");
            }
            Assert(wolfBar.Value == 0 && !wolfBar.IsVisibleInTree(), "Barra visível após a morte do lobo.");
            Assert(_playerA.CurrentHealth == 8, "Abate não restaurou 20% da vida.");

            await WaitFrames(2);
            Assert(_wolfSpawner.AliveCount == 4 && _playerA.TotalXp == xpBeforeWolf + 25,
                "Morte do Wolf não liberou vaga ou não concedeu XP configurado.");
            _wolfSpawner._Process(0.04);
            Assert(_wolfSpawner.AliveCount == 4,
                "Wolf foi reposto antes do RespawnDelay.");
            _wolfSpawner._Process(0.06);
            _wolfSpawner.SetProcess(true);
            Assert(_wolfSpawner.AliveCount == 5,
                "Wolf não foi reposto após o RespawnDelay.");

            foreach (StageEnemy next in EnemiesInArea(WorldMaps.BearThief01).Where(npc => npc.CanAct).Take(3))
            {
                for (int punch = 0; punch < 5; punch++)
                    Assert(_playerA.TryApplyServerPhysicalAttack(next, 1.0m, out _),
                        "Abate interrompido antes do primeiro nível.");
            }
            Assert(_playerA.TotalXp == 100 && _playerA.Level == 1
                && _playerA.BaseBattlePower == 110 && _playerA.CurrentHealth == 115,
                "Quatro lobos devem preparar o Goku para a área 02.");
            ValidatePlayerSprint();
            ValidatePlayerBoundaryTransitions();

            ValidateWolfRoom("BearThief02", 110, 7);
            ValidateWolfRoom("BearThief03", 410, 29);
            _playerA.MapId = WorldMaps.BearThief01;
            _playerA.BaseBattlePower = 810;
            await ValidateAutoHuntAsync();
            MovePlayersToBossArea();
            await WaitFrames(3);
            StageEnemy[] bosses = EnemiesInArea(WorldMaps.BearThiefBoss);
            Assert(bosses.Length == 1 && _bossSpawner.IsBossAlive,
                "A arena não criou exatamente um Bear Thief compartilhado.");
            StageEnemy boss = bosses[0];
            var bossBar = boss.GetNode<EnemyHealthBar>("VisualRoot/HealthBar");
            Assert(bossBar.BossStyle && bossBar.Size.X > wolfWidth
                && bossBar.GetRect().End.Y < 0 && bossBar.MaxValue == boss.MaxHealth,
                "O chefe deve ter uma barra ampliada acima do sprite com o máximo correto.");
            Assert(boss.Attack == 364 && boss.Defense == 486 && boss.MaxHealth == 8100,
                "Stats configurados do Bear Thief não foram aplicados.");

            _playerA.GlobalPosition = WorldMaps.BearThiefBossBounds.GetCenter() + new Vector2(0, 160);
            _playerA.BaseBattlePower = 810;
            _playerA.Health.CurrentHealth = _playerA.MaxHealth;
            ValidateLaneCombat(boss, 116);

            long xpA = _playerA.TotalXp;
            long xpB = _playerB.TotalXp;
            long xpC = _playerWithoutDamage.TotalXp;
            long xpD = _playerWhoLeft.TotalXp;
            Assert(_playerA.TryApplyServerPhysicalAttack(boss, 1.0m, out _),
                "Participação do jogador A não foi registrada.");
            Assert(_playerB.TryApplyServerPhysicalAttack(boss, 1.0m, out long damageB),
                "Participação do jogador B não foi registrada.");
            Assert(_playerWhoLeft.TryApplyServerPhysicalAttack(boss, 1.0m, out _),
                "Participação do jogador que sairia não foi registrada.");
            _playerWhoLeft.MapId = WorldMaps.BearThief03;
            boss.Health.CurrentHealth = checked((int)damageB);
            Assert(bossBar.Value == boss.Health.CurrentHealth && bossBar.Ratio is > 0 and < 1,
                "A barra do chefe não refletiu o dano antes do golpe fatal.");
            Assert(_playerB.TryApplyServerPhysicalAttack(boss, 1.0m, out _),
                "Golpe fatal no Bear Thief foi rejeitado.");
            await WaitFrames(2);

            Assert(_playerA.TotalXp == xpA + 500 && _playerB.TotalXp == xpB + 500,
                "Participantes elegíveis não receberam XP integral do boss.");
            Assert(_playerWithoutDamage.TotalXp == xpC && _playerWhoLeft.TotalXp == xpD,
                "Jogador sem dano ou fora da arena recebeu recompensa.");
            Assert(_playerA.HasCompletedStage(StageIds.BearThief)
                && _playerB.HasCompletedStage(StageIds.BearThief)
                && !_playerWithoutDamage.HasCompletedStage(StageIds.BearThief)
                && !_playerWhoLeft.HasCompletedStage(StageIds.BearThief),
                "Conclusão individual da fase não respeitou participação e presença.");
            Assert(!_playerA.TryCompleteStage(StageIds.BearThief)
                && _playerA.GetCompletedStages().Count == 1,
                "Conclusão da fase não é idempotente.");
            Assert(!_bossSpawner.IsBossAlive && _bossSpawner.RemainingCooldown > 0,
                "Morte do boss não iniciou o cooldown compartilhado.");
            Assert(EnemiesInArea(WorldMaps.BearThiefBoss).Length == 0,
                "Boss permaneceu na arena após a morte.");
            await WaitSeconds(0.06);
            Assert(EnemiesInArea(WorldMaps.BearThiefBoss).Length == 0,
                "Boss reapareceu antes do cooldown.");
            await WaitSeconds(0.09);
            Assert(EnemiesInArea(WorldMaps.BearThiefBoss).Length == 1,
                "Boss não reapareceu após o cooldown.");

            GD.Print("[PASS] Fase Bear Thief validada.");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError($"[BEAR THIEF STAGE TEST] {exception.Message}");
            GetTree().Quit(1);
        }
    }

    private void ValidateAreasAndTransitions()
    {
        string[] areaNames = { "BearThief01", "BearThief02", "BearThief03", "BearThiefBoss" };
        foreach (string areaName in areaNames)
        {
            StageArea area = _stage.GetNode<StageArea>(areaName);
            Assert(area.GetNodeOrNull<Sprite2D>("Lane")?.Texture is not null,
                $"{areaName} precisa da trilha com profundidade.");
            if (area.AreaId == WorldMaps.BearThiefBoss)
            {
                Vector2 spawn = area.GetNode<Marker2D>("BossSpawnPoint").GlobalPosition;
                Assert(BearThiefLane.ClampPosition(spawn) == spawn, "Chefe fora da trilha.");
            }
            else
            {
                foreach (Marker2D point in area.GetNode("WolfSpawnPoints").GetChildren().OfType<Marker2D>())
                    Assert(BearThiefLane.ClampPosition(point.GlobalPosition) == point.GlobalPosition,
                        "Spawn de lobo fora da trilha.");
            }
            Assert(area.GetNodeOrNull<Marker2D>("LeftEntrySpawnPoint") is not null
                && area.GetNodeOrNull<Marker2D>("RightEntrySpawnPoint") is not null,
                $"{areaName} não possui os dois entry spawn points.");
        }

        Assert(StageRoute.TryGetTransition(WorldMaps.BearThief01, 1, out StageTransition right)
            && right.TargetAreaId == WorldMaps.BearThief02
            && right.EntrySide == StageEntrySide.Left,
            "Transição direita da Área 01 está incorreta.");
        Assert(StageRoute.TryGetTransition(WorldMaps.BearThief02, -1, out StageTransition left)
            && left.TargetAreaId == WorldMaps.BearThief01
            && left.EntrySide == StageEntrySide.Right,
            "Transição esquerda da Área 02 está incorreta.");
    }

    private void ValidateWolfRoom(string room, long power, int biteDamage)
    {
        StageArea area = _stage.GetNode<StageArea>(room);
        _playerA.MapId = area.AreaId;
        _playerA.GlobalPosition = area.LeftEntryPosition;
        _playerA.BaseBattlePower = power;
        _playerA.Health.CurrentHealth = _playerA.MaxHealth;
        area.GetNode<HuntSpawner>("WolfSpawner")._Process(0);
        StageEnemy[] wolves = EnemiesInArea(area.AreaId);
        Assert(wolves.Length == 5, $"População incorreta em {room}.");
        ValidateLaneCombat(wolves[0], biteDamage);
    }

    private void ValidateLaneCombat(StageEnemy enemy, int expectedDamage = 1)
    {
        Assert(BearThiefLane.CanPunch(new(80, -30), Vector2.Right, 80)
            && BearThiefLane.CanPunch(new(-80, 30), Vector2.Left, 80)
            && !BearThiefLane.CanPunch(new(-10, 0), Vector2.Right, 80)
            && !BearThiefLane.CanPunch(new(81, 0), Vector2.Right, 80)
            && !BearThiefLane.CanPunch(new(40, 31), Vector2.Right, 80),
            "Alcance frontal ou profundidade incorretos.");

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        MethodInfo start = typeof(Player).GetMethod("StartServerAttack", flags)!;
        MethodInfo tick = typeof(Player).GetMethod("ProcessAuthoritativeTimers", flags)!;
        FieldInfo input = typeof(Player).GetField("_serverInputDirection", flags)!;
        Vector2 spawn = _playerA.GlobalPosition;
        Vector2 enemySpawn = enemy.GlobalPosition;

        int hp = enemy.Health.CurrentHealth;
        _playerA.GlobalPosition = new Vector2(spawn.X, 0);
        _playerA._PhysicsProcess(0.016);
        Assert(_playerA.GlobalPosition.Y + BearThiefLane.FootOffset == 540, "Limite do fundo.");
        _playerA.GlobalPosition = new Vector2(spawn.X, 900);
        _playerA._PhysicsProcess(0.016);
        Assert(_playerA.GlobalPosition.Y + BearThiefLane.FootOffset == 760, "Limite da frente.");
        _playerA.GlobalPosition = spawn;
        _playerA.FacingDirection = Vector2.Right;

        enemy.GlobalPosition = spawn + new Vector2(55, 0);
        int playerHp = _playerA.CurrentHealth;
        double contact = enemy.IsStageBoss ? 0.25 : 0.20;
        enemy._PhysicsProcess(0.01);
        enemy._PhysicsProcess(contact - 0.01);
        Assert(enemy.IsAttacking && _playerA.CurrentHealth == playerHp,
            $"Dano antes do impacto em {enemy.AreaId}.");
        _playerA.GlobalPosition = spawn + new Vector2(0, -36);
        enemy._PhysicsProcess(0.01);
        Assert(_playerA.CurrentHealth == playerHp, "Ataque acertou após esquiva.");
        if (enemy.IsStageBoss)
        {
            _playerA.GlobalPosition = spawn;
            enemy._PhysicsProcess(2.5);
            Assert(enemy.MovementDirection == Vector2.Left, "Espada não virou para o jogador.");
            _playerA.GlobalPosition = spawn + new Vector2(110, 0);
            enemy._PhysicsProcess(contact);
            Assert(_playerA.CurrentHealth == playerHp, "Espada acertou pelas costas.");
        }
        _playerA.GlobalPosition = spawn;
        enemy._PhysicsProcess(2.5);
        enemy._PhysicsProcess(contact);
        enemy._PhysicsProcess(0.05);
        Assert(_playerA.CurrentHealth == playerHp - expectedDamage,
            $"Dano incorreto ou duplicado em {enemy.AreaId}.");

        // Resolve against the target's position at contact, not at the button press.
        enemy.GlobalPosition = spawn + new Vector2(60, 0);
        start.Invoke(_playerA, new object[] { 2 });
        tick.Invoke(_playerA, new object[] { 0.08f });
        Assert(enemy.Health.CurrentHealth == hp, "Dano antes do contato.");
        enemy.GlobalPosition += new Vector2(0, 31);
        tick.Invoke(_playerA, new object[] { 0.55f });
        Assert(enemy.Health.CurrentHealth == hp, "Acertou alvo fora da faixa no impacto.");

        enemy.GlobalPosition = spawn + new Vector2(60, 0);
        start.Invoke(_playerA, new object[] { 2 });
        input.SetValue(_playerA, Vector2.Up);
        _playerA._PhysicsProcess(0.05);
        Assert(_playerA.IsAttacking && _playerA.GlobalPosition == spawn, "Preparo cancelado cedo.");
        _playerA._PhysicsProcess(0.05);
        Assert(enemy.Health.CurrentHealth < hp, "O contato não aplicou dano.");
        int afterHit = enemy.Health.CurrentHealth;
        _playerA._PhysicsProcess(0.08);
        Assert(!_playerA.IsAttacking && _playerA.Velocity.Y < 0, "Movimento preso após contato.");
        input.SetValue(_playerA, Vector2.Zero);
        tick.Invoke(_playerA, new object[] { 0.60f });
        Assert(enemy.Health.CurrentHealth == afterHit, "Golpe duplicado.");
        _playerA.GlobalPosition = spawn;
        enemy.GlobalPosition = enemySpawn;

        enemy.Health.CurrentHealth = hp;
    }

    private async Task ValidateAutoHuntAsync()
    {
        _playerB.SetServerAutoHunt(true);
        Assert(!_playerB.IsAutoHunting, "Caça ativada na Ilha Kame.");

        _wolfSpawner.SetProcess(false);
        await WaitFrames(2);
        StageEnemy[] wolves = EnemiesInArea(WorldMaps.BearThief01).Where(wolf => wolf.CanAct).ToArray();
        Assert(wolves.Length >= 2, "Faltam lobos para validar troca de alvo.");
        Vector2 start = WorldMaps.BearThief01Bounds.Position + new Vector2(800, 610);
        _playerA.GlobalPosition = start;
        _playerA.FacingDirection = Vector2.Right;
        for (int i = 0; i < wolves.Length; i++)
        {
            wolves[i].SetPhysicsProcess(false);
            wolves[i].GlobalPosition = start + (i == 0
                ? new Vector2(-140, -70) : new Vector2(270 + 105 * (i - 1), 60));
        }

        long before = _playerA.TotalXp;
        int beforeKi = _playerA.CurrentMana;
        _playerA.SetServerAutoHunt(true);
        Assert(_playerA.IsAutoHunting && !_playerB.IsAutoHunting, "Caça não é individual.");
        bool approachedLeft = false;
        for (int step = 0; step < 260 && _playerA.TotalXp < before + 50; step++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            approachedLeft |= _playerA.GlobalPosition.X < start.X - 30
                && _playerA.GlobalPosition.Y < start.Y - 10;
        }
        Assert(_playerA.CurrentMana < beforeKi, "A caça não usou a magia do lutador.");
        Assert(approachedLeft && _playerA.TotalXp >= before + 50
            && _playerA.GlobalPosition.X > start.X && _playerA.MapId == WorldMaps.BearThief01,
            "Caça não atravessou a pista, virou ou escolheu outro lobo após o abate.");

        _playerA.MapId = WorldMaps.BearThief02;
        Assert(!_playerA.IsAutoHunting, "A caça continuou após a troca de área.");
        _playerA.GlobalPosition = WorldMaps.GetArrivalPosition(_playerA.MapId);
        _playerA.SetServerAutoHunt(true);
        Assert(_playerA.IsAutoHunting, "Sala 02 rejeitou a caça.");
        _wolfSpawner.SetProcess(true);

        // Defeat the entire pack before allowing the spawner to refill the room.
        HuntSpawner roomTwo = _stage.GetNode<HuntSpawner>("BearThief02/WolfSpawner");
        roomTwo.SetProcess(false);
        roomTwo._Process(0);
        foreach (StageEnemy wolf in EnemiesInArea(WorldMaps.BearThief02))
            Assert(_playerA.TryApplyServerPhysicalAttack(wolf, 1.0m, out _), "Falhou ao limpar sala 02.");
        Assert(roomTwo.AliveCount == 0, "Ainda existem alvos na sala 02.");
        Vector2 waiting = _playerA.GlobalPosition;
        for (int i = 0; i < 50; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Assert(_playerA.IsAutoHunting && _playerA.GlobalPosition == waiting && !_playerA.IsAttacking,
            "O jogador saiu da área de espera ou atacou um alvo de outra sala.");

        long afterClear = _playerA.TotalXp;
        roomTwo._Process(roomTwo.RespawnDelay + 0.1f);
        for (int i = 0; i < 200 && afterClear == _playerA.TotalXp; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Assert(_playerA.TotalXp > afterClear && _playerA.IsAutoHunting,
            "O jogador não retomou a caça quando o lobo reapareceu.");
        roomTwo.SetProcess(true);

        _playerA.MapId = WorldMaps.BearThief03;
        _playerA.GlobalPosition = WorldMaps.GetArrivalPosition(_playerA.MapId);
        long beforeThirdRoom = _playerA.TotalXp;
        _playerA.SetServerAutoHunt(true);
        Assert(_playerA.IsAutoHunting, "Terceira sala recusou a caça.");
        for (int i = 0; i < 240 && _playerA.TotalXp == beforeThirdRoom; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Assert(_playerA.TotalXp > beforeThirdRoom && _playerA.IsAutoHunting,
            "Caça não abateu um lobo com profundidade na sala 03.");
        _playerA.SetServerAutoHunt(false);
        Assert(!_playerA.IsAutoHunting, "Caça permaneceu ligada ao voltar ao manual.");
        _playerA.MapId = WorldMaps.BearThiefBoss;
        _playerA.SetServerAutoHunt(true);
        Assert(!_playerA.IsAutoHunting, "Caça ativada na arena do chefe.");
    }

    private void ValidatePlayerSprint()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        FieldInfo inputField = typeof(Player).GetField("_serverInputDirection", flags)
            ?? throw new InvalidOperationException("Input autoritativo não encontrado.");
        FieldInfo sprintField = typeof(Player).GetField("_serverSprinting", flags)
            ?? throw new InvalidOperationException("Sprint autoritativo não encontrado.");
        AnimatedSprite2D sprite = _playerA.GetNode<AnimatedSprite2D>("VisualRoot/AnimatedSprite2D");
        Vector2 originalPosition = _playerA.GlobalPosition;
        Vector2 originalVelocity = _playerA.Velocity;
        try
        {
            _playerA.GlobalPosition = WorldMaps.BearThief01Bounds.GetCenter();
            inputField.SetValue(_playerA, Vector2.Right);
            sprintField.SetValue(_playerA, false);
            _playerA._PhysicsProcess(0.016);
            Assert(!_playerA.IsSprinting
                && Mathf.IsEqualApprox(_playerA.Velocity.X, _playerA.MoveSpeed)
                && Mathf.IsEqualApprox(sprite.SpeedScale, 1.0f),
                "Caminhada sem Shift não manteve velocidade ou animação padrão.");

            sprintField.SetValue(_playerA, true);
            _playerA._PhysicsProcess(0.016);
            Assert(_playerA.IsSprinting
                && Mathf.IsEqualApprox(_playerA.Velocity.X, _playerA.MoveSpeed * _playerA.SprintSpeedMultiplier)
                && Mathf.IsEqualApprox(sprite.SpeedScale, PlayerMovement.SprintAnimationSpeedScale),
                "Corrida com Shift não aplicou multiplicador ou animação acelerada.");

            inputField.SetValue(_playerA, Vector2.Zero);
            _playerA._PhysicsProcess(0.016);
            Assert(!_playerA.IsSprinting
                && _playerA.Velocity == Vector2.Zero
                && Mathf.IsEqualApprox(sprite.SpeedScale, 1.0f),
                "Jogador parado com Shift não desativou a corrida.");
        }
        finally
        {
            inputField.SetValue(_playerA, Vector2.Zero);
            sprintField.SetValue(_playerA, false);
            _playerA.GlobalPosition = originalPosition;
            _playerA.Velocity = originalVelocity;
        }
    }

    private void ValidatePlayerBoundaryTransitions()
    {
        FieldInfo inputField = typeof(Player).GetField(
            "_serverInputDirection",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Input autoritativo não encontrado.");
        MethodInfo transitionMethod = typeof(Player).GetMethod(
            "TryTransitionAtStageBoundary",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Transição autoritativa não encontrada.");

        _playerA.MapId = WorldMaps.BearThief01;
        _playerA.GlobalPosition = new Vector2(WorldMaps.BearThief01Bounds.End.X - 64, 640);
        inputField.SetValue(_playerA, Vector2.Right);
        Assert((bool)transitionMethod.Invoke(_playerA, null)!
            && _playerA.MapId == WorldMaps.BearThief02
            && _playerA.GlobalPosition.IsEqualApprox(
                _stage.GetNode<StageArea>("BearThief02").LeftEntryPosition),
            "Limite direito não levou ao spawn esquerdo da próxima área.");

        _playerA.GlobalPosition = new Vector2(WorldMaps.BearThief02Bounds.Position.X + 64, 640);
        inputField.SetValue(_playerA, Vector2.Left);
        Assert((bool)transitionMethod.Invoke(_playerA, null)!
            && _playerA.MapId == WorldMaps.BearThief01
            && _playerA.GlobalPosition.IsEqualApprox(
                _stage.GetNode<StageArea>("BearThief01").RightEntryPosition),
            "Limite esquerdo não levou ao spawn direito da área anterior.");
    }

    private Player CreatePlayer(int peerId, string characterId, string mapId)
    {
        Player player = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
        player.Name = peerId.ToString();
        player.OwnerPeerId = peerId;
        player.CharacterId = characterId;
        player.MaxHealth = 100_000_000;
        player.BaseBattlePower = 810;
        player.MapId = mapId;
        player.Position = WorldMaps.GetArrivalPosition(mapId);
        _players.AddChild(player);
        return player;
    }

    private void MovePlayersToBossArea()
    {
        foreach (Player player in new[]
            { _playerA, _playerB, _playerWithoutDamage, _playerWhoLeft })
        {
            player.MapId = WorldMaps.BearThiefBoss;
            player.GlobalPosition = WorldMaps.BearThiefBossBounds.Position
                + new Vector2(140, 640);
        }
    }

    private StageEnemy[] EnemiesInArea(string areaId) =>
        _stageNpcs.GetChildren().OfType<StageEnemy>()
            .Where(enemy => enemy.AreaId == areaId && !enemy.IsQueuedForDeletion())
            .ToArray();

    private async Task WaitFrames(int count)
    {
        for (int index = 0; index < count; index++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task WaitSeconds(double seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
