using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// One entry in the debug menu. The registration path decides where it shows:
    /// the first segment picks the top-bar menu, the last is the item's label, and
    /// anything in between groups it under a header. "Player/Cheats/Heal" is a
    /// Heal item under a Cheats header in the Player menu.
    /// </summary>
    internal abstract class DebugItem
    {
        // A path with no slash still needs a menu to live in.
        const string DefaultMenu = "Game";

        Object _owner;
        bool _hasOwner;
        bool _isRemoved;

        public string Menu { get; private set; }
        public string Group { get; private set; }
        public string Label { get; private set; }
        public int Order { get; private set; }

        /// <summary>
        /// True once removed by its handle, or once the object that registered it
        /// has been destroyed, so per-object items clean up after themselves.
        /// </summary>
        public bool IsDead => _isRemoved || (_hasOwner && _owner == null);

        /// <summary>Compact items, like buttons, share a row with their neighbours.</summary>
        public virtual bool IsCompact => false;

        public void Initialize(string path, Object owner, int order)
        {
            var segments = (path ?? string.Empty).Trim('/').Split('/');
            Menu = segments.Length > 1 ? segments[0].Trim() : DefaultMenu;
            Label = segments[segments.Length - 1].Trim();
            Group = segments.Length > 2 ? string.Join("/", segments, 1, segments.Length - 2).Trim() : string.Empty;
            Order = order;

            _owner = owner;
            _hasOwner = owner != null;
        }

        public void Remove() => _isRemoved = true;

        public abstract void Draw(DebugSkin skin);
    }
}
