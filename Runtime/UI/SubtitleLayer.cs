using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Shows one subtitle at a time at the bottom of the screen. A new line while one
    /// is up swaps the text in place, so a sentence never flickers; a line shown just
    /// as the last one was hidden waits for the fade out, so separate lines read as
    /// separate. Runs on real time, so it still fades while the game is paused.
    /// </summary>
    internal sealed class SubtitleLayer
    {
        const float FadeSeconds = 0.15f;

        struct Line
        {
            public string Text;
            public string Speaker;
            public Color? SpeakerColor;
            public float Seconds;
        }

        readonly RectTransform _layer;
        SubtitleView _view;
        Object _viewSource;
        Canvas _rootCanvas;

        Line _line;
        bool _hasLine;
        Line _pending;
        bool _hasPending;
        float _secondsLeft;
        float _alpha;

        internal SubtitleLayer(RectTransform layer) => _layer = layer;

        internal bool HasLine => _hasLine;

        internal void Show(string text, string speaker, Color? speakerColor, float seconds)
        {
            var line = new Line { Text = text, Speaker = speaker, SpeakerColor = speakerColor, Seconds = seconds };

            if (!_hasLine && _alpha > 0f)
            {
                _pending = line;
                _hasPending = true;
                return;
            }

            Apply(line);
        }

        internal void Hide()
        {
            _hasLine = false;
            _hasPending = false;
        }

        /// <summary>Re-applies the look and placement, after a setting or the subtitle style changes.</summary>
        internal void Restyle()
        {
            if (_view == null) return;

            // Rebuilds the box if a different custom one was chosen, and rewrites the
            // line so a new default speaker colour shows straight away.
            var wasActive = _view.gameObject.activeSelf;
            EnsureView();
            if (_hasLine) _view.SetLine(_line.Speaker, _line.SpeakerColor ?? SubtitleStyle.Current.SpeakerColor, _line.Text);
            _view.CanvasGroup.alpha = _alpha;
            _view.gameObject.SetActive(wasActive);

            Style(_view);
        }

        internal void Tick(float unscaledDeltaSeconds)
        {
            if (_hasLine && _line.Seconds > 0f)
            {
                _secondsLeft -= unscaledDeltaSeconds;
                if (_secondsLeft <= 0f) Hide();
            }

            var target = _hasLine && Subtitles.Enabled ? 1f : 0f;
            if (Mathf.Approximately(_alpha, target))
            {
                if (target == 0f) FinishHiding();
                return;
            }

            // Subtitles turned back on mid-line: the view was put away while hidden.
            if (target > 0f && !_view.gameObject.activeSelf) _view.gameObject.SetActive(true);

            _alpha = Mathf.MoveTowards(_alpha, target, unscaledDeltaSeconds / FadeSeconds);
            _view.CanvasGroup.alpha = _alpha;
        }

        void FinishHiding()
        {
            if (_hasPending)
            {
                _hasPending = false;
                Apply(_pending);
                return;
            }

            if (_view != null && _view.gameObject.activeSelf) _view.gameObject.SetActive(false);
        }

        void Apply(Line line)
        {
            _line = line;
            _hasLine = true;
            _secondsLeft = line.Seconds;

            EnsureView();
            _view.SetLine(line.Speaker, line.SpeakerColor ?? SubtitleStyle.Current.SpeakerColor, line.Text);
            Style(_view);

            if (!_view.gameObject.activeSelf)
            {
                _view.CanvasGroup.alpha = _alpha;
                _view.gameObject.SetActive(true);
            }
        }

        void Style(SubtitleView view)
        {
            var style = SubtitleStyle.Current;
            view.ApplyStyle(style, Subtitles.Size);

            // Keep clear of a notch or rounded corner at the bottom of the screen.
            if (_rootCanvas == null) _rootCanvas = _layer.GetComponentInParent<Canvas>().rootCanvas;
            var scale = _rootCanvas != null && _rootCanvas.scaleFactor > 0f ? _rootCanvas.scaleFactor : 1f;
            var position = view.Rect.anchoredPosition;
            position.y = style.BottomMargin + Screen.safeArea.yMin / scale;
            view.Rect.anchoredPosition = position;
        }

        void EnsureView()
        {
            var source = (Object)SubtitleStyle.Current.Prefab;
            if (_view != null && source == _viewSource) return;

            if (_view != null) Object.Destroy(_view.gameObject);

            var prefab = (SubtitleView)source;
            _view = prefab != null ? Object.Instantiate(prefab, _layer, false) : SubtitleView.CreateBuiltIn(_layer);
            _view.gameObject.SetActive(false);
            _viewSource = source;
        }
    }
}
