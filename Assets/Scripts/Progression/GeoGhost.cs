using UnityEngine;

namespace EchoOfTheWorld.Progression
{
    /// <summary>
    /// The "shade" ghost that holds the player's lost geo at the point of death.
    /// Floats and pulses while waiting to be collected. Once collected it calls
    /// <see cref="GeoManager.RecoverGhostGeo"/> and destroys itself.
    /// If the player dies again while this ghost exists, <see cref="GeoManager"/>
    /// destroys it permanently — this MonoBehaviour does not need to handle that case.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class GeoGhost : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Collectable Delay")]
        [SerializeField] private float _collectableDelay = 1.5f;

        [Header("Float Animation")]
        [SerializeField] private float _floatAmplitude  = 0.25f;
        [SerializeField] private float _floatFrequency  = 1.0f;   // cycles per second

        [Header("Pulse Animation")]
        [SerializeField] private float _pulseFrequency  = 1.5f;   // cycles per second
        [SerializeField] private float _pulseScaleMin   = 0.85f;
        [SerializeField] private float _pulseScaleMax   = 1.15f;

        [Header("FX")]
        [SerializeField] private ParticleSystem _glowParticles;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        // ── Runtime state ─────────────────────────────────────────────────────────

        private int     _geoAmount;
        private bool    _isCollectable;
        private float   _age;               // seconds since spawn
        private Vector3 _spawnPosition;
        private Vector3 _baseScale;
        private bool    _initialised;

        public int  GeoAmount      => _geoAmount;
        public bool IsCollectable  => _isCollectable;

        // ── Initialisation ────────────────────────────────────────────────────────

        /// <summary>Called by <see cref="GeoManager"/> immediately after instantiation.</summary>
        public void Initialize(int amount)
        {
            _geoAmount      = amount;
            _isCollectable  = false;
            _age            = 0f;
            _spawnPosition  = transform.position;
            _baseScale      = transform.localScale;
            _initialised    = true;

            if (_glowParticles != null)
                _glowParticles.Play();
        }

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        private void Update()
        {
            if (!_initialised) return;

            _age += Time.deltaTime;

            // Unlock collectability after the initial delay.
            if (!_isCollectable && _age >= _collectableDelay)
                _isCollectable = true;

            AnimateFloat();
            AnimatePulse();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isCollectable) return;
            if (!other.CompareTag("Player")) return;
            Collect();
        }

        // ── Animation helpers ─────────────────────────────────────────────────────

        private void AnimateFloat()
        {
            float yOffset = Mathf.Sin(_age * _floatFrequency * Mathf.PI * 2f) * _floatAmplitude;
            transform.position = new Vector3(
                _spawnPosition.x,
                _spawnPosition.y + yOffset,
                _spawnPosition.z);
        }

        private void AnimatePulse()
        {
            // Map sine wave to [0,1] then lerp between min and max scale.
            float t          = (Mathf.Sin(_age * _pulseFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
            float scaleValue = Mathf.Lerp(_pulseScaleMin, _pulseScaleMax, t);
            transform.localScale = _baseScale * scaleValue;
        }

        // ── Collection ────────────────────────────────────────────────────────────

        private void Collect()
        {
            // Prevent a double-collect if OnTriggerEnter2D fires more than once.
            _isCollectable = false;

            GeoManager.Instance?.RecoverGhostGeo();

            // Detach particles so they finish playing even after the ghost is gone.
            if (_glowParticles != null)
            {
                _glowParticles.transform.SetParent(null);
                _glowParticles.Stop(withChildren: true, stopBehavior: ParticleSystemStopBehavior.StopEmitting);
            }

            Destroy(gameObject);
        }
    }
}
