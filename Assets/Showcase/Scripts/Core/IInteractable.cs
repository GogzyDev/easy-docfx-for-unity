using UnityEngine;

namespace Lanternfall
{
    /// <summary>
    /// Something the player can use with the interact button: doors, chests, crafting stations and shrines.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>The prompt shown above the object, such as <c>"Open"</c> or <c>"Light shrine"</c>.</summary>
        string Prompt { get; }

        /// <summary>Whether <paramref name="interactor"/> can use this object right now.</summary>
        /// <param name="interactor">The object trying to interact, usually the player.</param>
        /// <returns><c>true</c> to show the prompt; <c>false</c> to hide it.</returns>
        bool CanInteract(GameObject interactor);

        /// <summary>Uses the object. Only called after <see cref="CanInteract(GameObject)"/> returned <c>true</c>.</summary>
        /// <param name="interactor">The object interacting.</param>
        void Interact(GameObject interactor);
    }
}
