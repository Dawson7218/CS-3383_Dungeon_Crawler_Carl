# Jordan's dungeon tests

The new Edit Mode suite contains **47 individually named `[Test]` methods**. These are 47 standalone tests, not a smaller number expanded using `[TestCase]` parameters. They meet a 35-test requirement without relying on the old toy tests.

| Fixture | Standalone tests | Coverage |
| --- | ---: | --- |
| DungeonGenerationTests | 35 | Room counts and edge cases, connectivity, reciprocal/cardinal connections, boss constraints, random seeds, room probabilities, regeneration, events, and transitions |
| RoomConnectionTests | 5 | Neighbor lookup, direction isolation, separate room state, replacing connections, and preserving connections when metadata changes |
| RoomDoorwayTests | 7 | Closed/open doors, four-way junctions, reconfiguration, null input, and actual prefab configuration |
| **New suite total** | **47** | |

The existing BindingTest, RoomTrackingTests, CombatRoomEncounterTests, and stress-test scene remain in their original folder. The stress-test scene is a manual performance experiment, not an automated unit test. No production scripts, scenes, or teammate files were intentionally edited for this addition.

## Run the new tests in Unity

1. Open the project and wait for script compilation/import to finish.
2. Open **Window > General > Test Runner**.
3. Choose **EditMode**.
4. Select **TL2_Jordan_EditModeTests**, then run the selected suite.
5. Confirm that Unity discovers 47 tests and inspect any red failures. Save/export the results if your instructor wants evidence.

The new assembly is Editor-only so these tests do not ship with the game. Edit Mode tests do not require starting GameScene. Existing tests in the original assembly are separate; the new suite does not depend on them.

## What the assertions check

Tests arrange their own objects/settings, call the real public game APIs, and assert observable results. Each fixture cleans up its temporary GameObjects. Generation distance/connectivity tests traverse the resulting room graph with an independent breadth-first search instead of copying the generator's reserved-path algorithm. Seed tests compare map contents, not a brittle hardcoded map snapshot. Probability boundary tests use settings of zero or one, making their expectations deterministic.

Reflection is used only to set private serialized generator fields as the Inspector would. Production prefab tests load the actual room prefabs read-only. The tests that consume Unity's global random generator restore its state afterward.

## Limits

These tests exercise logic, component state, and prefab wiring. They do not demonstrate that combat feels good, that physics behaves correctly over time, that UI looks right, or that a complete run can be finished. Those still require Play Mode/gameplay testing. The new suite also does not claim to validate independently owned player, loot, economy, or boss implementations beyond their room integration.

## New test inventory
### DungeonGenerationTests

- BeforeGenerationThereIsNoCurrentRoom
- TransitionBeforeGenerationFailsWithoutADestination
- RequestedRoomCountIsPreservedForSmallAndLargeRuns
- ZeroRequestedRoomsProducesOneValidRoom
- NegativeRequestedRoomsProducesOneValidRoom
- StartingRoomIsAtTheGridOrigin
- MultiRoomRunStartsInACorridor
- GeneratedRoomsNeverShareAGridPosition
- EveryRoomIsReachableFromTheStart
- DungeonContainsExactlyOneBossRoom
- BossRoomHasExactlyOneEntrance
- BossMeetsTheDefaultShortestPathDistance
- ConfiguredBossDistanceIsHonored
- SmallDungeonClampsImpossibleBossDistance
- SingleRoomDungeonIsABossWithoutEntrances
- EveryConnectionHasAReciprocalConnection
- ConnectionsLeadToTheCorrectAdjacentGridCell
- AllOccupiedAdjacentCellsAreConnectedAndEmptyCellsAreNot
- SameSeedReproducesPositionsAndRoomTypes
- UnityRandomActivityDoesNotChangeASeededMap
- DifferentSeedsCanProduceDifferentLayouts
- ZeroTreasureChanceProducesNoTreasureRooms
- ZeroTreasureLimitOverridesGuaranteedTreasureChance
- TreasureRoomsNeverExceedTheirConfiguredLimit
- GuaranteedTreasureCannotReplaceStartOrBoss
- GuaranteedCombatFillsEligibleNonSpecialRooms
- ZeroCombatAndTreasureChancesLeaveCorridorsAndBoss
- LogicalRoomTypeMatchesItsConcreteSubclass
- RegenerationReplacesOldRoomsInsteadOfAccumulatingThem
- RoomGeneratedEventReportsEveryRoomExactlyOnce
- GenerationSubscribersSeeTheFullyConnectedMap
- StartingRoomEventFollowsAllGenerationEvents
- BlockedTransitionDoesNotChangeRoomOrRaiseAnEvent
- ValidTransitionNotifiesOnceWithTheDestination
- TransitionThroughTheOppositeDoorReturnsToStart

