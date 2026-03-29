using System;
using System.Collections.Generic;
using UnityEngine;

namespace Map
{
    /// <summary>
    /// ScriptableObject defining the map layout for one zone.
    /// Each room has a position/size rect on the world map canvas.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMapData", menuName = "Hollow/Map Data")]
    public class MapData : ScriptableObject
    {
        public string zoneID;
        public string zoneName;
        public Color zoneColor = Color.white;
        public Sprite mapBackground;

        [Serializable]
        public class RoomMapEntry
        {
            public string roomID;
            public Rect mapBounds;
            public List<string> adjacentRoomIDs = new List<string>();
        }

        public List<RoomMapEntry> rooms = new List<RoomMapEntry>();

        public RoomMapEntry GetRoom(string roomID)
        {
            foreach (var r in rooms)
                if (r.roomID == roomID) return r;
            return null;
        }
    }
}
