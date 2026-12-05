using System.Collections.Generic;

namespace Essential.UI
{
    /// <summary>
    /// The rules for which toasts are on screen, separate from how they look.
    ///
    /// At most <see cref="MaxShown"/> toasts show at once; the rest wait in order.
    /// A message that is already showing or waiting is not added again: its count
    /// goes up ("Saved ×3") and, if it is showing, its time on screen restarts. So
    /// ten pickups in one frame make one toast, not a wall of them.
    /// </summary>
    internal sealed class ToastFeed
    {
        internal sealed class Entry
        {
            public string Message;
            public int Count = 1;
            public float AgeSeconds;

            public string DisplayText => Count > 1 ? $"{Message} ×{Count}" : Message;
        }

        readonly List<Entry> _shown = new List<Entry>();
        readonly List<Entry> _waiting = new List<Entry>();

        public ToastFeed(int maxShown, float lifeSeconds)
        {
            MaxShown = maxShown;
            LifeSeconds = lifeSeconds;
        }

        public int MaxShown { get; set; }
        public float LifeSeconds { get; set; }

        /// <summary>Showing toasts, oldest first.</summary>
        public IReadOnlyList<Entry> Shown => _shown;

        public int WaitingCount => _waiting.Count;

        /// <summary>
        /// Adds a toast, or counts it into a matching one. Returns the entry, and
        /// whether it is a toast that was already showing.
        /// </summary>
        public Entry Add(string message, out bool mergedIntoShown)
        {
            var shown = Find(_shown, message);
            if (shown != null)
            {
                shown.Count++;
                shown.AgeSeconds = 0f;
                mergedIntoShown = true;
                return shown;
            }

            mergedIntoShown = false;

            var waiting = Find(_waiting, message);
            if (waiting != null)
            {
                waiting.Count++;
                return waiting;
            }

            var entry = new Entry { Message = message };
            _waiting.Add(entry);
            return entry;
        }

        /// <summary>
        /// Ages the showing toasts, moves the ones past their life into
        /// <paramref name="expired"/>, and promotes waiting ones into the free places,
        /// adding those to <paramref name="promoted"/>.
        /// </summary>
        public void Tick(float deltaSeconds, List<Entry> expired, List<Entry> promoted)
        {
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                var entry = _shown[i];
                entry.AgeSeconds += deltaSeconds;
                if (entry.AgeSeconds < LifeSeconds) continue;

                _shown.RemoveAt(i);
                expired.Add(entry);
            }

            while (_waiting.Count > 0 && _shown.Count < MaxShown)
            {
                var entry = _waiting[0];
                _waiting.RemoveAt(0);
                entry.AgeSeconds = 0f;
                _shown.Add(entry);
                promoted.Add(entry);
            }
        }

        public void Clear()
        {
            _shown.Clear();
            _waiting.Clear();
        }

        static Entry Find(List<Entry> entries, string message)
        {
            foreach (var entry in entries)
            {
                if (entry.Message == message) return entry;
            }

            return null;
        }
    }
}
