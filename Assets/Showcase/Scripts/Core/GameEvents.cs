using System;
using UnityEngine;

namespace Lanternfall
{
    /// <summary>
    /// Global game events, so UI, audio and achievements can react without references to gameplay objects.
    /// </summary>
    /// <example>
    /// <code>
    /// void OnEnable() => GameEvents.PlayerDied += ShowDeathScreen;
    /// void OnDisable() => GameEvents.PlayerDied -= ShowDeathScreen;
    /// </code>
    /// </example>
    public static class GameEvents
    {
        /// <summary>Raised when the player's health reaches zero.</summary>
        public static event Action PlayerDied;

        /// <summary>Raised when the lantern's light level changes, with the new level from <c>0</c> to <c>1</c>.</summary>
        public static event Action<float> LanternLevelChanged;

        /// <summary>Raised when the player enters a new zone, with the zone's id.</summary>
        public static event Action<string> ZoneEntered;

        /// <summary>Raised when any <see cref="IDamageable"/> takes damage.</summary>
        public static event Action<IDamageable, DamageInfo> DamageDealt;

        /// <summary>Raises <see cref="PlayerDied"/>.</summary>
        public static void RaisePlayerDied() => PlayerDied?.Invoke();

        /// <summary>Raises <see cref="LanternLevelChanged"/>.</summary>
        /// <param name="level">The new level, clamped to <c>0</c>–<c>1</c>.</param>
        public static void RaiseLanternLevelChanged(float level) => LanternLevelChanged?.Invoke(Mathf.Clamp01(level));

        /// <summary>Raises <see cref="ZoneEntered"/>.</summary>
        /// <param name="zoneId">The id of the zone entered.</param>
        public static void RaiseZoneEntered(string zoneId) => ZoneEntered?.Invoke(zoneId);

        /// <summary>Raises <see cref="DamageDealt"/>.</summary>
        /// <param name="target">The object that took damage.</param>
        /// <param name="damage">The hit, after resistances.</param>
        public static void RaiseDamageDealt(IDamageable target, DamageInfo damage) => DamageDealt?.Invoke(target, damage);
    }
}
