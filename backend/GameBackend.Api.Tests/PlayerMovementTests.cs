using Xunit;

namespace GameBackend.Api.Tests;

public sealed class PlayerMovementTests
{
    [Fact]
    public void ResolveSpeedReturnsBaseWhenWalkingAndMultipliedWhenSprinting()
    {
        float walking = PlayerMovement.ResolveSpeed(
            PlayerMovement.DefaultMoveSpeed,
            PlayerMovement.DefaultSprintSpeedMultiplier,
            isSprinting: false);
        float sprinting = PlayerMovement.ResolveSpeed(
            PlayerMovement.DefaultMoveSpeed,
            PlayerMovement.DefaultSprintSpeedMultiplier,
            isSprinting: true);

        Assert.Equal(200.0f, walking);
        Assert.Equal(320.0f, sprinting);
    }

    [Theory]
    [InlineData(0.0f, 1.6f, true, 0.0f)]
    [InlineData(-50.0f, 1.6f, true, 0.0f)]
    [InlineData(float.NaN, 1.6f, true, 0.0f)]
    [InlineData(float.PositiveInfinity, 1.6f, true, 0.0f)]
    [InlineData(200.0f, 0.5f, true, 200.0f)]
    [InlineData(200.0f, 0.0f, true, 200.0f)]
    [InlineData(200.0f, -2.0f, true, 200.0f)]
    [InlineData(200.0f, float.NaN, true, 200.0f)]
    [InlineData(200.0f, float.PositiveInfinity, true, 200.0f)]
    [InlineData(float.MaxValue, 2.0f, true, float.MaxValue)]
    public void ResolveSpeedGuardsInvalidBaseAndMultiplierValues(
        float baseMoveSpeed,
        float sprintMultiplier,
        bool isSprinting,
        float expected)
    {
        float actual = PlayerMovement.ResolveSpeed(baseMoveSpeed, sprintMultiplier, isSprinting);

        Assert.Equal(expected, actual);
        Assert.True(float.IsFinite(actual));
    }

    [Theory]
    [InlineData(true, false, false, true, true, true)]
    [InlineData(false, false, false, true, true, false)]
    [InlineData(true, true, false, true, true, false)]
    [InlineData(true, false, true, true, true, false)]
    [InlineData(true, false, false, false, true, false)]
    [InlineData(true, false, false, true, false, false)]
    public void ShouldSprintAllowsRunningOnlyDuringActiveManualMovement(
        bool canAct,
        bool isAttacking,
        bool isAutoHunting,
        bool sprintRequested,
        bool hasDirection,
        bool expected)
    {
        bool actual = PlayerMovement.ShouldSprint(
            canAct,
            isAttacking,
            isAutoHunting,
            sprintRequested,
            hasDirection);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ResolveWalkAnimationSpeedScaleMatchesSprintState()
    {
        Assert.Equal(1.0f, PlayerMovement.ResolveWalkAnimationSpeedScale(isSprinting: false));
        Assert.Equal(
            PlayerMovement.SprintAnimationSpeedScale,
            PlayerMovement.ResolveWalkAnimationSpeedScale(isSprinting: true));
    }
}
