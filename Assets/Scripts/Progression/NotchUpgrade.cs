using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// A one-time interactable that permanently grants the player one extra notch slot
    /// via <see cref="CharmManager.UpgradeMaxNotches"/>.  Can be placed in the world
    /// (e.g. found inside a NPC's home or at the end of a hidden path) or used as
    /// the grant payload of a <see cref="ShopNPC"/> (ShopItemType.NotchUpgrade).
    ///
    /// Once consumed the visual switches to a "used" state and the collider is
    /// disabled so the player cannot interact with it again.  The consumed flag is
    /// persisted via <see cref="ISaveable"/> so the upgrade survives scene reloads.
    /// </summary>
    public class NotchUpgrade : MonoBehaviour, ISaveable
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Identity")]
        [Tooltip("Unique stable ID used in save data.")]
        [SerializeField] private string _upgradeID;

        [Header("Visuals")]
        [SerializeField] private GameObject _idleVisual;
        [SerializeField] private GameObject _consumedVisual;

        [Header("Upgrade FX")]
        [SerializeField] private AudioSource    _audioSource;
        [SerializeField] private AudioClip      _upgradeSound;
        [SerializeField] private ParticleSystem _upgradeParticles;
        [SerializeField] private Animator       _animator;
        [SerializeField] private string         _upgradeAnimTrigger = "Upgrade";

        // ── Runtime state ─────────────────────────────────────────────────────────

        private bool _isConsumed;

        // ISaveable
        public string SaveID => $"NotchUpgrade_{_upgradeID}";

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Start()
        {
            if (string.IsNullOrEmpty(_upgradeID))
            {
                _upgradeID = name;
                Debug.LogWarning($"[NotchUpgrade] '{name}' has no Upgrade ID set — using GameObject name.", this);
            }

            // Apply saved consumed state (RestoreState may have been called before Start).
            if (_isConsumed)
                ApplyConsumedState();
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Called by the interaction system when the player presses interact near
        /// this object. Does nothing if already consumed.
        /// </summary>
        public void OnInteract()
        {
            if (_isConsumed) return;
            GrantNotch();
        }

        // ── Grant ─────────────────────────────────────────────────────────────────

        private void GrantNotch()
        {
            _isConsumed = true;

            if (CharmManager.Instance != null)
                CharmManager.Instance.UpgradeMaxNotches(1);
            else
                Debug.LogWarning("[NotchUpgrade] CharmManager.Instance is null — notch not granted.");

            PlayUpgradeFX();
            ApplyConsumedState();
            GameEvents.RaiseNotchUpgradeCollected(_upgradeID);
        }

        // ── State helpers ─────────────────────────────────────────────────────────

        private void ApplyConsumedState()
        {
            if (_idleVisual     != null) _idleVisual.SetActive(false);
            if (_consumedVisual != null) _consumedVisual.SetActive(true);

            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }

        private void PlayUpgradeFX()
        {
            if (_audioSource != null && _upgradeSound != null)
                _audioSource.PlayOneShot(_upgradeSound);

            if (_upgradeParticles != null)
                _upgradeParticles.Play();

            if (_animator != null && !string.IsNullOrEmpty(_upgradeAnimTrigger))
                _animator.SetTrigger(_upgradeAnimTrigger);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("consumed", _isConsumed);
            return data;
        }

        public void RestoreState(SaveData data)
        {
            _isConsumed = data.Get("consumed", false);
            // ApplyConsumedState is called in Start() after scene objects are ready.
        }
    }
}
