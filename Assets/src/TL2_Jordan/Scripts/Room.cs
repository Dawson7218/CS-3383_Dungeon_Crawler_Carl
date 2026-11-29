
using System.Collections.Generic;
using UnityEngine;

public abstract class Room
{
    // Position is the lower-left occupied cell; ordinary rooms occupy one cell.
    public virtual Vector2Int GridSize => Vector2Int.one;
    private readonly Dictionary<Direction, Vector2Int> doorwayCells = new Dictionary<Direction, Vector2Int>();

    public IEnumerable<Vector2Int> GetOccupiedCells()
    {
        for (int x = 0; x < GridSize.x; x++)
        for (int y = 0; y < GridSize.y; y++)
            yield return GetPosition() + new Vector2Int(x, y);
    }

    public Vector2Int GetDoorwayCell(Direction direction)
    {
        return doorwayCells.TryGetValue(direction, out Vector2Int cell) ? cell : GetPosition();
    }

    public void AddNeighbor(Direction direction, Room room, Vector2Int doorwayCell)
    {
        AddNeighbor(direction, room);
        doorwayCells[direction] = doorwayCell;
    }
    private readonly List<Vector2> enemySpawnPoints = new List<Vector2>();
    private readonly List<Vector2> floorMarkers = new List<Vector2>();
    public IReadOnlyList<Vector2> EnemySpawnPoints => enemySpawnPoints;
    public IReadOnlyList<Vector2> FloorMarkers => floorMarkers;
    public Vector2 LootSpawnHalfExtents { get; protected set; }

    protected void AddEnemySpawnPoint(Vector2 position) => enemySpawnPoints.Add(position);
    protected void AddFloorMarker(Vector2 position) => floorMarkers.Add(position);
    private RoomType roomType;
    private Vector2Int gridPosition;

    private Dictionary<Direction, Room> neighbors = new Dictionary<Direction, Room>();

    public void SetRoomType(RoomType type)
    {
        roomType = type;
    }

    public RoomType getRoomType()
    {
        return roomType;
    }

    public void SetPosition(Vector2Int position)
    {
        gridPosition = position;
    }

    public Vector2Int GetPosition()
    {
        return gridPosition;
    }

    // Add a connection to another room.
    public void AddNeighbor(Direction direction, Room room)
    {
        neighbors[direction] = room;
    }

    // Retrieve the room in a given direction.
    // Returns null if there is no connection.
    public Room GetNeighbor(Direction direction)
    {
        if (neighbors.TryGetValue(direction, out Room room))
        {
            return room;
        }

        return null;
    }

    // Check whether a connection exists.
    public bool HasNeighbor(Direction direction)
    {
        return neighbors.ContainsKey(direction);
    }

    public virtual void GenerateLayout()
    {
        // Shared reset makes repeated generation safe. Subclasses then add their layout.
        enemySpawnPoints.Clear();
        floorMarkers.Clear();
        LootSpawnHalfExtents = Vector2.zero;
    }

    public virtual string printString()
    {
        return "Yo mama";
    }
}
