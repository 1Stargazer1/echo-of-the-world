using System.Collections.Generic;
using UnityEngine;
using Core;
using World;

/// <summary>
/// Abstract base class for all interactive NPCs in the game.
/// Handles dialogue progression, world-state-driven hub migration, and
/// player-proximity interact-prompt visibility.
/// </summary>
/// <remarks>
/// <para>
/// <b>Setup requirement:</b> The <see cref="Collider2D"/> attached to this GameObject
/// <b>must</b> have <c>Is Trigger</c> enabled.  Proximity detection for the interact
/// prompt and future extension hooks depend on <see cref="OnTriggerEnter2D"/> and
/// <see cref="OnTriggerExit2D"/> firing when the player enters or leaves the NPC's
/// influence zone.  A warning is logged at runtime if the collider is not a trigger.
/// </para>
/// <para>
/// Subclasses override <see cref="Interact"/> to inject quest or cutscene logic before
/// or after the base dialogue call.  Override <see cref="Awake"/> and <see cref="Start"/>
/// while still calling <c>base.Awake()</c> / <c>base.Start()</c> to preserve
/// validation and state initialisation.
/// </para>
/// </remarks>
[RequireComponent(typeof(Collider2D))]
public abstract class NPCBase : MonoBehaviour
{
    // ──────────────────────────────────────────────────────────────────────────────
    //  Serialised fields
    // ──────────────────────────────────────────────────────────────────────────────

    [Header("NPC Identity")]
    /// <summary>Stable, scene-unique identifier used by save, event, and quest systems.</summary>
    [SerializeField] protected string npcID;

    [Header("Dialogue")]
    /// <summary>
    /// The dialogue graph currently active for this NPC.
    /// Updated at runtime by <see cref="UpdateDialogueState"/>.
    /// Assign the default (earliest) graph in the Inspector as a fallback.
    /// </summary>
    [SerializeField] protected DialogueGraph currentDialogue;

    /// <summary>
    /// Ordered list of dialogue graphs representing this NPC's conversational
    /// progression.  <see cref="UpdateDialogueState"/> selects the last entry whose
    /// start-node condition is satisfied.
    /// </summary>
    [SerializeField] protected List<DialogueGraph> dialogueProgression = new List<DialogueGraph>();

    [Header("Migration")]
    /// <summary>
    /// Whether the NPC currently resides in the hub refuge rather than the overworld.
    /// Set automatically by <see cref="CheckMigration"/>.
    /// </summary>
    [SerializeField] protected bool isInRefuge;

    /// <summary>
    /// <c>WorldStateManager</c> flag key whose truth triggers this NPC to relocate
    /// to the hub refuge.  Leave empty if the NPC never migrates.
    /// </summary>
    [SerializeField] protected string migrationFlag;

    /// <summary>Destination transform used when the NPC migrates to the hub.</summary>
    [SerializeField] protected Transform hubPosition;

    /// <summary>Original overworld transform, retained for reference by subclasses.</summary>
    [SerializeField] protected Transform worldPosition;

    [Header("Interact Prompt")]
    /// <summary>
    /// World-space UI object shown when the player enters the trigger zone.
    /// May be <c>null</c> if no prompt is needed for this NPC.
    /// </summary>
    [SerializeField] protected GameObject interactPrompt;

