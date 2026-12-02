using System.IO;
using UnityEditor;
using UnityEngine;

namespace Essential.Transitions.Editor
{
    /// <summary>
    /// Creates the settings asset where the runtime expects it, plus a starter set of
    /// styles to pick from. Transitions work without either, as a fade to black, so
    /// this is only needed to start changing the look.
    /// </summary>
    public static class TransitionSetup
    {
        const string SettingsAssetPath = "Assets/Resources/" + TransitionSettings.ResourcePath + ".asset";
        const string StylesFolder = "Assets/Essential/Transition";
        const string DefaultStyleName = "Fade";

        const float FadeSeconds = 0.4f;
        const float WipeSeconds = 0.5f;
        const float HardEdgeSoftness = 0.02f;

        [MenuItem("Tools/Essential/Transition/Set Up Transition", priority = 100)]
        public static void SetUp()
        {
            var settings = GetOrCreateSettings();
            WritePresets();

            var settingsObject = new SerializedObject(settings);
            var defaultStyle = settingsObject.FindProperty("_defaultStyle");
            if (defaultStyle.objectReferenceValue == null)
            {
                defaultStyle.objectReferenceValue = AssetDatabase.LoadAssetAtPath<TransitionStyle>(StylePath(DefaultStyleName));
                settingsObject.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        /// <summary>Writes the starter styles into the project, leaving any that already exist alone.</summary>
        [MenuItem("Tools/Essential/Transition/Write Style Presets", priority = 101)]
        public static void WritePresets()
        {
            EnsureAssetFolder(StylesFolder);

            WritePreset(DefaultStyleName, new TransitionLook(TransitionShape.Fade, Color.black, FadeSeconds));
            WritePreset("Fade White", new TransitionLook(TransitionShape.Fade, Color.white, FadeSeconds));

            // A circle closing on the centre that opens back up the same way.
            WritePreset("Iris", new TransitionLook(TransitionShape.Circle, Color.black, WipeSeconds, EaseType.InOutCubic, HardEdgeSoftness));

            // Sweeps in from the left and carries on out to the right, rather than
            // backing out the way it came.
            WritePreset("Wipe",
                new TransitionLook(TransitionShape.Horizontal, Color.black, WipeSeconds, EaseType.InOutCubic, HardEdgeSoftness),
                new TransitionLook(TransitionShape.Horizontal, Color.black, WipeSeconds, EaseType.InOutCubic, HardEdgeSoftness, isInverted: true));

            WritePreset("Diagonal", new TransitionLook(TransitionShape.Diagonal, Color.black, WipeSeconds, EaseType.InOutQuad));
            WritePreset("Dissolve", new TransitionLook(TransitionShape.Dissolve, Color.black, 0.6f, EaseType.Linear, 0.1f));

            AssetDatabase.SaveAssets();
        }

        static void WritePreset(string name, TransitionLook cover, TransitionLook? reveal = null)
        {
            var path = StylePath(name);
            if (AssetDatabase.LoadAssetAtPath<TransitionStyle>(path) != null) return;

            var style = ScriptableObject.CreateInstance<TransitionStyle>();
            style.Set(cover, reveal);
            AssetDatabase.CreateAsset(style, path);
        }

        static string StylePath(string name) => $"{StylesFolder}/{name}.asset";

        static TransitionSettings GetOrCreateSettings()
        {
            var existing = FindSettings();
            if (existing != null)
            {
                var path = AssetDatabase.GetAssetPath(existing);

                // Settings that already exist somewhere else get moved rather than
                // duplicated, since the runtime only ever loads the one in Resources.
                if (path != SettingsAssetPath)
                {
                    EnsureAssetFolder(Path.GetDirectoryName(SettingsAssetPath).Replace('\\', '/'));
                    var error = AssetDatabase.MoveAsset(path, SettingsAssetPath);

                    if (string.IsNullOrEmpty(error))
                        Debug.Log($"[Essential.Transition] Moved the existing settings to {SettingsAssetPath}.", existing);
                    else
                        Debug.LogWarning($"[Essential.Transition] Left the settings at {path}: {error}", existing);
                }

                return existing;
            }

            EnsureAssetFolder(Path.GetDirectoryName(SettingsAssetPath).Replace('\\', '/'));

            var settings = ScriptableObject.CreateInstance<TransitionSettings>();
            AssetDatabase.CreateAsset(settings, SettingsAssetPath);

            Debug.Log($"[Essential.Transition] Created TransitionSettings at {SettingsAssetPath}.", settings);
            return settings;
        }

        static TransitionSettings FindSettings()
        {
            var atExpectedPath = AssetDatabase.LoadAssetAtPath<TransitionSettings>(SettingsAssetPath);
            if (atExpectedPath != null) return atExpectedPath;

            var guids = AssetDatabase.FindAssets("t:" + nameof(TransitionSettings));
            if (guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<TransitionSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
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
