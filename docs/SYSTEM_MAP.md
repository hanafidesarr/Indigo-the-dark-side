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

The template enemy architecture uses `Enemy` and related enemy classes (`MonsterCannibal`, `DeadWoman`, etc.).

### Critical Architectural Constraints:

1. **`WayPoints` Single-Container Constraint:** `Enemy.cs` acquires its patrol points at `Awake()` via `FindObjectOfType<WayPoints>()`.
   - Never add multiple `WayPoints` components to a single scene.
   - All patrol points must be child transforms (`Point_01`, `Point_02`, etc.) under the scene's single `WayPoints` container object.
   - For multi-room or multi-area environments, organize patrol points into child groups (e.g. `EnemyWayPoints/Room1/Point_01`) under the root `WayPoints` object.

2. **`GameControll` Auto-Disable Rule:** `GameControll.Awake()` iterates through all `Enemy` components in the scene and automatically disables them (`gameObject.SetActive(false)`) unless they are registered in `GameControll.m_enemyModes`. Unregistered test enemies placed in a scene will be deactivated immediately upon entering Play mode.

3. **`NavMeshSurface` Configuration:**
   - Active `NavMeshSurface` configuration observed in `Sleep_Paralysis.unity`:
     - `CollectObjects` = `All` (`m_CollectObjects: 0`)
     - `UseGeometry` = `PhysicsColliders` (`m_UseGeometry: 1`)
     - `Layer Mask` = Layer 15 (`m_LayerMask: 32768`)
   - Environment geometry (floors, ramps) MUST be assigned to Layer 15 (or the configured NavMesh layer mask) and have active `Collider` components to be included in NavMesh bakes.

Environment creation must account for:
- walkable surfaces assigned to Layer 15;
- NavMesh availability and valid bake state;
- waypoint transform placement (without attaching `WayPoints.cs` to room containers);
- enemy spawn/navigation space;
- physical colliders blocking non-walkable areas.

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

## 11. Story & Prologue Sequences (`Assets/CUSTOM/Story/` & `Script/Story/`)

Custom narrative orchestration for gameplay levels:
- `KarhutlaStoryPrologue`: Orchestrates opening story beats (monologues, lightning flash screen effect, controller lock/unlock, objective HUD, camera look-down towards cliff, and fade to black).
- `CliffFallTrigger`: Box collider trigger component communicating with the story prologue manager.
- Story design documentation: `Assets/CUSTOM/Story/Story_Karhutla.md` and `Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md`.
