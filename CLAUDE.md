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
