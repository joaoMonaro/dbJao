public enum StageEntrySide
{
    Left,
    Right,
}

public readonly record struct StageTransition(string TargetAreaId, StageEntrySide EntrySide);

public static class StageAreaIds
{
    public const string BearThief01 = "bear_thief_01";
    public const string BearThief02 = "bear_thief_02";
    public const string BearThief03 = "bear_thief_03";
    public const string BearThiefBoss = "bear_thief_boss";
    public const string Oolong01 = "oolong_01";
    public const string Yamcha01 = "yamcha_01";
    public const string Oolong02 = "oolong_02";
    public const string Yamcha02 = "yamcha_02";
    public const string OolongBoss = "oolong_boss";
    public const string YamchaBoss = "yamcha_boss";
}

public static class StageRoute
{
    public static bool TryGetTransition(
        string areaId,
        int horizontalDirection,
        out StageTransition transition)
    {
        transition = default;
        if (horizontalDirection == 0)
            return false;

        string? target = (areaId, horizontalDirection > 0) switch
        {
            (StageAreaIds.BearThief01, true) => StageAreaIds.BearThief02,
            (StageAreaIds.BearThief02, true) => StageAreaIds.BearThief03,
            (StageAreaIds.BearThief03, true) => StageAreaIds.BearThiefBoss,
            (StageAreaIds.BearThief02, false) => StageAreaIds.BearThief01,
            (StageAreaIds.BearThief03, false) => StageAreaIds.BearThief02,
            (StageAreaIds.BearThiefBoss, false) => StageAreaIds.BearThief03,
            (StageAreaIds.Oolong01, true) => StageAreaIds.Oolong02,
            (StageAreaIds.Yamcha01, true) => StageAreaIds.Yamcha02,
            (StageAreaIds.Oolong02, false) => StageAreaIds.Oolong01,
            (StageAreaIds.Yamcha02, false) => StageAreaIds.Yamcha01,
            (StageAreaIds.Oolong02, true) => StageAreaIds.OolongBoss,
            (StageAreaIds.Yamcha02, true) => StageAreaIds.YamchaBoss,
            (StageAreaIds.OolongBoss, false) => StageAreaIds.Oolong02,
            (StageAreaIds.YamchaBoss, false) => StageAreaIds.Yamcha02,
            _ => null,
        };

        if (target is null)
            return false;

        transition = new(
            target,
            horizontalDirection > 0 ? StageEntrySide.Left : StageEntrySide.Right);
        return true;
    }
}
