using UnityEngine;

namespace Lanternfall.Combat
{
    /// <summary>
    /// A timed effect on a <see cref="Health"/>, such as burning or being chilled.
    /// </summary>
    /// <remarks>
    /// Effects are plain objects, not components: a <see cref="StatusEffectHost"/> owns and ticks them.
    /// Derive from this class and override <see cref="OnTick(Health, float)"/> to add one.
    /// </remarks>
    public abstract class StatusEffect
    {
        /// <summary>Creates an effect that lasts <paramref name="duration"/> seconds.</summary>
        /// <param name="duration">The duration in seconds.</param>
        protected StatusEffect(float duration) => Remaining = duration;

        /// <summary>Seconds left before the effect ends.</summary>
        public float Remaining { get; private set; }

        /// <summary>Whether the effect has run out.</summary>
        public bool IsExpired => Remaining <= 0f;

        /// <summary>The icon shown in the status bar.</summary>
        public abstract string IconId { get; }

        /// <summary>Advances the effect. Called by <see cref="StatusEffectHost"/> every frame.</summary>
        /// <param name="target">The health the effect is on.</param>
        /// <param name="deltaTime">Seconds since the last tick.</param>
        public void Tick(Health target, float deltaTime)
        {
            Remaining -= deltaTime;
            OnTick(target, deltaTime);
        }

        /// <summary>Applies the effect for one frame.</summary>
        /// <param name="target">The health the effect is on.</param>
        /// <param name="deltaTime">Seconds since the last tick.</param>
        protected abstract void OnTick(Health target, float deltaTime);
    }

    /// <summary>Deals <see cref="DamageType.Fire"/> damage every second. Water and frost put it out.</summary>
    public sealed class Burning : StatusEffect
    {
        readonly float m_DamagePerSecond;

        /// <summary>Creates a burn.</summary>
        /// <param name="duration">The duration in seconds.</param>
        /// <param name="damagePerSecond">Fire damage dealt each second.</param>
        public Burning(float duration, float damagePerSecond) : base(duration) => m_DamagePerSecond = damagePerSecond;

        /// <inheritdoc/>
        public override string IconId => "status_burning";

        /// <inheritdoc/>
        protected override void OnTick(Health target, float deltaTime)
        {
            target.ApplyDamage(new DamageInfo(m_DamagePerSecond * deltaTime, DamageType.Fire, null, target.transform.position));
        }
    }

    /// <summary>Slows the target's movement by <see cref="SlowFactor"/>. Applied by <see cref="DamageType.Frost"/> hits.</summary>
    public sealed class Chilled : StatusEffect
    {
        /// <summary>Creates a chill.</summary>
        /// <param name="duration">The duration in seconds.</param>
        /// <param name="slowFactor">The movement multiplier while chilled, from <c>0</c> to <c>1</c>.</param>
        public Chilled(float duration, float slowFactor) : base(duration) => SlowFactor = Mathf.Clamp01(slowFactor);

        /// <summary>The movement multiplier while chilled.</summary>
        public float SlowFactor { get; }

        /// <inheritdoc/>
        public override string IconId => "status_chilled";

        /// <inheritdoc/>
        protected override void OnTick(Health target, float deltaTime) { }
    }
}