### RoomConnectionTests

- MissingNeighborReturnsNullAndIsNotReportedAsConnected
- AddingOneNeighborDoesNotConnectOtherDirections
- SeparateRoomsDoNotShareTheirNeighborCollections
- ReplacingANeighborPreservesTheOtherConnections
- ChangingRoomMetadataDoesNotEraseItsConnections

### RoomDoorwayTests

- RoomWithoutNeighborsClosesAllFourDoorways
- EachConnectionOpensOnlyItsMatchingDoorway
- FourWayJunctionDisablesAllDoorwayWallsAndTheirCollisions
- ReconfigurationClosesPreviouslyOpenDoors
- NullRoomDoesNotChangeExistingDoorwayStates
- ProductionRoomVariantsHaveTheCorrectLogicalTypes
- BaseRoomContainsFourSolidDoorwayBlockers

## Verified Unity result

Executed the new assembly using Unity 6000.5.9f1 in Edit Mode: **47 passed, 0 failed, 0 skipped**. See [the saved NUnit XML report](EditMode-TestResults.xml). This result applies to the new 47-test assembly; the existing tests were not included in this particular run.

## Room-clear integration (November 29, 2026)

Added 12 Play Mode tests in `RoomClearTests` for the new combat-room clear detection. `CombatRoomEncounter` now exposes `IsCleared`, `RemainingEnemies`, and `OnRoomCleared` (with the encounter component as its payload). It tracks only enemies spawned by that component. Dead enemies stop counting immediately, even while their death animations remain visible; destroyed enemy references also stop counting. A room must have actually spawned at least one enemy to clear. The event occurs once in the room's lifetime, after `IsCleared` is set. Rebuilding the dungeon creates fresh room components with fresh state. Deactivated rooms being cleaned up do not run their clear check.

The tests cover living enemies, partial defeats, death before corpse removal, repeated checks, revisiting cleared rooms, independent rooms, blocked spawns, missing players, despawning, room cleanup, and fresh room state. They use the actual enemy health/death methods with AI disabled to keep the scenarios controlled.

Verified in Unity 6000.5.9f1: **38 Play Mode tests passed and 47 Edit Mode tests passed (85 total), with no failures or skips.** The 12 new tests are included in the Play Mode total, not additional to it.

- New room-clear tests: [results](RoomClear-TestResults.xml).
- Complete Jordan Play Mode regression suite: [results](RoomClear-PlayModeRegression.xml).
- Jordan Edit Mode regression suite: [results](RoomClear-EditModeRegression.xml).

For a gameplay check, enter a combat room, defeat its enemies, and look for `Combat room cleared: ...` in the Console. Leave and return: the room should stay cleared and neither respawn enemies nor emit another clear event. That initial room-clear change did not add rewards, point awards, boss progression, or door locking. The reward integration below now adds combat loot rolls; the other systems remain unchanged.
## One-time combat-room loot rewards

Clearing a combat room now requests exactly one drop roll through Kaleb's `LootSystem.GenerateLootAt(RoomType.CombatRoom, roomCenter)`. The existing combat table controls the probability and item choice. A roll that returns no item is still consumed: revisiting or receiving another notification cannot reroll it. No additional score is awarded by this integration.

