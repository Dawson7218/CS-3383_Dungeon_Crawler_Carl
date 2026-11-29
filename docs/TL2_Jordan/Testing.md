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