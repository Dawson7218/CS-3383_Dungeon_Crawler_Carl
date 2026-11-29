using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 27 tests for Feature 3 (Enemy AI & Encounter Spawning).
// No test class here overrides PerformAttack(), so this file still compiles
// when "virtual" and "override" are removed during the binding demo.
public class EnemyFeatureTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    private int baseAttackLogs;

    [SetUp]
    public void SetUp()
    {
        baseAttackLogs = 0;
        Application.logMessageReceived += CountBaseAttack;
    }

    [TearDown]
    public void TearDown()
    {
        Application.logMessageReceived -= CountBaseAttack;

        // Spawned copies and projectiles are not in the "created" list.
        foreach (EnemyController e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            Object.DestroyImmediate(e.gameObject);

        foreach (DroneProjectile p in Object.FindObjectsByType<DroneProjectile>(FindObjectsSortMode.None))
            Object.DestroyImmediate(p.gameObject);

        foreach (GameObject go in created)
            if (go != null)
                Object.DestroyImmediate(go);

        created.Clear();
    }

    // ---------- helpers ----------

    // Only the base EnemyController.PerformAttack() writes this message.
    private void CountBaseAttack(string message, string stackTrace, LogType type)
    {
        if (message == "Enemy attacks!")
            baseAttackLogs++;
    }

    private GameObject NewObject(string name, Vector3 position)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        created.Add(go);
        return go;
    }

    private T NewEnemy<T>() where T : EnemyController
    {
        GameObject go = NewObject(typeof(T).Name, Vector3.zero);
        go.AddComponent<BoxCollider2D>();
        return go.AddComponent<T>();
    }

    private Transform NewTarget(float x)
    {
        return NewObject("Target", new Vector3(x, 0f, 0f)).transform;
    }

    private static void SetField(object target, string field, object value)
    {
        FieldInfo info = target.GetType().GetField(
            field, BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(info, "Field not found: " + field);
        info.SetValue(target, value);
    }

    private EncounterSpawner NewSpawner(GameObject prefab, int count)
    {
        EncounterSpawner spawner =
            NewObject("Spawner", Vector3.zero).AddComponent<EncounterSpawner>();

        SetField(spawner, "spawnOnStart", false);
        SetField(spawner, "enemyPrefabs", new[] { prefab });
        SetField(spawner, "numberOfEnemies", count);
        return spawner;
    }

    // ---------- Enemy data and states ----------

    [Test]
    public void Enemy_New_HasFullHp()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        Assert.AreEqual(100, enemy.Hp);
    }

    [Test]
    public void Enemy_Damage_ReducesHp()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.TakeDamage(30);

        Assert.AreEqual(70, enemy.Hp);
    }

    [Test]
    public void Enemy_ZeroDamage_IsIgnored()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.TakeDamage(0);

        Assert.AreEqual(100, enemy.Hp);
    }

    [Test]
    public void Enemy_NegativeDamage_DoesNotHeal()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());
        enemy.TakeDamage(40);

        enemy.TakeDamage(-25);

        Assert.AreEqual(60, enemy.Hp);
    }

    [Test]
    public void Enemy_Overkill_StopsAtZero()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.TakeDamage(500);

        Assert.AreEqual(0, enemy.Hp);
    }

    [Test]
    public void Enemy_LethalDamage_SwitchesToDeadState()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.TakeDamage(100);

        Assert.AreEqual("Dead: no more actions", enemy.Update());
    }

    [Test]
    public void Enemy_OneHpLeft_IsNotDefeated()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.TakeDamage(99);

        Assert.IsFalse(enemy.IsDefeated());
    }

    [Test]
    public void Enemy_ChangeState_ChangesWhatUpdateReturns()
    {
        Enemy enemy = new Enemy(1, 100, new IdleState());

        enemy.ChangeState(new ChaseState());

        Assert.AreEqual("Chase: running at the player", enemy.Update());
    }

    // ---------- Health and death ----------

    [Test]
    public void Controller_New_HasFullHealth()
    {
        EnemyController enemy = NewEnemy<EnemyController>();

        Assert.AreEqual(50, enemy.CurrentHP);
    }

    [Test]
    public void Controller_Damage_ReducesHealth()
    {
        EnemyController enemy = NewEnemy<EnemyController>();

        enemy.TakeDamage(20);

        Assert.AreEqual(30, enemy.CurrentHP);
    }

    [Test]
    public void Controller_LethalDamage_IsDead()
    {
        EnemyController enemy = NewEnemy<EnemyController>();

        enemy.TakeDamage(50);

        Assert.IsTrue(enemy.IsDead);
    }

    [Test]
    public void Controller_Death_IsReportedOnlyOnce()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        int reports = 0;
        System.Action<Enemy> listener = e => reports++;
        EnemyController.OnEnemyDefeated += listener;

        try
        {
            enemy.TakeDamage(50);
            enemy.TakeDamage(50);

            Assert.AreEqual(1, reports);
        }
        finally
        {
            EnemyController.OnEnemyDefeated -= listener;
        }
    }

    [Test]
    public void Controller_Death_DisablesCollider()
    {
        EnemyController enemy = NewEnemy<EnemyController>();

        enemy.TakeDamage(50);

        Assert.IsFalse(enemy.GetComponent<Collider2D>().enabled);
    }

    [Test]
    public void Controller_Death_StopsMoving()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.right;

        enemy.TakeDamage(50);

        Assert.AreEqual(Vector2.zero, body.linearVelocity);
    }

    // ---------- Chase and range ----------

    [Test]
    public void Behaviour_TargetOnRight_ChasesRight()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        enemy.SetTarget(NewTarget(5f));

        enemy.RunCycle();

        Assert.Greater(enemy.GetComponent<Rigidbody2D>().linearVelocity.x, 0f);
    }

    [Test]
    public void Behaviour_TargetOnLeft_ChasesLeft()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        enemy.SetTarget(NewTarget(-5f));

        enemy.RunCycle();

        Assert.Less(enemy.GetComponent<Rigidbody2D>().linearVelocity.x, 0f);
    }

    [Test]
    public void Behaviour_TargetInAttackRange_StopsMoving()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.right;
        enemy.SetTarget(NewTarget(1f));

        enemy.RunCycle();

        Assert.AreEqual(Vector2.zero, body.linearVelocity);
    }

    [Test]
    public void Behaviour_TargetOutOfRange_DoesNotChase()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        enemy.SetTarget(NewTarget(100f));

        enemy.RunCycle();

        Assert.AreEqual(Vector2.zero, enemy.GetComponent<Rigidbody2D>().linearVelocity);
    }

    [Test]
    public void Behaviour_DeadEnemy_DoesNotChase()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        enemy.SetTarget(NewTarget(5f));
        enemy.TakeDamage(50);

        enemy.RunCycle();

        Assert.AreEqual(Vector2.zero, enemy.GetComponent<Rigidbody2D>().linearVelocity);
    }

    // ---------- Attacks and dynamic binding ----------

    [Test]
    public void Attack_RespectsCooldown()
    {
        EnemyController enemy = NewEnemy<EnemyController>();
        enemy.SetTarget(NewTarget(1f));

        enemy.RunCycle();
        enemy.RunCycle();

        Assert.AreEqual(1, baseAttackLogs);
    }

    // Fails if "virtual"/"override" is removed from PerformAttack().
    [Test]
    public void Binding_Grunt_UsesItsOwnAttack()
    {
        EnemyController enemy = NewEnemy<GruntEnemyController>();
        enemy.SetTarget(NewTarget(1f));

        enemy.RunCycle();

        Assert.AreEqual(0, baseAttackLogs);
    }

    // Fails if "virtual"/"override" is removed from PerformAttack().
    [Test]
    public void Binding_Drone_FiresProjectile()
    {
        GameObject laser = NewObject("LaserPrefab", new Vector3(0f, 50f, 0f));
        laser.AddComponent<BoxCollider2D>().isTrigger = true;
        laser.AddComponent<DroneProjectile>();

        RangedEnemyController drone = NewEnemy<RangedEnemyController>();
        SetField(drone, "projectilePrefab", laser);
        drone.SetTarget(NewTarget(1f));

        EnemyController enemy = drone;
        enemy.RunCycle();

        // The template plus the one that was fired.
        Assert.AreEqual(2, Object.FindObjectsByType<DroneProjectile>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void Projectile_Initialize_SetsVelocity()
    {
        GameObject laser = NewObject("Laser", Vector3.zero);
        laser.AddComponent<BoxCollider2D>().isTrigger = true;
        DroneProjectile projectile = laser.AddComponent<DroneProjectile>();

        projectile.Initialize(new Vector2(0f, 5f));

        Assert.AreEqual(new Vector2(0f, 8f), laser.GetComponent<Rigidbody2D>().linearVelocity);
    }

    // ---------- Spawner ----------

    [Test]
    public void Spawner_Tier_UsesItsEnemyCount()
    {
        GameObject prefab = NewEnemy<EnemyController>().gameObject;
        EncounterSpawner spawner = NewSpawner(prefab, 3);
        EncounterSpawner.TierConfig tier = new EncounterSpawner.TierConfig
        {
            tier = 2,
            enemyPrefabs = new[] { prefab },
            enemyCount = 2
        };
        SetField(spawner, "tiers", new[] { tier });

        spawner.SpawnEncounter(spawner.transform, 2);

        Assert.AreEqual(2, spawner.ActiveEnemyCount);
    }

    [Test]
    public void Spawner_UnknownTier_SpawnsNothing()
    {
        GameObject prefab = NewEnemy<EnemyController>().gameObject;
        EncounterSpawner spawner = NewSpawner(prefab, 3);
        EncounterSpawner.TierConfig tier = new EncounterSpawner.TierConfig
        {
            tier = 1,
            enemyPrefabs = new[] { prefab }
        };
        SetField(spawner, "tiers", new[] { tier });

        spawner.SpawnEncounter(spawner.transform, 9);

        Assert.AreEqual(0, spawner.ActiveEnemyCount);
    }

    [Test]
    public void Spawner_PrefabWithoutController_IsNotCounted()
    {
        GameObject notAnEnemy = NewObject("Crate", Vector3.zero);
        EncounterSpawner spawner = NewSpawner(notAnEnemy, 1);

        spawner.SpawnEncounter();

        Assert.AreEqual(0, spawner.ActiveEnemyCount);
    }

    [Test]
    public void Spawner_ActiveCount_DropsWhenEnemyDies()
    {
        EnemyController template = NewEnemy<EnemyController>();
        EncounterSpawner spawner = NewSpawner(template.gameObject, 2);
        spawner.SpawnEncounter();
        Assert.AreEqual(2, spawner.ActiveEnemyCount);

        foreach (EnemyController enemy in
                 Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (enemy != template)
            {
                enemy.TakeDamage(50);
                break;
            }
        }

        Assert.AreEqual(1, spawner.ActiveEnemyCount);
    }
}