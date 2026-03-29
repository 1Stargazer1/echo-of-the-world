using System.Collections;
using Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen overlay flash used for damage, healing, pickups, and death.
/// Attach to a full-screen <see cref="Image"/> UI element (typically in a top-level Screen Space canvas).
/// Registered with <see cref="ServiceLocator"/> so any system can trigger flashes without a direct reference.
/// </summary>
/// <remarks>
/// All timing runs on <see cref="Time.unscaledDeltaTime"/> so flashes work correctly
/// even when <see cref="Time.timeScale"/> is zero during hit-stop or pause.
/// </remarks>
[RequireComponent(typeof(Image))]
public class ScreenFlash : MonoBehaviour
{
    [SerializeField] private Image flashImage;

    private Coroutine _activeFlash;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        if (flashImage == null)
            flashImage = GetComponent<Image>();

        flashImage.raycastTarget = false;
        flashImage.color         = Color.clear;

        ServiceLocator.Register<ScreenFlash>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ScreenFlash>();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Flash the overlay to <paramref name="color"/> instantly, then fade alpha to zero
    /// over <paramref name="duration"/> real-world seconds.
    /// </summary>
    public void Flash(Color color, float duration)
    {
        if (_activeFlash != null) StopCoroutine(_activeFlash);
        _activeFlash = StartCoroutine(FlashRoutine(color, duration));
    }

    /// <summary>Brief red flash — called when the player takes damage.</summary>
    public void DamageFlash() => Flash(new Color(0.9f, 0.05f, 0.05f, 0.40f), 0.08f);

    /// <summary>Brief green flash — called when the player heals.</summary>
    public void HealFlash()   => Flash(new Color(0.10f, 0.85f, 0.20f, 0.30f), 0.15f);

    /// <summary>
    /// Full black overlay that holds for 0.5 s then fades out over 1 s — used on player death.
    /// Runs on unscaled time so it is immune to timeScale changes.
    /// </summary>
    public void DeathFlash()
    {
        if (_activeFlash != null) StopCoroutine(_activeFlash);
        _activeFlash = StartCoroutine(DeathFlashRoutine());
    }

    // ── Internal routines ────────────────────────────────────────────────────

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        flashImage.color = color;

        float elapsed    = 0f;
        float startAlpha = color.a;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            flashImage.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        flashImage.color = Color.clear;
        _activeFlash     = null;
    }

    private IEnumerator DeathFlashRoutine()
    {
        // Instantly snap to opaque black.
        flashImage.color = Color.black;

        // Hold for half a second (unscaled so it survives timeScale=0).
        yield return new WaitForSecondsRealtime(0.5f);

        // Fade out over one second.
        float elapsed = 0f;
        const float fadeDuration = 1.0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            flashImage.color = new Color(0f, 0f, 0f, alpha);
            yield return null;
        }

        flashImage.color = Color.clear;
        _activeFlash     = null;
    }
}
