using System.Collections.Generic;
using UnityEngine;

public class CombatRoomEncounter : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Enemy types to rotate through in a shuffled order. Empty uses the legacy Enemy Prefab field.")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField, Range(1, 9)] private int enemyCount = 3;
    [Tooltip("Multiplier for the enemy prefab's original scale. Use (1, 1, 1) to preserve its intended size.")]
    [SerializeField] private Vector3 enemyScale = Vector3.one;
    [SerializeField, Min(0f)] private float minimumPlayerDistance = 3f;
    [SerializeField, Min(0f)] private float spawnClearance = 0.5f;

    private readonly List<EnemyController> spawnedEnemies = new List<EnemyController>();
    private IReadOnlyList<Vector2> spawnOffsets;
    private Transform encounterPlayer;
    private Transform pendingPlayer;
    private RoomView roomView;

    public void ConfigureLayout(Room room)
    {
        spawnOffsets = room.EnemySpawnPoints;
    }

    public bool HasSpawned { get; private set; }
    public bool IsCleared { get; private set; }
    public event System.Action<CombatRoomEncounter> OnRoomCleared;

    public int RemainingEnemies
    {
        get
        {
            int remaining = 0;
            foreach (EnemyController enemy in spawnedEnemies)
            {
                if (enemy != null && !enemy.IsDead)
                    remaining++;
            }
            return remaining;
        }
    }

    private void Update()
    {
        if (!HasSpawned && pendingPlayer != null)
            TrySpawn(pendingPlayer);
        UpdateDoorLock();
        // Poll our own controllers: the global defeat event does not identify a room.
        // Defeated enemies can remain visible during their death animation.
        if (!HasSpawned || IsCleared || spawnedEnemies.Count == 0 || RemainingEnemies > 0)
            return;

        IsCleared = true;
        if (roomView != null)
            roomView.SetCombatLocked(false);
        Debug.Log("Combat room cleared: " + name, this);
        OnRoomCleared?.Invoke(this);
    }

    private void UpdateDoorLock()
    {
        if (roomView == null || !HasSpawned || IsCleared)
            return;
        if (RemainingEnemies == 0 || encounterPlayer == null)
        {
            roomView.SetCombatLocked(false);
            return;
        }
        if (roomView.IsCombatLocked)
            return;
        Physics2D.SyncTransforms();
        if (roomView.CanCloseDoorsAround(encounterPlayer))
            roomView.SetCombatLocked(true);
    }

    private void OnDisable()
    {
        pendingPlayer = null;
        if (roomView != null)
            roomView.SetCombatLocked(false);
    }

    public void TrySpawn(Transform player)
    {
        if (HasSpawned || player == null)
            return;

        pendingPlayer = null;

        var availablePrefabs = new List<GameObject>();
        if (enemyPrefabs != null && enemyPrefabs.Length > 0)
        {
            foreach (GameObject prefab in enemyPrefabs)
                if (prefab != null && prefab.GetComponent<EnemyController>() != null)
                    availablePrefabs.Add(prefab);
        }
        else if (enemyPrefab != null && enemyPrefab.GetComponent<EnemyController>() != null)
            availablePrefabs.Add(enemyPrefab);

        if (availablePrefabs.Count == 0)
        {
            Debug.LogWarning("Combat room needs a prefab with an EnemyController.", this);
            return;
        }

        roomView = GetComponent<RoomView>();
        if (roomView != null)
        {
            // Crossing the room boundary queues entry. Commit the encounter only
            // when the same safe-entry check can close the doors in this call.
            Physics2D.SyncTransforms();
            if (!roomView.CanCloseDoorsAround(player))
            {
                pendingPlayer = player;
                return;
            }
        }

        // Use each configured type before repeating, so mixed encounters do not
        // randomly become all melee. Blocked positions do not consume a type.
        for (int i = availablePrefabs.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            GameObject temporary = availablePrefabs[i];
            availablePrefabs[i] = availablePrefabs[other];
            availablePrefabs[other] = temporary;
        }

        // Stay on the clear central arena, away from walls and decorative pillars.
        if (spawnOffsets == null)
        {
            // Support encounters placed manually, outside DungeonRoomVisualizer.
            Room layout = new CombatRoom();
            layout.GenerateLayout();
            ConfigureLayout(layout);
        }
        var positions = new List<Vector3>();
        foreach (Vector2 offset in spawnOffsets)
            positions.Add(transform.position + new Vector3(offset.x, offset.y, 0f));

        // Shuffle once so every room need not use the same starting arrangement.
        for (int i = positions.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            Vector3 temporary = positions[i];
            positions[i] = positions[other];
            positions[other] = temporary;
        }

        encounterPlayer = player;
        HasSpawned = true;
        int spawned = 0;
        int requested = Mathf.Clamp(enemyCount, 1, positions.Count);
        foreach (Vector3 position in positions)
        {
            if (Vector2.Distance(position, player.position) < minimumPlayerDistance ||
                Physics2D.OverlapCircle(position, spawnClearance) != null)
                continue;

            GameObject prefab = availablePrefabs[spawned % availablePrefabs.Count];
            GameObject enemy = Instantiate(prefab, position, Quaternion.identity, transform);
            enemy.name = "RoomEnemy_" + (spawned + 1);
            enemy.transform.localScale = Vector3.Scale(enemy.transform.localScale, enemyScale);
            // New enemy prefabs may still use the default order (0), behind the
            // room's deck and decorations. Match the existing skeleton/drone.
            foreach (SpriteRenderer renderer in enemy.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.sortingOrder = Mathf.Max(renderer.sortingOrder, 10);
            ConfigureEnemyFootprint(enemy);
            PreventPlayerShoving(enemy, player);
            EnemyController controller = enemy.GetComponent<EnemyController>();
            controller.SetTarget(player);
            spawnedEnemies.Add(controller);

            if (++spawned == requested)
                break;
        }

        UpdateDoorLock();
        Debug.Log("Combat encounter in " + name + ": spawned " + spawned + " enemies.", this);
        if (spawned < requested)
            Debug.LogWarning("Not enough clear positions for all requested enemies in " + name + ".", this);
    }

    private static void PreventPlayerShoving(GameObject enemy, Transform player)
    {
        // Melee damage uses EnemyController's distance check, not physical contact.
        // Ignore only solid enemy/player pairs; retain walls and projectile triggers.
        foreach (Collider2D enemyCollider in enemy.GetComponentsInChildren<Collider2D>())
        {
            if (enemyCollider.isTrigger)
                continue;

            foreach (Collider2D playerCollider in player.GetComponentsInChildren<Collider2D>())
            {
                if (!playerCollider.isTrigger)
                    Physics2D.IgnoreCollision(enemyCollider, playerCollider);
            }
        }
    }

    private static void ConfigureEnemyFootprint(GameObject enemy)
    {
        BoxCollider2D bodyCollider = enemy.GetComponent<BoxCollider2D>();
        SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
        if (bodyCollider == null || renderer == null || renderer.sprite == null)
            return;

        // Only repair untouched default solid boxes. Preserve authored sizes and
        // offsets, and never reinterpret a trigger as a physical footprint.
        if (bodyCollider.isTrigger ||
            !Mathf.Approximately(bodyCollider.size.x, 1f) ||
            !Mathf.Approximately(bodyCollider.size.y, 1f) ||
            bodyCollider.offset != Vector2.zero)
            return;

        // Some older prefabs use a unit box even though their sprite is narrower.
        // Use a stable foot-level footprint for top-down collision, in unscaled units.
        Bounds spriteBounds = renderer.sprite.bounds;
        bodyCollider.size = new Vector2(spriteBounds.size.x * 0.8f, spriteBounds.size.y * 0.35f);
        bodyCollider.offset = (Vector2)spriteBounds.center +
            Vector2.down * spriteBounds.size.y * 0.3f;
    }
}
