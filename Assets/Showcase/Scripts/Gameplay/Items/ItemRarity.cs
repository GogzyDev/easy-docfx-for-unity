namespace Lanternfall.Items
{
    /// <summary>How rare an <see cref="ItemDefinition"/> is. Sets the colour of its name and its drop weight.</summary>
    public enum ItemRarity
    {
        /// <summary>White. Found everywhere.</summary>
        Common,
        /// <summary>Green.</summary>
        Uncommon,
        /// <summary>Blue. Drops from elite enemies.</summary>
        Rare,
        /// <summary>Gold. One per zone, guarded by a boss.</summary>
        Relic
    }
}
