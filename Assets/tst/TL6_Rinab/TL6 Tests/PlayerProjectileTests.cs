using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerProjectileTests
{
    [UnityTest]
    public IEnumerator Initialize_DiagonalDirection_SnapsToHorizontal()
    {
        GameObject projectileObject =
            new GameObject("TestProjectile");

        Rigidbody2D rb =
            projectileObject.AddComponent<Rigidbody2D>();

        projectileObject.AddComponent<CircleCollider2D>();

        PlayerProjectile projectile =
            projectileObject.AddComponent<PlayerProjectile>();

        projectile.Initialize(
            new Vector2(1f, 1f),
            10,
            null
        );

        Assert.AreEqual(
            new Vector2(10f, 0f),
            rb.linearVelocity
        );

        Object.Destroy(projectileObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Initialize_VerticalDominantDirection_SnapsToVertical()
    {
        GameObject projectileObject =
            new GameObject("TestProjectile");

        Rigidbody2D rb =
            projectileObject.AddComponent<Rigidbody2D>();

        projectileObject.AddComponent<CircleCollider2D>();

        PlayerProjectile projectile =
            projectileObject.AddComponent<PlayerProjectile>();

        projectile.Initialize(
            new Vector2(0.5f, 1f),
            10,
            null
        );

        Assert.AreEqual(
            new Vector2(0f, 10f),
            rb.linearVelocity
        );

        Object.Destroy(projectileObject);
        yield return null;
    }
}
