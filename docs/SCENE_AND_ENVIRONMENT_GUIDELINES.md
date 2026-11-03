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

## Terrain & Nature Guidelines (100x100m)

1. **Outdoor Forest Standards:**
   - Outdoor forest scenes (*Karthulia, Kampung Gajah, Hutan*) use **100x100m Terrain** centered at `X: -50, Y: -0.05, Z: -50`.
   - Indoor or enclosed scenes use **50x50m Terrain** at `X: -25, Y: -0.05, Z: -25`.
2. **Mandatory Optimization:**
   - `heightmapResolution = 129`
   - `pixelError = 5.0 - 6.0`
   - `basemapDistance = 80m - 85m`
   - `treeBillboardDistance = 30m - 35m`
   - `treeDistance = 100m`
   - `shadowCastingMode = Off`
3. **Standard Nature Assets & Terrain Palette (`Assets/CUSTOM/prefab/Nature/`):**
   - **Tab 'Paint Trees' (`TreePrototype[]`)**:
     1. `Pohon_1_Beringin_Tinggi_Lebat` (Tall banyan, dense foliage & aerial roots)
     2. `Pohon_2_Sedang_Rimba` (Medium forest tree, ~3m)
     3. `Pohon_3_Rendah_Semai` (Low sapling tree, ~0.65m)
     4. `Pohon_4_Tinggi_Mati_Ranting` (Tall dead tree, ~9.8m, bare crooked branches)
     5. `Pohon_5_Tinggi_Hangus_Terbakar` (Tall dead tree, ~8.8m, charred black from wildfire)
     6. `Pohon_6_Tumbang_Tergeletak` (Fallen dead log, ~6.8m horizontal on ground)
   - **Tab 'Paint Details' (`DetailPrototype[]`)**:
     1. `Semak_1_Rimbun` (Dense leafy bush)
     2. `Ranting_2_Gugur_Tanah` (Fallen twigs / branches on ground)
     3. `Rumput_3_Bergoyang` (Waving grass clump with `GrassWindSway.cs`)
     4. `Bunga_4_Hutan_Liar` (Wild forest blossoms)
     5. `Batu_5_Kecil_Hutan` (Small forest rocks / pebbles)
   - **Editor Menu Shortcuts**:
     - `Horror Tools -> Nature -> Clear All Trees from Terrain & Scene`: Wipes all tree instances from terrain and deletes hierarchy foliage objects.
     - `Horror Tools -> Nature -> Force Inject Nature Palette into All Terrains`: Rebuilds all 11 prefabs with lush foliage cards and injects them to all terrain palettes.
     - `Horror Tools -> Nature -> Fix All Pink Materials (Restore Standard Shader)`: Restores Built-in Standard shader across all nature materials.
     - `Horror Tools -> Nature -> Register 6 Trees & 5 Details to Active Terrain Palette`: Registers the palettes directly into active scene Terrain.
     - `Horror Tools -> Nature -> Build Nature & Populate Karthulia 100x100`: Complete build & organic population.
     - Auto-registered on scene reload/compilation for `Karthulia`.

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

## Part-by-Part Gameplay & Story Flow

When designing or generating any gameplay scene, structure the experience into 4 discrete parts:
1. **Bagian 1 (Prologue)**: Spawn player in an introductory shelter/room with movement locked; display silent monologue text; trigger an environmental event (lightning flash/blackout); unlock movement; activate top-left objective HUD (`[!] Mencari Tempat Aman`); place a transition trigger (cliff/door) with look-down camera animation before Fade to Black.
2. **Bagian 2 (Entry Area & First Contact)**: Player arrives in main area; shift atmosphere; encounter first NPC or clue.
3. **Bagian 3 (Exploration & Lore Documents)**: Collecting 5–10 lore papers revealing past tragedy; key & cupboard inspection puzzles.
4. **Bagian 4 (Main Ghost Terror & Exit Door)**: Ghost patrol/chase on 50x50 map; unlock exit door; trigger finish.

Store the scene narrative document at `Assets/CUSTOM/Story/Story_<SceneName>.md`.
