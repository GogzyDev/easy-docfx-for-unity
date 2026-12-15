using System;
using UnityEngine;

namespace Lanternfall.Items
{
    /// <summary>
    /// Turns ingredients into an item at a <see cref="CraftingStation"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Lanternfall/Crafting Recipe", order = 10)]
    public sealed class CraftingRecipe : ScriptableObject
    {
        /// <summary>One ingredient and how many of it the recipe uses.</summary>
        [Serializable]
        public struct Ingredient
        {
            /// <summary>The item used.</summary>
            public ItemDefinition Item;

            /// <summary>How many are used.</summary>
            [Min(1)] public int Count;
        }

        [Tooltip("The items used up.")]
        [SerializeField] Ingredient[] m_Ingredients = Array.Empty<Ingredient>();

        [Tooltip("The item made.")]
        [SerializeField] ItemStack m_Result;

        [Tooltip("The station needed, such as Forge or Alchemy Table.")]
        [SerializeField] CraftingStation.Kind m_Station = CraftingStation.Kind.Workbench;

        /// <summary>The station this recipe is made at.</summary>
        public CraftingStation.Kind Station => m_Station;

        /// <summary>The item made.</summary>
        public ItemStack Result => m_Result;

        /// <summary>Whether <paramref name="inventory"/> has every ingredient.</summary>
        /// <param name="inventory">The inventory to check.</param>
        /// <returns><c>true</c> if the recipe can be crafted.</returns>
        public bool CanCraft(Inventory inventory) =>
            Array.TrueForAll(m_Ingredients, i => inventory.CountOf(i.Item) >= i.Count);

        /// <summary>Removes the ingredients from <paramref name="inventory"/> and adds the <see cref="Result"/>.</summary>
        /// <param name="inventory">The crafter's inventory.</param>
        /// <returns><c>false</c> if <see cref="CanCraft(Inventory)"/> is <c>false</c> or the result doesn't fit.</returns>
        public bool Craft(Inventory inventory)
        {
            if (!CanCraft(inventory))
            {
                return false;
            }
            foreach (var ingredient in m_Ingredients)
            {
                inventory.TryRemove(ingredient.Item, ingredient.Count);
            }
            return inventory.TryAdd(m_Result.Item, m_Result.Count, out _);
        }
    }
}
