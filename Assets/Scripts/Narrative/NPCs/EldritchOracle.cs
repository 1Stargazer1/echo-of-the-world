using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Mysterious seer deep in the Shattered Library. Cryptic prophecy. Required for True Ending questline.
    /// </summary>
    public class EldritchOracle : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "EldritchOracle";
        }
    }
}
