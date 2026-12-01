using UnityEngine;
using UnityEngine.Serialization;

// Base class for all enemies.
// RunCycle controls patrol, chase, and attack behavior.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] protected Transform player;

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 2f;
    [SerializeField] protected float detectionRange = 12f;

    // Keeps the old prefab value named shootingRange.
    [SerializeField, FormerlySerializedAs("shootingRange")]
    protected float attackRange = 2f;
    [SerializeField] protected float attackExitBuffer = 0.3f;

    [Header("Patrol")]
    [SerializeField] protected float patrolRadius = 3f;
    [SerializeField] protected float patrolSpeedMultiplier = 0.5f;
    [SerializeField] protected float patrolPauseTime = 1.5f;

    [Header("Attack")]
    [SerializeField] protected int attackDamage = 10;
    [SerializeField] protected float attackCooldown = 1.5f;

    [Header("Health")]
    [SerializeField] protected int maxHealth = 50;
    [SerializeField] protected float despawnDelay = 1.5f;

    [Header("Sprite")]
    [SerializeField] protected SpriteRenderer spriteRenderer;
    [SerializeField] protected bool spriteFacesRightByDefault = true;

    // Stores the components needed by the enemy.
    protected Rigidbody2D rb;
    protected Animator animator;
    protected Collider2D enemyCollider;
    protected PlayerController playerController;

    private Enemy enemy;

    // Enemy behavior states.
    private IdleState idleState;
    private ChaseState chaseState;
    private AttackState attackState;
    private DeadState deadState;
    private EnemyState currentState;

    // Tracks animations, cooldowns, and patrol positions.
    private string currentAnim;
    private float nextAttackTime;
    private float attackAnimUntil;
    private float patrolWaitUntil;
    private float patrolDeadline;
    private Vector2 spawnPoint;
    private Vector2 patrolTarget;
    private Vector3 startScale;
    private Transform spriteTransform;
    private Vector3 spriteStartScale;
    private bool defeatReported;

    // Event used to notify other systems when an enemy dies.
    public static event System.Action<Enemy> OnEnemyDefeated;

    // Returns current health and death status.
    public int CurrentHP => enemy != null ? enemy.Hp : 0;
    public bool IsDead => enemy != null && enemy.IsDefeated();
    protected bool FacingRight { get; private set; } = true;

    // Default attack: directly damage the player.
    // Subclasses can override this for different attacks.
    protected virtual void PerformAttack()
    {
        Debug.Log("Enemy attacks!");
        DamagePlayer(attackDamage);
    }

    // Default animation names, which subclasses can override.
    protected virtual string IdleAnim => "Enemy_Idle";
    protected virtual string MoveAnim => "Enemy_Run";
    protected virtual string AttackAnim => "Enemy_Attack";
    protected virtual string DeathAnim => "Enemy_Die";
    protected virtual float AttackAnimDuration => 0.6f;

    // Unity calls Awake when the enemy is initialized.
    protected virtual void Awake()
    {
        // Get the required components.
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        enemyCollider = GetComponent<Collider2D>();

        // Find the SpriteRenderer if not assigned.
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Configure physics.
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // Create the enemy behavior states.
        idleState = new IdleState();
        chaseState = new ChaseState();
        attackState = new AttackState();
        deadState = new DeadState();

        // Create the Enemy object and initialize its health.
        enemy = new Enemy(1, maxHealth, idleState);
        currentState = idleState;

        // Save the spawn point for patrol behavior.
        spawnPoint = rb.position;
        patrolTarget = spawnPoint;

        // Save the original scale to prevent animation scaling issues.
        startScale = transform.localScale;

        // Save the sprite's original scale too.
        if (spriteRenderer != null)
        {
            spriteTransform = spriteRenderer.transform;
            spriteStartScale = spriteTransform.localScale;
        }
    }

    // Unity calls Start after initialization.
    protected virtual void Start()
    {
        // Use the target assigned by the spawner or find the player.
        if (player != null)
            SetTarget(player);
        else
            TryFindPlayer();

        // Start with the idle animation.
        PlayAnimation(IdleAnim);
    }

    // FixedUpdate repeatedly runs the enemy AI.
    private void FixedUpdate()
    {
        RunCycle();
    }

    // Reset the scale if an animation changes it.
    private void LateUpdate()
    {
        if (transform.localScale != startScale)
            transform.localScale = startScale;

        if (spriteTransform != null && spriteTransform != transform &&
            spriteTransform.localScale != spriteStartScale)
        {
            spriteTransform.localScale = spriteStartScale;
        }
    }

    // Main AI method: decides whether to patrol, chase, or attack.
    public void RunCycle()
    {
        // Stop processing if the enemy is dead.
        if (IsDead)
            return;

        // Find the player if the target is missing.
        if (player == null)
            TryFindPlayer();

        // Patrol if the player is missing or dead.
        if (player == null ||
            (playerController != null && playerController.IsDead))
        {
            Patrol();
            return;
        }

        // Wait for the attack animation to finish.
        if (Time.time < attackAnimUntil)
        {
            Stop();
            return;
        }

        // Calculate the distance and direction to the player.
        Vector2 toPlayer = (Vector2)player.position - rb.position;
        float distance = toPlayer.magnitude;

        // Face the player.
        FaceTarget(toPlayer.x);

        // Add a buffer to prevent switching states too quickly.
        float threshold =
            currentState == attackState
                ? attackRange + attackExitBuffer
                : attackRange;

        // If the player is within attack range.
        if (distance <= threshold)
        {
            ChangeState(attackState);
            Stop();

            // Attack when in range and the cooldown is ready.
            if (distance <= attackRange && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                attackAnimUntil = Time.time + AttackAnimDuration;

                // Play attack animation and execute the attack.
                PlayAnimation(AttackAnim, true);
                PerformAttack();
            }
            else
            {
                PlayAnimation(IdleAnim);
            }
        }
        // Chase if the player is within detection range.
        else if (distance <= detectionRange)
        {
            ChangeState(chaseState);

            // Move toward the player.
            rb.linearVelocity = toPlayer.normalized * moveSpeed;
            PlayAnimation(MoveAnim);
        }
        // Otherwise, patrol around the spawn point.
        else
        {
            Patrol();
        }
    }

    // Patrol around the original spawn point.
    private void Patrol()
    {
        ChangeState(idleState);

        // Stay still or wait during the patrol pause.
        if (patrolRadius <= 0.01f || Time.time < patrolWaitUntil)
        {
            Stop();
            PlayAnimation(IdleAnim);
            return;
        }

        // Calculate direction toward the patrol target.
        Vector2 toPoint = patrolTarget - rb.position;

        // Pick a new patrol point when reached or timed out.
        if (toPoint.magnitude <= 0.2f || Time.time > patrolDeadline)
        {
            patrolWaitUntil = Time.time + patrolPauseTime;
            patrolTarget = spawnPoint + Random.insideUnitCircle * patrolRadius;
            patrolDeadline = patrolWaitUntil + 4f;

            Stop();
            PlayAnimation(IdleAnim);
            return;
        }

        // Move toward the patrol point.
        rb.linearVelocity =
            toPoint.normalized * moveSpeed * patrolSpeedMultiplier;

        FaceTarget(toPoint.x);
        PlayAnimation(MoveAnim);
    }

    // Stop the enemy's movement.
    protected void Stop()
    {
        rb.linearVelocity = Vector2.zero;
    }

    // Flip the sprite to face the movement direction.
    protected void FaceTarget(float dx)
    {
        if (spriteRenderer == null || Mathf.Abs(dx) < 0.05f)
            return;

        FacingRight = dx > 0f;
        spriteRenderer.flipX = FacingRight != spriteFacesRightByDefault;
    }

    // Apply damage to the player if they are alive.
    protected void DamagePlayer(int amount)
    {
        if (playerController != null && !playerController.IsDead)
            playerController.TakeDamage(amount);
    }

    // Play an animation and check whether it exists.
    protected void PlayAnimation(string clip, bool restart = false)
    {
        if (animator == null || string.IsNullOrEmpty(clip))
            return;

        // Avoid restarting the same animation unnecessarily.
        if (!restart && currentAnim == clip)
            return;

        currentAnim = clip;

        // Check if the requested animation state exists.
        if (!animator.HasState(0, Animator.StringToHash(clip)))
        {
            string available = "";

            // List the available animation clips if missing.
            if (animator.runtimeAnimatorController != null)
            {
                foreach (AnimationClip c in
                    animator.runtimeAnimatorController.animationClips)
                {
                    available += c.name + ", ";
                }
            }

            Debug.LogWarning(
                name + ": Animator has no state named '" + clip +
                "'. Clips in its controller: " + available,
                this
            );
            return;
        }

        // Play the requested animation.
        animator.Play(clip, 0, 0f);
    }

    // Update the enemy's current state.
    private void ChangeState(EnemyState newState)
    {
        // Avoid switching to the same state repeatedly.
        if (currentState == newState)
            return;

        currentState = newState;
        enemy.ChangeState(newState);

        // Log the state change.
        Debug.Log(enemy.Update());
    }

    // Find the player using its tag.
    private void TryFindPlayer()
    {
        GameObject obj = GameObject.FindGameObjectWithTag("Player");

        if (obj != null)
            SetTarget(obj.transform);
    }

    // Assign the player and get their controller.
    public void SetTarget(Transform target)
    {
        player = target;

        playerController = player != null
            ? player.GetComponent<PlayerController>()
            : null;
    }

    // Apply damage to the enemy.
    public void TakeDamage(int damage)
    {
        // Ignore damage if already dead.
        if (IsDead)
            return;

        enemy.TakeDamage(damage);

        // Die if health reaches zero.
        if (IsDead)
            Die();
    }

    // Handle the enemy's death.
    protected virtual void Die()
    {
        ChangeState(deadState);
        Stop();

        // Disable the collider so the corpse cannot be hit.
        if (enemyCollider != null)
            enemyCollider.enabled = false;

        // Play the death animation.
        PlayAnimation(DeathAnim, true);

        // Notify other systems that the enemy was defeated.
        if (!defeatReported)
        {
            defeatReported = true;
            OnEnemyDefeated?.Invoke(enemy);
        }

        // Destroy the enemy after the death animation.
        Destroy(gameObject, despawnDelay);
    }
}