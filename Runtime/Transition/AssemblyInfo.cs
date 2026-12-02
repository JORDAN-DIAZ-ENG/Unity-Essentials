using System.Runtime.CompilerServices;

// The bridges listen to scene-change hooks that plain fades do not raise. Game code
// has Covered and Revealed; these finer hooks are package plumbing.
[assembly: InternalsVisibleTo("Essential.Transition.Audio")]
[assembly: InternalsVisibleTo("Essential.Transition.Menu")]
[assembly: InternalsVisibleTo("Essential.Debug.Transition")]
