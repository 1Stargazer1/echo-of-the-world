using System.Collections;
using UnityEngine;
using Core;

namespace World
{
    /// <summary>
    /// A floor that is passable when the player presses down while standing on it,
    /// or permanently removed by Dream Nail interaction.
    /// </summary>
    [RequireComponent(typeof(PlatformEffector2D))]
    public class IllusoryFloor : MonoBehaviour, IRoomSaveable
    {
        [SerializeField] private string objectID;
        [SerializeField] private bool permanentlyRemoveOnReveal;
        [SerializeField] private InputReader inputReader;

        private PlatformEffector2D _effector;
        private Collider2D _collider;
        private bool _revealed;
        private string _roomID;

        public string ObjectID => objectID;

        public void RestoreFromRoomState(RoomState state)
        {
            if (state.GetObjectState(objectID)) RemovePermanently();
        }

        private void Awake()
        {
            _effector = GetComponent<PlatformEffector2D>();
            _collider = GetComponent<Collider2D>();
            var rc = GetComponentInParent<RoomController>();
            _roomID = rc != null ? rc.RoomID : "";
        }

        private void Start()
        {
            if (inputReader != null)
                inputReader.OnDownHeld += HandleDownInput;
        }

        private void OnDestroy()
        {
            if (inputReader != null)
                inputReader.OnDownHeld -= HandleDownInput;
        }

        private void HandleDownInput(bool held)
        {
            if (!held) return;
            StartCoroutine(PassThrough());
        }

        private IEnumerator PassThrough()
        {
            _effector.rotationalOffset = 180f;
            yield return new WaitForSeconds(0.35f);
            _effector.rotationalOffset = 0f;

            if (permanentlyRemoveOnReveal) RemovePermanently();
        }

        public void RemovePermanently()
        {
            _revealed = true;
            _collider.enabled = false;
            GetComponent<SpriteRenderer>()?.gameObject.SetActive(false);
            WorldStateManager.Instance?.SetRoomObjectState(_roomID, objectID, true);
        }
    }
}
