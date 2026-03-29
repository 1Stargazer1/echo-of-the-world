using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Ancient scholar bound to their desk. Translates inscriptions found throughout the world, expanding bestiary lore.
    /// </summary>
    public class ForgottenScribe : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "ForgottenScribe";
        }
    }
}
