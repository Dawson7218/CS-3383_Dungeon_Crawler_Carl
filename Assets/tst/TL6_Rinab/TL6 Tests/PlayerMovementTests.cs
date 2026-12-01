using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerMovementTests
{
    [UnityTest]
    public IEnumerator MovePlayer_Right_MovesPlayerRight()
    {
        GameObject playerObject = new GameObject("TestPlayer");
        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        player.enabled = false;

        yield return null;

        Vector2 startingPosition = player.GetPosition();

        player.MovePlayer(Vector2.right);

        Assert.Greater(
            player.GetPosition().x,
            startingPosition.x
        );

        Object.Destroy(playerObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator MovePlayer_Diagonal_MovesAlongBothAxes()
    {
        GameObject playerObject = new GameObject("TestPlayer");
        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        player.enabled = false;

        yield return null;

        Vector2 startingPosition = player.GetPosition();

        player.MovePlayer(new Vector2(1f, 1f));

        Vector2 newPosition = player.GetPosition();

        Assert.Greater(newPosition.x, startingPosition.x);
        Assert.Greater(newPosition.y, startingPosition.y);

        Assert.AreEqual(
            newPosition.x - startingPosition.x,
            newPosition.y - startingPosition.y,
            0.001f
        );

        Object.Destroy(playerObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator MovePlayer_AtRoomBoundary_DoesNotMoveOutside()
    {
        GameObject playerObject = new GameObject("TestPlayer");
        PlayerController player =
            playerObject.AddComponent<PlayerController>();

        player.enabled = false;

        yield return null;

        playerObject.transform.position = new Vector2(9.9f, 0f);

        player.MovePlayer(Vector2.right);

        Assert.LessOrEqual(
            playerObject.transform.position.x,
            10f
        );

        Object.Destroy(playerObject);
        yield return null;
    }
}