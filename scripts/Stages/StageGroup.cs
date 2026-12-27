using Godot;
using System.Collections.Generic;

public partial class StageGroup : Node2D
{
    [Export] public int ExpectedAreas { get; set; } = 4;
    private readonly Dictionary<string, StageArea> _areas = new();

    public override void _Ready()
    {
        _areas.Clear();
        foreach (Node child in GetChildren())
        {
            if (child is not StageArea area)
                continue;
            if (string.IsNullOrWhiteSpace(area.AreaId) || !_areas.TryAdd(area.AreaId, area))
            {
                GD.PushError($"[STAGE] AreaId vazio ou duplicado: '{area.AreaId}'.");
            }
        }

        if (_areas.Count != ExpectedAreas)
            GD.PushError($"[STAGE] {Name} exige {ExpectedAreas} áreas; encontradas {_areas.Count}.");
    }

    public bool TryGetEntryPosition(
        string areaId,
        StageEntrySide side,
        out Vector2 position)
    {
        if (_areas.TryGetValue(areaId, out StageArea? area))
        {
            position = area.GetEntryPosition(side);
            return true;
        }

        position = default;
        return false;
    }
}
