using UnityEngine;

namespace Lanternfall.Items
{
    /// <summary>
    /// An item the player can attack with. Adds damage and timing to <see cref="ItemDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Lanternfall/Weapon", order = 1)]
    public sealed class WeaponDefinition : ItemDefinition
    {
        [Tooltip("Damage of a normal hit.")]
        [SerializeField, Min(0f)] float m_Damage = 10f;

        [Tooltip("The element of every hit.")]
        [SerializeField] DamageType m_DamageType = DamageType.Physical;

        [Tooltip("Attacks per second.")]
        [SerializeField, Min(0.1f)] float m_AttackRate = 1.5f;

        [Tooltip("Chance of a critical hit, from 0 to 1.")]
        [SerializeField, Range(0f, 1f)] float m_CriticalChance = 0.05f;

        /// <summary>Damage of a normal hit.</summary>
        public float Damage => m_Damage;

        /// <summary>The element of every hit.</summary>
        public DamageType DamageType => m_DamageType;

        /// <summary>Attacks per second.</summary>
        public float AttackRate => m_AttackRate;

        /// <summary>Creates a hit from this weapon. Rolls <see cref="DamageInfo.IsCritical"/> from the critical chance.</summary>
        /// <param name="wielder">The attacker.</param>
        /// <param name="hitPoint">Where the hit landed.</param>
        /// <returns>The hit; critical hits deal double damage.</returns>
        public DamageInfo CreateHit(GameObject wielder, Vector3 hitPoint)
        {
            var critical = Random.value < m_CriticalChance;
            return new DamageInfo(critical ? m_Damage * 2f : m_Damage, m_DamageType, wielder, hitPoint, critical);
        }
    }
}
