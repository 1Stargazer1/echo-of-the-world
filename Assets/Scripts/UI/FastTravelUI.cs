using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using World;
using Core;

namespace UI
{
    /// <summary>
    /// Fast-travel destination picker UI. Opened by FastTravelStation.
    /// </summary>
    public class FastTravelUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Transform   buttonContainer;
        [SerializeField] private GameObject  buttonPrefab;

        private FastTravelStation _station;
        private readonly List<GameObject> _buttons = new List<GameObject>();

        private void Awake()
        {
            ServiceLocator.Register<FastTravelUI>(this);
            Close();
        }

        private void OnDestroy() => ServiceLocator.Unregister<FastTravelUI>();

        public void Open(FastTravelStation from)
        {
            _station = from;
            BuildButtons();
            if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.interactable = true; canvasGroup.blocksRaycasts = true; }
            Time.timeScale = 0f;
        }

        public void Close()
        {
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.interactable = false; canvasGroup.blocksRaycasts = false; }
            Time.timeScale = 1f;
        }

        private void BuildButtons()
        {
            foreach (var b in _buttons) if (b != null) Destroy(b);
            _buttons.Clear();

            foreach (var station in FastTravelStation.AllStations)
            {
                if (station == _station) continue;
                var go = Instantiate(buttonPrefab, buttonContainer);
                _buttons.Add(go);

                var txt = go.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = station.DisplayName;

                var btn = go.GetComponent<Button>();
                var s   = station;
                btn?.onClick.AddListener(() => { _station.TravelTo(s.gameObject.scene.name); Close(); });
            }
        }
    }
}
