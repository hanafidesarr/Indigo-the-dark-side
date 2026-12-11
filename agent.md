# NIGHTMARE SIDE NUSANTARA — AI AGENT DEVELOPMENT CONTRACT

## 1. Project Identity

- **Project:** Nightmare Side Nusantara
- **Engine:** Unity 6 (`6000.0.58f2`), **Built-in Render Pipeline** (`m_CustomRenderPipeline: {fileID: 0}`). Do NOT use URP shaders/materials (`Universal Render Pipeline/*`) as they result in pink materials or multi-billion variant compile freezes.
- **Genre:** Indonesian urban horror / survival horror
- **Primary target:** Mobile (Android / iOS) & Desktop (PC / Mac)
- **Project origin:** The project is based on the purchased **Eyes of Horror - Mobile Game Template** from the Unity Asset Store, extended with custom Indonesian horror systems in `Assets/CUSTOM/`.
- **Important:** Nightmare Side Nusantara is an existing production game project with working template systems plus custom systems. It is **not** a greenfield Unity project.
- **Autonomous Execution Mandate:** The user has explicitly commanded: *"saya izinkan semua perubahan project ini, jadi jangan bertanya lagi, kerjakan dan simpan di memory"*. Execute fixes, optimizations, and cleanups autonomously without asking repetitive confirmation questions. Keep changes focused strictly on the requested scene/object.
- **Consultative Multiple-Choice Protocol (Wajib):** Kapan pun AI membutuhkan konfirmasi desain, klarifikasi kebutuhan, atau ingin menawarkan ide/rekomendasi baru yang bagus kepada user, **WAJIB ajukan pertanyaan dalam format pilihan ganda terstruktur** dengan opsi **(Rekomendasi)** di urutan pertama, sehingga user dapat langsung memilih angka/opsi dengan cepat tanpa harus mengetik panjang. Begitu user memilih opsi, langsung eksekusi tanpa bertanya ulang.
- **Standar Menu Unity Editor (`Horror Tools/` — Wajib):** Seluruh tool & menu custom Unity Editor (`[MenuItem]`) **WAJIB** ditempatkan di bawah **1 top-level menu tunggal `Horror Tools/`** yang rapi berdasarkan kategori:
  - `Horror Tools/Build/` (AssetBundle, APK, Build All, Mobile Terrain Fix)
  - `Horror Tools/Ads/` (Toggle Iklan / Test Mode)
  - `Horror Tools/Scene/` (Horror Scene Creator, Base Template, Upgrade Scenes)
  - `Horror Tools/UI/` (Modern Horror HUD, Bake Canvas, Theme, Language Modal, Auto-Translate)
  - `Horror Tools/Fitur/` (Spawner 1-klik seluruh fitur reusable dari `docs/fitur/`: `A. UI, Dialog & Interaksi/`, `B. Cutscene, Trigger & Transisi/`, `C. Horor, AI & Lingkungan/`)
  - `Horror Tools/Storyline/` (Setup Story / Opening HT / NPC Prefab)
  - `Horror Tools/Utility/` (Audit Performance, Fix Pink Materials, Ground Snap)
  - **DILARANG** membuat top-level menu baru di luar `Horror Tools/` (kecuali menu klik-kanan Hierarchy `GameObject/Nightmare Side/...`).
  - **Hanya untuk Fitur Reusable (Wajib):** **JANGAN** membuat `[MenuItem]` / tab menu Unity Editor untuk perbaikan satu kali (*one-off fix*) atau penyesuaian yang bisa otomatis berjalan di runtime (misal lewat `[RuntimeInitializeOnLoadMethod]` seperti `ResponsiveCanvasAutoFix.cs`). Menu di `Horror Tools/` hanya boleh dibuat jika benar-benar fitur yang akan dipakai berulang kali di banyak scene/level (seperti spawner objek yang perlu digeser di Scene View). Script *one-off* yang sudah selesai dipakai tidak boleh meninggalkan `[MenuItem]` menumpuk di menu bar.
