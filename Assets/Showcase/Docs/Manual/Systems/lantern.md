---
uid: lanternfall-lantern
---

# The lantern

The <xref:Lanternfall.Player.Lantern> is Lanternfall's core mechanic. It lights the way, burns oil while lit, and
hurts shadow creatures that come too close.

![Light radius against oil level](lantern-radius.svg)

## Tuning

| Setting | Default | Effect |
| --- | --- | --- |
| Max Oil | 180 s | Three minutes of light from full. |
| Max Radius | 8 m | Radius at full oil. |
| Min Radius | 2.5 m | Radius just before running out. |
| Radiance Damage | 4 / s | Damage to shadow creatures inside the light. |

Zones scale oil use with their <xref:Lanternfall.World.ZoneDefinition.Darkness>.

## Running out

At zero oil the lantern goes out and can't be lit again until refilled. Shadow creatures stop keeping their distance,
and the player takes shadow damage over time.

> [!WARNING]
> Never refill the lantern from UI code. Use <xref:Lanternfall.Player.Lantern.Refill*>, which raises
> <xref:Lanternfall.GameEvents.LanternLevelChanged> so the HUD and audio stay in step.

## Shrines

A <xref:Lanternfall.World.Shrine> is lit by touching it with a lit lantern. Lit shrines are checkpoints: resting
refills the lantern, heals the player and autosaves.
