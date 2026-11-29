# Milky Mayhem Programmer Guide

## Purpose

This guide explains what each current script does and how the main systems connect together. Read [PlayerSetup.md](PlayerSetup.md) before changing or rebuilding the player prefab.

## Current Architecture

```text
Keyboard and mouse
        |
        +--> PlayerController ------> Rigidbody movement and parkour
        |
        +--> CameraController ------> Player yaw and camera pitch
        |
        +--> MilkThrowing ----------> Thrown or placed MilkCrate
                                           |
                                           v
                                    MilkCheckpoint
                                           |
                                           v
                                      GameManager
                         Checkpoints, score, timer and round state
                              |             |              |
                              v             v              v
                       CheckpointCompass  PlayerUIController  RoundCompleted
                                                          |       |     |
                                                          v       v     v
                                                   PlayerController   ScoreSaveSystem
                                                   CameraController   |
                                                                      v
                                                                    PlayerPrefs JSON
                                                                      |
                                                                      v
                                                                    ScoresMenuController

WorldController ------------> Pause state, time scale and cursor
        |
        +--------------------> PlayerController
        +--------------------> CameraController
        +--------------------> Pause menu
```

The scripts currently read `Keyboard.current` and `Mouse.current` directly. We do not have an Input Actions asset or input rebinding system yet.

## PlayerController

**Path:** `Assets/Scripts/Player/PlayerController.cs`

**Responsibility:** Controls the first person Rigidbody player and its parkour movement.

Current features:

- Rigidbody movement during the physics update
- Ground acceleration, deceleration and a maximum speed
- Air acceleration, air drag and retained momentum
- A forward parkour jump boost
- Coyote time, jump buffering and variable jump height
- Wall detection, temporary wall clinging, wall sliding and wall jumping
- Pause and round completion integration
- Momentum based sliding
- Permanent controls which can disable incomplete features

Sprinting has noe been removed from the `PlayerController`. Sliding has been reimplemented and `PermCanSlide` is enabled. The slide uses the player's current Rigidbody velocity.

Ground, wall and air movement use `UpdateGroundMovement`, `UpdateWallMovement` and `UpdateAirMovement`. Air direction changes are limited by `MaxAirSpeed`.

The player can automatically mount small objects which are shorter than `maxMountHeight`. Smaller objects act only as walkable surfaces and are not detected by the wall detection system. The objects still require box colliders and to be tagged.

The health system decreases the players movement speed when their health is lower. `ResetHealth` can reset both the damage values and restore the players health speed back to default.

Important public parts:

```csharp
public static PlayerController Instance
public float SprintStaminaPercent
public void UpdatePause(bool isPaused)
public CameraController GetCameraController()
public float CurrentHealth
public void ModifyHealth(float damageValue)
public void CutHealth(float damageValue)
public void ResetHealth()
```

The script requires:

- A `Rigidbody` and `CapsuleCollider` on the same GameObject
- The frictionless player Physics Material on the CapsuleCollider
- The `Envionment` layer assigned to the environment mask
- Working ground and wall angle values
- A `CameraController` on the player
- An enabled `GameManager` when the round complete event is used

The old CharacterController version is depreciated. New scripts must use the current Rigidbody `PlayerController` and should not require a `CharacterController`.

Sliding code is still inside this script but `Perm Can Slide` is disabled on the prefab. Sliding is postponed because it is unreliable and not currently required.

Ground and wall detection now uses the `Environment` layer and checks angles of surfaces. When wall clinging, the `PlayerController` keeps movement along the wall and gradually refuxes it using `wallMomentumHalfLife`. When moving away from the wall, the wall detatches from the player and `PerformWallJump` starts with the player's remaining velocity before adding wall jump forces. The prototype wall cling boost as been added back. `WallClingClimb` still remains however, it is unused because it caused the player to stick to the top of a wall.

`PlayerController` listens to `GameManager.RoundCompleted` and when the event is raised, it stops the player's velocity and disables any movement.

## CameraController

**Path:** `Assets/Scripts/Player/CameraController.cs`

**Responsibility:** Rotates the player horizontally and the camera vertically.

`Cam Object` should use `CamPos` and `Main Camera` placed under it. `CameraController` loads the saved mouse sensitivity, field of view, the invertied camera and camera shake strength options. Camera shake uses a visual head bob effect. The `WorldController` controls the cursor rather than the `CameraController`.

## PlayerUIController

**Path:** `Assets/Scripts/UI/Gameplay/PlayerUIController.cs`

**Responsibility:** Updates the gameplay and round results UI.

