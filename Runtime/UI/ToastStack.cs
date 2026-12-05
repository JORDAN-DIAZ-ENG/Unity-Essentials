using System.Collections.Generic;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Shows the toasts a <see cref="ToastFeed"/> decides on: stacked from the
    /// theme's corner, sliding in from the edge, sliding up to close a gap, and
    /// fading out. Runs on real time, so toasts behave the same under pause and hitstop.
    /// </summary>
    internal sealed class ToastStack
    {
        const float ScreenMarginUnits = 32f;
        const float SpacingUnits = 12f;
        const float EnterSeconds = 0.25f;
        const float ExitSeconds = 0.2f;
        const float SettleSharpness = 14f;
        const float MergePunchScale = 1.08f;
        const float PunchSharpness = 12f;

        sealed class Slot
        {
            public ToastView View;
            public Object Source;
            public ToastFeed.Entry Entry;
            public float Presence;
            public bool IsLeaving;
            public float StackOffset;
            public float Scale = 1f;
        }

        readonly RectTransform _layer;
        readonly ToastFeed _feed;
        readonly List<Slot> _slots = new List<Slot>();
        readonly Stack<ToastView> _pool = new Stack<ToastView>();
        readonly List<ToastFeed.Entry> _expired = new List<ToastFeed.Entry>();
        readonly List<ToastFeed.Entry> _promoted = new List<ToastFeed.Entry>();
        Object _poolSource;

        public ToastStack(RectTransform layer)
        {
            _layer = layer;
            var theme = UITheme.Current;
            _feed = new ToastFeed(theme.MaxToasts, theme.ToastSeconds);
        }

        public int ShownCount => _feed.Shown.Count;
        public int WaitingCount => _feed.WaitingCount;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            var entry = _feed.Add(message, out bool mergedIntoShown);
            if (!mergedIntoShown) return;

            var slot = FindSlot(entry);
            if (slot == null) return;

            slot.View.SetMessage(entry.DisplayText);
            slot.Scale = MergePunchScale;
        }

        public void Tick(float unscaledDeltaSeconds)
        {
            var theme = UITheme.Current;
            _feed.MaxShown = theme.MaxToasts;
            _feed.LifeSeconds = theme.ToastSeconds;

            _expired.Clear();
            _promoted.Clear();
            _feed.Tick(unscaledDeltaSeconds, _expired, _promoted);

            foreach (var entry in _expired) BeginLeaving(entry);
            foreach (var entry in _promoted) Arrive(entry, theme);

            Animate(theme.ToastCorner, unscaledDeltaSeconds);
        }

        public void Clear()
        {
            _feed.Clear();
            for (int i = _slots.Count - 1; i >= 0; i--) Release(_slots[i]);
            _slots.Clear();
        }

        void Arrive(ToastFeed.Entry entry, UITheme theme)
        {
            var source = (Object)theme.ToastPrefab;
            var view = Acquire(source);
            view.SetMessage(entry.DisplayText);
            view.gameObject.SetActive(true);

            _slots.Add(new Slot { View = view, Source = source, Entry = entry, StackOffset = NextStackOffset() });
            UISounds.Play(UISound.Toast);
        }

        void BeginLeaving(ToastFeed.Entry entry)
        {
            var slot = FindSlot(entry);
            if (slot != null) slot.IsLeaving = true;
        }

        void Animate(ScreenCorner corner, float deltaSeconds)
        {
            var anchor = CornerAnchor(corner);
            float inward = anchor.y > 0.5f ? -1f : 1f;
            float outward = anchor.x > 0.5f ? 1f : -1f;
            float settle = Smooth.Factor(SettleSharpness, deltaSeconds);
            float punchSettle = Smooth.Factor(PunchSharpness, deltaSeconds);

            float stackOffset = 0f;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                var rect = slot.View.Rect;
                rect.anchorMin = rect.anchorMax = rect.pivot = anchor;

                if (slot.IsLeaving)
                {
                    slot.Presence -= deltaSeconds / ExitSeconds;
                    if (slot.Presence <= 0f)
                    {
                        Release(slot);
                        _slots.RemoveAt(i);
                        i--;
                        continue;
                    }
                }
                else
                {
                    slot.Presence = Mathf.Min(1f, slot.Presence + deltaSeconds / EnterSeconds);
                    slot.StackOffset = Mathf.Lerp(slot.StackOffset, stackOffset, settle);
                    stackOffset += rect.rect.height + SpacingUnits;
                }

                float eased = Ease.OutCubic(Mathf.Clamp01(slot.Presence));
                float slide = (1f - eased) * (rect.rect.width + ScreenMarginUnits) * outward;

                rect.anchoredPosition = new Vector2(-outward * ScreenMarginUnits + slide,
                                                    inward * (ScreenMarginUnits + slot.StackOffset));
                slot.Scale = Mathf.Lerp(slot.Scale, 1f, punchSettle);
                rect.localScale = Vector3.one * slot.Scale;
                slot.View.CanvasGroup.alpha = eased;
            }
        }

        // A new toast starts where it will sit, below the ones already showing, so
        // it slides in sideways rather than also dropping into place.
        float NextStackOffset()
        {
            float offset = 0f;
            foreach (var slot in _slots)
            {
                if (!slot.IsLeaving) offset += slot.View.Rect.rect.height + SpacingUnits;
            }

            return offset;
        }

        static Vector2 CornerAnchor(ScreenCorner corner)
        {
            switch (corner)
            {
                case ScreenCorner.TopLeft: return new Vector2(0f, 1f);
                case ScreenCorner.BottomLeft: return new Vector2(0f, 0f);
                case ScreenCorner.BottomRight: return new Vector2(1f, 0f);
                default: return new Vector2(1f, 1f);
            }
        }

        Slot FindSlot(ToastFeed.Entry entry)
        {
            foreach (var slot in _slots)
            {
                if (slot.Entry == entry && !slot.IsLeaving) return slot;
            }

            return null;
        }

        ToastView Acquire(Object source)
        {
            // A theme switch to a different toast prefab retires the old pool.
            if (source != _poolSource)
            {
                while (_pool.Count > 0) DestroyView(_pool.Pop());
                _poolSource = source;
            }

            while (_pool.Count > 0)
            {
                var pooled = _pool.Pop();
                if (pooled != null) return pooled;
            }

            var prefab = (ToastView)source;
            return prefab != null ? Object.Instantiate(prefab, _layer, false) : PopupBuilder.BuildToast(_layer);
        }

        void Release(Slot slot)
        {
            if (slot.View == null) return;

            if (slot.Source != _poolSource)
            {
                DestroyView(slot.View);
                return;
            }

            slot.View.gameObject.SetActive(false);
            _pool.Push(slot.View);
        }

        static void DestroyView(ToastView view)
        {
            if (view != null) Object.Destroy(view.gameObject);
        }
    }
}
