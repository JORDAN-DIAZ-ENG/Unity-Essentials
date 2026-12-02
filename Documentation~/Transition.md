# Transition

Scene changes behind a cover, and fades for everything else. It works with no
setup. The first call builds what it needs, nothing goes in the scene, and with
no settings asset every transition is a fade to black.

## Changing scene

```csharp
using Essential.Transitions;

Transition.To("Level2");          // cover, load, uncover
Transition.Reload();              // restart the level
Transition.Next();                // next scene in the build list; wraps to the first after the last
```

The screen covers, the scene loads in the background, and the screen uncovers
once the new scene has run its first frame. A scene that loads instantly still
stays covered for a short minimum hold, so it never flashes.

A scene can be a name, a path or a build index. In the inspector, use a
`SceneRef` field. It shows a scene picker, survives the scene being renamed or
moved, and has an **Add to Build** button when the scene isn't in the build list
yet:

```csharp
[SerializeField] SceneRef _nextLevel;

void Win() => Transition.To(_nextLevel);
```

In the editor, a scene that isn't in the build list still loads, with a warning,
so you don't have to add every scene while you're iterating. A build only
finds scenes in its list.

## Waiting for it

Every call returns an `Awaitable` and takes an optional callback, so use whichever
reads better:

```csharp
await Transition.To(_nextLevel);
Transition.To(_nextLevel, onDone: StartIntro);
Transition.To(_nextLevel);        // or neither
```

## Fades without a scene change

```csharp
await Fade.Out();
player.position = checkpoint;     // nobody can see this
await Fade.In();
```

`Fade.Out` leaves the screen covered until `Fade.In`. A new fade replaces a running
one and turns round from wherever it got to, so calling `Fade.In()` straight
after an unawaited `Fade.Out()` never leaves the screen black. With no colour
given, `Fade.In` uncovers in the colour already on screen. `Fade.Amount` and
`Fade.IsCovered` say how covered the screen is.

## Looks

Change any part of the look for one call:

```csharp
Transition.To(_nextLevel, durationSeconds: 1f, color: Color.white);
Transition.To(_nextLevel, shape: TransitionShape.Circle);
Fade.Out(mask: _starMask);        // any greyscale texture
```

| Shape | Covers |
|---|---|
| `Fade` | The whole screen evenly. The default. |
| `Circle` | A circle closing in on the centre. |
| `Horizontal`, `Vertical`, `Diagonal` | A sweep from the left, the top, or the top-left corner. |
| `Dissolve` | Soft, random blotches. |
| `Texture` | Follows a greyscale mask: dark pixels cover first, white ones last. Any shape can be drawn this way. |

For a look you reuse, make a `TransitionStyle` asset (**Create > Essential >
Transition Style**) and pass it in, or set it on a `TransitionTrigger`:

```csharp
Transition.To(_bossArena, _bossStyle);
```

A style has a **Cover** look and, optionally, a separate **Reveal** look. With no
custom reveal, the cover plays backwards, so a closing circle opens back up. Each
look has a shape, colour, duration, ease, soft-edge width and an **Inverted**
switch that runs the shape the other way round.

**Tools > Essential > Transition > Set Up Transition** creates the settings asset
and a starter set of styles in `Assets/Essential/Transition`: Fade, Fade White,
Iris, Wipe (in from the left, out to the right), Diagonal and Dissolve. **Write
Style Presets** writes just the styles. Neither overwrites a style that's already there.

## What happens during a transition

- **Real time.** Transitions and fades run on unscaled time, so they work while
  the game is paused or in hitstop.
- **Input is blocked.** While any of the screen is covered, the cover swallows UI
  clicks and switches off UI navigation. Game input that reads devices directly
  isn't blocked; check `Transition.IsRunning` or `Fade.Amount` if that matters.
- **One at a time.** While a scene change runs, any other transition or fade call
  is ignored. Awaiting the ignored call (or its callback) still waits for the
  running transition to finish, so mashing Restart is harmless.
- **Time is reset.** Once the screen is covered, `GameTime.Reset()` clears every
  pause and puts the time scale back to 1. A level never starts paused or in slow
  motion because of how the previous one ended.
- **Events.** `Transition.Covered` fires when the screen is fully covered, before
  the old scene unloads. It's the moment to save or to move things while nobody
  can see. `Transition.Revealed` fires when the screen is clear again. Both also
  fire for plain fades. `Transition.Progress` reports the load from 0 to 1.

## The no-code version

Add **Essential > Transition > Transition Trigger** to an object. Pick a
**Destination** (a scene, reload the active scene, or the next scene in the
build), an optional **Style**, and what fires it:

| Fire On | When |
|---|---|
| Manual | Call `Fire()` from any UnityEvent. |
| Start | When the scene starts, after an optional delay. Use it for splash screens. |
| Button Click | When the Button on the same object is clicked. |
| Trigger Enter | When an object with the **Required Tag** enters this object's trigger collider (3D or 2D). Leave the tag empty to accept anything. |

## Settings

The optional `TransitionSettings` asset lives at
`Assets/Resources/Essential/TransitionSettings.asset`:

| Setting | Default | |
|---|---|---|
| Default Style | none (fade to black) | The look when a call doesn't pass one. |
| Minimum Hold Seconds | 0.15 | The shortest time the screen stays covered during a scene change. |
| Is Revealed On Boot | off | Start the game covered and reveal the first scene, which hides the first frame's pop-in. |
| Fades Music | on | See bridges. |
| Clears Menus | on | See bridges. |
| Routes Debug Scenes | on | See bridges. |

To swap settings at runtime, assign `Transition.Settings`.

## Bridges

When the other modules are installed, transitions work with them automatically.
Each bridge can be switched off in the settings asset, or from code for the rest
of the session:

| Bridge | What it does | Switch |
|---|---|---|
| Audio | Fades the music out along with the screen on every scene change. | `Transition.FadesMusic` |
| Menu | Closes every menu once the screen is covered, which also lifts their pause. | `Transition.ClearsMenus` |
| Debug | The debug bar's Scenes menu loads through transitions. Also adds a Transition menu for trying fades and reading the state. | `Transition.RoutesDebugScenes` |

Turn **Fades Music** off when one track should keep playing across scenes, such as
title music running into level select.
