using System.Collections.Generic;
using UnityEngine;

namespace Lanternfall.Combat
{
    /// <summary>
    /// Owns and ticks the <see cref="StatusEffect"/>s on a <see cref="Health"/>.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class StatusEffectHost : MonoBehaviour
    {
        readonly List<StatusEffect> m_Effects = new List<StatusEffect>();
        Health m_Health;

        /// <summary>The active effects.</summary>
        public IReadOnlyList<StatusEffect> Effects => m_Effects;

        void Awake() => m_Health = GetComponent<Health>();

        /// <summary>Adds an effect. An effect of the same type is replaced.</summary>
        /// <param name="effect">The effect to add.</param>
        public void Add(StatusEffect effect)
        {
            m_Effects.RemoveAll(e => e.GetType() == effect.GetType());
            m_Effects.Add(effect);
        }

        /// <summary>Whether an effect of type <typeparamref name="T"/> is active.</summary>
        /// <typeparam name="T">The effect type, such as <see cref="Burning"/>.</typeparam>
        /// <returns><c>true</c> if one is active.</returns>
        public bool Has<T>() where T : StatusEffect => m_Effects.Exists(e => e is T);

        void Update()
        {
            for (var i = m_Effects.Count - 1; i >= 0; i--)
            {
                m_Effects[i].Tick(m_Health, Time.deltaTime);
                if (m_Effects[i].IsExpired)
                {
                    m_Effects.RemoveAt(i);
                }
            }
        }
    }
}
