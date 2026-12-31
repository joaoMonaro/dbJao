using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class OolongStageIntegrationTest : NetworkManager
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

        _attacker = CreatePlayer(2, "oolong-a", WorldMaps.KameHouse);
        _spectator = CreatePlayer(3, "oolong-b", WorldMaps.KameHouse);
        _lockedPlayer = CreatePlayer(4, "oolong-c", WorldMaps.KameHouse);
        _attacker.TryCompleteStage(StageIds.BearThief);
        _ = RunTestsAsync();
    }

    private async Task RunTestsAsync()
    {
        try
        {
            var village = GD.Load<PackedScene>("res://scenes/stages/OolongStage.tscn")
                .Instantiate<StageGroup>();
            AddChild(village);
            await WaitFrames(3);
            Assert(village.TryGetEntryPosition(WorldMaps.Oolong02, StageEntrySide.Right, out Vector2 entry)
                && WorldMaps.GetMapIdAt(entry) == WorldMaps.Oolong02
                && BearThiefLane.ClampPosition(entry) == entry, "Entrada direita da vila fora da trilha.");
            Assert(_attacker.CanAccessArea(WorldMaps.Oolong01)
                && !_lockedPlayer.CanAccessArea(WorldMaps.Oolong01)
                && !_lockedPlayer.CanAccessArea(WorldMaps.OolongBoss),
                "A vila exige participação na vitória contra Bear Thief.");
            foreach (var (room, enemyId) in new[]
            {
                (WorldMaps.Oolong01, EnemyRegistry.BoarId),
                (WorldMaps.Oolong02, EnemyRegistry.DogId),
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
                for (int frame = 0; frame < 300 && before == _attacker.TotalXp; frame++)
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Assert(_attacker.TotalXp > before && _attacker.IsAutoHunting,
                    $"Caça não alcançou o inimigo em {room}.");
            }

            _attacker.MapId = WorldMaps.OolongBoss;
            _attacker.GlobalPosition = WorldMaps.GetArrivalPosition(_attacker.MapId);
            _attacker.SetServerAutoHunt(true);
            Assert(!_attacker.IsAutoHunting, "Caça permitida na praça.");
            await WaitFrames(3);
            Oolong boss = (Oolong)EnemiesInArea(WorldMaps.OolongBoss).Single();
            var bar = boss.GetNode<EnemyHealthBar>("VisualRoot/HealthBar");
            var hint = boss.GetNode<Label>("VisualRoot/Hint");
            Assert(bar.BossStyle && bar.MaxValue == boss.MaxHealth && bar.GetRect().End.Y < 0
                && hint.GetRect().End.Y < bar.Position.Y,
                "A barra de Oolong deve ficar entre a dica da forma e o sprite.");
            boss.SetPhysicsProcess(false);
            _attacker.BaseBattlePower = 1810;
            _attacker.Health.CurrentHealth = _attacker.MaxHealth;
            Vector2 start = boss.GlobalPosition;
            _attacker.GlobalPosition = start + new Vector2(-200, 0);
            _spectator.MapId = WorldMaps.OolongBoss;
            _spectator.TryCompleteStage(StageIds.BearThief);
            _spectator.GlobalPosition = start + new Vector2(-320, 60);
            int hpA = _attacker.CurrentHealth;
            int hpB = _spectator.CurrentHealth;
            long beforeBoss = _attacker.TotalXp;
            Assert(boss.EnemyId == StageIds.Oolong && boss.IsStageBoss
                && boss.IncomingPhysicalMultiplier == 1m, "Identidade ou dano base incorreto.");
            boss._PhysicsProcess(0.01);
            Assert(boss.CurrentForm == Oolong.Form.Warning && boss.UseBoar,
                "Oolong não sinalizou a forma de javali.");
            Assert(_attacker.TryApplyServerPhysicalAttack(boss, 1m, out long reduced)
                && reduced > 0, "Golpe na transformação não registrou dano.");
            boss._PhysicsProcess(0.86);
            Assert(boss.CurrentForm == Oolong.Form.Charging && _attacker.CurrentHealth == hpA,
                "Dano ainda na preparação.");
            for (int step = 0; step < 14; step++)
                boss._PhysicsProcess(0.05);
            Assert(_attacker.CurrentHealth == hpA - 251 && _spectator.CurrentHealth == hpB,
                "Investida deveria acertar uma vez e respeitar a esquiva em profundidade.");
            Assert(boss.CurrentForm == Oolong.Form.Exhausted
                && _attacker.TryApplyServerPhysicalAttack(boss, 1m, out long vulnerable)
                && vulnerable > reduced * 5, "Oolong não ficou vulnerável depois da investida.");
            boss._PhysicsProcess(2.6);
            Assert(boss.CurrentForm == Oolong.Form.Normal && !boss.UseBoar,
                "Oolong não alternou a próxima transformação.");
            _spectator.GlobalPosition = WorldMaps.GetArrivalPosition(WorldMaps.OolongBoss);
            boss._PhysicsProcess(1.6);
            Assert(boss.CurrentForm == Oolong.Form.Warning
                && boss.GetNode<Polygon2D>("VisualRoot/Warning").Visible
                && boss.GetNode<AnimatedSprite2D>("VisualRoot/AnimatedSprite2D").SpriteFrames == boss.DogFrames,
                "Segunda investida sem aviso ou forma de cão.");
            boss._PhysicsProcess(0.86);
            Assert(boss.CurrentForm == Oolong.Form.Charging && !boss.UseBoar,
                "Forma de cão não entrou em movimento.");
            boss.Health.CurrentHealth = 1;
            Assert(_attacker.TryApplyServerPhysicalAttack(boss, 1m, out _)
                && _attacker.TotalXp == beforeBoss + 850 && _attacker.HasCompletedStage(StageIds.Oolong)
                && !_spectator.HasCompletedStage(StageIds.Oolong),
                "Recompensa ou conclusão indevida da vila.");

            GD.Print("[PASS] Fase Oolong validada.");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError($"[OOLONG] {exception}");
            GetTree().Quit(1);
        }
    }

    private Player CreatePlayer(int peerId, string characterId, string mapId)
    {
        Player player = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
        player.Name = peerId.ToString();
        player.OwnerPeerId = peerId;
        player.CharacterId = characterId;
        player.MaxHealth = 1810;
        player.BaseBattlePower = 1810;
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
