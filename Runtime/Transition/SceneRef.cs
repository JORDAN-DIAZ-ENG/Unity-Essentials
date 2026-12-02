using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Essential.Transitions
{
    /// <summary>
    /// A scene to load. As a serialized field it shows a scene picker and survives the
    /// scene being renamed or moved. In code, a scene name, a path or a build index
    /// converts to one directly:
    /// <code>
    /// [SerializeField] SceneRef _nextLevel;
    /// Transition.To(_nextLevel);
    /// Transition.To("Level2");
    /// Transition.To(0);
    /// </code>
    /// </summary>
    [Serializable]
    public sealed class SceneRef : ISerializationCallbackReceiver
    {
        // The asset's GUID is what survives renames. The path is a copy, refreshed from
        // the GUID whenever the editor saves the object holding this field, because a
        // player build has no asset database to look the GUID up in.
        [SerializeField] string _guid = "";
        [SerializeField] string _path = "";

        // Set only for references built in code; never serialized. The index is stored
        // plus one so that zero, the value every fresh field starts with, means none.
        [NonSerialized] string _nameOrPath;
        [NonSerialized] int _buildIndexPlusOne;

        public SceneRef() { }

        SceneRef(string nameOrPath) => _nameOrPath = nameOrPath ?? "";
        SceneRef(int buildIndex) => _buildIndexPlusOne = Mathf.Max(0, buildIndex + 1);

        int CodeBuildIndex => _buildIndexPlusOne - 1;

        public static implicit operator SceneRef(string nameOrPath) => new SceneRef(nameOrPath);
        public static implicit operator SceneRef(int buildIndex) => new SceneRef(buildIndex);

        /// <summary>True when nothing has been picked.</summary>
        public bool IsEmpty => CodeBuildIndex < 0 && string.IsNullOrEmpty(Path) && string.IsNullOrEmpty(_nameOrPath);

        /// <summary>The build index, or -1 when the scene is named instead or isn't in the build list.</summary>
        public int BuildIndex
        {
            get
            {
                if (CodeBuildIndex >= 0) return CodeBuildIndex;

                var path = Path;
                if (!string.IsNullOrEmpty(path)) return SceneUtility.GetBuildIndexByScenePath(path);
                if (!string.IsNullOrEmpty(_nameOrPath)) return SceneUtility.GetBuildIndexByScenePath(_nameOrPath);
                return -1;
            }
        }

        /// <summary>The scene's asset path, such as <c>Assets/Scenes/Level2.unity</c>, when one is known.</summary>
        public string Path
        {
            get
            {
#if UNITY_EDITOR
                // In the editor the GUID is the truth, so a scene moved since this field
                // was last saved still resolves.
                if (!string.IsNullOrEmpty(_guid))
                {
                    var current = UnityEditor.AssetDatabase.GUIDToAssetPath(_guid);
                    if (!string.IsNullOrEmpty(current)) return current;
                }
#endif
                if (!string.IsNullOrEmpty(_path)) return _path;
                if (_nameOrPath != null && _nameOrPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) return _nameOrPath;
                return "";
            }
        }

        /// <summary>The scene's name, without folder or extension.</summary>
        public string Name
        {
            get
            {
                var path = Path;
                if (!string.IsNullOrEmpty(path)) return System.IO.Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrEmpty(_nameOrPath)) return System.IO.Path.GetFileNameWithoutExtension(_nameOrPath);
                if (CodeBuildIndex >= 0) return System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(CodeBuildIndex));
                return "";
            }
        }

        /// <summary>What the loader passes to <see cref="SceneManager.LoadSceneAsync(string)"/> when there is no build index.</summary>
        internal string NameOrPath => !string.IsNullOrEmpty(Path) ? Path : _nameOrPath ?? "";

        public override string ToString() => IsEmpty ? "(no scene)" : Name;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(_guid)) return;

            var current = UnityEditor.AssetDatabase.GUIDToAssetPath(_guid);
            if (!string.IsNullOrEmpty(current)) _path = current;
#endif
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize() { }
    }
}
