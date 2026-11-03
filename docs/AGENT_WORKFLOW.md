# Indigo — AI Agent Workflow

## Purpose

This document defines how an AI agent should work on Indigo safely.

## Step 1 — Understand the request

Translate the request into one or more categories:

- code change;
- scene change;
- environment creation;
- gameplay change;
- cutscene/story change;
- UI change;
- asset/prefab change;
- bug fix;
- optimization.

Identify the exact scene/system involved.

## Step 2 — Classify ownership

Determine whether the relevant code is:

- Eyes of Horror foundation;
- Indigo custom;
- new feature.

This determines how aggressively the agent may modify it.

## Step 3 — Search before creating

Search for existing implementations before writing new code.

Search by:
- class name;
- method name;
- serialized field;
- GameObject/component name;
- prefab name;
- scene name;
- event/UnityEvent usage.

## Step 4 — Inspect dependencies

For code:
- inspect callers and consumers;
- inspect public/serialized fields;
- inspect related components.

For scenes:
- inspect hierarchy;
- inspect attached scripts;
- inspect references;
- inspect triggers and events.

## Step 5 — Choose the smallest safe implementation

Priority:

```text
Reuse existing behavior
        ↓
Configure existing behavior
        ↓
Extend existing system
        ↓
Create a small new component
        ↓
Modify foundational system
        ↓
Replace system
```

The last two require stronger justification.

## Step 6 — Implement

Make focused changes.

Avoid unrelated cleanup/refactoring during a feature task.

## Step 7 — Verify

At minimum:
- inspect changed code;
- check references;
- check obvious compile/API issues;
- inspect changed scene configuration.

When Unity Editor is available:
- open the affected scene;
- allow compilation;
- inspect Console;
- test the relevant behavior;
- save the scene if appropriate.

## Step 8 — Report

Report:

```text
Changed:
- ...

Reused:
- ...

Verified:
- ...

Not verified:
- ...

Potential follow-up:
- ...
```

Never claim a runtime test was performed when the Unity Editor was not actually run.

## Environment-agent workflow (10-Step Protocol)

When creating or expanding an environment, follow this strict 10-step protocol:

```text
1. Understand Request & Inspect Scene Context
        ↓
2. Inspect Existing Assets & Prefabs
        ↓
3. Verify Player Scale & Boundaries
        ↓
4. Create Isolated Root Environment GameObject
        ↓
5. Build Modular Geometry with Physics Colliders
        ↓
6. Assign Layer Mask for NavMesh Baking (Layer 15)
        ↓
7. Bake & Validate NavMesh Integration
        ↓
8. Place Transform-Only Patrol Waypoints (No WayPoints.cs)
        ↓
9. Integrate Triggers, Doors & Cutscene Points
        ↓
10. Verify Incremental Steps & Save Scene
```

### Protocol Guidelines:

1. **Step 1 — Understand & Inspect:** Identify active scene name, root GameObjects, player position, camera setup, and existing triggers before modifying the scene.
2. **Step 2 — Asset Inspection:** Search project for reusable environment prefabs before generating primitive geometry.
3. **Step 3 — Scale & Bounds:** Check player height ($1.8\text{m}$), radius, and doorway clearance ($>1.2\text{m}$).
4. **Step 4 — Environment Container:** Create a single root container object (e.g. `AI_Test_Environment`) at `(0, 0, 0)`. All new environment geometry MUST be parented under this object.
5. **Step 5 — Modular Geometry:** Construct floors, walls, and structures. Ensure all solid objects have valid `Collider` components.
6. **Step 6 — Layer Mask Assignment:** Assign walkable floors/surfaces to the layer mask targeted by the scene's `NavMeshSurface` (Layer 15 in `Sleep_Paralysis.unity`). Geometry on other layers will be ignored during bakes.
7. **Step 7 — NavMesh Integration:** Trigger `NavMeshSurface.BuildNavMesh()`. Sample NavMesh at ground level ($Y \approx 0.05\text{m}$) to confirm walkable surface.
8. **Step 8 — Transform-Only Waypoints:** Place patrol points as plain `Transform` objects (`Point_01`, `Point_02`, etc.) inside the environment hierarchy. **Do NOT** attach `WayPoints.cs` component (to prevent `FindObjectOfType<WayPoints>()` conflicts).
9. **Step 9 — Triggers & Events:** Connect interactions, doors, `CutsceneTrigger`, or `SceneTransitionTrigger` components using existing Tier B controllers.
10. **Step 10 — Incremental Verification:** Verify scene compilation, confirm zero modifications to existing objects outside your root container, save scene, and report results.
11. **Step 11 — Mandatory Storyline Protocol (Part-by-Part & User Interview):**
    - Immediately after creating or generating any new level scene:
    - **You must proactively interview the user about the storyline** using the 7 key design questions from `Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md` (Premise, Player Character, Main Ghost, Bagian 1 Prologue & Monologue, Environmental Trigger, First Objective, Transition Obstacle).
    - Create/update `Assets/CUSTOM/Story/Story_<SceneName>.md` following the 4-part flow (Bagian 1: Prologue -> Bagian 2: First Contact -> Bagian 3: Lore & Puzzles -> Bagian 4: Main Ghost & Exit Door).

### Incremental Verification Principle:

Always verify changes incrementally after each phase (Geometry -> Layer -> NavMesh -> Waypoint Transforms -> AI Integration). Never execute all phases simultaneously without intermediate validation.

## Important principle

The agent is an engineer working inside an existing game, not a greenfield generator.

Preserve working behavior first. Improve architecture only when the task requires it.
