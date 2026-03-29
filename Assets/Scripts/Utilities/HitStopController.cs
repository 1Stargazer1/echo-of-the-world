using System.Collections;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Static utility that pauses game time (<see cref="Time.timeScale"/>) for a fixed real-time
    /// duration — the classic "hit-stop" effect used to sell impactful collisions.
    /// Because this is a static class it cannot run coroutines itself; a <see cref="MonoBehaviour"/>
    /// host is required to drive the routine.
    /// </summary>
    /// <remarks>
    /// Stack-guard: if a hit-stop is already active, a new trigger only takes effect
    /// when its <paramref name="duration"/> exceeds the time remaining in the current stop.
    /// This prevents rapid hits from perpetually freezing the game.
    /// </remarks>
    /// <example>
    /// // In an attack handler that has access to a MonoBehaviour (e.g., the attacker):
    /// HitStopController.Trigger(GameConstants.HitStopDuration, this);
    /// </example>
    public static class HitStopController
    {
        private static bool          _isActive;
        private static float         _endTimeRealtime;
        private static Coroutine     _activeCoroutine;
        private static MonoBehaviour _activeHost;

        /// <summary>Returns <c>true</c> while a hit-stop is in progress.</summary>
        public static bool IsActive => _isActive;

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Pause <see cref="Time.timeScale"/> for <paramref name="duration"/> real seconds,
        /// then restore the previous scale.
        /// </summary>
        /// <param name="duration">Freeze duration in real-world seconds.</param>
        /// <param name="host">MonoBehaviour used to drive the coroutine.</param>
        public static void Trigger(float duration, MonoBehaviour host)
        {
            if (host == null) return;

            if (_isActive)
            {
                float remaining = _endTimeRealtime - Time.realtimeSinceStartup;
                if (duration <= remaining) return;  // New stop is shorter — ignore.

                // New stop is longer — cancel current and restart with full new duration.
                if (_activeCoroutine != null && _activeHost != null)
                    _activeHost.StopCoroutine(_activeCoroutine);
            }

            _activeHost      = host;
            _endTimeRealtime = Time.realtimeSinceStartup + duration;
            _activeCoroutine = host.StartCoroutine(HitStopRoutine(duration, null));
        }

        /// <summary>
        /// Pause time AND pitch-down <paramref name="musicSource"/> during the freeze,
        /// then restore both when the duration elapses.
        /// </summary>
        /// <param name="duration">Freeze duration in real-world seconds.</param>
        /// <param name="host">MonoBehaviour used to drive the coroutine.</param>
        /// <param name="musicSource">AudioSource whose pitch will be halved during the freeze.</param>
        public static void TriggerWithPitch(float duration, MonoBehaviour host, AudioSource musicSource)
        {
            if (host == null) return;

            if (_isActive)
            {
                float remaining = _endTimeRealtime - Time.realtimeSinceStartup;
                if (duration <= remaining) return;

                if (_activeCoroutine != null && _activeHost != null)
                    _activeHost.StopCoroutine(_activeCoroutine);
            }

            _activeHost      = host;
            _endTimeRealtime = Time.realtimeSinceStartup + duration;
            _activeCoroutine = host.StartCoroutine(HitStopRoutine(duration, musicSource));
        }

        // ── Internal coroutine ───────────────────────────────────────────────────

        private static IEnumerator HitStopRoutine(float duration, AudioSource musicSource)
        {
            _isActive = true;

            float previousTimeScale = Time.timeScale;
            float previousPitch     = musicSource != null ? musicSource.pitch : 1f;

            Time.timeScale = 0f;
            if (musicSource != null) musicSource.pitch = previousPitch * 0.5f;

            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = previousTimeScale;
            if (musicSource != null) musicSource.pitch = previousPitch;

            _isActive        = false;
            _activeCoroutine = null;
            _activeHost      = null;
        }
    }
}
