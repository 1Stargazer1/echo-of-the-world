using System.Collections;
using UnityEngine;
using Core;



namespace Player
{
    /// <summary>
    /// Manages the player's mask (HP) resource, i-frames, knockback, and death.
    /// Implements IDamageable so enemies and hazards can call TakeDamage uniformly.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerHealth : MonoBehaviour, IDamageable, ISaveable
    {
        [SerializeField] private PlayerData data;

        public int CurrentMasks { get; private set; }
        public int MaxMasks { get; private set; }

        public bool IsDead => _isDead;
        private bool _isDead;

        // Invincibility flags
        private bool _isDamageInvincible;
        public bool IsDashInvincible { get; set; }   // Set by PlayerController during dash

        private Rigidbody2D _rb;
        private SpriteRenderer _sprite;
        private PlayerController _controller;
        private Coroutine _iFrameCoroutine;
        private Coroutine _flashCoroutine;

        public string SaveID => "PlayerHealth";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sprite = GetComponent<SpriteRenderer>();
            _controller = GetComponent<PlayerController>();

            MaxMasks = data.maxMasks;
            CurrentMasks = MaxMasks;
        }

        // ── IDamageable ────────────────────────────────────────────────────────────

        public void TakeDamage(DamageInfo info)
        {
            if (_isDead) return;
            if (!info.bypassInvincibility && (_isDamageInvincible || IsDashInvincible)) return;

            CurrentMasks = Mathf.Max(0, CurrentMasks - info.damage);
            GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
            GameEvents.RaisePlayerHit();

            if (info.knockbackForce > 0f)
                _controller?.ApplyKnockback(info.knockbackDirection.normalized, info.knockbackForce);

            if (CurrentMasks <= 0)
            {
                Die();
                return;
            }

            // Start i-frames
            if (_iFrameCoroutine != null) StopCoroutine(_iFrameCoroutine);
            _iFrameCoroutine = StartCoroutine(IFrameRoutine(data.iFrameDuration));
        }

        // ── Healing ───────────────────────────────────────────────────────────────

        /// <summary>Called by PlayerCombat after a successful heal channel.</summary>
        public void HealMask(int amount = 1)
        {
            CurrentMasks = Mathf.Min(MaxMasks, CurrentMasks + amount);
            GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
        }

        /// <summary>Upgrade max masks (from mask shard collection).</summary>
        public void UpgradeMaxMasks(int amount = 1)
        {
            MaxMasks += amount;
            CurrentMasks = Mathf.Min(CurrentMasks + amount, MaxMasks); // partial refill
            GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
        }

        /// <summary>Fully restore health (bench rest).</summary>
        public void FullHeal()
        {
            CurrentMasks = MaxMasks;
            GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
        }

        // ── Death ─────────────────────────────────────────────────────────────────

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            GameEvents.RaisePlayerDeath(transform.position);

            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            // Cancel any ongoing coroutines
            if (_iFrameCoroutine != null) StopCoroutine(_iFrameCoroutine);
            if (_flashCoroutine != null)  StopCoroutine(_flashCoroutine);

            // Let the death animation play
            yield return new WaitForSeconds(1.5f);

            // Reload last save / respawn scene (SceneLoader handles this)
            ServiceLocator.Get<SceneLoader>()?.RespawnAtLastBench();
        }

        // ── I-Frames ──────────────────────────────────────────────────────────────

        private IEnumerator IFrameRoutine(float duration)
        {
            _isDamageInvincible = true;

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine(duration));

            yield return new WaitForSeconds(duration);

            _isDamageInvincible = false;
        }

        private IEnumerator FlashRoutine(float duration)
        {
            float elapsed = 0f;
            const float flashInterval = 0.1f;
            bool visible = true;

            while (elapsed < duration)
            {
                visible = !visible;
                _sprite.enabled = visible;
                yield return new WaitForSeconds(flashInterval);
                elapsed += flashInterval;
            }

            _sprite.enabled = true;
        }

        // ── ISaveable ─────────────────────────────────────────────────────────────

        public object CaptureState()
        {
            return new SaveState { currentMasks = CurrentMasks, maxMasks = MaxMasks };
        }

        public void RestoreState(object state)
        {
            if (state is SaveState s)
            {
                MaxMasks = s.maxMasks;
                CurrentMasks = Mathf.Clamp(s.currentMasks, 0, MaxMasks);
                _isDead = CurrentMasks <= 0;
                GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
            }
        }

        /// <summary>Reset to base health for New Game+. Abilities are kept; masks reset to base.</summary>
        public void ResetToBase()
        {
            MaxMasks     = data != null ? data.maxMasks : 5;
            CurrentMasks = MaxMasks;
            _isDead      = false;
            GameEvents.RaiseMaskChanged(CurrentMasks, MaxMasks);
        }

        [System.Serializable]
        private struct SaveState
        {
            public int currentMasks;
            public int maxMasks;
        }
    }
}
