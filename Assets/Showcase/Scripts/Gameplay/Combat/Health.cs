using System;
using UnityEngine;
using UnityEngine.Events;

namespace Lanternfall.Combat
{
    /// <summary>
    /// Health for the player, enemies and destructible props. Applies <see cref="Resistances"/> and raises
    /// <see cref="GameEvents.DamageDealt"/> for every hit.
    /// </summary>
    /// <seealso cref="IDamageable"/>
    /// <seealso cref="StatusEffect"/>
    [DisallowMultipleComponent]
    public class Health : MonoBehaviour, IDamageable, ISaveable
    {
        [Tooltip("The health this object starts with and can heal up to.")]
        [SerializeField, Min(1f)] float m_MaxHealth = 100f;

        [Tooltip("Seconds after a hit during which further hits are ignored.")]
        [SerializeField, Min(0f)] float m_InvulnerabilityTime = 0.25f;

        [Tooltip("How much of each damage type this object takes.")]
        [SerializeField] Resistances m_Resistances = new Resistances();

        [Tooltip("Invoked when health reaches zero.")]
        [SerializeField] UnityEvent m_OnDied = new UnityEvent();

        float m_Health;
        float m_LastHitTime = float.NegativeInfinity;

        /// <inheritdoc/>
        public float CurrentHealth => m_Health;

        /// <inheritdoc/>
        public float MaxHealth => m_MaxHealth;

        /// <inheritdoc/>
        public bool IsAlive => m_Health > 0f;

        /// <summary>The resistances applied to every hit.</summary>
        public Resistances Resistances => m_Resistances;

        /// <inheritdoc/>
        public string SaveId => $"health/{name}";

        /// <summary>Raised after a hit, with the damage actually dealt.</summary>
        public event Action<DamageInfo> Damaged;

        /// <summary>Raised once when <see cref="CurrentHealth"/> reaches zero.</summary>
        public event Action Died;

        void Awake() => m_Health = m_MaxHealth;

        /// <inheritdoc/>
        /// <remarks>Hits during the invulnerability time after a previous hit deal no damage.</remarks>
        public float ApplyDamage(in DamageInfo damage)
        {
            if (!IsAlive || Time.time - m_LastHitTime < m_InvulnerabilityTime)
            {
                return 0f;
            }
            m_LastHitTime = Time.time;

            var dealt = damage.Scaled(m_Resistances.For(damage.Type));
            m_Health = Mathf.Max(0f, m_Health - dealt.Amount);
            Damaged?.Invoke(dealt);
            GameEvents.RaiseDamageDealt(this, dealt);

            if (!IsAlive)
            {
                Died?.Invoke();
                m_OnDied.Invoke();
            }
            return dealt.Amount;
        }

        /// <summary>Restores health, up to <see cref="MaxHealth"/>.</summary>
        /// <param name="amount">The health to restore.</param>
        /// <returns>The health actually restored.</returns>
        public float Heal(float amount)
        {
            var before = m_Health;
            m_Health = Mathf.Min(m_MaxHealth, m_Health + Mathf.Max(0f, amount));
            return m_Health - before;
        }

        /// <inheritdoc/>
        public object CaptureState() => new SavedHealth { Value = m_Health };

        /// <inheritdoc/>
        public void RestoreState(string state) => m_Health = JsonUtility.FromJson<SavedHealth>(state).Value;

        [Serializable]
        struct SavedHealth
        {
            public float Value;
        }
    }
}
