---
uid: lanternfall-enemy-ai
---

# Enemy AI

Enemies are driven by an <xref:Lanternfall.AI.EnemyBrain> running a small state machine of
<xref:Lanternfall.AI.IEnemyState>s.

```
        sees player            loses player
Patrol ─────────────▶ Chase ─────────────▶ Patrol
```

- <xref:Lanternfall.AI.PatrolState> walks between patrol points and looks for the player.
- <xref:Lanternfall.AI.ChaseState> follows the player. Shadow creatures stop
  <xref:Lanternfall.AI.ChaseState.LightMargin> metres outside the lantern's light and wait for it to dim.

## Adding a state

States are shared by every enemy, so keep per-enemy data on the brain:

```csharp
public sealed class FleeState : IEnemyState
{
    public static readonly FleeState Instance = new FleeState();

    public void Enter(EnemyBrain brain) => brain.Agent.speed *= 1.5f;
    public IEnemyState Tick(EnemyBrain brain) => brain.Health.CurrentHealth > 20f ? ChaseState.Instance : this;
    public void Exit(EnemyBrain brain) => brain.Agent.speed /= 1.5f;
}
```
