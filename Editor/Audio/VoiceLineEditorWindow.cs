using UnityEditor;
using UnityEngine;

namespace Essential.Audio.Editor
{
    /// <summary>
    /// The voice line cue editor: pick a line, play it, and stamp each subtitle at
    /// the moment it should appear. Cues are still stored on the bank's voice
    /// entries; this window only edits them. They stay sorted by time, and every
    /// edit goes through the SerializedObject, so it can be undone.
    /// </summary>
    internal sealed class VoiceLineEditorWindow : EditorWindow
    {
        const string MenuPath = "Tools/Essential/Audio/Voice Line Editor";
        const string Title = "Voice Lines";

        const float WaveformHeight = 96f;
        const float MarkerWidth = 2f;
        const float PlayheadWidth = 2f;
        const float TimeFieldWidth = 70f;
        const float StampButtonWidth = 110f;
        const float RemoveButtonWidth = 24f;
        const string SelectedLineKey = "Essential.Audio.VoiceLineEditor.Selected";

        // Rough capacity of the built-in subtitle box at Medium size on a 1080p
        // canvas, used only to warn that a cue may run past three lines.
        const int CharactersPerLine = 60;
        const int MaxLines = 3;

        static readonly Color MarkerColor = new Color(1f, 1f, 1f, 0.85f);
        static readonly Color PlayheadColor = new Color(1f, 0.25f, 0.25f, 1f);
        static readonly Color CurrentCueTint = new Color(1f, 0.62f, 0.25f, 0.18f);

        [SerializeField] AudioBank _bank;

        ClipPreviewPlayer _preview;
        SerializedObject _bankObject;
        GUIStyle _markerLabel;
        Vector2 _scroll;
        bool _wasPlaying;

        [MenuItem(MenuPath, priority = 3)]
        static void OpenFromMenu() => Open(null);

        /// <summary>Opens the window, on <paramref name="bank"/> if given, otherwise on the project's bank.</summary>
        internal static VoiceLineEditorWindow Open(AudioBank bank)
        {
            var window = GetWindow<VoiceLineEditorWindow>();
            window.titleContent = new GUIContent(Title);
            if (bank != null) window._bank = bank;
            window.Show();
            return window;
        }

        void OnEnable()
        {
            _preview = new ClipPreviewPlayer();
            minSize = new Vector2(420f, 260f);
            Undo.undoRedoPerformed += Repaint;
        }

        // Called when the window closes and before every domain reload, so the
        // hidden preview source never outlives the window.
        void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
            _preview?.Dispose();
            _preview = null;
        }

        // Keeps the playhead moving while a line plays, and draws once more when it
        // stops, so the button and playhead settle.
        void Update()
        {
            var isPlaying = _preview != null && _preview.IsPlaying;
            if (isPlaying || _wasPlaying) Repaint();
            _wasPlaying = isPlaying;
        }

        void OnGUI()
        {
            if (_bank == null) _bank = AudioBankLocator.Find();

            EditorGUI.BeginChangeCheck();
            var chosen = (AudioBank)EditorGUILayout.ObjectField("Bank", _bank, typeof(AudioBank), false);
            if (EditorGUI.EndChangeCheck()) _bank = chosen;

            if (_bank == null)
            {
                _preview.SetClip(null);
                EditorGUILayout.HelpBox("No audio bank yet. Run Tools/Essential/Audio/Set Up Audio.", MessageType.Info);
                return;
            }

            if (_bankObject == null || _bankObject.targetObject != _bank) _bankObject = new SerializedObject(_bank);

            _bankObject.Update();
            Draw(_bankObject, _bank);
            _bankObject.ApplyModifiedProperties();
        }

        void Draw(SerializedObject bankObject, AudioBank bank)
        {
            var lines = bankObject.FindProperty("_voice");
            if (lines == null || lines.arraySize == 0)
            {
                EditorGUILayout.HelpBox(
                    $"No voice lines yet. Put each line's clip in its own folder under '{bank._voiceSourceFolder}', " +
                    "then rebuild the bank.",
                    MessageType.Info);
                _preview.SetClip(null);
                return;
            }

            var line = lines.GetArrayElementAtIndex(SelectLine(lines));
            EditorGUILayout.PropertyField(line.FindPropertyRelative("_volume"));

            var clip = FirstClipOf(line);
            _preview.SetClip(clip);
            if (clip == null)
            {
                EditorGUILayout.HelpBox("This line has no clip. Rebuild the bank.", MessageType.Warning);
                return;
            }

            var cues = line.FindPropertyRelative("_cues");
            EditorGUILayout.Space();
            DrawWaveform(cues, clip);
            DrawTransport(cues);

            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawCues(cues, bank);
            EditorGUILayout.EndScrollView();
        }

