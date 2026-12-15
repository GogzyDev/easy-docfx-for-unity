using Lanternfall.Combat;
using Lanternfall.Items;
using UnityEngine;

namespace Lanternfall.Player
{
    /// <summary>
    /// Moves the player, handles attacks and finds the nearest <see cref="IInteractable"/>.
    /// </summary>
    /// <remarks>
    /// Input is read by <see cref="PlayerInputReader"/> and passed in each frame, so the controller can also be
    /// driven by replays and tests.
    /// </remarks>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(Items.Inventory))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("Walking speed in metres per second.")]
        [SerializeField, Min(0f)] float m_WalkSpeed = 3.5f;

        [Tooltip("Speed while sprinting. Sprinting burns lantern oil twice as fast.")]
        [SerializeField, Min(0f)] float m_SprintSpeed = 6f;

        [Tooltip("Degrees per second the player turns towards the move direction.")]
        [SerializeField, Min(0f)] float m_TurnSpeed = 720f;

        [Header("Combat")]
        [Tooltip("The weapon equipped at the start.")]
        [SerializeField] WeaponDefinition m_StartingWeapon;

        [Tooltip("How far an attack reaches, in metres.")]
        [SerializeField, Min(0f)] float m_AttackRange = 1.8f;

        [Header("Interaction")]
        [Tooltip("How far the player can reach to interact, in metres.")]
        [SerializeField, Min(0f)] float m_InteractRange = 2f;

        [Tooltip("Layers searched for interactables.")]
        [SerializeField] LayerMask m_InteractMask = ~0;

        CharacterController m_Character;

        /// <summary>The equipped weapon, or <c>null</c> when unarmed.</summary>
        public WeaponDefinition Weapon { get; private set; }

        /// <summary>The interactable in reach, or <c>null</c>. The HUD shows its <see cref="IInteractable.Prompt"/>.</summary>
        public IInteractable Focus { get; private set; }

        /// <summary>The player's health.</summary>
        public Health Health { get; private set; }

        /// <summary>The player's inventory.</summary>
        public Items.Inventory Inventory { get; private set; }

        void Awake()
        {
            m_Character = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            Inventory = GetComponent<Items.Inventory>();
            Weapon = m_StartingWeapon;
            Health.Died += GameEvents.RaisePlayerDied;
        }

        /// <summary>Moves the player for one frame.</summary>
        /// <param name="input">The move input, each axis from <c>-1</c> to <c>1</c>.</param>
        /// <param name="sprint">Whether the sprint button is held.</param>
        public void Move(Vector2 input, bool sprint)
        {
            var direction = new Vector3(input.x, 0f, input.y);
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize();
            }
            m_Character.SimpleMove(direction * (sprint ? m_SprintSpeed : m_WalkSpeed));
            if (direction != Vector3.zero)
            {
                var target = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, m_TurnSpeed * Time.deltaTime);
            }
            UpdateFocus();
        }

        /// <summary>Attacks in front of the player with the equipped <see cref="Weapon"/>.</summary>
        /// <returns>The number of <see cref="IDamageable"/>s hit.</returns>
        public int Attack()
        {
            if (Weapon == null)
            {
                return 0;
            }
            var hits = 0;
            var centre = transform.position + transform.forward * m_AttackRange * 0.5f;
            foreach (var collider in Physics.OverlapSphere(centre, m_AttackRange * 0.5f))
            {
                if (collider.gameObject != gameObject && collider.TryGetComponent<IDamageable>(out var target))
                {
                    target.ApplyDamage(Weapon.CreateHit(gameObject, collider.ClosestPoint(centre)));
                    hits++;
                }
            }
            return hits;
        }

        /// <summary>Equips a weapon from the inventory.</summary>
        /// <param name="weapon">The weapon, or <c>null</c> to unequip.</param>
        /// <returns><c>false</c> if the inventory doesn't hold <paramref name="weapon"/>.</returns>
        public bool Equip(WeaponDefinition weapon)
        {
            if (weapon != null && Inventory.CountOf(weapon) == 0)
            {
                return false;
            }
            Weapon = weapon;
            return true;
        }

        /// <summary>Uses the current <see cref="Focus"/>, if any.</summary>
        public void Interact()
        {
            if (Focus != null && Focus.CanInteract(gameObject))
            {
                Focus.Interact(gameObject);
            }
        }

        void UpdateFocus()
        {
            Focus = null;
            foreach (var collider in Physics.OverlapSphere(transform.position, m_InteractRange, m_InteractMask))
            {
                if (collider.TryGetComponent<IInteractable>(out var interactable) && interactable.CanInteract(gameObject))
                {
                    Focus = interactable;
                    return;
                }
            }
        }
    }
}
