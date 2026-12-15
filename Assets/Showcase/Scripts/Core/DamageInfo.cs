using UnityEngine;

namespace Lanternfall
{
    /// <summary>
    /// Describes a single hit, from the attacker to the <see cref="IDamageable"/> receiving it.
    /// </summary>
    /// <remarks>
    /// Damage is always passed by value, so a receiver can scale <see cref="Amount"/> for its own
    /// resistances without changing what other receivers of the same area attack see.
    /// </remarks>
    public readonly struct DamageInfo
    {
        /// <summary>Damage before resistances are applied.</summary>
        public readonly float Amount;

        /// <summary>The element of the hit.</summary>
        public readonly DamageType Type;

        /// <summary>The object that caused the hit, or <c>null</c> for the environment.</summary>
        public readonly GameObject Source;

        /// <summary>The world position where the hit landed, used for hit effects and knockback.</summary>
        public readonly Vector3 HitPoint;

        /// <summary>Whether the hit was critical. Critical hits stagger every enemy except bosses.</summary>
        public readonly bool IsCritical;

        /// <summary>Creates a hit.</summary>
        /// <param name="amount">Damage before resistances.</param>
        /// <param name="type">The element of the hit.</param>
        /// <param name="source">The attacker, or <c>null</c>.</param>
        /// <param name="hitPoint">Where the hit landed.</param>
        /// <param name="isCritical">Whether the hit was critical.</param>
        public DamageInfo(float amount, DamageType type, GameObject source, Vector3 hitPoint, bool isCritical = false)
        {
            Amount = amount;
            Type = type;
            Source = source;
            HitPoint = hitPoint;
            IsCritical = isCritical;
        }

        /// <summary>Returns a copy of this hit with its <see cref="Amount"/> multiplied by <paramref name="factor"/>.</summary>
        /// <param name="factor">The multiplier, such as a resistance of <c>0.5</c>.</param>
        /// <returns>The scaled hit.</returns>
        public DamageInfo Scaled(float factor) => new DamageInfo(Amount * factor, Type, Source, HitPoint, IsCritical);
    }
}
