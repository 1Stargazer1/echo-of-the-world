using System.Collections;
using UnityEngine;
using Utilities;

/// <summary>
/// Singleton MonoBehaviour. Triggers frame-freeze (hit-stop) on melee impact.
/// Call HitStop.Instance.Trigger(duration) from any MonoBehaviour.
/// </summary>
public class HitStop : Singleton<HitStop>
{
    private float _remaining;
    private Coroutine _coroutine;

    /// <summary>Freeze time for <paramref name="duration"/> real seconds.</summary>
    public void Trigger(float duration)
    {
        // Only extend if new request is longer than remaining
        if (_coroutine != null && duration <= _remaining) return;
        if (_coroutine != null) StopCoroutine(_coroutine);
        _coroutine = StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        _remaining = duration;
        Time.timeScale = 0f;

        while (_remaining > 0f)
        {
            _remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = 1f;
        _remaining = 0f;
        _coroutine = null;
    }
}
