using System.Collections;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// World-space interact indicator that follows a target transform.
    /// Shown by IInteractable objects when the player is nearby.
    /// </summary>
    public class InteractPrompt : MonoBehaviour
    {
        [SerializeField] private CanvasGroup     canvas;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private float           fadeDuration = 0.15f;

        private Transform _target;
        private Vector3   _offset;
        private Camera    _cam;
        private Coroutine _fadeRoutine;
        private RectTransform _rt;

        private void Awake()
        {
            _cam = Camera.main;
            _rt  = GetComponent<RectTransform>();
            if (canvas != null) canvas.alpha = 0f;
        }

        private void Update()
        {
            if (_target == null) return;
            if (_cam == null) return;

            Vector3 screenPos = _cam.WorldToScreenPoint(_target.position + _offset);
            screenPos.x = Mathf.Clamp(screenPos.x, 20f, Screen.width  - 20f);
            screenPos.y = Mathf.Clamp(screenPos.y, 20f, Screen.height - 20f);

            if (_rt != null)
                _rt.position = screenPos;
        }

        public void Show(Transform target, string text, Vector3 worldOffset = default)
        {
            _target = target;
            _offset = worldOffset;
            if (promptText != null) promptText.text = text;

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(Fade(canvas?.alpha ?? 0f, 1f));
        }

        public void Hide()
        {
            _target = null;
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(Fade(canvas?.alpha ?? 1f, 0f));
        }

        private IEnumerator Fade(float from, float to)
        {
            if (canvas == null) yield break;
            float elapsed = 0f;
            canvas.alpha = from;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvas.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
                yield return null;
            }
            canvas.alpha = to;
            _fadeRoutine = null;
        }
    }
}
