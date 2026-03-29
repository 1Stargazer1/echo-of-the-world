using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// ScriptableObject describing a single zone (biome) in the game world.
    /// Referenced by RoomController to apply zone-wide settings automatically.
    /// </summary>
    [CreateAssetMenu(fileName = "ZoneConfig_New", menuName = "Game/World/Zone Config")]
    public class ZoneConfig : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique zone identifier used in save flags and fast travel lookups.")]
        public string zoneID;
        [Tooltip("Display name shown on the world map and in fast travel UI.")]
        public string zoneName;
        [Tooltip("Short atmospheric description shown when first entering.")]
        [TextArea(2, 4)]
        public string zoneSubtitle;

        [Header("Audio")]
        [Tooltip("Ambient music track for calm exploration.")]
        public AudioClip ambientMusic;
        [Tooltip("Alert/combat layer that fades in when enemies are aggroed.")]
        public AudioClip combatLayer;
        [Tooltip("Ambient loop for environmental atmosphere (wind, drips, etc).")]
        public AudioClip ambientLoop;

        [Header("Visuals")]
        [Tooltip("Sky/background color for this zone's camera clear.")]
        public Color ambientLightColor = Color.gray;
        [Tooltip("Intensity of the global ambient light (0–1).")]
        [Range(0f, 1f)]
        public float ambientLightIntensity = 0.3f;
        [Tooltip("Particle prefab to spawn for atmosphere (dust, spores, rain, ash, etc).")]
        public GameObject atmosphereParticlePrefab;

        [Header("Hazards")]
        [Tooltip("Damage per second dealt by the zone's environmental hazard (0 = none).")]
        public int hazardDPS = 0;
        [Tooltip("DamageType of the environmental hazard.")]
        public DamageType hazardType = DamageType.Physical;

        [Header("Map")]
        [Tooltip("Reference to this zone's MapData ScriptableObject.")]
        public Map.MapData mapData;
        [Tooltip("Colour used to tint this zone's rooms on the world map.")]
        public Color mapColor = Color.white;

        [Header("Fast Travel")]
        [Tooltip("Scene name of this zone's stag / fast travel station.")]
        public string fastTravelScene;
        [Tooltip("World flag that must be true for this station to be unlocked.")]
        public string fastTravelUnlockFlag;
    }

    /// <summary>
    /// Central registry of all ZoneConfigs, loaded from Resources.
    /// Accessed by RoomController on room load.
    /// </summary>
    [CreateAssetMenu(fileName = "ZoneRegistry", menuName = "Game/World/Zone Registry")]
    public class ZoneRegistry : ScriptableObject
    {
        [SerializeField] private List<ZoneConfig> _zones = new List<ZoneConfig>();

        private Dictionary<string, ZoneConfig> _lookup;

        private void OnEnable()
        {
            _lookup = new Dictionary<string, ZoneConfig>();
            foreach (var z in _zones)
                if (z != null && !string.IsNullOrEmpty(z.zoneID))
                    _lookup[z.zoneID] = z;
        }

        public ZoneConfig Get(string zoneID)
        {
            if (_lookup == null) OnEnable();
            return _lookup.TryGetValue(zoneID, out var cfg) ? cfg : null;
        }

        public IReadOnlyList<ZoneConfig> AllZones => _zones;
    }
}
