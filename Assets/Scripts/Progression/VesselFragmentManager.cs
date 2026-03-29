using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Singleton that tracks all vessel fragments collected across the entire save.
    /// Every three fragments grant the player one additional soul vessel (+33 max soul).
    /// </summary>
    [DefaultExecutionOrder(-35)]
    public class VesselFragmentManager : MonoBehaviour, ISaveable
    {
        public static VesselFragmentManager Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Configuration")]
        [Tooltip("Fragments required to form one full vessel.")]
        [SerializeField] [Range(1, 6)] private int _fragmentsPerVessel = 3;

        [Tooltip("Amount of maximum soul added when a full vessel is formed.")]
        [SerializeField] private int _soulPerVessel = 33;

        [Header("Vessel Upgrade FX")]
        [SerializeField] private AudioSource    _audioSource;
        [SerializeField] private AudioClip      _vesselFullSound;
        [SerializeField] private ParticleSystem _vesselFullParticles;
        [SerializeField] private Animator       _vesselFullAnimator;
        [SerializeField] private string         _vesselFullTrigger = "VesselFull";

        // ── Runtime state ─────────────────────────────────────────────────────────

        private int _totalFragmentsCollected;

        public int TotalFragmentsCollected  => _totalFragmentsCollected;
        public int FragmentsUntilNextVessel =>
            _fragmentsPerVessel - (_totalFragmentsCollected % _fragmentsPerVessel);

        // ISaveable
        public string SaveID => "VesselFragmentManager";

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Registers a vessel fragment as collected. If this brings the total to a
        /// multiple of <see cref="_fragmentsPerVessel"/>, the player's max soul is
        /// upgraded by <see cref="_soulPerVessel"/>.
        /// </summary>
        public void CollectFragment(string fragmentID)
        {
            _totalFragmentsCollected++;

            GameEvents.RaiseVesselFragmentCollected(_totalFragmentsCollected);

            if (_totalFragmentsCollected % _fragmentsPerVessel == 0)
            {
                GrantVesselUpgrade();
            }
        }

        // ── Private helpers ───────────────────────────────────────────────────────

        private void GrantVesselUpgrade()
        {
            var soul = ServiceLocator.Get<PlayerSoul>();
            if (soul != null)
            {
                soul.UpgradeMaxSoul(_soulPerVessel);
                GameEvents.RaiseVesselUpgraded(soul.MaxSoul);
            }
            else
            {
                Debug.LogWarning("[VesselFragmentManager] PlayerSoul not found in ServiceLocator.");
                GameEvents.RaiseVesselUpgraded(-1);
            }

            PlayVesselFullFX();
        }

        private void PlayVesselFullFX()
        {
            if (_audioSource != null && _vesselFullSound != null)
                _audioSource.PlayOneShot(_vesselFullSound);

            if (_vesselFullParticles != null)
                _vesselFullParticles.Play();

            if (_vesselFullAnimator != null && !string.IsNullOrEmpty(_vesselFullTrigger))
                _vesselFullAnimator.SetTrigger(_vesselFullTrigger);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("totalFragments", _totalFragmentsCollected);
            return data;
        }

        public void RestoreState(SaveData data)
        {
            _totalFragmentsCollected = data.Get("totalFragments", 0);
        }
    }
}
