# Project setup

## Requirements

- Unity 6.6 (the exact version is in `ProjectSettings/ProjectVersion.txt`)
- Git LFS, for textures, audio and models
- The .NET SDK 10, to build this documentation

## First run

1. Clone the repository with `git lfs clone`.
2. Open the project in Unity. The first import takes about 20 minutes.
3. Open `Scenes/Bootstrap.unity` and press **Play**. The bootstrap scene registers the global services and loads
   the starting zone.

> [!TIP]
> Hold **Shift** while pressing Play to skip the intro and start at the last shrine you rested at.

## Debug shortcuts

| Key | Action |
| --- | --- |
| `F1` | Toggle the debug overlay |
| `F2` | Refill the lantern |
| `F3` | Toggle god mode (the player's <xref:Lanternfall.Combat.Health> ignores damage) |
| `F5` / `F9` | Quick save / quick load to slot 1 |
