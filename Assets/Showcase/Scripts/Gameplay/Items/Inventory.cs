using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lanternfall.Items
{
    /// <summary>
    /// A fixed number of <see cref="ItemStack"/> slots, used by the player, chests and merchants.
    /// </summary>
    /// <remarks>
    /// Adding fills existing stacks of the same <see cref="ItemDefinition"/> first, then empty slots.
    /// The inventory UI listens to <see cref="Changed"/> and never edits slots itself.
    /// </remarks>
    /// <example>
    /// <code>
    /// if (!inventory.TryAdd(lanternOil, 3, out var leftOver))
    /// {
    ///     DropOnGround(lanternOil, leftOver);
    /// }
    /// </code>
    /// </example>
    public sealed class Inventory : MonoBehaviour, ISaveable
    {
        [Tooltip("The number of slots.")]
        [SerializeField, Range(1, 64)] int m_SlotCount = 24;

        ItemStack[] m_Slots;

        /// <summary>The slots, including empty ones.</summary>
        public IReadOnlyList<ItemStack> Slots => m_Slots;

        /// <summary>Raised after any slot changes.</summary>
        public event Action Changed;

        /// <inheritdoc/>
        public string SaveId => $"inventory/{name}";

        void Awake() => m_Slots = new ItemStack[m_SlotCount];

        /// <summary>Adds items, filling existing stacks first.</summary>
        /// <param name="item">The item to add.</param>
        /// <param name="count">How many to add.</param>
        /// <param name="leftOver">How many didn't fit.</param>
        /// <returns><c>true</c> if all of them fit.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is <c>null</c>.</exception>
        public bool TryAdd(ItemDefinition item, int count, out int leftOver)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }
            leftOver = count;
            for (var i = 0; i < m_Slots.Length && leftOver > 0; i++)
            {
                if (m_Slots[i].Item == item && m_Slots[i].SpaceLeft > 0)
                {
                    var moved = Mathf.Min(leftOver, m_Slots[i].SpaceLeft);
                    m_Slots[i].Count += moved;
                    leftOver -= moved;
                }
            }
            for (var i = 0; i < m_Slots.Length && leftOver > 0; i++)
            {
                if (m_Slots[i].IsEmpty)
                {
                    var moved = Mathf.Min(leftOver, item.MaxStack);
                    m_Slots[i] = new ItemStack(item, moved);
                    leftOver -= moved;
                }
            }
            Changed?.Invoke();
            return leftOver == 0;
        }

        /// <summary>Removes items, from the last slots first.</summary>
        /// <param name="item">The item to remove.</param>
        /// <param name="count">How many to remove.</param>
        /// <returns><c>false</c>, and removes nothing, if there are fewer than <paramref name="count"/>.</returns>
        public bool TryRemove(ItemDefinition item, int count)
        {
            if (CountOf(item) < count)
            {
                return false;
            }
            for (var i = m_Slots.Length - 1; i >= 0 && count > 0; i--)
            {
                if (m_Slots[i].Item != item)
                {
                    continue;
                }
                var taken = Mathf.Min(count, m_Slots[i].Count);
                m_Slots[i].Count -= taken;
                count -= taken;
                if (m_Slots[i].Count == 0)
                {
                    m_Slots[i] = default;
                }
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>Counts an item across all slots.</summary>
        /// <param name="item">The item to count.</param>
        /// <returns>The total count.</returns>
        public int CountOf(ItemDefinition item)
        {
            var total = 0;
            foreach (var slot in m_Slots)
            {
                if (slot.Item == item)
                {
                    total += slot.Count;
                }
            }
            return total;
        }

        /// <inheritdoc/>
        public object CaptureState() => null;

        /// <inheritdoc/>
        public void RestoreState(string state) { }
    }
}
