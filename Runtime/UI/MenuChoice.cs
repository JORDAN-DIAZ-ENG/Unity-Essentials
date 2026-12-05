using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Essential.UI
{
    /// <summary>
    /// The console-menu option row: "Resolution  ‹ 1920 x 1080 ›". Left and right
    /// cycle through the options, up and down move to the next row as usual, and a
    /// click or submit steps forward. uGUI has no widget for this, which is why
    /// every game ends up writing one.
    /// </summary>
    [AddComponentMenu("Essential/UI/Menu Choice")]
    public sealed class MenuChoice : UnityEngine.UI.Selectable, ISubmitHandler, IPointerClickHandler
    {
        [Serializable]
        public sealed class ChoiceChangedEvent : UnityEvent<int> { }

        [Tooltip("Shows the current option.")]
        [SerializeField] TMP_Text _valueLabel;

        [SerializeField] List<string> _options = new List<string>();

        [SerializeField] int _index;

        [Tooltip("Stepping past the last option goes back to the first, and the other way round.")]
        [SerializeField] bool _wraps = true;

        [SerializeField] ChoiceChangedEvent _changed = new ChoiceChangedEvent();

        internal TMP_Text ValueLabel
        {
            set => _valueLabel = value;
        }

        /// <summary>Raised with the new index whenever the player changes the option.</summary>
        public ChoiceChangedEvent Changed => _changed;

        public int Index
        {
            get => _index;
            set => SetIndex(value, notify: true);
        }

        public IReadOnlyList<string> Options => _options;

        /// <summary>Replaces the option list, keeping the index in range, without raising Changed.</summary>
        public void SetOptions(IEnumerable<string> options, int index)
        {
            _options.Clear();
            _options.AddRange(options);
            SetIndex(index, notify: false);
        }

        /// <summary>Changes the option without raising Changed, for loading a saved value.</summary>
        public void SetIndexWithoutNotify(int index) => SetIndex(index, notify: false);

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
            {
                base.OnMove(eventData);
                return;
            }

            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Step(-1);
                    break;
                case MoveDirection.Right:
                    Step(1);
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        public void OnSubmit(BaseEventData eventData) => Step(1);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Step(1);
            else if (eventData.button == PointerEventData.InputButton.Right) Step(-1);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshLabel();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            _index = Mathf.Clamp(_index, 0, Mathf.Max(0, _options.Count - 1));
            RefreshLabel();
        }
#endif

        void Step(int direction)
        {
            if (!IsInteractable() || _options.Count == 0) return;

            int next = _index + direction;
            if (_wraps) next = (next % _options.Count + _options.Count) % _options.Count;

            if (next < 0 || next >= _options.Count)
            {
                UISounds.Play(UISound.Error);
                return;
            }

            SetIndex(next, notify: true);
            UISounds.Play(UISound.Move);
        }

        void SetIndex(int index, bool notify)
        {
            int clamped = _options.Count == 0 ? 0 : Mathf.Clamp(index, 0, _options.Count - 1);
            bool changed = clamped != _index;
            _index = clamped;
            RefreshLabel();

            if (changed && notify) _changed.Invoke(_index);
        }

        void RefreshLabel()
        {
            if (_valueLabel == null) return;

            _valueLabel.text = _options.Count == 0 ? "-" : "‹  " + _options[_index] + "  ›";
        }
    }
}
