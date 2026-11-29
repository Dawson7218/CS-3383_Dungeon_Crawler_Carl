using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class RoomRewardTests
{
    [UnityTest]
    public IEnumerator TreasureLootUsesItsGeneratedLayoutBounds()
    {
        SetField(controller, "lootSpawnHalfExtents", new Vector2(1000f, 1000f));
        SetField(controller, "secondItemChance", 1f);
        Room layout = new TreasureRoom();
        layout.GenerateLayout();
        InvokeController("HandleRoomCreated", layout, encounter.gameObject);
        yield return null;
        InWorldItem[] drops = encounter.GetComponentsInChildren<InWorldItem>();
        Assert.That(drops.Length, Is.EqualTo(2));
        foreach (InWorldItem drop in drops)
        {
            Vector3 offset = drop.transform.position - encounter.transform.position;
            Assert.That(Mathf.Abs(offset.x), Is.LessThanOrEqualTo(layout.LootSpawnHalfExtents.x));
            Assert.That(Mathf.Abs(offset.y), Is.LessThanOrEqualTo(layout.LootSpawnHalfExtents.y));
        }
    }

    private GameObject root;
    private GameObject enemyPrefab;
    private Transform player;
    private GameSceneController controller;
    private DungeonRoomVisualizer visualizer;
    private LootSystem lootSystem;
    private CombatRoomEncounter encounter;
    private Random.State randomState;

    private static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(target, value);
    }

    private void InvokeController(string method, params object[] arguments)
    {
        typeof(GameSceneController).GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, arguments);
    }

    private static LootTable GuaranteedTable()
    {
        return JsonUtility.FromJson<LootTable>(
            "{\"dropRates\":[{\"roomType\":1,\"dropRate\":1},{\"roomType\":2,\"dropRate\":1}]," +
            "\"weights\":[" +
            "{\"roomType\":1,\"lootTable\":[{\"SpawnableItem\":\"hair_upgrade\",\"dropWeight\":1}]}," +
            "{\"roomType\":2,\"lootTable\":[{\"SpawnableItem\":\"armor_plating\",\"dropWeight\":1}]}]}"
        );
    }

    [SetUp]
    public void SetUp()
    {
        randomState = Random.state;
        root = new GameObject("RoomRewardTests");
        enemyPrefab = new GameObject("TestEnemyTemplate");
        enemyPrefab.transform.SetParent(root.transform);
        enemyPrefab.transform.position = new Vector3(5000f, 5000f, 0f);
        var enemy = enemyPrefab.AddComponent<EnemyController>();
        enemy.enabled = false;
        SetField(enemy, "despawnDelay", 100f);

        var itemPrefab = new GameObject("TestItemTemplate");
        itemPrefab.transform.SetParent(root.transform);
        itemPrefab.transform.position = new Vector3(6000f, 6000f, 0f);
        itemPrefab.AddComponent<InWorldItem>();
        itemPrefab.AddComponent<SpriteRenderer>();

        var lootObject = new GameObject("TestLootSystem");
        lootObject.transform.SetParent(root.transform);
        lootObject.SetActive(false);
        lootSystem = lootObject.AddComponent<LootSystem>();
        SetField(lootSystem, "lootTables", GuaranteedTable());
        SetField(lootSystem, "itemPrefabBase", itemPrefab);
        lootObject.SetActive(true);
        Assert.That(LootSystem.Instance, Is.SameAs(lootSystem));

        var controllerObject = new GameObject("TestSceneController");
        controllerObject.transform.SetParent(root.transform);
        controller = controllerObject.AddComponent<GameSceneController>();
        // Exercise the event handlers without starting a second full game scene.
        controller.enabled = false;
        SetField(controller, "lootSystem", lootSystem);
        visualizer = controllerObject.AddComponent<DungeonRoomVisualizer>();
        SetField(controller, "roomVisualizer", visualizer);
        visualizer.OnDungeonCleared += (Action)Delegate.CreateDelegate(typeof(Action), controller,
            typeof(GameSceneController).GetMethod("ClearCombatRewardSubscriptions",
                BindingFlags.Instance | BindingFlags.NonPublic));

        player = new GameObject("TestPlayer").transform;
        player.SetParent(root.transform);
        player.position = new Vector3(1991f, -2000f, 0f);
        encounter = CreateRoom("FirstRoom", new Vector3(2000f, -2000f, 0f));
        Physics2D.SyncTransforms();
    }

    private CombatRoomEncounter CreateRoom(string name, Vector3 position)
    {
        var room = new GameObject(name);
        room.transform.SetParent(root.transform);
        room.transform.position = position;
        var result = room.AddComponent<CombatRoomEncounter>();
        SetField(result, "enemyPrefab", enemyPrefab);
        Register(result.gameObject, RoomType.CombatRoom);
        return result;
    }

    private void Register(GameObject roomObject, RoomType type)
    {
        var room = new CorridorRoom();
        room.SetRoomType(type);
        InvokeController("HandleRoomCreated", room, roomObject);
    }

    private void SpawnAndDefeat(CombatRoomEncounter room)
    {
        room.TrySpawn(player);
        EnemyController[] enemies = room.GetComponentsInChildren<EnemyController>();
        Assert.That(enemies.Length, Is.EqualTo(3));
        foreach (EnemyController enemy in enemies)
        {
            Assert.That(enemy.CurrentHP, Is.GreaterThan(0));
            enemy.TakeDamage(int.MaxValue);
            Assert.That(enemy.IsDead, Is.True);
        }
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (root != null)
        {
            root.SetActive(false);
            Object.Destroy(root);
        }
        yield return null;
        Random.state = randomState;
    }

    [UnityTest]
    public IEnumerator ClearAwardsOneCombatTableItemAtRoomCenter()
    {
        SpawnAndDefeat(encounter);
        yield return null;
        InWorldItem[] drops = encounter.GetComponentsInChildren<InWorldItem>();
        Assert.That(drops.Length, Is.EqualTo(1));
        Assert.That(drops[0].Item().getItemId(), Is.EqualTo("hair_upgrade"));
        Assert.That(drops[0].transform.position, Is.EqualTo(encounter.transform.position));
        Assert.That(drops[0].transform.parent, Is.SameAs(encounter.transform));
        Assert.That(drops[0].GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(6));
    }

    [UnityTest]
    public IEnumerator CombatRoomCreationDoesNotAwardLootBeforeTheFight()
    {
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
        Assert.That(encounter.HasSpawned, Is.False);
    }

    [UnityTest]
    public IEnumerator PartialDefeatDoesNotAwardLoot()
    {
        encounter.TrySpawn(player);
        encounter.GetComponentInChildren<EnemyController>().TakeDamage(int.MaxValue);
        yield return null;
        Assert.That(encounter.RemainingEnemies, Is.EqualTo(2));
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
    }

    [UnityTest]
    public IEnumerator ReturningToTheRoomDoesNotRepeatTheReward()
    {
        SpawnAndDefeat(encounter);
        yield return null;
        encounter.TrySpawn(player);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DuplicateRoomCreatedNotificationsDoNotDuplicateRewards()
    {
        Register(encounter.gameObject, RoomType.CombatRoom);
        Register(encounter.gameObject, RoomType.CombatRoom);
        SpawnAndDefeat(encounter);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DuplicateClearHandlerCallsDoNotReroll()
    {
        SpawnAndDefeat(encounter);
        yield return null;
        InvokeController("HandleCombatRoomCleared", encounter);
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator NoDropResultIsNotRetriedWhenReturning()
    {
        // Missing weights produce a deterministic null drop through the real API.
        SetField(lootSystem, "lootTables", JsonUtility.FromJson<LootTable>(
            "{\"dropRates\":[{\"roomType\":1,\"dropRate\":1}],\"weights\":[]}"));
        SpawnAndDefeat(encounter);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
        SetField(lootSystem, "lootTables", GuaranteedTable());
        Register(encounter.gameObject, RoomType.CombatRoom);
        encounter.TrySpawn(player);
        InvokeController("HandleCombatRoomCleared", encounter);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
    }

    [UnityTest]
    public IEnumerator SeparateRoomsEachHaveTheirOwnReward()
    {
        CombatRoomEncounter other = CreateRoom("OtherRoom", new Vector3(2040f, -2000f, 0f));
        SpawnAndDefeat(encounter);
        SpawnAndDefeat(other);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
        Assert.That(other.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DungeonClearCancelsOldRoomRewardSubscriptions()
    {
        visualizer.ClearDungeon();
        SpawnAndDefeat(encounter);
        yield return null;
        Assert.That(encounter.IsCleared, Is.True);
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
        CombatRoomEncounter fresh = CreateRoom("FreshRoom", new Vector3(2040f, -2000f, 0f));
        SpawnAndDefeat(fresh);
        yield return null;
        Assert.That(fresh.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DestroyingTheControllerCancelsPendingRewards()
    {
        Object.Destroy(controller);
        yield return null;
        SpawnAndDefeat(encounter);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>(), Is.Empty);
    }

    [UnityTest]
    public IEnumerator TreasureRoomsStillReceiveImmediateLoot()
    {
        SetField(controller, "secondItemChance", 0f);
        Register(encounter.gameObject, RoomType.TreasureRoom);
        yield return null;
        InWorldItem[] drops = encounter.GetComponentsInChildren<InWorldItem>();
        Assert.That(drops.Length, Is.EqualTo(1));
        Assert.That(drops[0].Item().getItemId(), Is.EqualTo("armor_plating"));
    }

    [UnityTest]
    public IEnumerator TreasureRoomsCanStillReceiveTwoDrops()
    {
        SetField(controller, "secondItemChance", 1f);
        Register(encounter.gameObject, RoomType.TreasureRoom);
        yield return null;
        Assert.That(encounter.GetComponentsInChildren<InWorldItem>().Length, Is.EqualTo(2));
    }
}
