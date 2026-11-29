
using System;
using System.Collections.Generic;
using UnityEngine;

public class DungeonGenerator : MonoBehaviour
{
    private List<Room> rooms = new List<Room>();
    private Room currentRoom;

    public event Action<Room> OnRoomChanged;
    public event Action<Room> OnRoomGenerated;

    [Header("Boss Room Settings")]
    [Min(1)]
    [SerializeField] private int minBossDistance = 4;

    [Header("Room Generation")]
    [Range(0f, 1f)]
    [SerializeField] private float treasureChance = 0.2f;

    [Min(0)]
    [SerializeField] private int maxTreasureRooms = 2;

    [Range(0f, 1f)]
    [SerializeField] private float combatChance = 0.7f;

    private static readonly Vector2Int[] directions =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    private const int MaximumGenerationAttempts = 8;
    private readonly RoomFactory roomFactory = new RoomFactory();
    public int LastGenerationAttempts { get; private set; }

    public Room GenerateRun(int seed, int roomCount)
    {
        rooms.Clear();
        currentRoom = null;
        LastGenerationAttempts = 0;
        roomCount = Mathf.Max(1, roomCount);
        // Keep one PRNG for the whole request: retries advance the seeded state.
        var random = new System.Random(seed);
        for (int attempt = 1; attempt <= MaximumGenerationAttempts; attempt++)
        {
            LastGenerationAttempts = attempt;
            List<Room> candidate = CreateCandidate(random, roomCount);
            if (!RoomMapValidator.TryValidate(candidate, roomCount, out string reason))
            {
                Debug.LogWarning("Rejected dungeon candidate for seed " + seed +
                    ", attempt " + attempt + ": " + reason, this);
                continue;
            }
            // Publish only the validated candidate, after all layouts are complete.
            foreach (Room room in candidate)
                room.GenerateLayout();
            rooms.AddRange(candidate);
            foreach (Room room in rooms)
                OnRoomGenerated?.Invoke(room);
            currentRoom = rooms[0];
            OnRoomChanged?.Invoke(currentRoom);
            Debug.Log("Generated " + rooms.Count + " validated rooms.", this);
            return currentRoom;
        }
        // A programming/configuration error must not publish an invalid map or loop forever.
        throw new InvalidOperationException("Could not generate a valid dungeon for seed " + seed +
            " after " + MaximumGenerationAttempts + " attempts.");
    }

    // Kept separate so alternative placement strategies use the same validation gate.
    protected virtual List<Room> CreateCandidate(System.Random random, int roomCount)
    {
        List<Vector2Int> positions = GeneratePositions(random, roomCount,
            out Vector2Int bossPosition, out Vector2Int bossApproachPosition);
        var candidate = new List<Room>();
        int treasureCount = 0;
        foreach (Vector2Int position in positions)
        {
            RoomType type;
            if (position == bossPosition)
                type = RoomType.BossRoom;
            else if (position == Vector2Int.zero || position == bossApproachPosition)
                type = RoomType.CorridorRoom;
            else if (treasureCount < maxTreasureRooms && random.NextDouble() < treasureChance)
            {
                type = RoomType.TreasureRoom;
                treasureCount++;
            }
            else if (random.NextDouble() < combatChance)
                type = RoomType.CombatRoom;
            else
                type = RoomType.CorridorRoom;
            Room room = roomFactory.CreateRoom(type);
            if (room == null)
                return null;
            room.SetPosition(position);
            candidate.Add(room);
        }
        ConnectRooms(candidate);
        return candidate;
    }
    private List<Vector2Int> GeneratePositions(
        System.Random random, int roomCount, out Vector2Int bossPosition,
        out Vector2Int bossApproachPosition)
    {
        var positions = new List<Vector2Int> { Vector2Int.zero };
        if (roomCount == 1)
        {
            bossPosition = Vector2Int.zero;
            bossApproachPosition = Vector2Int.zero;
            return positions;
        }

        int minimum = Mathf.Clamp(minBossDistance, 1, roomCount - 1);
        int distance = random.Next(minimum, Mathf.Max(minimum, roomCount / 2) + 1);
        // A monotonic L-shaped route has no shortcuts below the required distance.
        // Rotate it and choose how much of each leg to use, reproducibly by seed.
        Vector2Int forward = directions[random.Next(directions.Length)];
        Vector2Int side = new Vector2Int(-forward.y, forward.x);
        if (random.Next(2) == 0) side = -side;
        int sidewaysSteps = random.Next(distance);
        Vector2Int cursor = Vector2Int.zero;
        for (int i = 0; i < distance - 1; i++)
        {
            cursor += i < sidewaysSteps ? side : forward;
            positions.Add(cursor);
        }
        Vector2Int entrance = cursor;
        bossApproachPosition = entrance;
        Vector2Int nearCell = entrance + forward;
        // Extend away from the approach, then normalize to the lower-left anchor.
        Vector2Int farCell = nearCell + forward + side;
        bossPosition = new Vector2Int(Mathf.Min(nearCell.x, farCell.x), Mathf.Min(nearCell.y, farCell.y));
        var reserved = new HashSet<Vector2Int>();
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
            reserved.Add(bossPosition + new Vector2Int(x, y));

        var occupied = new HashSet<Vector2Int>(positions);
        // Reserve the entire footprint before expanding other rooms. Its perimeter
        // is also excluded except for the intended entrance, preventing extra doors.
        var excluded = new HashSet<Vector2Int>(reserved);
        foreach (Vector2Int cell in reserved)
        foreach (Vector2Int direction in directions)
            excluded.Add(cell + direction);
        excluded.Remove(entrance);
        occupied.UnionWith(reserved);
        var frontier = new List<Vector2Int>();
        foreach (Vector2Int position in positions)
            AddToFrontier(position, occupied, frontier);
        frontier.RemoveAll(excluded.Contains);
        while (positions.Count < roomCount - 1)
        {
            int index = random.Next(frontier.Count);
            Vector2Int position = frontier[index];
            frontier.RemoveAt(index);
            positions.Add(position);
            occupied.Add(position);
            AddToFrontier(position, occupied, frontier);
            frontier.RemoveAll(excluded.Contains);
        }
        positions.Add(bossPosition);
        return positions;
    }

