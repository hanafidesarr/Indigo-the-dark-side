# Indigo — AI Development Documentation

This directory contains the project context used by AI coding/game-development agents.

## Documents

- `PROJECT_ARCHITECTURE.md` — project lineage and ownership boundaries.
- `SYSTEM_MAP.md` — major template and Indigo systems.
- `STORY_AND_SLEEP_PARALYSIS_FLOW.md` — canonical story sequence.
- `SCENE_AND_ENVIRONMENT_GUIDELINES.md` — scene/environment rules.
- `AGENT_WORKFLOW.md` — step-by-step agent operating procedure.
- `CONTROLLED_ENVIRONMENT_TEST.md` — log of controlled Unity tests (Tests 1–7) and architectural insights.

## How to use

`agent.md` is the primary operational contract.

The documents in this directory provide supporting context. An agent should read the relevant document before making a non-trivial change.

## Important limitation

These documents were initially generated from the supplied script/scene archive and known Indigo project context. The actual Unity Editor project remains the authority for Inspector references, prefab wiring, scene hierarchy, asset assignments, and runtime behavior.

Update these documents when an architectural decision becomes established in the project.
