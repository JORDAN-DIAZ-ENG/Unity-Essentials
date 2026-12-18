using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Damage numbers and other text pinned to points in the world. Labels are pooled
    /// up to a fixed count; past it, the oldest is reused, so a shotgun blast costs no
    /// allocation and never piles up hundreds of labels.
    ///
    /// Runs on game time, so hitstop and pause freeze the numbers with the action.
    /// </summary>
    internal sealed class FloatTextLayer
    {
        const int Capacity = 64;
        const float JitterUnits = 24f;

        // Numbers that land on the same spot at nearly the same time (a shotgun, a
        // combo) stack into a column instead of drawing over each other.
        const float StackRadiusWorld = 0.5f;
        const float StackWindowSeconds = 0.3f;
        const int StackRows = 8;
        const float StackRowSpacing = 0.85f;
        const float OutlineWidth = 0.3f;
        const float FaceDilate = 0.3f;
        static readonly Color OutlineColor = Color.black;

        struct Slot
        {
            public FloatTextView View;
            public Vector3 WorldPosition;
            public float AgeSeconds;
            public float LifeSeconds;
            public float BaseScale;
            public float JitterX;
            public float StackOffsetY;
            public bool IsActive;
        }

        readonly RectTransform _layer;
        readonly Slot[] _slots = new Slot[Capacity];
        Object _viewSource;
        Material _outlineMaterial;
        TMP_FontAsset _outlineFont;

        public FloatTextLayer(RectTransform layer) => _layer = layer;

        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (var slot in _slots)
                {
                    if (slot.IsActive) count++;
                }

                return count;
            }
        }

        public void Spawn(string text, Vector3 worldPosition, Color color, float baseScale)
        {
            if (string.IsNullOrEmpty(text)) return;

            var theme = UITheme.Current;
            RetireViewsIfPrefabChanged(theme);

            float stackOffset = StackOffsetFor(worldPosition, theme.FloatSize);
            int index = FreeOrOldestSlot();
            ref var slot = ref _slots[index];
            if (slot.View == null) slot.View = CreateView(theme);

            slot.View.Set(text, color);
            slot.View.gameObject.SetActive(true);
            slot.View.Rect.SetAsLastSibling();
            slot.WorldPosition = worldPosition;
            slot.AgeSeconds = 0f;
            slot.LifeSeconds = theme.FloatSeconds;
            slot.BaseScale = baseScale;
            slot.JitterX = Random.Range(-JitterUnits, JitterUnits);
            slot.StackOffsetY = stackOffset;
            slot.IsActive = true;
        }

        public void Tick(float deltaSeconds, Camera camera, Camera canvasCamera)
        {
            float riseDistance = UITheme.Current.FloatRiseDistance;

            for (int i = 0; i < _slots.Length; i++)
            {
                ref var slot = ref _slots[i];
                if (!slot.IsActive) continue;

                slot.AgeSeconds += deltaSeconds;
                float life = slot.AgeSeconds / slot.LifeSeconds;
                if (life >= 1f || slot.View == null)
                {
                    Deactivate(ref slot);
                    continue;
                }

                if (!TryPlace(slot.WorldPosition, camera, canvasCamera, out var local))
                {
                    slot.View.SetAlpha(0f);
                    continue;
                }

                local += new Vector2(slot.JitterX, slot.StackOffsetY + FloatTextMotion.Rise(life) * riseDistance);
                slot.View.Rect.anchoredPosition = local;
                slot.View.Rect.localScale = Vector3.one * (slot.BaseScale * FloatTextMotion.Scale(slot.AgeSeconds));
                slot.View.SetAlpha(FloatTextMotion.Alpha(life));
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) Deactivate(ref _slots[i]);
        }

        bool TryPlace(Vector3 worldPosition, Camera camera, Camera canvasCamera, out Vector2 local)
        {
            local = Vector2.zero;
            if (camera == null) return false;

            var screen = camera.WorldToScreenPoint(worldPosition);

            // Behind the camera: the projection mirrors it onto the screen.
            if (screen.z < 0f) return false;

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, canvasCamera, out local);
        }

        float StackOffsetFor(Vector3 worldPosition, float rowHeight)
        {
            int neighbours = 0;
            foreach (var slot in _slots)
            {
                if (!slot.IsActive || slot.AgeSeconds > StackWindowSeconds) continue;
                if ((slot.WorldPosition - worldPosition).sqrMagnitude > StackRadiusWorld * StackRadiusWorld) continue;

                neighbours++;
            }

            return neighbours % StackRows * rowHeight * StackRowSpacing;
        }

        int FreeOrOldestSlot()
        {
            int oldest = 0;
            float oldestAge = -1f;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive) return i;

                if (_slots[i].AgeSeconds <= oldestAge) continue;

                oldestAge = _slots[i].AgeSeconds;
                oldest = i;
            }

            return oldest;
        }

        static void Deactivate(ref Slot slot)
        {
            slot.IsActive = false;
            if (slot.View != null) slot.View.gameObject.SetActive(false);
        }

        FloatTextView CreateView(UITheme theme)
        {
            var prefab = theme.FloatTextPrefab;
            if (prefab != null) return Object.Instantiate(prefab, _layer, false);

            var view = PopupBuilder.BuildFloatText(_layer);
            ApplyOutline(view.Label);
            return view;
        }

        // One bold, outlined material shared by every built-in label, so the numbers stay
        // readable on any background and still draw in a single batch.
        void ApplyOutline(TMP_Text label)
        {
            if (label.font == null) return;

            if (_outlineMaterial == null || _outlineFont != label.font)
            {
                _outlineFont = label.font;
                _outlineMaterial = new Material(label.font.material) { name = "FloatText Outline (Essential.UI)" };
                _outlineMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
                _outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
                _outlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, OutlineColor);
                _outlineMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, FaceDilate);
                ShaderUtilities.UpdateShaderRatios(_outlineMaterial);
            }

            label.fontSharedMaterial = _outlineMaterial;
        }

        void RetireViewsIfPrefabChanged(UITheme theme)
        {
            var source = (Object)theme.FloatTextPrefab;
            if (source == _viewSource) return;

            _viewSource = source;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].View != null) Object.Destroy(_slots[i].View.gameObject);
                _slots[i] = default;
            }
        }
    }
}
