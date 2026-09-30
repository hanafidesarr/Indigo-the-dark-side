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

If an environment is intended to contain enemies:

- ensure walkable areas are compatible with the project's navigation setup;
- preserve required `NavMeshAgent` behavior;
- place `WayPoints` where the enemy system expects them;
- avoid accidental disconnected navigation islands;
- ensure furniture/props that should block movement have appropriate collision.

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
