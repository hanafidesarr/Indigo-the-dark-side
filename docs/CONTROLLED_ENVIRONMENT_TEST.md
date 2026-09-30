# Indigo — Controlled Environment & System Tests

## Overview

This document records the results, methodology, and architectural learnings from the controlled Unity Editor tests conducted in `Assets/HorrorEyes/HE Project/Scenes/Sleep_Paralysis.unity`.

These tests established the safe incremental workflow for AI agents building environments, configuring navigation, placing waypoints, and inspecting enemy AI dependencies in Indigo.

---

## Test History & Results

### Test 1 — Project Read-Only Audit & System Mapping

- **Objective:** Analyze the project architecture, file structure, Tier classification (Tier A Eyes of Horror template vs Tier B Indigo custom), story flow, and critical dependencies without modifying any files.
- **Key Findings:**
  - Classified Tier A foundational template systems (`PlayerController`, `Enemy`, `WayPoints`, `GameControll`, `Interact`, `Door`, etc.).
  - Classified Tier B custom Indigo systems (`GlobalCutsceneController`, `CutsceneTrigger`, `SceneTransitionTrigger`, `CatMeow`, `GhostFade`, etc.).
  - Identified scene-based dependency patterns where Inspector references bridge template and custom code.
- **Result:** Successfully mapped 13 core architectural questions and produced baseline documentation.

---

### Test 2 — Read-Only Scene Inspection (`Sleep_Paralysis.unity`)

- **Objective:** Perform a complete hierarchy and component audit of the primary active scene before performing any scene modifications.
- **Key Findings:**
  - Scene contains root objects: `---[ SYSTEMS ]---`, `---[ ENVIRONMENT ]---`, `---[ LIGHTING ]---`, `---[ UI ]---`, `---[ STORY / CUTSCENES ]---`.
  - Player spawn point at `(0.12, 0.05, -3.8)`.
  - `NavMeshSurface` component attached to `---[ SYSTEMS ]---/NavMeshSurface`.
  - Scene contains ghost triggers/animators (`GhostBed`, `BedTrigger`, `DoorGhostTrigger`) rather than standard `Enemy.cs` walking enemies.
- **Result:** Established precise spatial boundaries and object hierarchy rules.

---

### Test 3 — Minimal Controlled Scene Modification

- **Objective:** Verify that the AI agent can safely open, modify, and save `Sleep_Paralysis.unity` using Unity Editor APIs without corrupting existing scene data.
- **Action:** Created single empty GameObject `AI_Test_Environment` at root level (`Position: (0,0,0)`, `Rotation: (0,0,0)`, `Scale: (1,1,1)`).
- **Verification:** Verified object existence and transform values via Editor script; confirmed zero modifications to existing GameObjects.
- **Result:** PASSED. Baseline scene modification capability verified.

---

### Test 4 — Environment Geometry Creation

- **Objective:** Create a self-contained 6m x 6m test room under `AI_Test_Environment` using Unity primitives with physics colliders.
- **Hierarchy Created:**
  ```text
  AI_Test_Environment (0, 0, 0)
  ├── Floor (Scale: 6, 0.2, 6 | Pos: 0, -0.1, 0) [BoxCollider]
  ├── Wall_North (Scale: 6, 3, 0.2 | Pos: 0, 1.5, 3) [BoxCollider]
  ├── Wall_South (Scale: 6, 3, 0.2 | Pos: 0, 1.5, -3) [BoxCollider]
  ├── Wall_East (Scale: 0.2, 3, 6 | Pos: 3, 1.5, 0) [BoxCollider]
  └── Wall_West (Scale: 0.2, 3, 6 | Pos: -3, 1.5, 0) [BoxCollider]
  ```
- **Verification:** Verified bounds, colliders, and scale. No existing scene elements were affected.
- **Result:** PASSED. Self-contained environment geometry successfully constructed.

---

### Test 5 — Navigation Integration Test

