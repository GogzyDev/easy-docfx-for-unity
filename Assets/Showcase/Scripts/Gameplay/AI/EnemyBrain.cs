using Lanternfall.Combat;
using Lanternfall.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Lanternfall.AI
{
    /// <summary>
    /// Runs an enemy's <see cref="IEnemyState"/> machine and gives states what they need: the target, the
    /// navigation agent and the senses.
    /// </summary>
    /// <remarks>
    /// Shadow creatures (<see cref="IsShadowCreature"/>) won't enter the player's <see cref="Lantern"/> light
    /// unless they're cornered, and take radiance damage while inside it.
    /// </remarks>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        [Tooltip("Points the enemy walks between while it hasn't seen the player.")]
        [SerializeField] Transform[] m_PatrolPoints = new Transform[0];

        [Tooltip("How far the enemy sees, in metres.")]
        [SerializeField, Min(0f)] float m_SightRange = 12f;

        [Tooltip("The angle of the enemy's view cone, in degrees.")]
        [SerializeField, Range(0f, 360f)] float m_FieldOfView = 110f;

        [Tooltip("Whether the enemy fears lantern light.")]
        [SerializeField] bool m_IsShadowCreature = true;

        IEnemyState m_State;

        /// <summary>The navigation agent states move the enemy with.</summary>
        public NavMeshAgent Agent { get; private set; }

        /// <summary>The enemy's health.</summary>
        public Health Health { get; private set; }

        /// <summary>The player, once seen; <c>null</c> before.</summary>
        public PlayerController Target { get; set; }

        /// <summary>The patrol points.</summary>
        public Transform[] PatrolPoints => m_PatrolPoints;

        /// <summary>The index of the next patrol point, kept here because states are shared.</summary>
        public int NextPatrolPoint { get; set; }

        /// <summary>Whether the enemy fears lantern light.</summary>
        public bool IsShadowCreature => m_IsShadowCreature;

        /// <summary>The active state.</summary>
        public IEnemyState State => m_State;

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Health = GetComponent<Health>();
            ChangeState(PatrolState.Instance);
        }

        void Update()
        {
            if (!Health.IsAlive)
            {
                return;
            }
            var next = m_State.Tick(this);
            if (next != m_State)
            {
                ChangeState(next);
            }
        }

        /// <summary>Switches state, calling <see cref="IEnemyState.Exit(EnemyBrain)"/> and <see cref="IEnemyState.Enter(EnemyBrain)"/>.</summary>
        /// <param name="state">The new state.</param>
        public void ChangeState(IEnemyState state)
        {
            m_State?.Exit(this);
            m_State = state;
            m_State.Enter(this);
        }

        /// <summary>Whether the enemy can see <paramref name="player"/>: in range, in the view cone and not blocked.</summary>
        /// <param name="player">The player.</param>
        /// <returns><c>true</c> if seen.</returns>
        public bool CanSee(PlayerController player)
        {
            var offset = player.transform.position - transform.position;
            if (offset.sqrMagnitude > m_SightRange * m_SightRange)
            {
                return false;
            }
            if (Vector3.Angle(transform.forward, offset) > m_FieldOfView * 0.5f)
            {
                return false;
            }
            return !Physics.Linecast(transform.position + Vector3.up, player.transform.position + Vector3.up);
        }
    }
}
