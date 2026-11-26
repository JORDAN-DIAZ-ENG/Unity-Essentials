namespace Essential.Debugging
{
    /// <summary>
    /// Returned by every registration so the item can be taken back out. Items
    /// registered with an owner also disappear by themselves when it is destroyed,
    /// so most code never needs to keep the handle.
    /// </summary>
    public readonly struct DebugHandle
    {
        readonly DebugItem _item;

        internal DebugHandle(DebugItem item) => _item = item;

        /// <summary>Removes the item from the menu. Safe to call more than once, or on a default handle.</summary>
        public void Remove()
        {
            if (_item == null) return;

            _item.Remove();
            DebugMenu.MarkStructureDirty();
        }
    }
}
