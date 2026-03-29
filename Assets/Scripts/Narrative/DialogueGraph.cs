using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A <see cref="ScriptableObject"/> asset that represents a complete branching dialogue
/// conversation as a directed graph of <see cref="DialogueNode"/> objects.  Assign this
/// asset to an NPC or trigger to define its conversational content.
/// </summary>
[CreateAssetMenu(fileName = "NewDialogueGraph", menuName = "Game/Narrative/Dialogue Graph")]
public class DialogueGraph : ScriptableObject
{
    /// <summary>
    /// A unique identifier for this graph used to reference it from other systems
    /// such as <see cref="NPCQuestline"/>.
    /// </summary>
    public string graphID;

    /// <summary>
    /// The <see cref="DialogueNode.nodeID"/> of the node that should be loaded first
    /// when this conversation is started.
    /// </summary>
    public string startNodeID;

    /// <summary>
    /// All nodes that make up this dialogue graph.  Nodes may be referenced by their
    /// <see cref="DialogueNode.nodeID"/> via <see cref="GetNode"/>.
    /// </summary>
    public List<DialogueNode> nodes = new List<DialogueNode>();

    /// <summary>
    /// Searches the node list for a node whose <see cref="DialogueNode.nodeID"/> matches
    /// <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The node ID to look up.</param>
    /// <returns>
    /// The matching <see cref="DialogueNode"/>, or <c>null</c> if no node with the given
    /// ID exists in this graph.
    /// </returns>
    public DialogueNode GetNode(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        DialogueNode result = nodes?.FirstOrDefault(n => n != null && n.nodeID == id);

#if UNITY_EDITOR
        if (result == null)
            Debug.LogWarning($"[DialogueGraph] Node '{id}' not found in graph '{graphID}'.", this);
#endif
        return result;
    }

    /// <summary>
    /// Convenience method that returns the node identified by <see cref="startNodeID"/>.
    /// </summary>
    /// <returns>
    /// The starting <see cref="DialogueNode"/>, or <c>null</c> if <see cref="startNodeID"/>
    /// is not set or does not match any node.
    /// </returns>
    public DialogueNode GetStartNode() => GetNode(startNodeID);

    /// <summary>
    /// Performs a basic integrity check on the graph.
    /// </summary>
    /// <returns>
    /// <c>true</c> when the graph has a non-empty <see cref="graphID"/>, at least one
    /// node, a non-empty <see cref="startNodeID"/>, and the start node can be resolved;
    /// <c>false</c> otherwise.
    /// </returns>
    public bool IsValid()
    {
        if (string.IsNullOrEmpty(graphID))
        {
            Debug.LogWarning("[DialogueGraph] Validation failed: graphID is empty.", this);
            return false;
        }

        if (nodes == null || nodes.Count == 0)
        {
            Debug.LogWarning($"[DialogueGraph] Validation failed: graph '{graphID}' has no nodes.", this);
            return false;
        }

        if (string.IsNullOrEmpty(startNodeID))
        {
            Debug.LogWarning($"[DialogueGraph] Validation failed: graph '{graphID}' has no startNodeID.", this);
            return false;
        }

        // Suppress the missing-node warning from GetNode and do the check manually so
        // the validate-specific message is more useful.
        bool startExists = nodes.Any(n => n != null && n.nodeID == startNodeID);
        if (!startExists)
        {
            Debug.LogWarning(
                $"[DialogueGraph] Validation failed: start node '{startNodeID}' not found in graph '{graphID}'.", this);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Editor context-menu entry that runs <see cref="IsValid"/> and logs the result to
    /// the Unity Console.  Invoke via the gear icon on the component or asset inspector.
    /// </summary>
    [ContextMenu("Validate Graph")]
    private void ValidateGraph()
    {
        bool valid = IsValid();
        if (valid)
            Debug.Log($"[DialogueGraph] Graph '{graphID}' is valid.", this);
        else
            Debug.LogError($"[DialogueGraph] Graph '{graphID}' failed validation — see warnings above.", this);
    }
}
