using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class DungeonGenerationTests
{
    private GameObject root;
    private DungeonGenerator generator;
    private UnityEngine.Random.State randomState;
    private static readonly Direction[] Directions =
        (Direction[])Enum.GetValues(typeof(Direction));

    [SetUp]
    public void SetUp()
    {
        randomState = UnityEngine.Random.state;
        root = new GameObject("DungeonGenerationTests");
        generator = root.AddComponent<DungeonGenerator>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
        UnityEngine.Random.state = randomState;
    }

    // Change the same serialized settings exposed by Unity's Inspector.
    private void SetSetting<T>(string name, T value)
    {
        FieldInfo field = typeof(DungeonGenerator).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null, "Missing Inspector setting: " + name);
        field.SetValue(generator, value);
    }

    private List<Room> Generate(int count = 20, int seed = 12345)
    {
        generator.GenerateRun(seed, count);
        return generator.GetAllRooms();
    }

    private static Room Boss(IEnumerable<Room> rooms)
    {
        return rooms.Single(room => room.getRoomType() == RoomType.BossRoom);
    }

    // Independently traverse the public graph; do not infer distance from X alone.
    private static Dictionary<Room, int> DistancesFrom(Room start)
    {
        var distances = new Dictionary<Room, int> { [start] = 0 };
        var frontier = new Queue<Room>();
        frontier.Enqueue(start);
        while (frontier.Count > 0)
        {
            Room room = frontier.Dequeue();
            foreach (Direction direction in Directions)
            {
                Room next = room.GetNeighbor(direction);
                if (next == null || distances.ContainsKey(next))
                    continue;
                distances[next] = distances[room] + 1;
                frontier.Enqueue(next);
            }
        }
        return distances;
    }

    private static Vector2Int Offset(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Vector2Int.up;
            case Direction.South: return Vector2Int.down;
            case Direction.East: return Vector2Int.right;
            default: return Vector2Int.left;
        }
    }

    private static Direction Opposite(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Direction.South;
            case Direction.South: return Direction.North;
            case Direction.East: return Direction.West;
            default: return Direction.East;
        }
    }

    private static string LayoutSignature(IEnumerable<Room> rooms)
    {
        return string.Join("|", rooms.OrderBy(room => room.GetPosition().x)
            .ThenBy(room => room.GetPosition().y)
            .Select(room => room.GetPosition() + ":" + room.getRoomType() + ":" +
                string.Join(",", Directions.Select(direction => direction + "=" +
                    (room.GetNeighbor(direction)?.GetPosition().ToString() ?? "null")))));
    }

    [Test]
    public void ChampionAcceptanceChecksOneThousandMapsAndOneHundredDeterminismAndTransitionRuns()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            List<Room> generated = Generate(20, seed);
            Assert.That(RoomMapValidator.TryValidate(generated, 20, out string reason), Is.True, reason);
            Assert.That(DistancesFrom(generator.GetCurrentRoom()).Count, Is.EqualTo(20));
            Assert.That(generator.LastGenerationAttempts, Is.EqualTo(1));
            if (seed >= 100) continue;
            string signature = LayoutSignature(generated);
            Assert.That(LayoutSignature(Generate(20, seed)), Is.EqualTo(signature));
            foreach (Room room in generator.GetAllRooms())
            foreach (Direction direction in Directions)
            {
                generator.TrySetCurrentRoom(room);
                Room expected = room.GetNeighbor(direction);
                bool success = generator.TryTransition(direction, out Room next);
                Assert.That(success, Is.EqualTo(expected != null));
                Assert.That(next, Is.SameAs(expected));
                Assert.That(generator.GetCurrentRoom(), Is.SameAs(expected ?? room));
            }
        }
    }

    [Test]
    public void OutsideRunNeighborIsRejectedWithNullOutputAndNoStateChange()
    {
        Generate();
        Room start = generator.GetCurrentRoom();
        Room outside = new RoomFactory().CreateRoom(RoomType.CorridorRoom);
        outside.SetPosition(Vector2Int.right);
        start.AddNeighbor(Direction.East, outside);
        outside.AddNeighbor(Direction.West, start);
        int events = 0;
        generator.OnRoomChanged += room => events++;
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Rejected invalid transition"));
        Assert.That(generator.TryTransition(Direction.East, out Room next), Is.False);
        Assert.That(next, Is.Null);
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(start));
        Assert.That(events, Is.Zero);
        Assert.That(start.GetNeighbor(Direction.East), Is.SameAs(outside));
    }

    [Test]
    public void NonadjacentRoomInSameRunIsAlsoRejected()
    {
        Room boss = Boss(Generate());
        Room start = generator.GetCurrentRoom();
        start.AddNeighbor(Direction.East, boss);
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Rejected invalid transition"));
        Assert.That(generator.TryTransition(Direction.East, out Room next), Is.False);
        Assert.That(next, Is.Null);
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(start));
    }

    [Test]
    public void BeforeGenerationThereIsNoCurrentRoom()
    {
        Assert.That(generator.GetCurrentRoom(), Is.Null);
        Assert.That(generator.GetAllRooms(), Is.Empty);
    }

    [Test]
    public void LargeBossFootprintsNeverOverlapAndRemainReachableAcrossSeeds()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            int count = new[] { 2, 3, 5, 20, 80 }[seed % 5];
            List<Room> generated = Generate(count, seed);
            var occupied = new HashSet<Vector2Int>();
            foreach (Room room in generated)
            foreach (Vector2Int cell in room.GetOccupiedCells())
                Assert.That(occupied.Add(cell), Is.True, "Overlapping footprint, seed " + seed);
            Room boss = Boss(generated);
            Assert.That(boss.GridSize, Is.EqualTo(new Vector2Int(2, 2)));
            Assert.That(boss.GetOccupiedCells().Count(), Is.EqualTo(4));
            Assert.That(occupied.Count, Is.EqualTo(count + 3));
            var distances = DistancesFrom(generator.GetCurrentRoom());
            Assert.That(distances.Count, Is.EqualTo(count));
            Assert.That(distances[boss], Is.GreaterThanOrEqualTo(Mathf.Min(4, count - 1)));
            Assert.That(Directions.Count(boss.HasNeighbor), Is.EqualTo(1));
        }
    }

    [Test]
    public void BossPlacementVariesItsDirectionAndDistance()
    {
        var entrances = new HashSet<Direction>();
        var distances = new HashSet<int>();
        var positions = new HashSet<Vector2Int>();
        for (int seed = 0; seed < 100; seed++)
        {
            Room boss = Boss(Generate(20, seed));
            entrances.Add(Directions.Single(boss.HasNeighbor));
            distances.Add(DistancesFrom(generator.GetCurrentRoom())[boss]);
            positions.Add(boss.GetPosition());
        }
        Assert.That(entrances.Count, Is.EqualTo(4));
        Assert.That(distances.Count, Is.GreaterThan(1));
        Assert.That(positions.Count, Is.GreaterThan(10));
    }

    [Test]
    public void BossApproachIsAlwaysAQuietCorridorEvenWithGuaranteedCombatOrTreasure()
    {
        foreach (bool treasure in new[] { false, true })
        {
            SetSetting("treasureChance", treasure ? 1f : 0f);
            SetSetting("maxTreasureRooms", 100);
            SetSetting("combatChance", 1f);
            for (int seed = 0; seed < 50; seed++)
            {
                List<Room> rooms = Generate(20, seed);
                Room boss = Boss(rooms);
                Room approach = boss.GetNeighbor(Directions.Single(boss.HasNeighbor));
                Assert.That(approach, Is.TypeOf<CorridorRoom>());
                Assert.That(approach.getRoomType(), Is.EqualTo(RoomType.CorridorRoom));
                Assert.That(approach.EnemySpawnPoints, Is.Empty);
                var corridor = (CorridorRoom)approach;
                Assert.That(corridor.BossEntranceDirection.HasValue, Is.True);
                Assert.That(corridor.GetNeighbor(corridor.BossEntranceDirection.Value), Is.SameAs(boss));
                Assert.That(rooms.OfType<CorridorRoom>().Count(room => room.BossEntranceDirection.HasValue), Is.EqualTo(1));
            }
        }
    }

    [Test]
    public void TransitionBeforeGenerationFailsWithoutADestination()
    {
        Assert.That(generator.TryTransition(Direction.East, out Room next), Is.False);
        Assert.That(next, Is.Null);
        Assert.That(generator.GetCurrentRoom(), Is.Null);
    }

    [Test]
    public void RequestedRoomCountIsPreservedForSmallAndLargeRuns()
    {
        foreach (int count in new[] { 1, 2, 5, 12, 20, 80 })
            Assert.That(Generate(count).Count, Is.EqualTo(count), "Requested " + count);
    }

    [Test]
    public void ZeroRequestedRoomsProducesOneValidRoom()
    {
        List<Room> rooms = Generate(0);
        Assert.That(rooms.Count, Is.EqualTo(1));
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(rooms[0]));
    }

    [Test]
    public void NegativeRequestedRoomsProducesOneValidRoom()
    {
        Assert.That(Generate(-15).Count, Is.EqualTo(1));
        Assert.That(generator.GetCurrentRoom(), Is.Not.Null);
    }

    [Test]
    public void StartingRoomIsAtTheGridOrigin()
    {
        Generate();
        Assert.That(generator.GetCurrentRoom().GetPosition(), Is.EqualTo(Vector2Int.zero));
    }

    [Test]
    public void MultiRoomRunStartsInACorridor()
    {
        Generate();
        Assert.That(generator.GetCurrentRoom(), Is.TypeOf<CorridorRoom>());
        Assert.That(generator.GetCurrentRoom().getRoomType(), Is.EqualTo(RoomType.CorridorRoom));
    }

    [Test]
    public void GeneratedRoomsNeverShareAGridPosition()
    {
        List<Room> rooms = Generate(80);
        Assert.That(rooms.Select(room => room.GetPosition()).Distinct().Count(), Is.EqualTo(rooms.Count));
    }

    [Test]
    public void EveryRoomIsReachableFromTheStart()
    {
        List<Room> rooms = Generate(80);
        var distances = DistancesFrom(generator.GetCurrentRoom());
        CollectionAssert.AreEquivalent(rooms, distances.Keys);
    }

    [Test]
    public void DungeonContainsExactlyOneBossRoom()
    {
        Assert.That(Generate(50).Count(room => room.getRoomType() == RoomType.BossRoom), Is.EqualTo(1));
    }

    [Test]
    public void BossRoomHasExactlyOneEntrance()
    {
        Room boss = Boss(Generate(80));
        Assert.That(Directions.Count(boss.HasNeighbor), Is.EqualTo(1));
    }

    [Test]
    public void BossMeetsTheDefaultShortestPathDistance()
    {
        Room boss = Boss(Generate());
        Assert.That(DistancesFrom(generator.GetCurrentRoom())[boss], Is.GreaterThanOrEqualTo(4));
    }

    [Test]
    public void ConfiguredBossDistanceIsHonored()
    {
        SetSetting("minBossDistance", 8);
        Room boss = Boss(Generate(40));
        Assert.That(DistancesFrom(generator.GetCurrentRoom())[boss], Is.GreaterThanOrEqualTo(8));
        Assert.That(Directions.Count(boss.HasNeighbor), Is.EqualTo(1));
    }

    [Test]
    public void SmallDungeonClampsImpossibleBossDistance()
    {
        SetSetting("minBossDistance", 100);
        Room boss = Boss(Generate(3));
        Assert.That(DistancesFrom(generator.GetCurrentRoom())[boss], Is.EqualTo(2));
        Assert.That(Directions.Count(boss.HasNeighbor), Is.EqualTo(1));
    }

    [Test]
    public void SingleRoomDungeonIsABossWithoutEntrances()
    {
        Room boss = Boss(Generate(1));
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(boss));
        Assert.That(Directions.Any(boss.HasNeighbor), Is.False);
    }

    [Test]
    public void EveryConnectionHasAReciprocalConnection()
    {
        foreach (Room room in Generate(50))
        foreach (Direction direction in Directions)
        {
            Room neighbor = room.GetNeighbor(direction);
            if (neighbor != null)
                Assert.That(neighbor.GetNeighbor(Opposite(direction)), Is.SameAs(room));
        }
    }

    [Test]
    public void ConnectionsLeadToTheCorrectAdjacentGridCell()
    {
        foreach (Room room in Generate(50))
        foreach (Direction direction in Directions)
        {
            Room neighbor = room.GetNeighbor(direction);
            if (neighbor != null)
                Assert.That(neighbor.GetOccupiedCells(), Does.Contain(room.GetDoorwayCell(direction) + Offset(direction)));
        }
    }

    [Test]
    public void AllOccupiedAdjacentCellsAreConnectedAndEmptyCellsAreNot()
    {
        var generated = Generate(50);
        var byPosition = generated.SelectMany(room => room.GetOccupiedCells().Select(cell => new { cell, room }))
            .ToDictionary(entry => entry.cell, entry => entry.room);
        foreach (Room room in generated)
        foreach (Direction direction in Directions)
        {
            byPosition.TryGetValue(room.GetDoorwayCell(direction) + Offset(direction), out Room expected);
            if (expected == room) expected = null;
            Assert.That(room.GetNeighbor(direction), Is.SameAs(expected));
        }
    }

    [Test]
    public void SameSeedReproducesPositionsAndRoomTypes()
    {
        string first = LayoutSignature(Generate(40, 777));
        Assert.That(LayoutSignature(Generate(40, 777)), Is.EqualTo(first));
    }

    [Test]
    public void UnityRandomActivityDoesNotChangeASeededMap()
    {
        string first = LayoutSignature(Generate(40, 777));
        UnityEngine.Random.InitState(9876);
        for (int i = 0; i < 100; i++)
            UnityEngine.Random.Range(-1000, 1000);
        Assert.That(LayoutSignature(Generate(40, 777)), Is.EqualTo(first));
    }

    [Test]
    public void DifferentSeedsCanProduceDifferentLayouts()
    {
        string first = LayoutSignature(Generate(40, 12345));
        Assert.That(LayoutSignature(Generate(40, 54321)), Is.Not.EqualTo(first));
    }

    [Test]
    public void ZeroTreasureChanceProducesNoTreasureRooms()
    {
        SetSetting("treasureChance", 0f);
        Assert.That(Generate(50).Any(room => room is TreasureRoom), Is.False);
    }

    [Test]
    public void ZeroTreasureLimitOverridesGuaranteedTreasureChance()
    {
        SetSetting("treasureChance", 1f);
        SetSetting("maxTreasureRooms", 0);
        Assert.That(Generate(50).Any(room => room is TreasureRoom), Is.False);
    }

    [Test]
    public void TreasureRoomsNeverExceedTheirConfiguredLimit()
    {
        SetSetting("treasureChance", 1f);
        SetSetting("maxTreasureRooms", 3);
        Assert.That(Generate(50).Count(room => room is TreasureRoom), Is.EqualTo(3));
    }

    [Test]
    public void GuaranteedTreasureCannotReplaceStartOrBoss()
    {
        SetSetting("treasureChance", 1f);
        SetSetting("maxTreasureRooms", 100);
        List<Room> rooms = Generate(12);
        Assert.That(rooms.Count(room => room is TreasureRoom), Is.EqualTo(9));
        Assert.That(generator.GetCurrentRoom(), Is.TypeOf<CorridorRoom>());
        Assert.That(rooms.Count(room => room is BossRoom), Is.EqualTo(1));
    }

    [Test]
    public void GuaranteedCombatFillsEligibleNonSpecialRooms()
    {
        SetSetting("treasureChance", 0f);
        SetSetting("combatChance", 1f);
        Assert.That(Generate(12).Count(room => room is CombatRoom), Is.EqualTo(9));
    }

    [Test]
    public void ZeroCombatAndTreasureChancesLeaveCorridorsAndBoss()
    {
        SetSetting("treasureChance", 0f);
        SetSetting("combatChance", 0f);
        List<Room> rooms = Generate(12);
        Assert.That(rooms.Count(room => room is CorridorRoom), Is.EqualTo(11));
        Assert.That(rooms.Count(room => room is BossRoom), Is.EqualTo(1));
    }

    [Test]
    public void LogicalRoomTypeMatchesItsConcreteSubclass()
    {
        foreach (Room room in Generate(50))
        {
            switch (room.getRoomType())
            {
                case RoomType.CombatRoom: Assert.That(room, Is.TypeOf<CombatRoom>()); break;
                case RoomType.TreasureRoom: Assert.That(room, Is.TypeOf<TreasureRoom>()); break;
                case RoomType.CorridorRoom: Assert.That(room, Is.TypeOf<CorridorRoom>()); break;
                case RoomType.BossRoom: Assert.That(room, Is.TypeOf<BossRoom>()); break;
                default: Assert.Fail("Generated an unspecified room type."); break;
            }
        }
    }

    [Test]
    public void RegenerationReplacesOldRoomsInsteadOfAccumulatingThem()
    {
        Room[] oldRooms = Generate(30).ToArray();
        List<Room> newRooms = Generate(7, 54321);
        Assert.That(newRooms.Count, Is.EqualTo(7));
        Assert.That(newRooms.Intersect(oldRooms), Is.Empty);
        Assert.That(newRooms, Does.Contain(generator.GetCurrentRoom()));
    }

    [Test]
    public void RoomGeneratedEventReportsEveryRoomExactlyOnce()
    {
        var announced = new List<Room>();
        generator.OnRoomGenerated += announced.Add;
        List<Room> rooms = Generate(20);
        Assert.That(announced.Count, Is.EqualTo(20));
        Assert.That(announced.Distinct().Count(), Is.EqualTo(20));
        CollectionAssert.AreEquivalent(rooms, announced);
    }

    [Test]
    public void GenerationSubscribersSeeTheFullyConnectedMap()
    {
        int notifications = 0;
        generator.OnRoomGenerated += room =>
        {
            notifications++;
            Assert.That(generator.GetAllRooms().Count, Is.EqualTo(20));
            Assert.That(DistancesFrom(room).Count, Is.EqualTo(20));
        };
        Generate();
        Assert.That(notifications, Is.EqualTo(20));
    }

    [Test]
    public void StartingRoomEventFollowsAllGenerationEvents()
    {
        int generatedCount = 0;
        int changedCount = 0;
        Room announcedStart = null;
        generator.OnRoomGenerated += room => generatedCount++;
        generator.OnRoomChanged += room =>
        {
            changedCount++;
            announcedStart = room;
            Assert.That(generatedCount, Is.EqualTo(20));
            Assert.That(generator.GetCurrentRoom(), Is.SameAs(room));
        };
        Room returnedStart = generator.GenerateRun(12345, 20);
        Assert.That(changedCount, Is.EqualTo(1));
        Assert.That(announcedStart, Is.SameAs(returnedStart));
    }

    [Test]
    public void BlockedTransitionDoesNotChangeRoomOrRaiseAnEvent()
    {
        Room boss = Boss(Generate());
        generator.TrySetCurrentRoom(boss);
        int changes = 0;
        generator.OnRoomChanged += room => changes++;
        Direction blocked = Directions.First(direction => !boss.HasNeighbor(direction));
        Assert.That(generator.TryTransition(blocked, out Room next), Is.False);
        Assert.That(next, Is.Null);
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(boss));
        Assert.That(changes, Is.Zero);
    }

    [Test]
    public void ValidTransitionNotifiesOnceWithTheDestination()
    {
        Generate();
        Direction exit = Directions.First(generator.GetCurrentRoom().HasNeighbor);
        Room expected = generator.GetCurrentRoom().GetNeighbor(exit);
        int changes = 0;
        Room announced = null;
        generator.OnRoomChanged += room => { changes++; announced = room; };
        Assert.That(generator.TryTransition(exit, out Room next), Is.True);
        Assert.That(next, Is.SameAs(expected));
        Assert.That(generator.GetCurrentRoom(), Is.SameAs(expected));
        Assert.That(announced, Is.SameAs(expected));
        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void TransitionThroughTheOppositeDoorReturnsToStart()
    {
        Generate();
        Room start = generator.GetCurrentRoom();
        Direction exit = Directions.First(start.HasNeighbor);
        Assert.That(generator.TryTransition(exit, out _), Is.True);
        Assert.That(generator.TryTransition(Opposite(exit), out Room returned), Is.True);
        Assert.That(returned, Is.SameAs(start));
    }
}
