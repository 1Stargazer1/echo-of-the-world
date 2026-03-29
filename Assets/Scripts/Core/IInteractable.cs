namespace Core
{
    /// <summary>
    /// Implement on any world object the player can interact with (benches, chests,
    /// NPCs, levers, etc.).  The player's input system finds the nearest
    /// <see cref="IInteractable"/> in range each frame and calls <see cref="Interact"/>
    /// when the interact button is pressed.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Short text shown in the interact prompt, e.g. "Rest" or "Open".</summary>
        string InteractPrompt { get; }

        /// <summary>
        /// Returns false when the object should not respond to interaction right now
        /// (already opened chest, cooldown, etc.).  The player skips locked objects.
        /// </summary>
        bool CanInteract { get; }

        /// <summary>Execute the interaction. Called by the player input handler.</summary>
        void Interact();
    }
}