GameSceneController registers for each combat room's clear event when its visual object is created. It unsubscribes as soon as that room's reward is attempted. DungeonRoomVisualizer's new OnDungeonCleared event cancels pending subscriptions before old rooms are destroyed; destroying the controller also cancels them. Successful drops are parented to their room and use sorting order 6, so they remain visible and are cleaned up with the dungeon. Treasure rooms keep their immediate, randomized drops and chance of a second item.

Added 12 RoomRewardTests covering the actual LootSystem API with controlled tables: one reward at the center, no early/partial rewards, revisits, duplicate registration/callbacks, no-drop results, independent rooms, dungeon/controller cleanup, and preserved treasure behavior.

Verified in Unity 6000.5.9f1: **50 Play Mode tests and 47 Edit Mode tests passed (97 total), with zero failures or skips.**

- Play Mode results: [RoomReward-PlayModeRegression.xml](RoomReward-PlayModeRegression.xml).
- Edit Mode results: [RoomReward-EditModeRegression.xml](RoomReward-EditModeRegression.xml).

For a later gameplay check, clear a combat room and look for `Combat room reward rolled: ...` once in the Console. An item appears at the room center only if the combat loot table's drop roll succeeds. Leaving and returning must not produce another roll. These automated tests do not replace a visual/gameplay check with the live scene and prefabs.
## Polymorphic room layouts (November 29, 2026)

`Room` is now an abstract class. Its `virtual GenerateLayout()` clears shared layout data; each concrete room calls `base.GenerateLayout()` and overrides it with different behavior. DungeonGenerator invokes this method through `Room` references after connecting the rooms, demonstrating runtime polymorphism.

- CombatRoom supplies the nine arena positions used by enemy spawning.
- TreasureRoom supplies the safe randomized loot area (8 units horizontally and 4 vertically from the center).
- CorridorRoom supplies cyan floor guide lights toward connected exits.
- BossRoom supplies four red arena marker lights.

DungeonRoomVisualizer applies the generated markers and passes spawn positions to CombatRoomEncounter. GameSceneController reads treasure layout bounds when requesting loot. The marker lights have no colliders.

Added nine Edit Mode layout tests and two Play Mode integration tests. The game assembly and both test assemblies compile successfully. Unity could not start the background test run while the project was open, so these new tests have not yet been executed. The earlier 97-test results above precede this layout change. Run both Jordan test assemblies in Unity's Test Runner, then check the new lights and room spawning in play mode.

## Combat doorway locks (November 29, 2026)

CombatRoomEncounter now closes its RoomView door blockers once enemies exist and the player's entire collider footprint has cleared the doorway. When the last enemy dies or is removed, it restores the logical room's connected exits before raising OnRoomCleared; walls without connections remain closed. Cleared revisits cannot relock or respawn the encounter. Missing/invalid enemies and zero successful spawns leave doors open. Disabling an encounter releases its temporary locks.

Because the existing player moves its Transform directly, GameSceneController also keeps the player inside a locked room after walking/dashing and before updating the logical current room. No scene or teammate files were changed.

Added five regression tests covering delayed closure including player collider size, partial/final enemy removal, revisits, empty encounters, large movement steps, disable cleanup, and restoration of connected exits versus permanent walls. All three assemblies compile successfully; Unity still holds the project lock, so these tests have not been executed. In play mode: enter a combat room, confirm the entrance closes after entry, try walking/dashing through each exit, defeat all enemies, and confirm connected doors reopen and stay open on return.

## Four-cell boss arena (November 29, 2026)

BossRoom now overrides Room.GridSize with (2, 2). Room positions identify the lower-left occupied cell; GetOccupiedCells exposes the full footprint. DungeonGenerator reserves all four boss cells and their perimeter before expanding the rest of the dungeon. One approach cell is allowed through the perimeter. A seeded, rotated L-shaped route randomizes direction, bend, and distance while guaranteeing the minimum shortest-path distance (normally four transitions). Tiny debug dungeons retain the existing clamp to their available room count. The requested count still counts logical rooms, so a 20-room run occupies 23 cells.

