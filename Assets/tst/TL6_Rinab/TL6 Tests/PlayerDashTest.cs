using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerDashTests
{
    [UnityTest]
    public IEnumerator Dash_MovesPlayerInCorrectDirection()
    {
        GameObject playerObject = new GameObject("TestPlayer");

        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        yield return null;

        Vector2 startingPosition = player.GetPosition();

        PlayerDashState dash = new PlayerDashState(
            player,
            Vector2.right,
            10f
        );

        yield return null;

        dash.Tick();

        Assert.Greater(
            player.GetPosition().x,
            startingPosition.x
        );

        Object.Destroy(playerObject);
    }

    [UnityTest]
    public IEnumerator Dash_MovesPlayerLeft()
    {
        GameObject playerObject = new GameObject("TestPlayer");

        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        yield return null;

        Vector2 startingPosition = player.GetPosition();

        PlayerDashState dash = new PlayerDashState(
            player,
            Vector2.left,
            10f
        );

        yield return null;

        dash.Tick();

        Assert.Less(
            player.GetPosition().x,
            startingPosition.x
        );

        Object.Destroy(playerObject);
    }
}
