using System.Runtime.CompilerServices;

// Juice writes the effect layer of GameTime (hitstop, slow motion). Game code has no
// reason to, so that layer is not public API.
[assembly: InternalsVisibleTo("Essential.Juice")]
[assembly: InternalsVisibleTo("Essential.Core.Tests")]
