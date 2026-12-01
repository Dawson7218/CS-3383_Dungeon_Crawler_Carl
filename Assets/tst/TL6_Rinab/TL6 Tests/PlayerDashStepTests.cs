using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerDashStepTests
{
    [UnityTest]
    public IEnumerator DashStep_Right_MovesPlayerRight()
    {
        GameObject playerObject = new GameObject("TestPlayer");
        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        player.enabled = false;

        yield return null;

        Vector2 startingPosition = player.GetPosition();

        player.DashStep(Vector2.right);

        Assert.Greater(
            player.GetPosition().x,
            startingPosition.x
        );

        Object.Destroy(playerObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator DashStep_AtRoomBoundary_DoesNotMoveOutside()
    {
        GameObject playerObject = new GameObject("TestPlayer");
        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        player.enabled = false;

        yield return null;

        playerObject.transform.position = new Vector2(9.9f, 0f);

        player.DashStep(Vector2.right);

        Assert.LessOrEqual(
            playerObject.transform.position.x,
            10f
        );

        Object.Destroy(playerObject);
        yield return null;
    }
}
