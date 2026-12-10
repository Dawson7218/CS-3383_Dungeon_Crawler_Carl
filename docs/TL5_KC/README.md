## Play Dungeon Crawler Carl

A team-built Unity dungeon crawler featuring exploration,
combat, and a three-phase final boss encounter.

🎮 [Dungeon Crawler Carl] (https://play.unity.com/api/v1/games/game/dc0d04e0-596f-419a-89c9-d5a3d4a3baa5/build/latest/frame) 

### My Contribution — TL5: Final Boss Encounter

I developed the final boss encounter, including:

- Boss activation when the player enters the red room.
- Three phases: ranged barrage, minion summoning, and enrage.
- Boss projectiles, phase-specific visuals, and attack audio.
- Boss health, defeat handling, and encounter cleanup.

# TL5 — Final Boss Encounter

**Owner:** KC — TL5  
**Feature:** Boss Encounter System  
**Prefab:** `Assets/prefabs/TL5_KC/FinalBoss.prefab`

## Purpose

The FinalBoss prefab provides the game's final combat encounter.
The encounter begins when the player enters the boss room and
progresses through three attack phases.

This README explains how teammates can place, configure, test,
and troubleshoot the boss.

## Related Assets

- Boss prefab: `Assets/prefabs/TL5_KC/FinalBoss.prefab`
- Minion prefab: `Assets/prefabs/TL5_KC/BossMinion.prefab`
- Projectile prefab: `Assets/prefabs/TL5_KC/BossFireball.prefab`
- Scripts: `Assets/src/TL5_KC/Scripts/`
- Tests: `Assets/tst/TL5_KC/TL5_Tests/`
- Audio: `Assets/src/TL5_KC/Audio/`

## Encounter Behavior

### Phase 1 — Ranged Barrage

- The boss moves around the player.
- Each attack fires three projectiles toward the player.
- At 70% health, the encounter enters Phase 2.

### Phase 2 — Summon Minions

- The boss sprite becomes invisible.
- One wave of three minions spawns.
- Minions slowly move around the player and fire one projectile
  per attack.
- The boss does not take damage during this phase.
- All three minions must be defeated before Phase 3 begins.

### Phase 3 — Enrage

- The boss reappears using its Phase 3 sprite.
- The boss fires radial projectile bursts.
- The burst angle changes between attacks.
- The Phase 3 attack sound plays when a burst is fired.

### Defeat

- The boss stops attacking and its sprite disappears.
- Remaining tracked boss projectiles and minions are cleared.
- The controller raises `OnBossDefeated` so other systems can
  respond to the completed encounter.

## Scene Setup

1. Place the FinalBoss prefab inside the boss room.
2. Configure the separate BossRoomTrigger object to cover the
   room's entrance or playable interior.
3. Assign the scene's FinalBoss instance to the room trigger.
4. Keep the room trigger active so it can detect the player.
5. Disable Start Automatically on BossController.
6. Keep the boss inactive before entry when using the trigger
   setup that activates it.
7. Confirm that the trigger assigns the player as the target
   and starts the encounter when the player enters.

The player needs a Collider2D, and at least one object involved
in the trigger interaction needs a Rigidbody2D.

## Required Inspector References

| Reference            | Assignment                                                     |
| -------------------- | -------------------------------------------------------------- |
| Projectile Prefab    | BossFireball prefab                                            |
| Fire Point           | FinalBoss's FirePoint child                                    |
| Target               | Player Transform, assigned in the scene or by the room trigger |
| Boss Visual          | SpriteRenderer on the Visual child                             |
| Phase 1 Sprite       | Original boss sprite                                           |
| Phase 3 Sprite       | Enraged boss sprite                                            |
| Minion Spawner       | BossMinionSpawner component                                    |
| Minion Prefab        | BossMinion prefab in BossMinionSpawner                         |
| Phase 3 Audio Source | AudioSource component on FinalBoss                             |
| Phase 3 Attack Sound | Imported BossPhase3Attack audio clip                           |

Scene objects such as the player must be assigned on a scene
instance or supplied at runtime.

## Projectile Spawn Position

FirePoint is a child of FinalBoss, so it follows the boss's
movement.

Position FirePoint over the visible firing area of the boss.
Check its alignment with both the Phase 1 and Phase 3 sprites.

Boss minions use their own firing offset in BossMinionAttack.

## Minion Dependencies

BossMinion requires:

- SpriteRenderer
- Rigidbody2D
- Collider2D
- EnemyController
- BossMinionAttack

BossMinionAttack disables EnemyController's normal movement
and melee updates while reusing its health and damage methods.

Player attacks must reach EnemyController.TakeDamage for
minions to lose health and be defeated.

## Phase 3 Audio Setup

Configure the boss's AudioSource with:

- Play On Awake: Off
- Loop: Off
- Mute: Off
- Spatial Blend: 2D

Assign both audio references in BossController.

The sound plays once per radial burst, rather than once for
every projectile. The current playback logic stops the
previous sound before starting the next burst sound.

## Public Interface

| Member               | Purpose                                       |
| -------------------- | --------------------------------------------- |
| StartEncounter()     | Initializes and starts the boss encounter     |
| SetTarget(Transform) | Assigns the player target                     |
| TakeDamage(int)      | Applies damage when the boss is vulnerable    |
| GetCurrentPhase()    | Returns phase, health, and defeat information |
| OnBossDefeated       | Notifies listeners that the boss was defeated |

Other systems must subscribe to OnBossDefeated if they need
to award rewards, display a victory screen, or end the run.

## Design and Binding

The phase system uses the Chain of Responsibility pattern.

BossPhase.Handle checks whether the current phase can handle
the encounter state. If it cannot, it passes the request to
the next phase.

The chain is:

Phase1_RangedBarrage → Phase2_SummonMinions → Phase3_Enrage

BossController stores the selected phase through a BossPhase
reference. Calling ExecutePhase uses the selected subclass's
override through dynamic binding.

## Testing

Run the TL5 tests through Unity's Test Runner.

The tests cover areas including:

- Phase selection and health boundaries.
- Dynamic binding and chain traversal.
- Projectile movement and lifetime.
- Encounter initialization and damage handling.
- Minion-wave progression.
- Projectile patterns and defeat cleanup.

A key boundary test is:

`BeforeWave_Exactly700Health_SelectsPhase2`

With maximum health of 1000, current health of 700, and the
minion wave unfinished, the chain must select Phase 2.

### Manual Integration Check

1. Start the game outside the boss room.
2. Confirm the boss does not attack before entry.
3. Enter the room and confirm the encounter begins.
4. Damage the boss to the Phase 2 threshold.
5. Confirm exactly three minions spawn and the boss disappears.
6. Attack the minions and confirm they take damage.
7. Defeat all three minions.
8. Confirm the boss returns with its Phase 3 sprite.
9. Confirm radial attacks and the attack sound occur.
10. Defeat the boss and confirm it disappears and attacks stop.

## Troubleshooting

| Problem                           | Check                                                                         |
| --------------------------------- | ----------------------------------------------------------------------------- |
| Boss attacks before room entry    | Start Automatically setting and other calls to StartEncounter                 |
| Encounter does not start          | Trigger bounds, collider setup, player detection, and boss reference          |
| Projectiles appear below the boss | FirePoint position relative to the visible sprite                             |
| Minions do not spawn              | Minion prefab reference and required BossMinionAttack component               |
| Minions do not take damage        | Player attack collision detection and EnemyController.TakeDamage call         |
| Phase 3 does not begin            | Whether all tracked minions have been defeated                                |
| Phase 3 sound is missing          | AudioSource and AudioClip references, mute settings, and active AudioListener |
| Changes disappear after testing   | Make Inspector changes outside Play Mode and save the scene or prefab         |

## How the Level Teaches the Player

The red room visually separates the boss encounter from
ordinary rooms. Entering it activates the encounter.

The boss's projectile attacks show the player that movement
and dodging are necessary. When the boss disappears and three
minions appear, the minions become the visible combat targets.
The boss's changed sprite and radial attacks communicate
the final phase.

A possible improvement is to give the player a clear view
of the boss and enough space near the entrance to observe
and dodge the first attack.

## Asset Credits

### Phase 3 Attack Audio

- Title: Boss Attack Charge
- Creator: freesound_gamestudio
- Source: https://pixabay.com/sound-effects/film-special-effects-boss-attack-charge-384924/
- License reference: https://pixabay.com/service/license-summary/
- Use: Attack sound for the Phase 3 radial burst

### Visual Assets

Boss, minion, and projectile artwork was developed with
AI assistance for this project.

## AI Assistance

AI assisted with the minion spawning and movement code,
projectile behavior, phase transitions, and troubleshooting.

The implementation was integrated into the Unity project
and checked using automated tests and manual gameplay checks.
See the project's AI interaction log for the recorded exchanges.
