using System.Runtime.CompilerServices;

// The bridge assemblies register their menus as built-ins, so they sort after the
// game's own. That ordering is package plumbing, not public API.
[assembly: InternalsVisibleTo("Essential.Debug.Juice")]
[assembly: InternalsVisibleTo("Essential.Debug.Audio")]
[assembly: InternalsVisibleTo("Essential.Debug.Transition")]
[assembly: InternalsVisibleTo("Essential.Debug.UI")]
