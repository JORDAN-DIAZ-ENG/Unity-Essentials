using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Essential.Transitions
{
    /// <summary>
    /// The scene-side half of transitions: a screen-space canvas above everything
    /// else that draws the cover and, while it is up, swallows UI clicks and
    /// navigation. It builds itself on first use and survives scene loads.
    ///
    /// Game code talks to <see cref="Transition"/> and <see cref="Fade"/>, and should
    /// not need to touch this type.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class TransitionOverlay : MonoBehaviour
    {
        const string GameObjectName = "[Essential.Transition]";
        const string ShaderResourcePath = "Essential/TransitionWipe";

        // Above any canvas a game is likely to use, but below the 32767 ceiling so a
        // game that truly needs to draw over a transition still can.
        const int CanvasSortingOrder = 32000;

        static readonly int CoverColorId = Shader.PropertyToID("_CoverColor");
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int ShapeId = Shader.PropertyToID("_Shape");
        static readonly int SoftnessId = Shader.PropertyToID("_Softness");
        static readonly int InvertId = Shader.PropertyToID("_Invert");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");

        static TransitionOverlay _instance;
        static bool _quitting;

        Canvas _canvas;
        RawImage _cover;
        Material _material;
        TransitionLook _look = TransitionLook.Default;

        // The event system whose navigation is switched off while the cover is up,
        // and what to put back, so a game that turned navigation off keeps it off.
        EventSystem _heldEventSystem;
        bool _heldSendsNavigation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Domain reload can be switched off in Enter Play Mode settings, in which
            // case statics survive between sessions and would point at a destroyed object.
            _instance = null;
            _quitting = false;
        }

        /// <summary>The overlay if it already exists, without building one.</summary>
        internal static TransitionOverlay Existing => _instance;

        /// <summary>
        /// Returns the live overlay, creating it on first use. Returns null outside play
        /// mode and while the application is shutting down.
        /// </summary>
        internal static TransitionOverlay Get()
        {
            if (_instance != null) return _instance;
            if (_quitting || !Application.isPlaying) return null;

            var host = new GameObject(GameObjectName);
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<TransitionOverlay>();
            return _instance;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            Build();

            // Update only runs while input is blocked.
            enabled = false;
        }

        void OnDisable() => ReleaseEventSystem();

        void OnApplicationQuit() => _quitting = true;

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            // A scene load can bring in a new event system while the cover is up.
            var current = EventSystem.current;
            if (current == _heldEventSystem) return;

            ReleaseEventSystem();
            if (current == null) return;

            _heldEventSystem = current;
            _heldSendsNavigation = current.sendNavigationEvents;
            current.sendNavigationEvents = false;
        }

        /// <summary>Sets the look the cover draws with from now on.</summary>
        internal void SetLook(TransitionLook look)
        {
            _look = look;
            if (_material == null) return;

            _material.SetFloat(ShapeId, (float)look.Shape);
            _material.SetFloat(SoftnessId, look.Softness);
            _material.SetFloat(InvertId, look.IsInverted ? 1f : 0f);
            _material.SetTexture(MaskTexId, look.Mask != null ? look.Mask : Texture2D.whiteTexture);
            _material.SetColor(CoverColorId, look.Color);
        }

        /// <summary>Draws the cover at <paramref name="coverage"/>: 0 is clear, 1 hides the screen.</summary>
        internal void SetCoverage(float coverage)
        {
            _canvas.enabled = coverage > 0f;

            if (_material != null)
            {
                _material.SetFloat(ProgressId, coverage);
                _material.SetFloat(AspectId, Screen.height > 0 ? (float)Screen.width / Screen.height : 1f);
                return;
            }

            // Without the shader, which only happens if it was stripped from a build,
            // every shape falls back to a plain fade.
            var color = _look.Color;
            color.a *= coverage;
            _cover.color = color;
        }

        /// <summary>Swallows UI clicks and navigation while <paramref name="isBlocking"/>.</summary>
        internal void SetBlocking(bool isBlocking)
        {
            _cover.raycastTarget = isBlocking;
            enabled = isBlocking;
        }

        void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = CanvasSortingOrder;
            _canvas.enabled = false;
            gameObject.AddComponent<GraphicRaycaster>();

            var coverObject = new GameObject("Cover", typeof(RectTransform));
            coverObject.transform.SetParent(transform, false);

            var rect = (RectTransform)coverObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _cover = coverObject.AddComponent<RawImage>();
            _cover.raycastTarget = false;

            var shader = Resources.Load<Shader>(ShaderResourcePath);
            if (shader == null)
            {
                Debug.LogWarning($"[Essential.Transition] The wipe shader is missing from Resources/{ShaderResourcePath}; every transition will be a plain fade.");
                return;
            }

            _material = new Material(shader) { name = "Transition Wipe (Instance)", hideFlags = HideFlags.DontSave };
            _cover.material = _material;
            SetLook(_look);
        }

        void ReleaseEventSystem()
        {
            if (_heldEventSystem != null) _heldEventSystem.sendNavigationEvents = _heldSendsNavigation;
            _heldEventSystem = null;
        }
    }
}
