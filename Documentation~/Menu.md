# Menu

Run **Tools > Essential > Menu > Build Demo Scene** and press Play. This writes
two themes, three screen templates and `Assets/Scenes/MenuDemo.unity` into the
project, and imports TextMeshPro's essentials if they are missing. Everything is
ordinary assets afterwards: copy a template, rearrange it, restyle it.

## Screens and the stack

A screen is a uGUI prefab (or a scene object) with a `MenuScreen` on its root.
Open and close screens through the stack:

```csharp
using Essential.Menus;

MenuStack.Push(_pausePrefab);   // instantiated once under a menu canvas, then reused
MenuStack.Pop();
MenuStack.Back();               // what the cancel button does
MenuStack.Confirm(_confirmPrefab, "Quit to title?", QuitToTitle);
```

The stack does the boilerplate every menu needs:

- **Back:** the cancel button (Escape, or the pad's east button) closes the top
  screen. A screen can instead ignore it (a title screen) or raise an event (to
  ask "Quit?").
- **Focus:** a pad or keyboard press always finds something selected. Each screen
  remembers where the cursor was when you come back to it, and screens underneath
  ignore input. Mouse and pad share one highlight, because hovering selects.
- **Pausing:** a screen marked *Pauses Game* stops time while it is open. This
  goes through [`GameTime`](Core.md#game-time), so a hitstop ending behind the pause menu
  cannot unpause the game.
- **Plumbing:** an EventSystem is created if the scene has none.

`MenuOpener` opens a screen with no code: on the pause button (Escape or Start,
which also closes it again), or when the scene starts. `MenuActions` gives buttons
inspector-wireable methods: `Close`, `CloseAll`, `Open(screen)`,
`UseTheme(theme)` and `Quit` (with an optional confirm dialog).

## Items

Add `MenuItem` next to any Button, Toggle, Slider or `MenuChoice`. It does not
replace the widget, so `onClick` and the rest are wired as usual. It gives the
widget:

- theme colors and fonts;
- a spring to a selected pose (scale and offset) and a dip when pressed;
- a staggered slide-in when its screen opens;
- move, confirm and error sounds.

Point its **Visual** at a child holding the background and label, so the motion
does not fight layout groups.

- `MenuChoice` is the console-style option row (`‹ 1920 x 1080 ›`) that uGUI is
  missing. Left and right cycle options; up and down move between rows.
- `MenuCursor` is a highlight shape that springs from item to item: the sliding
  bar in Persona and Smash.
- `MenuStyle` gives a non-interactive graphic a role (backdrop, panel, accent,
  title, body), so the theme decides its color and font.
- `MenuSkew` slants a graphic into a parallelogram, by the theme's angle.
- `MenuSlantedLayout` is a vertical layout group whose rows lean with the theme's
  skew, so they follow a slanted panel's edge instead of standing straight
  inside it. With a skew of 0 it is an ordinary vertical layout.

Parts drawn in the accent color inside an item, such as a slider fill or a toggle
tick, go in the item's **Accent Parts** list. They switch to the selected-text
color while the row is selected, so they stay visible on the accent-colored bar.

## Themes

A `MenuTheme` asset holds everything about the look and feel:

- colors and fonts;
- skew angle and surface sprite;
- the screen transition (fade, slide or scale), its timing, stagger and easing;
- the selection spring, and whether the cursor shows;
- sound keys.

Set `MenuStack.Theme` (or use `MenuActions.UseTheme`) and every open menu
restyles immediately. Without one set, the asset at
`Resources/Essential/MenuTheme` is used.

The two starters are deliberately far apart:

- **Simple:** square, calm, blue, a quick fade.
- **Stylish:** slanted black-and-red panels, bold italic capitals, items
  staggering in from the left with an overshoot, and a springing cursor bar.

Sound keys are played through `MenuSounds.Player`. With Essential.Audio installed
that is wired automatically, and the keys are the bank's sound names. Any other
audio system can assign its own player.

## Settings screens with no code

`MenuBinding` connects a Slider, Toggle or `MenuChoice` to a
[game setting](Core.md#settings-that-save-themselves) by key, so a settings screen needs
no code: the row shows the live value and writes back, and saves, as the player
changes it. The settings template binds every key in `SettingKeys`.

A bound row whose key nobody registered hides itself. The settings template
therefore works in a game without Audio or Juice.

