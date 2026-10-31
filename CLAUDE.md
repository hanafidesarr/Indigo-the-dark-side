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
8. **Graphics & Terrain Optimization**:
   - Game must maintain stable 60 FPS on mobile and desktop.
   - Use `HorrorGraphicsManager.cs` (Hard shadows 25m, 1 cascade, 2 pixel lights, no MSAA on mobile).
   - Terrains must be optimized via `TerrainOptimizer.cs` (Heightmap 129/257, pixel error 5-6, basemap dist 80-90m, tree billboard 30-35m).
