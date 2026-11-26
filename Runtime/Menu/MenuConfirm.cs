using System;
using TMPro;
using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// A yes/no dialog screen. Open it with <see cref="MenuStack.Confirm"/>, which
    /// fills in the question and calls back with the answer. Back counts as "no".
    /// </summary>
    [RequireComponent(typeof(MenuScreen))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/Menu/Menu Confirm")]
    public sealed class MenuConfirm : MonoBehaviour
    {
        [SerializeField] TMP_Text _message;
        [SerializeField] UnityEngine.UI.Button _yes;
        [SerializeField] UnityEngine.UI.Button _no;

        Action _onYes;
        Action _onNo;

        public MenuScreen Screen => GetComponent<MenuScreen>();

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

        internal void Ask(string message, Action onYes, Action onNo)
        {
            if (_message != null) _message.text = message;
            _onYes = onYes;
            _onNo = onNo;
        }

        void HandleYes() => Answer(_onYes);
        void HandleNo() => Answer(_onNo);

        void HandleBack()
        {
            MenuSounds.Play(MenuSound.Back);
            Answer(_onNo);
        }

        // The dialog closes before the callback runs, so the callback can open
        // another screen or quit without the dialog in the way.
        void Answer(Action callback)
        {
            _onYes = null;
            _onNo = null;
            if (MenuStack.Top == Screen) MenuStack.Pop();
            callback?.Invoke();
        }
    }
}
