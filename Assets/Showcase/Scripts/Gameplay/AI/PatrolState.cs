using Lanternfall.Player;
using UnityEngine;

namespace Lanternfall.AI
{
    /// <summary>
    /// Walks between <see cref="EnemyBrain.PatrolPoints"/> until the enemy sees the player, then switches to
    /// <see cref="ChaseState"/>.
    /// </summary>
    public sealed class PatrolState : IEnemyState
    {
        /// <summary>The shared instance.</summary>
        public static readonly PatrolState Instance = new PatrolState();

        PatrolState() { }

        /// <inheritdoc/>
        public void Enter(EnemyBrain brain) => MoveToNext(brain);

        /// <inheritdoc/>
        public IEnemyState Tick(EnemyBrain brain)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null && brain.CanSee(player))
            {
                brain.Target = player;
                return ChaseState.Instance;
            }
            if (!brain.Agent.pathPending && brain.Agent.remainingDistance < 0.5f)
            {
                MoveToNext(brain);
            }
            return this;
        }

        /// <inheritdoc/>
        public void Exit(EnemyBrain brain) { }

        static void MoveToNext(EnemyBrain brain)
        {
            if (brain.PatrolPoints.Length == 0)
            {
                return;
            }
            brain.Agent.SetDestination(brain.PatrolPoints[brain.NextPatrolPoint].position);
            brain.NextPatrolPoint = (brain.NextPatrolPoint + 1) % brain.PatrolPoints.Length;
        }
    }
}