- **Sumber Aset & Master Asset Library (`Axeonsoft_AssetLibrary` — Wajib):** Setiap kali ada instruksi untuk menambah objek, props, bangunan, karakter, atau audio ke dalam game, **WAJIB periksa aset lokal terlebih dahulu** sebelum mencari aset eksternal atau membuat mesh baru:
  1. Cek aset eksisting di dalam project (`Assets/CUSTOM/` & `Assets/HorrorEyes/`).
  2. Cek gudang aset pusat di `/Users/hanafidesar/Axeonsoft_AssetLibrary/` (baca katalognya di `/Users/hanafidesar/Axeonsoft_AssetLibrary/CATALOG_&_LICENSES.md`).
  3. Jika aset tersedia di `Axeonsoft_AssetLibrary`, lakukan **copy selektif dari folder `GameReady/`** ke project (jangan di-symlink dan jangan import mentah folder `_Raw/`).

Before making changes, read the relevant documents in `docs/` and inspect the actual Unity scene/prefab/script references involved in the requested change.

---

## 2. Source-of-Truth Documents

Use these documents as project context:

- `docs/PROJECT_ARCHITECTURE.md` — high-level architecture and ownership boundaries.
- `docs/SYSTEM_MAP.md` — important systems and their relationships.
- `docs/STORY_AND_SLEEP_PARALYSIS_FLOW.md` — canonical story/cutscene flow.
- `docs/SCENE_AND_ENVIRONMENT_GUIDELINES.md` — rules for creating/modifying environments and scenes.
- `docs/AGENT_WORKFLOW.md` — required workflow for investigating, modifying, and verifying changes.
- `Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md` — questionnaire and reusable AI prompt template for generating scene storylines.
- `Assets/CUSTOM/Story/Story_Karhutla.md` — canonical storyline and sequence beats for Karhutla.

If the actual Unity project conflicts with a document, **the actual project state is authoritative**. Update the relevant documentation after confirming the new behavior.

---

## 3. Three-Tier Code Ownership

### Tier A — Eyes of Horror foundational systems

Located primarily under:

`Assets/HorrorEyes/HE Project/Scripts/`

Examples include:

- `PlayerController`
- `Enemy`
- `EnemyCall`
- `EnemyInteractPoint`
- `EnemyModes`
- `EnemyReactionTrigger`
- `GameControll`
- `GameEndTrigger`
- `ItemsSpawner`
- `LevelsSetup`
- `SceneLoader`
- `WayPoints`
- `Interact`
- `InteractObject`
- `Door`
- `AutomaticDoor`
- `DoorTrigger`
- `Inventory`
- `Item`
- `Videcam`
- mobile controller scripts

**Default rule:** do not rewrite, replace, rename, or broadly refactor these systems.

Before modifying a Tier A system:
1. Identify why the existing behavior is insufficient.
2. Search for all consumers/references.
3. Inspect relevant prefabs and scenes.
4. Determine whether an Indigo custom extension can solve the problem without modifying Tier A.
5. If a Tier A change is still necessary, keep the smallest possible change and preserve serialized fields/public APIs whenever possible.

### Tier B — Indigo custom systems

Located primarily under:

`Assets/CUSTOM/`

These are the project's custom additions and orchestration layer. Examples:

- `GlobalCutsceneController`
- `CutsceneTrigger`
- `CutsceneAutoStart`
- `SceneTransitionTrigger`
- `EventStartStopTrigger`
- `AdvancedGhostJumpScare`
- `GhostFade`
- `GhostFade2D`
- `CameraShake`
- `LanternFlicker`
- `InspectableObject`
- `PlayerInteract`
- `UIObjectPopup`
- `TargetDetector`
- `RandomWalker`
- `CatMeow`
- `KarhutlaStoryPrologue`
- `CliffFallTrigger`
- advertising/reward scripts
- navigation helper scripts

Prefer extending/reusing these systems when the requested feature fits their responsibility.

### Tier C — New features

