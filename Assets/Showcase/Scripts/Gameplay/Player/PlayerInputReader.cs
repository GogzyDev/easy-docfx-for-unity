using UnityEngine;

namespace Lanternfall.Player
{
    /// <summary>
    /// Reads the keyboard and gamepad and drives the <see cref="PlayerController"/> and <see cref="Lantern"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        PlayerController m_Controller;
        Lantern m_Lantern;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            m_Lantern = GetComponent<Lantern>();
        }

        void Update()
        {
            var move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            m_Controller.Move(move, Input.GetButton("Fire3"));
            if (Input.GetButtonDown("Fire1"))
            {
                m_Controller.Attack();
            }
            if (Input.GetButtonDown("Submit"))
            {
                m_Controller.Interact();
            }
            if (Input.GetKeyDown(KeyCode.L) && m_Lantern != null)
            {
                m_Lantern.SetLit(!m_Lantern.IsLit);
            }
        }
    }
}
