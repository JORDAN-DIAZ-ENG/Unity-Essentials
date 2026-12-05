using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Builds the popups that ship with the package, out of themed parts, so every
    /// popup works with no prefab and still follows the active theme. A theme that
    /// sets its own prefab skips these.
    /// </summary>
    internal static class PopupBuilder
    {
        const float DialogPanelWidth = 760f;
        const float DialogMessageHeight = 150f;
        const float DialogButtonSpacing = 16f;

        static readonly Vector2 ToastSize = new Vector2(560f, 84f);
        const float ToastAccentWidth = 10f;
        const float ToastTextInset = 30f;
        const float ToastTextSize = 30f;

        const float BannerHeight = 230f;
        const float BannerAccentHeight = 8f;
        const float BannerTitleHeight = 140f;
        const float BannerSubtitleHeight = 56f;
        const float BannerTitleSize = 110f;
        const float BannerSubtitleSize = 38f;

        const float TooltipTextSize = 26f;
        static readonly Vector2 TooltipPadding = new Vector2(22f, 14f);

        public static MenuConfirm BuildConfirm(Transform parent, bool pausesGame)
        {
            var screen = UIFactory.CreateScreen("ConfirmDialog", parent);

            UIFactory.CreateBackdrop(screen.transform);
            var panel = UIFactory.CreatePanel(screen.transform, DialogPanelWidth);
            UIFactory.CreateCursor(panel);
            UIFactory.CreateAccentBar(panel);

            var message = UIFactory.CreateText("Message", panel, "Are you sure?", UIStyleRole.Body);
            message.alignment = TextAlignmentOptions.Center;
            message.textWrappingMode = TextWrappingModes.Normal;
            UIFactory.AddLayout(message.gameObject, DialogMessageHeight);

            var buttonRow = UIFactory.CreateRect("Buttons", panel);
            var rowLayout = buttonRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rowLayout.spacing = DialogButtonSpacing;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;

            var yes = UIFactory.CreateButton(buttonRow, "Yes");
            var no = UIFactory.CreateButton(buttonRow, "No");

            var dialog = screen.gameObject.AddComponent<MenuConfirm>();
            dialog.Configure(message, yes, no);

            // "No" first: the safe answer is the one a stray button press picks.
            // Dialogs sit over whatever opened them rather than hiding it.
            screen.Configure(no, pausesGame, coversPrevious: false, MenuScreen.BackBehaviour.RaiseEvent);
            return dialog;
        }

        public static ToastView BuildToast(Transform parent)
        {
            var root = UIFactory.CreateRect("Toast", parent);
            root.gameObject.SetActive(false);
            root.sizeDelta = ToastSize;
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var background = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.raycastTarget = false;
            UIFactory.Style(background, UIStyleRole.Panel);
            root.gameObject.AddComponent<UISkew>();

            var accent = UIFactory.CreateRect("Accent", root);
            accent.anchorMin = Vector2.zero;
            accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.sizeDelta = new Vector2(ToastAccentWidth, 0f);
            var accentImage = accent.gameObject.AddComponent<UnityEngine.UI.Image>();
            accentImage.raycastTarget = false;
            UIFactory.Style(accentImage, UIStyleRole.Accent);

            var message = UIFactory.CreateText("Message", root, string.Empty, UIStyleRole.Body);
            message.alignment = TextAlignmentOptions.MidlineLeft;
            message.GetComponent<UIStyle>().SizeOverride = ToastTextSize;
            UIFactory.Stretch(message.rectTransform);
            message.rectTransform.offsetMin = new Vector2(ToastTextInset, 0f);
            message.rectTransform.offsetMax = new Vector2(-ToastTextInset * 0.5f, 0f);

            var view = root.gameObject.AddComponent<ToastView>();
            view.Configure(message);
            return view;
        }

        public static BannerView BuildBanner(Transform parent)
        {
            var root = UIFactory.CreateRect("Banner", parent);
            root.gameObject.SetActive(false);
            root.anchorMin = new Vector2(0f, 0.5f);
            root.anchorMax = new Vector2(1f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(0f, BannerHeight);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var strip = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            strip.raycastTarget = false;
            UIFactory.Style(strip, UIStyleRole.Panel);
            root.gameObject.AddComponent<UISkew>();

            CreateBannerEdge(root, "TopEdge", top: true);
            CreateBannerEdge(root, "BottomEdge", top: false);

            var title = UIFactory.CreateText("Title", root, string.Empty, UIStyleRole.Title);
            title.alignment = TextAlignmentOptions.Center;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 0.5f);
            titleRect.sizeDelta = new Vector2(0f, BannerTitleHeight);
            titleRect.anchoredPosition = new Vector2(0f, BannerSubtitleHeight * 0.35f);

            var subtitle = UIFactory.CreateText("Subtitle", root, string.Empty, UIStyleRole.Body);
            subtitle.alignment = TextAlignmentOptions.Center;
            var subtitleRect = subtitle.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 0.5f);
            subtitleRect.anchorMax = new Vector2(1f, 0.5f);
            subtitleRect.sizeDelta = new Vector2(0f, BannerSubtitleHeight);
            subtitleRect.anchoredPosition = new Vector2(0f, -BannerTitleHeight * 0.42f);

            // The theme sizes these from its title and body sizes; a banner is louder.
            title.GetComponent<UIStyle>().SizeOverride = BannerTitleSize;
            subtitle.GetComponent<UIStyle>().SizeOverride = BannerSubtitleSize;

            var view = root.gameObject.AddComponent<BannerView>();
            view.Configure(title, subtitle);
            return view;
        }

        public static FloatTextView BuildFloatText(Transform parent)
        {
            var label = UIFactory.CreateLabel("FloatText", parent, string.Empty);
            label.gameObject.SetActive(false);
            label.enableAutoSizing = false;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.overflowMode = TextOverflowModes.Overflow;
            label.rectTransform.sizeDelta = new Vector2(400f, 100f);

            var theme = UITheme.Current;
            if (theme.TitleFont != null) label.font = theme.TitleFont;
            label.fontSize = theme.FloatSize;

            var view = label.gameObject.AddComponent<FloatTextView>();
            view.Configure(label);
            return view;
        }

        public static TooltipView BuildTooltip(Transform parent)
        {
            var root = UIFactory.CreateRect("Tooltip", parent);
            root.gameObject.SetActive(false);
            root.pivot = new Vector2(0.5f, 1f);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var background = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.raycastTarget = false;
            UIFactory.Style(background, UIStyleRole.Panel);

            var text = UIFactory.CreateText("Text", root, string.Empty, UIStyleRole.Body);
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.GetComponent<UIStyle>().SizeOverride = TooltipTextSize;
            UIFactory.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = TooltipPadding;
            text.rectTransform.offsetMax = -TooltipPadding;

            var view = root.gameObject.AddComponent<TooltipView>();
            view.Configure(text);
            return view;
        }

        static void CreateBannerEdge(RectTransform banner, string name, bool top)
        {
            var edge = UIFactory.CreateRect(name, banner);
            float y = top ? 1f : 0f;
            edge.anchorMin = new Vector2(0f, y);
            edge.anchorMax = new Vector2(1f, y);
            edge.pivot = new Vector2(0.5f, top ? 0f : 1f);
            edge.sizeDelta = new Vector2(0f, BannerAccentHeight);

            var image = edge.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            UIFactory.Style(image, UIStyleRole.Accent);
        }
    }
}
