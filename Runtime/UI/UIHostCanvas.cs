using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Makes Essentials' UI (menus, popups, subtitles, toasts, tooltips) draw the
    /// way this canvas does. Its render mode, camera, plane distance and sorting
    /// layer are copied onto the Essentials canvas, so a Screen Space - Camera canvas
    /// that gets post-processing (a CRT filter, a vignette) brings the Essentials UI
    /// along with it.
    ///
    /// Several can be active: the most recently enabled one wins, and disabling it
    /// hands back to the one before. With none active, Essentials draws as an overlay.
    /// Nothing is moved under this canvas, so it can be unloaded with its scene.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    [AddComponentMenu("Essential/UI/UI Host Canvas")]
    public sealed class UIHostCanvas : MonoBehaviour
    {
        Canvas _canvas;

        void OnEnable()
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            UIRuntime.AddHost(_canvas);
        }

        void OnDisable() => UIRuntime.RemoveHost(_canvas);
    }
}
