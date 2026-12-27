using Godot;
using System;
using System.Collections.Generic;

public partial class HuntSpawner : Node
{
    [Export] public string AreaId { get; set; } = string.Empty;
    [Export] public int MaxAlive { get; set; } = 5;
    [Export] public float RespawnDelay { get; set; } = 3.0f;
    [Export] public PackedScene? EnemyScene { get; set; }
    [Export] public NodePath SpawnPointsPath { get; set; } = new("../SpawnPoints");
    [Export] public NodePath PlayersPath { get; set; } = new("../../../Players");
    [Export] public NodePath NpcContainerPath { get; set; } = new("../../../StageNPCs");

    public int AliveCount => _rules?.AliveCount ?? 0;

    private RespawnSlotController? _rules;
    private Node? _spawnPoints;
    private Node2D? _players;
    private Node2D? _npcContainer;
    private readonly List<Marker2D> _markers = [];
    private int _nextMarkerIndex;
    private long _spawnSequence;
    private bool _activated;

    public override void _Ready()
    {
        try
        {
            _rules = new(MaxAlive, RespawnDelay);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            GD.PushError($"[HUNT SPAWNER] Configuração inválida: {exception.Message}");
            SetProcess(false);
            return;
        }

        _spawnPoints = GetNodeOrNull(SpawnPointsPath);
        _players = GetNodeOrNull<Node2D>(PlayersPath);
        _npcContainer = GetNodeOrNull<Node2D>(NpcContainerPath);
        if (_spawnPoints is not null)
        {
            foreach (Node child in _spawnPoints.GetChildren())
            {
                if (child is Marker2D marker)
                    _markers.Add(marker);
            }
        }

        if (EnemyScene is null || _players is null || _npcContainer is null || _markers.Count == 0)
        {
            GD.PushError($"[HUNT SPAWNER] Dependências ausentes em {GetPath()}.");
            SetProcess(false);
        }
    }

    public override void _Process(double delta)
    {
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || _rules is null)
            return;

        bool hasPlayers = HasPlayersInArea();
        if (!_activated && hasPlayers)
        {
            int initialCount = _rules.GetInitialSpawnCount(hasPlayers);
            for (int index = 0; index < initialCount; index++)
            {
                if (!TrySpawnOne())
                    break;
            }
            _activated = true;
            return;
        }

        if (_activated && _rules.Advance(delta, hasPlayers))
            TrySpawnOne();
    }

    private bool TrySpawnOne()
    {
        if (_rules is null || EnemyScene is null || _npcContainer is null
            || _rules.AliveCount >= _rules.MaxAlive)
        {
            return false;
        }

        Marker2D? marker = FindAvailableMarker();
        if (marker is null)
            return false;

        StageEnemy enemy = EnemyScene.Instantiate<StageEnemy>();
        enemy.Name = $"{AreaId}_{enemy.EnemyId}_{++_spawnSequence}";
        enemy.AreaId = AreaId;
        enemy.IsStageBoss = false;
        enemy.GlobalPosition = marker.GlobalPosition;
        enemy.ServerDied += OnEnemyDied;
        _npcContainer.AddChild(enemy, forceReadableName: true);

        if (!_rules.TryRegisterSpawn())
        {
            enemy.ServerDied -= OnEnemyDied;
            enemy.QueueFree();
            return false;
        }

        return true;
    }

    private Marker2D? FindAvailableMarker()
    {
        const float minimumPlayerDistanceSquared = 96.0f * 96.0f;
        for (int attempt = 0; attempt < _markers.Count; attempt++)
        {
            Marker2D marker = _markers[_nextMarkerIndex++ % _markers.Count];
            bool occupied = false;
            foreach (Node child in _players!.GetChildren())
            {
                if (child is Player player && player.MapId == AreaId
                    && player.GlobalPosition.DistanceSquaredTo(marker.GlobalPosition)
                        < minimumPlayerDistanceSquared)
                {
                    occupied = true;
                    break;
                }
            }

            if (!occupied)
            {
                foreach (Node child in _npcContainer!.GetChildren())
                {
                    if (child is StageEnemy enemy && enemy.AreaId == AreaId
                        && enemy.CanAct
                        && enemy.GlobalPosition.DistanceSquaredTo(marker.GlobalPosition)
                            < minimumPlayerDistanceSquared)
                    {
                        occupied = true;
                        break;
                    }
                }
            }

            if (!occupied)
                return marker;
        }

        return null;
    }

    private bool HasPlayersInArea()
    {
        foreach (Node child in _players!.GetChildren())
        {
            if (child is Player player && player.MapId == AreaId)
                return true;
        }

        return false;
    }

    private void OnEnemyDied(StageEnemy enemy)
    {
        enemy.ServerDied -= OnEnemyDied;
        _rules?.RegisterDeath();
        enemy.CallDeferred(Node.MethodName.QueueFree);
    }
}
