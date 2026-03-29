using System;
using System.Collections.Generic;
using UnityEngine;
using Core;
using Progression;
using World;

/// <summary>
/// Attach to any enemy, environmental object, or NPC that can be struck by the
/// Dream Nail ability to reveal hidden lore and, optionally, award Essence.
/// </summary>
/// <remarks>
/// <para>
/// Call <see cref="OnDreamNailHit"/> from the player's Dream Nail attack handler
/// (e.g., by iterating <c>IDreamNailTarget</c> components in the hit collider, or
/// via a direct component reference).
/// </para>
/// <para>
/// Lore text is always shown on every valid hit.  Essence is only granted once per
/// source object: once <c>Essence_Collected_{sourceID}</c> is set in the
/// <c>WorldStateManager</c> the essence reward is suppressed on subsequent hits
/// while the flavour text continues to appear.
/// </para>
/// <para>
/// If <see cref="requiresDreamNail"/> is <c>true</c> (the default) and the player
/// has not yet acquired the Dream Nail ability the method returns immediately with
/// no visible effect, preserving the sense of mystery until the ability is earned.
/// </para>
/// </remarks>
public class DreamNailInteract : MonoBehaviour
{
    // ──────────────────────────────────────────────────────────────────────────────
    //  Serialised fields
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The hidden thought or memory revealed when the Dream Nail strikes this object.
    /// Displayed as a single dialogue line with the speaker label "[Dream Essence]".
    /// </summary>
    [SerializeField, TextArea(3, 10)] private string essenceText;

    /// <summary>
    /// When <c>true</c> (default) the interaction only triggers if the player
    /// possesses the <see cref="AbilityType.DreamNail"/> ability.
    /// Set to <c>false</c> to allow hits regardless of ability ownership (useful for
    /// tutorial objects or scripted sequences).
    /// </summary>
    [SerializeField] private bool requiresDreamNail = true;

    /// <summary>
    /// Amount of Essence awarded on first hit.  Set to <c>0</c> for lore-only
    /// targets (shades, spirits with no reward).  Set to a positive value for dream
    /// bosses or significant memory objects.
    /// </summary>
    [SerializeField] private int essenceAmount = 0;

    /// <summary>
    /// Stable, scene-unique identifier for this source used to key the world-state
    /// flag (<c>Essence_Collected_{sourceID}</c>) and the
    /// <see cref="NarrativeEvents.RaiseEssenceCollected"/> event.
    /// Must be non-empty for essence-granting objects; may be empty for lore-only
    /// targets where no flag tracking is needed.
    /// </summary>
    [SerializeField] private string sourceID;

    // ──────────────────────────────────────────────────────────────────────────────
    //  Unity lifecycle
    // ──────────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (essenceAmount > 0 && string.IsNullOrWhiteSpace(sourceID))
        {
            Debug.LogWarning(
                $"[DreamNailInteract] '{gameObject.name}' has essenceAmount > 0 but no sourceID. " +
                "Essence will be granted on every hit because the collected flag cannot be stored.", this);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Invoke from the player's Dream Nail attack resolution code when this object is
    /// struck.  Performs an ability check, displays lore text through the dialogue
    /// system, and awards Essence on the first successful hit.
    /// </summary>
    /// <remarks>
    /// <list type="number">
    ///   <item>
    ///     <description>
    ///       If <see cref="requiresDreamNail"/> is <c>true</c> and the player does not
    ///       have <see cref="AbilityType.DreamNail"/>, the method returns immediately.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///       A transient single-node <see cref="DialogueGraph"/> is built and started
    ///       via <see cref="DialogueSystem"/> to display <see cref="essenceText"/>.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///       If <see cref="essenceAmount"/> is positive and Essence has not yet been
    ///       collected from this source, the collected flag is set and
    ///       <see cref="NarrativeEvents.RaiseEssenceCollected"/> is raised.
    ///     </description>
    ///   </item>
    /// </list>
    /// </remarks>
    public void OnDreamNailHit()
    {
        // ── 1. Ability gate ──────────────────────────────────────────────────────
        if (requiresDreamNail)
        {
            bool hasDreamNail = AbilityManager.Instance?.HasAbility(AbilityType.DreamNail) ?? false;
            if (!hasDreamNail)
                return;
        }

        // ── 2. Display lore text ─────────────────────────────────────────────────
        DialogueGraph tempGraph = BuildEssenceGraph();

        if (DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.StartDialogue(tempGraph);
        }
        else
        {
            Debug.LogWarning(
                $"[DreamNailInteract] DialogueSystem not found; cannot display essence text for '{sourceID}'.", this);
        }

        // ── 3. Grant Essence (first hit only) ────────────────────────────────────
        if (essenceAmount <= 0)
            return;

        bool alreadyCollected = !string.IsNullOrEmpty(sourceID)
            && (WorldStateManager.Instance?.GetGlobalFlag($"Essence_Collected_{sourceID}") ?? false);

        if (alreadyCollected)
            return;

        if (!string.IsNullOrEmpty(sourceID))
            WorldStateManager.Instance?.SetGlobalFlag($"Essence_Collected_{sourceID}", true);

        NarrativeEvents.RaiseEssenceCollected(sourceID, essenceAmount);
    }

    // ──────────────────────────────────────────────────────────────────────────────
    //  Public properties
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns <c>true</c> when <see cref="sourceID"/> is non-empty and the
    /// <c>Essence_Collected_{sourceID}</c> flag has been set in the
    /// <c>WorldStateManager</c>, indicating the player has already obtained Essence
    /// from this source.
    /// </summary>
    public bool HasBeenDreamNailed =>
        !string.IsNullOrEmpty(sourceID)
        && (WorldStateManager.Instance?.GetGlobalFlag($"Essence_Collected_{sourceID}") ?? false);

    // ──────────────────────────────────────────────────────────────────────────────
    //  Private helpers
    // ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Constructs a transient single-node <see cref="DialogueGraph"/> for this
    /// Dream Nail interaction.  The speaker label "[Dream Essence]" differentiates
    /// these messages from normal NPC dialogue in the UI.
    /// </summary>
    /// <returns>A fully configured, ready-to-start <see cref="DialogueGraph"/>.</returns>
    private DialogueGraph BuildEssenceGraph()
    {
        var node = new DialogueNode
        {
            nodeID        = "dream_essence_display",
            speakerName   = "[Dream Essence]",
            dialogueLines = new[] { essenceText },
            choices       = Array.Empty<DialogueChoice>(),
            nextNodeID    = string.Empty
        };

        DialogueGraph tempGraph = ScriptableObject.CreateInstance<DialogueGraph>();
        tempGraph.graphID     = string.IsNullOrEmpty(sourceID) ? "dream_essence" : $"dream_essence_{sourceID}";
        tempGraph.startNodeID = node.nodeID;
        tempGraph.nodes       = new List<DialogueNode> { node };

        return tempGraph;
    }
}
