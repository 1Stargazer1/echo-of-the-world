using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Use a namespace alias to avoid ambiguity with Utilities.ObjectPool<T>.
using UPool = UnityEngine.Pool.ObjectPool<UnityEngine.ParticleSystem>;

namespace Utilities
{
    /// <summary>
    /// Singleton manager for named, pooled <see cref="ParticleSystem"/> effects.
    /// Effects are registered with a string key and their pools pre-warmed at startup.
    /// Spawned effects automatically return to their pool once all particles expire.
    /// </summary>
    /// <remarks>
    /// Assign prefabs to the <c>defaultEffects</c> array in the Inspector.
    /// Additional effects can be registered at runtime via <see cref="RegisterEffect"/>.
    /// </remarks>
    public class ParticleManager : MonoBehaviour
    {
        // ── Inspector configuration ──────────────────────────────────────────────

        [Serializable]
        public struct ParticleEffectEntry
        {
            public string       effectId;
            public ParticleSystem prefab;
            [Min(1)] public int preWarmCount;
        }

        [SerializeField]
        private ParticleEffectEntry[] defaultEffects = new ParticleEffectEntry[]
        {
            new ParticleEffectEntry { effectId = "DashGhost",   preWarmCount = 6 },
            new ParticleEffectEntry { effectId = "LandDust",    preWarmCount = 4 },
            new ParticleEffectEntry { effectId = "AttackSlash", preWarmCount = 4 },
            new ParticleEffectEntry { effectId = "HitSpark",    preWarmCount = 8 },
            new ParticleEffectEntry { effectId = "HealGlow",    preWarmCount = 2 },
            new ParticleEffectEntry { effectId = "SpellImpact", preWarmCount = 4 },
            new ParticleEffectEntry { effectId = "EnemyDeath",  preWarmCount = 4 },
            new ParticleEffectEntry { effectId = "GeoPickup",   preWarmCount = 6 },
            new ParticleEffectEntry { effectId = "BossHit",     preWarmCount = 4 },
            new ParticleEffectEntry { effectId = "PlayerDeath", preWarmCount = 2 },
        };

        // ── Singleton ────────────────────────────────────────────────────────────

        private static ParticleManager _instance;
        public  static ParticleManager Instance => _instance;

        // ── Runtime state ────────────────────────────────────────────────────────

        private readonly Dictionary<string, UPool>          _pools   = new();
        private readonly Dictionary<string, ParticleSystem> _prefabs = new();

        // ── Unity lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            foreach (var entry in defaultEffects)
            {
                if (entry.prefab != null)
                    RegisterEffect(entry.effectId, entry.prefab, entry.preWarmCount);
                else
                    Debug.LogWarning($"[ParticleManager] Effect '{entry.effectId}' has no prefab assigned. " +
                                     "Assign it in the Inspector.");
            }
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Register a <paramref name="prefab"/> under <paramref name="id"/> and pre-warm its pool.
        /// Calling this a second time with the same <paramref name="id"/> replaces the entry.
        /// </summary>
        public void RegisterEffect(string id, ParticleSystem prefab, int preWarmCount)
        {
            if (string.IsNullOrEmpty(id))  { Debug.LogError("[ParticleManager] Effect ID must not be empty."); return; }
            if (prefab == null)            { Debug.LogError("[ParticleManager] Prefab must not be null."); return; }

            _prefabs[id] = prefab;

            var pool = new UPool(
                createFunc: () =>
                {
                    var ps = Instantiate(prefab, transform);
                    ps.gameObject.SetActive(false);
                    return ps;
                },
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps =>
                {
                    ps.Stop(withChildren: true, stopBehavior: ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                    ps.transform.SetParent(transform);
                },
                actionOnDestroy: ps => { if (ps) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: preWarmCount,
                maxSize: preWarmCount * 4
            );

            _pools[id] = pool;

            // Pre-warm: obtain then immediately release so instances sit ready.
            var warm = new ParticleSystem[preWarmCount];
            for (int i = 0; i < preWarmCount; i++) warm[i] = pool.Get();
            for (int i = 0; i < preWarmCount; i++) pool.Release(warm[i]);
        }

        /// <summary>
        /// Spawn a pooled particle effect at <paramref name="position"/> with optional
        /// <paramref name="rotation"/>. The instance returns to its pool automatically
        /// when all particles have expired.
        /// </summary>
        public void SpawnParticles(string effectID, Vector3 position, Quaternion rotation = default)
        {
            if (!_pools.TryGetValue(effectID, out UPool pool))
            {
                Debug.LogWarning($"[ParticleManager] Unknown effect ID: '{effectID}'. " +
                                 "Register it first or assign a prefab in the Inspector.");
                return;
            }

            ParticleSystem ps = pool.Get();
            if (ps == null) return;

            if (rotation == default) rotation = Quaternion.identity;
            ps.transform.SetPositionAndRotation(position, rotation);
            ps.Play(withChildren: true);

            StartCoroutine(ReturnWhenComplete(ps, pool));
        }

        // ── Internal helpers ─────────────────────────────────────────────────────

        private static IEnumerator ReturnWhenComplete(ParticleSystem ps, UPool pool)
        {
            // Poll each frame until the system and all child systems have expired.
            while (ps != null && ps.IsAlive(withChildren: true))
                yield return null;

            if (ps != null)
                pool.Release(ps);
        }
    }
}
