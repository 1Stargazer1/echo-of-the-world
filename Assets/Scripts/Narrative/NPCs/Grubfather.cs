using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Grateful parent who rewards the player for rescuing trapped grubs hidden throughout all zones.
    /// </summary>
    public class Grubfather : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "Grubfather";
        }
    }
}
