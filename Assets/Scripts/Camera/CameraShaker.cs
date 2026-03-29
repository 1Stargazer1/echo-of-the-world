using System.Collections;
using Cinemachine;
using Core;
using UnityEngine;

/// <summary>
/// Screen-shake and freeze-frame controller backed by a Cinemachine Impulse Source.
/// Registered with ServiceLocator so any system can trigger camera feedback without a direct reference.
/// </summary>
/// <example>
/// ServiceLocator.Get&lt;CameraShaker&gt;().ShakeMedium();
/// ServiceLocator.Get&lt;CameraShaker&gt;().FreezeFrame(0.05f);
/// </example>
[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraShaker : MonoBehaviour
{
    [SerializeField] private CinemachineImpulseSource impulseSource;

    private Coroutine _freezeCoroutine;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        if (impulseSource == null)
            impulseSource = GetComponent<CinemachineImpulseSource>();

        ServiceLocator.Register<CameraShaker>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<CameraShaker>();
    }

    // ── Core shake ───────────────────────────────────────────────────────────

    /// <summary>
    /// Fire a Cinemachine impulse with the given force <paramref name="intensity"/> (world units)
    /// lasting <paramref name="duration"/> seconds.
    /// </summary>
    public void Shake(float intensity, float duration)
    {
        CinemachineImpulseDefinition def = impulseSource.m_ImpulseDefinition;
        float savedDuration = def.m_ImpulseDuration;

        def.m_ImpulseDuration = Mathf.Max(0.01f, duration);
        impulseSource.GenerateImpulseWithForce(intensity);

        // Restore so inspector-configured default is preserved for other callers.
        def.m_ImpulseDuration = savedDuration;
    }

    // ── Named presets ────────────────────────────────────────────────────────

    public void ShakeLight()  => Shake(0.10f, 0.15f);
    public void ShakeMedium() => Shake(0.25f, 0.25f);
    public void ShakeHeavy()  => Shake(0.50f, 0.40f);
    public void ShakeBoss()   => Shake(1.00f, 0.60f);

    // ── Freeze frame ─────────────────────────────────────────────────────────

    /// <summary>
    /// Pause game time for <paramref name="duration"/> real-world seconds then restore timeScale.
    /// Uses <see cref="WaitForSecondsRealtime"/> so it is immune to timeScale being zero.
    /// If called while a freeze is already active the new call replaces it.
    /// </summary>
    public void FreezeFrame(float duration)
    {
        if (_freezeCoroutine != null)
            StopCoroutine(_freezeCoroutine);

        _freezeCoroutine = StartCoroutine(FreezeFrameRoutine(duration));
    }

    private IEnumerator FreezeFrameRoutine(float duration)
    {
        float previousScale = Time.timeScale;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = previousScale;
        _freezeCoroutine = null;
    }
}
