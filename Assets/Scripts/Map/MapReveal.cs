using System.Collections.Generic;
using UnityEngine;
using Core;

namespace Map
{
    /// <summary>
    /// Singleton that tracks which rooms the player has visited.
    /// Serialised through the save system.
    /// </summary>
    public class MapReveal : MonoBehaviour, ISaveable
    {
        public static MapReveal Instance { get; private set; }

        private readonly HashSet<string> _visitedRooms = new HashSet<string>();

        public string SaveID => "MapReveal";

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Register<MapReveal>(this);
            GameEvents.OnRoomLoaded += MarkVisited;
        }

        private void OnDestroy()
        {
            GameEvents.OnRoomLoaded -= MarkVisited;
            ServiceLocator.Unregister<MapReveal>();
        }

        public void MarkVisited(string roomID) => _visitedRooms.Add(roomID);

        public bool IsVisited(string roomID) => _visitedRooms.Contains(roomID);

        // ── ISaveable ────────────────────────────────────────────────────────────
        public object CaptureState() => new List<string>(_visitedRooms);

        public void RestoreState(object state)
        {
            _visitedRooms.Clear();
            if (state is List<string> list)
                foreach (var id in list)
                    _visitedRooms.Add(id);
            else if (state is Newtonsoft.Json.Linq.JArray arr)
                foreach (var tok in arr)
                    _visitedRooms.Add(tok.ToString());
        }
    }
}
