using Lanternfall.Player;

namespace Lanternfall.AI
{
    /// <summary>
    /// Follows <see cref="EnemyBrain.Target"/>. Shadow creatures stop at the edge of the target's
    /// <see cref="Lantern"/> light. Returns to <see cref="PatrolState"/> when the target is lost.
    /// </summary>
    public sealed class ChaseState : IEnemyState
    {
        /// <summary>The shared instance.</summary>
        public static readonly ChaseState Instance = new ChaseState();

        /// <summary>Metres a shadow creature keeps between itself and the edge of the light.</summary>
        public const float LightMargin = 0.75f;

        ChaseState() { }

        /// <inheritdoc/>
        public void Enter(EnemyBrain brain) => brain.Agent.isStopped = false;

        /// <inheritdoc/>
        public IEnemyState Tick(EnemyBrain brain)
        {
            if (brain.Target == null || !brain.CanSee(brain.Target))
            {
                brain.Target = null;
                return PatrolState.Instance;
            }
            var lantern = brain.Target.GetComponent<Lantern>();
            if (brain.IsShadowCreature && lantern != null && lantern.Illuminates(brain.transform.position))
            {
                brain.Health.ApplyDamage(lantern.CreateRadianceHit(brain.transform.position));
                brain.Agent.isStopped = true;
                return this;
            }
            brain.Agent.isStopped = false;
            brain.Agent.SetDestination(brain.Target.transform.position);
            return this;
        }

        /// <inheritdoc/>
        public void Exit(EnemyBrain brain) => brain.Agent.isStopped = true;
    }
}
