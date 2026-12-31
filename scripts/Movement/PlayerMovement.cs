public static class PlayerMovement
{
    public const float DefaultMoveSpeed = 200.0f;
    public const float DefaultSprintSpeedMultiplier = 1.6f;
    public const float SprintAnimationSpeedScale = 1.5f;

    public static bool ShouldSprint(
        bool canAct,
        bool isAttacking,
        bool isAutoHunting,
        bool sprintRequested,
        bool hasDirection)
    {
        return canAct && !isAttacking && !isAutoHunting && sprintRequested && hasDirection;
    }

    public static float ResolveSpeed(
        float baseMoveSpeed,
        float sprintSpeedMultiplier,
        bool isSprinting)
    {
        if (!float.IsFinite(baseMoveSpeed) || baseMoveSpeed <= 0.0f)
            return 0.0f;

        if (!isSprinting)
            return baseMoveSpeed;

        float multiplier = float.IsFinite(sprintSpeedMultiplier) && sprintSpeedMultiplier > 1.0f
            ? sprintSpeedMultiplier
            : 1.0f;
        float resolved = baseMoveSpeed * multiplier;
        return float.IsFinite(resolved) ? resolved : baseMoveSpeed;
    }

    public static float ResolveWalkAnimationSpeedScale(bool isSprinting)
    {
        return isSprinting ? SprintAnimationSpeedScale : 1.0f;
    }
}
