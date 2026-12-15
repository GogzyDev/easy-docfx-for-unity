using UnityEngine;

namespace EasyDocFX.Samples.GettingStarted
{
    /// <summary>
    /// Spins its GameObject around an axis. A small component to document: its page shows this summary, the
    /// serialized fields with their tooltips, and the public members.
    /// </summary>
    /// <remarks>
    /// <c>[DocsHelpURL]</c> without arguments points the help icon in this component's Inspector header
    /// at this page. Add the component to a GameObject and click the icon to try it.
    /// </remarks>
    [DocsHelpURL]
    public class Spinner : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("How fast it spins, in degrees per second.")]
        private float m_Speed = 90f;

        [SerializeField]
        [Tooltip("The axis it spins around, in local space.")]
        private Vector3 m_Axis = Vector3.up;

        [SerializeField]
        [Tooltip("Shared settings; when set, they replace the speed and axis above.")]
        private SpinSettings m_Settings;

        /// <summary>Whether the spinner is turning.</summary>
        public bool IsSpinning { get; private set; } = true;

        /// <summary>Stops a turning spinner, or starts a stopped one.</summary>
        public void Toggle()
        {
            IsSpinning = !IsSpinning;
        }

        private void Update()
        {
            if (!IsSpinning)
            {
                return;
            }

            float speed = m_Settings != null ? m_Settings.Speed : m_Speed;
            Vector3 axis = m_Settings != null ? m_Settings.Axis : m_Axis;
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
    }
}
