using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Essential.UI.Editor
{
    /// <summary>
    /// Where generated menu assets go, and the project prerequisites they need. All
    /// of it lands under Assets: a package installed from git is read-only, so the
    /// game owns and edits its copies.
    /// </summary>
    internal static class UITemplateAssets
    {
        public const string Root = "Assets/Essential/UI";
        public const string ThemesFolder = Root + "/Themes";
        public const string TemplatesFolder = Root + "/Templates";

        public const string SimpleThemePath = ThemesFolder + "/Simple.asset";
        public const string StylishThemePath = ThemesFolder + "/Stylish.asset";
        public const string DefaultThemePath = "Assets/Resources/" + UITheme.ResourcePath + ".asset";

        public const string PausePath = TemplatesFolder + "/PauseScreen.prefab";
        public const string SettingsPath = TemplatesFolder + "/SettingsScreen.prefab";
        public const string AudioSettingsPath = TemplatesFolder + "/AudioSettingsScreen.prefab";
        public const string DisplaySettingsPath = TemplatesFolder + "/DisplaySettingsScreen.prefab";
        public const string ConfirmPath = TemplatesFolder + "/ConfirmDialog.prefab";

        public const string PopupsFolder = Root + "/Popups";
        public const string ToastPath = PopupsFolder + "/Toast.prefab";
        public const string BannerPath = PopupsFolder + "/Banner.prefab";
        public const string FloatTextPath = PopupsFolder + "/FloatText.prefab";
        public const string TooltipPath = PopupsFolder + "/Tooltip.prefab";

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>
        /// Imports TextMeshPro's essential resources (default font, shaders, settings)
        /// if the project lacks them, without the interactive importer window. Without
        /// them every menu label renders as nothing. Unity 7 ships them inside uGUI and
        /// removed the importer, so there is nothing to do there.
        /// </summary>
        public static void EnsureTextMeshProEssentials()
        {
#if !UNITY_7000_0_OR_NEWER
            if (TMP_Settings.instance != null) return;

            Debug.Log("[Essential.UI] Importing TextMeshPro essential resources, which menu text needs.");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
#endif
        }
    }
}
