using UnityEngine;

public class TreasureRoom : Room
{
    public override void GenerateLayout()
    {
        base.GenerateLayout();
        // The 20 x 12 room keeps a two-unit margin for walls and corner displays.
        LootSpawnHalfExtents = new Vector2(8f, 4f);
    }
}
