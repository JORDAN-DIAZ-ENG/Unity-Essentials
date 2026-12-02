using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Essential.Transitions.Editor
{
    /// <summary>
    /// Draws <see cref="SceneRef"/> as a scene asset picker. Stores the asset's GUID so
    /// the reference survives renames and moves, and offers to add a scene that isn't
    /// in the build list yet, since a build can't load it otherwise.
    /// </summary>
    [CustomPropertyDrawer(typeof(SceneRef))]
    public sealed class SceneRefDrawer : PropertyDrawer
    {
        const float AddButtonWidth = 92f;
        const float Spacing = 2f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            return NeedsBuildEntry(property) ? line * 2f + Spacing : line;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var guidProperty = property.FindPropertyRelative("_guid");
            var pathProperty = property.FindPropertyRelative("_path");

            EditorGUI.BeginProperty(position, label, property);

            var fieldRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var current = LoadScene(guidProperty.stringValue);

            EditorGUI.BeginChangeCheck();
            var picked = (SceneAsset)EditorGUI.ObjectField(fieldRect, label, current, typeof(SceneAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                var path = picked != null ? AssetDatabase.GetAssetPath(picked) : "";
                guidProperty.stringValue = picked != null ? AssetDatabase.AssetPathToGUID(path) : "";
                pathProperty.stringValue = path;
            }

            // Keep the stored path in step with the asset, for builds.
            if (current != null)
            {
                var actualPath = AssetDatabase.GetAssetPath(current);
                if (pathProperty.stringValue != actualPath) pathProperty.stringValue = actualPath;
            }

            if (NeedsBuildEntry(property)) DrawBuildWarning(position, pathProperty.stringValue);

            EditorGUI.EndProperty();
        }

        static void DrawBuildWarning(Rect position, string path)
        {
            float line = EditorGUIUtility.singleLineHeight;
            // Lined up under the object field, not under the label.
            float fieldStart = EditorGUIUtility.labelWidth + Spacing;
            var rowRect = new Rect(position.x + fieldStart, position.y + line + Spacing, position.width - fieldStart, line);

            var labelRect = new Rect(rowRect.x, rowRect.y, rowRect.width - AddButtonWidth - Spacing, line);
            var buttonRect = new Rect(labelRect.xMax + Spacing, rowRect.y, AddButtonWidth, line);

            EditorGUI.LabelField(labelRect, new GUIContent("Not in the build list", EditorGUIUtility.IconContent("console.warnicon.sml").image), EditorStyles.miniLabel);
            if (GUI.Button(buttonRect, "Add to Build", EditorStyles.miniButton)) AddToBuild(path);
        }

        static bool NeedsBuildEntry(SerializedProperty property)
        {
            var guid = property.FindPropertyRelative("_guid").stringValue;
            if (string.IsNullOrEmpty(guid)) return false;

            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return false;

            return !EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == path);
        }

        static void AddToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            var existing = scenes.FindIndex(scene => scene.path == path);

            if (existing >= 0) scenes[existing].enabled = true;
            else scenes.Add(new EditorBuildSettingsScene(path, true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static SceneAsset LoadScene(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;

            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }
    }
}
