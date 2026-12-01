using System.Collections.Generic;
using UnityEngine;

// Spawns enemies for a room.
public class EncounterSpawner : MonoBehaviour
{
    [System.Serializable]
    public class TierConfig
    {
        public int tier = 1;
        public GameObject[] enemyPrefabs;
        public int enemyCount = 3;
    }

    [Header("Difficulty Tiers")]
    [SerializeField] private TierConfig[] tiers;

    [Header("Old settings (fallback if no tiers exist)")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private int numberOfEnemies = 3;

    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnSpacing = 3f;
    [SerializeField] private bool spawnInOrder = true;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private int defaultTier = 1;

    // Tracks the enemies spawned by this room.
    private readonly List<EnemyController> activeEnemies =
        new List<EnemyController>();

    // Returns how many spawned enemies are still alive.
    public int ActiveEnemyCount
    {
        get
        {
            activeEnemies.RemoveAll(e => e == null || e.IsDead);
            return activeEnemies.Count;
        }
    }

    private void Start()
    {
        // Find the player if not assigned in Inspector.
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");

            if (playerObj != null)
                player = playerObj.transform;
        }

        // Automatically spawn the encounter when the room starts.
        if (spawnOnStart)
            SpawnEncounter(transform, defaultTier);
    }

    // Keeps compatibility with calls to the old spawning method.
    public void SpawnEncounter()
    {
        SpawnEncounter(transform, defaultTier);
    }

    // Spawns enemies for the selected room and difficulty tier.
    public void SpawnEncounter(Transform room, int difficultyTier)
    {
        // Make sure the room is valid.
        if (room == null)
        {
            Debug.LogWarning("SpawnEncounter: room is null, nothing spawned.", this);
            return;
        }

        // Get the enemy prefabs and count for this tier.
        if (!TryGetConfig(difficultyTier, out GameObject[] prefabs, out int count))
        {
            Debug.LogWarning(
                "No enemies set up for tier " + difficultyTier, this);
            return;
        }

        // Center the enemies around the room position.
        float startOffsetX = -((count - 1) * spawnSpacing) / 2f;
        int spawned = 0;

        // Loop through and spawn each enemy.
        for (int i = 0; i < count; i++)
        {
            // Choose enemies in order or randomly.
            GameObject prefab = spawnInOrder
                ? prefabs[i % prefabs.Length]
                : prefabs[Random.Range(0, prefabs.Length)];

            // Skip empty prefab slots.
            if (prefab == null)
                continue;

            // Calculate where this enemy will spawn.
            Vector3 position = room.position
                + new Vector3(startOffsetX + (i * spawnSpacing), 0f, 0f);

            // Create the enemy GameObject.
            GameObject instance =
                Instantiate(prefab, position, Quaternion.identity);

            // Get the enemy's AI controller.
            EnemyController enemy = instance.GetComponent<EnemyController>();

            // Remove the object if it has no EnemyController.
            if (enemy == null)
            {
                Debug.LogWarning(
                    prefab.name + " has no EnemyController, removing it.", this);
                Destroy(instance);
                continue;
            }

            // Give the enemy its player target.
            enemy.SetTarget(player);

            // Track the spawned enemy.
            activeEnemies.Add(enemy);
            spawned++;
        }

        // Display the number of enemies spawned.
        Debug.Log("Encounter spawned: " + spawned + " enemies (tier "
            + difficultyTier + ")");
    }

    // Retrieves the prefab list and enemy count for the selected tier.
    private bool TryGetConfig(int tier, out GameObject[] prefabs, out int count)
    {
        // Check the configured difficulty tiers.
        if (tiers != null && tiers.Length > 0)
        {
            foreach (TierConfig config in tiers)
            {
                // Return the matching tier configuration.
                if (config != null && config.tier == tier &&
                    config.enemyPrefabs != null &&
                    config.enemyPrefabs.Length > 0)
                {
                    prefabs = config.enemyPrefabs;
                    count = config.enemyCount;
                    return true;
                }
            }

            // No matching tier was found.
            prefabs = null;
            count = 0;
            return false;
        }

        // Use the old settings if no tiers are configured.
        prefabs = enemyPrefabs;
        count = numberOfEnemies;
        return enemyPrefabs != null && enemyPrefabs.Length > 0;
    }
}