New code is allowed when existing systems cannot reasonably support the requirement.

New systems must:
- have a single clear responsibility;
- reuse existing systems where practical;
- avoid duplicating functionality already present in Tier A or Tier B;
- follow the existing project's conventions;
- preserve Unity Inspector/serialized references;
- be documented when they become an architectural dependency.

---

## 4. Critical Safety Rules

### Never casually break serialized references

Do not rename or remove fields used by Unity serialization, especially public fields and `[SerializeField]` fields.

If a field must be renamed, prefer:

```csharp
[FormerlySerializedAs("oldFieldName")]
```

Only do this after checking the actual field and references.

### Do not create duplicate systems

Before creating a new manager/controller/system, search the project for an existing implementation.

Examples:
- Do not create another cutscene manager if `GlobalCutsceneController` can perform the job.
- Do not create another scene transition system if `SceneTransitionTrigger` already owns that behavior.
- Do not replace `WayPoints`/`NavMeshAgent` behavior with a new navigation framework without an explicit requirement.
- Do not create another interaction framework when the Eyes of Horror interaction system already handles the required interaction.

### Do not assume a script is unused

A script may be referenced only by:
- a prefab;
- a scene component;
- a UnityEvent in the Inspector;
- an Animator event;
- a serialized field;
- a ScriptableObject;
- another object configured in the Editor.

Search the project and inspect Unity references before deleting or replacing anything.

### Do not reorganize folders casually

Folder structure can be referenced by humans, tooling, documentation, and Unity assets. Avoid large-scale moves unless explicitly requested.

### WAYPOINT / ENEMY SAFETY RULE

1. **Single `WayPoints` Component Limitation:** `Enemy.cs` locates its patrol container using `FindObjectOfType<WayPoints>()`. Never place multiple GameObjects with `WayPoints.cs` attached in a single scene, as this creates non-deterministic binding across arbitrary areas. All patrol points in a scene must be child transforms of the single scene-wide `WayPoints` container object.
2. **Environment vs Enemy System Separation:** Separate environment creation from enemy integration. When building new rooms or level areas, place patrol locations as standard `Transform` children (`Point_01`, `Point_02`, etc.) inside the environment container. Do NOT attach `WayPoints.cs` to room containers.
3. **Enemy Auto-Disable in `GameControll`:** Do NOT place or spawn `Enemy` prefabs during room/environment construction. `GameControll.Awake()` automatically deactivates all scene `Enemy` GameObjects unless registered in `GameControll.m_enemyModes`. Enemy integration must be a separate, explicit task.
4. **NavMesh Layer Mask Assignment:** Always assign environment walkable geometry to the layer mask expected by the scene's `NavMeshSurface` (e.g., Layer 15 in `Sleep_Paralysis.unity`) before triggering a NavMesh bake.

---

## 5. Unity Scene Safety

Before changing a scene:

1. Identify the scene and its role in the story.
2. Inspect existing root objects and important child objects.
3. Identify Player, Camera, UI, lighting, navigation, triggers, spawn points, and gameplay objects.
4. Identify scripts attached to relevant objects.
5. Preserve existing references.
6. Make the smallest change that satisfies the request.
7. Save the scene only after the configuration is coherent.
8. Check Unity Console/errors after the change when the environment allows it.

Do not blindly rebuild a scene because it appears visually simple.

---

## 6. Environment Creation Rules

When asked to create an environment/level:

### First inspect

- available prefabs/assets;
- existing scenes with similar environments;
- existing materials and lighting conventions;
- player scale and movement constraints;
- interaction layers/tags;
- navigation setup;
- waypoint conventions;
- existing horror triggers/events.

### Then build

Prefer existing assets and prefabs.

The environment should consider:

- player spawn;
- walkable space;
- colliders;
- navigation/NavMesh where required;
- enemy movement/waypoints where required;
- interaction points;
- doors and triggers;
- horror-event trigger locations;
- camera visibility and player readability;
- mobile performance.

### Do not

