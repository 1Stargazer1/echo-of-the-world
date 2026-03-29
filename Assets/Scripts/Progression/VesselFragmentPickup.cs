using UnityEngine;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Collectible vessel fragment pickup. Three fragments combine into one extra
    /// soul vessel via <see cref="VesselFragmentManager"/>.
    ///
    /// Mirrors the design of <see cref="MaskShardPickup"/>: checks
    /// <see cref="WorldStateManager"/> on Start to skip already-collected shards,
    /// and supports both proximity and interact-based collection modes.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class VesselFragmentPickup : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Identity")]
        [Tooltip("Unique stable identifier used to track collection state in saves.")]
        [SerializeField] private string _fragmentID;

        [Header("Collection Mode")]
        [Tooltip("If true, touching the collider collects the fragment. " +
                 "If false, an external system must call OnInteract().")]
        [SerializeField] private bool _proximityCollect = true;

        [Header("Visuals")]
        [SerializeField] private GameObject     _idleVFX;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip   _collectSound;

        // ── Runtime state ─────────────────────────────────────────────────────────

        private bool _collected;

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Start()
        {
            if (string.IsNullOrEmpty(_fragmentID))
            {
                Debug.LogWarning($"[VesselFragmentPickup] '{name}' has no FragmentID set.", this);
            }

            if (WorldStateManager.Instance != null &&
                WorldStateManager.Instance.IsCollected(_fragmentID))
            {
                _collected = true;
                gameObject.SetActive(false);
                return;
            }

            if (_idleVFX != null) _idleVFX.SetActive(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_proximityCollect || _collected) return;
            if (other.CompareTag("Player")) Collect();
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Call this from an interaction system when the player presses interact near
        /// this object (use <see cref="_proximityCollect"/> = false mode).
        /// </summary>
        public void OnInteract()
        {
            if (_collected) return;
            Collect();
        }

        // ── Collection ────────────────────────────────────────────────────────────

        private void Collect()
        {
            if (_collected) return;
            _collected = true;

            if (_idleVFX != null)        _idleVFX.SetActive(false);
            if (_spriteRenderer != null)  _spriteRenderer.enabled = false;

            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            float destroyDelay = 0.1f;
            if (_audioSource != null && _collectSound != null)
            {
                _audioSource.PlayOneShot(_collectSound);
                destroyDelay = _collectSound.length + 0.05f;
            }

            WorldStateManager.Instance?.MarkCollected(_fragmentID);
            VesselFragmentManager.Instance?.CollectFragment(_fragmentID);

            Destroy(gameObject, destroyDelay);
        }
    }
}
