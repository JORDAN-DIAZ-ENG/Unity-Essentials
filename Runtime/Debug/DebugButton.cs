using System;
using UnityEngine;

namespace Essential.Debugging
{
    internal sealed class DebugButton : DebugItem
    {
        readonly Action _onPress;

        public DebugButton(Action onPress) => _onPress = onPress;

        public override bool IsCompact => true;

        public override void Draw(DebugSkin skin)
        {
            // Deferred to Update: a press that adds or removes items mid-OnGUI would
            // change the layout between IMGUI's layout and input passes and throw.
            if (GUILayout.Button(Label, skin.Button)) DebugMenu.Defer(_onPress);
        }
    }
}