- generate a generic collection of cubes when project assets already exist;
- replace the project's navigation system unnecessarily;
- add expensive real-time effects without considering mobile performance;
- add random gameplay objects without a gameplay purpose;
- change existing prefab behavior globally when a local scene override is sufficient.

---

## 7. Cutscene Rules

`GlobalCutsceneController` is the central custom cutscene controller.

It already supports concepts including:
- player locking;
- mobile controller hiding;
- camera control;
- camera restoration;
- fade;
- cutscene text/typewriter;
- audio playback/fade;
- object show/hide;
- blink;
- camera look-at behavior;
- post-cutscene player spawn;
- spawn transition/fade.

When adding a cutscene:

1. Check whether `GlobalCutsceneController` can express it with existing `CutsceneStep` behavior.
2. Reuse `CutsceneTrigger` for player-entered triggers where appropriate.
3. Reuse `CutsceneAutoStart` for position/transition-dependent automatic starts where appropriate.
4. Extend the existing controller only when a required behavior genuinely cannot be represented.
5. Do not create a second global cutscene architecture.

---

## 8. Story & Scene Architecture Rules

Nightmare Side Nusantara is an episodic Indonesian horror anthology. Each episode/level is stored in its isolated folder under `Assets/CUSTOM/Scenes/<SceneName>/`:
- **Karthulia / Karhutla:** Wildfire peatland mystery, storm prologue, tumbling cliff fall, dual-terrain transition, and traditional wooden village.
- **Kampung Gajah:** Abandoned theme park ruins, overgrown foliage, and spirit sightings.
- **School Demo:** Haunted abandoned Indonesian school, dark classrooms, and ghost girl encounters.
- **Gua Jepang:** Dark historical cave complex, bunker corridors, and military apparition lore.
- **Morgue:** Clinical horror, autopsy tables, and refrigerated body vaults.
- **Sleep Paralysis (Legacy Base):** The original indoor nightmare bedroom experience.

### Canonical 4-Part Level Workflow
When implementing or modifying levels, adhere to the 4-part structure:
1. **Bagian 1 (Prologue):** Opening shelter/monologue, environmental trigger event (lightning/blackout), player controls unlock, objective HUD update, and transition trigger (cliff/door).
2. **Bagian 2 (Entry Area & First Contact):** Entry into main area, atmosphere shift, initial lore clue or NPC contact.
3. **Bagian 3 (Exploration & Lore Documents):** Collecting 5–10 lore papers, key & cupboard puzzle.
4. **Bagian 4 (Main Ghost Terror & Exit Door):** Ghost patrol/chase on 50x50 terrain, unlocking exit gate to trigger Win.

---

## 9. Player / Enemy / Interaction Rules

The purchased template remains the foundation for player, enemy, interaction, inventory, doors, and navigation behavior.

Important existing patterns include:

- `PlayerController` for player behavior;
- `Enemy` and related classes for enemy behavior (`Enemy.cs` expects a single scene-wide `WayPoints` container via `FindObjectOfType<WayPoints>()`);
- `WayPoints` for waypoint-based enemy navigation (must maintain a single root `WayPoints` component per scene holding area sub-transforms);
- `GameControll` for game state and enemy mode management (automatically deactivates unregistered `Enemy` objects at `Awake()`);
- `NavMeshAgent` for enemy movement;
- `Interact` / `InteractObject` for interaction;
- `Door`, `AutomaticDoor`, and `DoorTrigger` for door behavior;
- `Inventory` / `Item` for item handling.

When implementing new gameplay, integrate with these systems instead of creating parallel versions.

---

## 10. Coding Standards

1. Private serialized fields should use `_camelCase` when introducing new fields.
2. Private fields should use `_camelCase`.
3. Public methods/properties/classes use `PascalCase`.
4. Interfaces use `IInterfaceName`.
5. Avoid `GameObject.Find()` and repeated global searches in `Update`, `FixedUpdate`, or `LateUpdate`.
6. Cache frequently used references.
7. Avoid unnecessary allocations in per-frame loops.
8. Use `TryGetComponent` where appropriate.
9. Use `[RequireComponent]` when a same-object dependency is mandatory.
10. Keep responsibilities focused.
11. Add XML documentation to new public methods when the method becomes part of a reusable system/API.

