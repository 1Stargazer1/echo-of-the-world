using System.Collections;
using UnityEngine;
using Core;
using Utilities;

namespace Audio
{
    /// <summary>
    /// Dual AudioSource crossfader for background music.
    /// Supports zone music, boss music overlay, and alert layer.
    /// </summary>
    public class MusicManager : Singleton<MusicManager>
    {
        [SerializeField] private float defaultCrossfadeDuration = 1.5f;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private AudioSource _alertSource;
        private bool _usingA = true;

        private AudioClip _currentClip;
        private Coroutine _fadeRoutine;

        protected override void Awake()
        {
            base.Awake();
            _sourceA     = CreateMusicSource("Music_A");
            _sourceB     = CreateMusicSource("Music_B");
            _alertSource = CreateMusicSource("Music_Alert");
            ServiceLocator.Register<MusicManager>(this);
            GameEvents.OnBossDeath += OnBossDeath;
        }

        private void OnDestroy()
        {
            GameEvents.OnBossDeath -= OnBossDeath;
            ServiceLocator.Unregister<MusicManager>();
        }

        // ── Public API ────────────────────────────────────────────────────────────

        public void PlayZoneMusic(AudioClip clip)
        {
            if (clip == _currentClip) return;
            CrossfadeTo(clip, defaultCrossfadeDuration);
        }

        public void PlayBossMusic(AudioClip bossClip)
        {
            if (bossClip == null) return;
            CrossfadeTo(bossClip, 0.5f);
        }

        public void StopBossMusic(AudioClip returnToClip)
        {
            if (returnToClip != null) CrossfadeTo(returnToClip, 1.5f);
        }

        public void PlayAlertLayer(AudioClip alertTrack)
        {
            if (alertTrack == null) return;
            _alertSource.clip = alertTrack;
            _alertSource.volume = 0f;
            _alertSource.Play();
            StartCoroutine(FadeSource(_alertSource, 0f, 0.8f, 0.5f));
        }

        public void StopAlertLayer()
        {
            StartCoroutine(FadeAndStop(_alertSource, 0.5f));
        }

        // ── Crossfade ─────────────────────────────────────────────────────────────

        private void CrossfadeTo(AudioClip newClip, float duration)
        {
            _currentClip = newClip;
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(CrossfadeRoutine(newClip, duration));
        }

        private IEnumerator CrossfadeRoutine(AudioClip newClip, float duration)
        {
            var outSrc = _usingA ? _sourceA : _sourceB;
            var inSrc  = _usingA ? _sourceB : _sourceA;
            _usingA = !_usingA;

            inSrc.clip   = newClip;
            inSrc.volume = 0f;
            inSrc.Play();

            float elapsed = 0f;
            float startVol = outSrc.volume;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                outSrc.volume = Mathf.Lerp(startVol, 0f, t);
                inSrc.volume  = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            outSrc.Stop();
            outSrc.volume = 0f;
            inSrc.volume  = 1f;
            _fadeRoutine  = null;
        }

        private IEnumerator FadeSource(AudioSource src, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            src.volume = to;
        }

        private IEnumerator FadeAndStop(AudioSource src, float duration)
        {
            yield return FadeSource(src, src.volume, 0f, duration);
            src.Stop();
        }

        // ── Internals ─────────────────────────────────────────────────────────────

        private AudioSource CreateMusicSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.volume = 0f;
            return src;
        }

        private void OnBossDeath(string bossID)
        {
            // Boss death music handled by the arena via StopBossMusic; here we just stop alert
            StopAlertLayer();
        }
    }
}
