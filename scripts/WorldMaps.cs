using Godot;

public static class WorldMaps
{
    public const string KameHouse = "kame_house";
    public const string CleanPath = "clean_path";
    public const string BearThief01 = StageAreaIds.BearThief01;
    public const string BearThief02 = StageAreaIds.BearThief02;
    public const string BearThief03 = StageAreaIds.BearThief03;
    public const string BearThiefBoss = StageAreaIds.BearThiefBoss;
    public const string Oolong01 = StageAreaIds.Oolong01;
    public const string Yamcha01 = StageAreaIds.Yamcha01;
    public const string Oolong02 = StageAreaIds.Oolong02;
    public const string Yamcha02 = StageAreaIds.Yamcha02;
    public const string OolongBoss = StageAreaIds.OolongBoss;
    public const string YamchaBoss = StageAreaIds.YamchaBoss;

    public static readonly Rect2 KameHouseBounds = new(0, 0, 1600, 900);
    public static readonly Rect2 CleanPathBounds = new(2048, 0, 1600, 900);
    public static readonly Rect2 BearThief01Bounds = new(4096, 0, 1600, 900);
    public static readonly Rect2 BearThief02Bounds = new(6144, 0, 1600, 900);
    public static readonly Rect2 BearThief03Bounds = new(8192, 0, 1600, 900);
    public static readonly Rect2 BearThiefBossBounds = new(10240, 0, 1600, 900);
    public static readonly Rect2 Oolong01Bounds = new(12288, 0, 1600, 900);
    public static readonly Rect2 Yamcha01Bounds = new(18432, 0, 1600, 900);
    public static readonly Rect2 Oolong02Bounds = new(14336, 0, 1600, 900);
    public static readonly Rect2 Yamcha02Bounds = new(20480, 0, 1600, 900);
    public static readonly Rect2 OolongBossBounds = new(16384, 0, 1600, 900);
    public static readonly Rect2 YamchaBossBounds = new(22528, 0, 1600, 900);

    public static bool TryGetBounds(string mapId, out Rect2 bounds)
    {
        switch (mapId)
        {
            case KameHouse:
                bounds = KameHouseBounds;
                return true;
            case CleanPath:
                bounds = CleanPathBounds;
                return true;
            case BearThief01:
                bounds = BearThief01Bounds;
                return true;
            case BearThief02:
                bounds = BearThief02Bounds;
                return true;
            case BearThief03:
                bounds = BearThief03Bounds;
                return true;
            case BearThiefBoss:
                bounds = BearThiefBossBounds;
                return true;
            case Yamcha01:
                bounds = Yamcha01Bounds;
                return true;
            case Oolong01:
                bounds = Oolong01Bounds;
                return true;
            case Yamcha02:
                bounds = Yamcha02Bounds;
                return true;
            case Oolong02:
                bounds = Oolong02Bounds;
                return true;
            case YamchaBoss:
                bounds = YamchaBossBounds;
                return true;
            case OolongBoss:
                bounds = OolongBossBounds;
                return true;
            default:
                bounds = default;
                return false;
        }
    }

    public static Vector2 GetArrivalPosition(string mapId)
    {
        if (!TryGetBounds(mapId, out Rect2 bounds))
            bounds = KameHouseBounds;

        if (IsLane(mapId))
            return bounds.Position + new Vector2(140, 640);
        if (mapId == CleanPath)
            return bounds.Position + new Vector2(800, 640);
        return bounds.GetCenter();
    }

    public static bool IsOolongArea(string? mapId) => mapId is Oolong01 or Oolong02 or OolongBoss;
    public static bool IsYamchaArea(string? mapId) => mapId is Yamcha01 or Yamcha02 or YamchaBoss;

    public static bool IsLane(string? mapId) => IsBearThiefArea(mapId) || IsOolongArea(mapId) || IsYamchaArea(mapId);

    public static bool IsHuntRoom(string? mapId) => IsWolfRoom(mapId) || mapId is Oolong01 or Oolong02 or Yamcha01 or Yamcha02;

    public static bool IsWolfRoom(string? mapId) => mapId is
        BearThief01 or BearThief02 or BearThief03;

    public static bool IsBearThiefArea(string? mapId) =>
        IsWolfRoom(mapId) || mapId == BearThiefBoss;

    public static bool IsSelectableDestination(string? mapId) => mapId is
        KameHouse or CleanPath or BearThief01 or Oolong01 or Yamcha01;

    public static string GetMapIdAt(Vector2 position)
    {
        if (Yamcha01Bounds.HasPoint(position))
            return Yamcha01;
        if (Oolong01Bounds.HasPoint(position))
            return Oolong01;
        if (Yamcha02Bounds.HasPoint(position))
            return Yamcha02;
        if (Oolong02Bounds.HasPoint(position))
            return Oolong02;
        if (YamchaBossBounds.HasPoint(position))
            return YamchaBoss;
        if (OolongBossBounds.HasPoint(position))
            return OolongBoss;
        if (BearThiefBossBounds.HasPoint(position))
            return BearThiefBoss;
        if (BearThief03Bounds.HasPoint(position))
            return BearThief03;
        if (BearThief02Bounds.HasPoint(position))
            return BearThief02;
        if (BearThief01Bounds.HasPoint(position))
            return BearThief01;
        if (CleanPathBounds.HasPoint(position))
            return CleanPath;
        return KameHouse;
    }

    public static Rect2 GetBoundsAt(Vector2 position) =>
        TryGetBounds(GetMapIdAt(position), out Rect2 bounds) ? bounds : KameHouseBounds;
}
