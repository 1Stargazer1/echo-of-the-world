using System.Collections;
using UnityEngine;
using Core;
using Utilities;

namespace World
{
    /// <summary>
    /// A wall that can be broken by a nail strike, a dash-through, or either.
    /// State is persisted so it stays broken across scene reloads.
    /// </summary>
    public class BreakableWall : MonoBehaviour, IDamageable, IRoomSaveable
    {
        public enum BreakCondition { NailStrike, DashThrough, Any }

        [SerializeField] private string objectID;
        [SerializeField] private BreakCondition condition = BreakCondition.NailStrike;
        [SerializeField] private ParticleSystem breakParticles;
        [SerializeField] private AudioClip breakSound;

        private Collider2D[] _colliders;
        private SpriteRenderer _sprite;
        private bool _isBroken;
        private string _roomID;

        // ── IRoomSaveable ────────────────────────────────────────────────────────
        public string ObjectID => objectID;

        public void RestoreFromRoomState(RoomState state)
        {
            if (state.GetObjectState(objectID)) BreakSilent();
        }

        // ── IDamageable ──────────────────────────────────────────────────────────
        public bool IsDead => _isBroken;

        public void TakeDamage(DamageInfo info)
        {
            if (_isBroken) return;
            if (condition == BreakCondition.NailStrike || condition == BreakCondition.Any)
                Break();
        }

        // ── Unity ────────────────────────────────────────────────────────────────
        private void Awake()
        {
            _colliders = GetComponents<Collider2D>();
            _sprite    = GetComponent<SpriteRenderer>();
            var rc = GetComponentInParent<RoomController>();
            _roomID = rc != null ? rc.RoomID : "";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isBroken) return;
            if (!other.CompareTag("Player")) return;
            if (condition == BreakCondition.DashThrough || condition == BreakCondition.Any)
            {
                // Only break on dash — check player state machine
                var fsm = other.GetComponentInParent<Player.PlayerStateMachine>();
                if (fsm != null && (fsm.CurrentState == Player.PlayerState.Dash || fsm.CurrentState == Player.PlayerState.AirDash))
                    Break();
            }
        }

        // ── Internals ────────────────────────────────────────────────────────────
        private void Break()
        {
            _isBroken = true;
            if (breakParticles != null) breakParticles.Play();
            if (breakSound != null) ServiceLocator.Get<AudioManager>()?.PlaySFX(breakSound, transform.position);
            ServiceLocator.Get<Camera.CameraController>()?.Shake(0.3f, 0.2f);
            WorldStateManager.Instance?.SetRoomObjectState(_roomID, objectID, true);
            StartCoroutine(DisableRoutine());
        }

        private void BreakSilent()
        {
            _isBroken = true;
            foreach (var col in _colliders) col.enabled = false;
            if (_sprite != null) _sprite.enabled = false;
        }

        private IEnumerator DisableRoutine()
        {
            yield return new WaitForSeconds(0.05f);
            foreach (var col in _colliders) col.enabled = false;
            if (_sprite != null) _sprite.enabled = false;
        }
    }
}
