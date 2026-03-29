using System.Collections.Generic;
using UnityEngine;
using Core;
using World;

namespace World
{
    /// <summary>
    /// Placed in every room scene. Registers the room, restores persistent object states,
    /// sets camera bounds, and plays ambient audio.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        [SerializeField] private string roomID;
        [SerializeField] private Collider2D cameraBounds;
        [SerializeField] private AudioClip ambientAudio;
        [SerializeField] private Transform[] entryPoints;

        private List<IRoomSaveable> _roomSaveables = new List<IRoomSaveable>();

        public string RoomID => roomID;
        public Collider2D CameraBounds => cameraBounds;

        private void Awake()
        {
            GetComponentsInChildren(true, _roomSaveables);
        }

        private void Start()
        {
            if (WorldStateManager.Instance == null) return;

            var state = WorldStateManager.Instance.GetRoomState(roomID);
            state.hasBeenVisited = true;

            RestoreRoomState(state);

            GameEvents.RaiseRoomLoaded(roomID);

            // Camera confiner
            var cam = ServiceLocator.Get<Camera.CameraController>();
            if (cam != null && cameraBounds != null)
                cam.SetRoomConfiner(cameraBounds);

            // Ambient audio
            var music = ServiceLocator.Get<Audio.MusicManager>();
            if (music != null && ambientAudio != null)
                music.PlayZoneMusic(ambientAudio);
        }

        private void RestoreRoomState(RoomState state)
        {
            foreach (var saveable in _roomSaveables)
                saveable.RestoreFromRoomState(state);
        }

        /// <summary>Returns the entry-point Transform with matching name or NamedPoint id.</summary>
        public Transform GetEntryPoint(string id)
        {
            if (entryPoints == null) return transform;
            foreach (var ep in entryPoints)
            {
                if (ep == null) continue;
                if (ep.name == id) return ep;
                var named = ep.GetComponent<NamedPoint>();
                if (named != null && named.id == id) return ep;
            }
            return entryPoints.Length > 0 ? entryPoints[0] : transform;
        }
    }

    /// <summary>Simple component that tags a GameObject with a named ID.</summary>
    public class NamedPoint : MonoBehaviour
    {
        public string id;
    }
}
