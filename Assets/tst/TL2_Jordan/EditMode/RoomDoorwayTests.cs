using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class RoomDoorwayTests
{
    private GameObject root;
    private RoomView view;
    private static readonly Direction[] Directions =
        (Direction[])Enum.GetValues(typeof(Direction));

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("RoomDoorwayTests");
        view = root.AddComponent<RoomView>();
        foreach (Direction direction in Directions)
        {
            var wall = new GameObject(direction + "DoorBlocker");
            wall.transform.SetParent(root.transform, false);
            wall.AddComponent<BoxCollider2D>();
        }
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
    }

    private GameObject Blocker(Direction direction)
    {
        return root.transform.Find(direction + "DoorBlocker").gameObject;
    }

    [TestCase(Direction.North, 0)]
    [TestCase(Direction.North, 1)]
    [TestCase(Direction.South, 0)]
    [TestCase(Direction.South, 1)]
    [TestCase(Direction.East, 0)]
    [TestCase(Direction.East, 1)]
    [TestCase(Direction.West, 0)]
    [TestCase(Direction.West, 1)]
    public void LargeBossGeometryAlignsItsDoorWithEitherCellOnEachSide(Direction direction, int lane)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL2_Jordan/BossRoomPrefab.prefab");
        GameObject arena = Object.Instantiate(prefab);
        try
        {
            Room boss = new BossRoom();
            boss.SetPosition(new Vector2Int(-3, 2));
            bool horizontal = direction == Direction.North || direction == Direction.South;
            Vector2Int cell = boss.GetPosition() + (horizontal
                ? new Vector2Int(lane, direction == Direction.North ? 1 : 0)
                : new Vector2Int(direction == Direction.East ? 1 : 0, lane));
            boss.AddNeighbor(direction, new CorridorRoom(), cell);
            arena.transform.position = new Vector3(-50, 30, 0);
            RoomView bossView = arena.GetComponent<RoomView>();
            bossView.ConfigureFootprint(boss, new Vector2(20, 12));
            bossView.ConfigureDoorways(boss);
            Transform door = arena.transform.Find(direction + "DoorBlocker");
            Vector3 doorCenter = door.position;
            Assert.That(horizontal ? doorCenter.x : doorCenter.y,
                Is.EqualTo(horizontal ? cell.x * 20 : cell.y * 12).Within(0.001f));
            Assert.That(horizontal ? Mathf.Abs(door.localPosition.y) : Mathf.Abs(door.localPosition.x),
                Is.EqualTo(horizontal ? 11.75f : 19.75f).Within(0.001f));
            Assert.That(door.gameObject.activeSelf, Is.False);
            Assert.That(arena.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(arena.transform.Find("Floor").localScale, Is.EqualTo(new Vector3(39.25f, 23.125f, 1)));
            // Both wall segments must end exactly at the offset doorway edges.
            string first = horizontal ? direction + "WallLeft" : direction == Direction.East ? "EastWallBotoom" : "WestWallBottom";
            string second = horizontal ? direction + "WallRight" : direction + "WallTop";
            Transform a = arena.transform.Find(first);
            Transform b = arena.transform.Find(second);
            float offset = horizontal ? door.localPosition.x : door.localPosition.y;
            float gap = horizontal ? 4f : 2f;
            Assert.That(horizontal ? a.localPosition.x + a.localScale.x / 2 : a.localPosition.y + a.localScale.y / 2,
                Is.EqualTo(offset - gap / 2).Within(0.001f));
            Assert.That(horizontal ? b.localPosition.x - b.localScale.x / 2 : b.localPosition.y - b.localScale.y / 2,
                Is.EqualTo(offset + gap / 2).Within(0.001f));
        }
        finally { Object.DestroyImmediate(arena); }
    }

    [Test]
    public void UnlockingRestoresOnlyConnectedExitsAndPreservesPermanentWalls()
    {
        Room room = new CombatRoom();
        room.AddNeighbor(Direction.East, new CorridorRoom());
        view.ConfigureDoorways(room);
        view.SetCombatLocked(true);
        foreach (Direction direction in Directions)
            Assert.That(Blocker(direction).activeSelf, Is.True);
        view.ConfigureDoorways(room);
        Assert.That(Blocker(Direction.East).activeSelf, Is.True);
        view.SetCombatLocked(false);
        foreach (Direction direction in Directions)
            Assert.That(Blocker(direction).activeSelf, Is.EqualTo(direction != Direction.East));
    }

    [Test]
    public void RoomWithoutNeighborsClosesAllFourDoorways()
    {
        view.ConfigureDoorways(new CorridorRoom());
        foreach (Direction direction in Directions)
        {
            Assert.That(Blocker(direction).activeInHierarchy, Is.True);
            Assert.That(Blocker(direction).GetComponent<BoxCollider2D>().enabled, Is.True);
        }
    }

    [Test]
    public void EachConnectionOpensOnlyItsMatchingDoorway()
    {
        foreach (Direction connected in Directions)
        {
            var room = new CorridorRoom();
            room.AddNeighbor(connected, new CorridorRoom());
            view.ConfigureDoorways(room);
            foreach (Direction direction in Directions)
                Assert.That(Blocker(direction).activeInHierarchy, Is.EqualTo(direction != connected));
        }
    }

    [Test]
    public void FourWayJunctionDisablesAllDoorwayWallsAndTheirCollisions()
    {
        var room = new CorridorRoom();
        foreach (Direction direction in Directions)
            room.AddNeighbor(direction, new CorridorRoom());
        view.ConfigureDoorways(room);
        foreach (Direction direction in Directions)
            Assert.That(Blocker(direction).GetComponent<BoxCollider2D>().gameObject.activeInHierarchy,
                Is.False);
    }

    [Test]
    public void ReconfigurationClosesPreviouslyOpenDoors()
    {
        var firstRoom = new CorridorRoom();
        firstRoom.AddNeighbor(Direction.East, new CorridorRoom());
        view.ConfigureDoorways(firstRoom);
        Assert.That(Blocker(Direction.East).activeSelf, Is.False);

        var secondRoom = new CorridorRoom();
        secondRoom.AddNeighbor(Direction.North, new CorridorRoom());
        view.ConfigureDoorways(secondRoom);
        Assert.That(Blocker(Direction.East).activeSelf, Is.True);
        Assert.That(Blocker(Direction.North).activeSelf, Is.False);
    }

    [Test]
    public void NullRoomDoesNotChangeExistingDoorwayStates()
    {
        var room = new CorridorRoom();
        room.AddNeighbor(Direction.South, new CorridorRoom());
        view.ConfigureDoorways(room);
        view.ConfigureDoorways(null);
        Assert.That(Blocker(Direction.South).activeSelf, Is.False);
        Assert.That(Blocker(Direction.North).activeSelf, Is.True);
        Assert.That(Blocker(Direction.East).activeSelf, Is.True);
        Assert.That(Blocker(Direction.West).activeSelf, Is.True);
    }

    [Test]
    public void ProductionRoomVariantsHaveTheCorrectLogicalTypes()
    {
        var specifications = new[] {
            ("Combat", RoomType.CombatRoom), ("Treasure", RoomType.TreasureRoom),
            ("Corridor", RoomType.CorridorRoom), ("Boss", RoomType.BossRoom)
        };
        foreach (var specification in specifications)
        {
            string path = "Assets/prefabs/TL2_Jordan/" + specification.Item1 + "RoomPrefab.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            RoomView roomView = prefab.GetComponent<RoomView>();
            Assert.That(roomView, Is.Not.Null, path);
            Assert.That(roomView.GetRoomType(), Is.EqualTo(specification.Item2), path);
        }
    }

    [Test]
    public void BaseRoomContainsFourSolidDoorwayBlockers()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/prefabs/TL2_Jordan/BaseRoom.prefab");
        Assert.That(prefab, Is.Not.Null);
        foreach (Direction direction in Directions)
        {
            Transform blocker = prefab.transform.Find(direction + "DoorBlocker");
            Assert.That(blocker, Is.Not.Null, direction.ToString());
            BoxCollider2D collider = blocker.GetComponent<BoxCollider2D>();
            Assert.That(collider, Is.Not.Null, direction.ToString());
            Assert.That(collider.isTrigger, Is.False);
            Assert.That(blocker.GetComponent<SpriteRenderer>(), Is.Not.Null);
        }
    }
}
