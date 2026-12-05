using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Connects a Slider, Toggle or <see cref="MenuChoice"/> to a setting registered
    /// with <see cref="GameSettings"/>, by key. The control shows the live value when
    /// it appears and writes back (and saves) as the player changes it, so a
    /// settings screen needs no code at all.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Menu Binding")]
    public sealed class MenuBinding : MonoBehaviour
    {
        [Tooltip("The setting's key, such as audio.master. See SettingKeys for the built-in ones.")]
        [SerializeField] string _key = string.Empty;

        [Tooltip("Hide this row when nothing has registered the key, for example an audio row in a game without Essential.Audio.")]
        [SerializeField] bool _hideWhenMissing = true;

        UnityEngine.UI.Slider _slider;
        UnityEngine.UI.Toggle _toggle;
        MenuChoice _choice;
        GameSetting _setting;

        public string Key
        {
            get => _key;
            internal set => _key = value;
        }

        void Awake()
        {
            _slider = GetComponent<UnityEngine.UI.Slider>();
            _toggle = GetComponent<UnityEngine.UI.Toggle>();
            _choice = GetComponent<MenuChoice>();
        }

        // Hidden here rather than in OnEnable: Unity refuses to deactivate an object
        // from inside its own activation.
        void Start()
        {
            if (_setting == null && _hideWhenMissing) gameObject.SetActive(false);
        }

        void OnEnable()
        {
            _setting = GameSettings.Find(_key);
            if (_setting == null) return;

            PullValue();

            if (_slider != null) _slider.onValueChanged.AddListener(HandleSliderChanged);
            if (_toggle != null) _toggle.onValueChanged.AddListener(HandleToggleChanged);
            if (_choice != null) _choice.Changed.AddListener(HandleChoiceChanged);
        }

        void OnDisable()
        {
            if (_slider != null) _slider.onValueChanged.RemoveListener(HandleSliderChanged);
            if (_toggle != null) _toggle.onValueChanged.RemoveListener(HandleToggleChanged);
            if (_choice != null) _choice.Changed.RemoveListener(HandleChoiceChanged);
        }

        void PullValue()
        {
            switch (_setting.Kind)
            {
                case GameSettingKind.Float when _slider != null:
                    _slider.minValue = _setting.Min;
                    _slider.maxValue = _setting.Max;
                    _slider.SetValueWithoutNotify(_setting.GetFloat());
                    break;
                case GameSettingKind.Bool when _toggle != null:
                    _toggle.SetIsOnWithoutNotify(_setting.GetBool());
                    break;
                case GameSettingKind.Choice when _choice != null:
                    _choice.SetOptions(_setting.GetOptions(), _setting.GetIndex());
                    break;
                default:
                    Debug.LogWarning($"[Essential.UI] '{name}' binds to '{_key}', a {_setting.Kind} setting, " +
                                     "but has no matching Slider, Toggle or MenuChoice.", this);
                    break;
            }
        }

        void HandleSliderChanged(float value) => _setting.SetFloat(value);
        void HandleToggleChanged(bool value) => _setting.SetBool(value);
        void HandleChoiceChanged(int index) => _setting.SetIndex(index);
    }
}