It listens for `CheckpointProgressChanged`, `TimeRemainingChanged`, `RoundStarted`, and `RoundCompleted`. The UI is hidden until the round starts. The timer will flash red when the low time warning starts. The round completion UI shows if the player has completed the route or ran out of time.

## WorldController

**Path:** `Assets/Scripts/World/WorldController.cs`

**Responsibility:** Controls worldwide states such as pausing the game.

It currently:

- Provides `WorldController.Instance`
- Detects the Escape key and pauses or resumes the game
- Stores the pause state in `isGamePaused`
- Sets `Time.timeScale` to `0` while paused and back to normal when resumed
- Locks and hides the cursor during gameplay
- Unlocks and shows the cursor while paused
- Tells `PlayerController` when to stop or resume
- Disables or enables `CameraController`
- Shows or hides the pause menu
- Pauses the game when it loses focus
- Contains `PauseChanged` for systems such as `BackgroundMusicController`
- Stops pausing when the round has ended

Any new system that reads the player's input must also check the pause state. `MilkThrowing` stops input when paused, unfocused or inside the milk store, while the cursor is unlocked or while UI is being used.

## BackgroundMusicController

**Path:** `Assets/Scripts/World/BackgroundMusicController.cs`

**Responsibility:** Switches the background music when the states change for inside the milk store, if the round is started, if in the pause menu or if the round is coompleted.

Music is paused or resumed from its current posision when switching to the pause menu and back. The pause menu music always starts from the begining. When the low time warning starts, the round music's pitch is increased and the warning sound plays. A single beep will play for the last five seconds.

## MilkThrowing

**Path:** `Assets/Scripts/Throwable/MilkThrowing.cs`

**Responsibility:** Creates thrown or placed milk crates from the player's camera direction.

The component is under `Main Camera` on the player's `ThrowOrigin` object.

- Left mouse throws a crate.
- Right mouse places a crate.
- A thrown crate inherits some of the player's Rigidbody velocity before the forward throw velocity is added.
- Thrown crates use an impulse and random torque.
- Placed crates have their controlled bouncing disabled.
- New crates ignore collisions with the player and other spawned crates.
- Throwing is blocked while paused or while UI is being used.
- A tutorial hint is shown if the player doesnt throw milk in a set amount of time after leaving the milk store.

The throw and placement settings currently work for testing but still need balancing in the final world.

## MilkCrate

**Path:** `Assets/Scripts/Throwable/MilkCrate.cs`

**Responsibility:** Controls the physics and delivery state of each milk crate.

It currently includes:

- A limited number of controlled bounces
- A bounce cooldown
- Reflected velocity when it hits a valid surface
- Impact speed checks which can break the milk
- A maximum lifetime
- Separate broken and landed states
- A function which disables bouncing for placed crates
- A function which allows a checkpoint to stop and position the crate
- A seperate idle lifetime
- Breaking ont he bounce after the maximum bounce count.
- Checkpoints do not break crates
- 3D throwing and breaking audio
- Seperate default broken visual objects
- Broken visuals face up for the animation
- Placed crates dont use the bouncing system

