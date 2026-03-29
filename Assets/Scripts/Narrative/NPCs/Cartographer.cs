using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Wandering map-maker. Sells zone maps for geo. Migrates to Refuge after first meeting. Questline: find lost survey notes across 3 zones.
    /// </summary>
    public class Cartographer : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "Cartographer";
        }
    }
}
