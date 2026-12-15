using EasyDocFX;
using UnityEngine;

namespace Lanternfall.Player
{
    /// <summary>
    /// The player's lantern: the light that keeps the Hollow's shadows away, and the game's central resource.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The lantern burns <see cref="Oil"/> while lit. Its light radius shrinks as oil runs low, and at zero the
    /// player takes <see cref="DamageType.Shadow"/> damage over time. Shadow creatures inside the light take
    /// <see cref="DamageType.Radiance"/> damage instead.
    /// </para>
    /// <para>See <a href="xref:lanternfall-lantern">The lantern</a> for tuning values and how the lantern interacts with shrines.</para>
    /// </remarks>
    [RequireComponent(typeof(PlayerController))]
    [DocsHelpURL("lanternfall-lantern")]
    public sealed class Lantern : MonoBehaviour, ISaveable
    {
        [Tooltip("The light that shows the lantern's radius.")]
        [SerializeField] Light m_Light;

        [Tooltip("Oil when full, in seconds of burning.")]
        [SerializeField, Min(1f)] float m_MaxOil = 180f;

        [Tooltip("Light radius in metres when the oil is full.")]
        [SerializeField, Min(0f)] float m_MaxRadius = 8f;

        [Tooltip("Light radius in metres just before the oil runs out.")]
        [SerializeField, Min(0f)] float m_MinRadius = 2.5f;

        [Tooltip("Radiance damage per second to shadow creatures inside the light.")]
        [SerializeField, Min(0f)] float m_RadianceDamage = 4f;

        float m_Oil;

        /// <summary>The oil left, in seconds of burning.</summary>
        public float Oil => m_Oil;

        /// <summary>The oil left, from <c>0</c> to <c>1</c>.</summary>
        public float OilLevel => m_Oil / m_MaxOil;

        /// <summary>Whether the lantern is lit. An empty lantern can't be lit.</summary>
        public bool IsLit { get; private set; } = true;

        /// <summary>The current light radius in metres, between the minimum and maximum radius.</summary>
        public float Radius => IsLit ? Mathf.Lerp(m_MinRadius, m_MaxRadius, OilLevel) : 0f;

        /// <inheritdoc/>
        public string SaveId => "player/lantern";

        void Awake() => m_Oil = m_MaxOil;

        void Update()
        {
            if (!IsLit)
            {
                return;
            }
            m_Oil = Mathf.Max(0f, m_Oil - Time.deltaTime);
            if (m_Oil == 0f)
            {
                SetLit(false);
            }
            if (m_Light != null)
            {
                m_Light.range = Radius;
            }
        }

        /// <summary>Lights or puts out the lantern. Putting it out saves oil but lets the shadows close in.</summary>
        /// <param name="lit">Whether to light it.</param>
        /// <returns><c>false</c> if <paramref name="lit"/> is <c>true</c> and the lantern is empty.</returns>
        public bool SetLit(bool lit)
        {
            if (lit && m_Oil <= 0f)
            {
                return false;
            }
            IsLit = lit;
            GameEvents.RaiseLanternLevelChanged(IsLit ? OilLevel : 0f);
            return true;
        }

        /// <summary>Adds oil, such as from a <c>Lantern Oil</c> item or a lit shrine.</summary>
        /// <param name="seconds">Oil to add, in seconds of burning.</param>
        public void Refill(float seconds)
        {
            m_Oil = Mathf.Min(m_MaxOil, m_Oil + seconds);
            GameEvents.RaiseLanternLevelChanged(OilLevel);
        }

        /// <summary>Whether <paramref name="position"/> is inside the light.</summary>
        /// <param name="position">A world position.</param>
        /// <returns><c>true</c> if lit and within <see cref="Radius"/>.</returns>
        public bool Illuminates(Vector3 position) => IsLit && (position - transform.position).sqrMagnitude <= Radius * Radius;

        /// <summary>Creates the radiance hit dealt each second to shadow creatures in the light.</summary>
        /// <param name="target">The creature's position.</param>
        /// <returns>The hit.</returns>
        public DamageInfo CreateRadianceHit(Vector3 target) => new DamageInfo(m_RadianceDamage, DamageType.Radiance, gameObject, target);

        /// <inheritdoc/>
        public object CaptureState() => null;

        /// <inheritdoc/>
        public void RestoreState(string state) { }
    }
}
