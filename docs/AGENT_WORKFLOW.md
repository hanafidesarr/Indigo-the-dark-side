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

## Environment-agent workflow

When asked to create an environment, use this sequence:

```text
Understand gameplay requirement
        ↓
Inspect existing assets/prefabs
        ↓
Inspect similar scene
        ↓
Inspect player/camera scale
        ↓
Plan room/layout
        ↓
Create/instantiate environment
        ↓
Configure colliders
        ↓
Configure navigation
        ↓
Configure interaction
        ↓
Configure horror triggers/events
        ↓
Check mobile cost
        ↓
Test/save
```

## Important principle

The agent is an engineer working inside an existing game, not a greenfield generator.

Preserve working behavior first. Improve architecture only when the task requires it.
