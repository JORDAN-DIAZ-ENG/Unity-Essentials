using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// The one tooltip box. It waits for the pointer or selection to rest on an
    /// element, then appears below it, or above it when there is no room below,
    /// kept inside the screen. Runs on real time, so tooltips work in a pause menu.
    /// </summary>
    internal sealed class TooltipLayer
    {
        const float GapUnits = 12f;
        const float ScreenMarginUnits = 8f;
        const float FadeSeconds = 0.1f;

        static readonly Vector3[] Corners = new Vector3[4];

        readonly RectTransform _layer;
        TooltipView _view;
        Object _viewSource;
        Tooltip _target;
        float _restSeconds;
        float _alpha;

        public TooltipLayer(RectTransform layer) => _layer = layer;

        public Tooltip Target => _target;
        public bool IsVisible => _view != null && _view.gameObject.activeSelf && _alpha > 0f;

        public void Request(Tooltip target)
        {
            if (target == null || target == _target) return;

            _target = target;
            _restSeconds = 0f;
            _alpha = 0f;
            HideView();
        }

        public void Release(Tooltip target)
        {
            if (target != _target) return;

            _target = null;
            HideView();
        }

        public void Refresh(Tooltip target)
        {
            if (target != _target || _view == null || !_view.gameObject.activeSelf) return;

            _view.SetText(target.Text);
            Place(target);
        }

        public void Tick(float unscaledDeltaSeconds)
        {
            if (_target == null) return;

            if (!_target.isActiveAndEnabled || string.IsNullOrEmpty(_target.Text) || _target.Rect == null)
            {
                Release(_target);
                return;
            }

            _restSeconds += unscaledDeltaSeconds;
            if (_restSeconds < UITheme.Current.TooltipDelaySeconds) return;

            if (_view == null || !_view.gameObject.activeSelf) ShowView(_target);

            _alpha = Mathf.Min(1f, _alpha + unscaledDeltaSeconds / FadeSeconds);
            _view.CanvasGroup.alpha = _alpha;
            Place(_target);
        }

        public void Clear()
        {
            _target = null;
            HideView();
        }

        void ShowView(Tooltip target)
        {
            EnsureView();
            _view.gameObject.SetActive(true);
            _view.SetText(target.Text);
            _view.CanvasGroup.alpha = 0f;
        }

        void HideView()
        {
            _alpha = 0f;
            if (_view != null) _view.gameObject.SetActive(false);
        }

        void Place(Tooltip target)
        {
            var rect = _view.Rect;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            if (!TryGetTargetBounds(target, out var targetMin, out var targetMax)) return;

            var size = rect.rect.size;
            var layerRect = _layer.rect;
            float centreX = (targetMin.x + targetMax.x) * 0.5f;

            float below = targetMin.y - GapUnits - size.y * 0.5f;
            float above = targetMax.y + GapUnits + size.y * 0.5f;
            bool fitsBelow = below - size.y * 0.5f >= layerRect.yMin + ScreenMarginUnits;
            float y = fitsBelow ? below : above;

            float halfWidth = size.x * 0.5f;
            float x = Mathf.Clamp(centreX,
                                  layerRect.xMin + ScreenMarginUnits + halfWidth,
                                  Mathf.Max(layerRect.xMin + ScreenMarginUnits + halfWidth, layerRect.xMax - ScreenMarginUnits - halfWidth));

            rect.anchoredPosition = new Vector2(x, y);
        }

        // The target's bounds in this layer's space, whatever canvas the target is on.
        bool TryGetTargetBounds(Tooltip target, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);

            target.Rect.GetWorldCorners(Corners);
            var eventCamera = target.EventCamera;
            var layerCamera = UIRuntime.Existing != null ? UIRuntime.Existing.CanvasCamera : null;

            foreach (var corner in Corners)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(eventCamera, corner);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, layerCamera, out var local)) return false;

                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            return true;
        }

        void EnsureView()
        {
            var source = (Object)UITheme.Current.TooltipPrefab;
            if (_view != null && source == _viewSource) return;

            if (_view != null) Object.Destroy(_view.gameObject);

            var prefab = (TooltipView)source;
            _view = prefab != null ? Object.Instantiate(prefab, _layer, false) : PopupBuilder.BuildTooltip(_layer);
            _viewSource = source;
        }
    }
}
