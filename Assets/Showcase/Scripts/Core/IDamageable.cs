namespace Lanternfall
{
    /// <summary>
    /// Anything that can take damage: the player, enemies, breakable crates and lantern posts.
    /// </summary>
    /// <remarks>
    /// Weapons and hazards look for this interface on the colliders they hit, so they never need to know
    /// what they hit. See <a href="xref:lanternfall-combat">Combat</a> for how damage flows through the game.
    /// </remarks>
    public interface IDamageable
    {
        /// <summary>The current health, from <c>0</c> to <see cref="MaxHealth"/>.</summary>
        float CurrentHealth { get; }

        /// <summary>The health this object starts with and can heal up to.</summary>
        float MaxHealth { get; }

        /// <summary>Whether <see cref="CurrentHealth"/> is above zero.</summary>
        bool IsAlive { get; }

        /// <summary>Applies a hit after this object's resistances.</summary>
        /// <param name="damage">The hit to apply.</param>
        /// <returns>The damage actually dealt, after resistances and shields.</returns>
        float ApplyDamage(in DamageInfo damage);
    }
}
