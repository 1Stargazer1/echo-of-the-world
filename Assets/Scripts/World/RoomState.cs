using System;
using System.Collections.Generic;

namespace World
{
    /// <summary>
    /// Serialisable per-room persistent state. Tracks broken walls, opened chests,
    /// defeated bosses, and any arbitrary named flags.
    /// </summary>
    [Serializable]
    public class RoomState
    {
        public string roomID;
        public bool bossDefeated;
        public bool hasBeenVisited;
        private Dictionary<string, bool> _objectStates = new Dictionary<string, bool>();

        public RoomState(string id)
        {
            roomID = id;
        }

        public void SetObjectState(string id, bool state)
        {
            _objectStates[id] = state;
        }

        public bool GetObjectState(string id)
        {
            return _objectStates.TryGetValue(id, out bool val) && val;
        }

        // ── Serialisation helpers (for Newtonsoft.Json) ──────────────────────

        public Dictionary<string, object> Serialize()
        {
            var d = new Dictionary<string, object>
            {
                ["roomID"] = roomID,
                ["bossDefeated"] = bossDefeated,
                ["hasBeenVisited"] = hasBeenVisited,
                ["objectStates"] = new Dictionary<string, bool>(_objectStates)
            };
            return d;
        }

        public static RoomState Deserialize(Dictionary<string, object> data)
        {
            var rs = new RoomState(data["roomID"] as string ?? "");
            if (data.TryGetValue("bossDefeated",    out var bd)) rs.bossDefeated    = (bool)bd;
            if (data.TryGetValue("hasBeenVisited",  out var hv)) rs.hasBeenVisited  = (bool)hv;
            if (data.TryGetValue("objectStates",    out var os) && os is Dictionary<string, object> dict)
                foreach (var kv in dict)
                    rs._objectStates[kv.Key] = (bool)kv.Value;
            return rs;
        }
    }
}
