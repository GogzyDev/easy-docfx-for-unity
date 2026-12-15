using System;

namespace Lanternfall.Items
{
    /// <summary>A number of identical items in one inventory slot.</summary>
    [Serializable]
    public struct ItemStack
    {
        /// <summary>The item, or <c>null</c> for an empty slot.</summary>
        public ItemDefinition Item;

        /// <summary>How many, from <c>1</c> to the item's <see cref="ItemDefinition.MaxStack"/>.</summary>
        public int Count;

        /// <summary>Whether the slot is empty.</summary>
        public bool IsEmpty => Item == null || Count <= 0;

        /// <summary>How many more of the item fit in this stack.</summary>
        public int SpaceLeft => IsEmpty ? 0 : Item.MaxStack - Count;

        /// <summary>Creates a stack.</summary>
        /// <param name="item">The item.</param>
        /// <param name="count">How many.</param>
        public ItemStack(ItemDefinition item, int count)
        {
            Item = item;
            Count = count;
        }

        /// <inheritdoc/>
        public override string ToString() => IsEmpty ? "(empty)" : $"{Item.DisplayName} x{Count}";
    }
}