Do not mechanically refactor existing template code just to make it conform to these rules. Preserve working behavior unless the task explicitly requires refactoring.

---

## 11. Agent Decision Protocol

For every non-trivial request, internally answer:

1. What scene/system is being changed?
2. Is it Tier A, Tier B, or Tier C?
3. What existing scripts/prefabs/scenes depend on it?
4. Can the feature be implemented using existing systems?
5. What Inspector/serialized references could be affected?
6. Does the change affect the canonical story flow?
7. Does the change affect mobile performance?
8. How will the result be verified?

If critical information is missing, inspect the project first rather than guessing.

---

## 12. Definition of Done

A task is not complete merely because code compiles.

For a code task:
- compile errors are addressed;
- affected references are considered;
- behavior is consistent with existing systems;
- no unnecessary duplicate system was introduced.

For a scene/environment task:
- objects are correctly placed;
- colliders/navigation are considered;
- required references are assigned;
- triggers/interactions are wired;
- scene flow remains coherent;
- scene is saved;
- Console is checked when possible.

For a story/cutscene task:
- the intended sequence is explicit;
- existing cutscene infrastructure is reused;
- player/camera state is restored correctly;
- transition behavior is checked.

---

## 13. Change Discipline

Prefer small, reversible changes.

Before a significant change, state:
- what will change;
- why it is needed;
- which existing system will be reused;
- what could be affected.

After the change, report:
- files/scenes changed;
- behavior changed;
- verification performed;
- any remaining uncertainty.

Do not claim Unity behavior was verified if Unity Editor was not actually available for verification.

---

## 14. Cross-Platform Graphics & Horror Performance Baseline

### 14.1 Philosophy: "Sedang tapi Ringan" (Balanced, Lightweight & Responsive)
For cross-platform deployment across Mobile (Android/iOS) and Desktop (PC/Mac/Steam), prioritize smooth responsiveness and stable 60 FPS over heavy post-processing effects. Because this is a horror game set in dark indoor environments (abandoned school, hospital, morgue, caves), visual atmosphere depends primarily on darkness, directional flashlight, and audio tension, rather than complex shaders.

### 14.2 Horror Lighting & Shadow Rules
1. **Flashlight Must Cast Shadows:**
   - In horror gameplay, the player's flashlight (`Spot Light`) **must have shadows enabled** (`ShadowQuality.HardOnly` on mobile, `ShadowQuality.All` on desktop).
   - Never disable shadows globally (`shadows: 0`). Disabling shadows causes flashlight beams to penetrate solid walls, doors, and floors, ruining jump scares and revealing monsters prematurely.
2. **Indoor Shadow Distance Capping:**
   - Indoor corridors do not require large shadow draw distances.
   - Cap `QualitySettings.shadowDistance` to **20m - 25m on Mobile** and **40m - 50m on Desktop**.
   - Do not leave shadow distance at default terrain values (e.g. 150m), as this forces the GPU to calculate shadow maps for occluded distant rooms.
3. **Single Shadow Cascade on Mobile:**
   - Set `QualitySettings.shadowCascades = 1` on mobile. Multi-cascade shadows redraw the shadow depth map 2x or 4x per frame, causing severe GPU thermal throttling.
4. **Pixel Light Budgeting:**
   - Keep `QualitySettings.pixelLightCount <= 2` on mobile (Player Flashlight = 1, nearest environment/candle lamp = 1).
   - Static corridor lamps, fluorescent tubes, and room ambience must be baked into Lightmaps or use vertex lighting.

### 14.3 Mobile Fillrate & Memory Optimization
1. **Hardware MSAA Strictly Disabled on Mobile:**
   - Set `QualitySettings.antiAliasing = 0` for mobile tiers.
   - Modern smartphones have high pixel densities (1080p to 1440p). Hardware MSAA (2x/4x) consumes excessive memory bandwidth, generating high heat and battery drain with almost zero perceptible improvement in dark scenes.
