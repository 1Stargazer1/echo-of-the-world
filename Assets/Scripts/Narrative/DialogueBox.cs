using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// MonoBehaviour that controls the dialogue UI panel.
/// Handles speaker name display, typewriter text reveal, choice buttons,
/// and alpha-based fade transitions using unscaled time so they work during pause.
/// </summary>
public class DialogueBox : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private GameObject choicesPanel;
    [SerializeField] private List<Button> choiceButtons;    // pre-instantiated in prefab
    [SerializeField] private TextMeshProUGUI[] choiceTexts; // parallel to choiceButtons

    [SerializeField] private float fadeDuration = 0.2f;

    /// <summary>
    /// Raised when a choice button is clicked.
    /// The integer argument is the index within the filtered valid-choices array passed to
    /// <see cref="ShowChoices"/>.
    /// </summary>
    public event Action<int> OnChoiceSelected;

    private Coroutine activeFade;

    /// <summary>Gets a value indicating whether the panel is currently fully visible (alpha &gt;= 1).</summary>
    public bool IsVisible => canvasGroup != null && canvasGroup.alpha >= 1f;

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Start fully hidden and non-interactive.
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        HideChoices();
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Sets the speaker name and dialogue text, then fades the panel in if it is not yet visible.
    /// Pass an empty string for <paramref name="speaker"/> to hide the speaker label entirely.
    /// </summary>
    /// <param name="speaker">The name of the speaking character, or empty to hide the label.</param>
    /// <param name="line">The dialogue line to display immediately (before any typewriter effect).</param>
    public void ShowDialogue(string speaker, string line)
    {
        if (speakerNameText != null)
        {
            bool hasSpeaker = !string.IsNullOrEmpty(speaker);
            speakerNameText.gameObject.SetActive(hasSpeaker);
            speakerNameText.text = hasSpeaker ? speaker : string.Empty;
        }

        if (dialogueText != null)
            dialogueText.text = line;

        if (!IsVisible)
            FadeIn();
    }

    /// <summary>
    /// Updates the visible character count using TMP's <c>maxVisibleCharacters</c> property,
    /// avoiding a string allocation every frame compared to <c>Substring</c>.
    /// The full text is assigned once so TMP can build its mesh; only the visible count changes.
    /// </summary>
    /// <param name="fullText">The complete text of the current dialogue line.</param>
    /// <param name="charCount">How many characters should currently be visible (0 = none).</param>
    public void SetTypewriterProgress(string fullText, int charCount)
    {
        if (dialogueText == null) return;

        dialogueText.text = fullText;
        dialogueText.maxVisibleCharacters = Mathf.Clamp(charCount, 0, fullText != null ? fullText.Length : 0);
    }

    /// <summary>
    /// Populates and shows the choice buttons from a pre-filtered (condition-checked) array.
    /// Buttons beyond the length of <paramref name="choices"/> are deactivated.
    /// Logs a warning and returns early if no buttons have been configured.
    /// </summary>
    /// <param name="choices">The valid choices to display. Must not exceed the number of pre-built buttons.</param>
    public void ShowChoices(DialogueChoice[] choices)
    {
        if (choiceButtons == null || choiceButtons.Count == 0)
        {
            Debug.LogWarning("[DialogueBox] ShowChoices called but choiceButtons list is null or empty.", this);
            return;
        }

        if (choices == null)
            choices = Array.Empty<DialogueChoice>();

        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (choiceButtons[i] == null) continue;

            if (i < choices.Length)
            {
                choiceButtons[i].gameObject.SetActive(true);

                if (choiceTexts != null && i < choiceTexts.Length && choiceTexts[i] != null)
                    choiceTexts[i].text = choices[i].choiceText;

                choiceButtons[i].onClick.RemoveAllListeners();

                int capturedIndex = i; // capture by value for the closure
                choiceButtons[i].onClick.AddListener(() => OnChoiceSelected?.Invoke(capturedIndex));
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }

        if (choicesPanel != null)
            choicesPanel.SetActive(true);
    }

    /// <summary>Deactivates all choice buttons and hides the choices panel.</summary>
    public void HideChoices()
    {
        if (choiceButtons != null)
        {
            foreach (Button btn in choiceButtons)
            {
                if (btn != null)
                    btn.gameObject.SetActive(false);
            }
        }

        if (choicesPanel != null)
            choicesPanel.SetActive(false);
    }

    /// <summary>
    /// Fades the dialogue panel out to alpha 0 and disables raycasts and interaction.
    /// Any in-progress fade is cancelled before starting the new one.
    /// </summary>
    public void Hide()
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (activeFade != null)
            StopCoroutine(activeFade);

        activeFade = StartCoroutine(FadeCoroutine(0f));
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Fades the panel in to alpha 1 and enables raycasts and interaction.
    /// Any in-progress fade is cancelled before starting the new one.
    /// </summary>
    private void FadeIn()
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (activeFade != null)
            StopCoroutine(activeFade);

        activeFade = StartCoroutine(FadeCoroutine(1f));
    }

    /// <summary>
    /// Lerps <see cref="CanvasGroup.alpha"/> from its current value to <paramref name="targetAlpha"/>
    /// over <see cref="fadeDuration"/> seconds using <see cref="Time.unscaledDeltaTime"/> so that
    /// fades work correctly when the game is paused (Time.timeScale == 0).
    /// </summary>
    private IEnumerator FadeCoroutine(float targetAlpha)
    {
        if (canvasGroup == null) yield break;

        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        activeFade = null;
    }
}
