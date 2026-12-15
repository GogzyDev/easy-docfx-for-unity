using Lanternfall.Player;
using UnityEngine;

namespace Lanternfall.World
{
    /// <summary>
    /// A shrine the player lights with their <see cref="Lantern"/>. A lit shrine is a checkpoint, refills
    /// the lantern and keeps shadow creatures out of its radius.
    /// </summary>
    /// <remarks>See <a href="xref:lanternfall-lantern#shrines">Shrines</a>.</remarks>
    public sealed class Shrine : MonoBehaviour, IInteractable, ISaveable
    {
        [Tooltip("A unique id within the zone.")]
        [SerializeField] string m_Id = "";

        [Tooltip("Oil given to the lantern each time the player rests here, in seconds.")]
        [SerializeField, Min(0f)] float m_OilRefill = 120f;

        [Tooltip("Shadow creatures can't enter this radius once the shrine is lit.")]
        [SerializeField, Min(0f)] float m_SafeRadius = 10f;

        /// <summary>Whether the shrine has been lit.</summary>
        public bool IsLit { get; private set; }

        /// <summary>The radius that shadow creatures can't enter once lit.</summary>
        public float SafeRadius => m_SafeRadius;

        /// <inheritdoc/>
        public string Prompt => IsLit ? "Rest" : "Light shrine";

        /// <inheritdoc/>
        public string SaveId => $"shrine/{m_Id}";

        /// <inheritdoc/>
        public bool CanInteract(GameObject interactor) => interactor.TryGetComponent<Lantern>(out var lantern) && (IsLit || lantern.IsLit);

        /// <inheritdoc/>
        /// <remarks>Lighting a shrine saves the game. Resting also refills the lantern and heals the player.</remarks>
        public void Interact(GameObject interactor)
        {
            IsLit = true;
            interactor.GetComponent<Lantern>().Refill(m_OilRefill);
            if (Services.TryGet<SaveSystem>(out var saves))
            {
                saves.Save(SaveSystem.AutosaveSlot);
            }
        }

        /// <inheritdoc/>
        public object CaptureState() => null;

        /// <inheritdoc/>
        public void RestoreState(string state) => IsLit = true;
    }
}
