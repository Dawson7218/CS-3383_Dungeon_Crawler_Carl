using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class RoomMapValidationTests
{
    private static Room RoomAt(Vector2Int position, RoomType type = RoomType.CorridorRoom)
    {
        Room room = new RoomFactory().CreateRoom(type);
        room.SetPosition(position);
        return room;
    }

    private static void Link(Room left, Room right)
    {
        left.AddNeighbor(Direction.East, right);
        right.AddNeighbor(Direction.West, left);
    }

    [Test]
    public void ValidTwoRoomMapPasses()
    {
        Room a = RoomAt(Vector2Int.zero), b = RoomAt(Vector2Int.right);
        Link(a, b);
        Assert.That(RoomMapValidator.TryValidate(new[] { a, b }, 2, out string reason), Is.True, reason);
    }

    [Test]
    public void WrongCountAndNullRoomsAreRejected()
    {
        Assert.That(RoomMapValidator.TryValidate(null, 1, out _), Is.False);
        Assert.That(RoomMapValidator.TryValidate(new Room[0], 0, out _), Is.False);
        Assert.That(RoomMapValidator.TryValidate(new[] { RoomAt(Vector2Int.zero) }, 2, out _), Is.False);
        Assert.That(RoomMapValidator.TryValidate(new Room[] { null }, 1, out _), Is.False);
    }

    [Test]
    public void OverlappingBossFootprintIsRejected()
    {
        var rooms = new[] { RoomAt(Vector2Int.zero, RoomType.BossRoom), RoomAt(Vector2Int.one) };
        Assert.That(RoomMapValidator.TryValidate(rooms, 2, out string reason), Is.False);
        Assert.That(reason, Does.Contain("overlap"));
    }

    [Test]
    public void DisconnectedIslandsAreRejectedByTraversal()
    {
        var rooms = new[] { RoomAt(Vector2Int.zero), RoomAt(new Vector2Int(5, 0)) };
        Assert.That(RoomMapValidator.TryValidate(rooms, 2, out string reason), Is.False);
        Assert.That(reason, Does.Contain("reachable"));
    }

    [Test]
    public void TouchingRoomsWithoutLinksAreRejected()
    {
        var rooms = new[] { RoomAt(Vector2Int.zero), RoomAt(Vector2Int.right) };
        Assert.That(RoomMapValidator.TryValidate(rooms, 2, out string reason), Is.False);
        Assert.That(reason, Does.Contain("adjacency"));
    }

    [Test]
    public void OneWayAndOutsideRunLinksAreRejected()
    {
        Room a = RoomAt(Vector2Int.zero), b = RoomAt(Vector2Int.right);
        a.AddNeighbor(Direction.East, b);
        Assert.That(RoomMapValidator.TryValidate(new[] { a, b }, 2, out _), Is.False);
        Link(a, b);
        Assert.That(RoomMapValidator.TryValidate(new[] { a }, 1, out _), Is.False);
    }

    [Test]
    public void ReciprocalLinksAcrossNonadjacentCellsAreRejected()
    {
        Room a = RoomAt(Vector2Int.zero), b = RoomAt(new Vector2Int(5, 0));
        Link(a, b);
        Assert.That(RoomMapValidator.TryValidate(new[] { a, b }, 2, out _), Is.False);
    }

    [Test]
    public void DuplicateReferencesAndMismatchedTypesAreRejected()
    {
        Room a = RoomAt(Vector2Int.zero);
        Assert.That(RoomMapValidator.TryValidate(new[] { a, a }, 2, out _), Is.False);
        a.SetRoomType(RoomType.BossRoom);
        Assert.That(RoomMapValidator.TryValidate(new[] { a }, 1, out _), Is.False);
        a.SetRoomType(RoomType.None);
        Assert.That(RoomMapValidator.TryValidate(new[] { a }, 1, out _), Is.False);
    }

    [Test]
    public void BossDoorwayMustMatchTheApproachLane()
    {
        Room approach = RoomAt(Vector2Int.zero);
        Room boss = RoomAt(Vector2Int.right, RoomType.BossRoom);
        Link(approach, boss);
        Assert.That(RoomMapValidator.TryValidate(new[] { approach, boss }, 2, out _), Is.True);
        boss.AddNeighbor(Direction.West, approach, new Vector2Int(1, 1));
        Assert.That(RoomMapValidator.TryValidate(new[] { approach, boss }, 2, out _), Is.False);
    }
}
