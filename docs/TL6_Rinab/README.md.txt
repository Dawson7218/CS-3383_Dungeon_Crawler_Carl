# Player Projectile Prefab — README

## 1. Overview

The Player Projectile prefab represents the projectile fired by the player during combat. It is responsible for moving in the direction the player chooses, detecting collisions, and dealing damage to enemies and bosses.

The projectile is created when the player attacks and is destroyed after hitting a target, colliding with an obstacle, or reaching the end of its lifetime.

## 2. Prefab Components

The Player Projectile prefab contains the following components:

| Component | Purpose |
|---|---|
| Transform | Controls the projectile's position, rotation, and scale. |
| Sprite Renderer | Displays the projectile's visual sprite in the game world. |
| Rigidbody2D | Handles the projectile's physics movement. |
| CircleCollider2D | Detects collisions with enemies, bosses, and obstacles. |
| PlayerProjectile | Controls projectile movement, damage, collision behavior, and lifetime. |

The `PlayerProjectile` script requires a `Rigidbody2D` and a `Collider2D`.

## 3. How It Works

### Projectile Creation

When the player attacks, `PlayerController` creates an instance of the projectile prefab using `Instantiate()`.

The projectile is placed slightly in front of the player based on the shooting direction.

The controller then calls:

`projectile.Initialize(shootDirection, damage, transform);`

This provides the projectile with its shooting direction, damage amount, and the player's Transform.

### Projectile Movement

The `Initialize()` method determines the projectile's movement direction.

The game uses four-directional shooting. If the supplied direction is diagonal, the projectile snaps to either the horizontal or vertical direction, depending on which component has the greater magnitude. If both magnitudes are equal, horizontal movement takes priority.

The projectile moves using its Rigidbody2D velocity.

### Collision and Damage

When the projectile collides with another object, its script checks whether the object belongs to a boss or an enemy.

- If it hits a boss, it calls `BossController.TakeDamage()`.
- If it hits an enemy, it calls `EnemyController.TakeDamage()`.
- If it hits a non-trigger obstacle, the projectile is destroyed.

The projectile also ignores collisions with the player who fired it, preventing the projectile from damaging its owner.

### Lifetime

The projectile has a limited lifetime. Its lifetime timer decreases while it is active.

Once the timer reaches zero, the projectile is destroyed to prevent unused projectiles from remaining in the scene.

## 4. Inspector Settings

The projectile script has the following serialized settings:

| Setting | Default Value | Description |
|---|---:|---|
| Speed | 10 | Determines how quickly the projectile travels. |
| Lifetime | 2 seconds | Determines how long the projectile remains active. |

The projectile's Rigidbody2D is configured by the script:

- Gravity Scale: 0
- Body Type: Dynamic
- Constraints: Freeze Rotation
- Collision Detection: Continuous

The Collider2D is configured as a trigger.

## 5. Integration With Other Game Systems

The projectile works together with the player's combat system.

- `PlayerController` creates and initializes the projectile.
- `PlayerStats` determines the player's attack damage, including critical hits.
- `PlayerProjectile` handles movement and collision detection.
- `EnemyController` and `BossController` receive damage when hit.

This separation allows the player controller to handle attacking while the projectile handles its own movement and collision behavior.

## 6. Important Notes for Developers

- Make sure the prefab has a Sprite Renderer with the correct projectile sprite assigned.
- Make sure the Rigidbody2D and Collider2D are present.
- The projectile must be initialized after it is instantiated.
- The shooting direction should not be zero.
- The projectile's damage is supplied by the player controller.
- The projectile automatically destroys itself after a collision or when its lifetime expires.

## 7. Troubleshooting

| Problem | Possible Cause |
|---|---|
| Projectile is invisible | The Sprite Renderer may not have a sprite assigned, or its sorting layer may be incorrect. |
| Projectile does not move | The `Initialize()` method may not have been called. |
| Projectile does not damage enemies | Check that the enemy has an `EnemyController` and a suitable Collider2D. |
| Projectile damages the player | Check the owner Transform passed into `Initialize()`. |
| Projectile remains in the scene | Check the lifetime and collision behavior. |

## 8. Summary

The Player Projectile prefab is an important part of the game's combat system. It connects player attacks to enemy and boss damage while managing its own movement, collision detection, and lifetime.

Its implementation keeps projectile behavior separate from the main player controller, making the combat system easier to maintain and extend.
