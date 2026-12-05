using System;
using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// A yes/no dialog screen. Open it with <see cref="Popup.Confirm"/>, which fills
    /// in the question and the button labels and calls back with the answer. Back
    /// counts as "no".
    /// </summary>
    [RequireComponent(typeof(MenuScreen))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Menu Confirm")]
    public sealed class MenuConfirm : MonoBehaviour
    {
        [SerializeField] TMP_Text _message;
        [SerializeField] UnityEngine.UI.Button _yes;
        [SerializeField] UnityEngine.UI.Button _no;

        Action _onYes;
        Action _onNo;

        public MenuScreen Screen => GetComponent<MenuScreen>();

        /// <summary>True while the dialog is waiting for an answer.</summary>
        internal bool IsAsking { get; private set; }

        void Awake()
        {
            if (_yes != null) _yes.onClick.AddListener(HandleYes);
            if (_no != null) _no.onClick.AddListener(HandleNo);
            Screen.BackPressed.AddListener(HandleBack);
        }

        void OnDestroy()
        {
            if (_yes != null) _yes.onClick.RemoveListener(HandleYes);
            if (_no != null) _no.onClick.RemoveListener(HandleNo);
            Screen.BackPressed.RemoveListener(HandleBack);
        }

        /// <summary>Wires the parts, for dialogs built in code. Call before the object is first enabled.</summary>
        internal void Configure(TMP_Text message, UnityEngine.UI.Button yes, UnityEngine.UI.Button no)
        {
            _message = message;
            _yes = yes;
            _no = no;
        }

        internal void Ask(string message, string yesLabel, string noLabel, Action onYes, Action onNo)
        {
            if (_message != null) _message.text = message;
            SetLabel(_yes, yesLabel);
            SetLabel(_no, noLabel);
            _onYes = onYes;
            _onNo = onNo;
            IsAsking = true;
        }

        /// <summary>Forgets the question without answering it, for a dialog closed by a scene change.</summary>
        internal void Dismiss()
        {
            _onYes = null;
            _onNo = null;
            IsAsking = false;
        }

        static void SetLabel(UnityEngine.UI.Button button, string label)
        {
            if (button == null || string.IsNullOrEmpty(label)) return;

            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
        }

        void HandleYes() => Answer(_onYes);
        void HandleNo() => Answer(_onNo);

        void HandleBack()
        {
            UISounds.Play(UISound.Back);
            Answer(_onNo);
        }

        // The dialog closes before the callback runs, so the callback can open
        // another screen or quit without the dialog in the way.
        void Answer(Action callback)
        {
            if (!IsAsking) return;

            Dismiss();
            MenuStack.Close(Screen);
            callback?.Invoke();
        }
    }
}
