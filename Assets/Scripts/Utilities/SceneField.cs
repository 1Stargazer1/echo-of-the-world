using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Serializable wrapper around a scene reference that avoids hard-coded string scene names.
/// Use this in place of <c>string</c> wherever you need to reference a Unity scene.
/// The scene name is stored as a string for runtime use; the <c>SceneAsset</c> object reference
/// is preserved in the editor for drag-and-drop assignment and broken-reference detection.
/// </summary>
/// <remarks>
/// The custom property drawer (compiled into the editor only) keeps the scene name
/// in sync automatically whenever the referenced asset changes.
/// Remember to add the referenced scene to <b>File → Build Settings → Scenes in Build</b>.
/// </remarks>
/// <example>
/// [SerializeField] private SceneField _hubScene;
///
/// SceneManager.LoadScene(_hubScene); // implicit string conversion
/// </example>
[Serializable]
public class SceneField
{
    // Stored as a plain UnityEngine.Object so the field survives in builds
    // (SceneAsset is an editor-only type). The property drawer casts it to SceneAsset.
    [SerializeField] private Object _sceneAsset;
    [SerializeField] private string _sceneName = string.Empty;

    /// <summary>The name of the referenced scene (as it appears in Build Settings).</summary>
    public string SceneName => _sceneName;

    /// <summary>Returns <c>true</c> if a valid scene name has been stored.</summary>
    public bool IsValid => !string.IsNullOrEmpty(_sceneName);

    /// <summary>Implicit conversion so a <see cref="SceneField"/> can be passed directly
    /// to <c>SceneManager.LoadScene(string)</c>.</summary>
    public static implicit operator string(SceneField field) =>
        field?.SceneName ?? string.Empty;

    public override string ToString() => _sceneName;
}

// ── Editor property drawer ───────────────────────────────────────────────────

#if UNITY_EDITOR
/// <summary>
/// Custom drawer that exposes a SceneAsset picker in the Inspector and keeps
/// the serialised scene name in sync automatically.
/// </summary>
[CustomPropertyDrawer(typeof(SceneField))]
public class SceneFieldPropertyDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty assetProp = property.FindPropertyRelative("_sceneAsset");
        SerializedProperty nameProp  = property.FindPropertyRelative("_sceneName");

        EditorGUI.BeginChangeCheck();

        // Draw an object-field typed to SceneAsset for clean drag-and-drop.
        var newScene = EditorGUI.ObjectField(
            position,
            label,
            assetProp.objectReferenceValue,
            typeof(SceneAsset),
            allowSceneObjects: false) as SceneAsset;

        if (EditorGUI.EndChangeCheck())
        {
            assetProp.objectReferenceValue = newScene;
            nameProp.stringValue           = newScene != null ? newScene.name : string.Empty;
        }

        // Warn if the scene is not in Build Settings.
        if (newScene != null)
        {
            string path    = AssetDatabase.GetAssetPath(newScene);
            bool   inBuild = false;

            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == path) { inBuild = true; break; }
            }

            if (!inBuild)
            {
                EditorGUILayout.HelpBox(
                    $"'{newScene.name}' is not in Build Settings. " +
                    "Add it via File → Build Settings → Scenes in Build.",
                    MessageType.Warning);
            }
        }

        EditorGUI.EndProperty();
    }
}
#endif
