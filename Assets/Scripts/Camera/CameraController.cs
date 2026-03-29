using System.Collections;
using UnityEngine;
using Cinemachine;
using Core;

namespace Camera
{
    /// <summary>
    /// Wraps Cinemachine for room-bounded, smooth-follow camera.
    /// Registers with ServiceLocator so World/Boss systems can drive it.
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineVirtualCamera vcam;
        [SerializeField] private CinemachineConfiner2D confiner;

        private CinemachineImpulseSource _impulse;
        private Transform _defaultTarget;
        private bool _isLocked;

        private void Awake()
        {
            _impulse = GetComponent<CinemachineImpulseSource>();
            if (vcam != null) _defaultTarget = vcam.Follow;
            ServiceLocator.Register<CameraController>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<CameraController>();
        }

        // ── Room confiner ─────────────────────────────────────────────────────────

        /// <summary>Update the Cinemachine confiner when entering a new room.</summary>
        public void SetRoomConfiner(Collider2D bounds)
        {
            if (confiner == null || bounds == null) return;
            confiner.m_BoundingShape2D = bounds;
            confiner.InvalidateCache();
        }

        // ── Boss arena lock ───────────────────────────────────────────────────────

        /// <summary>Animate camera to a fixed position (boss arena).</summary>
        public void LockToPosition(Vector2 pos, float transitionDuration)
        {
            _isLocked = true;
            if (vcam != null) vcam.Follow = null;
            StartCoroutine(PanTo(pos, transitionDuration));
        }

        /// <summary>Return camera to following the player.</summary>
        public void UnlockCamera()
        {
            _isLocked = false;
            if (vcam != null) vcam.Follow = _defaultTarget;
        }

        private IEnumerator PanTo(Vector2 target, float duration)
        {
            if (vcam == null) yield break;
            var transposer = vcam.GetCinemachineComponent<CinemachineTransposer>();
            float elapsed = 0f;
            Vector3 start = vcam.transform.position;
            Vector3 end   = new Vector3(target.x, target.y, start.z);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                vcam.transform.position = Vector3.Lerp(start, end, elapsed / duration);
                yield return null;
            }
        }

        // ── Impulse / Shake ───────────────────────────────────────────────────────

        /// <summary>Trigger a camera shake impulse.</summary>
        public void Shake(float intensity, float duration)
        {
            if (_impulse == null) return;
            _impulse.m_ImpulseDefinition.m_ImpulseDuration = duration;
            _impulse.GenerateImpulse(Vector3.one * intensity);
        }
    }
}
