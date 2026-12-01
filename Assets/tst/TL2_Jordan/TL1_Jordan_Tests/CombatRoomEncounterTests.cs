using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class CombatRoomEncounterTests
{
    private class SingleSpawnLayout : Room
    {
        public override void GenerateLayout()
        {
            base.GenerateLayout();
            AddEnemySpawnPoint(new Vector2(1f, 1f));
        }
    }

    [Test]
    public void EncounterUsesTheLogicalRoomsGeneratedSpawnPoints()
    {
        Room layout = new SingleSpawnLayout();
        layout.GenerateLayout();
        encounter.ConfigureLayout(layout);
        encounter.TrySpawn(player.transform);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(enemies.Length, Is.EqualTo(1));
        Assert.That(enemies[0].transform.localPosition, Is.EqualTo(new Vector3(1f, 1f, 0f)));
    }

    private GameObject room;
    private GameObject player;
    private GameObject enemyPrefab;
    private CombatRoomEncounter encounter;

    [Test]
    public void SpawnedSpritesRenderAboveRoomDecorationsWithoutChangingThePrefab()
    {
        SpriteRenderer source = enemyPrefab.AddComponent<SpriteRenderer>();
        source.sortingOrder = 0;
        var child = new GameObject("DetailSprite");
        child.transform.SetParent(enemyPrefab.transform, false);
        child.AddComponent<SpriteRenderer>().sortingOrder = 12;
        encounter.TrySpawn(player.transform);
        foreach (EnemyController enemy in room.GetComponentsInChildren<EnemyController>())
        {
            Assert.That(enemy.GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(10));
            Assert.That(enemy.transform.Find("DetailSprite").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(12));
        }
        Assert.That(source.sortingOrder, Is.Zero);
    }

#if UNITY_EDITOR
    [Test]
    public void ProductionRosterSpawnsSkeletonRangedAndVisibleGrunt()
    {
        SetPrefabList(
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL2Plus_Ishan/meleeSkeleton.prefab"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL2Plus_Ishan/RangedEnemy.prefab"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL2Plus_Ishan/Grunt-Enemies.prefab"));
        encounter.TrySpawn(player.transform);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(enemies.Length, Is.EqualTo(3));
        Assert.That(System.Array.Exists(enemies, enemy => enemy.GetType() == typeof(EnemyController)), Is.True);
        Assert.That(System.Array.Exists(enemies, enemy => enemy is RangedEnemyController), Is.True);
        Assert.That(System.Array.Exists(enemies, enemy => enemy is GruntEnemyController), Is.True);
        foreach (EnemyController enemy in enemies)
            foreach (SpriteRenderer renderer in enemy.GetComponentsInChildren<SpriteRenderer>())
                Assert.That(renderer.sortingOrder, Is.GreaterThanOrEqualTo(10));
    }
#endif

    private void SetPrefabList(params GameObject[] prefabs)
    {
        typeof(CombatRoomEncounter).GetField("enemyPrefabs", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(encounter, prefabs);
    }

    [Test]
    public void MixedEnemyTypesWaitForEntryThenShareOneRoomClearAndNeverRespawn()
    {
        var rangedPrefab = new GameObject("TestRangedPrefab");
        try
        {
            rangedPrefab.transform.position = new Vector3(6000f, 6000f, 0f);
            rangedPrefab.transform.localScale = new Vector3(2f, 2f, 1f);
            rangedPrefab.AddComponent<RangedEnemyController>();
            SetPrefabList(enemyPrefab, rangedPrefab);
            RoomView view = PrepareDoors();
            player.transform.position = room.transform.position + Vector3.left * 9.6f;
            encounter.TrySpawn(player.transform);
            Assert.That(encounter.HasSpawned, Is.False);
            Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
            player.transform.position = room.transform.position + Vector3.left * 8f;
            TickEncounter();
            EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
            Assert.That(enemies.Length, Is.EqualTo(3));
            Assert.That(System.Array.Exists(enemies, enemy => enemy is RangedEnemyController), Is.True);
            Assert.That(System.Array.Exists(enemies, enemy => enemy.GetType() == typeof(EnemyController)), Is.True);
            Assert.That(view.IsCombatLocked, Is.True);
            Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
            foreach (EnemyController enemy in enemies)
            {
                Assert.That(typeof(EnemyController).GetField("player", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(enemy), Is.SameAs(player.transform));
                if (enemy is RangedEnemyController)
                    Assert.That(enemy.transform.localScale, Is.EqualTo(rangedPrefab.transform.localScale));
            }
            int cleared = 0;
            encounter.OnRoomCleared += ignored => cleared++;
            Object.DestroyImmediate(enemies[0].gameObject);
            TickEncounter();
            Assert.That(encounter.IsCleared, Is.False);
            for (int i = 1; i < enemies.Length; i++) Object.DestroyImmediate(enemies[i].gameObject);
            TickEncounter();
            encounter.TrySpawn(player.transform);
            TickEncounter();
            Assert.That(encounter.IsCleared, Is.True);
            Assert.That(view.IsCombatLocked, Is.False);
            Assert.That(cleared, Is.EqualTo(1));
            Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        }
        finally { Object.DestroyImmediate(rangedPrefab); }
    }

    [Test]
    public void InvalidListEntriesAreSkippedWithoutReducingTheEncounterCount()
    {
        var invalidPrefab = new GameObject("NoEnemyController");
        try
        {
            SetPrefabList(null, invalidPrefab, enemyPrefab);
            encounter.TrySpawn(player.transform);
            Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
            Assert.That(room.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
        }
        finally { Object.DestroyImmediate(invalidPrefab); }
    }

    [Test]
    public void EntirelyInvalidListLeavesRoomUnspawnedAndDoorsOpen()
    {
        RoomView view = PrepareDoors();
        SetPrefabList(new GameObject[] { null });
        LogAssert.Expect(LogType.Warning, "Combat room needs a prefab with an EnemyController.");
        encounter.TrySpawn(player.transform);
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(view.IsCombatLocked, Is.False);
        Assert.That(encounter.RemainingEnemies, Is.Zero);
    }

    [Test]
    public void EmptyListRetainsLegacySinglePrefabBehavior()
    {
        SetPrefabList(new GameObject[0]);
        encounter.TrySpawn(player.transform);
        Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
    }

    private RoomView PrepareDoors()
    {
        RoomView view = room.AddComponent<RoomView>();
        Room layout = new CombatRoom();
        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
        {
            layout.AddNeighbor(direction, new CorridorRoom());
            var door = new GameObject(direction + "DoorBlocker");
            door.transform.SetParent(room.transform, false);
            bool horizontal = direction == Direction.North || direction == Direction.South;
            door.transform.localPosition = direction == Direction.North ? new Vector3(0, 5.75f, 0) :
                direction == Direction.South ? new Vector3(0, -5.75f, 0) :
                direction == Direction.East ? new Vector3(9.75f, 0, 0) : new Vector3(-9.75f, 0, 0);
            door.AddComponent<BoxCollider2D>().size = horizontal ? new Vector2(4, 0.5f) : new Vector2(0.5f, 4);
        }
        view.ConfigureDoorways(layout);
        Physics2D.SyncTransforms();
        return view;
    }

    private void TickEncounter()
    {
        typeof(CombatRoomEncounter).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(encounter, null);
    }

    [Test]
    public void DoorLockWaitsForPlayersColliderNotJustItsCenter()
    {
        RoomView view = PrepareDoors();
        player.transform.position = room.transform.position + Vector3.left * 8.8f;
        player.AddComponent<BoxCollider2D>().size = new Vector2(2, 1);
        Physics2D.SyncTransforms();
        encounter.TrySpawn(player.transform);
        Assert.That(view.IsCombatLocked, Is.False);
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        player.transform.position = room.transform.position + Vector3.left * 8f;
        TickEncounter();
        Assert.That(view.IsCombatLocked, Is.True);
        Assert.That(encounter.HasSpawned, Is.True);
    }

    [Test]
    public void CombatLocksOnlyAfterPlayerClearsDoorwayAndReopensAfterFinalEnemy()
    {
        RoomView view = PrepareDoors();
        player.transform.position = room.transform.position + Vector3.left * 9.6f;
        encounter.TrySpawn(player.transform);
        Assert.That(view.IsCombatLocked, Is.False);
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        player.transform.position = room.transform.position + Vector3.left * 8f;
        TickEncounter();
        Assert.That(view.IsCombatLocked, Is.True);
        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
            Assert.That(room.transform.Find(direction + "DoorBlocker").gameObject.activeSelf, Is.True);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Object.DestroyImmediate(enemies[0].gameObject);
        TickEncounter();
        Assert.That(view.IsCombatLocked, Is.True);
        for (int i = 1; i < enemies.Length; i++)
            Object.DestroyImmediate(enemies[i].gameObject);
        TickEncounter();
        Assert.That(encounter.IsCleared, Is.True);
        Assert.That(view.IsCombatLocked, Is.False);
        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
            Assert.That(room.transform.Find(direction + "DoorBlocker").gameObject.activeSelf, Is.False);
        encounter.TrySpawn(player.transform);
        TickEncounter();
        Assert.That(view.IsCombatLocked, Is.False);
    }

    [Test]
    public void BackingOutOfDoorwayDoesNotStartCombatAndReentryStartsOnce()
    {
        RoomView view = PrepareDoors();
        player.transform.position = room.transform.position + Vector3.left * 9.6f;
        encounter.TrySpawn(player.transform);
        player.transform.position = room.transform.position + Vector3.left * 11f;
        TickEncounter();
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(view.IsCombatLocked, Is.False);
        Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        player.transform.position = room.transform.position + Vector3.left * 8f;
        encounter.TrySpawn(player.transform);
        TickEncounter();
        Assert.That(encounter.HasSpawned, Is.True);
        Assert.That(view.IsCombatLocked, Is.True);
        Assert.That(room.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
    }

    [Test]
    public void EmptyEncounterDoesNotLockDoors()
    {
        RoomView view = PrepareDoors();
        encounter.ConfigureLayout(new CorridorRoom());
        encounter.TrySpawn(player.transform);
        TickEncounter();
        Assert.That(encounter.RemainingEnemies, Is.Zero);
        Assert.That(view.IsCombatLocked, Is.False);
    }

    [Test]
    public void LockedRoomContainsLargeMovementStepsAndDisablingReleasesDoors()
    {
        RoomView view = PrepareDoors();
        encounter.TrySpawn(player.transform);
        Assert.That(view.IsCombatLocked, Is.True);
        player.transform.position = room.transform.position + new Vector3(15, 9, 0);
        Physics2D.SyncTransforms();
        view.KeepPlayerInside(player.transform);
        Vector3 offset = player.transform.position - room.transform.position;
        Assert.That(offset.x, Is.LessThan(9.5f));
        Assert.That(offset.y, Is.LessThan(5.5f));
        encounter.enabled = false;
        Assert.That(view.IsCombatLocked, Is.False);
    }

    [SetUp]
    public void SetUp()
    {
        room = new GameObject("TestCombatRoom");
        room.transform.position = new Vector3(2000f, -2000f, 0f);
        player = new GameObject("TestPlayer");
        player.transform.position = room.transform.position + Vector3.left * 9f;
        enemyPrefab = new GameObject("TestEnemyPrefab");
        enemyPrefab.transform.position = new Vector3(5000f, 5000f, 0f);
        enemyPrefab.AddComponent<EnemyController>();
        encounter = room.AddComponent<CombatRoomEncounter>();
        SetPrefab(encounter);
        Physics2D.SyncTransforms();
    }

    private void SetPrefab(CombatRoomEncounter target)
    {
        typeof(CombatRoomEncounter).GetField("enemyPrefab",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, enemyPrefab);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(room);
        Object.DestroyImmediate(player);
        Object.DestroyImmediate(enemyPrefab);
        Physics2D.SyncTransforms();
    }

    [Test]
    public void FirstEntrySpawnsThreeEnemiesInsideTheRoomAndTargetsThePlayer()
    {
        encounter.TrySpawn(player.transform);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(encounter.HasSpawned, Is.True);
        Assert.That(enemies.Length, Is.EqualTo(3));

        foreach (EnemyController enemy in enemies)
        {
            Vector3 local = enemy.transform.localPosition;
            Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(3f));
            Assert.That(Mathf.Abs(local.y), Is.LessThanOrEqualTo(2f));
            Assert.That(Vector2.Distance(enemy.transform.position, player.transform.position),
                Is.GreaterThanOrEqualTo(3f));
            Assert.That(typeof(EnemyController).GetField("player",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy),
                Is.SameAs(player.transform));
        }
    }

    [Test]
    public void ReturningDoesNotReplaceDefeatedEnemiesOrDuplicateSurvivors()
    {
        encounter.TrySpawn(player.transform);
        Object.DestroyImmediate(room.GetComponentInChildren<EnemyController>().gameObject);
        encounter.TrySpawn(player.transform);
        Assert.That(room.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(2));
    }

    [Test]
    public void EachRoomHasItsOwnFirstEntryState()
    {
        GameObject secondRoom = new GameObject("SecondCombatRoom");
        try
        {
            secondRoom.transform.position = room.transform.position + Vector3.right * 20f;
            var secondEncounter = secondRoom.AddComponent<CombatRoomEncounter>();
            SetPrefab(secondEncounter);
            encounter.TrySpawn(player.transform);
            Assert.That(secondEncounter.HasSpawned, Is.False);
            secondEncounter.TrySpawn(player.transform);
            Assert.That(secondRoom.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
            Assert.That(room.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
        }
        finally
        {
            Object.DestroyImmediate(secondRoom);
        }
    }

    [Test]
    public void MissingPlayerDoesNotConsumeTheFirstEntry()
    {
        encounter.TrySpawn(null);
        Assert.That(encounter.HasSpawned, Is.False);
        Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        encounter.TrySpawn(player.transform);
        Assert.That(room.GetComponentsInChildren<EnemyController>().Length, Is.EqualTo(3));
    }

    [Test]
    public void BlockedSpawnPositionsAreSkipped()
    {
        var obstacle = new GameObject("BlockedArena");
        obstacle.transform.SetParent(room.transform, false);
        obstacle.AddComponent<BoxCollider2D>().size = new Vector2(8f, 6f);
        Physics2D.SyncTransforms();
        LogAssert.Expect(LogType.Warning,
            "Not enough clear positions for all requested enemies in TestCombatRoom.");
        encounter.TrySpawn(player.transform);
        Assert.That(room.GetComponentsInChildren<EnemyController>(), Is.Empty);
        Assert.That(encounter.HasSpawned, Is.True);
    }

    [Test]
    public void DestroyingTheRoomAlsoDestroysItsEnemies()
    {
        encounter.TrySpawn(player.transform);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Object.DestroyImmediate(room);
        foreach (EnemyController enemy in enemies)
            Assert.That(enemy == null, Is.True);
    }

    [Test]
    public void EnemySizeIsPreservedButCollisionFitsItsFeet()
    {
        var texture = new Texture2D(20, 40);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 20, 40),
            new Vector2(0.5f, 0.5f), 100f);
        try
        {
            enemyPrefab.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            enemyPrefab.AddComponent<SpriteRenderer>().sprite = sprite;
            enemyPrefab.AddComponent<BoxCollider2D>().size = Vector2.one;
            encounter.TrySpawn(player.transform);

            foreach (EnemyController enemy in room.GetComponentsInChildren<EnemyController>())
            {
                Assert.That(enemy.transform.localScale, Is.EqualTo(enemyPrefab.transform.localScale));
                BoxCollider2D collider = enemy.GetComponent<BoxCollider2D>();
                Assert.That(collider.size.x, Is.EqualTo(0.16f).Within(0.001f));
                Assert.That(collider.size.y, Is.EqualTo(0.14f).Within(0.001f));
                Assert.That(collider.offset.y, Is.EqualTo(-0.12f).Within(0.001f));
            }
        }
        finally
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    [TestCase(0.3f, 0.2f, 0f, false)]
    [TestCase(1f, 0.6f, 0f, false)]
    [TestCase(0.6f, 1f, 0f, false)]
    [TestCase(1f, 1f, 0.2f, false)]
    [TestCase(1f, 1f, 0f, true)]
    public void AuthoredColliderSizesOffsetsAndTriggersArePreserved(float width, float height, float offsetY, bool trigger)
    {
        var texture = new Texture2D(20, 40);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 20, 40), new Vector2(0.5f, 0.5f), 100f);
        try
        {
            enemyPrefab.AddComponent<SpriteRenderer>().sprite = sprite;
            BoxCollider2D source = enemyPrefab.AddComponent<BoxCollider2D>();
            source.size = new Vector2(width, height);
            source.offset = new Vector2(0f, offsetY);
            source.isTrigger = trigger;
            encounter.TrySpawn(player.transform);
            Assert.That(encounter.RemainingEnemies, Is.EqualTo(3));
            foreach (EnemyController enemy in room.GetComponentsInChildren<EnemyController>())
            {
                BoxCollider2D collider = enemy.GetComponent<BoxCollider2D>();
                Assert.That(collider.size, Is.EqualTo(source.size));
                Assert.That(collider.offset, Is.EqualTo(source.offset));
                Assert.That(collider.isTrigger, Is.EqualTo(trigger));
            }
        }
        finally
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void EnemyBodiesCannotShoveThePlayerButOtherContactsArePreserved()
    {
        BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
        CircleCollider2D playerTrigger = player.AddComponent<CircleCollider2D>();
        playerTrigger.isTrigger = true;
        enemyPrefab.AddComponent<BoxCollider2D>();
        enemyPrefab.AddComponent<CircleCollider2D>().isTrigger = true;
        var wall = new GameObject("TestWall");
        wall.transform.SetParent(room.transform, false);
        wall.transform.localPosition = new Vector3(9f, 5f, 0f);
        BoxCollider2D wallCollider = wall.AddComponent<BoxCollider2D>();
        Physics2D.SyncTransforms();

        encounter.TrySpawn(player.transform);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(enemies.Length, Is.EqualTo(3));
        foreach (EnemyController enemy in enemies)
        {
            BoxCollider2D enemyBody = enemy.GetComponent<BoxCollider2D>();
            CircleCollider2D enemyTrigger = enemy.GetComponent<CircleCollider2D>();
            Assert.That(Physics2D.GetIgnoreCollision(enemyBody, playerCollider), Is.True);
            Assert.That(Physics2D.GetIgnoreCollision(enemyBody, wallCollider), Is.False);
            Assert.That(Physics2D.GetIgnoreCollision(enemyBody, playerTrigger), Is.False);
            Assert.That(Physics2D.GetIgnoreCollision(enemyTrigger, playerCollider), Is.False);
        }
        Assert.That(Physics2D.GetIgnoreCollision(playerCollider, wallCollider), Is.False);
    }

    [Test]
    public void TransformDrivenPlayerDoesNotRetainCollisionMomentum()
    {
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 1f;
        body.linearVelocity = new Vector2(3f, -2f);
        body.angularVelocity = 30f;
        Vector3 position = player.transform.position;
        var controller = room.AddComponent<GameSceneController>();
        typeof(GameSceneController).GetField("playerBody",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, body);

        typeof(GameSceneController).GetMethod("FixedUpdate",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);

        Assert.That(body.gravityScale, Is.Zero);
        Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(body.angularVelocity, Is.Zero);
        Assert.That(player.transform.position, Is.EqualTo(position));
    }
}
