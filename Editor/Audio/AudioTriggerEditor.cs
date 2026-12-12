using UnityEditor;

namespace Essential.Audio.Editor
{
    /// <summary>Shows only the fields that apply to the trigger's kind: a sound effect or a voice line.</summary>
    [CustomEditor(typeof(AudioTrigger))]
    [CanEditMultipleObjects]
    public sealed class AudioTriggerEditor : UnityEditor.Editor
    {
        SerializedProperty _kind;
        SerializedProperty _sound;
        SerializedProperty _voice;
        SerializedProperty _playOn;
        SerializedProperty _volume;
        SerializedProperty _positional;
        SerializedProperty _playOnce;

        void OnEnable()
        {
            _kind = serializedObject.FindProperty("_kind");
            _sound = serializedObject.FindProperty("_sound");
            _voice = serializedObject.FindProperty("_voice");
            _playOn = serializedObject.FindProperty("_playOn");
            _volume = serializedObject.FindProperty("_volume");
            _positional = serializedObject.FindProperty("_positional");
            _playOnce = serializedObject.FindProperty("_playOnce");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_kind);
            var isVoice = !_kind.hasMultipleDifferentValues
                          && _kind.enumValueIndex == (int)AudioTrigger.SoundKind.VoiceLine;

            EditorGUILayout.PropertyField(isVoice ? _voice : _sound);
            EditorGUILayout.PropertyField(_playOn);
            EditorGUILayout.PropertyField(_volume);
            EditorGUILayout.PropertyField(_positional, new UnityEngine.GUIContent(isVoice ? "Play From Here" : "Positional"));
            if (isVoice) EditorGUILayout.PropertyField(_playOnce);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
