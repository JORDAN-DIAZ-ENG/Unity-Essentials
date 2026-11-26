using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Essential.Menus.Editor
{
    /// <summary>
    /// Writes the starter themes, the Pause / Settings / Confirm screen prefabs and
    /// a demo scene into the project. Everything is ordinary assets afterwards: copy
    /// a prefab, rearrange it, restyle it with a theme.
    /// </summary>
    public static class MenuTemplates
    {
        const float MainPanelWidth = 860f;
        const float DialogPanelWidth = 760f;
        const float DialogMessageHeight = 150f;
        const float DialogButtonSpacing = 16f;
        const string DemoScenePath = "Assets/Scenes/MenuDemo.unity";

        [UnityEditor.MenuItem("Tools/Essential/Menu/Create Themes", priority = 300)]
        public static void CreateThemes()
        {
            MenuThemePresets.CreateSimple(MenuTemplateAssets.SimpleThemePath);
            MenuThemePresets.CreateStylish(MenuTemplateAssets.StylishThemePath);

            // The default theme, loaded when no other is set. A copy of Stylish, so the
            // package's showpiece is what a project sees first; edit or replace it freely.
            MenuThemePresets.CreateStylish(MenuTemplateAssets.DefaultThemePath);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Essential.Menu] Themes are in {MenuTemplateAssets.ThemesFolder}; the default is {MenuTemplateAssets.DefaultThemePath}.");
        }

        [UnityEditor.MenuItem("Tools/Essential/Menu/Create Screen Templates", priority = 301)]
        public static void CreateTemplates()
        {
            MenuTemplateAssets.EnsureTextMeshProEssentials();
            MenuTemplateAssets.EnsureFolder(MenuTemplateAssets.TemplatesFolder);

            // Built in dependency order: Pause links to Settings and Confirm.
            var confirm = SavePrefab(BuildConfirm(), MenuTemplateAssets.ConfirmPath).GetComponent<MenuConfirm>();
            var settings = SavePrefab(BuildSettings(), MenuTemplateAssets.SettingsPath).GetComponent<MenuScreen>();
            SavePrefab(BuildPause(settings, confirm), MenuTemplateAssets.PausePath);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Essential.Menu] Screen templates are in {MenuTemplateAssets.TemplatesFolder}.");
        }

        [UnityEditor.MenuItem("Tools/Essential/Menu/Build Demo Scene", priority = 320)]
        public static void BuildDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateThemes();
            CreateTemplates();

            // Assets are loaded after the new scene exists: opening a scene unloads
            // assets nothing references, which would leave these as destroyed objects
            // and silently drop every button listener that passes one.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var simple = AssetDatabase.LoadAssetAtPath<MenuTheme>(MenuTemplateAssets.SimpleThemePath);
            var stylish = AssetDatabase.LoadAssetAtPath<MenuTheme>(MenuTemplateAssets.StylishThemePath);
            var pause = AssetDatabase.LoadAssetAtPath<MenuScreen>(MenuTemplateAssets.PausePath);
            var settings = AssetDatabase.LoadAssetAtPath<MenuScreen>(MenuTemplateAssets.SettingsPath);
            var confirm = AssetDatabase.LoadAssetAtPath<MenuConfirm>(MenuTemplateAssets.ConfirmPath);
            var canvas = CreateSceneCanvas();
            CreateEventSystem();

            var hint = MenuTemplateFactory.CreateText("PlayingHint", canvas.transform,
                                                      "Playing. Press Esc or Start to pause.", MenuStyleRole.Body);
            hint.alignment = TextAlignmentOptions.Center;
            MenuTemplateFactory.Stretch(hint.rectTransform);

            var title = BuildTitle(canvas.transform, settings, confirm, simple, stylish);

            var titleOpener = new GameObject("TitleOpener").AddComponent<MenuOpener>();
            MenuTemplateFactory.SetReference(titleOpener, "_screen", title);
            SetBool(titleOpener, "_openOnStart", true);
            SetBool(titleOpener, "_openOnPauseButton", false);

            var pauseOpener = new GameObject("PauseOpener").AddComponent<MenuOpener>();
            MenuTemplateFactory.SetReference(pauseOpener, "_screen", pause);

            EditorSceneManager.SaveScene(scene, DemoScenePath);
            Debug.Log($"[Essential.Menu] Demo scene saved to {DemoScenePath}. Press Play.");
        }

        // ------------------------------------------------------------------
        // Screens
        // ------------------------------------------------------------------

        static GameObject BuildPause(MenuScreen settings, MenuConfirm confirm)
        {
            var screen = MenuTemplateFactory.CreateScreen("PauseScreen", null);
            SetBool(screen, "_pausesGame", true);

            var actions = screen.gameObject.AddComponent<MenuActions>();
            MenuTemplateFactory.SetReference(actions, "_confirmPrefab", confirm);

            var panel = CreateMainPanel(screen, "Paused");
            var resume = MenuTemplateFactory.CreateButton(panel, "Resume");
            UnityEventTools.AddVoidPersistentListener(resume.onClick, actions.CloseAll);

            var openSettings = MenuTemplateFactory.CreateButton(panel, "Settings");
            UnityEventTools.AddObjectPersistentListener(openSettings.onClick, actions.Open, settings);

            var quit = MenuTemplateFactory.CreateButton(panel, "Quit");
            UnityEventTools.AddVoidPersistentListener(quit.onClick, actions.Quit);

            MenuTemplateFactory.SetReference(screen, "_firstSelected", resume);
            return screen.gameObject;
        }

        static GameObject BuildSettings()
        {
            var screen = MenuTemplateFactory.CreateScreen("SettingsScreen", null);
            var actions = screen.gameObject.AddComponent<MenuActions>();
            var panel = CreateMainPanel(screen, "Settings");

            // Rows bind by key; rows whose module is missing hide themselves.
            var first = MenuTemplateFactory.CreateSliderRow(panel, "Master Volume", SettingKeys.MasterVolume);
            MenuTemplateFactory.CreateSliderRow(panel, "Effects Volume", SettingKeys.EffectsVolume);
            MenuTemplateFactory.CreateSliderRow(panel, "Music Volume", SettingKeys.MusicVolume);
            MenuTemplateFactory.CreateSliderRow(panel, "Screen Shake", SettingKeys.ShakeIntensity);
            MenuTemplateFactory.CreateToggleRow(panel, "Hitstop", SettingKeys.Hitstop);
            MenuTemplateFactory.CreateToggleRow(panel, "Fullscreen", SettingKeys.Fullscreen);
            MenuTemplateFactory.CreateChoiceRow(panel, "Resolution", SettingKeys.Resolution);
            MenuTemplateFactory.CreateChoiceRow(panel, "Quality", SettingKeys.Quality);
            MenuTemplateFactory.CreateToggleRow(panel, "V-Sync", SettingKeys.VSync);

            var back = MenuTemplateFactory.CreateButton(panel, "Back");
            UnityEventTools.AddVoidPersistentListener(back.onClick, actions.Close);

            MenuTemplateFactory.SetReference(screen, "_firstSelected", first);
            return screen.gameObject;
        }

        static GameObject BuildConfirm()
        {
            var screen = MenuTemplateFactory.CreateScreen("ConfirmDialog", null);
            SetBool(screen, "_coversPrevious", false);
            SetEnum(screen, "_back", (int)MenuScreen.BackBehaviour.RaiseEvent);

            MenuTemplateFactory.CreateBackdrop(screen.transform);
            var panel = MenuTemplateFactory.CreatePanel(screen.transform, DialogPanelWidth);
            MenuTemplateFactory.CreateCursor(panel);
            MenuTemplateFactory.CreateAccentBar(panel);

            var message = MenuTemplateFactory.CreateText("Message", panel, "Are you sure?", MenuStyleRole.Body);
            message.alignment = TextAlignmentOptions.Center;
            message.textWrappingMode = TextWrappingModes.Normal;
            MenuTemplateFactory.AddLayout(message.gameObject, DialogMessageHeight);

            var buttonRow = MenuTemplateFactory.CreateRect("Buttons", panel);
            var rowLayout = buttonRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rowLayout.spacing = DialogButtonSpacing;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;

            var yes = MenuTemplateFactory.CreateButton(buttonRow, "Yes");
            var no = MenuTemplateFactory.CreateButton(buttonRow, "No");

            var dialog = screen.gameObject.AddComponent<MenuConfirm>();
            MenuTemplateFactory.SetReference(dialog, "_message", message);
            MenuTemplateFactory.SetReference(dialog, "_yes", yes);
            MenuTemplateFactory.SetReference(dialog, "_no", no);

            // "No" first: the safe answer is the one a stray button press picks.
            MenuTemplateFactory.SetReference(screen, "_firstSelected", no);
            return screen.gameObject;
        }

        static MenuScreen BuildTitle(Transform canvas, MenuScreen settings, MenuConfirm confirm, MenuTheme simple, MenuTheme stylish)
        {
            var screen = MenuTemplateFactory.CreateScreen("TitleScreen", canvas);
            SetEnum(screen, "_back", (int)MenuScreen.BackBehaviour.Ignore);

            var actions = screen.gameObject.AddComponent<MenuActions>();
            MenuTemplateFactory.SetReference(actions, "_confirmPrefab", confirm);

            var panel = CreateMainPanel(screen, "Essential.Menu");

            var play = MenuTemplateFactory.CreateButton(panel, "Play");
            UnityEventTools.AddVoidPersistentListener(play.onClick, actions.CloseAll);

            var openSettings = MenuTemplateFactory.CreateButton(panel, "Settings");
            UnityEventTools.AddObjectPersistentListener(openSettings.onClick, actions.Open, settings);

            var useSimple = MenuTemplateFactory.CreateButton(panel, "Theme: Simple");
            UnityEventTools.AddObjectPersistentListener(useSimple.onClick, actions.UseTheme, simple);

            var useStylish = MenuTemplateFactory.CreateButton(panel, "Theme: Stylish");
            UnityEventTools.AddObjectPersistentListener(useStylish.onClick, actions.UseTheme, stylish);

            var disabled = MenuTemplateFactory.CreateButton(panel, "Online (disabled)");
            disabled.interactable = false;

            var quit = MenuTemplateFactory.CreateButton(panel, "Quit");
            UnityEventTools.AddVoidPersistentListener(quit.onClick, actions.Quit);

            MenuTemplateFactory.SetReference(screen, "_firstSelected", play);
            return screen;
        }

        static Transform CreateMainPanel(MenuScreen screen, string title)
        {
            MenuTemplateFactory.CreateBackdrop(screen.transform);
            var panel = MenuTemplateFactory.CreatePanel(screen.transform, MainPanelWidth);
            MenuTemplateFactory.CreateCursor(panel);
            MenuTemplateFactory.CreateTitle(panel, title);
            MenuTemplateFactory.CreateAccentBar(panel);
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
