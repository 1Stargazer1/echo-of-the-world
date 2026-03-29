using UnityEngine;

namespace Narrative
{
    /// <summary>
    /// Merchant locked in an ancient vault. Sells consumable charms and key items. Migrates to Refuge once rescued.
    /// </summary>
    public class ShopkeeperSly : NPCBase
    {
        protected override void Awake()
        {
            base.Awake();
            npcID = "ShopkeeperSly";
        }
    }
}
