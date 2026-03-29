using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A <see cref="ScriptableObject"/> asset that models a sequential questline for a
/// single NPC.  Each <see cref="QuestStep"/> in <see cref="steps"/> is unlocked in
/// order and tracked through <c>WorldStateManager</c> flags so that progress persists
/// across sessions without any additional save logic in this class.
/// </summary>
[CreateAssetMenu(fileName = "NewNPCQuestline", menuName = "Game/Narrative/NPC Questline")]
public class NPCQuestline : ScriptableObject
{
    /// <summary>
    /// Unique identifier matching the NPC that owns this questline.  Used by game
    /// systems to look up the correct questline asset at runtime.
    /// </summary>
    public string npcID;

    /// <summary>
    /// A single stage within an <see cref="NPCQuestline"/>.  Steps are evaluated in
    /// list order; a step becomes active once its <see cref="requiredFlag"/> is
    /// satisfied and it has not yet been completed.
    /// </summary>
    [Serializable]
    public struct QuestStep
    {
        /// <summary>
        /// A <c>WorldStateManager</c> flag key that must be <c>true</c> before this
        /// step can activate.  Leave empty for the very first step of a questline, which
        /// has no prerequisite and is always the initial entry point.
        /// </summary>
        public string requiredFlag;

        /// <summary>
        /// The identifier of the <see cref="DialogueGraph"/> asset that plays when the
        /// player interacts with the NPC during this step's completion beat.
        /// </summary>
        public string completionDialogueGraphID;

        /// <summary>
        /// The item ID granted to the player when this step is completed.
        /// Leave empty if no item reward is associated with this step.
        /// </summary>
        public string rewardItemID;

        /// <summary>
        /// A <c>WorldStateManager</c> flag key set to <c>true</c> when this step is
        /// completed, typically also serving as the <see cref="requiredFlag"/> of the
        /// following step.
        /// </summary>
        public string setFlagOnComplete;
    }

    /// <summary>
    /// The ordered list of steps that make up this NPC's questline.  Steps are
    /// processed sequentially; only one step is active at a time.
    /// </summary>
    public List<QuestStep> steps = new List<QuestStep>();

    /// <summary>
    /// Determines which step the player is currently on by consulting live world-state
    /// flags via <paramref name="flagChecker"/>.
    /// </summary>
    /// <remarks>
    /// Steps are evaluated in order.  A step is considered complete when its
    /// <see cref="QuestStep.setFlagOnComplete"/> flag is set.  The first incomplete
    /// step whose <see cref="QuestStep.requiredFlag"/> is either empty or already set
    /// is returned as the current step.  If a step's prerequisite is not yet met the
    /// search stops immediately, since later steps cannot be active either.
    /// </remarks>
    /// <param name="flagChecker">
    /// A delegate that returns <c>true</c> when a given <c>WorldStateManager</c> flag
    /// key is currently set.  Typically <c>WorldStateManager.Instance.GetFlag</c>.
    /// </param>
    /// <returns>
    /// The first <see cref="QuestStep"/> that is active but not yet complete, or
    /// <c>null</c> if all steps are complete or none is accessible.
    /// </returns>
    public QuestStep? GetCurrentStep(Func<string, bool> flagChecker)
    {
        if (flagChecker == null)
            throw new ArgumentNullException(nameof(flagChecker));

        if (steps == null || steps.Count == 0)
            return null;

        foreach (QuestStep step in steps)
        {
            // If this step has already been completed, continue to the next one.
            bool isComplete = !string.IsNullOrEmpty(step.setFlagOnComplete)
                              && flagChecker(step.setFlagOnComplete);
            if (isComplete)
                continue;

            // The step is not complete.  Check whether its prerequisite is satisfied.
            bool prereqMet = string.IsNullOrEmpty(step.requiredFlag)
                             || flagChecker(step.requiredFlag);

            if (prereqMet)
                return step;

            // The prerequisite is not met, so this and all subsequent steps are locked.
            break;
        }

        return null;
    }

    /// <summary>
    /// Returns <c>true</c> when every step in the questline has its
    /// <see cref="QuestStep.setFlagOnComplete"/> flag set, indicating the entire
    /// questline has been finished.
    /// </summary>
    /// <param name="flagChecker">
    /// A delegate that returns <c>true</c> when a given <c>WorldStateManager</c> flag
    /// key is currently set.
    /// </param>
    /// <returns>
    /// <c>true</c> if all steps are complete; <c>false</c> if any step remains
    /// incomplete or has no completion flag defined.
    /// </returns>
    public bool IsQuestComplete(Func<string, bool> flagChecker)
    {
        if (flagChecker == null)
            throw new ArgumentNullException(nameof(flagChecker));

        if (steps == null || steps.Count == 0)
            return true;

        foreach (QuestStep step in steps)
        {
            // A step with no completion flag can never be confirmed complete.
            if (string.IsNullOrEmpty(step.setFlagOnComplete))
                return false;

            if (!flagChecker(step.setFlagOnComplete))
                return false;
        }

        return true;
    }
}
