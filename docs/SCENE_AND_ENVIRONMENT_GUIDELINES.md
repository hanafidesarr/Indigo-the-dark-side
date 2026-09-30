# Indigo — Scene and Environment Guidelines

## Goal

Environment work must produce a playable Indigo scene, not merely a visually arranged collection of objects.

## Before building

Inspect:

1. Similar existing scenes.
2. Existing prefabs and assets.
3. Player scale and movement.
4. Camera behavior.
5. Interaction layers/tags.
6. Existing materials/lighting conventions.
7. NavMesh configuration.
8. Waypoints and enemy navigation requirements.
9. Existing trigger/cutscene patterns.
10. Mobile performance constraints.

## Environment checklist

A typical playable environment should consider:

```text
Environment
├── Architecture
│   ├── Floor
│   ├── Walls
│   ├── Doors
│   └── Major structures
│
├── Gameplay
│   ├── Player spawn
│   ├── Interaction points
│   ├── Item locations
│   ├── Enemy spawn
│   └── Waypoints where required
│
├── Navigation
│   ├── Walkable surface
│   ├── NavMesh
│   └── Obstacles
│
├── Horror
│   ├── Trigger zones
│   ├── Cutscene points
│   ├── Ghost/event positions
│   └── Lighting/audio events
│
└── Presentation
    ├── Camera visibility
    ├── Lighting
    ├── Props
    └── Mobile performance
```

## Asset reuse

Prefer existing project assets and prefabs.

Do not download or introduce external assets simply to fill an environment unless explicitly requested.

When an existing prefab has the required behavior, instantiate/configure it rather than creating a new equivalent prefab.

## Player space

Maintain sufficient space for the actual `PlayerController` movement and camera. Do not judge scale solely by the visual appearance of a model.

## Navigation

If an environment is intended to contain walkable surfaces or enemies:

- **Layer Mask Assignment:** Ensure walkable environment floors/surfaces are assigned to the layer mask targeted by the scene's `NavMeshSurface` (Layer 15 in `Sleep_Paralysis.unity`). Geometry on untargeted layers will be ignored during NavMesh bakes.
- **Physics Colliders:** `NavMeshSurface` uses `UseGeometry = PhysicsColliders`. All walkable floors and obstacle walls MUST have active `Collider` components attached.
- **Waypoint Container Constraint:** `Enemy.cs` queries the scene using `FindObjectOfType<WayPoints>()` at `Awake()`. Do NOT attach a `WayPoints.cs` component to individual room containers. Keep room waypoints as simple `Transform` objects (`Point_01`, `Point_02`, etc.) under the room hierarchy, or register them under the single scene-wide `WayPoints` container object.
- **Navigation Continuity:** Ensure room floors overlap or seamlessly connect with adjacent walkable areas to avoid creating disconnected navigation islands.
- **Colliders for Obstacles:** Ensure furniture and props intended to block movement have valid colliders on non-walkable layers.

## Interactions

Objects that are intended to be interactive must use the existing interaction conventions whenever possible.

Do not create a second interaction system just because a new object is visually different.

## Horror trigger placement

Triggers should be placed according to player experience:
- approach direction;
- expected player position;
- camera visibility;
- transition timing;
- whether the event should occur once or repeatedly.

For cutscenes, use the existing `CutsceneTrigger` or `CutsceneAutoStart` patterns where appropriate.

## Mobile performance

Environment creation must consider:
- object count;
- unnecessary dynamic lights;
- expensive real-time shadows;
- particle count;
- excessive post-processing;
- unnecessary per-frame scripts;
- large numbers of unique materials.

Prefer reuse, batching-friendly assets, simple colliders, and controlled lighting.

## Scene completion

Before considering an environment task complete, verify:

- player can spawn and move;
- required collisions work;
- required interactions work;
- doors/triggers are wired;
- navigation is considered if enemies are present;
- cutscene references are assigned;
- scene transition is connected if required;
- no obvious missing references are introduced.
