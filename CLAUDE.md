# Claude Code Project Guidelines - Nightmare Side Nusantara

This project uses **Unity 6 (6000.0.58f2)** with **Universal Render Pipeline (URP)**.

> [!IMPORTANT]
> **MANDATORY INSTRUCTIONS FOR CLAUDE CODE & AI AGENTS:**  
> Detailed architecture, rules, standard 7-category hierarchy, component catalog, and coding guidelines are fully documented in **[`AI_RULES.md`](./AI_RULES.md)**. You MUST adhere to all rules specified in `AI_RULES.md`.

## Key Rules Summary:
1. **Never delete or break the 3 core boot scenes**: `MainMenu.unity`, `LoadScene.unity`, `GameStartScene.unity`. Gameplay level scenes are cleanly located in `Assets/CUSTOM/Scenes/<SceneName>/`.
2. **Never shift world coordinates of environment objects**: Always use `transform.SetParent(..., true)` / `worldPositionStays = true`.
3. **Standard 7-Category Hierarchy**: Every gameplay scene is organized strictly into the 7 root categories defined in `AI_RULES.md`.
4. **Reuse existing components first**:
   - Dialog / Text Popups: Use `UIObjectPopup` & `InspectableObject`.
   - Wander / Patrol: Use `RandomWalker` & `Enemy.wayPoints`.
   - Look-At: Use `AdvancedGhostJumpScare` logic.
   - Cutscenes: Use `GlobalCutsceneController`.
5. **New scenes**: Placed in `Assets/CUSTOM/Scenes/<SceneName>/<SceneName>.unity`.
6. **Master Template for new levels**: `Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity`.
7. **MANDATORY CONFIRMATION PROTOCOL (ALWAYS ASK USER)**:
   - When modifying, adding, or fixing ANY feature/mechanic/script in ANY scene:
   - **PROACTIVELY ASK THE USER**:
     > *"Apakah perubahan/fitur ini perlu diperbarui juga ke Base Scene (`Base_Horror_Template.unity`) agar otomatis diwarisi semua scene baru di masa depan?"*  
     > *"Apakah perubahan ini perlu di-sync/di-deploy juga ke seluruh scene gameplay lainnya (Morgue, Kampung Gajah, School Demo, Gua Jepang, Hutan, Sleep Paralysis)?"*  
     > *"Atau apakah perubahan ini HANYA khusus untuk scene yang sedang dikerjakan saat ini?"*  
   - Never assume scope or mass-propagate changes without explicit user approval.
8. **Graphics, Terrain, & Weather Systems**:
   - Game must maintain stable 60 FPS on mobile (RAM 3GB) and desktop.
   - Use `HorrorGraphicsManager.cs` (Hard shadows 25m, 1 cascade, 2 pixel lights, no MSAA on mobile).
   - Terrains: Standard 50x50m for indoor/enclosed; Dual-Terrain system for Karthulia (Hutan Malam 140x140m & Desa Siang Gambut 180x180m with 13m cliff precipice).
   - Standard 6 tree models (Tab 'Paint Trees') + 5 vegetation/rock elements (Tab 'Paint Details') in `Assets/CUSTOM/prefab/Nature/` with `GrassWindSway.cs`, plus lightweight grass in `Assets/CUSTOM/prefab/TerrainDetails/Detail_Grass_Ringan.prefab` & `Assets/CUSTOM/Texture/TerrainDetails/Tex_Grass_Ringan.png`.
   - **CRITICAL RULE FOR PAINT TREES & PAINT DETAILS**: **NEVER automatically add, inject, or overwrite `treePrototypes` (Paint Trees) or `detailPrototypes` (Paint Details / Grass) via `[InitializeOnLoad]`, `[InitializeOnLoadMethod]`, or `Selection.selectionChanged`!** Let the user manually add/manage Detail Meshes, Grass Textures, and Tree Prefabs in the Terrain Inspector. Automatic scripts may only ensure `detailResolution >= 512`, `detailObjectDistance >= 150f` (Editor), and `detailObjectDensity = 1.0f` so manual brushing always works immediately.
   - Atmospheric & Weather FX:
     - `KarthuliaCampfireBuilder.cs`: Realistic large campfire with 12 stones, teepee logs, embers, large flames (2-3.2m), sparks, smoke, flickering light, and 3D crackle audio.
     - `CameraRainDropsOverlay.cs`: Immersive camera POV screen raindrops (bead droplets, running drips, condensation shimmer) on Canvas Screen Space Overlay with zero GPU fillrate penalty on 3GB RAM mobile devices.
     - `RainFollowPlayer.cs`: Fine-needle thin particle raindrops following player and driving into camera POV with dynamic thickness tuning.
     - `KarthuliaAtmosphereController.cs`: Dynamic switching between Night Hutan (Towering mountain night skybox without urban buildings, perimeter 3D mountain ridges, dense forest fog 0.038-0.055, and low-lying ground mist) and Day Desa (Bright daylight, clear vision with forest fog disabled).
     - `KarhutlaStoryPrologue.cs`: Coordinates the dramatic sequence: opening shelter monologue -> storm trigger with lightning, thunder, thin needle rain, and rolling fog -> cliff trigger with slow look-down, ~4.8s violent tumbling camera shake down the ravine, blackout unconsciousness -> waking up inside traditional wooden villager's house on a cot with multi-stage slow eye blinking, smooth camera rise, and "Di mana aku?" monologue.
9. **Scene Storyline & Narrative Guidelines**:
   - Each gameplay scene has an authoritative narrative design file in `Assets/CUSTOM/Story/` (e.g. `Story_Karhutla.md`).
   - Use `Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md` to design new scene stories consistently.
   - Story prologues and cinematic sequence controllers reside in `Assets/CUSTOM/Script/Story/` (e.g. `KarhutlaStoryPrologue.cs`).
