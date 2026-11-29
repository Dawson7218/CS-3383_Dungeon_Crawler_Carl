using UnityEngine;

public class BossRoom : Room
{
    public override Vector2Int GridSize => new Vector2Int(2, 2);
    public override void GenerateLayout()
    {
        base.GenerateLayout();
        // Warning markers outline the arena without blocking its center or entrances.
        foreach (float x in new[] { -8f, 8f })
        foreach (float y in new[] { -5f, 5f })
            AddFloorMarker(new Vector2(x, y));
    }
}
