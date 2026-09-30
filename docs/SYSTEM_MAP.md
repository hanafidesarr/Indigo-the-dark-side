# Indigo — System Map

## 1. Player and mobile input

The Eyes of Horror template provides the player foundation through `PlayerController` and mobile control scripts.

Custom systems may control or temporarily lock the player, particularly during cutscenes.

`GlobalCutsceneController` has an explicit `PlayerController` reference and a `lockPlayer` option.

## 2. Cutscene system

### `GlobalCutsceneController`

Central custom cutscene orchestrator.

Responsibilities observed in the supplied source include:
- locking the player;
- hiding mobile controls;
- controlling the player camera;
- saving/restoring camera rotation;
- fade handling;
- cutscene text/typewriter behavior;
- audio playback and fade-out;
- object visibility steps;
- blink behavior;
- look-at behavior;
- optional player repositioning after cutscene;
- camera reset after spawn;
- spawn transition panel/message/audio.

### `CutsceneTrigger`

Player-entered trigger:

```text
Player enters trigger
      ↓
validate Player tag
      ↓
check play-once state
      ↓
check controller
      ↓
check controller is not already playing
      ↓
GlobalCutsceneController.PlayCutscene()
```

### `CutsceneAutoStart`

Used for automatic cutscene starts after a transition/position condition. It waits for initialization/transition state and checks player distance from a target position.

## 3. Scene transition

`SceneTransitionTrigger` owns custom transition behavior including trigger entry, fade, transition timing, trigger-light animation, and transition text.

Do not create a second transition framework unless the existing one cannot support the required behavior.

## 4. Enemy and navigation

The template enemy architecture uses `Enemy` and related enemy classes.

`WayPoints` provides waypoint data and the enemy uses navigation infrastructure such as `NavMeshAgent`.

Environment creation must therefore account for:
- walkable surfaces;
- NavMesh availability;
- waypoint placement where required;
- enemy spawn/navigation space;
- obstacles that intentionally affect movement.

## 5. Interaction

The template interaction system uses `Interact` and `InteractObject`.

The supplied interaction code also integrates item pickup, inventory, paper/picture behavior, and mobile/desktop input paths.

Custom interaction scripts should complement rather than duplicate this system.

## 6. Doors

The template includes `Door`, `AutomaticDoor`, and `DoorTrigger`.

Use these systems for standard door behavior unless a new door mechanic genuinely requires a separate implementation.

## 7. Horror presentation

Custom scripts include:

- `AdvancedGhostJumpScare`
- `GhostFade`
- `GhostFade2D`
- `CameraShake`
- `LanternFlicker`
- `CatMeow`

These should be considered presentation/experience systems, not replacements for the core player/enemy framework.

## 8. Custom inspection/UI

`InspectableObject`, `PlayerInteract`, and `UIObjectPopup` form a custom layer for object inspection and contextual UI.

Before adding an inspection mechanic, inspect these scripts and existing scene usage.

## 9. Navigation helper scripts

Custom scripts include:

- `ClearNavMesh`
- `FindNavMeshSurfaces`
- `HideNavMeshVisualization`
- `RandomWalker`

These appear to support project-specific navigation/testing behavior. Do not introduce another navigation framework without checking how the current scene uses these helpers.

## 10. Ads/reward systems

Custom advertising scripts include banner, interstitial, rewarded, initialization, reward panel, and stamina UI behavior.

Treat advertising as a separate subsystem. Avoid coupling core horror gameplay directly to ad implementation when a controller/event boundary can be used.
