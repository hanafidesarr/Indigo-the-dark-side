# Indigo — Story and Sleep Paralysis Flow

## Canonical flow

The established Indigo sleep-paralysis sequence is:

```text
TRAIN ACCIDENT
      ↓
LIMINAL HOUSE / TRANSITION
      ↓
HOUSE
      ↓
HOSPITAL BED
      ↓
BLINK
      ↓
GHOST
      ↓
OTHER WORLD
```

This is the current canonical reference for future scene/cutscene work.

## Design intent

The sequence should feel like a continuous psychological/horror transition rather than unrelated scenes.

When implementing a new scene, the agent should know:
- where the player came from;
- why the player is entering the scene;
- what state the camera/player is in;
- what trigger starts the next event;
- what transition mechanism is used;
- what state must be restored after a cutscene.

## Cutscene implementation principles

The project already contains a custom `GlobalCutsceneController` with support for camera, fade, text, blink, object visibility, audio, and post-cutscene spawning.

Use this controller before creating new cutscene infrastructure.

## Sleep-paralysis-specific scene work

The supplied archive contains:

- `Assets/HorrorEyes/HE Project/Scenes/Sleep_Paralysis.unity`
- `Assets/CUSTOM/Sleep_paralysis/Script/CatMeow.cs`

The complete visual and Inspector configuration of `Sleep_Paralysis.unity` should be treated as authoritative when working on this sequence.

## Canonical reference versus implementation detail

The story flow above is a design contract. The exact GameObject names, positions, serialized references, audio clips, and visual timing remain scene implementation details and must be inspected before modification.

## Rule for agents

Do not silently alter the canonical sequence while performing an unrelated technical or environment task.

If a requested feature requires changing the sequence, explicitly identify the story-flow change before implementing it.
