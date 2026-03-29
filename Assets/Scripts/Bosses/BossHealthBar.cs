using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bosses
{
    /// <summary>
    /// Boss health bar UI. Slides in at fight start, smoothly drains, and fades on death.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private TextMeshProUGUI bossNameText;
        [SerializeField] private Image fillImage;
        [SerializeField] private float fadeDuration = 0.4f;
        [SerializeField] private float sliderLerpDuration = 0.3f;

        private Color _normalFillColor;
        private Coroutine _sliderRoutine;

        private void Awake()
        {
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (fillImage != null) _normalFillColor = fillImage.color;
        }

        public void Show(string name, int maxHP)
        {
            if (bossNameText != null) bossNameText.text = name;
            if (healthSlider  != null) { healthSlider.maxValue = maxHP; healthSlider.value = maxHP; }
            StopAllCoroutines();
            StartCoroutine(Fade(0f, 1f, fadeDuration));
        }

        public void UpdateHealth(int current, int max)
        {
            if (healthSlider == null) return;
            healthSlider.maxValue = max;
            if (_sliderRoutine != null) StopCoroutine(_sliderRoutine);
            float target = (float)current / max * max; // actual slider value
            _sliderRoutine = StartCoroutine(SmoothSlider(current, sliderLerpDuration));
        }

        public void Hide()
        {
            StopAllCoroutines();
            StartCoroutine(Fade(1f, 0f, fadeDuration));
        }

        public void PhaseFlash()
        {
            StopAllCoroutines();
            StartCoroutine(FlashRoutine());
        }

        // ── Internals ─────────────────────────────────────────────────────────────

        private IEnumerator SmoothSlider(float target, float duration)
        {
            if (healthSlider == null) yield break;
            float start   = healthSlider.value;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                healthSlider.value = Mathf.Lerp(start, target, elapsed / duration);
                yield return null;
            }
            healthSlider.value = target;
            _sliderRoutine = null;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (canvasGroup == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            canvasGroup.alpha = to;
        }

        private IEnumerator FlashRoutine()
        {
            if (fillImage == null) yield break;
            fillImage.color = Color.red;
            yield return new WaitForSecondsRealtime(0.15f);
            float elapsed = 0f;
            while (elapsed < 0.4f)
            {
                elapsed += Time.unscaledDeltaTime;
                fillImage.color = Color.Lerp(Color.red, _normalFillColor, elapsed / 0.4f);
                yield return null;
            }
            fillImage.color = _normalFillColor;
        }
    }
}