2. **Texture Streaming (Mipmaps):**
   - Keep `QualitySettings.streamingMipmapsActive = true` and `streamingMipmapsMemoryBudget = 512`.
   - This prevents out-of-memory (OOM) crashes on low-to-mid range mobile devices with 3GB - 4GB RAM.
3. **Target Frame Rate & VSync:**
   - Always enforce `Application.targetFrameRate = 60` on mobile with `QualitySettings.vSyncCount = 0` to prevent jitter.
   - Set `Screen.sleepTimeout = SleepTimeout.NeverSleep` so the screen does not lock during slow cutscenes or stealth hide moments.
4. **Runtime Controller:**
   - Runtime graphics enforcement is managed by `Assets/CUSTOM/Script/Graphics/HorrorGraphicsManager.cs`.

### 14.4 Terrain 100x100m & Nature Asset Specifications
- **Terrain Sizing Standards:**
  - 50x50m (`X: -25, Y: -0.05, Z: -25`) for enclosed indoor scenes.
  - 100x100m (`X: -50, Y: -0.05, Z: -50`) for outdoor forest levels (*Karthulia, Kampung Gajah, Hutan*).
- **Mandatory Optimization Parameters:** `heightmapResolution = 129`, `pixelError = 5.0 - 6.0`, `basemapDistance = 80m - 85m`, `treeBillboardDistance = 30m - 35m`, `treeDistance = 100m`, `shadowCastingMode = Off`.
- **Standard Nature Collection (`Assets/CUSTOM/prefab/Nature/`):**
  - **Tab 'Paint Trees' (`TreePrototype[]`)**:
    1. `Pohon_1_Beringin_Tinggi_Lebat` (Tall banyan, dense foliage & aerial roots)
    2. `Pohon_2_Sedang_Rimba` (Medium forest tree, ~3m, slightly taller than player)
    3. `Pohon_3_Rendah_Semai` (Low sapling tree, ~0.65m, knee height of player)
    4. `Pohon_4_Tinggi_Mati_Ranting` (Tall dead tree, ~9.8m, bare crooked branches, no leaves)
    5. `Pohon_5_Tinggi_Hangus_Terbakar` (Tall dead tree, ~8.8m, charred black from Karhutla wildfire)
    6. `Pohon_6_Tumbang_Tergeletak` (Fallen dead log, ~6.8m horizontal on ground)
  - **Tab 'Paint Details' (`DetailPrototype[]`)**:
    1. `Semak_1_Rimbun` (Dense leafy bush)
    2. `Ranting_2_Gugur_Tanah` (Fallen twigs / branches on ground)
    3. `Rumput_3_Bergoyang` (Waving grass clump with `GrassWindSway.cs`)
    4. `Bunga_4_Hutan_Liar` (Wild forest blossoms with dual submesh)
    5. `Batu_5_Kecil_Hutan` (Small forest rocks / pebbles)
- **Editor Tooling & Terrain Palette Registration:**
  - `Horror Tools -> Nature -> Register 6 Trees & 5 Details to Active Terrain Palette`: Registers all 6 trees into tab "Paint Trees" and 5 props into tab "Paint Details" of the active scene Terrain so level designers can paint them immediately with native Unity brushes.
  - `Horror Tools -> Nature -> Build Nature & Populate Karthulia 100x100`: Builds/refreshes all 11 models, registers palettes, and scatters foliage organically on 100x100 terrain.
  - Auto-registered on scene reload/compilation for `Karthulia`.

---

## 15. Scene Storyline & Narrative Architecture (`Assets/CUSTOM/Story/`)

Each gameplay scene possesses a dedicated narrative specification document in `Assets/CUSTOM/Story/` establishing lore, objectives, dialogue/monologue, and cinematic sequence beats.

