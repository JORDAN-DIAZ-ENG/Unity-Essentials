using System.Runtime.CompilerServices;

// The editor builds templates with the same internal builders the runtime uses, and
// the bridges hook package plumbing that is not public API.
[assembly: InternalsVisibleTo("Essential.UI.Editor")]
[assembly: InternalsVisibleTo("Essential.UI.Juice")]
[assembly: InternalsVisibleTo("Essential.Debug.UI")]
[assembly: InternalsVisibleTo("Essential.UI.Tests")]
