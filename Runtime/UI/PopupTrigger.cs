using UnityEngine;
using UnityEngine.Events;

namespace Essential.UI
{
    /// <summary>
    /// Shows a popup without writing a script for it. Hook <see cref="Show()"/> to a
    /// UnityEvent such as a button's onClick or a pickup's collected event, or set
    /// <see cref="_showOn"/> so a checkpoint prefab says "Checkpoint!" as it spawns.
    /// </summary>
    [AddComponentMenu("Essential/UI/Popup Trigger")]
    public sealed class PopupTrigger : MonoBehaviour
    {
        /// <summary>Which popup the trigger shows.</summary>
        public enum PopupKind
        {
            Toast,
            Banner,
            Float,
            Confirm
        }

        /// <summary>Which lifecycle moment shows the popup, if any.</summary>
        public enum TriggerMoment
        {
            /// <summary>Nothing automatic. Call <see cref="Show()"/> yourself.</summary>
            Manual,
            Start,
            OnEnable,
            OnDisable
        }

        [SerializeField] PopupKind _kind = PopupKind.Toast;

        [Tooltip("When the popup shows. Leave on Manual to drive it from a UnityEvent or from code.")]
        [SerializeField] TriggerMoment _showOn = TriggerMoment.Manual;

        [Tooltip("The toast, the banner title, the floating text, or the question.")]
        [TextArea(1, 4)]
        [SerializeField] string _message = string.Empty;

        [Header("Banner")]
        [SerializeField] string _subtitle = string.Empty;

        [Header("Float")]
        [SerializeField] FloatStyle _floatStyle = FloatStyle.Default;

        [Tooltip("Where the text rises from, as an offset from this object, in world units.")]
        [SerializeField] Vector3 _floatOffset = new Vector3(0f, 1f, 0f);

        [Header("Confirm")]
        [SerializeField] string _yesLabel = "Yes";
        [SerializeField] string _noLabel = "No";
        [SerializeField] UnityEvent _yes = new UnityEvent();
        [SerializeField] UnityEvent _no = new UnityEvent();

        /// <summary>The text the trigger shows.</summary>
        public string Message
        {
            get => _message;
            set => _message = value;
        }

        public UnityEvent Yes => _yes;
        public UnityEvent No => _no;

        void Start()
        {
            if (_showOn == TriggerMoment.Start) Show();
        }

        void OnEnable()
        {
            if (_showOn == TriggerMoment.OnEnable) Show();
        }

        void OnDisable()
        {
            if (_showOn == TriggerMoment.OnDisable) Show();
        }

        /// <summary>Shows the popup with the message set in the inspector.</summary>
        public void Show() => Show(_message);

        /// <summary>Shows the popup with a different message, such as a score passed by a UnityEvent.</summary>
        public void Show(string message)
        {
            switch (_kind)
            {
                case PopupKind.Toast:
                    Popup.Toast(message);
                    break;
                case PopupKind.Banner:
                    Popup.Banner(message, _subtitle);
                    break;
                case PopupKind.Float:
                    Popup.Float(message, transform.position + _floatOffset, _floatStyle);
                    break;
                case PopupKind.Confirm:
                    Popup.Confirm(message, _yes.Invoke, _no.Invoke, _yesLabel, _noLabel);
                    break;
            }
        }
    }
}
