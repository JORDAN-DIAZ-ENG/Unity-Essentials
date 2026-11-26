using System.IO;
using UnityEditor;
using UnityEngine;

namespace Essential.Debugging.Editor
{
    /// <summary>
    /// Creates the settings asset where the runtime expects it. The debug menu works
    /// without one, on built-in defaults, so this is only needed to change the toggle
    /// key, scale or colors.
    /// </summary>
    public static class DebugMenuSetup
    {
        const string SettingsAssetPath = "Assets/Resources/" + DebugMenuSettings.ResourcePath + ".asset";

        [MenuItem("Tools/Essential/Debug/Set Up Debug Menu", priority = 200)]
        public static void SetUp()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DebugMenuSettings>(SettingsAssetPath);
            if (settings == null)
            {
                EnsureAssetFolder(Path.GetDirectoryName(SettingsAssetPath).Replace('\\', '/'));
                settings = ScriptableObject.CreateInstance<DebugMenuSettings>();
                AssetDatabase.CreateAsset(settings, SettingsAssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Essential.Debug] Created DebugMenuSettings at {SettingsAssetPath}.", settings);
            }

            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        static void EnsureAssetFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
