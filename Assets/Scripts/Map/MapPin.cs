using UnityEngine;

namespace Map
{
    /// <summary>
    /// A purchasable or auto-placed marker on the world map.
    /// </summary>
    [System.Serializable]
    public class MapPin
    {
        public string pinID;
        public string roomID;
        public Vector2 mapPosition;
        public string label;
        public Sprite icon;
        public bool isPlayerOwned;  // false = auto-placed (shops, bosses)
    }
}
