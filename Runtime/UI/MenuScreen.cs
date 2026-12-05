using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Essential.UI
{
    /// <summary>
    /// One page of a menu: the root of a screen prefab. It handles its own entrance
    /// and exit (timed by the theme, with items staggering in), remembers where the
    /// selection was, and decides what the back button does.
    ///
    /// Open screens with <see cref="MenuStack.Push"/> rather than by activating them.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Menu Screen")]
    public sealed class MenuScreen : MonoBehaviour
    {
        /// <summary>What pressing back does on this screen.</summary>
        public enum BackBehaviour
        {
            /// <summary>Closes this screen. The usual choice.</summary>
            Close,
            /// <summary>Nothing. For a title screen, which has nowhere to go back to.</summary>
            Ignore,
            /// <summary>Raises <see cref="BackPressed"/> and lets the game decide, such as asking "Quit?".</summary>
            RaiseEvent
        }

        enum State
        {
            Hidden,
            Showing,
            Shown,
            Hiding
        }

        // The exit plays faster than the entrance: the player has already decided to
        // leave, so lingering feels like lag.
        const float ExitSpeedMultiplier = 1.6f;
        const float ScaleTransitionStart = 0.92f;

        [Tooltip("Selected when the screen opens with a pad or keyboard. Leave empty to use the first selectable item.")]
        [SerializeField] UnityEngine.UI.Selectable _firstSelected;

        [Tooltip("Pause the game while this screen is anywhere on the stack.")]
        [SerializeField] bool _pausesGame;

        [Tooltip("Hide the screen beneath while this one is open. Turn off for dialogs and popups that sit over it.")]
        [SerializeField] bool _coversPrevious = true;

        [SerializeField] BackBehaviour _back = BackBehaviour.Close;

        [SerializeField] UnityEvent _shown = new UnityEvent();
        [SerializeField] UnityEvent _hidden = new UnityEvent();
        [Tooltip("Raised when back is pressed and Back is set to Raise Event.")]
        [SerializeField] UnityEvent _backPressed = new UnityEvent();

        readonly List<MenuItem> _items = new List<MenuItem>();

        CanvasGroup _canvasGroup;
        State _state = State.Hidden;
        float _elapsedSeconds;
        GameObject _lastSelected;
        Vector3 _restScale;

        public bool PausesGame
        {
            get => _pausesGame;
            internal set => _pausesGame = value;
        }

        public bool CoversPrevious => _coversPrevious;
        public UnityEvent Shown => _shown;
        public UnityEvent Hidden => _hidden;
        public UnityEvent BackPressed => _backPressed;

        /// <summary>Sets how the screen behaves, for screens built in code.</summary>
        internal void Configure(UnityEngine.UI.Selectable firstSelected, bool pausesGame, bool coversPrevious, BackBehaviour back)
        {
            _firstSelected = firstSelected;
            _pausesGame = pausesGame;
            _coversPrevious = coversPrevious;
            _back = back;
        }

        internal bool IsHidden => _state == State.Hidden || _state == State.Hiding;
        internal bool IsInteractive => _state == State.Showing || _state == State.Shown;

        /// <summary>Where the selection should go when this screen gets focus.</summary>
        internal UnityEngine.UI.Selectable PreferredSelection
        {
            get
            {
                if (_lastSelected != null && _lastSelected.activeInHierarchy &&
                    _lastSelected.TryGetComponent<UnityEngine.UI.Selectable>(out var remembered) && remembered.IsInteractable())
                    return remembered;

                if (_firstSelected != null && _firstSelected.isActiveAndEnabled) return _firstSelected;

                return GetComponentInChildren<UnityEngine.UI.Selectable>();
            }
        }

        void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _restScale = transform.localScale;

            // Screens start closed. One placed in a scene stays out of the way until pushed.
            if (_state == State.Hidden) gameObject.SetActive(false);
        }

        void OnDestroy() => MenuStack.Forget(this);

        void Update()
        {
            if (_state != State.Showing && _state != State.Hiding) return;

            _elapsedSeconds += Time.unscaledDeltaTime * (_state == State.Hiding ? ExitSpeedMultiplier : 1f);
            ApplyTransition();
        }

        internal void Show()
        {
            // State first: activating a screen that has never been active runs its
            // Awake, which would otherwise see Hidden and switch it straight back off.
            _state = State.Showing;
            _elapsedSeconds = 0f;
            gameObject.SetActive(true);
            CollectItems();

            SetInteractable(true);
            ApplyTransition();
        }

        internal void Hide()
        {
            if (_state == State.Hidden) return;

            _state = State.Hiding;
            _elapsedSeconds = 0f;
            SetInteractable(false);
            ApplyTransition();
        }

        internal void SetInteractable(bool isInteractable)
        {
            _canvasGroup.interactable = isInteractable;
            _canvasGroup.blocksRaycasts = isInteractable;
        }

        internal void RememberSelection(GameObject selected) => _lastSelected = selected;

        internal void HandleBack()
        {
            switch (_back)
            {
                case BackBehaviour.Close:
                    UISounds.Play(UISound.Back);
                    MenuStack.Pop();
                    break;
                case BackBehaviour.RaiseEvent:
                    _backPressed.Invoke();
                    break;
            }
        }

        void CollectItems()
        {
            _items.Clear();
            GetComponentsInChildren(_items);
        }

        void ApplyTransition()
        {
            var theme = UITheme.Current;
            float duration = Mathf.Max(theme.TransitionSeconds, 0.0001f);
            bool isShowing = _state == State.Showing;

            // Items stagger in order on the way in and in reverse on the way out, so
            // the last item to arrive is the first to leave.
            float stagger = theme.Transition == MenuTransitionKind.Slide ? theme.StaggerSeconds : 0f;
            float totalSeconds = duration + stagger * Mathf.Max(0, _items.Count - 1);

            float screenProgress = Progress(_elapsedSeconds, duration, isShowing, theme.Ease);
            _canvasGroup.alpha = screenProgress;

            transform.localScale = theme.Transition == MenuTransitionKind.Scale
                ? _restScale * Mathf.LerpUnclamped(ScaleTransitionStart, 1f, screenProgress)
                : _restScale;

            ApplyItemEntrances(theme, duration, stagger, isShowing);

            if (_elapsedSeconds < totalSeconds) return;

            if (isShowing) FinishShowing();
            else FinishHiding();
        }

        void ApplyItemEntrances(UITheme theme, float duration, float stagger, bool isShowing)
        {
            bool slides = theme.Transition == MenuTransitionKind.Slide;
            var slideOffset = theme.SlideFrom.normalized * theme.SlideDistance;

            for (int i = 0; i < _items.Count; i++)
            {
                if (!slides)
                {
                    _items[i].SetEntranceOffset(Vector2.zero);
                    continue;
                }

                int order = isShowing ? i : _items.Count - 1 - i;
                float itemProgress = Progress(_elapsedSeconds - order * stagger, duration, isShowing, theme.Ease);
                _items[i].SetEntranceOffset(slideOffset * (1f - itemProgress));
            }
        }

        // 0 is fully away and 1 fully present, whichever way the screen is moving.
        static float Progress(float elapsed, float duration, bool isShowing, EaseType ease)
        {
            float linear = Mathf.Clamp01(elapsed / duration);
            return isShowing ? Ease.Evaluate(ease, linear) : 1f - Ease.OutQuad(linear);
        }

        void FinishShowing()
        {
            _state = State.Shown;
            _canvasGroup.alpha = 1f;
            foreach (var item in _items) item.SetEntranceOffset(Vector2.zero);
            _shown.Invoke();
        }

        void FinishHiding()
        {
            _state = State.Hidden;
            gameObject.SetActive(false);
            _hidden.Invoke();
        }
    }
}