Connections inspect every occupied cell and record the exact doorway cell. DungeonRoomVisualizer centers the boss between its four cells and recognizes its whole 40-by-24 world area. RoomView expands the floor, decorations, and perimeter walls without scaling the room root or widening doorways. Its one entrance is offset to meet the normal-sized approach room. Boss layout warning lights now cover the larger arena. The prefab and shared game scene do not need edits; resizing occurs when the dungeon is built.

Added 11 Unity test cases: multi-seed footprint/reachability/distance checks, placement diversity, eight real-prefab doorway alignment cases, and four-cell position lookup. Updated previous tests that assumed an eastern route or one-cell boss adjacency. Game and both test assemblies compile successfully. Unity remains open, so the Unity tests have not been executed.

Separately executed the actual generator and room classes in a standalone C# harness with minimal substitutes for Unity's vector, attribute, and logging types: **7,200 map cases passed, each generated twice**, across 300 seeds, eight room counts (1 through 80), and minimum distances 4, 8, and 100. Checks covered footprint overlap, requested room count, reachability, reciprocal/aligned connections, minimum shortest path, single boss entrance, deterministic seeds, and direction/distance diversity. This validates generation logic; it does not validate Unity physics or rendering.

Gameplay check: generate several runs, locate the boss arena, walk through its entrance from either direction, explore all four quadrants, and check the enlarged walls and decorations. The approach may now come from any of the four directions.

## Generated boss encounter integration fix

The shared scene still had its original BossRoomTrigger at x = 70.5 and its inactive FinalBoss at the old fixed arena. Randomizing the generated boss position left that trigger behind. GameSceneController also only dispatched combat-room entry. The four-cell lookup itself was already updated.

GameSceneController now discovers the configured scene boss (including inactive objects), keeps it hidden as a reusable template, and disables the old fixed trigger and its collider at runtime. Each generated boss room gets Jordan's BossRoomEncounter adapter. Entry queues a start until the player fully clears the offset doorway; the adapter clones the configured boss at the arena center, supplies its target, starts its existing phase system, and locks doors only after successful activation. OnBossDefeated restores connected exits. Revisits cannot restart; failed activation or unexpected boss removal leaves/releases the doors. Dungeon rebuilds remove the cloned encounter while preserving its template. No shared scene or teammate source/prefab files were edited.

Added six Play Mode regression cases using the real boss and room prefabs: controller entry dispatch/legacy trigger suppression, centered one-time activation, delayed closure, complete phase/minion-wave defeat and reopening, missing template, and unexpected removal. Main game and both test assemblies compile. Unity is still open, so these tests have not been executed. Gameplay verification is still needed.

## Quiet boss approach corridor

The generator now reserves the room immediately before the boss as a CorridorRoom before rolling other room types. It has no combat encounter or treasure drops. CorridorRoom.GenerateLayout identifies the connected boss direction, preserving the virtual/override layout flow. RoomView gives this corridor red navigation lights, red guide lights and chevrons toward the actual boss exit, and an amber/dark striped threshold. Other logical exit guides stay cyan. The warnings are sprites only and add no collision or HUD elements. Shared scene and prefab files remain untouched.

Added five Edit Mode cases: a 100-map check that guaranteed combat/treasure settings cannot replace the approach, plus all four warning directions and nonblocking visuals. Updated guaranteed-room-type counts to account for the reserved corridor. All three assemblies compile. Re-ran the standalone generator harness: 7,200 map cases passed (each generated twice), now also checking quiet approach type, empty enemy spawn points, and correct boss-facing direction. Unity visual/test execution remains pending while the editor holds the project open.

Gameplay check: find the corridor with red chevrons and a striped threshold, confirm it contains no enemies, follow the markings into the boss arena, and confirm the boss and door locks still work. Minimap/HUD work is deferred for team coordination.

