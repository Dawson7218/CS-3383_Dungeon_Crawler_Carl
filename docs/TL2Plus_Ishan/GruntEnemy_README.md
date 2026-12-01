

https://github.com/user-attachments/assets/e2be5333-ed41-44d2-833f-4300d2eb2d84











# Grunt Enemy Prefab

A melee enemy for Feature 3 (Enemy AI & Encounter Spawning). It patrols, chases the player, attacks up close, takes damage and dies.

- **Script:** `GruntEnemyController`, which inherits from `EnemyController`
- **Owner:** Ishan (TL 2+, CV Soft)

## How do I add it to the game?

*For: a level designer or a teammate building a room.*

**Option A: spawn it in an encounter**

1. Select the object with `EncounterSpawner`.
2. Under **Difficulty Tiers**, add or pick a tier.
3. Add the Grunt prefab to **Enemy Prefabs** and set **Enemy Count**.
4. Make sure **Default Tier** matches the tier you want to spawn at start.

**Option B: place it by hand**

Drag the prefab into the scene. It finds the player by tag.

In both cases the player object needs the tag `Player` and a `PlayerController` component.

## What does the prefab need?

*For: anyone rebuilding or editing the prefab.*

| Component | Why it is needed |
| --- | --- |
| `GruntEnemyController` | The enemy's behavior |
| `Rigidbody2D` | Movement. Added automatically; the script sets gravity to 0 and freezes rotation |
| `Collider2D` | Lets the enemy be hit. Disabled when it dies |
| `Animator` | Plays the four animation states |
| `SpriteRenderer` | Draws the enemy. Can be on a child object |

## How does it behave?

*For: a designer or tester who wants to know what to expect.*

| Situation | Behavior |
| --- | --- |
| Player is beyond **Detection Range**, dead or missing | Wanders near its spawn point |
| Player is within **Detection Range** | Chases the player |
| Player is within **Attack Range** | Stops and attacks when the cooldown allows |
| Health reaches 0 | Dies, stops colliding and is removed after **Despawn Delay** |

Damage is applied as soon as the attack starts. There is no separate weapon hitbox.

## Which values can I change?

*For: a designer balancing difficulty.*

These are the **script defaults**. Values saved on the prefab in the Inspector take priority.

| Inspector field | Default | Effect |
| --- | --- | --- |
| Max Health | 50 | Damage needed to kill it |
| Move Speed | 2 | Chase speed |
| Detection Range | 12 | Distance at which it starts chasing |
| Attack Range | 2 | Distance at which it can attack |
| Attack Exit Buffer | 0.3 | Extra distance before it leaves the attack state, to stop flickering |
| Attack Damage | 10 | Damage per attack |
| Attack Cooldown | 1.5 s | Minimum time between attacks |
| Patrol Radius | 3 | How far it wanders. 0 makes it stand still |
| Patrol Speed Multiplier | 0.5 | Patrol speed as a share of Move Speed |
| Patrol Pause Time | 1.5 s | Wait between patrol points |
| Despawn Delay | 1.5 s | Time the body stays after death |
| Sprite Faces Right By Default | On | Turn off if the sprite faces the wrong way |

## What must the animations be called?

*For: an artist or animator replacing the art.*

The Animator needs these states on its first layer. Names are case sensitive.

| Action | State name |
| --- | --- |
| Idle | `gruntIdle` |
| Move | `GruntRun` |
| Attack | `gruntAttack` |
| Death | `GruntDie` |

The script plays each state directly, so it does not rely on Animator transitions. The enemy stands still for 0.6 s while attacking. The script also restores the enemy's original scale every frame, so scale changes in a clip have no effect on the enemy or its sprite object.

## How does my code talk to it?

*For: a programmer working on combat, score or rooms.*

| Member | Use |
| --- | --- |
| `TakeDamage(int damage)` | Hurt the enemy |
| `CurrentHP` | Read remaining health |
| `IsDead` | Check whether it has died |
| `SetTarget(Transform target)` | Choose what it chases |
| `EnemyController.OnEnemyDefeated` | Static event raised once when an enemy dies |

```csharp
void OnEnable()  { EnemyController.OnEnemyDefeated += HandleDefeat; }
void OnDisable() { EnemyController.OnEnemyDefeated -= HandleDefeat; }

void HandleDefeat(Enemy enemy) { Debug.Log("An enemy was defeated"); }
```

The event fires for every enemy type, not only Grunts. It does not identify which enemy died.

## How is the Grunt different from the base enemy?

*For: a programmer adding another enemy type.*

`EnemyController.RunCycle()` controls the patrol, chase and attack order (Template Method). The Grunt overrides only:

- `PerformAttack()`: damages the player. The base version also logs "Enemy attacks!".
- The four animation state names.

To add a new enemy, inherit from `EnemyController` and override the parts that differ.

## Why is it not working?

*For: anyone debugging.*

| Problem | What to check |
| --- | --- |
| It only wanders | Player is tagged `Player`, alive and within Detection Range |
| It attacks but the player loses no health | The tagged player object has `PlayerController` |
| Warning "Animator has no state named ..." | State names match the table above |
| Warning "... has no EnemyController, removing it" | The prefab has `GruntEnemyController` |
| Warning "No enemies set up for tier ..." | The spawner has that tier with at least one prefab |
| It faces backwards | Toggle Sprite Faces Right By Default |

## How is it tested?

*For: a teammate changing enemy code.*

In **Test Runner > PlayMode**, run `TL2+Tests`. `Binding_Grunt_UsesItsOwnAttack` checks that the Grunt uses its own attack. Other tests cover the shared health, chase, death and spawning behavior.

## Where does the art come from?

*For: anyone reusing or publishing the game.*

[Xeno Grunt by pixramen](https://pixramen.itch.io/2d-action-platformer-sci-fi-enemy-xeno-grunt) (itch.io). The creator's page allows use and editing in commercial projects without credit, and asks people not to resell the asset pack.

## Where was AI used?

*For: the instructor, or a teammate checking how this work was made.*

| Item | What was asked | What the AI gave back |
| --- | --- | --- |
| Report-death logic in `EnemyController.Die()`, inherited by the Grunt | A function to report an enemy's death | Logic that raises `OnEnemyDefeated` only once |
| `EnemyFeatureTests.cs` | More tests to bring 3 tests up to 30 | 27 NUnit tests, written by Claude |
| This README | A README for the Grunt prefab | The document text, written by Claude from the C# scripts |
