using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace UI
{
    /// <summary>
    /// Pause menu with tab navigation (Inventory, Map, Abilities, Settings).
    /// Handles Time.timeScale and input action map switching.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private InputReader inputReader;
        [SerializeField] private CanvasGroup pauseCanvas;
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private GameObject abilitiesPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private TextMeshProUGUI[] tabLabels;
        [SerializeField] private float fadeDuration = 0.15f;

        private bool _isPaused;

        private void Awake()
        {
            if (pauseCanvas != null) pauseCanvas.alpha = 0f;
        }

        private void OnEnable()  => inputReader.OnPause += TogglePause;
        private void OnDisable() => inputReader.OnPause -= TogglePause;

        public void TogglePause()
        {
            if (_isPaused) Resume();
            else           Pause();
        }

        public void Pause()
        {
            _isPaused = true;
            Time.timeScale = 0f;
            inputReader.EnableUIMap();
            ShowTab(0); // default to Inventory
            StopAllCoroutines();
            StartCoroutine(FadeCanvas(0f, 1f));
        }

        public void Resume()
        {
            _isPaused = false;
            Time.timeScale = 1f;
            inputReader.EnableGameplayMap();
            StopAllCoroutines();
            StartCoroutine(FadeCanvas(1f, 0f));
        }

        public void ShowTab(int index)
        {
            SetPanelActive(inventoryPanel,  index == 0);
            SetPanelActive(mapPanel,        index == 1);
            SetPanelActive(abilitiesPanel,  index == 2);
            SetPanelActive(settingsPanel,   index == 3);
        }

        public void Quit()
        {
            Time.timeScale = 1f;
            ServiceLocator.Get<SceneLoader>()?.LoadScene("MainMenu");
        }

        // ── Internals ─────────────────────────────────────────────────────────────

        private void SetPanelActive(GameObject panel, bool active)
        {
            if (panel != null) panel.SetActive(active);
        }

        private IEnumerator FadeCanvas(float from, float to)
        {
            if (pauseCanvas == null) yield break;
            float elapsed = 0f;
            pauseCanvas.alpha          = from;
            pauseCanvas.interactable   = false;
            pauseCanvas.blocksRaycasts = false;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                pauseCanvas.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
                yield return null;
            }
            pauseCanvas.alpha          = to;
            pauseCanvas.interactable   = to > 0.5f;
            pauseCanvas.blocksRaycasts = to > 0.5f;
        }
    }
}
