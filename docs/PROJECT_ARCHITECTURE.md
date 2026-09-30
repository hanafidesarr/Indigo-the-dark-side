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
| Enemy | `Enemy` + enemy scripts | Horror enemy behavior |
| Navigation | `NavMeshAgent` + `WayPoints` | Enemy navigation |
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

## What is not yet fully documented

The supplied script/scene archive does not contain every project asset, prefab, material, Animator Controller, or complete Unity project metadata. Those should be inspected in the actual Unity project before making assumptions about asset references.