### 15.1 Core Narrative Documents
- **`Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md`**: Master prompt template and 7-item design questionnaire used to author consistent storyline documents for any scene (*Karhutla, Gua Jepang, Kampung Gajah, Morgue, School*).
- **`Assets/CUSTOM/Story/Story_Karhutla.md`**: Canonical narrative and sequence script for Karhutla (*Prolog Badai di Shelter -> Sambaran Petir -> Misi Cari Tempat Aman -> Ujung Jurang & Terjatuh -> Terbangun di Desa Gambut*).

### 15.2 Story Sequence Scripts & Triggers
Located under `Assets/CUSTOM/Script/Story/`:
- **`KarhutlaStoryPrologue.cs`**: Orchestrates monologue subtitles, full-screen lightning flash, controller locking/unlocking, top-left objective HUD (`Text_ObjectiveMisi`), smooth camera look-down towards the abyss, and black fade transitions.
- **`CliffFallTrigger.cs`**: Trigger component attached to cliff edge cube (`Cube_Jurang_Trigger`).
### 15.3 Mandatory Part-by-Part Technical Workflow
When generating or developing any new scene, AI agents and developers must adhere to the discrete 4-part flow:
1. **Bagian 1 (Prologue)**: Player spawns in starting point with locked controls; display silent inner monologue; trigger an environmental threat event (lightning, blackout, door slam); unlock controls; display top-left objective HUD (`[!] Mencari Tempat Aman`); place transition cube trigger (cliff/door) with look-down dramatic camera angle before Fade to Black.
2. **Bagian 2 (Entry Area & First Contact)**: Player arrives in main area; atmosphere changes; meet first NPC or discover first lore clue.
3. **Bagian 3 (Exploration & Lore Documents)**: Collecting 5–10 lore papers revealing past tragedy; key and cupboard puzzles.
4. **Bagian 4 (Main Ghost Terror & Exit Door)**: Ghost patrol/chase sequence across the 50x50 terrain; unlock exit door to finish level.

The editor window `HorrorSceneCreatorWindow.cs` automatically reminds the user of this workflow and generates a starter `Story_<SceneName>.md` document when creating any new level scene.

### 15.4 Mandatory Post-Generation Storyline Interview Protocol
Immediately after generating or creating any new scene, AI agents **must proactively interview the user** to establish the storyline for that scene by asking the 7 canonical questions from `Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md`:
1. *Premis & Latar Belakang:* Apa misteri dan sejarah masa lalu lokasi ini?
2. *Karakter Pemain:* Siapa pemain dan tujuannya di sana?
3. *Sosok Gaib Utama:* Siapa hantu utama yang meneror?
4. *Prolog Bagian 1:* Di mana titik awal pemain berdiri dan apa monolog batin awalnya?
5. *Pemicu Lingkungan:* Apa peristiwa awal (petir, lampu padam, gemuruh, dll.)?
6. *Misi Pertama:* Apa teks objektif pojok kiri atas?
7. *Trigger Transisi:* Apa rintangan yang membawa pemain ke area utama (jurang, pintu darurat, lantai jebol)?

**Note on Format:** Always present these storyline questions to the user as interactive multiple-choice options (with recommended options first) so the user can effortlessly select answers without typing from scratch.

---

## 16. Permanent Memory: Terrain, AssetBundles & Build Performance

### 16.1 Autonomous Execution Mandate
The user has explicitly authorized: *"saya izinkan semua perubahan project ini, jadi jangan bertanya lagi, kerjakan dan simpan di memory"*.
AI agents must act with full engineering ownership: execute fixes, optimizations, and cleanups autonomously without asking repetitive confirmation questions.

### 16.2 GameStartScene, Terrain AssetBundle & Dual-Zone Atmosphere Architecture
1. **Built-in Render Pipeline Active (`m_CustomRenderPipeline: {fileID: 0}`)**:
   - Despite URP packages existing in `Packages/`, the active pipeline in `GraphicsSettings.asset` and `QualitySettings.asset` is **Built-in Render Pipeline**.
   - **NEVER** assign `Universal Render Pipeline/Terrain/Lit` to Terrain `materialTemplate` in Built-in RP — doing so renders the Terrain 100% invisible while `TerrainCollider` remains walkable. Always use `Default-Terrain-Standard` (`{fileID: 10652}`) / `Nature/Terrain/Standard`.
