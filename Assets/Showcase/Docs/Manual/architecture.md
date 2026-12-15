# Architecture

Lanternfall's code is split into three assemblies, each depending only on the ones above it:

```
Lanternfall.Core        interfaces, events, services
  └ Lanternfall.Gameplay   player, combat, items, AI
      └ Lanternfall.World     zones, shrines, saving
```

## Talking between systems

Systems don't reference each other directly. They communicate in three ways:

1. **Interfaces** from `Lanternfall.Core`. A sword doesn't know what it hits; it looks for an
   <xref:Lanternfall.IDamageable> on the collider. Doors, chests and shrines all implement
   <xref:Lanternfall.IInteractable>.
2. **Global events** in <xref:Lanternfall.GameEvents>, for things that many listeners care about, such as the
   player dying or entering a zone.
3. **Services** from <xref:Lanternfall.Services>, only for session-wide systems such as
   <xref:Lanternfall.World.SaveSystem>.

> [!NOTE]
> If you find yourself adding a reference from `Lanternfall.Gameplay` to `Lanternfall.World`, add an interface to
> `Lanternfall.Core` instead.

## Scenes

The `Bootstrap` scene stays loaded for the whole session. Zones are loaded additively on top of it by the
<xref:Lanternfall.World.ZoneLoader>; see [Adding zones](Content/adding-zones.md).
