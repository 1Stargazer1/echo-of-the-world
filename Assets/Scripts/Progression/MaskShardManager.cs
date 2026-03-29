using UnityEngine;
using Core;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// Singleton that tracks all mask shards collected across the entire save.
    /// Every four shards grant the player one additional maximum mask (HP).
    /// </summary>
    [DefaultExecutionOrder(-35)]
    public class MaskShardManager : MonoBehaviour, ISaveable
    {
        public static MaskShardManager Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Configuration")]
        [Tooltip("Number of shards needed to form one full mask.")]
        [SerializeField] [Range(1, 8)] private int _shardsPerMask = 4;

        [Header("Mask Upgrade FX")]
        [SerializeField] private AudioSource    _audioSource;
        [SerializeField] private AudioClip      _maskFullSound;
        [SerializeField] private ParticleSystem _maskFullParticles;
        [SerializeField] private Animator       _maskFullAnimator;
        [SerializeField] private string         _maskFullTrigger = "MaskFull";

        // ── Runtime state ─────────────────────────────────────────────────────────

        private int _totalShardsCollected;

        public int TotalShardsCollected   => _totalShardsCollected;
        public int ShardsUntilNextMask    =>
            _shardsPerMask - (_totalShardsCollected % _shardsPerMask);

        // ISaveable
        public string SaveID => "MaskShardManager";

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
        /// Registers a shard as collected. If this brings the total to a multiple
        /// of <see cref="_shardsPerMask"/>, the player's max masks are upgraded by 1.
        /// <paramref name="shardID"/> is not used for counting here (the pickup and
        /// WorldStateManager handle deduplication), but may be useful for analytics.
        /// </summary>
        public void CollectShard(string shardID)
        {
            _totalShardsCollected++;

            GameEvents.RaiseMaskShardCollected(_totalShardsCollected);

            if (_totalShardsCollected % _shardsPerMask == 0)
            {
                GrantMaskUpgrade();
            }
        }

        // ── Private helpers ───────────────────────────────────────────────────────

        private void GrantMaskUpgrade()
        {
            var health = ServiceLocator.Get<PlayerHealth>();
            if (health != null)
            {
                health.UpgradeMaxMasks(1);
                GameEvents.RaiseMaskUpgraded(health.MaxMasks);
            }
            else
            {
                Debug.LogWarning("[MaskShardManager] PlayerHealth not found in ServiceLocator.");
                GameEvents.RaiseMaskUpgraded(-1);
            }

            PlayMaskFullFX();
        }

        private void PlayMaskFullFX()
        {
            if (_audioSource != null && _maskFullSound != null)
                _audioSource.PlayOneShot(_maskFullSound);

            if (_maskFullParticles != null)
                _maskFullParticles.Play();

            if (_maskFullAnimator != null && !string.IsNullOrEmpty(_maskFullTrigger))
                _maskFullAnimator.SetTrigger(_maskFullTrigger);
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public SaveData CaptureState()
        {
            var data = new SaveData();
            data.Set("totalShards", _totalShardsCollected);
            return data;
        }

        public void RestoreState(SaveData data)
        {
            _totalShardsCollected = data.Get("totalShards", 0);
        }
    }
}
