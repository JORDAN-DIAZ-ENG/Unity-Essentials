using UnityEngine;
using UnityEngine.UI;

namespace Essential.Transitions
{
    /// <summary>
    /// Changes scene without writing a script for it: a "Play" button that loads the
    /// first level, an exit door that loads the next, a splash screen that moves on by
    /// itself. Hook <see cref="Fire"/> to any UnityEvent, or pick a moment in
    /// <see cref="_fireOn"/>.
    /// </summary>
    [AddComponentMenu("Essential/Transition/Transition Trigger")]
    public sealed class TransitionTrigger : MonoBehaviour
    {
        /// <summary>Which scene the trigger goes to.</summary>
        public enum Destination
        {
            Scene,
            ReloadActive,
            NextInBuild
        }

        /// <summary>What fires the trigger by itself, if anything.</summary>
        public enum FireMoment
        {
            /// <summary>Nothing automatic. Call <see cref="Fire"/> yourself or from a UnityEvent.</summary>
            Manual,
            Start,

            /// <summary>The Button on this object is clicked.</summary>
            ButtonClick,

            /// <summary>Something with the required tag enters this object's trigger collider, 3D or 2D.</summary>
            TriggerEnter
        }

        [SerializeField] Destination _destination = Destination.Scene;

        [Tooltip("The scene to load, when Destination is Scene.")]
        [SerializeField] SceneRef _scene = new SceneRef();

        [Tooltip("The look. Empty uses the default style from TransitionSettings.")]
        [SerializeField] TransitionStyle _style;

        [SerializeField] FireMoment _fireOn = FireMoment.Manual;

        [Tooltip("For Trigger Enter: only objects with this tag fire it. Leave empty for any object.")]
        [SerializeField] string _requiredTag = "Player";

        [Tooltip("For Start: real-time seconds to wait first, such as how long a splash screen shows.")]
        [Min(0f)]
        [SerializeField] float _startDelaySeconds;

        Button _button;

        void Awake()
        {
            if (_fireOn != FireMoment.ButtonClick) return;

            _button = GetComponent<Button>();
            if (_button == null) Debug.LogWarning($"[Essential.Transition] '{name}' fires on Button Click but has no Button.", this);
        }

        void OnEnable()
        {
            if (_button != null) _button.onClick.AddListener(Fire);
        }

        void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(Fire);
        }

        async void Start()
        {
            if (_fireOn != FireMoment.Start) return;

            try
            {
                // Real time, like the transition itself, so a paused game still moves on.
                float fireAt = Time.realtimeSinceStartup + _startDelaySeconds;
                while (Time.realtimeSinceStartup < fireAt) await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            Fire();
        }

#if ESSENTIAL_PHYSICS
        void OnTriggerEnter(Collider other)
        {
            if (_fireOn == FireMoment.TriggerEnter && HasRequiredTag(other.gameObject)) Fire();
        }
#endif

#if ESSENTIAL_PHYSICS_2D
        void OnTriggerEnter2D(Collider2D other)
        {
            if (_fireOn == FireMoment.TriggerEnter && HasRequiredTag(other.gameObject)) Fire();
        }
#endif

        /// <summary>Goes to the destination. Safe to wire straight to a UnityEvent.</summary>
        public void Fire()
        {
            switch (_destination)
            {
                case Destination.ReloadActive: Transition.Reload(_style); break;
                case Destination.NextInBuild: Transition.Next(_style); break;
                default: Transition.To(_scene, _style); break;
            }
        }

        bool HasRequiredTag(GameObject other) => string.IsNullOrEmpty(_requiredTag) || other.CompareTag(_requiredTag);
    }
}
