using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class YamchaStageIntegrationTest : NetworkManager
{
    private Node2D _players = null!;
    private Node2D _stageNpcs = null!;
    private Player _attacker = null!;
    private Player _spectator = null!;
    private Player _lockedPlayer = null!;

    public override void _Ready()
    {
        _players = new() { Name = "Players" };
        _stageNpcs = new() { Name = "StageNPCs" };
        AddChild(_players);
        AddChild(_stageNpcs);

        _attacker = CreatePlayer(2, "yamcha-a", WorldMaps.KameHouse);
        _spectator = CreatePlayer(3, "yamcha-b", WorldMaps.KameHouse);
        _lockedPlayer = CreatePlayer(4, "yamcha-c", WorldMaps.KameHouse);
        _attacker.TryCompleteStage(StageIds.Oolong);
        _ = RunTestsAsync();
    }

    private async Task RunTestsAsync()
    {
        try
        {
            var desert = GD.Load<PackedScene>("res://scenes/stages/YamchaStage.tscn")
                .Instantiate<StageGroup>();
            AddChild(desert);
            await WaitFrames(3);
            Assert(desert.TryGetEntryPosition(WorldMaps.Yamcha02, StageEntrySide.Right, out Vector2 entry)
                && WorldMaps.GetMapIdAt(entry) == WorldMaps.Yamcha02
                && BearThiefLane.ClampPosition(entry) == entry, "Entrada direita do deserto fora da trilha.");
            Assert(_attacker.CanAccessArea(WorldMaps.Yamcha01)
                && !_lockedPlayer.CanAccessArea(WorldMaps.Yamcha01)
                && !_lockedPlayer.CanAccessArea(WorldMaps.YamchaBoss),
                "O deserto exige vitória contra Oolong.");
            foreach (var (room, enemyId) in new[]
            {
                (WorldMaps.Yamcha01, EnemyRegistry.DogId),
                (WorldMaps.Yamcha02, EnemyRegistry.WolfId),
            })
            {
                _attacker.MapId = room;
                _attacker.GlobalPosition = WorldMaps.GetArrivalPosition(room);
                await WaitFrames(3);
                StageEnemy[] enemies = EnemiesInArea(room);
                Assert(enemies.Length == 5 && enemies.All(npc => npc.EnemyId == enemyId),
                    $"Inimigos incorretos na área {room}.");
                Assert(enemies.All(npc => !npc.GetNode<EnemyHealthBar>("VisualRoot/HealthBar").BossStyle),
                    $"Barra de chefe indevida em {room}.");
                long before = _attacker.TotalXp;
                Assert(!_attacker.IsAutoHunting, "Caça reiniciada na troca de área.");
                _attacker.SetServerAutoHunt(true);
                for (int frame = 0; frame < 420 && before == _attacker.TotalXp; frame++)
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Assert(_attacker.TotalXp > before && _attacker.IsAutoHunting,
                    $"Caça não alcançou o inimigo em {room}.");
            }

            _attacker.MapId = WorldMaps.YamchaBoss;
            _attacker.GlobalPosition = WorldMaps.GetArrivalPosition(_attacker.MapId);
            _attacker.SetServerAutoHunt(true);
            Assert(!_attacker.IsAutoHunting, "Caça permitida na arena.");
            await WaitFrames(3);
            Yamcha boss = (Yamcha)EnemiesInArea(WorldMaps.YamchaBoss).Single();
            boss.SetPhysicsProcess(false);
            _attacker.BaseBattlePower = 2810;
            _attacker.Health.CurrentHealth = _attacker.MaxHealth;
            Vector2 start = boss.GlobalPosition;
            _attacker.GlobalPosition = start + new Vector2(-200, 0);
            _spectator.MapId = WorldMaps.YamchaBoss;
            _spectator.TryCompleteStage(StageIds.Oolong);
            _spectator.GlobalPosition = start + new Vector2(-320, 60);
            int hpA = _attacker.CurrentHealth;
            int hpB = _spectator.CurrentHealth;
            long beforeBoss = _attacker.TotalXp;
            Assert(boss.EnemyId == StageIds.Yamcha && boss.IsStageBoss
                && boss.IncomingPhysicalMultiplier == 1m, "Identidade ou dano base incorreto.");
            boss._PhysicsProcess(0.01);
            Assert(_attacker.CurrentHealth == hpA, "Dano antes do fim do aviso.");
            _attacker.GlobalPosition += Vector2.Up * 60;
            _spectator.GlobalPosition = start + new Vector2(-320, 0);
            boss._PhysicsProcess(0.91);
            Assert(_attacker.CurrentHealth == hpA && _spectator.CurrentHealth < hpB,
                "A rajada deve respeitar a esquiva e atingir quem entrou na faixa.");
            int afterHit = _spectator.CurrentHealth;
            boss._PhysicsProcess(0.2);
            Assert(_spectator.CurrentHealth == afterHit && boss.IncomingPhysicalMultiplier > 1m,
                "Dano repetido ou janela de contra-ataque ausente.");
            _attacker.GlobalPosition = start + new Vector2(-55, 0);
            boss.Health.CurrentHealth = 1;
            Assert(_attacker.TryApplyServerPhysicalAttack(boss, 1m, out _)
                && _attacker.TotalXp == beforeBoss + 1200 && _attacker.HasCompletedStage(StageIds.Yamcha)
                && !_spectator.HasCompletedStage(StageIds.Yamcha),
                "Recompensa ou conclusão indevida do deserto.");

            GD.Print("[PASS] Fase Yamcha validada.");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError($"[YAMCHA] {exception}");
            GetTree().Quit(1);
        }
    }

    private Player CreatePlayer(int peerId, string characterId, string mapId)
    {
        Player player = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
        player.Name = peerId.ToString();
        player.OwnerPeerId = peerId;
        player.CharacterId = characterId;
        player.MaxHealth = 2810;
        player.BaseBattlePower = 2810;
        player.MapId = mapId;
        player.Position = WorldMaps.GetArrivalPosition(mapId);
        _players.AddChild(player);
        return player;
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

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
