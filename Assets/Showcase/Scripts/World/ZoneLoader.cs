using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lanternfall.World
{
    /// <summary>
    /// Loads and unloads <see cref="ZoneDefinition"/>s additively, keeping the persistent scene loaded.
    /// </summary>
    public sealed class ZoneLoader : MonoBehaviour
    {
        [Tooltip("The zone loaded when a new game starts.")]
        [SerializeField] ZoneDefinition m_StartingZone;

        /// <summary>The zone currently loaded, or <c>null</c> while loading.</summary>
        public ZoneDefinition Current { get; private set; }

        /// <summary>Whether a zone is being loaded.</summary>
        public bool IsLoading { get; private set; }

        void Start()
        {
            if (m_StartingZone != null)
            {
                Load(m_StartingZone);
            }
        }

        /// <summary>Unloads the current zone and loads <paramref name="zone"/>.</summary>
        /// <param name="zone">The zone to load.</param>
        /// <returns><c>false</c> if a zone is already loading.</returns>
        public bool Load(ZoneDefinition zone)
        {
            if (IsLoading)
            {
                return false;
            }
            StartCoroutine(LoadRoutine(zone));
            return true;
        }

        IEnumerator LoadRoutine(ZoneDefinition zone)
        {
            IsLoading = true;
            if (Current != null)
            {
                foreach (var scene in Current.Scenes)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            Current = null;
            foreach (var scene in zone.Scenes)
            {
                yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            }
            Current = zone;
            IsLoading = false;
            GameEvents.RaiseZoneEntered(zone.Id);
        }
    }
}
