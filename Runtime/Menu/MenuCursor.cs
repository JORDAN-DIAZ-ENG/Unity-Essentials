using UnityEngine;
using UnityEngine.EventSystems;

namespace Essential.Menus
{
    /// <summary>
    /// A highlight shape that springs from item to item as the selection moves: the
    /// red slash in Persona, the sliding bar in Smash. Put it on a graphic inside a
    /// screen, behind the items; it finds the selected <see cref="MenuItem"/>, matches
    /// its rectangle (plus padding), and chases it with a spring so fast navigation
    /// swoops instead of teleporting.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/Menu/Menu Cursor")]
    public sealed class MenuCursor : MonoBehaviour
    {
        [Tooltip("Extra size around the selected item, in canvas units.")]
        [SerializeField] Vector2 _padding = new Vector2(24f, 8f);

        [Tooltip("How fast the cursor chases the selection, in oscillations per second.")]
        [Min(0.1f)]
        [SerializeField] float _frequencyHz = 6f;

        [Tooltip("Low values overshoot and wobble into place; values near 1 glide.")]
        [Range(0.05f, 0.95f)]
        [SerializeField] float _dampingRatio = 0.6f;

        readonly Vector3[] _corners = new Vector3[4];

        RectTransform _rectTransform;
        RectTransform _parent;
        Transform _scope;
        // Pixel positions and sizes settle visibly long before the spring default of 0.0001.
        const float SettleTolerance = 0.0005f;

        Vector4Spring _spring;
        GameObject _target;
        bool _hasTarget;

        void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _parent = _rectTransform.parent as RectTransform;

            // Only follow selection on this cursor's own screen, so a dialog opened
            // over it does not drag the cursor out of place.
            var screen = GetComponentInParent<MenuScreen>(true);
            _scope = screen != null ? screen.transform : _parent.root;

            // Positioned by centre and size in parent space, independent of how it
            // was anchored in the prefab.
            _rectTransform.anchorMin = _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        void OnEnable()
        {
            _hasTarget = false;
            SetVisible(false);
        }

        void LateUpdate()
        {
            var eventSystem = EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;

            bool isFollowing = MenuStack.Theme.UseCursor && selected != null && selected.transform.IsChildOf(_scope);
            if (!isFollowing || !selected.TryGetComponent<MenuItem>(out var item))
            {
                SetVisible(false);
                _hasTarget = false;
                return;
            }

            var goal = GoalFor(item.Visual);

            // The first target is snapped to, so the cursor appears on the item
            // rather than flying in from wherever it was last.
            if (!_hasTarget || _target == null)
            {
                _spring.Reset(goal);
                _hasTarget = true;
            }

            _target = selected;
            _spring.StepUntilSettled(goal, Time.unscaledDeltaTime, _frequencyHz, _dampingRatio, SettleTolerance);

            _rectTransform.anchoredPosition = new Vector2(_spring.Value.x, _spring.Value.y);
            _rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, _spring.Value.z), Mathf.Max(0f, _spring.Value.w));
            SetVisible(true);
        }

        // x, y: the target's centre in this cursor's parent space; z, w: its size.
        Vector4 GoalFor(RectTransform target)
        {
            target.GetWorldCorners(_corners);
            var bottomLeft = (Vector2)_parent.InverseTransformPoint(_corners[0]);
            var topRight = (Vector2)_parent.InverseTransformPoint(_corners[2]);

            // Anchored position is measured from the parent's centre, since the
            // cursor is anchored there.
            var centre = (bottomLeft + topRight) * 0.5f - _parent.rect.center;
            var size = topRight - bottomLeft + _padding * 2f;
            return new Vector4(centre.x, centre.y, size.x, size.y);
        }

        void SetVisible(bool isVisible)
        {
            if (TryGetComponent<CanvasRenderer>(out var canvasRenderer)) canvasRenderer.cull = !isVisible;
        }
    }
}
