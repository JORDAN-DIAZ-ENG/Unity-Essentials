using UnityEngine;

namespace Essential.Transitions
{
    /// <summary>
    /// A reusable transition look: how the screen covers and how it uncovers. Pass
    /// one to <see cref="Transition.To(SceneRef, TransitionStyle, System.Action)"/>,
    /// set it on a <see cref="TransitionTrigger"/>, or make it the default in
    /// <see cref="TransitionSettings"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "TransitionStyle", menuName = "Essential/Transition Style")]
    public sealed class TransitionStyle : ScriptableObject
    {
        [Tooltip("How the screen covers.")]
        [SerializeField] TransitionLook _cover = TransitionLook.Default;

        [Tooltip("Give the reveal its own look. Off plays the cover backwards, so a closing circle opens back up.")]
        [SerializeField] bool _hasCustomReveal;

        [Tooltip("How the screen uncovers, when Has Custom Reveal is on.")]
        [SerializeField] TransitionLook _reveal = TransitionLook.Default;

        public TransitionLook Cover => _cover;
        public TransitionLook Reveal => _hasCustomReveal ? _reveal : _cover;

        /// <summary>Sets both looks from code, for styles built at runtime.</summary>
        public void Set(TransitionLook cover, TransitionLook? reveal = null)
        {
            _cover = cover;
            _hasCustomReveal = reveal.HasValue;
            _reveal = reveal ?? cover;
        }
    }
}