    // ──────────────────────────────────────────────────────────────────────────────
    //  Unity lifecycle
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Validates required configuration.  Logs a warning when <see cref="npcID"/> is
    /// empty and when the attached <see cref="Collider2D"/> is not set as a trigger.
    /// </summary>
    protected virtual void Awake()
    {
        if (string.IsNullOrWhiteSpace(npcID))
        {
            Debug.LogWarning(
                $"[NPCBase] '{gameObject.name}' has no npcID assigned. " +
                "Save, event, and quest systems may misbehave.", this);
        }

        var col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogWarning(
                $"[NPCBase] Collider2D on '{gameObject.name}' is not a trigger. " +
                "Set 'Is Trigger = true' in the Inspector for interact-prompt detection to work.", this);
        }
    }

    /// <summary>
    /// Resolves migration state and selects the correct dialogue graph for the
    /// current world state before the first frame.
    /// </summary>
    protected virtual void Start()
    {
        CheckMigration();
        UpdateDialogueState();
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by the player interaction system when the player presses the interact
    /// button while inside this NPC's trigger zone.  Starts <see cref="currentDialogue"/>
    /// via <see cref="DialogueSystem"/>.  No-ops silently when another dialogue is
    /// already running; logs a warning when the system or graph is missing.
    /// </summary>
    public virtual void Interact()
    {
        if (DialogueSystem.Instance == null || currentDialogue == null)
        {
            Debug.LogWarning(
                $"[NPCBase] '{npcID}' on '{gameObject.name}': " +
                "DialogueSystem.Instance or currentDialogue is null — cannot start dialogue.", this);
            return;
        }

        if (DialogueSystem.Instance.IsDialogueActive)
            return;

        DialogueSystem.Instance.StartDialogue(currentDialogue);
    }

    /// <summary>
    /// Checks <see cref="migrationFlag"/> against the current world state.
    /// If the flag is set the NPC is marked as in-refuge, relocated to
    /// <see cref="hubPosition"/>, and <see cref="NarrativeEvents.RaiseNPCMigrated"/>
    /// is fired.  Safe to call multiple times; subsequent calls after migration are
    /// no-ops because the flag remains true.
    /// </summary>
    public void CheckMigration()
    {
        if (string.IsNullOrEmpty(migrationFlag))
            return;

        if (!WorldStateManager.Instance.GetGlobalFlag(migrationFlag))
            return;

        isInRefuge = true;

        if (hubPosition != null)
            transform.position = hubPosition.position;

        NarrativeEvents.RaiseNPCMigrated(npcID);
    }

    /// <summary>
    /// Iterates <see cref="dialogueProgression"/> in forward order and sets
    /// <see cref="currentDialogue"/> to the <b>last</b> graph whose start-node
    /// condition flag is satisfied (or whose start node has no condition flag).
    /// If no graph in the list qualifies the Inspector-assigned value is preserved
    /// unchanged, acting as the unconditional default.
    /// </summary>
    /// <remarks>
    /// This "last valid" strategy means that as more world-state flags are set the NPC
    /// automatically advances to later entries in the list, supporting linear dialogue
    /// progressions without any additional scripting.
    /// </remarks>
    public void UpdateDialogueState()
    {
        DialogueGraph lastValid = null;

        foreach (DialogueGraph graph in dialogueProgression)
        {
            if (graph == null)
                continue;

            DialogueNode startNode = graph.GetStartNode();

            if (startNode == null || string.IsNullOrEmpty(startNode.conditionFlag))
            {
                // Unconditional entry — always available.
                lastValid = graph;
            }
            else if (WorldStateManager.Instance?.GetGlobalFlag(startNode.conditionFlag) == true)
            {
                // Condition satisfied — this graph is eligible.
                lastValid = graph;
            }
        }

        if (lastValid != null)
            currentDialogue = lastValid;
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Trigger callbacks
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Shows the <see cref="interactPrompt"/> when the player enters the trigger zone.
    /// Override to add additional enter behaviour; call <c>base.OnTriggerEnter2D</c>
    /// to preserve prompt logic.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    /// <summary>
    /// Hides the <see cref="interactPrompt"/> when the player leaves the trigger zone.
    /// Does not end active dialogue — the dialogue system manages its own lifetime.
    /// Override to add additional exit behaviour; call <c>base.OnTriggerExit2D</c>
    /// to preserve prompt logic.
    /// </summary>
    /// <param name="other">The collider that exited the trigger.</param>
    protected virtual void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (interactPrompt != null)
            interactPrompt.SetActive(false);
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Protected helpers
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Evaluates a <c>WorldStateManager</c> global flag by name.
    /// </summary>
    /// <param name="flag">
    /// The flag key to check.  When <c>null</c> or empty the condition is treated as
    /// unconditionally satisfied and <c>true</c> is returned.
    /// </param>
    /// <returns>
    /// <c>true</c> if <paramref name="flag"/> is null/empty, or if the flag is
    /// currently set to <c>true</c> in the <c>WorldStateManager</c>.
    /// <c>false</c> when the flag is not set or the <c>WorldStateManager</c> is
    /// unavailable.
    /// </returns>
    protected bool EvaluateCondition(string flag)
    {
        if (string.IsNullOrEmpty(flag))
            return true;

        return WorldStateManager.Instance?.GetGlobalFlag(flag) ?? false;
    }
}
