# Lanternfall developer documentation

Welcome to the technical documentation for **Lanternfall**, a co-op action adventure set in the Hollow, where the
light of your lantern is all that keeps the shadows back.

This site is generated from the game's source code and the pages in `Assets/Showcase/Docs`, and is rebuilt on every
push to `main`.

## Where to start

- New to the project? Read [Project setup](Manual/getting-started.md) and [Architecture](Manual/architecture.md).
- Working on a system? See the [Systems](Manual/Systems/index.md) pages: combat, the lantern, enemy AI and saving.
- Adding content? [Adding items](Manual/Content/adding-items.md) and [Adding zones](Manual/Content/adding-zones.md)
  walk through it step by step.
- Looking for a class? Browse the [API reference](xref:Lanternfall), or search from the top bar.

## Assemblies

| Assembly | Namespaces | Contains |
| --- | --- | --- |
| `Lanternfall.Core` | <xref:Lanternfall> | Interfaces and events shared by every system. References nothing. |
| `Lanternfall.Gameplay` | <xref:Lanternfall.Combat>, <xref:Lanternfall.Items>, <xref:Lanternfall.Player>, <xref:Lanternfall.AI> | The player, enemies, combat and items. |
| `Lanternfall.World` | <xref:Lanternfall.World> | Zones, shrines and saving. |
