#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class BossRoomIntegrationTests
{
    private GameObject root;
    private GameObject arena;
    private Transform player;
    private BossController template;
    private BossRoomEncounter encounter;
    private RoomView view;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("BossRoomIntegrationTests");
        var holder = new GameObject("HiddenTemplate");
        holder.transform.SetParent(root.transform);
        holder.SetActive(false);
        var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL5_KC/FinalBoss.prefab");
        template = Object.Instantiate(bossPrefab, holder.transform).GetComponent<BossController>();
        template.gameObject.SetActive(false);
        var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL2_Jordan/BossRoomPrefab.prefab");
        arena = Object.Instantiate(roomPrefab, root.transform);
        arena.transform.position = new Vector3(-150, 90, 0);
        Room room = new BossRoom();
        room.SetRoomType(RoomType.BossRoom);
        room.AddNeighbor(Direction.West, new CorridorRoom(), Vector2Int.zero);
        view = arena.GetComponent<RoomView>();
        view.ConfigureFootprint(room, new Vector2(20, 12));
        view.ConfigureDoorways(room);
        encounter = arena.AddComponent<BossRoomEncounter>();
        encounter.Configure(template);
        player = new GameObject("Target").transform;
        player.SetParent(root.transform);
        player.position = arena.transform.position + Vector3.left * 15;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(root);
        yield return null;
    }

    private static void Tick(object component)
    {
        component.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(component, null);
    }

    [Test]
    public void SceneControllerRoutesGeneratedBossEntryAndDisablesFixedTrigger()
    {
        var oldTriggerObject = new GameObject("OldFixedBossTrigger");
        oldTriggerObject.transform.SetParent(root.transform);
        oldTriggerObject.SetActive(false);
        var trigger = oldTriggerObject.AddComponent<BossRoomTrigger>();
        typeof(BossRoomTrigger).GetField("boss", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(trigger, template);
        oldTriggerObject.SetActive(true);
        var controller = root.AddComponent<GameSceneController>();
        controller.enabled = false;
        Assert.That(trigger.GetComponent<BoxCollider2D>().enabled, Is.False);
        var visualizer = root.AddComponent<DungeonRoomVisualizer>();
        Room logicalRoom = new BossRoom();
        logicalRoom.SetRoomType(RoomType.BossRoom);
        var map = (Dictionary<Room, GameObject>)typeof(DungeonRoomVisualizer)
            .GetField("roomObjects", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(visualizer);
        map.Add(logicalRoom, arena);
        PlayerController target = player.gameObject.AddComponent<PlayerController>();
        target.enabled = false;
        foreach (var setting in new Dictionary<string, object> {
            { "roomVisualizer", visualizer }, { "playerController", target }, { "bossTemplate", template }
        })
            typeof(GameSceneController).GetField(setting.Key, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(controller, setting.Value);
        typeof(GameSceneController).GetMethod("HandleRoomCreated", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(controller, new object[] { logicalRoom, arena });
        typeof(GameSceneController).GetMethod("HandleRoomChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(controller, new object[] { logicalRoom });
        Assert.That(encounter.HasStarted, Is.True);
        Assert.That(view.IsCombatLocked, Is.True);
    }

    [Test]
    public void RealBossStartsAtGeneratedArenaOnlyOnceAndLocksItsDoor()
    {
        encounter.TryStart(player);
        BossController boss = arena.GetComponentInChildren<BossController>();
        Assert.That(encounter.HasStarted, Is.True);
        Assert.That(view.IsCombatLocked, Is.True);
        Assert.That(boss, Is.Not.Null);
        Assert.That(boss.transform.position, Is.EqualTo(arena.transform.position));
        Assert.That(boss.GetCurrentPhase().PhaseName, Is.Not.EqualTo("None"));
        Assert.That(template.gameObject.activeSelf, Is.False);
        encounter.TryStart(player);
        Assert.That(arena.GetComponentsInChildren<BossController>().Length, Is.EqualTo(1));
    }

    [Test]
    public void BossWaitsForPlayerToClearOffsetDoorway()
    {
        player.position = arena.transform.position + new Vector3(-19.7f, -6, 0);
        encounter.TryStart(player);
        Assert.That(encounter.HasStarted, Is.False);
        Assert.That(view.IsCombatLocked, Is.False);
        player.position = arena.transform.position + new Vector3(-18, -6, 0);
        Tick(encounter);
        Assert.That(encounter.HasStarted, Is.True);
        Assert.That(view.IsCombatLocked, Is.True);
    }

    [UnityTest]
    public IEnumerator FullBossDefeatReopensEntranceAndCannotRestart()
    {
        encounter.TryStart(player);
        BossController boss = arena.GetComponentInChildren<BossController>();
        boss.TakeDamage(int.MaxValue); // Mandatory Phase 2 minion wave.
        BossMinionSpawner spawner = boss.GetComponent<BossMinionSpawner>();
        Assert.That(spawner.LivingMinionCount, Is.EqualTo(3));
        for (int i = 0; i < 3; i++) spawner.DamageOneLivingMinion(int.MaxValue);
        Tick(boss);
        boss.TakeDamage(int.MaxValue);
        Assert.That(encounter.IsCleared, Is.True);
        Assert.That(view.IsCombatLocked, Is.False);
        Assert.That(arena.transform.Find("WestDoorBlocker").gameObject.activeSelf, Is.False);
        Assert.That(arena.transform.Find("NorthDoorBlocker").gameObject.activeSelf, Is.True);
        encounter.TryStart(player);
        Assert.That(arena.GetComponentsInChildren<BossController>().Length, Is.EqualTo(1));
        yield return null;
    }

    [Test]
    public void MissingBossTemplateLeavesDoorsOpen()
    {
        encounter.Configure(null);
        LogAssert.Expect(LogType.Warning, "Boss room needs a configured BossController template; doors remain open.");
        encounter.TryStart(player);
        Assert.That(encounter.HasStarted, Is.False);
        Assert.That(view.IsCombatLocked, Is.False);
    }

    [UnityTest]
    public IEnumerator UnexpectedBossRemovalReleasesLock()
    {
        encounter.TryStart(player);
        Object.Destroy(arena.GetComponentInChildren<BossController>().gameObject);
        yield return null;
        Tick(encounter);
        Assert.That(view.IsCombatLocked, Is.False);
    }
}
#endif
