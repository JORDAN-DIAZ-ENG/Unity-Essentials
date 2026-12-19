# Debug

Press **`** (backquote), or click both sticks in on a gamepad, to open a debug bar
across the top of the screen. Nothing needs to be placed in a scene; the bar
builds itself when play starts.

## Adding your own tools

Every call takes a path. The first segment picks the menu on the bar, the last is
the label, and anything in between becomes a group header:

```csharp
using Essential.Debugging;

void OnEnable()
{
    DebugMenu.Button("Player/Cheats/Heal", () => _health.Refill(), owner: this);
    DebugMenu.Toggle("Player/Cheats/God mode", () => _isInvincible, v => _isInvincible = v, this);
    DebugMenu.Slider("Player/Tuning/Speed", () => _speed, v => _speed = v, 0f, 20f, this);
    DebugMenu.Watch("Player/Tuning/Velocity", () => _body.linearVelocity, this);
    DebugMenu.Panel("Enemies/List", DrawEnemyList, this);   // free-form GUILayout window
}
```

Items with an `owner` disappear when that object is destroyed, so per-object
tools need no cleanup code. Every call also returns a `DebugHandle` with
`Remove()` for anything without an owner. Your menus sit to the left of the
built-in ones.

Button presses and value changes run at the start of the next frame, outside
IMGUI's drawing passes. A button can therefore add or remove debug items without
upsetting the layout. If a getter throws, its item shows an error and logs once,
instead of spamming the console every frame.

While the bar is open, the game's mouse is switched off, so clicking and
dragging in the menu doesn't also look around or fire. This covers Input System
mice, both direct reads like `Mouse.current` and input actions. The keyboard and
gamepads keep working. Turn it off with **Block Game Mouse While Open** in the
settings asset. The legacy Input Manager can't be blocked, so there, skip mouse
input while `DebugMenu.IsOpen` is true.

Pinned panels stay clickable with the bar closed, and the mouse isn't blocked
then. To ignore game clicks that land on one, check `DebugMenu.IsPointerOverMenu`.

## Pinning

Values you want to watch while playing shouldn't need a dropdown open. Every
group header in a dropdown has a **Pin** button. Pinning turns that group into a
small panel that stays on screen even with the bar closed. Its values update
live, and its sliders and buttons still work.

- Pinned panels stack down the right edge.
- Drag a panel by its title to place it, and use **×** to unpin it.
- Which groups are pinned, and where you put them, is remembered between
  sessions.
- Ungrouped items pin under their menu's name.

Pin from code too, for example to show a tool as soon as its scene loads:

```csharp
DebugMenu.Pin("Stats/Frame");
DebugMenu.Pin("Player/Tuning");
DebugMenu.Unpin("Stats/Frame");
```

A pin whose group is not registered yet waits for it. Pins for per-scene tools
therefore come back when their scene does.

## Built-in menus

- **Stats**: FPS and average/best/worst frame time, memory and GC count, and
  display info. Pin **Stats / Frame** for an always-on FPS readout. The settings
  asset can pin it on first run.
- **Time**: pause, step exactly one frame, a time-scale slider and presets. These
  go through [`GameTime`](Core.md#game-time), and the debug pause is its own pause, so it
  never fights a pause menu or a hitstop.
- **Scenes**: reload the active scene, or load any scene in the build.
- **Juice**: fire every shake, hitstop, slow-mo and combo; adjust the
  accessibility settings; watch trauma and time state.
- **Audio**: live volume sliders, a muffle test, and a searchable sound browser
  that plays anything in the bank.

The Juice and Audio menus come from small bridge assemblies, so Debug never
depends on either module.

## Builds

The bar exists in the editor and in development builds only. In a release build
every `DebugMenu` call does nothing and the bar is never created, so registrations
can stay in shipping code. Add `ESSENTIAL_DEBUG_MENU` to **Player Settings >
Scripting Define Symbols** to force it into a release build.

Unity 7 compiles development builds like release ones, so there the menu code is in
every build and checks `Debug.isDebugBuild` when the game starts.

## Settings

**Tools > Essential > Debug > Set Up Debug Menu** creates
`Assets/Resources/Essential/DebugMenuSettings.asset`. It holds the toggle key, the
gamepad combo, open-on-start, UI scale (automatic by default, so it reads the same
at 1080p and 4K), the accent color, and whether to free a locked cursor while the
menu is open.

The namespace is `Essential.Debugging` rather than `Essential.Debug`. A namespace
named `Debug` would shadow `UnityEngine.Debug`, breaking `Debug.Log` in any code
under `Essential.*`.

