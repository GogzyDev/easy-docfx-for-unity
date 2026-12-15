---
uid: lanternfall-combat
---

# Combat

Every hit in Lanternfall is a <xref:Lanternfall.DamageInfo>: an amount, a <xref:Lanternfall.DamageType>, the
attacker and the point of impact.

## How a hit is applied

1. A weapon creates the hit with <xref:Lanternfall.Items.WeaponDefinition.CreateHit*>, which rolls for a critical.
2. The weapon finds an <xref:Lanternfall.IDamageable> on each collider it overlaps and calls
   <xref:Lanternfall.IDamageable.ApplyDamage*>.
3. <xref:Lanternfall.Combat.Health> scales the hit by its <xref:Lanternfall.Combat.Resistances>, subtracts it and
   raises <xref:Lanternfall.GameEvents.DamageDealt>, which drives damage numbers, hit sounds and controller rumble.

## Damage types

| Type | Strong against | Notes |
| --- | --- | --- |
| Physical | Crates, armoured enemies | The default. |
| Fire | Husks, webs | Applies <xref:Lanternfall.Combat.Burning>. |
| Frost | Fast enemies | Applies <xref:Lanternfall.Combat.Chilled>. |
| Shadow | The player | Halved inside lantern light. |
| Radiance | Shadow creatures | Dealt by the [lantern](xref:lanternfall-lantern) and lit shrines. |

## Status effects

Status effects derive from <xref:Lanternfall.Combat.StatusEffect> and are owned by a
<xref:Lanternfall.Combat.StatusEffectHost>. Adding an effect of a type that's already active restarts it.

```csharp
host.Add(new Burning(duration: 4f, damagePerSecond: 6f));
```
