using TMPro;
using UnityEditor;
using UnityEngine;

namespace Essential.Menus.Editor
{
    /// <summary>
    /// The two starter themes, written into the project as ordinary theme assets to
    /// copy and tune. They are deliberately far apart to show the range one set of
    /// screens covers:
    ///
    /// - Simple: square, calm, blue, a quick fade. A clean settings-menu look.
    /// - Stylish: slanted red-on-black panels, items that stagger in from the left
    ///   with an overshoot, a springing cursor bar, bold italic capitals. A nod to
    ///   Persona and Smash Ultimate.
    /// </summary>
    internal static class MenuThemePresets
    {
        public static MenuTheme CreateSimple(string path)
        {
            var theme = CreateAsset(path, out bool isNew);
            if (!isNew) return theme;

            var properties = new SerializedObject(theme);

            SetColor(properties, "_backdrop", new Color(0f, 0f, 0f, 0.55f));
            SetColor(properties, "_panel", new Color(0.11f, 0.12f, 0.15f, 0.97f));
            SetColor(properties, "_panelAlt", new Color(0.22f, 0.24f, 0.29f, 1f));
            SetColor(properties, "_item", new Color(0.17f, 0.19f, 0.24f, 1f));
            SetColor(properties, "_accent", new Color(0.33f, 0.64f, 1f, 1f));
            SetColor(properties, "_text", new Color(0.93f, 0.94f, 0.96f, 1f));
            SetColor(properties, "_selectedText", new Color(0.04f, 0.06f, 0.1f, 1f));

            properties.FindProperty("_titleSize").floatValue = 64f;
            properties.FindProperty("_bodySize").floatValue = 32f;
            properties.FindProperty("_titleStyle").intValue = (int)FontStyles.Bold;
            properties.FindProperty("_bodyStyle").intValue = (int)FontStyles.Normal;
            properties.FindProperty("_skewDegrees").floatValue = 0f;

            properties.FindProperty("_transition").enumValueIndex = (int)MenuTransitionKind.Fade;
            properties.FindProperty("_transitionSeconds").floatValue = 0.18f;
            properties.FindProperty("_staggerSeconds").floatValue = 0f;
            properties.FindProperty("_ease").enumValueIndex = (int)EaseType.OutCubic;

            properties.FindProperty("_selectedScale").floatValue = 1.02f;
            properties.FindProperty("_selectedOffset").vector2Value = Vector2.zero;
            properties.FindProperty("_pressScale").floatValue = 0.95f;
            properties.FindProperty("_springFrequencyHz").floatValue = 6f;
            properties.FindProperty("_springDampingRatio").floatValue = 0.8f;
            properties.FindProperty("_useCursor").boolValue = false;

            SetSounds(properties, move: "MouseClick", confirm: "PositivePing", back: "Swish", open: "Swish", error: "Email Failed");

            properties.ApplyModifiedPropertiesWithoutUndo();
            return theme;
        }

        public static MenuTheme CreateStylish(string path)
        {
            var theme = CreateAsset(path, out bool isNew);
            if (!isNew) return theme;

            var properties = new SerializedObject(theme);

            SetColor(properties, "_backdrop", new Color(0.1f, 0f, 0.01f, 0.78f));
            SetColor(properties, "_panel", new Color(0.03f, 0.03f, 0.04f, 0.97f));
            SetColor(properties, "_panelAlt", new Color(0.9f, 0.9f, 0.92f, 1f));
            SetColor(properties, "_item", new Color(0f, 0f, 0f, 0f));
            SetColor(properties, "_accent", new Color(0.93f, 0.09f, 0.16f, 1f));
            SetColor(properties, "_text", Color.white);
            SetColor(properties, "_selectedText", Color.black);

            const FontStyles shouting = FontStyles.Bold | FontStyles.Italic | FontStyles.UpperCase;
            properties.FindProperty("_titleSize").floatValue = 96f;
            properties.FindProperty("_bodySize").floatValue = 38f;
            properties.FindProperty("_titleStyle").intValue = (int)shouting;
            properties.FindProperty("_bodyStyle").intValue = (int)shouting;
            properties.FindProperty("_skewDegrees").floatValue = -14f;

            properties.FindProperty("_transition").enumValueIndex = (int)MenuTransitionKind.Slide;
            properties.FindProperty("_transitionSeconds").floatValue = 0.3f;
            properties.FindProperty("_staggerSeconds").floatValue = 0.045f;
            properties.FindProperty("_ease").enumValueIndex = (int)EaseType.OutBack;
            properties.FindProperty("_slideFrom").vector2Value = new Vector2(-1f, 0f);
            properties.FindProperty("_slideDistance").floatValue = 420f;

            properties.FindProperty("_selectedScale").floatValue = 1.12f;
            properties.FindProperty("_selectedOffset").vector2Value = new Vector2(36f, 0f);
            properties.FindProperty("_pressScale").floatValue = 0.88f;
            properties.FindProperty("_springFrequencyHz").floatValue = 4.5f;
            properties.FindProperty("_springDampingRatio").floatValue = 0.45f;
            properties.FindProperty("_useCursor").boolValue = true;

            SetSounds(properties, move: "KeyboardKey", confirm: "Stamp", back: "Swish", open: "PoofSpell", error: "Email Failed");

            properties.ApplyModifiedPropertiesWithoutUndo();
            return theme;
        }

        // An existing asset is returned untouched: re-running setup must never undo
        // tuning someone has done since.
        static MenuTheme CreateAsset(string path, out bool isNew)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MenuTheme>(path);
            isNew = existing == null;
            if (!isNew) return existing;

            MenuTemplateAssets.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var theme = ScriptableObject.CreateInstance<MenuTheme>();
            AssetDatabase.CreateAsset(theme, path);
            return theme;
        }

        static void SetColor(SerializedObject properties, string field, Color color)
        {
            properties.FindProperty(field).colorValue = color;
        }

        // The keys are sound names from this project's AudioBank. A project with
        // different sounds edits them on the asset; an unknown key plays nothing and
        // logs a warning naming it.
        static void SetSounds(SerializedObject properties, string move, string confirm, string back, string open, string error)
        {
            properties.FindProperty("_moveSound").stringValue = move;
            properties.FindProperty("_confirmSound").stringValue = confirm;
            properties.FindProperty("_backSound").stringValue = back;
            properties.FindProperty("_openSound").stringValue = open;
            properties.FindProperty("_errorSound").stringValue = error;
        }
    }
}