`MilkCrate` is the only owner of the projectile lifetime.   MilkThrowing` doesnt schedule crates to be destroyed.

Undelivered crates are destroyed when the lifetime or idle timer finishes. If it has a successful delivery, the crate is kinematic and will not be destroyed.

## MilkCheckpoint

**Path:** `Assets/Scripts/Throwable/MilkCheckpoint.cs`

**Responsibility:** Registers a milk delivery and shows success or failure feedback.

It currently:

- Finds a `MilkCrate` from its collider or parent object
- Stops and moves successful milk onto the landing point
- Replaces failure feedback with success feedback
- Plays success or failure audio
- Prevents the checkpoint from completing more than once
- Sends the successful delivery and score amount to `GameManager`
- Exposes `CheckpointSearchArea` to the compass UI

The checkpoint Collider must have `Is Trigger` enabled. The default visual, success visual, failed visual, AudioSource, audio clips, landing point and search area should all be assigned on the prefab. The default visual is shown before the delivery and hides along with the success or failed visual being enabled.

Milk deliveries no longer check the crates impact speed.

## GameManager

**Path:** `Assets/Scripts/World/GameManager.cs`

**Responsibility:** Tracks checkpoint progress, score, broken bottles, round timer and round completion for the current round.

Important public parts:

```csharp
public static GameManager Instance
public int RouteNumber
public int Score
public int TotalCheckpoints
public int RemainingCheckpoints
public IReadOnlyList<MilkCheckpoint> Checkpoints
public bool IsRoundRunning
public bool HasRoundEnded
public float TimeRemaining
public float LowTimeWarningThreshold
public float CompletionTime
public int BottlesBroken
public event Action<int> ScoreChanged
public event Action<int, int> CheckpointProgressChanged
public event Action<float> TimeRemainingChanged
public event Action RoundStarted
public event Action RoundCompleted
public event Action LowTimeWarningStarted
public event Action<int> FinalCountdownSecond
public bool RegisterCheckpointCleared(MilkCheckpoint checkpoint, int scoreAmount)
public void StartRound()
public void CountBrokenBottles()
```

The round doesnt start when the scene first loads. `StartRound` randomises the route and instantiates one of the `CheckpointRote` prefabs. It will find the checkpoints and start the timer.

The round will finish when every checkpoint is complete or the time left reaches zero. The low time event is called once at the warning threshold and the final countdown event is called for seconds5, 4, 3, 2 and 1.

`Checkpoints` are exposed as `IReadOnlyList` so `CheckpointCompass` can read then but not edit the list.

`HasRoundEnded` is set to true only when the round finishes. `WorldController` uses it to stop the pause menu from opening over the round completion screen.

## ScoreSaveSystem

**Path:** `Assets/Scripts/SavingSystem/ScoreSaveSystem.cs`

**Responsibility** Save the result when `GameManager.RoundCompleted` is called.

It saves the date, score, amount of completed deliveries, total deliveries, broken bottles, completion time and round number into PLayerPref with JSON using the `SavedRoundResults` key.

Results are stored by the latest game. The dates are formatted in `dd/MM/yyyy HH:mm`. The list can have a maximum of 50 games. The route number is saved from the `CheckpointRoute`.

## ScoresMenuController

**Path:** `Assets/Scripts/SavingSystem/ScoresMenuController.cs`

**Responsibility:** Shows the saved results in the scores panel of the Main Menu.

The controller refreshes when the scores panel is active. It creates a score row prefab under a Vertical Layour Group and shows the highest results. It shows a no scores message when no scores are saved.

Each score row prefab requires these child objects:

- `DateText`
- `ScoreText`
- `DeliveriesText`
- `BrokenText`
- `TimeText`
- `RouteText`

## GameSettingsController

**Path:** `Assets/Scripts/MainMenu/GameSetingsController.cs`

**Responsibility:** Applys, cancel, resore and save the game settings

Displays all settings and saves the values as playerprefs.

Control hints are saved but arent used.

Audio uses the exposed mixer parameters:

- `MasterVolume`
- `MusicVolume`
- `SoundEffectsVolume`

## MainMenuController

**Path:** `Assets/Scripts/MainMenu/MainMenuController.cs`

**Responsibility:** Opens the main menu panels and starts the game.

It also resets `Time.timeScale` in the start function for when the player returns from the game, the paused state does not carry over.

Editor and dev builds now show a development menu which can currently delete all PlayerPrefs data.

## CheckpointRoute
**Path:** `Assets/Scripts/Player/CheckpointRoute.cs`

**Responsibility:** Finds the checkpoint route and exposes the route number.

The route prefabs are stores in `Assets/Prefabs/Gameplay/CheckpointRoutes`. Each route should contain a set of checkpoint prefabs which have been tested.

## CheckpointSearchArea

**Path:** `Assets/Scripts/Throwable/CheckpointSearchArea.cs`

**Responsibility:** The genral area for a delivery checkpoint.

It uses a trigger SphereCollider to detect if the player is inside the search area.

## CheckpointCompass

**Path:** `Assets/Scripts/UI/Gameplay/CheckpointCompass.cs`

**Responsibility:** Points the UI compass to the closest checkpoint search area.

The compass UI hides while the player is inside the milk store. During gameplay, it points to the closest active checkpoint search area. When the player enters the search area, the compass stays visible and spins to show the player should search near their current area for the delivery location.

The first time the player enters a search are, it calls `TutorialHintController` to show a hint to explain why the checkpoint compass is spinning.

## TutorialHintController

**Path:** `Assets/Scripts/UI/Tutorial/TutorialHintController.cs`

**Editor Path:** `Assets/Scripts/UI/Tutorial/Editor/TutorialHintControllerEditor.cs`

**Responsibility:** Shows the tutorial hints and saves when a hint has been shown.

The controller is placed on the `Controllers` object. Other scripts can call a hint using:

```
TutorialHintController.Instance.ShowHint("Title", "Description", "hint_name");
```

## MilkStoreExitTrigger

**Path:** `Assets/Scripts/Triggers/MilkStoreExitTrigger.cs`

**Responsibility:** Starts the round after the player leaves the milk store.

The trigger uses the reference for outside to check if the player leaves the milk store in the correct direction. It then closes the milk store door and sets the player's controls correctly. it then calls `GameManager.StartRound`.

## PlayerRespawnTrigger

**Path:** `Assets/Scripts/World/PlayerRespawnTrigger.cs`

**Responsibility:** MOves the player to their last safe location when they fall out of bouncs.

The script continuously checks the players position and rotation when `PlayerController.IsGrounded` is true. When the player enters the trigger, it calls `PlayerController.RespawnAt` which resets the players movement and states then moves the player to their last safe location.

If no safe location is set, the player is moved to a fallback spawn point.

## RoundCompleteMenu

**Path:** `Assets/Scripts/UI/Menus/RoundCompletionMenu.cs`

**Responsibility:** Controls the buttons on the round coplete UI

It can reload the current scene or load the main menu. The main menu index must match the Build Settings.

### Round Completion and Resetting

The current round completion system stops the timer and calls `RoundCompleted`. It stops the player and camera then opens the results UI.

Restarting currently reloads `MainGame`. A dedicated reset system would work much better in the future.

## PauseMenuController

**Path:** `Assets/Scripts/UI/Menus/PauseMenuController.cs`

**Responsibility:** Controls the pause menu buttons.

It resumes the game through `WorldController`, shows or hides the return confirmation and loads the selected menu scene. It returns to the main menu scene. The `MainMenuController` and `WorldController` reset the game's speed when the scenes start.

## CarDamage

**Path:** `Assets/Scripts/Obstacles/CarDamage.cs`

**Responsibility:** Gives damage and knocks back the player when they are hit by the car.

The script ignores collisions on the top and bottom of the car. It uses the cars own direction to detect the front collisions.

This needs further testing becuase the knockback force is too powerful. The final car movement system is not yet implemented.

## RoadWorkDamage

**Path:** `Assets/Scripts/Obstacles/RoadWorkDamage.cs`

**Responsibility:** Temporarily lowers the players health while they are inside the roadwork trigger

Cut health starts regenerating immediately after the player leaves the trigger.

## TrafficCar

**Path:** `Assets/Scripts/World/VehicleMovement/TrafficCar/TrafficCar.cs`

THe node based system is still in the project and has been replaced with this new TrafficCar system.
**Notes:** The original documented version of the node based system can be found at [GitHub](https://github.com/AlekMunroe/Node-Based-Vehicle-Movement-System/blob/main/README.md).

## Development Tools

### Development Main Menu

**Path:** `Assets/Scripts/_Dev/Dev_MainMenu.cs`

This is the temporary menu used to open development scenes. It is not the final main menu.

### Input Visualiser

**Path:** `Assets/Scripts/_Dev/Dev_ShowKeysOnScreen.cs`

**Prefab:** `Assets/Prefabs/_Dev/Dev_InputVisualiser.prefab`

This shows keyboard and mouse button inputs while testing or recording development footage. It is only a development tool and should not be part of the final UI.

### FPSCounter

**Path:** `Assets/Scripts/_Dev/Dev_FPSCounter.cs`

This script shows the current FPS using a TMP test. It updates at a customisable interval and uses unscaled time so it can update no matter the timescale.

## Depreciated Systems

These files are kept for reference but are not part of the current systems:

- `Assets/Prefabs/_Depreciated/Player.prefab`: the old CharacterController player
- `Assets/Scripts/Player/_Depreciated/Depreciated_PlayerController.cs`: the old player movement script
- `Assets/Scripts/World/_Depreciated/EventHandler.cs`: an unused and empty placeholder
- `Assets/Scripts/Player/_Depreciated/CheckpointArrow.cs`: the replaced 3D checkpoint arrow

Do not use these files in new scripts or scenes. They should remain until the group confirms they are no longer needed by another branch or scene.

### RestartTrigger

**Old Path:** `Assets/Scripts/World/_Depreciated/RestartTrigger.cs`

**Responsibility:** Restarting the current scene when the player enters the trigger.

It shows a five second countdown using TMP text and reloads the current scene. The countdown uses unscaled time so it can continue to work if the normal game has stopped.

This is now depreciated and deleted due to compile errors.

## Adding a Gameplay System

When adding a new system:

1. Give the script one clear purpose.
2. Use the current Rigidbody player and do not add new CharacterController requirements.
3. Check any required Inspector references before using them.
4. Decide what the system should do when the game is paused.
5. Add XML comments to public classes, methods, properties and events.
6. Test it in `MovementTest` or another dedicated test scene.
7. Update this guide, [KnownIssues.md](KnownIssues.md) and [DevelopmentLog.md](DevelopmentLog.md).
8. Record screenshots, videos, commits and test feedback as evidence.
