using UnityEngine;

// Adapts the team's configured boss to a procedurally positioned arena.
public class BossRoomEncounter : MonoBehaviour
{
    private BossController template;
    private BossController boss;
    private RoomView view;
    private Transform player;
    private bool attempted;

    public bool HasStarted { get; private set; }
    public bool IsCleared { get; private set; }

    public void Configure(BossController bossTemplate)
    {
        template = bossTemplate;
        view = GetComponent<RoomView>();
    }

    public void TryStart(Transform enteringPlayer)
    {
        if (HasStarted || attempted || enteringPlayer == null)
            return;
        player = enteringPlayer;
        TryStartWhenInside();
    }

    private void Update()
    {
        TryStartWhenInside();
        // An unexpectedly removed/disabled boss must not leave the player trapped.
        if (HasStarted && !IsCleared && (boss == null || !boss.gameObject.activeInHierarchy))
            view.SetCombatLocked(false);
    }

    private void TryStartWhenInside()
    {
        if (attempted || HasStarted || player == null || view == null)
            return;
        Physics2D.SyncTransforms();
        if (!view.CanCloseDoorsAround(player))
            return;
        PlayerController controller = player.GetComponent<PlayerController>();
        if (controller != null && controller.IsDead)
            return;
        attempted = true;
        if (template == null)
        {
            Debug.LogWarning("Boss room needs a configured BossController template; doors remain open.", this);
            return;
        }

        // Clone the configured scene boss, preserving its projectile/minion references.
        // Its original instance remains hidden as a template for dungeon rebuilds.
        boss = Instantiate(template, transform.position, Quaternion.identity, transform);
        boss.name = "RoomBoss";
        boss.SetTarget(player);
        boss.OnBossDefeated += HandleDefeated;
        boss.gameObject.SetActive(true);
        boss.StartEncounter();
        if (boss.GetCurrentPhase().PhaseName == "None")
        {
            boss.OnBossDefeated -= HandleDefeated;
            boss.gameObject.SetActive(false);
            Destroy(boss.gameObject);
            boss = null;
            Debug.LogWarning("Boss encounter could not start; doors remain open.", this);
            return;
        }
        HasStarted = true;
        view.SetCombatLocked(true);
    }

    private void HandleDefeated()
    {
        IsCleared = true;
        if (view != null)
            view.SetCombatLocked(false);
    }

    private void OnDisable()
    {
        if (view != null)
            view.SetCombatLocked(false);
        if (boss != null)
            boss.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.OnBossDefeated -= HandleDefeated;
    }
}