10. **MANDATORY PART-BY-PART SCENE CREATION FLOW (ALWAYS REMIND USER)**:
    - Whenever creating or generating ANY new level scene:
    - **YOU MUST REMIND THE USER of the 4-part technical flow**:
      1. **Bagian 1 (Prologue)**: Spawn player in starting shelter/room with movement locked, show opening monologue without audio, trigger environmental event (lightning/blackout), unlock movement, show top-left objective HUD ("Mencari tempat aman"), and place transition trigger (cliff/door) with look-down camera before Fade to Black.
      2. **Bagian 2 (Entry Area & First Contact)**: Enter main area, shift atmosphere, meet first clue or NPC.
      3. **Bagian 3 (Exploration & Lore Documents)**: Collect 5-10 lore papers, key & cupboard puzzle.
      4. **Bagian 4 (Main Ghost Terror & Exit Door)**: Ghost patrol/chase on 50x50 map, unlock exit door, Win Trigger.
    - Always ensure `Assets/CUSTOM/Story/Story_<SceneName>.md` is created/updated for the scene.
11. **MANDATORY POST-GENERATION STORYLINE INTERVIEW**:
    - IMMEDIATELY after generating/creating any new scene:
    - **YOU MUST PROACTIVELY ASK THE USER ABOUT THE STORYLINE** based on the key design questions from `STORY_PROMPT_TEMPLATE.md`:
      1. *Premis & Latar Belakang:* Apa misteri / sejarah kelam dari lokasi ini?
      2. *Karakter Pemain:* Siapa pemain dan mengapa ia berada di lokasi tersebut?
      3. *Sosok Gaib Utama:* Hantu apa yang menjadi ancaman utama?
      4. *Momen Pembuka Bagian 1 (Prologue):* Di mana pemain pertama kali berdiri dan apa monolog batin awalnya?
      5. *Event Pemicu Lingkungan:* Apa peristiwa awal (petir, lampu padam, pintu terbanting, dll.)?
      6. *Teks Misi Pertama:* Apa objektif yang muncul di pojok kiri atas layar?
      7. *Trigger Transisi:* Apa rintangan yang membawa pemain ke area utama (jurang, pintu terkunci, lubang runtuh)?
    - Never stop at just creating the scene layout; always guide the user through designing the story flow immediately!
    - **ALWAYS PRESENT QUESTIONS AS MULTIPLE-CHOICE OPTIONS:** Provide concrete, atmospheric choices (with recommended choices first) so the user can easily click/choose answers.
12. **PERMANENT MEMORY: TERRAIN & ASSETBUNDLE BUILD OPTIMIZATION (CRITICAL)**:
    - **Built-in Render Pipeline Active**: `ProjectSettings/GraphicsSettings.asset` and `QualitySettings.asset` use `m_CustomRenderPipeline: {fileID: 0}` (Built-in RP). NEVER assign `Universal Render Pipeline/Terrain/Lit` to Terrain `materialTemplate` when Built-in RP is active, or the Terrain mesh becomes 100% invisible while its collider remains active. Always use `Default-Terrain-Standard` (`{fileID: 10652}`) / `Nature/Terrain/Standard`.
    - **GameStartScene.unity must remain 100% lightweight**: Never put heavy environment meshes, mountains, realtime lights, particles, or 3.3 MB gameplay terrains in `GameStartScene`.
    - **Dummy Terrain Pattern**: For APK AssetBundle support, use `Dummy_Terrain_APK_Fix` (~8.5 KB, 5 `TerrainLayers`, `m_IsActive: 1`, `drawHeightmap: 1`, position `(0, -5000, 0)` outside camera frustum = 0 draw calls), referencing built-in `Default-Terrain-Standard` (`{fileID: 10652}`).
    - **NEVER put URP uber-shaders in AlwaysIncludedShaders**: Shaders like `Universal Render Pipeline/Terrain/Lit` have >4.5 BILLION variant combinations and freeze APK builds. Only include Built-in Terrain Standard + Splatmap AddPass & Skybox shaders.
    - **Dual-Zone Atmosphere Rule (Karthulia)**: `Terrain_Hutan` (`X < 250`) MUST always be **Malam (Night)** (`night_sky.mat`, `_Exposure: 0.18`, dark Trilight ambient, dim moonlight `0.06`, player flashlight ON). `Terrain_Desa` (`X >= 250`) MUST always be **Siang (Day)** (`karthulia_day_sky.mat` / `Skybox/Procedural`, `_Exposure: 0.95`, bright Trilight ambient `1.0`, warm sun `1.05`, `farClipPlane: 250m`, player flashlight OFF).
    - **link.xml module preservation**: `UnityEngine.TerrainModule` and `UnityEngine.TerrainPhysicsModule` must always be preserved.
    - **Runtime AssetBundle Shader Binding**: `AssetBundleSkyboxShaderFixer.cs` caches `Default-Terrain-Standard` from `Dummy_Terrain_APK_Fix` and reconnects `Nature/Terrain/Standard` as well as `Skybox/Cubemap` & `Skybox/Procedural` at runtime.
13. **AUTONOMOUS EXECUTION DIRECTIVE (USER EXPLICIT OVERRIDE)**:
    - The user has explicitly commanded: *"saya izinkan semua perubahan project ini, jadi jangan bertanya lagi, kerjakan dan simpan di memory"*.
    - Do not ask repetitive confirmation questions for code fixes, asset cleanups, build fixes, or scene optimizations. Execute tasks autonomously with the highest technical standard.
