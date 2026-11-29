using UnityEngine;

public class CorridorRoom : Room
{
    public Direction? BossEntranceDirection { get; private set; }

    public override void GenerateLayout()
    {
        base.GenerateLayout();
        BossEntranceDirection = null;
        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
            if (GetNeighbor(direction) is BossRoom)
                BossEntranceDirection = direction;
        // Guide lights lead only toward doors that actually connect to another room.
        if (HasNeighbor(Direction.North)) AddGuide(Vector2.up, 1.5f);
        if (HasNeighbor(Direction.South)) AddGuide(Vector2.down, 1.5f);
        if (HasNeighbor(Direction.East)) AddGuide(Vector2.right, 2.5f);
        if (HasNeighbor(Direction.West)) AddGuide(Vector2.left, 2.5f);
    }

    private void AddGuide(Vector2 direction, float spacing)
    {
        for (int i = 1; i <= 3; i++)
            AddFloorMarker(direction * spacing * i);
    }
}
