using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ESSENTIAL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Essential.Menus
{
    /// <summary>
    /// The scene-side half of the menu system: the overlay canvas that prefab
    /// screens are instantiated under, an EventSystem if the scene lacks one, the
    /// back button, and the focus guard.
    ///
    /// It builds itself on the first push and survives scene loads. Game code talks
    /// to <see cref="MenuStack"/> and should not need to touch this type.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class MenuRuntime : MonoBehaviour
    {
        const string GameObjectName = "[Essential.Menu]";

        // Above typical game HUD canvases, below the debug menu's IMGUI.
        const int CanvasSortingOrder = 500;
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        const float MatchWidthOrHeight = 0.5f;

        static MenuRuntime _instance;
        static bool _quitting;

        RectTransform _screenRoot;

        internal RectTransform ScreenRoot => _screenRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _quitting = false;
        }

        /// <summary>
        /// Returns the live runtime, creating it on first use. Returns null while the
        /// application is shutting down, so a menu opened from OnDestroy cannot resurrect it.
        /// </summary>
        internal static MenuRuntime Get()
        {
            if (_instance != null) return _instance;
            if (_quitting || !Application.isPlaying) return null;

            var host = new GameObject(GameObjectName);
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<MenuRuntime>();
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
        }

        void OnApplicationQuit() => _quitting = true;

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void BuildCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            gameObject.AddComponent<GraphicRaycaster>();
            _screenRoot = (RectTransform)transform;
        }

        void Update()
        {
            MenuInput.Tick();
            EnsureEventSystem();

            if (!MenuStack.IsOpen) return;

            // The press that just opened a menu (Escape opening a pause screen) must
            // not also close it.
            bool stackChangedThisFrame = MenuStack.LastChangedFrame == Time.frameCount;
            if (!stackChangedThisFrame && MenuInput.WasBackPressed()) MenuStack.Back();
            GuardFocus();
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
