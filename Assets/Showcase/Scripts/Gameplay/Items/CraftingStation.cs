using UnityEngine;

namespace Lanternfall.Items
{
    /// <summary>
    /// A workbench, forge or alchemy table where the player crafts <see cref="CraftingRecipe"/>s.
    /// </summary>
    public sealed class CraftingStation : MonoBehaviour, IInteractable
    {
        /// <summary>The kinds of station. Each <see cref="CraftingRecipe"/> needs one.</summary>
        public enum Kind
        {
            /// <summary>Tools, torches and lantern parts.</summary>
            Workbench,
            /// <summary>Weapons and armour. Needs coal.</summary>
            Forge,
            /// <summary>Potions and lantern oils.</summary>
            AlchemyTable
        }

        [Tooltip("Which recipes this station can make.")]
        [SerializeField] Kind m_Kind = Kind.Workbench;

        [Tooltip("The station only works while lit by the player's lantern.")]
        [SerializeField] bool m_NeedsLight = true;

        /// <summary>The kind of station.</summary>
        public Kind StationKind => m_Kind;

        /// <inheritdoc/>
        public string Prompt => $"Use {m_Kind}";

        /// <inheritdoc/>
        public bool CanInteract(GameObject interactor) => !m_NeedsLight || interactor.TryGetComponent<Player.Lantern>(out var lantern) && lantern.IsLit;

        /// <inheritdoc/>
        public void Interact(GameObject interactor) => Debug.Log($"Opening the {m_Kind} menu.");
    }
}
