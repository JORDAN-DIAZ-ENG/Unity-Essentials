using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Essential.Menus
{
    /// <summary>
    /// Gives any uGUI selectable (Button, Toggle, Slider, <see cref="MenuChoice"/>)
    /// the menu feel: theme colors and fonts, a springy selected pose, a press dip,
    /// a staggered entrance, sounds, and hover-to-select so mouse and pad share one
    /// highlight.
    ///
    /// It sits beside the selectable instead of replacing it, so stock uGUI widgets
    /// keep working and their events stay wired the usual way.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Selectable))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/Menu/Menu Item")]
    public sealed class MenuItem : MonoBehaviour,
        ISelectHandler, IDeselectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler, IMoveHandler
    {
        [Tooltip("The part that moves and scales: a child holding the background and label. Moving a child " +
                 "rather than this object keeps layout groups from fighting the motion.")]
        [SerializeField] RectTransform _visual;

        [Tooltip("Painted the theme's Item color normally, Accent when selected.")]
        [SerializeField] UnityEngine.UI.Graphic _background;

        [Tooltip("Painted Text normally, Selected Text when selected, and given the theme's body font.")]
        [SerializeField] TMP_Text _label;

        [Tooltip("Parts painted Accent normally and Selected Text when selected, such as a slider fill or a toggle check, " +
                 "which would otherwise vanish into the accent-colored background of a selected row.")]
        [SerializeField] UnityEngine.UI.Graphic[] _accentParts = new UnityEngine.UI.Graphic[0];

        UnityEngine.UI.Selectable _selectable;
        // Pixel offsets and scale settle visibly long before the spring default of 0.0001.
        const float SettleTolerance = 0.0005f;

        Vector4Spring _motion;
        Vector2 _visualRestPosition;
        Vector2 _entranceOffset;
        bool _isSelected;
        bool _wasInteractable;
        bool _isMoving;

        public RectTransform Visual => _visual != null ? _visual : (RectTransform)transform;

        bool IsInteractable => _selectable.IsInteractable();

        void Awake()
        {
            _selectable = GetComponent<UnityEngine.UI.Selectable>();

            // The item drives every visual state itself; uGUI's own color tint
            // would fight it.
            _selectable.transition = UnityEngine.UI.Selectable.Transition.None;

            if (_visual != null) _visualRestPosition = _visual.anchoredPosition;
            _motion.Reset(RestPose());
        }

        void OnEnable()
        {
            MenuStack.ThemeChanged += HandleThemeChanged;

            var eventSystem = EventSystem.current;
            _isSelected = eventSystem != null && eventSystem.currentSelectedGameObject == gameObject;
            _wasInteractable = IsInteractable;
            _motion.Reset(TargetPose());
            _isMoving = true;
            ApplyTheme();
        }

        void OnDisable()
        {
            MenuStack.ThemeChanged -= HandleThemeChanged;

            _isSelected = false;
            _entranceOffset = Vector2.zero;
            _motion.Reset(RestPose());
            ApplyPose();
        }

        void Update()
        {
            if (_wasInteractable != IsInteractable)
            {
                _wasInteractable = IsInteractable;
                ApplyColors(MenuStack.Theme);
            }

            if (!_isMoving) return;

            var theme = MenuStack.Theme;
            _isMoving = _motion.StepUntilSettled(TargetPose(), Time.unscaledDeltaTime, theme.SpringFrequencyHz, theme.SpringDampingRatio, SettleTolerance);
            ApplyPose();
        }

        /// <summary>Set every frame by the screen during its transition.</summary>
        internal void SetEntranceOffset(Vector2 offset)
        {
            _entranceOffset = offset;
            ApplyPose();
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            _isMoving = true;
            ApplyColors(MenuStack.Theme);

            if (!MenuStack.IsSelectingSilently) MenuSounds.Play(MenuSound.Move);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            _isMoving = true;
            ApplyColors(MenuStack.Theme);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var eventSystem = EventSystem.current;
            if (!MenuStack.Theme.HoverSelects || !IsInteractable || eventSystem == null) return;
            if (eventSystem.currentSelectedGameObject == gameObject) return;

            eventSystem.SetSelectedGameObject(gameObject);
        }

        public void OnSubmit(BaseEventData eventData) => Confirm();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Confirm();
        }

        // A slider nudged sideways changes value without moving the selection, so it
        // ticks here instead of in OnSelect.
        public void OnMove(AxisEventData eventData)
        {
            bool isHorizontal = eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right;
            if (isHorizontal && IsInteractable && _selectable is UnityEngine.UI.Slider) MenuSounds.Play(MenuSound.Move);
        }

        void Confirm()
        {
            // Dragging a slider is not a confirmation.
            if (_selectable is UnityEngine.UI.Slider) return;

            if (!IsInteractable)
            {
                MenuSounds.Play(MenuSound.Error);
                return;
            }

            MenuSounds.Play(MenuSound.Confirm);

            // Dip straight to the pressed scale and let the spring bring it back:
            // reads as a physical press.
            var pose = _motion.Value;
            pose.z = MenuStack.Theme.PressScale;
            _motion.Value = pose;
            _isMoving = true;
        }

        void HandleThemeChanged()
        {
            _isMoving = true;
            ApplyTheme();
        }

        void ApplyTheme()
        {
            var theme = MenuStack.Theme;
            ApplyColors(theme);

            if (_background is UnityEngine.UI.Image image && theme.SurfaceSprite != null)
            {
                image.sprite = theme.SurfaceSprite;
                image.type = theme.SurfaceSprite.border.sqrMagnitude > 0f
                    ? UnityEngine.UI.Image.Type.Sliced
                    : UnityEngine.UI.Image.Type.Simple;
            }

            if (_label != null) MenuTypography.Apply(_label, theme.BodyFont, theme.BodySize, theme.BodyStyle);
        }

        void ApplyColors(MenuTheme theme)
        {
            bool isEnabled = IsInteractable;
            bool isHighlighted = _isSelected && isEnabled;

            if (_background != null)
                _background.color = isHighlighted ? theme.Accent : theme.Item;

            if (_label != null)
                _label.color = !isEnabled ? theme.Disabled : isHighlighted ? theme.SelectedText : theme.Text;

            var accentPartColor = !isEnabled ? theme.Disabled : isHighlighted ? theme.SelectedText : theme.Accent;
            foreach (var part in _accentParts)
            {
                if (part != null) part.color = accentPartColor;
            }
        }

        // x and y are the visual's offset, z its scale.
        Vector4 TargetPose()
        {
            if (!_isSelected || !IsInteractable) return RestPose();

            var theme = MenuStack.Theme;
            return new Vector4(theme.SelectedOffset.x, theme.SelectedOffset.y, theme.SelectedScale, 0f);
        }

        static Vector4 RestPose() => new Vector4(0f, 0f, 1f, 0f);

        void ApplyPose()
        {
            var pose = _motion.Value;
            if (_visual != null)
            {
                _visual.anchoredPosition = _visualRestPosition + new Vector2(pose.x, pose.y) + _entranceOffset;
                _visual.localScale = Vector3.one * pose.z;
            }
            else
            {
                transform.localScale = Vector3.one * pose.z;
            }
        }
    }
}
