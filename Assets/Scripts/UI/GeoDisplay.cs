using System.Collections;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Animated currency counter. Counts up when geo is collected,
    /// bounces the icon on change.
    /// </summary>
    public class GeoDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI geoText;
        [SerializeField] private Transform       geoIcon;

        private int _displayedGeo;
        private Coroutine _countRoutine;
        private Coroutine _bounceRoutine;

        public void UpdateGeo(int delta, int total)
        {
            if (total > _displayedGeo)
            {
                if (_countRoutine != null) StopCoroutine(_countRoutine);
                _countRoutine = StartCoroutine(CountUp(total));
            }
            else
            {
                _displayedGeo = total;
                if (geoText != null) geoText.text = total.ToString();
            }

            if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
            if (geoIcon != null) _bounceRoutine = StartCoroutine(BounceIcon());
        }

        private IEnumerator CountUp(int target)
        {
            float duration = 0.5f;
            float elapsed  = 0f;
            int   start    = _displayedGeo;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                int displayed = Mathf.RoundToInt(Mathf.Lerp(start, target, elapsed / duration));
                if (geoText != null) geoText.text = displayed.ToString();
                yield return null;
            }
            _displayedGeo = target;
            if (geoText != null) geoText.text = target.ToString();
            _countRoutine = null;
        }

        private IEnumerator BounceIcon()
        {
            if (geoIcon == null) yield break;
            Vector3 original = geoIcon.localScale;
            float   elapsed  = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = 1f + Mathf.Sin(elapsed / 0.25f * Mathf.PI) * 0.3f;
                geoIcon.localScale = original * s;
                yield return null;
            }
            geoIcon.localScale = original;
            _bounceRoutine = null;
        }
    }
}
