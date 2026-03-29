using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Core;

/// <summary>
/// Singleton <see cref="MonoBehaviour"/> that drives conversations by traversing
/// <see cref="DialogueGraph"/> nodes. Handles typewriter text reveal, branching choices,
/// world-state conditions, and input routing between gameplay and dialogue modes.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    /// <summary>The singleton instance of the <see cref="DialogueSystem"/>.</summary>
    public static DialogueSystem Instance { get; private set; }

    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private InputReader inputReader;

    /// <summary>Delay in seconds between each character reveal during typewriter playback.</summary>
    [SerializeField] private float typewriterSpeed = 0.03f;

    /// <summary>Gets a value indicating whether a dialogue conversation is currently active.</summary>
    public bool IsDialogueActive { get; private set; }

    private DialogueGraph currentGraph;
    private DialogueNode currentNode;
    private int currentLineIndex;
    private bool isTypewriting;
    private Coroutine typewriterCoroutine;
    private DialogueChoice[] currentValidChoices;

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dialogueBox != null)
            dialogueBox.OnChoiceSelected += SelectChoice;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;

        if (dialogueBox != null)
            dialogueBox.OnChoiceSelected -= SelectChoice;

        // Defensive unsubscribe — safe even if not currently subscribed.
        if (inputReader != null)
            inputReader.OnAdvanceDialogue -= AdvanceLine;
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Begins a dialogue conversation using the provided <see cref="DialogueGraph"/>.
    /// Selects the most appropriate start node based on current world-state conditions:
    /// the declared <c>startNodeID</c> is used when its condition is satisfied; otherwise
    /// the highest-indexed node whose condition is met is chosen, representing the most
    /// advanced dialogue state the player has unlocked.
    /// Does nothing if dialogue is already active or <paramref name="graph"/> is null.
    /// </summary>
    /// <param name="graph">The <see cref="DialogueGraph"/> asset to play through.</param>
    public void StartDialogue(DialogueGraph graph)
    {
        if (IsDialogueActive || graph == null) return;

        currentGraph = graph;
        IsDialogueActive = true;

        // Resolve the start node.
        DialogueNode startNode = graph.GetStartNode();

        if (startNode == null || !EvaluateCondition(startNode.conditionFlag))
        {
            startNode = null;

            if (graph.nodes != null)
            {
                // Walk backwards to find the highest-index node whose condition is met.
                for (int i = graph.nodes.Count - 1; i >= 0; i--)
                {
                    DialogueNode candidate = graph.nodes[i];
                    if (candidate != null && EvaluateCondition(candidate.conditionFlag))
                    {
                        startNode = candidate;
                        break;
                    }
                }
            }
        }

        if (startNode == null)
        {
            Debug.LogWarning($"[DialogueSystem] No valid start node found in graph '{graph.graphID}'.", this);
            EndDialogue();
            return;
        }

        if (inputReader != null)
        {
            inputReader.EnableDialogueInput();
            inputReader.OnAdvanceDialogue += AdvanceLine;
        }

        GameEvents.RaiseDialogueStart();
        ShowNode(startNode);
    }

    /// <summary>
    /// Immediately stops the current dialogue, hides the UI, and restores gameplay input.
    /// Safe to call when no dialogue is active.
    /// </summary>
    public void EndDialogue()
    {
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        isTypewriting = false;
        IsDialogueActive = false;

        // Always unsubscribe — safe even if already unsubscribed.
        if (inputReader != null)
            inputReader.OnAdvanceDialogue -= AdvanceLine;

        if (dialogueBox != null)
        {
            dialogueBox.HideChoices();
            dialogueBox.Hide();
        }

        if (inputReader != null)
            inputReader.EnableGameplayInput();

        GameEvents.RaiseDialogueEnd();

        currentGraph = null;
        currentNode = null;
        currentValidChoices = null;
    }

    // -------------------------------------------------------------------------
    // Node traversal
    // -------------------------------------------------------------------------

    /// <summary>
    /// Activates <paramref name="node"/> as the current node and starts displaying its first line.
    /// </summary>
    private void ShowNode(DialogueNode node)
    {
        currentNode = node;
        currentLineIndex = 0;

        if (dialogueBox != null)
            dialogueBox.HideChoices();

        ShowCurrentLine();
    }

    /// <summary>
    /// Displays the line at <see cref="currentLineIndex"/> through the typewriter coroutine.
    /// Calls <see cref="CompleteNode"/> immediately when the current node has no lines.
    /// </summary>
    private void ShowCurrentLine()
    {
        if (currentNode == null ||
            currentNode.dialogueLines == null ||
            currentNode.dialogueLines.Length == 0)
        {
            CompleteNode();
            return;
        }

        string line = currentNode.dialogueLines[currentLineIndex];

        if (dialogueBox != null)
            dialogueBox.ShowDialogue(currentNode.speakerName, string.Empty);

        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        typewriterCoroutine = StartCoroutine(TypewriterEffect(line));
    }

    /// <summary>
    /// Coroutine that reveals <paramref name="fullText"/> one character at a time,
    /// waiting <see cref="typewriterSpeed"/> real-time seconds between each character
    /// so playback is unaffected by <c>Time.timeScale</c>.
    /// </summary>
    private IEnumerator TypewriterEffect(string fullText)
    {
        isTypewriting = true;

        if (dialogueBox != null)
            dialogueBox.SetTypewriterProgress(fullText, 0);

        for (int i = 0; i <= fullText.Length; i++)
        {
            if (dialogueBox != null)
                dialogueBox.SetTypewriterProgress(fullText, i);

            yield return new WaitForSecondsRealtime(typewriterSpeed);
        }

        isTypewriting = false;
        typewriterCoroutine = null;
    }

    // -------------------------------------------------------------------------
    // Input handlers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Bound to <see cref="InputReader.OnAdvanceDialogue"/>.
    /// If text is still being typed, skips to the end of the current line and waits for the
    /// next input press. Otherwise advances to the next line or calls <see cref="CompleteNode"/>.
    /// </summary>
    private void AdvanceLine()
    {
        if (isTypewriting)
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            isTypewriting = false;

            if (currentNode != null &&
                currentNode.dialogueLines != null &&
                currentLineIndex < currentNode.dialogueLines.Length &&
                dialogueBox != null)
            {
                string fullLine = currentNode.dialogueLines[currentLineIndex];
                dialogueBox.SetTypewriterProgress(fullLine, fullLine.Length);
            }

            // Intentional early return: the next advance input will move past this line.
            return;
        }

        if (currentNode == null) return;

        currentLineIndex++;

        if (currentNode.dialogueLines != null && currentLineIndex < currentNode.dialogueLines.Length)
        {
            ShowCurrentLine();
        }
        else
        {
            CompleteNode();
        }
    }

    // -------------------------------------------------------------------------
    // Node completion and branching
    // -------------------------------------------------------------------------

    /// <summary>
    /// Called once all lines in the current node have been fully displayed.
    /// Applies any completion flag, then either shows filtered choices or advances
    /// to the next node automatically.
    /// </summary>
    private void CompleteNode()
    {
        if (currentNode == null) return;

        if (!string.IsNullOrEmpty(currentNode.setFlagOnComplete) &&
            WorldStateManager.Instance != null)
        {
            WorldStateManager.Instance.SetGlobalFlag(currentNode.setFlagOnComplete, true);
        }

        currentValidChoices = GetValidChoices(currentNode.choices);

        if (currentValidChoices.Length > 0)
        {
            // Suspend advance-line input; the player must click a choice button.
            if (inputReader != null)
                inputReader.OnAdvanceDialogue -= AdvanceLine;

            if (dialogueBox != null)
                dialogueBox.ShowChoices(currentValidChoices);

            return;
        }

        AdvanceToNextNode();
    }

    /// <summary>
    /// Follows <c>currentNode.nextNodeID</c> to the next node if one exists and its
    /// condition is satisfied; otherwise calls <see cref="EndDialogue"/>.
    /// </summary>
    private void AdvanceToNextNode()
    {
        if (currentNode == null || currentGraph == null)
        {
            EndDialogue();
            return;
        }

        if (!string.IsNullOrEmpty(currentNode.nextNodeID))
        {
            DialogueNode next = currentGraph.GetNode(currentNode.nextNodeID);

            if (next != null && EvaluateCondition(next.conditionFlag))
            {
                ShowNode(next);
                return;
            }
        }

        EndDialogue();
    }

    /// <summary>
    /// Called when a choice button is clicked. Applies any flag associated with the choice,
    /// hides the choices panel, restores the advance-line input subscription, and navigates
    /// to the choice's target node (or ends dialogue if no valid target exists).
    /// </summary>
    /// <param name="choiceIndex">
    /// Zero-based index into <see cref="currentValidChoices"/> of the selected choice.
    /// </param>
    private void SelectChoice(int choiceIndex)
    {
        if (currentValidChoices == null ||
            choiceIndex < 0 ||
            choiceIndex >= currentValidChoices.Length)
        {
            Debug.LogWarning(
                $"[DialogueSystem] SelectChoice received out-of-bounds index {choiceIndex} " +
                $"(valid choices count: {currentValidChoices?.Length ?? 0}).", this);
            return;
        }

        DialogueChoice choice = currentValidChoices[choiceIndex];

        if (!string.IsNullOrEmpty(choice.setFlagOnSelect) && WorldStateManager.Instance != null)
            WorldStateManager.Instance.SetGlobalFlag(choice.setFlagOnSelect, true);

        if (dialogueBox != null)
            dialogueBox.HideChoices();

        // Re-enable advance-line input now that button selection is complete.
        if (inputReader != null)
            inputReader.OnAdvanceDialogue += AdvanceLine;

        if (!string.IsNullOrEmpty(choice.nextNodeID) && currentGraph != null)
        {
            DialogueNode next = currentGraph.GetNode(choice.nextNodeID);

            if (next != null && EvaluateCondition(next.conditionFlag))
            {
                ShowNode(next);
                return;
            }
        }

        EndDialogue();
    }

    // -------------------------------------------------------------------------
    // Condition evaluation
    // -------------------------------------------------------------------------

    /// <summary>
    /// Returns <c>true</c> when the world-state flag is set, or when <paramref name="flag"/>
    /// is null or empty (unconditional). Returns <c>false</c> when the
    /// <see cref="WorldStateManager"/> singleton is unavailable.
    /// </summary>
    /// <param name="flag">The flag name to evaluate, or null/empty for no condition.</param>
    private bool EvaluateCondition(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return true;
        return WorldStateManager.Instance != null && WorldStateManager.Instance.GetGlobalFlag(flag);
    }

    /// <summary>
    /// Filters <paramref name="choices"/> to those whose <c>conditionFlag</c> is currently
    /// satisfied. Returns an empty array when <paramref name="choices"/> is null.
    /// </summary>
    /// <param name="choices">The raw choices array from a <see cref="DialogueNode"/>.</param>
    /// <returns>An array containing only choices whose conditions are met.</returns>
    private DialogueChoice[] GetValidChoices(DialogueChoice[] choices)
    {
        if (choices == null) return Array.Empty<DialogueChoice>();
        return choices.Where(c => EvaluateCondition(c.conditionFlag)).ToArray();
    }
}
