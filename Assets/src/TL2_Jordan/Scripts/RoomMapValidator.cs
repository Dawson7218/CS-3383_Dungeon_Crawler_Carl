using System.Collections.Generic;
using UnityEngine;

public static class RoomMapValidator
{
    private static readonly Direction[] directions =
        { Direction.North, Direction.South, Direction.East, Direction.West };

    public static bool TryValidate(IReadOnlyList<Room> rooms, int expectedCount, out string reason)
    {
        reason = null;
        if (rooms == null || rooms.Count != expectedCount || expectedCount < 1)
        {
            reason = "Room count does not match the requested count.";
            return false;
        }
        var members = new HashSet<Room>();
        var occupied = new Dictionary<Vector2Int, Room>();
        foreach (Room room in rooms)
        {
            if (room == null || !members.Add(room) || !HasMatchingType(room) ||
                room.GridSize.x < 1 || room.GridSize.y < 1)
            {
                reason = "Map contains a missing, duplicate, or invalid room.";
                return false;
            }
            foreach (Vector2Int cell in room.GetOccupiedCells())
            {
                if (occupied.ContainsKey(cell))
                {
                    reason = "Room footprints overlap at " + cell + ".";
                    return false;
                }
                occupied.Add(cell, room);
            }
        }
        if (rooms[0].GetPosition() != Vector2Int.zero)
        {
            reason = "Starting room is not at the grid origin.";
            return false;
        }
        foreach (Room room in rooms)
        {
            foreach (Direction direction in directions)
            {
                Room neighbor = room.GetNeighbor(direction);
                if (neighbor != null && (!members.Contains(neighbor) || !IsValidConnection(room, direction, neighbor)))
                {
                    reason = "Invalid " + direction + " connection from " + room.GetPosition() + ".";
                    return false;
                }
            }
            // Touching occupied cells must have a corresponding graph edge.
            foreach (Vector2Int cell in room.GetOccupiedCells())
            foreach (Direction direction in directions)
            {
                GetDirection(direction, out Vector2Int offset, out _);
                if (occupied.TryGetValue(cell + offset, out Room neighbor) && neighbor != room &&
                    room.GetNeighbor(direction) != neighbor)
                {
                    reason = "Missing adjacency from " + cell + " toward " + direction + ".";
                    return false;
                }
            }
        }
        var reached = new HashSet<Room> { rooms[0] };
        var pending = new Queue<Room>();
        pending.Enqueue(rooms[0]);
        while (pending.Count > 0)
        {
            Room room = pending.Dequeue();
            foreach (Direction direction in directions)
            {
                Room neighbor = room.GetNeighbor(direction);
                if (neighbor != null && reached.Add(neighbor))
                    pending.Enqueue(neighbor);
            }
        }
        if (reached.Count != expectedCount)
        {
            reason = "Not every room is reachable from the starting room.";
            return false;
        }
        return true;
    }

    public static bool IsValidConnection(Room source, Direction direction, Room destination)
    {
        if (source == null || destination == null || source == destination ||
            !GetDirection(direction, out Vector2Int offset, out Direction opposite))
            return false;
        Vector2Int from = source.GetDoorwayCell(direction);
        Vector2Int to = destination.GetDoorwayCell(opposite);
        return ContainsCell(source, from) && ContainsCell(destination, to) &&
            from + offset == to && destination.GetNeighbor(opposite) == source;
    }

    private static bool ContainsCell(Room room, Vector2Int cell)
    {
        Vector2Int position = room.GetPosition();
        return cell.x >= position.x && cell.x < position.x + room.GridSize.x &&
            cell.y >= position.y && cell.y < position.y + room.GridSize.y;
    }

    private static bool HasMatchingType(Room room)
    {
        switch (room.getRoomType())
        {
            case RoomType.CombatRoom: return room is CombatRoom;
            case RoomType.TreasureRoom: return room is TreasureRoom;
            case RoomType.CorridorRoom: return room is CorridorRoom;
            case RoomType.BossRoom: return room is BossRoom;
            default: return false;
        }
    }

    private static bool GetDirection(Direction direction, out Vector2Int offset, out Direction opposite)
    {
        switch (direction)
        {
            case Direction.North: offset = Vector2Int.up; opposite = Direction.South; return true;
            case Direction.South: offset = Vector2Int.down; opposite = Direction.North; return true;
            case Direction.East: offset = Vector2Int.right; opposite = Direction.West; return true;
            case Direction.West: offset = Vector2Int.left; opposite = Direction.East; return true;
            default: offset = Vector2Int.zero; opposite = default; return false;
        }
    }
}
