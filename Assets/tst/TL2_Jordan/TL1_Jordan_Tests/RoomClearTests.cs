using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class RoomClearTests
{
    private GameObject testRoot;
    private GameObject enemyPrefab;
    private Transform player;
    private CombatRoomEncounter encounter;
    private Random.State randomState;

    [SetUp]
    public void SetUp()
    {
        randomState = Random.state;
        testRoot = new GameObject("RoomClearTests");
        enemyPrefab = new GameObject("TestEnemyTemplate");
        enemyPrefab.transform.SetParent(testRoot.transform);
        enemyPrefab.transform.position = new Vector3(5000f, 5000f, 0f);
        EnemyController controller = enemyPrefab.AddComponent<EnemyController>();
        // Keep health/death behavior, but prevent AI from moving the test actors.
        controller.enabled = false;
        typeof(EnemyController).GetField("despawnDelay",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, 100f);

        player = new GameObject("TestPlayer").transform;
        player.SetParent(testRoot.transform);
        player.position = new Vector3(1991f, -2000f, 0f);
        encounter = CreateEncounter("FirstRoom", new Vector3(2000f, -2000f, 0f));
        Physics2D.SyncTransforms();
    }

    private CombatRoomEncounter CreateEncounter(string name, Vector3 position)
    {
        var room = new GameObject(name);
        room.transform.SetParent(testRoot.transform);
        room.transform.position = position;
        var result = room.AddComponent<CombatRoomEncounter>();
        typeof(CombatRoomEncounter).GetField("enemyPrefab",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(result, enemyPrefab);
        return result;
    }

    private EnemyController[] Spawn(CombatRoomEncounter room)
    {
        room.TrySpawn(player);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(enemies.Length, Is.EqualTo(3));
        foreach (EnemyController enemy in enemies)
            Assert.That(enemy.CurrentHP, Is.GreaterThan(0), "Enemy Awake must initialize its health.");
        return enemies;
    }

    private static void Defeat(EnemyController enemy)
    {
        enemy.TakeDamage(int.MaxValue);
        Assert.That(enemy.IsDead, Is.True);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (testRoot != null)
        {
            testRoot.SetActive(false);
            Object.Destroy(testRoot);
        }
        yield return null;
        Random.state = randomState;
    }

    [UnityTest]
    public IEnumerator UnenteredRoomDoesNotClearItself()
    {
        int events = 0;
        encounter.OnRoomCleared += room => events++;
        yield return null;
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(encounter.IsCleared, Is.False);
        Assert.That(events, Is.Zero);
    }

    [UnityTest]
    public IEnumerator LivingEnemiesKeepTheRoomUncleared()
    {
        Spawn(encounter);
        yield return null;
        Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
        Assert.That(encounter.IsCleared, Is.False);
    }

    [UnityTest]
    public IEnumerator DefeatingOnlySomeEnemiesDoesNotClearTheRoom()
    {
        EnemyController[] enemies = Spawn(encounter);
        Defeat(enemies[0]);
        yield return null;
        Assert.That(encounter.RemainingEnemies, Is.EqualTo(2));
        Assert.That(encounter.IsCleared, Is.False);
    }

    [UnityTest]
    public IEnumerator LastDefeatClearsTheRoomWhileCorpsesAreStillVisible()
    {
        EnemyController[] enemies = Spawn(encounter);
        CombatRoomEncounter announced = null;
        bool clearedInsideCallback = false;
        encounter.OnRoomCleared += room =>
        {
            announced = room;
            clearedInsideCallback = room.IsCleared;
        };
        foreach (EnemyController enemy in enemies)
            Defeat(enemy);
        yield return null;
        Assert.That(encounter.IsCleared, Is.True);
        Assert.That(encounter.RemainingEnemies, Is.Zero);
        Assert.That(announced, Is.SameAs(encounter));
        Assert.That(clearedInsideCallback, Is.True);
        foreach (EnemyController enemy in enemies)
            Assert.That(enemy != null, Is.True, "Do not wait for corpse despawning to detect a clear.");
    }

    [UnityTest]
    public IEnumerator ClearEventDoesNotRepeatOnLaterFrames()
    {
        EnemyController[] enemies = Spawn(encounter);
        int events = 0;
        encounter.OnRoomCleared += room => events++;
        foreach (EnemyController enemy in enemies)
            Defeat(enemy);
        yield return null;
        yield return null;
        yield return null;
        Assert.That(events, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ReturningToAClearedRoomDoesNotRespawnOrClearAgain()
    {
        EnemyController[] enemies = Spawn(encounter);
        int events = 0;
        encounter.OnRoomCleared += room => events++;
        foreach (EnemyController enemy in enemies)
            Defeat(enemy);
        yield return null;
        encounter.TrySpawn(player);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
        Assert.That(encounter.RemainingEnemies, Is.Zero);
        Assert.That(encounter.IsCleared, Is.True);
        Assert.That(events, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DefeatsInAnotherRoomDoNotClearThisRoom()
    {
        Spawn(encounter);
        CombatRoomEncounter other = CreateEncounter("OtherRoom", new Vector3(2040f, -2000f, 0f));
        foreach (EnemyController enemy in Spawn(other))
            Defeat(enemy);
        yield return null;
        Assert.That(other.IsCleared, Is.True);
        Assert.That(encounter.IsCleared, Is.False);
        Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
    }

    [UnityTest]
    public IEnumerator BlockedSpawnWithNoEnemiesDoesNotAwardAClear()
    {
        var obstacle = new GameObject("BlockedSpawnArea");
        obstacle.transform.SetParent(encounter.transform, false);
        obstacle.AddComponent<BoxCollider2D>().size = new Vector2(8f, 6f);
        Physics2D.SyncTransforms();
        int events = 0;
        encounter.OnRoomCleared += room => events++;
        LogAssert.Expect(LogType.Warning,
            "Not enough clear positions for all requested enemies in FirstRoom.");
        encounter.TrySpawn(player);
        yield return null;
        Assert.That(encounter.HasSpawned, Is.True);
        Assert.That(encounter.RemainingEnemies, Is.Zero);
        Assert.That(encounter.IsCleared, Is.False);
        Assert.That(events, Is.Zero);
    }

    [UnityTest]
    public IEnumerator MissingPlayerDoesNotSpawnOrClearAnEncounter()
    {
        encounter.TrySpawn(null);
        yield return null;
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(encounter.IsCleared, Is.False);
    }

    [UnityTest]
    public IEnumerator DefeatedEnemiesCanDespawnBeforeTheNextRoomCheck()
    {
        foreach (EnemyController enemy in Spawn(encounter))
        {
            Defeat(enemy);
            Object.Destroy(enemy.gameObject);
        }
        yield return null;
        yield return null;
        Assert.That(encounter.RemainingEnemies, Is.Zero);
        Assert.That(encounter.IsCleared, Is.True);
    }

    [UnityTest]
    public IEnumerator DeactivatingARoomForCleanupDoesNotRaiseAClearEvent()
    {
        EnemyController[] enemies = Spawn(encounter);
        int events = 0;
        encounter.OnRoomCleared += room => events++;
        encounter.gameObject.SetActive(false);
        foreach (EnemyController enemy in enemies)
            Object.Destroy(enemy.gameObject);
        yield return null;
        Assert.That(encounter.IsCleared, Is.False);
        Assert.That(events, Is.Zero);
    }

    [UnityTest]
    public IEnumerator NewRoomDoesNotInheritAnotherRoomsClearedState()
    {
        foreach (EnemyController enemy in Spawn(encounter))
            Defeat(enemy);
        yield return null;
        CombatRoomEncounter next = CreateEncounter("NewRoom", new Vector3(2040f, -2000f, 0f));
        Assert.That(next.HasSpawned, Is.False);
        Assert.That(next.IsCleared, Is.False);
        Spawn(next);
        yield return null;
        Assert.That(next.RemainingEnemies, Is.EqualTo(3));
        Assert.That(next.IsCleared, Is.False);
    }
}
