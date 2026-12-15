using System;
using UnityEngine;

namespace Lanternfall.Combat
{
    /// <summary>
    /// How much of each <see cref="DamageType"/> an object takes, as a multiplier.
    /// </summary>
    /// <remarks>
    /// <c>1</c> is normal damage, <c>0</c> is immunity and values above <c>1</c> are weaknesses.
    /// </remarks>
    [Serializable]
    public sealed class Resistances
    {
        [Tooltip("Multiplier for physical damage.")]
        [SerializeField, Min(0f)] float m_Physical = 1f;

        [Tooltip("Multiplier for fire damage.")]
        [SerializeField, Min(0f)] float m_Fire = 1f;

        [Tooltip("Multiplier for frost damage.")]
        [SerializeField, Min(0f)] float m_Frost = 1f;

        [Tooltip("Multiplier for shadow damage.")]
        [SerializeField, Min(0f)] float m_Shadow = 1f;

        [Tooltip("Multiplier for radiance damage. Zero for anything that isn't a shadow creature.")]
        [SerializeField, Min(0f)] float m_Radiance;

        /// <summary>Returns the multiplier for <paramref name="type"/>.</summary>
        /// <param name="type">The damage type.</param>
        /// <returns>The multiplier, <c>0</c> or more.</returns>
        public float For(DamageType type) => type switch
        {
            DamageType.Physical => m_Physical,
            DamageType.Fire => m_Fire,
            DamageType.Frost => m_Frost,
            DamageType.Shadow => m_Shadow,
            DamageType.Radiance => m_Radiance,
            _ => 1f
        };
    }
}
