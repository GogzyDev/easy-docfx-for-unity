using UnityEngine;

namespace EasyDocFX.Samples.GettingStarted
{
    /// <summary>Speed and axis shared by several <see cref="Spinner"/> components.</summary>
    /// <remarks>
    /// Its <c>[DocsHelpURL]</c> names a page, so the Inspector's help icon opens the "Shared settings" guide
    /// instead of this page. A page is named by its uid, set in the page's front matter.
    /// </remarks>
    [DocsHelpURL("easydocfx-sample-shared-settings")]
    [CreateAssetMenu(menuName = "Easy DocFX Sample/Spin Settings")]
    public class SpinSettings : ScriptableObject
    {
        [SerializeField]
        [Tooltip("How fast spinners using these settings spin, in degrees per second.")]
        private float m_Speed = 90f;

        [SerializeField]
        [Tooltip("The axis they spin around, in local space.")]
        private Vector3 m_Axis = Vector3.up;

        /// <summary>How fast spinners using these settings spin, in degrees per second.</summary>
        public float Speed => m_Speed;

        /// <summary>The axis they spin around, in local space.</summary>
        public Vector3 Axis => m_Axis;
    }
}
