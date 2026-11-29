using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class RoomLayoutTests
{
    [TestCase(Direction.North)]
    [TestCase(Direction.South)]
    [TestCase(Direction.East)]
    [TestCase(Direction.West)]
    public void BossApproachWarningsPointAtTheBossAndHaveNoColliders(Direction direction)
    {
        var texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        var root = new GameObject("BossApproachTest");
        try
        {
            var template = new GameObject("NorthDoorBlocker");
            template.transform.SetParent(root.transform, false);
            template.AddComponent<SpriteRenderer>().sprite = sprite;
            var corridor = new CorridorRoom();
            corridor.AddNeighbor(direction, new BossRoom());
            corridor.GenerateLayout();
            root.AddComponent<RoomView>().ApplyLayout(corridor);
            Assert.That(corridor.BossEntranceDirection, Is.EqualTo(direction));
            Transform warnings = root.transform.Find("BossApproachWarnings");
            Assert.That(warnings, Is.Not.Null);
            Assert.That(warnings.childCount, Is.EqualTo(14));
            Assert.That(warnings.GetComponentsInChildren<Collider2D>(), Is.Empty);
            Vector2 forward = direction == Direction.North ? Vector2.up : direction == Direction.South ? Vector2.down :
                direction == Direction.East ? Vector2.right : Vector2.left;
            foreach (Transform warning in warnings)
                Assert.That(Vector2.Dot(warning.localPosition, forward), Is.GreaterThan(0f));
            foreach (SpriteRenderer light in root.transform.Find("LayoutGuideLights").GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.That(light.color.r, Is.EqualTo(1f));
                Assert.That(light.color.g, Is.LessThan(0.3f));
            }
            corridor.AddNeighbor(direction, new CorridorRoom());
            corridor.GenerateLayout();
            Assert.That(corridor.BossEntranceDirection.HasValue, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void RoomViewTurnsCorridorAndBossLayoutsIntoNonblockingLights()
    {
        var texture = new Texture2D(2, 2);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        try
        {
            foreach (Room room in new Room[] { new CorridorRoom(), new BossRoom() })
            {
                var root = new GameObject("LayoutViewTest");
                try
                {
                    var wall = new GameObject("NorthDoorBlocker");
                    wall.transform.SetParent(root.transform, false);
                    wall.AddComponent<SpriteRenderer>().sprite = sprite;
                    var view = root.AddComponent<RoomView>();
                    room.AddNeighbor(Direction.East, new CorridorRoom());
                    room.GenerateLayout();
                    view.ApplyLayout(room);
                    Transform lights = root.transform.Find("LayoutGuideLights");
                    Assert.That(lights, Is.Not.Null);
                    Assert.That(lights.childCount, Is.EqualTo(room.FloorMarkers.Count));
                    for (int i = 0; i < lights.childCount; i++)
                    {
                        Assert.That((Vector2)lights.GetChild(i).localPosition, Is.EqualTo(room.FloorMarkers[i]));
                        Assert.That(lights.GetChild(i).GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
                        Assert.That(lights.GetChild(i).GetComponent<Collider2D>(), Is.Null);
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
        }
        finally
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void RoomIsAbstractAndProvidesAVirtualLayoutMethod()
    {
        Assert.That(typeof(Room).IsAbstract, Is.True);
        Assert.That(typeof(Room).GetMethod("GenerateLayout").IsVirtual, Is.True);
        Assert.That(typeof(Room).GetMethod("GenerateLayout").IsAbstract, Is.False);
    }

    [Test]
    public void CombatOverrideBuildsNineDistinctArenaSpawnPoints()
    {
        Room room = new CombatRoom();
        room.GenerateLayout();
        Assert.That(room.EnemySpawnPoints.Count, Is.EqualTo(9));
        Assert.That(new HashSet<Vector2>(room.EnemySpawnPoints).Count, Is.EqualTo(9));
        foreach (Vector2 point in room.EnemySpawnPoints)
        {
            Assert.That(Mathf.Abs(point.x), Is.LessThanOrEqualTo(3f));
            Assert.That(Mathf.Abs(point.y), Is.LessThanOrEqualTo(2f));
        }
    }

    [Test]
    public void TreasureOverrideDefinesItsSafeLootArea()
    {
        Room room = new TreasureRoom();
        room.GenerateLayout();
        Assert.That(room.LootSpawnHalfExtents, Is.EqualTo(new Vector2(8f, 4f)));
        Assert.That(room.EnemySpawnPoints, Is.Empty);
    }

    [Test]
    public void CorridorOverridePlacesLightsOnlyTowardConnectedDoors()
    {
        Room room = new CorridorRoom();
        room.AddNeighbor(Direction.North, new CorridorRoom());
        room.AddNeighbor(Direction.West, new CorridorRoom());
        room.GenerateLayout();
        Assert.That(room.FloorMarkers.Count, Is.EqualTo(6));
        foreach (Vector2 point in room.FloorMarkers)
            Assert.That((point.x == 0f && point.y > 0f) || (point.x < 0f && point.y == 0f), Is.True);
    }

    [Test]
    public void BossOverrideMarksTheArenaWithoutOccupyingItsCenter()
    {
        Room room = new BossRoom();
        room.GenerateLayout();
        CollectionAssert.AreEquivalent(new[] {
            new Vector2(-8f, -5f), new Vector2(-8f, 5f),
            new Vector2(8f, -5f), new Vector2(8f, 5f)
        }, room.FloorMarkers);
        Assert.That(room.EnemySpawnPoints, Is.Empty);
    }

    [Test]
    public void RepeatedGenerationDoesNotAccumulateLayoutObjects()
    {
        foreach (Room room in new Room[] {
            new CombatRoom(), new TreasureRoom(), new CorridorRoom(), new BossRoom()
        })
        {
            room.AddNeighbor(Direction.East, new CorridorRoom());
            room.GenerateLayout();
            var enemies = new List<Vector2>(room.EnemySpawnPoints);
            var markers = new List<Vector2>(room.FloorMarkers);
            Vector2 bounds = room.LootSpawnHalfExtents;
            room.GenerateLayout();
            CollectionAssert.AreEqual(enemies, room.EnemySpawnPoints);
            CollectionAssert.AreEqual(markers, room.FloorMarkers);
            Assert.That(room.LootSpawnHalfExtents, Is.EqualTo(bounds));
        }
    }

    [Test]
    public void BaseReferencesDispatchToFourDifferentLayouts()
    {
        var signatures = new HashSet<string>();
        foreach (Room room in new Room[] {
            new CombatRoom(), new TreasureRoom(), new CorridorRoom(), new BossRoom()
        })
        {
            room.AddNeighbor(Direction.East, new CorridorRoom());
            room.GenerateLayout();
            signatures.Add(room.EnemySpawnPoints.Count + ":" +
                room.LootSpawnHalfExtents + ":" + room.FloorMarkers.Count);
        }
        Assert.That(signatures.Count, Is.EqualTo(4));
    }

    [Test]
    public void GeneratorCompletesLayoutsBeforeAnnouncingRooms()
    {
        var root = new GameObject("LayoutGenerationTest");
        try
        {
            var generator = root.AddComponent<DungeonGenerator>();
            int announcements = 0;
            generator.OnRoomGenerated += room =>
            {
                announcements++;
                if (room is CombatRoom)
                    Assert.That(room.EnemySpawnPoints.Count, Is.EqualTo(9));
                else if (room is TreasureRoom)
                    Assert.That(room.LootSpawnHalfExtents, Is.EqualTo(new Vector2(8f, 4f)));
                else if (room is BossRoom)
                    Assert.That(room.FloorMarkers.Count, Is.EqualTo(4));
                else
                {
                    int connections = 0;
                    foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
                        if (room.HasNeighbor(direction)) connections++;
                    Assert.That(room.FloorMarkers.Count, Is.EqualTo(connections * 3));
                }
            };
            generator.GenerateRun(12345, 40);
            Assert.That(announcements, Is.EqualTo(40));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
