using System;

/// <summary>
/// Represents a single branching choice presented to the player at the end of a
/// <see cref="DialogueNode"/>'s line sequence.  Each choice can be gated behind a
/// world-state flag and can set a flag when selected, allowing quest progression to
/// be driven entirely through the dialogue system.
/// </summary>
[Serializable]
public class DialogueChoice
{
    /// <summary>
    /// The text displayed to the player for this choice in the choice menu.
    /// </summary>
    public string choiceText;

    /// <summary>
    /// The <see cref="DialogueNode.nodeID"/> of the node the dialogue system should
    /// navigate to when the player selects this choice.
    /// </summary>
    public string nextNodeID;

    /// <summary>
    /// A <c>WorldStateManager</c> flag key used to conditionally show this choice.
    /// When non-empty the choice is only displayed if the flag is currently <c>true</c>.
    /// Leave empty to always display the choice.
    /// </summary>
    public string conditionFlag;

    /// <summary>
    /// A <c>WorldStateManager</c> flag key to set to <c>true</c> when this choice is
    /// selected by the player.  Leave empty if no flag should be modified on selection.
    /// </summary>
    public string setFlagOnSelect;

    /// <summary>
    /// Initialises a new <see cref="DialogueChoice"/> with the minimum required data.
    /// Intended for use in editor tooling and unit tests.
    /// </summary>
    /// <param name="text">The display text shown to the player.</param>
    /// <param name="nextID">The node ID to branch to on selection.</param>
    public DialogueChoice(string text, string nextID)
    {
        choiceText  = text;
        nextNodeID  = nextID;
        conditionFlag   = string.Empty;
        setFlagOnSelect = string.Empty;
    }
}
