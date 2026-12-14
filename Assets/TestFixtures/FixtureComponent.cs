using UnityEngine;

namespace EasyDocFX.TestFixtures
{
    /// <summary>
    /// A component with known content for the end-to-end tests: each member covers one thing the generated
    /// documentation has to get right. Change it together with the tests that check it.
    /// </summary>
    [DocsHelpURL]
    public class FixtureComponent : MonoBehaviour, IFixtureService
    {
        /// <summary>A public field: documented with the default API scope.</summary>
        public int publicValue;

        [SerializeField]
        [Tooltip("Shown in the Inspector.")]
        private float m_SerializedPrivateValue;

        private int m_PrivateValue;

        /// <inheritdoc/>
        public string ServiceName => nameof(FixtureComponent);

#if UNITY_EDITOR
        /// <summary>Only compiled in the editor: documented when the editor's defines are used.</summary>
        public void EditorOnlyMethod()
        {
        }
#endif
    }

    /// <summary>An interface implemented by <see cref="FixtureComponent"/>.</summary>
    public interface IFixtureService
    {
        /// <summary>A name for the service.</summary>
        string ServiceName { get; }
    }
}
