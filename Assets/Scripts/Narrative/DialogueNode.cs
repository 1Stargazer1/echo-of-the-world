using System;

/// <summary>
/// A single node in a <see cref="DialogueGraph"/>.  A node holds one or more lines of
/// dialogue that are presented to the player sequentially.  After all lines have been
/// shown the system either presents a choice menu (when <see cref="choices"/> is
/// populated) or automatically advances to <see cref="nextNodeID"/>.
/// </summary>
[Serializable]
public class DialogueNode
{
    /// <summary>
    /// Unique identifier for this node within its owning <see cref="DialogueGraph"/>.
    /// Used by <see cref="DialogueGraph.GetNode"/> and referenced by
    /// <see cref="DialogueChoice.nextNodeID"/> and <see cref="nextNodeID"/>.
    /// </summary>
    public string nodeID;

    /// <summary>
    /// The display name of the character speaking the lines in this node.
    /// Shown in the speaker name label of the dialogue UI.
    /// </summary>
    public string speakerName;

    /// <summary>
    /// The ordered sequence of dialogue lines for this node.  The dialogue system
    /// advances through these one at a time on each <c>AdvanceLine</c> call before
    /// transitioning to choices or the next node.
    /// </summary>
    public string[] dialogueLines;

    /// <summary>
    /// The choices presented to the player after all <see cref="dialogueLines"/> have
    /// been displayed.  When non-empty the player must select a choice to continue;
    /// <see cref="nextNodeID"/> is ignored.  When empty or <c>null</c> the system
    /// advances automatically to <see cref="nextNodeID"/>.
    /// </summary>
    public DialogueChoice[] choices;

    /// <summary>
    /// The <see cref="DialogueNode.nodeID"/> of the node to advance to automatically
    /// when <see cref="choices"/> is empty or <c>null</c>.  Leave empty to end the
    /// conversation when there are no choices.
    /// </summary>
    public string nextNodeID;

    /// <summary>
    /// A <c>WorldStateManager</c> flag key used to gate access to this node.
    /// When non-empty the node is only reachable if the flag is currently <c>true</c>.
    /// Leave empty to make the node unconditionally accessible.
    /// </summary>
    public string conditionFlag;

    /// <summary>
    /// A <c>WorldStateManager</c> flag key to set to <c>true</c> once all
    /// <see cref="dialogueLines"/> in this node have been shown to the player.
    /// Leave empty if no flag should be set on completion.
    /// </summary>
    public string setFlagOnComplete;

    /// <summary>
    /// Returns <c>true</c> when this node has at least one <see cref="DialogueChoice"/>
    /// and should display the choice menu after its lines finish.
    /// </summary>
    public bool HasChoices() => choices != null && choices.Length > 0;

    /// <summary>
    /// Returns <c>true</c> when <see cref="nextNodeID"/> is non-null and non-empty,
    /// indicating the dialogue can auto-advance to another node.
    /// </summary>
    public bool HasNextNode() => !string.IsNullOrEmpty(nextNodeID);
}
