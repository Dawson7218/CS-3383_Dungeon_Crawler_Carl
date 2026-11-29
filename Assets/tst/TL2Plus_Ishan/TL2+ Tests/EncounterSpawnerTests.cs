using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class EncounterSpawnerTests
{
    [Test]
    public void SpawnEncounter_SpawnsThreeEnemies()
    {
        // Create a room
        GameObject roomObject = new GameObject("TestRoom");

        // Create a spawner
        GameObject spawnerObject = new GameObject("TestSpawner");
        EncounterSpawner spawner =
            spawnerObject.AddComponent<EncounterSpawner>();

        // Create an enemy prefab for testing
        GameObject enemyPrefab = new GameObject("TestEnemyPrefab");
        enemyPrefab.AddComponent<EnemyController>();

        // Configure the spawner's private fields
        SetPrivateField(spawner, "spawnOnStart", false);
        SetPrivateField(spawner, "enemyPrefabs",
            new GameObject[] { enemyPrefab });
        SetPrivateField(spawner, "numberOfEnemies", 3);

        // Spawn three enemies
        spawner.SpawnEncounter(roomObject.transform, 1);

        // Verify the result
        Assert.AreEqual(3, spawner.ActiveEnemyCount);

        // Clean up
        Object.DestroyImmediate(roomObject);
        Object.DestroyImmediate(spawnerObject);
        Object.DestroyImmediate(enemyPrefab);
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.IsNotNull(field, "Field not found: " + fieldName);

        field.SetValue(target, value);
    }
}