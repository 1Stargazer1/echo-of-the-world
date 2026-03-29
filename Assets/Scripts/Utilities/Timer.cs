using System;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Lightweight value-type timer intended to be ticked manually.
    /// Use for coyote time, input buffering, dash cooldowns, attack windows, etc.
    /// Not a MonoBehaviour — zero allocation after initial struct creation.
    /// </summary>
    /// <example>
    /// private Timer _coyoteTimer = new Timer(0.12f);
    ///
    /// // In Update:
    /// if (_coyoteTimer.Tick(Time.deltaTime))
    ///     Debug.Log("Coyote window expired");
    ///
    /// // On jump press:
    /// if (_coyoteTimer.IsRunning)
    ///     PerformJump();
    /// </example>
    [Serializable]
    public struct Timer
    {
        [SerializeField] private float _duration;
        [SerializeField] private float _elapsed;
        [SerializeField] private bool _running;

        /// <summary>Total duration this timer was started with, in seconds.</summary>
        public float Duration => _duration;

        /// <summary>Time elapsed since the timer was last started or reset, in seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Time remaining until completion. Clamped to zero when complete.</summary>
        public float Remaining => Mathf.Max(0f, _duration - _elapsed);

        /// <summary><c>true</c> while the timer is counting down and has not yet completed.</summary>
        public bool IsRunning => _running && !IsComplete;

        /// <summary><c>true</c> once elapsed time has reached the duration.</summary>
        public bool IsComplete => _elapsed >= _duration;

        /// <summary>
        /// Linear progress from 0 (just started) to 1 (complete).
        /// Returns 1 for zero-duration timers.
        /// </summary>
        public float NormalizedProgress => _duration > 0f
            ? Mathf.Clamp01(_elapsed / _duration)
            : 1f;

        /// <summary>Create and immediately start a timer with the given <paramref name="duration"/>.</summary>
        public Timer(float duration)
        {
            _duration = Mathf.Max(0f, duration);
            _elapsed = 0f;
            _running = _duration > 0f;
        }

        /// <summary>Start (or restart) the timer with the given <paramref name="duration"/>.</summary>
        public void Start(float duration)
        {
            _duration = Mathf.Max(0f, duration);
            _elapsed = 0f;
            _running = _duration > 0f;
        }

        /// <summary>Reset elapsed time to zero and resume counting. Duration is unchanged.</summary>
        public void Reset()
        {
            _elapsed = 0f;
            _running = _duration > 0f;
        }

        /// <summary>Halt the timer without resetting elapsed time or duration.</summary>
        public void Stop()
        {
            _running = false;
        }

        /// <summary>
        /// Advance the timer by <paramref name="deltaTime"/> seconds.
        /// </summary>
        /// <param name="deltaTime">
        /// Typically <c>Time.deltaTime</c> or <c>Time.fixedDeltaTime</c>.
        /// Pass <c>Time.unscaledDeltaTime</c> for UI timers that ignore pause.
        /// </param>
        /// <returns>
        /// <c>true</c> exactly once per cycle — on the tick that causes completion.
        /// Subsequent ticks return <c>false</c> until the timer is restarted.
        /// </returns>
        public bool Tick(float deltaTime)
        {
            if (!_running || IsComplete)
                return false;

            _elapsed += deltaTime;

            if (_elapsed >= _duration)
            {
                _elapsed = _duration;
                _running = false;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Advance the timer and output the normalised progress this frame.
        /// Useful when you need the progress value alongside the completion flag.
        /// </summary>
        public bool Tick(float deltaTime, out float normalizedProgress)
        {
            bool completed = Tick(deltaTime);
            normalizedProgress = NormalizedProgress;
            return completed;
        }

        public override string ToString() =>
            $"Timer({_elapsed:F3}s / {_duration:F3}s, running={_running})";
    }
}
