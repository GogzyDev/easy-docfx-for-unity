namespace Lanternfall
{
    /// <summary>
    /// The element a hit deals. Each <see cref="IDamageable"/> can resist some types more than others.
    /// </summary>
    public enum DamageType
    {
        /// <summary>Blades, arrows and falling rocks.</summary>
        Physical,
        /// <summary>Burns over time; spreads to dry grass.</summary>
        Fire,
        /// <summary>Slows movement and attack speed.</summary>
        Frost,
        /// <summary>Dealt by creatures of the Hollow. Ignores armour but is halved inside lantern light.</summary>
        Shadow,
        /// <summary>Dealt by lanterns and shrines. Only harms shadow creatures.</summary>
        Radiance
    }
}
