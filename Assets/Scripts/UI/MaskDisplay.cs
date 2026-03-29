using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Renders player HP masks as a row of sprite icons.
    /// Animates the lost pip with a punch-scale when a mask is taken.
    /// </summary>
    public class MaskDisplay : MonoBehaviour
    {
        [SerializeField] private Sprite fullMaskSprite;
        [SerializeField] private Sprite emptyMaskSprite;
        [SerializeField] private Transform maskContainer;
        [SerializeField] private GameObject maskPipPrefab;

        private readonly List<Image> _maskImages = new List<Image>();
        private int _lastMax = -1;

        public void UpdateMasks(int current, int max)
        {
            if (max != _lastMax)
            {
                BuildMaskPips(max);
                _lastMax = max;
            }

            for (int i = 0; i < _maskImages.Count; i++)
            {
                bool isFull = i < current;
                _maskImages[i].sprite = isFull ? fullMaskSprite : emptyMaskSprite;

                // Animate the pip that was just lost
                if (!isFull && i == current)
                    StartCoroutine(PunchScale(_maskImages[i].transform));
            }
        }

        private void BuildMaskPips(int count)
        {
            // Remove existing
            foreach (var img in _maskImages)
                if (img != null) Destroy(img.gameObject);
            _maskImages.Clear();

            for (int i = 0; i < count; i++)
            {
                var go  = maskPipPrefab != null
                    ? Instantiate(maskPipPrefab, maskContainer)
                    : new GameObject("Mask_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(maskContainer, false);
                var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
                img.sprite = fullMaskSprite;
                _maskImages.Add(img);
            }
        }

        private IEnumerator PunchScale(Transform t)
        {
            Vector3 original = t.localScale;
            float elapsed = 0f;
            float duration = 0.2f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = 1f + Mathf.Sin(elapsed / duration * Mathf.PI) * 0.4f;
                t.localScale = original * s;
                yield return null;
            }
            t.localScale = original;
        }
    }
}
