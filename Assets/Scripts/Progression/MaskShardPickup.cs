using UnityEngine;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Collectible mask shard pickup. Four shards combine into one extra mask via
    /// <see cref="MaskShardManager"/>.
    ///
    /// On Start, the shard checks <see cref="WorldStateManager"/> to see if it has
    /// already been collected this save (and if so, deactivates immediately).
    /// Collection is registered with <see cref="WorldStateManager"/> to persist
    /// across scene loads, and forwarded to <see cref="MaskShardManager"/> to tally
    /// the total and potentially grant a new mask.
    ///
    /// Supports both proximity (trigger) and interact-based collection.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MaskShardPickup : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Identity")]
        [Tooltip("Unique stable identifier used to track collection state in saves.")]
        [SerializeField] private string _shardID;

        [Header("Collection Mode")]
        [Tooltip("If true, touching the collider collects the shard. " +
                 "If false, an external system must call OnInteract().")]
        [SerializeField] private bool _proximityCollect = true;

        [Header("Visuals")]
        [SerializeField] private GameObject    _idleVFX;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip   _collectSound;

        // ── Runtime state ─────────────────────────────────────────────────────────

        private bool _collected;

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Start()
        {
            if (string.IsNullOrEmpty(_shardID))
            {
                Debug.LogWarning($"[MaskShardPickup] '{name}' has no ShardID set.", this);
            }

            if (WorldStateManager.Instance != null && WorldStateManager.Instance.IsCollected(_shardID))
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
        /// Call this from an interaction system when the player presses interact
        /// near this object (use <see cref="_proximityCollect"/> = false mode).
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

            // Hide visuals immediately.
            if (_idleVFX != null)       _idleVFX.SetActive(false);
            if (_spriteRenderer != null) _spriteRenderer.enabled = false;

            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            // Play audio if present.
            float destroyDelay = 0.1f;
            if (_audioSource != null && _collectSound != null)
            {
                _audioSource.PlayOneShot(_collectSound);
                destroyDelay = _collectSound.length + 0.05f;
            }

            // Register with world state and manager.
            WorldStateManager.Instance?.MarkCollected(_shardID);
            MaskShardManager.Instance?.CollectShard(_shardID);

            Destroy(gameObject, destroyDelay);
        }
    }
}
