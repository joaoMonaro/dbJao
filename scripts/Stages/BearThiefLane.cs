using Godot;

// Foot anchor relative to the actor origin. The taller boss sprite is offset in its scene.
internal static class BearThiefLane
{
    public const float FootOffset = 63f;
    public const float Back = 540f;
    public const float Front = 760f;
    public const float DepthTolerance = 30f;
    public const float PunchContact = 0.10f; // First extended fist, frame 2 at 10 FPS.
    public const float ContactHold = 0.05f; // Keep the contact pose for one replication interval.
    public const float WolfContact = 0.20f;
    public const float SwordContact = 0.25f; // Extended blade, frame 3 at 8 FPS.

    // A shallow footprint allows actors to pass one another in adjacent rows.
    public static void UseFootprint(CollisionShape2D body, float width)
    {
        body.Shape = new CapsuleShape2D { Radius = 8, Height = width };
        body.Rotation = Mathf.Pi / 2;
        body.Position = new Vector2(0, FootOffset - 5);
    }

    public static Vector2 ClampPosition(Vector2 position) =>
        new(position.X, Mathf.Clamp(position.Y, Back - FootOffset, Front - FootOffset));

    public static bool InReach(Vector2 delta, float range) =>
        Mathf.Abs(delta.X) <= range && Mathf.Abs(delta.Y) <= DepthTolerance;

    public static bool CanPunch(Vector2 delta, Vector2 facing, float range) =>
        InReach(delta, range) && delta.X * facing.X > 0f;
}
