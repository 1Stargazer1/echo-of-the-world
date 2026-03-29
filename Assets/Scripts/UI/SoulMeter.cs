using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Displays the soul resource as a radial or linear fill image.
    /// Shows vessel dividers and pulses on gain/drain.
    /// </summary>
    public class SoulMeter : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField] private Image[] vesselDividers;

        private Coroutine _fillRoutine;
        private Coroutine _flashRoutine;

        private const int SoulPerVessel = 33;

        public void UpdateSoul(int current, int max)
        {
            if (fillImage == null) return;

            float target = max > 0 ? (float)current / max : 0f;
            bool gained  = target > fillImage.fillAmount;

            if (_fillRoutine != null) StopCoroutine(_fillRoutine);
            _fillRoutine = gained
                ? StartCoroutine(AnimateFill(target, 0.15f, fast: false))
                : StartCoroutine(AnimateFill(target, 0.05f, fast: true));

            UpdateDividers(max);

            if (gained && _flashRoutine == null)
                _flashRoutine = StartCoroutine(BrightnessFlash());
        }

        private void UpdateDividers(int maxSoul)
        {
            if (vesselDividers == null) return;
            int vessels = maxSoul / SoulPerVessel;
            for (int i = 0; i < vesselDividers.Length; i++)
                if (vesselDividers[i] != null)
                    vesselDividers[i].enabled = (i < vessels - 1);
        }

        private IEnumerator AnimateFill(float target, float duration, bool fast)
        {
            float start   = fillImage.fillAmount;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fillImage.fillAmount = Mathf.Lerp(start, target, elapsed / duration);
                yield return null;
            }
            fillImage.fillAmount = target;
            _fillRoutine = null;
        }

        private IEnumerator BrightnessFlash()
        {
            Color normal = fillImage.color;
            fillImage.color = Color.white;
            yield return new WaitForSecondsRealtime(0.08f);
            float elapsed = 0f;
            while (elapsed < 0.3f)
            {
                elapsed += Time.unscaledDeltaTime;
                fillImage.color = Color.Lerp(Color.white, normal, elapsed / 0.3f);
                yield return null;
            }
            fillImage.color = normal;
            _flashRoutine = null;
        }
    }
}