        int SelectLine(SerializedProperty lines)
        {
            var keys = new string[lines.arraySize];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = lines.GetArrayElementAtIndex(i).FindPropertyRelative("_key").stringValue;
            }

            var selected = Mathf.Clamp(SessionState.GetInt(SelectedLineKey, 0), 0, keys.Length - 1);
            selected = EditorGUILayout.Popup("Line", selected, keys);
            SessionState.SetInt(SelectedLineKey, selected);
            return selected;
        }

        static AudioClip FirstClipOf(SerializedProperty line)
        {
            var clips = line.FindPropertyRelative("_clips");
            return clips.arraySize > 0 ? clips.GetArrayElementAtIndex(0).objectReferenceValue as AudioClip : null;
        }

        // ------------------------------------------------------------------
        // Waveform
        // ------------------------------------------------------------------

        void DrawWaveform(SerializedProperty cues, AudioClip clip)
        {
            var rect = GUILayoutUtility.GetRect(0f, WaveformHeight, GUILayout.ExpandWidth(true));
            var length = Mathf.Max(0.01f, clip.length);

            var waveform = WaveformCache.For(clip);
            if (waveform != null)
            {
                GUI.DrawTexture(rect, waveform, ScaleMode.StretchToFill);
            }
            else
            {
                EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.14f, 1f));
                GUI.Label(rect, "  Waveform unavailable for this clip's import settings.", EditorStyles.miniLabel);
            }

            if (_markerLabel == null)
            {
                _markerLabel = new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = MarkerColor } };
            }

            for (int i = 0; i < cues.arraySize; i++)
            {
                var x = XFor(rect, CueTime(cues, i), length);
                EditorGUI.DrawRect(new Rect(x, rect.y, MarkerWidth, rect.height), MarkerColor);
                GUI.Label(new Rect(x + 3f, rect.y, 30f, 16f), (i + 1).ToString(), _markerLabel);
            }

            var playheadX = XFor(rect, _preview.TimeSeconds, length);
            EditorGUI.DrawRect(new Rect(playheadX - PlayheadWidth * 0.5f, rect.y, PlayheadWidth, rect.height), PlayheadColor);

            HandleScrub(rect, length);
        }

        void HandleScrub(Rect rect, float length)
        {
            var current = Event.current;
            var isPress = current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition);
            var isDrag = current.type == EventType.MouseDrag && current.button == 0 && rect.Contains(current.mousePosition);
            if (!isPress && !isDrag) return;

            _preview.Seek(Mathf.InverseLerp(rect.xMin, rect.xMax, current.mousePosition.x) * length);
            current.Use();
        }

        static float XFor(Rect rect, float seconds, float length)
        {
            return rect.x + Mathf.Clamp01(seconds / length) * rect.width;
        }

        // ------------------------------------------------------------------
        // Transport
        // ------------------------------------------------------------------

        void DrawTransport(SerializedProperty cues)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_preview.IsPlaying ? "Pause" : "Play", GUILayout.Width(70f)))
                {
                    if (_preview.IsPlaying) _preview.Pause();
                    else _preview.Play();
                }

                if (GUILayout.Button("Stop", GUILayout.Width(70f))) _preview.Stop();

                GUILayout.Label($"{_preview.TimeSeconds:0.00} / {_preview.LengthSeconds:0.00} s", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Add Cue At Playhead", GUILayout.Width(150f)))
                {
                    AddCue(cues, _preview.TimeSeconds);
                }
            }

            EditorGUILayout.LabelField(
                "Click or drag on the waveform to move the playhead. Each cue shows until the next one starts.",
                EditorStyles.wordWrappedMiniLabel);
        }

        // A new cue is usually the same person still talking, so it takes the
        // speaker of the cue showing at that moment.
        static void AddCue(SerializedProperty cues, float seconds)
        {
            var showing = CueIndexAt(cues, seconds);
            var speaker = showing >= 0
                ? cues.GetArrayElementAtIndex(showing).FindPropertyRelative("_speaker").stringValue
                : string.Empty;

            var index = showing + 1;
            cues.InsertArrayElementAtIndex(index);

            var cue = cues.GetArrayElementAtIndex(index);
            cue.FindPropertyRelative("_startSeconds").floatValue = RoundToHundredths(seconds);
            cue.FindPropertyRelative("_speaker").stringValue = speaker;
            cue.FindPropertyRelative("_text").stringValue = string.Empty;
        }

        // ------------------------------------------------------------------
        // Cue list
        // ------------------------------------------------------------------

        void DrawCues(SerializedProperty cues, AudioBank bank)
        {
            if (cues.arraySize == 0)
            {
                EditorGUILayout.HelpBox("No subtitles. The line plays without any. Press Play, then Add Cue At Playhead.",
                                        MessageType.None);
                return;
            }

            var speakerNames = SpeakerNames(bank);
            var currentIndex = CueIndexAt(cues, _preview.TimeSeconds);
            var needsSort = false;

            for (int i = 0; i < cues.arraySize; i++)
            {
                var result = DrawCue(cues.GetArrayElementAtIndex(i), i, i == currentIndex, speakerNames);
                if (result == CueEdit.Removed)
                {
                    cues.DeleteArrayElementAtIndex(i);
                    break;
                }

                if (result == CueEdit.TimeChanged) needsSort = true;
            }

            if (needsSort) SortByTime(cues);
        }

        enum CueEdit { None, TimeChanged, Removed }

        CueEdit DrawCue(SerializedProperty cue, int index, bool isCurrent, string[] speakerNames)
        {
            var edit = CueEdit.None;
            var timeProperty = cue.FindPropertyRelative("_startSeconds");
            var textProperty = cue.FindPropertyRelative("_text");

            var box = EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            if (isCurrent) EditorGUI.DrawRect(box, CurrentCueTint);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("#" + (index + 1), EditorStyles.boldLabel, GUILayout.Width(28f));

                EditorGUI.BeginChangeCheck();
                var seconds = EditorGUILayout.DelayedFloatField(timeProperty.floatValue, GUILayout.Width(TimeFieldWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    timeProperty.floatValue = Mathf.Max(0f, seconds);
                    edit = CueEdit.TimeChanged;
                }

                if (GUILayout.Button("Set To Playhead", GUILayout.Width(StampButtonWidth)))
                {
                    timeProperty.floatValue = RoundToHundredths(_preview.TimeSeconds);
                    edit = CueEdit.TimeChanged;
                }

                DrawSpeakerPopup(cue.FindPropertyRelative("_speaker"), speakerNames);

                if (GUILayout.Button("X", GUILayout.Width(RemoveButtonWidth))) edit = CueEdit.Removed;
            }

            EditorGUILayout.PropertyField(textProperty, GUIContent.none);
            if (MayRunPastMaxLines(cue)) EditorGUILayout.LabelField("May wrap past three lines at Medium size.", EditorStyles.miniLabel);

            EditorGUILayout.EndVertical();
            return edit;
        }

        static void DrawSpeakerPopup(SerializedProperty speaker, string[] names)
        {
            var current = speaker.stringValue;
            var index = string.IsNullOrEmpty(current) ? 0 : System.Array.IndexOf(names, current);
            var isUnlisted = !string.IsNullOrEmpty(current) && index < 0;

            var options = new string[names.Length + (isUnlisted ? 1 : 0)];
            names.CopyTo(options, 0);
            if (isUnlisted)
            {
                index = options.Length - 1;
                options[index] = current + " (not in speaker list)";
            }

            var chosen = EditorGUILayout.Popup(index, options);
            if (chosen == index) return;

            speaker.stringValue = chosen == 0 ? string.Empty : names[chosen];
        }

        static string[] SpeakerNames(AudioBank bank)
        {
            var speakers = bank.Speakers;
            var names = new string[(speakers?.Count ?? 0) + 1];
            names[0] = "(no speaker)";
            for (int i = 1; i < names.Length; i++) names[i] = speakers[i - 1].Name;
            return names;
        }

        static bool MayRunPastMaxLines(SerializedProperty cue)
        {
            var characters = cue.FindPropertyRelative("_text").stringValue.Length
                             + cue.FindPropertyRelative("_speaker").stringValue.Length;
            return characters > CharactersPerLine * MaxLines;
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        static float CueTime(SerializedProperty cues, int index)
        {
            return cues.GetArrayElementAtIndex(index).FindPropertyRelative("_startSeconds").floatValue;
        }

        static int CueIndexAt(SerializedProperty cues, float seconds)
        {
            var index = -1;
            for (int i = 0; i < cues.arraySize; i++)
            {
                if (CueTime(cues, i) > seconds) break;
                index = i;
            }

            return index;
        }

        // Cue lists are short, so a stable insertion sort through the property API
        // is plenty, and it keeps the move inside one undo step.
        static void SortByTime(SerializedProperty cues)
        {
            for (int i = 1; i < cues.arraySize; i++)
            {
                var j = i;
                while (j > 0 && CueTime(cues, j - 1) > CueTime(cues, j))
                {
                    cues.MoveArrayElement(j, j - 1);
                    j--;
                }
            }
        }

        static float RoundToHundredths(float seconds) => Mathf.Round(seconds * 100f) / 100f;
    }
}
