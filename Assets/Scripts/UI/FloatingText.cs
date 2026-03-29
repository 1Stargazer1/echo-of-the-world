using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// A single floating text label (damage number, heal amount, soul gain, etc.).
/// Animates upward in screen-space while fading out, then returns itself to its pool.
/// </summary>
/// <remarks>
/// Instantiate via <see cref="DamageNumberManager"/>. Do not call <see cref="Animate"/>
/// manually unless you are managing the pool yourself.
/// </remarks>
[RequireComponent(typeof(RectTransform))]
public class FloatingText : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;

    private IObjectPool<FloatingText> _pool;
    private Coroutine                 _animation;
    private Camera                    _cam;

    // ── Pool binding ─────────────────────────────────────────────────────────

    /// <summary>Called by the owning pool to bind the release callback.</summary>
    public void SetPool(IObjectPool<FloatingText> pool) => _pool = pool;

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Show <paramref name="content"/> in <paramref name="color"/> starting at the screen
    /// projection of <paramref name="worldPos"/>, then animate upward while fading out.
    /// Automatically returns to pool on completion.
    /// </summary>
    public void Animate(string content, Color color, Vector3 worldPos)
    {
        if (_cam == null) _cam = Camera.main;

        label.text  = content;
        label.color = color;

        // Snap to initial screen position.
        transform.position = _cam.WorldToScreenPoint(worldPos);

        if (_animation != null) StopCoroutine(_animation);
        _animation = StartCoroutine(AnimateRoutine(color));
    }

    // ── Internal animation ───────────────────────────────────────────────────

    private IEnumerator AnimateRoutine(Color baseColor)
    {
        const float duration      = 0.8f;
        const float risePerSecond = 90f;      // pixels per second upward
        const float driftRange    = 25f;      // random horizontal drift (pixels)

        float elapsed    = 0f;
        float driftX     = Random.Range(-driftRange, driftRange);
        Vector3 pos      = transform.position;

        while (elapsed < duration)
        {
            float dt  = Time.unscaledDeltaTime;
            elapsed  += dt;

            pos.x += driftX    * dt * (1f - elapsed / duration); // drift slows as it rises
            pos.y += risePerSecond * dt;

            transform.position = pos;

            float alpha   = Mathf.Lerp(1f, 0f, elapsed / duration);
            label.color   = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

            yield return null;
        }

        _animation = null;
        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (_pool != null)
            _pool.Release(this);
        else
            Destroy(gameObject);
    }
}