    private void AddToFrontier(Vector2Int position, HashSet<Vector2Int> occupied,
        List<Vector2Int> frontier)
    {
        foreach (Vector2Int direction in directions)
        {
            Vector2Int neighbor = position + direction;
            if (!occupied.Contains(neighbor) && !frontier.Contains(neighbor))
                frontier.Add(neighbor);
        }
    }

    private void ConnectRooms(List<Room> candidate)
    {
        var roomMap = new Dictionary<Vector2Int, Room>();
        foreach (Room room in candidate)
        foreach (Vector2Int cell in room.GetOccupiedCells())
        {
            // Let the validator reject overlaps instead of throwing while linking.
            if (roomMap.ContainsKey(cell)) return;
            roomMap.Add(cell, room);
        }

        foreach (Room room in candidate)
        foreach (Vector2Int cell in room.GetOccupiedCells())
        {
            ConnectNeighbor(room, cell, Vector2Int.up, Direction.North, roomMap);
            ConnectNeighbor(room, cell, Vector2Int.down, Direction.South, roomMap);
            ConnectNeighbor(room, cell, Vector2Int.right, Direction.East, roomMap);
            ConnectNeighbor(room, cell, Vector2Int.left, Direction.West, roomMap);
        }
    }

    private void ConnectNeighbor(Room room, Vector2Int cell, Vector2Int offset,
        Direction direction, Dictionary<Vector2Int, Room> roomMap)
    {
        if (roomMap.TryGetValue(cell + offset, out Room neighbor) && neighbor != room)
            room.AddNeighbor(direction, neighbor, cell);
    }
    public Room GetCurrentRoom()
    {
        return currentRoom;
    }

    public bool TrySetCurrentRoom(Room room)
    {
        // Position tracking may also need to catch up after a dash or teleport.
        if (room == null || !rooms.Contains(room))
            return false;

        if (currentRoom == room)
            return true;

        currentRoom = room;
        OnRoomChanged?.Invoke(currentRoom);
        return true;
    }

    public bool TryTransition(Direction dir, out Room nextRoom)
    {
        nextRoom = null;

        if (currentRoom == null)
            return false;

        Room neighbor = currentRoom.GetNeighbor(dir);

        if (neighbor == null)
            return false;

        if (!rooms.Contains(neighbor) || !RoomMapValidator.IsValidConnection(currentRoom, dir, neighbor))
        {
            Debug.LogWarning("Rejected invalid transition from " + currentRoom.GetPosition() +
                " toward " + dir + " to " + neighbor.GetPosition() + ".", this);
            return false;
        }
        if (!TrySetCurrentRoom(neighbor))
            return false;
        nextRoom = neighbor;
        return true;
    }

    public List<Room> GetAllRooms()
    {
        return rooms;
    }



}
