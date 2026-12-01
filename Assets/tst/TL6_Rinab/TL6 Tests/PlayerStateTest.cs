using NUnit.Framework;
using UnityEngine;

public class PlayerStateTests
{
    [Test]
    public void IdleState_ReturnsIdleDescription()
    {
        PlayerIdleState state = new PlayerIdleState();

        Assert.AreEqual("goes idle", state.Update());
    }

    [Test]
    public void MovingState_ReturnsMovingDescription()
    {
        PlayerMovingState state = new PlayerMovingState();

        Assert.AreEqual("movin'", state.Update());
    }

    [Test]
    public void DeadState_ReturnsDeadDescription()
    {
        PlayerDeadState state = new PlayerDeadState();

        Assert.AreEqual("dead", state.Update());
    }

    [Test]
    public void DashState_ReturnsDashDescription()
    {
        PlayerDashState state = new PlayerDashState(
            null,
            Vector2.right,
            1f
        );

        Assert.AreEqual("dashing", state.Update());
    }
}
