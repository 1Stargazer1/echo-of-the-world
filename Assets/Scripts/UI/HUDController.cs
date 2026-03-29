using System.Collections;
using UnityEngine;
using Core;

namespace UI
{
    /// <summary>
    /// Root controller for the in-game HUD. Manages visibility and routes
    /// GameEvents to HUD sub-components.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private MaskDisplay maskDisplay;
        [SerializeField] private SoulMeter   soulMeter;
        [SerializeField] private GeoDisplay  geoDisplay;
        [SerializeField] private CanvasGroup hudCanvas;
        [SerializeField] private float fadeDuration = 0.25f;

        private bool _bossBarVisible;
        private Coroutine _fadeRoutine;

        private void Awake()
        {
            ServiceLocator.Register<HUDController>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<HUDController>();
        }

        private void OnEnable()
        {
            GameEvents.OnMaskChanged    += OnMaskChanged;
            GameEvents.OnSoulChanged    += OnSoulChanged;
            GameEvents.OnGeoChanged     += OnGeoChanged;
            GameEvents.OnDialogueStart  += OnDialogueStart;
            GameEvents.OnDialogueEnd    += OnDialogueEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnMaskChanged    -= OnMaskChanged;
            GameEvents.OnSoulChanged    -= OnSoulChanged;
            GameEvents.OnGeoChanged     -= OnGeoChanged;
            GameEvents.OnDialogueStart  -= OnDialogueStart;
            GameEvents.OnDialogueEnd    -= OnDialogueEnd;
        }

        private void OnMaskChanged(int current, int max)   => maskDisplay?.UpdateMasks(current, max);
        private void OnSoulChanged(int current, int max)   => soulMeter?.UpdateSoul(current, max);
        private void OnGeoChanged(int delta, int total)    => geoDisplay?.UpdateGeo(delta, total);
        private void OnDialogueStart()                      => HideHUD(true);
        private void OnDialogueEnd()                        => ShowHUD(true);

        public void ShowHUD(bool animated)
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            if (animated) _fadeRoutine = StartCoroutine(FadeCanvas(0f, 1f));
            else if (hudCanvas != null) hudCanvas.alpha = 1f;
        }

        public void HideHUD(bool animated)
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            if (animated) _fadeRoutine = StartCoroutine(FadeCanvas(1f, 0f));
            else if (hudCanvas != null) hudCanvas.alpha = 0f;
        }

        public void SetBossBarVisible(bool visible)
        {
            _bossBarVisible = visible;
        }

        private IEnumerator FadeCanvas(float from, float to)
        {
            if (hudCanvas == null) yield break;
            float elapsed = 0f;
            hudCanvas.alpha = from;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                hudCanvas.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
                yield return null;
            }
            hudCanvas.alpha = to;
            _fadeRoutine = null;
        }
    }
}
