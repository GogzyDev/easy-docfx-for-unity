using UnityEngine;

namespace Lanternfall.World
{
    /// <summary>
    /// A region of the Hollow: its scenes, ambience and how dark it is.
    /// </summary>
    /// <remarks>Each zone is loaded additively by <see cref="ZoneLoader"/>.</remarks>
    [CreateAssetMenu(menuName = "Lanternfall/Zone", order = 20)]
    public sealed class ZoneDefinition : ScriptableObject
    {
        [Tooltip("The id saved with the player's position and passed to GameEvents.ZoneEntered.")]
        [SerializeField] string m_Id = "";

        [Tooltip("The name shown when the player enters.")]
        [SerializeField] string m_DisplayName = "";

        [Tooltip("The scenes loaded with the zone. The first one is the active scene.")]
        [SerializeField] string[] m_Scenes = new string[0];

        [Tooltip("How fast lantern oil burns here, as a multiplier.")]
        [SerializeField, Range(0.5f, 3f)] float m_Darkness = 1f;

        [Tooltip("The recommended player level, shown on the map.")]
        [SerializeField, Range(1, 30)] int m_RecommendedLevel = 1;

        /// <summary>The zone's id.</summary>
        public string Id => m_Id;

        /// <summary>The name shown when the player enters.</summary>
        public string DisplayName => m_DisplayName;

        /// <summary>The scenes loaded with the zone.</summary>
        public string[] Scenes => m_Scenes;

        /// <summary>How fast lantern oil burns here, as a multiplier. See <see cref="Player.Lantern"/>.</summary>
        public float Darkness => m_Darkness;

        /// <summary>The recommended player level.</summary>
        public int RecommendedLevel => m_RecommendedLevel;
    }
}
