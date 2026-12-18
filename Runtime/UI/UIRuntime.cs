using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Essential.UI
{
    /// <summary>
    /// The scene-side half of the UI: the overlay canvas that menu screens are
    /// instantiated under, the popup layers, an EventSystem if the scene lacks one,
    /// the back button, and the focus guard. It ticks every popup from one Update,
    /// and mirrors the top <see cref="UIHostCanvas"/> so the UI can draw through a camera.
    ///
    /// It builds itself on first use and survives scene loads. Game code talks to
    /// <see cref="MenuStack"/> and <see cref="Popup"/> and should not need this type.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class UIRuntime : MonoBehaviour
    {
        const string GameObjectName = "[Essential.UI]";

        // Above typical game HUD canvases, below Transition's cover and the debug
        // menu's IMGUI. Subtitles and floating text sit under menus so a pause screen hides them;
        // toasts and banners sit over them so a "Saved" from a settings screen shows.
        const int MenuSortingOrder = 500;
        const int FloatSortingOrder = 490;
        const int SubtitleSortingOrder = 480;
        const int NoticeSortingOrder = 510;
        const int TooltipSortingOrder = 520;

        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        const float MatchWidthOrHeight = 0.5f;

        static readonly List<Canvas> Hosts = new List<Canvas>();

        static UIRuntime _instance;
        static bool _quitting;

        Canvas _canvas;
        RectTransform _screenRoot;

        internal RectTransform ScreenRoot => _screenRoot;
        internal ToastStack Toasts { get; private set; }
        internal BannerQueue Banners { get; private set; }
        internal FloatTextLayer Floats { get; private set; }
        internal TooltipLayer Tooltips { get; private set; }
        internal SubtitleLayer Subtitles { get; private set; }

        /// <summary>The live runtime, or null if nothing has needed it yet. Never creates it.</summary>
        internal static UIRuntime Existing => _instance;

        /// <summary>The camera drawing the UI, or null while it draws as an overlay.</summary>
        internal Camera CanvasCamera => _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _quitting = false;
            Hosts.Clear();
        }

        internal static void AddHost(Canvas host)
        {
            if (host.renderMode == RenderMode.WorldSpace)
                Debug.LogWarning($"[Essential.UI] {host.name} is a World Space canvas. Only screen space canvases can be mirrored, so the UI stays an overlay while it is the top host.", host);

            Hosts.Remove(host);
            Hosts.Add(host);
        }

        internal static void RemoveHost(Canvas host) => Hosts.Remove(host);

        /// <summary>
        /// Returns the live runtime, creating it on first use. Returns null while the
        /// application is shutting down, so a menu opened from OnDestroy cannot resurrect it.
        /// </summary>
        internal static UIRuntime Get()
        {
            if (_instance != null) return _instance;
            if (_quitting || !Application.isPlaying) return null;

            var host = new GameObject(GameObjectName);
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<UIRuntime>();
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
            BuildCanvas();
            BuildPopupLayers();
        }

        void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        void OnApplicationQuit() => _quitting = true;

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void BuildCanvas()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = MenuSortingOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            gameObject.AddComponent<GraphicRaycaster>();
            _screenRoot = (RectTransform)transform;
        }

        void BuildPopupLayers()
        {
            Subtitles = new SubtitleLayer(CreateLayer("Subtitles", SubtitleSortingOrder));
            Floats = new FloatTextLayer(CreateLayer("Floating Text", FloatSortingOrder));
            var notices = CreateLayer("Notices", NoticeSortingOrder);
            Toasts = new ToastStack(notices);
            Banners = new BannerQueue(notices);
            Tooltips = new TooltipLayer(CreateLayer("Tooltips", TooltipSortingOrder));
        }

        // A nested canvas with its own sorting order, inheriting the root's scaling.
        // Popups never take clicks, so the layers have no raycaster.
        RectTransform CreateLayer(string layerName, int sortingOrder)
        {
            var layer = UIFactory.CreateRect(layerName, transform);
            UIFactory.Stretch(layer);

            var canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            return layer;
        }

        void Update()
        {
            MenuInput.Tick();
            EnsureEventSystem();
            MirrorHost();
            TickPopups();

            if (!MenuStack.IsOpen) return;

            // The press that just opened a menu (Escape opening a pause screen) must
            // not also close it.
            bool stackChangedThisFrame = MenuStack.LastChangedFrame == Time.frameCount;
            if (!stackChangedThisFrame && MenuInput.WasBackPressed()) MenuStack.Back();
            GuardFocus();
        }

        void TickPopups()
        {
            float unscaledDeltaSeconds = Time.unscaledDeltaTime;
            Toasts.Tick(unscaledDeltaSeconds);
            Banners.Tick(unscaledDeltaSeconds);
            Tooltips.Tick(unscaledDeltaSeconds);
            Subtitles.Tick(unscaledDeltaSeconds);

            // Game time: hitstop and pause freeze floating text along with the action.
            Floats.Tick(Time.deltaTime, Popup.Camera, CanvasCamera);
        }

        // Copied every frame rather than once: hosts usually pick their camera in
        // their own Awake or Start, and a scene can swap it mid-play.
        void MirrorHost()
        {
            var host = TopHost();
            bool drawsThroughCamera = host != null && host.renderMode == RenderMode.ScreenSpaceCamera && host.worldCamera != null;

            if (!drawsThroughCamera)
            {
                if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay) _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                return;
            }

            if (_canvas.renderMode != RenderMode.ScreenSpaceCamera) _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            if (_canvas.worldCamera != host.worldCamera) _canvas.worldCamera = host.worldCamera;
            if (_canvas.planeDistance != host.planeDistance) _canvas.planeDistance = host.planeDistance;
            if (_canvas.sortingLayerID != host.sortingLayerID) _canvas.sortingLayerID = host.sortingLayerID;
        }

        static Canvas TopHost()
        {
            for (int i = Hosts.Count - 1; i >= 0; i--)
            {
                if (Hosts[i] != null) return Hosts[i];
                Hosts.RemoveAt(i);
            }

            return null;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Popup.HandleSceneReplaced();
        }

        // A pad or keyboard press must always find something selected. The usual
        // ways selection gets lost are a mouse click on empty space, the selected
        // object being disabled, and focus landing on a covered screen.
        void GuardFocus()
        {
            var top = MenuStack.Top;
            var eventSystem = EventSystem.current;
            if (top == null || eventSystem == null || !top.IsInteractive) return;

            var selected = eventSystem.currentSelectedGameObject;
            bool isOnTop = selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(top.transform);

            if (isOnTop)
            {
                top.RememberSelection(selected);
                return;
            }

            if (MenuInput.IsNavigating) MenuStack.FocusTop();
        }

        // Menus are often the first UI a jam game shows, and an EventSystem is the
        // single most commonly forgotten object. One is created only if none exists.
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;

            var host = new GameObject("EventSystem");
            DontDestroyOnLoad(host);
            host.AddComponent<EventSystem>();
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var module = host.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            host.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
