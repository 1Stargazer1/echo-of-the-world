using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Guardian of the dream realm. Grants access to dream bosses once the Dream Nail is obtained.
    /// </summary>
    public class DreamWarden : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "DreamWarden";
        }
    }
}
