using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BossRoomTrigger : MonoBehaviour
{
    [Header("Boss placed in this room")]
    [SerializeField] private BossController boss;

    private bool encounterStarted;
    private BoxCollider2D entryArea;

    private void Awake()
    {
        entryArea = GetComponent<BoxCollider2D>();
        entryArea.isTrigger = true;

        if (boss == null)
        {
            Debug.LogError(
                "BossRoomTrigger: assign the room's FinalBoss.",
                this);

            entryArea.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (encounterStarted || boss == null)
            return;

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        // Ignore enemies, projectiles, and other objects.
        if (player == null || player.IsDead)
            return;

        if (boss.GetCurrentPhase().IsDefeated)
            return;

        // Set the target before revealing and starting the boss.
        boss.SetTarget(player.transform);
        boss.gameObject.SetActive(true);
        boss.StartEncounter();

        // Your controller reports "None" if activation failed.
        if (boss.GetCurrentPhase().PhaseName == "None")
        {
            Debug.LogError(
                "BossRoomTrigger: encounter did not start. " +
                "Check the BossController setup errors.",
                this);

            boss.gameObject.SetActive(false);
            return;
        }

        encounterStarted = true;

        // The encounter starts only once.
        entryArea.enabled = false;

        Debug.Log(
            "Player entered the boss room. Encounter started.",
            this);
    }
}