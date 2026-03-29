#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace World
{
    /// <summary>
    /// Editor utility that creates all 15 ZoneConfig ScriptableObject assets
    /// under Assets/Data/Zones/ with their default settings pre-filled.
    /// Run via: Tools → Metroidvania → Create Zone Configs
    /// </summary>
    public static class ZoneConfigFactory
    {
        private const string OUTPUT_PATH = "Assets/Data/Zones";

        [MenuItem("Tools/Metroidvania/Create Zone Configs")]
        public static void CreateAllZones()
        {
            if (!AssetDatabase.IsValidFolder(OUTPUT_PATH))
            {
                Directory.CreateDirectory(OUTPUT_PATH);
                AssetDatabase.Refresh();
            }

            var zones = GetZoneDefinitions();
            foreach (var def in zones)
            {
                string path = $"{OUTPUT_PATH}/{def.id}.asset";
                if (AssetDatabase.LoadAssetAtPath<ZoneConfig>(path) != null)
                {
                    Debug.Log($"[ZoneFactory] Zone '{def.id}' already exists, skipping.");
                    continue;
                }

                var cfg = ScriptableObject.CreateInstance<ZoneConfig>();
                cfg.zoneID       = def.id;
                cfg.zoneName     = def.name;
                cfg.zoneSubtitle = def.subtitle;
                cfg.mapColor     = def.mapColor;

                AssetDatabase.CreateAsset(cfg, path);
                Debug.Log($"[ZoneFactory] Created zone: {def.name}");
            }

            // Create ZoneRegistry if missing
            string registryPath = "Assets/Data/ZoneRegistry.asset";
            if (AssetDatabase.LoadAssetAtPath<ZoneRegistry>(registryPath) == null)
            {
                var reg = ScriptableObject.CreateInstance<ZoneRegistry>();
                AssetDatabase.CreateAsset(reg, registryPath);
                Debug.Log("[ZoneFactory] Created ZoneRegistry — assign zones manually.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZoneFactory] All zone configs created successfully.");
        }

        // ── Zone definitions ──────────────────────────────────────────────────────

        private static ZoneDef[] GetZoneDefinitions() => new[]
        {
            new ZoneDef("Zone_AashrootHollow",   "Ashroot Hollow",    "A dying forest where the roots remember.",         new Color(0.35f, 0.55f, 0.25f)),
            new ZoneDef("Zone_Vergewood",         "Vergewood",         "Ancient trees choked by something unseen.",        new Color(0.15f, 0.30f, 0.10f)),
            new ZoneDef("Zone_CrystalCaverns",    "Crystal Caverns",   "Light refracts through a million silent shards.",  new Color(0.40f, 0.70f, 0.90f)),
            new ZoneDef("Zone_DrownedDepths",     "Drowned Depths",    "Submerged halls of a civilization that reached too deep.", new Color(0.10f, 0.25f, 0.55f)),
            new ZoneDef("Zone_FungalUnderbelly",  "Fungal Underbelly", "The spores carry memories of the old ones.",       new Color(0.55f, 0.35f, 0.65f)),
            new ZoneDef("Zone_CinderWastes",      "Cinder Wastes",     "Everything burns here. It has for centuries.",     new Color(0.75f, 0.30f, 0.10f)),
            new ZoneDef("Zone_RootWarren",        "Root Warren",       "The roots move. They are not dead.",               new Color(0.40f, 0.25f, 0.10f)),
            new ZoneDef("Zone_TheAbyss",          "The Abyss",         "Silence. Pure and absolute.",                      new Color(0.05f, 0.05f, 0.10f)),
            new ZoneDef("Zone_AncientHalls",      "Ancient Halls",     "A palace built by hands no longer remembered.",    new Color(0.65f, 0.60f, 0.40f)),
            new ZoneDef("Zone_ShatteredSpire",    "Shattered Spire",   "A tower that fell long ago. Still falling.",       new Color(0.55f, 0.55f, 0.60f)),
            new ZoneDef("Zone_Dreamscape",        "Dreamscape",        "Reality is thinner here.",                         new Color(0.60f, 0.40f, 0.80f)),
            new ZoneDef("Zone_Sanctum",           "Sanctum",           "They prayed here once. No one answers now.",       new Color(0.80f, 0.75f, 0.55f)),
            new ZoneDef("Zone_PalaceRuins",       "Palace Ruins",      "The White Palace fell. This is what remains.",     new Color(0.90f, 0.90f, 0.95f)),
            new ZoneDef("Zone_HiddenRealm",       "Hidden Realm",      "Beyond the veil. Beyond ending.",                  new Color(1.00f, 0.95f, 0.60f)),
            new ZoneDef("Zone_TheRefuge",         "The Refuge",        "A shelter carved from the ruins of hope.",         new Color(0.50f, 0.45f, 0.35f)),
        };

        private struct ZoneDef
        {
            public string id, name, subtitle;
            public Color  mapColor;
            public ZoneDef(string id, string name, string subtitle, Color color)
            { this.id = id; this.name = name; this.subtitle = subtitle; mapColor = color; }
        }
    }
}
#endif