## Synchronize combat spawning with door closure

CombatRoomEncounter now queues boundary entry until RoomView.CanCloseDoorsAround confirms the whole player footprint is inside. Enemies spawn and the doors lock in the same call. Waiting at the threshold or backing out leaves the room unspawned and open; returning fully inside starts the encounter once. Disabling the encounter cancels a pending entry. Encounters without a RoomView retain their standalone behavior.

Extended the entry/collider tests to assert no enemies exist before safe entry, and added a retreat/reentry regression. All three assemblies compile; these Unity tests have not been executed while the editor is open. Gameplay check: pause in the doorway, retreat, then enter fully; enemies and closed doors should appear together only on the full entry.

## Mixed combat enemy prefabs (November 30, 2026)

CombatRoomEncounter now exposes an Enemy Prefabs list in the Inspector. It filters out missing entries and prefabs without EnemyController, shuffles the valid list per encounter, and cycles through it using successful spawn count so blocked positions do not skip an enemy type. EnemyController subclasses (including RangedEnemyController) retain their own behavior. The room still owns safe full-entry spawning, player-distance/obstacle checks, parenting, target assignment, collision handling, one-time clear events, door locks, and rewards.

CombatRoomPrefab is configured with Ishan's existing meleeSkeleton and RangedEnemy assets. No turret prefab was found in this checkout. A turret prefab with EnemyController or a subclass can be added to the same list when available. A nonempty list takes precedence; an entirely invalid list leaves the room unspawned and open. An empty list retains the old single Enemy Prefab field for compatibility.

This implements the prefab-list option requested by the teammate; no SpawnEncounterAt method is needed. The original EncounterSpawner's scene-start spawning remains disabled to prevent a second, unrelated startup encounter. Its source and the shared GameScene were not edited.

Added four regression tests covering mixed base/ranged types and targets/scales, delayed entry and one-time clearing, invalid entries, all-invalid fail-open behavior, and legacy empty-list fallback. The game and both test assemblies compile successfully. New Unity test execution and gameplay verification remain pending; the project lock prevents a separate editor test run. Gameplay check: enter several combat rooms and confirm both skeletons and drones appear, then defeat every type and check that doors reopen and loot rolls once.

## Boss victory transition wiring (November 30, 2026)

Adding GameStateManager alone left two integration gaps: the runtime-created MetaRunIntegration did not have an explicit shared GameState assignment, and WinScene was absent from the enabled build scene list. GameSceneController now connects MetaRunIntegration to its sibling GameStateManager's state at Start, before normal run setup. With explicit permission for this single exception to TL2_Jordan-only changes, WinScene was added to ProjectSettings/EditorBuildSettings.asset; existing entries were preserved. Teammate scripts were not edited.

Added three regression tests for the shared state/boss win flag, null-state handling, and enabled WinScene registration. All three assemblies compile; Unity test execution and the actual victory transition remain to be verified in play mode. Reload GameScene before a fresh playtest so the new manager component is included, defeat the boss through all phases, and confirm the win scene loads.

Ishan confirmed the final enemy roster is meleeSkeleton, Grunt-Enemies, and RangedEnemy; there is no turret. Added Grunt-Enemies to CombatRoomPrefab's Enemy Prefabs list. With three enemies and three valid prefabs, a fully spawned encounter uses one of each in shuffled order. Obstructed spawn positions can still reduce the actual count. No script changes were needed for this roster update; prefab references were checked, and gameplay verification is pending.

## Grunt visibility fix

The three prefab references and GruntEnemyController are present, but the grunt SpriteRenderer used Default sorting layer/order 0 while the skeleton and drone used order 10. Room decorations also render above order 0, so a spawned grunt could be hidden. CombatRoomEncounter now raises spawned sprite orders to at least 10 while preserving higher orders and the existing sorting layers. Ishan's source prefabs are unchanged. Added regressions for instance-only rendering adjustments and the real three-prefab roster. Compilation passes; these new Unity tests and visual confirmation remain pending.
