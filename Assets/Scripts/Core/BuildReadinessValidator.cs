#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility: validates project build readiness.
/// Checks for missing scenes in Build Settings, required ScriptableObjects,
/// Input Actions asset, and common setup mistakes.
/// Run via: Tools → Metroidvania → Validate Build Readiness
/// </summary>
public static class BuildReadinessValidator
{
    private static readonly string[] RequiredScenes =
    {
        "Scene_Boot",
        "Scene_MainMenu",
        "Zone_AashrootHollow",
        "Zone_Vergewood",
        "Zone_CrystalCaverns",
        "Zone_DrownedDepths",
        "Zone_FungalUnderbelly",
        "Zone_CinderWastes",
        "Zone_RootWarren",
        "Zone_TheAbyss",
        "Zone_AncientHalls",
        "Zone_ShatteredSpire",
        "Zone_Dreamscape",
        "Zone_Sanctum",
        "Zone_PalaceRuins",
        "Zone_HiddenRealm",
        "Zone_TheRefuge",
    };

    private static readonly string[] RequiredDataPaths =
    {
        "Assets/Data/PlayerData.asset",
        "Assets/Data/ZoneRegistry.asset",
    };

    [MenuItem("Tools/Metroidvania/Validate Build Readiness")]
    public static void Validate()
    {
        int warnings = 0, errors = 0;

        // ── Required ScriptableObjects ─────────────────────────────────────────
        foreach (var path in RequiredDataPaths)
        {
            if (!File.Exists(path))
            {
                Debug.LogError($"[BuildCheck] MISSING required asset: {path}");
                errors++;
            }
        }

        // ── Input Actions asset ────────────────────────────────────────────────
        var inputAssets = AssetDatabase.FindAssets("t:InputActionAsset");
        if (inputAssets.Length == 0)
        {
            Debug.LogError("[BuildCheck] No InputActionAsset found in project!");
            errors++;
        }

        // ── Scenes in Build Settings ───────────────────────────────────────────
        var buildScenes = new System.Collections.Generic.HashSet<string>();
        foreach (var s in UnityEditor.EditorBuildSettings.scenes)
            buildScenes.Add(System.IO.Path.GetFileNameWithoutExtension(s.path));

        foreach (var scene in RequiredScenes)
        {
            if (!buildScenes.Contains(scene))
            {
                Debug.LogWarning($"[BuildCheck] Scene not in Build Settings: {scene}");
                warnings++;
            }
        }

        // ── Tag setup ─────────────────────────────────────────────────────────
        bool hasPlayerTag = false;
        bool hasEnemyTag  = false;
        foreach (var tag in UnityEditorInternal.InternalEditorUtility.tags)
        {
            if (tag == "Player") hasPlayerTag = true;
            if (tag == "Enemy")  hasEnemyTag  = true;
        }
        if (!hasPlayerTag) { Debug.LogError("[BuildCheck] Tag 'Player' not defined!"); errors++; }
        if (!hasEnemyTag)  { Debug.LogWarning("[BuildCheck] Tag 'Enemy' not defined (used by player targeting)."); warnings++; }

        // ── Summary ───────────────────────────────────────────────────────────
        if (errors == 0 && warnings == 0)
            Debug.Log("[BuildCheck] ✅ All checks passed! Project is build-ready.");
        else
            Debug.Log($"[BuildCheck] Done: {errors} errors, {warnings} warnings. Fix errors before building.");
    }
}
#endif