2. **Zero-Overhead Boot Scene (`GameStartScene.unity`)**:
   - Never introduce heavy terrain data (`New Terrain 8.asset`), mountain meshes (`Perimeter_Gunung_Tinggi`), realtime lights, particle systems, or atmosphere controller scripts into `GameStartScene`.
3. **Dummy Terrain Pattern**:
   - Asset: `Assets/CUSTOM/Terrain/Dummy_Terrain_APK_Fix.asset` (~8.5 KB, 33x33 heightmap, 1x1m size, 5 `TerrainLayers` assigned).
   - GameObject: `Dummy_Terrain_APK_Fix` positioned at `(0, -5000, 0)` (outside camera frustum = 0 draw calls), `m_IsActive: 1`, `m_DrawHeightmap: 1`, `m_MaterialTemplate: {fileID: 10652}` (`Default-Terrain-Standard`).
4. **Critical Shader Compilation Rule (Never violate)**:
   - **NEVER** put URP uber-shaders (`Universal Render Pipeline/Terrain/Lit`, `Universal Render Pipeline/Lit`, `SpeedTree8`, etc.) into `AlwaysIncludedShaders` in `ProjectSettings/GraphicsSettings.asset`.
   - Include Built-in Terrain Standard + Splatmap AddPass (`Nature/Terrain/Standard`, `Hidden/TerrainEngine/Splatmap/Standard-AddPass`, `Standard-Base`) and Skybox shaders (`Skybox/Cubemap`, `Skybox/Panoramic`, `Skybox/Procedural`, `Skybox/6 Sided`).
5. **Dual-Zone Atmosphere Rule (Karthulia)**:
   - `Terrain_Hutan` (`X < 250`) MUST always be **Malam (Night)**: `night_sky.mat` with `_Exposure = 0.18f` and `_Tint = (0.18, 0.20, 0.26, 0.5)`, dark Trilight ambient (`0.35f`), dim moonlight (`0.06f`), and player Spot Light flashlight ON (`2.4f`).
   - `Terrain_Desa` (`X >= 250`) MUST always be **Siang (Day)**: `karthulia_day_sky.mat` / runtime `Skybox/Procedural` with `_Exposure = 0.95f`, bright Trilight ambient (`1.0f`), warm sunlight (`1.05f`), camera `farClipPlane = 250f`, and player flashlight OFF (`0f`).
6. **Runtime AssetBundle Reconnection & Code Stripping Protection**:
   - `AssetBundleSkyboxShaderFixer.cs` caches `Default-Terrain-Standard` from `Dummy_Terrain_APK_Fix` at startup and rebinds `Nature/Terrain/Standard`, `Skybox/Cubemap`, and `Skybox/Procedural` when scenes load from AssetBundles.
   - `Assets/link.xml` must always preserve `UnityEngine.TerrainModule` and `UnityEngine.TerrainPhysicsModule`.
7. **Strict Manual Control Rule for Terrain Paint Trees & Paint Details**:
   - **NEVER** automatically add, inject, or overwrite `TerrainData.treePrototypes` (*Paint Trees*) or `TerrainData.detailPrototypes` (*Paint Details / Grass*) in `[InitializeOnLoad]`, `[InitializeOnLoadMethod]`, or `Selection.selectionChanged` callbacks.
   - The user manages Tree Prefabs, Detail Meshes (`Detail_Grass_Ringan.prefab`), and Grass Textures (`Tex_Grass_Ringan.png`) manually in the Terrain Inspector. Background Editor hooks may only ensure `detailResolution >= 512`, `detailObjectDistance >= 150f`, and `detailObjectDensity = 1.0f` without altering the prototype arrays.
