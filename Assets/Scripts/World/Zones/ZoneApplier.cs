using UnityEngine;
using Core;
using Audio;

namespace World
{
    /// <summary>
    /// Placed in every room scene. References the parent zone's ZoneConfig and applies
    /// ambient music, lighting color, and atmosphere particles when this room loads.
    /// Works alongside RoomController.
    /// </summary>
    public class ZoneApplier : MonoBehaviour
    {
        [Tooltip("The ZoneConfig ScriptableObject for this room's parent zone.")]
        [SerializeField] private ZoneConfig zoneConfig;

        [Tooltip("Override: if set, uses this specific music instead of the zone default.")]
        [SerializeField] private AudioClip musicOverride;

        [Tooltip("Spawn point for atmosphere particles. Uses transform.position if null.")]
        [SerializeField] private Transform particleSpawnPoint;

        private GameObject _spawnedParticles;

        private void Start()
        {
            if (zoneConfig == null) return;
            ApplyMusic();
            ApplyAmbientLight();
            ApplyAtmosphereParticles();
        }

        private void OnDestroy()
        {
            if (_spawnedParticles != null)
                Destroy(_spawnedParticles);
        }

        private void ApplyMusic()
        {
            var clip = musicOverride != null ? musicOverride : zoneConfig.ambientMusic;
            if (clip == null) return;
            ServiceLocator.Get<MusicManager>(fallbackToFind: false)?.PlayZoneMusic(clip);
        }

        private void ApplyAmbientLight()
        {
            // URP 2D global light is controlled per-scene, but we can adjust the
            // camera background color and any global volume here.
            var cam = Camera.main;
            if (cam != null)
                cam.backgroundColor = zoneConfig.ambientLightColor;
        }

        private void ApplyAtmosphereParticles()
        {
            if (zoneConfig.atmosphereParticlePrefab == null) return;
            Vector3 pos = particleSpawnPoint != null ? particleSpawnPoint.position : transform.position;
            _spawnedParticles = Instantiate(zoneConfig.atmosphereParticlePrefab, pos, Quaternion.identity);
        }

        // ── Editor helper ─────────────────────────────────────────────────────────
#if UNITY_EDITOR
        [UnityEngine.ContextMenu("Apply Zone Settings (Editor Preview)")]
        private void EditorPreview()
        {
            if (zoneConfig == null) { Debug.LogWarning("[ZoneApplier] No ZoneConfig assigned."); return; }
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = zoneConfig.ambientLightColor;
            Debug.Log($"[ZoneApplier] Previewed zone: {zoneConfig.zoneName}");
        }
#endif
    }
}
