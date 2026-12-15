using EasyDocFX;
using UnityEngine;

namespace Lanternfall.Items
{
    /// <summary>
    /// The data shared by every copy of an item: its name, icon, stack size and rarity.
    /// </summary>
    /// <remarks>
    /// Create one with <b>Assets &gt; Create &gt; Lanternfall &gt; Item</b>. Items in an <see cref="Inventory"/>
    /// are <see cref="ItemStack"/>s that point to a definition. See <a href="xref:lanternfall-adding-items">Adding items</a>.
    /// </remarks>
    [CreateAssetMenu(menuName = "Lanternfall/Item", order = 0)]
    [DocsHelpURL("lanternfall-adding-items")]
    public class ItemDefinition : ScriptableObject
    {
        [Tooltip("A unique id used in save files. Never change it after release.")]
        [SerializeField] string m_Id = "";

        [Tooltip("The name shown in the inventory.")]
        [SerializeField] string m_DisplayName = "";

        [Tooltip("The description shown when the item is hovered.")]
        [SerializeField, TextArea] string m_Description = "";

        [Tooltip("The inventory icon.")]
        [SerializeField] Sprite m_Icon;

        [Tooltip("How many fit in one inventory slot.")]
        [SerializeField, Range(1, 99)] int m_MaxStack = 1;

        [Tooltip("Sets the colour of the name and the drop weight.")]
        [SerializeField] ItemRarity m_Rarity = ItemRarity.Common;

        /// <summary>A unique id used in save files.</summary>
        public string Id => m_Id;

        /// <summary>The name shown in the inventory.</summary>
        public string DisplayName => m_DisplayName;

        /// <summary>The description shown when the item is hovered.</summary>
        public string Description => m_Description;

        /// <summary>The inventory icon.</summary>
        public Sprite Icon => m_Icon;

        /// <summary>How many fit in one inventory slot.</summary>
        public int MaxStack => m_MaxStack;

        /// <summary>The item's rarity.</summary>
        public ItemRarity Rarity => m_Rarity;

        /// <summary>Whether more than one fits in a slot.</summary>
        public bool IsStackable => m_MaxStack > 1;
    }
}
