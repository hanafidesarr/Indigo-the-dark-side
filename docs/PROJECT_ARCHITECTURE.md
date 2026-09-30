# Indigo — Project Architecture

## Purpose

This document describes the architectural boundary between the purchased Eyes of Horror foundation and Indigo's custom development layer.

## Project lineage

```text
Eyes of Horror - Mobile Game Template
                ↓
       Indigo: The Dark Side
                ↓
     Custom horror/story systems
```

Indigo should be treated as an extension/orchestration project, not as a clean-room rewrite.

## Top-level ownership

### `Assets/HorrorEyes/`

Purchased/template foundation.

Primary responsibilities include:
- player controller;
- enemy AI and enemy states;
- interaction;
- doors;
- inventory/items;
- mobile controls;
- CCTV/video camera;
- scene/game control;
- waypoints/navigation helpers.

### `Assets/CUSTOM/`

Indigo-specific additions and glue systems.

Primary responsibilities include:
- cutscenes;
- horror effects;
- scene transitions;
- custom interaction/UI;
- lighting effects;
- navigation helpers;
- sleep-paralysis-specific behavior;
- advertising/reward integration.

## Architectural principle

```text
Template systems = foundation
        ↓
Indigo custom systems = extension/orchestration
        ↓
New features = reuse first, extend second, replace last
```

## Important dependency pattern

A scene may contain a mixture of template and custom components. A custom trigger can invoke a custom cutscene controller while still controlling a template `PlayerController` and using template interaction/navigation systems.

Therefore, scene behavior cannot be understood by reading C# alone. Inspector references and prefab/scene configuration are part of the architecture.

## Key systems

| System | Main implementation | Role |
|---|---|---|
| Player | `PlayerController` | Player movement/state foundation |
| Enemy | `Enemy` + enemy scripts | Horror enemy behavior (requires registration in `GameControll`) |
| Navigation | `NavMeshAgent` + `WayPoints` | Enemy navigation (single `WayPoints` container per scene) |
| Interaction | `Interact`, `InteractObject` | Object/item interaction |
| Doors | `Door`, `AutomaticDoor`, `DoorTrigger` | Door interaction |
| Inventory | `Inventory`, `Item` | Item handling |
| Cutscene | `GlobalCutsceneController` | Indigo cutscene orchestration |
| Cutscene trigger | `CutsceneTrigger` | Starts cutscene on player entry |
| Auto cutscene | `CutsceneAutoStart` | Starts cutscene based on player/transition state |
| Scene transition | `SceneTransitionTrigger` | Scene transition behavior |
| Horror effects | `GhostFade`, `AdvancedGhostJumpScare`, `CameraShake`, etc. | Horror presentation |
| Inspection | `InspectableObject`, `UIObjectPopup` | Custom inspection/popup interactions |
| Lighting | `LanternFlicker` | Horror lighting effect |
| Sleep paralysis | `CatMeow` + scene/cutscene configuration | Sleep-paralysis atmosphere/behavior |

## Enemy and Waypoint Architecture Constraints

1. **Single `WayPoints` Container per Scene:** `Enemy.cs` queries the scene using `FindObjectOfType<WayPoints>()` at `Awake()` and uses its child transforms as patrol destinations. Placing multiple `WayPoints` components in a single scene results in non-deterministic waypoint binding. For multi-area levels, all patrol points must be child transforms under a single scene-wide `WayPoints` root object.
2. **`GameControll` Enemy Auto-Disable:** `GameControll.Awake()` automatically deactivates all `Enemy` GameObjects in the scene unless they are explicitly registered in `m_enemyModes`. AI agents creating new level areas must NOT instantiate `Enemy` prefabs until explicit integration testing is conducted.
3. **Environment vs. AI Integration Boundary:** Level geometry construction (walls, floors, colliders, NavMesh, transform waypoints) must be kept strictly distinct from Enemy AI instantiation.

## What is not yet fully documented

The supplied script/scene archive does not contain every project asset, prefab, material, Animator Controller, or complete Unity project metadata. Those should be inspected in the actual Unity project before making assumptions about asset references.
