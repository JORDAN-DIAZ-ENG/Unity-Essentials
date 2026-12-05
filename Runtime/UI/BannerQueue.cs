using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Plays banners one at a time: each slams in, holds for the theme's time, and
    /// leaves before the next one starts. Runs on real time, so a banner shown as the
    /// game pauses still plays out.
    /// </summary>
    internal sealed class BannerQueue
    {
        const float EnterSeconds = 0.32f;
        const float ExitSeconds = 0.22f;
        const float EnterStartScale = 1.6f;
        const float ExitEndScale = 0.94f;

        enum Phase
        {
            Idle,
            Entering,
            Holding,
            Leaving
        }

        readonly struct Request
        {
            public readonly string Title;
            public readonly string Subtitle;

            public Request(string title, string subtitle)
            {
                Title = title;
                Subtitle = subtitle;
            }
        }

        readonly RectTransform _layer;
        readonly Queue<Request> _waiting = new Queue<Request>();
        BannerView _view;
        UnityEngine.Object _viewSource;
        Phase _phase;
        float _phaseSeconds;

        public BannerQueue(RectTransform layer) => _layer = layer;

        /// <summary>Raised as a banner lands, for bridges such as Juice's camera shake.</summary>
        public static event Action Landed;

        public bool IsShowing => _phase != Phase.Idle;
        public int WaitingCount => _waiting.Count;

        public void Show(string title, string subtitle)
        {
            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(subtitle)) return;

            _waiting.Enqueue(new Request(title, subtitle));
        }

        public void Tick(float unscaledDeltaSeconds)
        {
            if (_phase == Phase.Idle)
            {
                if (_waiting.Count == 0) return;
                Begin(_waiting.Dequeue());
            }

            _phaseSeconds += unscaledDeltaSeconds;

            switch (_phase)
            {
                case Phase.Entering:
                    float enter = Mathf.Clamp01(_phaseSeconds / EnterSeconds);
                    Pose(Ease.OutCubic(enter), Mathf.LerpUnclamped(EnterStartScale, 1f, Ease.OutBack(enter)));
                    if (enter >= 1f) NextPhase(Phase.Holding);
                    break;

                case Phase.Holding:
                    Pose(1f, 1f);
                    if (_phaseSeconds >= UITheme.Current.BannerSeconds) NextPhase(Phase.Leaving);
                    break;

                case Phase.Leaving:
                    float exit = Mathf.Clamp01(_phaseSeconds / ExitSeconds);
                    Pose(1f - Ease.OutQuad(exit), Mathf.Lerp(1f, ExitEndScale, exit));
                    if (exit >= 1f) Finish();
                    break;
            }
        }

        public void Clear()
        {
            _waiting.Clear();
            Finish();
        }

        void Begin(Request request)
        {
            EnsureView();
            _view.SetText(request.Title, request.Subtitle);
            _view.gameObject.SetActive(true);
            _view.Rect.SetAsLastSibling();
            NextPhase(Phase.Entering);
            Pose(0f, EnterStartScale);

            UISounds.Play(UISound.Banner);
            Landed?.Invoke();
        }

        void NextPhase(Phase phase)
        {
            _phase = phase;
            _phaseSeconds = 0f;
        }

        void Finish()
        {
            _phase = Phase.Idle;
            _phaseSeconds = 0f;
            if (_view != null) _view.gameObject.SetActive(false);
        }

        void Pose(float alpha, float scale)
        {
            _view.CanvasGroup.alpha = alpha;
            _view.Rect.localScale = Vector3.one * scale;
        }

        void EnsureView()
        {
            var source = (UnityEngine.Object)UITheme.Current.BannerPrefab;
            if (_view != null && source == _viewSource) return;

            if (_view != null) UnityEngine.Object.Destroy(_view.gameObject);

            var prefab = (BannerView)source;
            _view = prefab != null ? UnityEngine.Object.Instantiate(prefab, _layer, false) : PopupBuilder.BuildBanner(_layer);
            _viewSource = source;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Landed = null;
    }
}
