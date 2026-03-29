using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace UI
{
    /// <summary>
    /// Title screen with three save slots, new game, continue, settings, and quit.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private CanvasGroup[]     saveSlotPanels;
        [SerializeField] private TextMeshProUGUI[] slotInfoTexts;
        [SerializeField] private Button            newGameButton;
        [SerializeField] private Button            continueButton;
        [SerializeField] private Button            settingsButton;
        [SerializeField] private Button            quitButton;
        [SerializeField] private CanvasGroup       rootCanvas;
        [SerializeField] private float             fadeDuration = 0.5f;

        private int _selectedSlot = 0;

        private void Awake()
        {
            PopulateSlots();
            SetupButtons();
        }

        private void OnEnable() => StartCoroutine(FadeIn());

        private void PopulateSlots()
        {
            var saveSystem = ServiceLocator.Get<SaveSystem>();
            if (saveSystem == null || slotInfoTexts == null) return;

            for (int i = 0; i < Mathf.Min(slotInfoTexts.Length, 3); i++)
            {
                var info = saveSystem.GetSaveSlotInfo(i);
                if (slotInfoTexts[i] != null)
                    slotInfoTexts[i].text = info ?? "Empty";

                int slot = i;
                var panel = i < saveSlotPanels.Length ? saveSlotPanels[i] : null;
                if (panel != null)
                {
                    var btn = panel.GetComponentInChildren<Button>();
                    btn?.onClick.AddListener(() => _selectedSlot = slot);
                }
            }
        }

        private void SetupButtons()
        {
            newGameButton?.onClick.AddListener(() => StartNewGame(_selectedSlot));
            continueButton?.onClick.AddListener(() => Continue(_selectedSlot));
            settingsButton?.onClick.AddListener(OpenSettings);
            quitButton?.onClick.AddListener(Quit);
        }

        private void StartNewGame(int slot)
        {
            var saveSystem = ServiceLocator.Get<SaveSystem>();
            saveSystem?.DeleteSave(slot);
            ServiceLocator.Get<SceneLoader>()?.LoadScene("Bootstrap");
        }

        private void Continue(int slot)
        {
            var saveSystem = ServiceLocator.Get<SaveSystem>();
            if (saveSystem == null || !saveSystem.HasSave(slot))
            {
                StartNewGame(slot);
                return;
            }
            saveSystem.LoadGame(slot);
            ServiceLocator.Get<SceneLoader>()?.LoadScene("Bootstrap");
        }

        private void OpenSettings()
        {
            // TODO: open settings panel
        }

        private void Quit() => Application.Quit();

        private IEnumerator FadeIn()
        {
            if (rootCanvas == null) yield break;
            rootCanvas.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                rootCanvas.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                yield return null;
            }
            rootCanvas.alpha = 1f;
        }
    }
}
