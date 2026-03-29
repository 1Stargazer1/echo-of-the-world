using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Last of a wandering tribe. Tracks player exploration milestones and rewards them with lore and geo.
    /// </summary>
    public class WandererKin : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "WandererKin";
        }
    }
}
