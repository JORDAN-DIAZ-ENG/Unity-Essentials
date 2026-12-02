using UnityEngine;

namespace Essential.Transitions
{
    /// <summary>
    /// Tuning for transitions. Optional: when no asset exists at
    /// <see cref="ResourcePath"/>, transitions fade to black with the defaults below
    /// and every bridge is on.
    /// </summary>
    [CreateAssetMenu(fileName = "TransitionSettings", menuName = "Essential/Transition Settings")]
    public sealed class TransitionSettings : ScriptableObject
    {
        /// <summary>
        /// Where the runtime looks for the settings. Relative to any Resources folder,
        /// so the asset belongs at <c>Assets/Resources/Essential/TransitionSettings.asset</c>.
        /// </summary>
        public const string ResourcePath = "Essential/TransitionSettings";

        [Tooltip("The look used when a call doesn't pass its own style. Empty fades to black.")]
        [SerializeField] TransitionStyle _defaultStyle;

        [Tooltip("Real-time seconds the screen stays covered at the least, so a scene that loads instantly doesn't flash.")]
        [Min(0f)]
        [SerializeField] float _minimumHoldSeconds = 0.15f;

        [Tooltip("Start the game on a covered screen and reveal the first scene, hiding the first frame's pop-in.")]
        [SerializeField] bool _isRevealedOnBoot;

        [Header("Bridges")]
        [Tooltip("With Essential.Audio: fade the music out along with the screen on every scene change. Turn off to keep a track playing across scenes.")]
        [SerializeField] bool _fadesMusic = true;

        [Tooltip("With Essential.Menu: close every menu once the screen is covered, which also lifts their pause.")]
        [SerializeField] bool _clearsMenus = true;

        [Tooltip("With Essential.Debug: the debug bar's Scenes menu loads through transitions.")]
        [SerializeField] bool _routesDebugScenes = true;

        public TransitionStyle DefaultStyle => _defaultStyle;
        public float MinimumHoldSeconds => _minimumHoldSeconds;
        public bool IsRevealedOnBoot => _isRevealedOnBoot;
        public bool FadesMusic => _fadesMusic;
        public bool ClearsMenus => _clearsMenus;
        public bool RoutesDebugScenes => _routesDebugScenes;
    }
}
