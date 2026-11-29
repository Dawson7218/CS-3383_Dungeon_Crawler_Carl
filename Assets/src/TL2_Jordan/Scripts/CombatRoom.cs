using UnityEngine;

public class CombatRoom : Room
{
    public override void GenerateLayout()
    {
        base.GenerateLayout();
        // Keep enemies on the central arena, clear of the pillars and doorways.
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
            AddEnemySpawnPoint(new Vector2(x * 3f, y * 2f));
    }
    public override string printString()
    {
        return "My mama";
    }
}
