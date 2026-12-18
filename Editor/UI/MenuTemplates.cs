using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Essential.UI.Editor
{
    /// <summary>
    /// Writes the starter themes, the Pause / Settings / Confirm screen prefabs and
    /// a demo scene into the project. Everything is ordinary assets afterwards: copy
    /// a prefab, rearrange it, restyle it with a theme.
    /// </summary>
    public static class MenuTemplates
    {
        const float MainPanelWidth = 860f;
        const string DemoScenePath = "Assets/Scenes/MenuDemo.unity";

        [UnityEditor.MenuItem("Tools/Essential/UI/Create Themes", priority = 300)]
        public static void CreateThemes()
        {
            var simple = UIThemePresets.CreateSimple(UITemplateAssets.SimpleThemePath);
            var stylish = UIThemePresets.CreateStylish(UITemplateAssets.StylishThemePath);

            // The default theme, loaded when no other is set. A copy of Stylish, so the
            // package's showpiece is what a project sees first; edit or replace it freely.
            var fallback = UIThemePresets.CreateStylish(UITemplateAssets.DefaultThemePath);

            AssetDatabase.SaveAssetIfDirty(simple);
            AssetDatabase.SaveAssetIfDirty(stylish);
            AssetDatabase.SaveAssetIfDirty(fallback);
            Debug.Log($"[Essential.UI] Themes are in {UITemplateAssets.ThemesFolder}; the default is {UITemplateAssets.DefaultThemePath}.");
        }

        [UnityEditor.MenuItem("Tools/Essential/UI/Create Screen Templates", priority = 301)]
        public static void CreateTemplates()
        {
            UITemplateAssets.EnsureTextMeshProEssentials();
            UITemplateAssets.EnsureFolder(UITemplateAssets.TemplatesFolder);

            // Built in dependency order: Pause links to Settings and Confirm, and
            // Settings links to its pages.
            var confirm = SavePrefab(BuildConfirm(), UITemplateAssets.ConfirmPath).GetComponent<MenuConfirm>();
            var audioPage = SavePrefab(BuildAudioSettings(), UITemplateAssets.AudioSettingsPath).GetComponent<MenuScreen>();
            var displayPage = SavePrefab(BuildDisplaySettings(), UITemplateAssets.DisplaySettingsPath).GetComponent<MenuScreen>();
            var settings = SavePrefab(BuildSettings(audioPage, displayPage), UITemplateAssets.SettingsPath).GetComponent<MenuScreen>();
            SavePrefab(BuildPause(settings, confirm), UITemplateAssets.PausePath);

            Debug.Log($"[Essential.UI] Screen templates are in {UITemplateAssets.TemplatesFolder}.");
        }

        /// <summary>
        /// Writes the built-in toast, banner, floating text and tooltip as prefabs to
        /// restyle. Popups use the built-in ones until a prefab is set on the theme.
        /// </summary>
        [UnityEditor.MenuItem("Tools/Essential/UI/Create Popup Templates", priority = 302)]
        public static void CreatePopupTemplates()
        {
            UITemplateAssets.EnsureTextMeshProEssentials();
            UITemplateAssets.EnsureFolder(UITemplateAssets.PopupsFolder);

            SavePrefab(PopupBuilder.BuildToast(null).gameObject, UITemplateAssets.ToastPath);
            SavePrefab(PopupBuilder.BuildBanner(null).gameObject, UITemplateAssets.BannerPath);
            SavePrefab(PopupBuilder.BuildFloatText(null).gameObject, UITemplateAssets.FloatTextPath);
            SavePrefab(PopupBuilder.BuildTooltip(null).gameObject, UITemplateAssets.TooltipPath);

            Debug.Log($"[Essential.UI] Popup templates are in {UITemplateAssets.PopupsFolder}. " +
                      "Edit one, then set it on your UITheme to use it.");
        }

        /// <summary>
        /// Creates the subtitle style asset where the runtime looks for it (or selects
        /// the existing one). Subtitles use built-in defaults until it exists.
        /// </summary>
        [UnityEditor.MenuItem("Tools/Essential/UI/Create Subtitle Style", priority = 303)]
        public static void CreateSubtitleStyle()
        {
            const string path = "Assets/Resources/" + SubtitleStyle.ResourcePath + ".asset";

            var style = AssetDatabase.LoadAssetAtPath<SubtitleStyle>(path);
            if (style == null)
            {
                UITemplateAssets.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                style = ScriptableObject.CreateInstance<SubtitleStyle>();
                AssetDatabase.CreateAsset(style, path);
                Debug.Log($"[Essential.UI] Created the subtitle style at {path}.");
            }

            Selection.activeObject = style;
            EditorGUIUtility.PingObject(style);
        }

        [UnityEditor.MenuItem("Tools/Essential/UI/Build Demo Scene", priority = 320)]
        public static void BuildDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateThemes();
            CreateTemplates();

            // Assets are loaded after the new scene exists: opening a scene unloads
            // assets nothing references, which would leave these as destroyed objects
            // and silently drop every button listener that passes one.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var simple = AssetDatabase.LoadAssetAtPath<UITheme>(UITemplateAssets.SimpleThemePath);
            var stylish = AssetDatabase.LoadAssetAtPath<UITheme>(UITemplateAssets.StylishThemePath);
            var pause = AssetDatabase.LoadAssetAtPath<MenuScreen>(UITemplateAssets.PausePath);
            var settings = AssetDatabase.LoadAssetAtPath<MenuScreen>(UITemplateAssets.SettingsPath);
            var confirm = AssetDatabase.LoadAssetAtPath<MenuConfirm>(UITemplateAssets.ConfirmPath);
            var canvas = CreateSceneCanvas();
            CreateEventSystem();

            var hint = UIFactory.CreateText("PlayingHint", canvas.transform,
                                                      "Playing. Press Esc or Start to pause.", UIStyleRole.Body);
            hint.alignment = TextAlignmentOptions.Center;
            UIFactory.Stretch(hint.rectTransform);

            var title = BuildTitle(canvas.transform, settings, confirm, simple, stylish);

            var titleOpener = new GameObject("TitleOpener").AddComponent<MenuOpener>();
            SetReference(titleOpener, "_screen", title);
            SetBool(titleOpener, "_openOnStart", true);
            SetBool(titleOpener, "_openOnPauseButton", false);

            var pauseOpener = new GameObject("PauseOpener").AddComponent<MenuOpener>();
            SetReference(pauseOpener, "_screen", pause);

            EditorSceneManager.SaveScene(scene, DemoScenePath);
            Debug.Log($"[Essential.UI] Demo scene saved to {DemoScenePath}. Press Play.");
        }

        // ------------------------------------------------------------------
        // Screens
        // ------------------------------------------------------------------

        static GameObject BuildPause(MenuScreen settings, MenuConfirm confirm)
        {
            var screen = UIFactory.CreateScreen("PauseScreen", null);
            SetBool(screen, "_pausesGame", true);

            var actions = screen.gameObject.AddComponent<MenuActions>();
            SetReference(actions, "_confirmPrefab", confirm);

            var panel = CreateMainPanel(screen, "Paused");
            var resume = UIFactory.CreateButton(panel, "Resume");
            UnityEventTools.AddVoidPersistentListener(resume.onClick, actions.CloseAll);

            var openSettings = UIFactory.CreateButton(panel, "Settings");
            UnityEventTools.AddObjectPersistentListener(openSettings.onClick, actions.Open, settings);

            var quit = UIFactory.CreateButton(panel, "Quit");
            UnityEventTools.AddVoidPersistentListener(quit.onClick, actions.Quit);

            SetReference(screen, "_firstSelected", resume);
            return screen.gameObject;
        }

        // Settings is a short hub of pages, because every row on one page no longer
        // fits a 1080p screen. Rows bind by key; rows whose module is missing hide themselves.
        static GameObject BuildSettings(MenuScreen audioPage, MenuScreen displayPage)
        {
            var screen = UIFactory.CreateScreen("SettingsScreen", null);
            var actions = screen.gameObject.AddComponent<MenuActions>();
            var panel = CreateMainPanel(screen, "Settings");

            var openAudio = UIFactory.CreateButton(panel, "Audio");
            UnityEventTools.AddObjectPersistentListener(openAudio.onClick, actions.Open, audioPage);

            var openDisplay = UIFactory.CreateButton(panel, "Display");
            UnityEventTools.AddObjectPersistentListener(openDisplay.onClick, actions.Open, displayPage);

            AddBackButton(panel, actions);
            SetReference(screen, "_firstSelected", openAudio);
            return screen.gameObject;
        }

        static GameObject BuildAudioSettings()
        {
            var screen = UIFactory.CreateScreen("AudioSettingsScreen", null);
            var actions = screen.gameObject.AddComponent<MenuActions>();
            var panel = CreateMainPanel(screen, "Audio");

            var first = UIFactory.CreateSliderRow(panel, "Master Volume", SettingKeys.MasterVolume);
            UIFactory.CreateSliderRow(panel, "Effects Volume", SettingKeys.EffectsVolume);
            UIFactory.CreateSliderRow(panel, "Music Volume", SettingKeys.MusicVolume);
            UIFactory.CreateSliderRow(panel, "Voice Volume", SettingKeys.VoiceVolume);
            UIFactory.CreateToggleRow(panel, "Subtitles", SettingKeys.Subtitles);
            UIFactory.CreateChoiceRow(panel, "Subtitle Size", SettingKeys.SubtitleSize);

            AddBackButton(panel, actions);
            SetReference(screen, "_firstSelected", first);
            return screen.gameObject;
        }

        static GameObject BuildDisplaySettings()
        {
            var screen = UIFactory.CreateScreen("DisplaySettingsScreen", null);
            var actions = screen.gameObject.AddComponent<MenuActions>();
            var panel = CreateMainPanel(screen, "Display");

            var first = UIFactory.CreateToggleRow(panel, "Fullscreen", SettingKeys.Fullscreen);
            UIFactory.CreateChoiceRow(panel, "Resolution", SettingKeys.Resolution);
            UIFactory.CreateChoiceRow(panel, "Quality", SettingKeys.Quality);
            UIFactory.CreateToggleRow(panel, "V-Sync", SettingKeys.VSync);
            UIFactory.CreateSliderRow(panel, "Screen Shake", SettingKeys.ShakeIntensity);
            UIFactory.CreateToggleRow(panel, "Hitstop", SettingKeys.Hitstop);

            AddBackButton(panel, actions);
            SetReference(screen, "_firstSelected", first);
            return screen.gameObject;
        }

        static void AddBackButton(Transform panel, MenuActions actions)
        {
            var back = UIFactory.CreateButton(panel, "Back");
            UnityEventTools.AddVoidPersistentListener(back.onClick, actions.Close);
        }

        // The same dialog Popup.Confirm builds at runtime, saved as a prefab to edit.
        // It does not pause: the screens that open it usually already do.
        static GameObject BuildConfirm() => PopupBuilder.BuildConfirm(null, pausesGame: false).gameObject;

        static MenuScreen BuildTitle(Transform canvas, MenuScreen settings, MenuConfirm confirm, UITheme simple, UITheme stylish)
        {
            var screen = UIFactory.CreateScreen("TitleScreen", canvas);
            SetEnum(screen, "_back", (int)MenuScreen.BackBehaviour.Ignore);

            var actions = screen.gameObject.AddComponent<MenuActions>();
            SetReference(actions, "_confirmPrefab", confirm);

            var panel = CreateMainPanel(screen, "Essential.UI");

            var play = UIFactory.CreateButton(panel, "Play");
            UnityEventTools.AddVoidPersistentListener(play.onClick, actions.CloseAll);

            var openSettings = UIFactory.CreateButton(panel, "Settings");
            UnityEventTools.AddObjectPersistentListener(openSettings.onClick, actions.Open, settings);

            var useSimple = UIFactory.CreateButton(panel, "Theme: Simple");
            UnityEventTools.AddObjectPersistentListener(useSimple.onClick, actions.UseTheme, simple);

            var useStylish = UIFactory.CreateButton(panel, "Theme: Stylish");
            UnityEventTools.AddObjectPersistentListener(useStylish.onClick, actions.UseTheme, stylish);

            var disabled = UIFactory.CreateButton(panel, "Online (disabled)");
            disabled.interactable = false;

            var quit = UIFactory.CreateButton(panel, "Quit");
            UnityEventTools.AddVoidPersistentListener(quit.onClick, actions.Quit);

            SetReference(screen, "_firstSelected", play);
            return screen;
        }

        static Transform CreateMainPanel(MenuScreen screen, string title)
        {
            UIFactory.CreateBackdrop(screen.transform);
            var panel = UIFactory.CreatePanel(screen.transform, MainPanelWidth);
            UIFactory.CreateCursor(panel);
            UIFactory.CreateTitle(panel, title);
            UIFactory.CreateAccentBar(panel);
            return panel;
        }

        // ------------------------------------------------------------------
        // Scene and asset plumbing
        // ------------------------------------------------------------------

        static Canvas CreateSceneCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.layer = LayerMask.NameToLayer("UI");

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }

        static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        // An existing template is kept as is: re-running setup must never overwrite a
        // screen someone has customised. Delete the prefab to regenerate it.
        static GameObject SavePrefab(GameObject root, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var prefab = existing != null ? existing : PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void SetReference(Object target, string field, Object value)
        {
            var properties = new SerializedObject(target);
            properties.FindProperty(field).objectReferenceValue = value;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var properties = new SerializedObject(target);
            properties.FindProperty(field).boolValue = value;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string field, int value)
        {
            var properties = new SerializedObject(target);
            properties.FindProperty(field).enumValueIndex = value;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
