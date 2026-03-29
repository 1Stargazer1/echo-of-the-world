using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using Utilities;

namespace Audio
{
    /// <summary>
    /// Pooled SFX manager. Maintains a pool of AudioSource components for
    /// one-shot positional and non-positional sound effects.
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        private const int PoolSize = 20;
        private readonly Queue<AudioSource> _pool = new Queue<AudioSource>();

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < PoolSize; i++)
                _pool.Enqueue(CreateSource());
            ServiceLocator.Register<AudioManager>(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister<AudioManager>();

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>Play a spatial SFX at a world position.</summary>
        public void PlaySFX(AudioClip clip, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var src = GetSource();
            src.transform.position = worldPos;
            src.spatialBlend = 1f;
            src.volume = volume;
            src.pitch  = pitch;
            src.clip   = clip;
            src.Play();
            StartCoroutine(ReturnAfterPlay(src, clip.length));
        }

        /// <summary>Play a non-positional SFX (UI, music stings).</summary>
        public void PlaySFX(AudioClip clip, float volume = 1f, float pitchVariance = 0f)
        {
            if (clip == null) return;
            var src = GetSource();
            src.spatialBlend = 0f;
            src.volume = volume;
            src.pitch  = 1f + Random.Range(-pitchVariance, pitchVariance);
            src.clip   = clip;
            src.Play();
            StartCoroutine(ReturnAfterPlay(src, clip.length / src.pitch));
        }

        // ── Internals ─────────────────────────────────────────────────────────────

        private AudioSource GetSource()
        {
            if (_pool.Count > 0) return _pool.Dequeue();
            return CreateSource(); // grow if needed
        }

        private AudioSource CreateSource()
        {
            var go = new GameObject("SFX_Source");
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            return src;
        }

        private IEnumerator ReturnAfterPlay(AudioSource src, float delay)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, delay));
            src.Stop();
            src.clip = null;
            _pool.Enqueue(src);
        }
    }
}
