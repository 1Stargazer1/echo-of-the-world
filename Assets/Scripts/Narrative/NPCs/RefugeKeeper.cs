using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Caretaker of the central hub. Never leaves. Provides meta-progression hints and tracks overall completion.
    /// </summary>
    public class RefugeKeeper : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "RefugeKeeper";
        }
    }
}