- **Objective:** Connect `AI_Test_Environment` to the existing scene `NavMeshSurface` without creating a duplicate surface or modifying system code.
- **Inspection Findings:**
  - Active `NavMeshSurface` settings: `m_CollectObjects: 0` (`All`), `m_UseGeometry: 1` (`PhysicsColliders`), `m_LayerMask: 32768` (Layer 15).
  - Geometry on default layers was ignored during bakes because `NavMeshSurface` restricted inclusion to Layer 15.
- **Action:**
  1. Set `Floor` layer to Layer 15 (`LayerMask.NameToLayer("Layer 15")` / index 15).
  2. Executed `NavMeshSurface.BuildNavMesh()` via Unity batchmode.
- **Verification:** Sampled NavMesh positions across test room. Confirmed room floor center `(0, 0, 0)` snapped to valid walkable NavMesh at `Y = 0.05m`. Walls correctly carved non-walkable boundaries.
- **Result:** PASSED. Environment successfully integrated with existing NavMesh system.

---

### Test 6 — WayPoint Spatial Layout Test

- **Objective:** Create patrol waypoint transforms inside `AI_Test_Environment` while preserving existing `WayPoints.cs` architecture and preventing component conflicts.
- **Hierarchy Created:**
  ```text
  AI_Test_Environment
  └── TestWayPoints
      ├── Point_01 (-2, 0, -2)
      ├── Point_02 ( 2, 0, -2)
      ├── Point_03 ( 2, 0,  2)
      └── Point_04 (-2, 0,  2)
  ```
- **Action:** Created child transforms placed on the baked NavMesh surface.
- **Safety Precaution:** Intentionally omitted `WayPoints.cs` component from `TestWayPoints` container to avoid `FindObjectOfType<WayPoints>()` conflicts with existing scene waypoint systems.
- **Result:** PASSED. Waypoint positions validated on NavMesh without system interference.

---

### Test 7 — Enemy AI Preflight Architecture Inspection

- **Objective:** Inspect existing Enemy prefabs (`MonsterCannibal.prefab`, `DeadWoman.prefab`) and `Enemy.cs` script to evaluate requirements for spawning/testing enemies in new environments.
- **Key Findings:**
  1. **Single `WayPoints` Container Constraint:** `Enemy.cs` calls `FindObjectOfType<WayPoints>()` in `Awake()`. It caches the first `WayPoints` component found in the scene and uses its child transforms as patrol points. Placing multiple `WayPoints` components in a single scene leads to non-deterministic enemy pathing.
  2. **`GameControll.cs` Auto-Disable Logic:** `GameControll.Awake()` iterates all `Enemy` objects in the scene and calls `gameObject.SetActive(false)` unless the enemy is explicitly registered in `m_enemyModes`. Unregistered test enemies placed in a scene are immediately deactivated on play.
  3. **NavMesh Dependency:** `Enemy.cs` requires `NavMeshAgent` on an active NavMesh at startup. Spawning an enemy outside the NavMesh causes `NavMeshAgent` initialization failures.
- **Result:** Established mandatory enemy safety rules and single-container waypoint architectural guidelines.

---

## Key Architectural Insights Summary

| System | Rule / Constraint | Action Required for Agents |
|---|---|---|
| **WayPoints** | `Enemy.cs` uses `FindObjectOfType<WayPoints>()` | **Never** add a second `WayPoints` component to a scene. Use plain `Transform` objects for room waypoints, or append child transforms to the scene's single `WayPoints` container. |
| **Enemy AI** | `GameControll.cs` auto-disables unregistered `Enemy` GameObjects at startup | **Never** place standalone `Enemy` prefabs in scenes without updating `GameControll.m_enemyModes`. |
| **NavMesh Baking** | `NavMeshSurface` filters by Layer Mask (Layer 15 in `Sleep_Paralysis.unity`) | **Always** assign walkable environment geometry to the configured NavMesh layer (Layer 15) before triggering a bake. |
| **Geometry** | `PhysicsColliders` are required for NavMesh generation | **Always** ensure floor and obstacle objects have valid `Collider` components attached. |
