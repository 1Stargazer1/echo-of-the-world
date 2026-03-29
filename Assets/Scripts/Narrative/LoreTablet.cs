using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using World;
using Newtonsoft.Json.Linq;

/// <summary>
/// Placed on readable lore inscriptions (stone tablets, murals, ancient signs).
/// When the player interacts, the lore text is displayed via the <see cref="DialogueSystem"/>
/// using a dynamically-built single-node <see cref="DialogueGraph"/>.  First-read state
/// is persisted through <see cref="ISaveable"/> and mirrored into <c>WorldStateManager</c>
/// so that other systems (quests, achievements) can react to discovery.
/// </summary>
/// <remarks>
/// <para>
/// The attached <see cref="Collider2D"/> <b>must</b> have <c>Is Trigger</c> enabled so
/// that proximity detection for the interact prompt fires correctly.
/// </para>
/// <para>
/// If <see cref="displayDuration"/> is greater than zero the dialogue will automatically
/// close after that many real-time seconds.  Set to zero to require explicit player
/// input to dismiss the text.
/// </para>
/// </remarks>
[RequireComponent(typeof(Collider2D))]
public sealed class LoreTablet : MonoBehaviour, ISaveable
{
    // ──────────────────────────────────────────────────────────────────────────────
    //  Serialised fields
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Stable, scene-unique key used as the <see cref="ISaveable.SaveID"/> suffix and
    /// as the base for the <c>WorldStateManager</c> read flag
    /// (<c>LoreTablet_{loreID}_Read</c>).
    /// </summary>
    [SerializeField] private string loreID;

    /// <summary>The inscription text displayed to the player.</summary>
    [SerializeField, TextArea(3, 10)] private string loreText;

    /// <summary>
    /// World-space UI object shown when the player enters the proximity trigger.
    /// May be <c>null</c> if no prompt GameObject is needed.
    /// </summary>
    [SerializeField] private GameObject interactPrompt;

    /// <summary>
    /// When greater than zero the dialogue automatically closes after this many
    /// real-time seconds.  Set to <c>0</c> to require the player to dismiss the text.
    /// </summary>
    [SerializeField] private float displayDuration = 0f;

    // ──────────────────────────────────────────────────────────────────────────────
    //  Runtime state
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Whether the player has already read this tablet at least once.
    /// Persisted via <see cref="ISaveable"/> and restored on load.
    /// </summary>
    private bool hasBeenRead;

    // ──────────────────────────────────────────────────────────────────────────────
    //  ISaveable
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Unique save-system key for this tablet.
    /// Format: <c>LoreTablet_{loreID}</c>.
    /// </summary>
    public string SaveID => $"LoreTablet_{loreID}";

    // ──────────────────────────────────────────────────────────────────────────────
    //  Unity lifecycle
    // ──────────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(loreID))
        {
            Debug.LogWarning(
                $"[LoreTablet] '{gameObject.name}' has no loreID set. " +
                "Save and world-state tracking will not work correctly.", this);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by the player interaction system.  Marks the tablet as read on first
    /// interaction, raises <see cref="NarrativeEvents.RaiseLoreRead"/>, then displays
    /// the lore text through the <see cref="DialogueSystem"/>.
    /// If <see cref="displayDuration"/> is positive the dialogue auto-closes after
    /// that many real-time seconds.
    /// </summary>
    public void Interact()
    {
        if (!hasBeenRead)
        {
            hasBeenRead = true;
            WorldStateManager.Instance?.SetGlobalFlag($"LoreTablet_{loreID}_Read", true);
            NarrativeEvents.RaiseLoreRead(loreID);
        }

        DialogueGraph tempGraph = BuildLoreGraph();

        if (DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.StartDialogue(tempGraph);

            if (displayDuration > 0f)
                StartCoroutine(AutoClose(displayDuration));
        }
        else
        {
            Debug.LogWarning(
                $"[LoreTablet] DialogueSystem not found; cannot display lore for tablet '{loreID}'.", this);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  ISaveable implementation
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Captures the read state of this tablet for persistence.
    /// </summary>
    /// <returns>A serialisable <see cref="LoreTabletSaveData"/> instance.</returns>
    public object CaptureState()
    {
        return new LoreTabletSaveData { hasBeenRead = this.hasBeenRead };
    }

    /// <summary>
    /// Restores the read state from a previously captured snapshot.
    /// Handles both direct <see cref="LoreTabletSaveData"/> instances and
    /// <see cref="JObject"/> values produced by Newtonsoft JSON deserialisation.
    /// </summary>
    /// <param name="state">
    /// The state object returned by a prior call to <see cref="CaptureState"/>,
    /// or a <see cref="JObject"/> when loaded from a JSON save file.
    /// </param>
    public void RestoreState(object state)
    {
        LoreTabletSaveData saveData = null;

        if (state is LoreTabletSaveData direct)
        {
            saveData = direct;
        }
        else if (state is JObject jObj)
        {
            saveData = jObj.ToObject<LoreTabletSaveData>();
        }

        if (saveData != null)
            hasBeenRead = saveData.hasBeenRead;
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Trigger callbacks
    // ──────────────────────────────────────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (interactPrompt != null)
            interactPrompt.SetActive(false);
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Private helpers
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Constructs a transient single-node <see cref="DialogueGraph"/> containing the
    /// lore text.  Lore tablets have no speaker name and no branching choices.
    /// The graph is created via <see cref="ScriptableObject.CreateInstance{T}"/> and
    /// is never saved as an asset; it exists only for the duration of one interaction.
    /// </summary>
    /// <returns>A fully configured, ready-to-start <see cref="DialogueGraph"/>.</returns>
    private DialogueGraph BuildLoreGraph()
    {
        var node = new DialogueNode
        {
            nodeID       = "lore_display",
            speakerName  = string.Empty,
            dialogueLines = new[] { loreText },
            choices      = Array.Empty<DialogueChoice>(),
            nextNodeID   = string.Empty
        };

        DialogueGraph tempGraph = ScriptableObject.CreateInstance<DialogueGraph>();
        tempGraph.graphID    = loreID;
        tempGraph.startNodeID = node.nodeID;
        tempGraph.nodes      = new List<DialogueNode> { node };

        return tempGraph;
    }

    /// <summary>
    /// Waits <paramref name="seconds"/> real-time seconds then closes the dialogue if
    /// it is still active.  Uses <see cref="WaitForSecondsRealtime"/> so that the
    /// timer is unaffected by pausing or slow-motion effects applied to
    /// <see cref="Time.timeScale"/>.
    /// </summary>
    /// <param name="seconds">Delay in real-world seconds before auto-close.</param>
    private IEnumerator AutoClose(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);

        if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsDialogueActive)
            DialogueSystem.Instance.EndDialogue();
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Nested save-data type
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Plain-old-data container serialised by the save system to persist
    /// whether this tablet has ever been read.
    /// </summary>
    [Serializable]
    private class LoreTabletSaveData
    {
        /// <summary><c>true</c> if the player has read this tablet at least once.</summary>
        public bool hasBeenRead;
    }
}
