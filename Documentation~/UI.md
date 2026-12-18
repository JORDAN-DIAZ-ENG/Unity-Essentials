# UI

Menus and popups that share one theme. `using Essential.UI;`

Run **Tools > Essential > UI > Build Demo Scene** and press Play. This writes
two themes, three screen templates and `Assets/Scenes/MenuDemo.unity` into the
project, and imports TextMeshPro's essentials if they are missing. Everything is
ordinary assets afterwards: copy a template, rearrange it, restyle it.

Popups need none of that. They build themselves on first use.

## Popups

One call each, nothing to place in the scene, no prefab needed:

```csharp
using Essential.UI;

Popup.Confirm("Quit to title?", QuitToTitle);            // modal yes/no
Popup.Confirm("Overwrite save?", Save, onNo: Cancel, yes: "Overwrite", no: "Keep");
Popup.Toast("Game saved");                               // corner notice
Popup.Banner("WAVE 3", "Survive 60 seconds");            // big centre announcement
Popup.Float("-25", enemy.position, FloatStyle.Damage);   // rises from a world point
Popup.Float("+1 UP", transform.position, Color.cyan);    // any color
```

- **Confirm** opens a dialog on the menu stack, so it gets the stack's focus,
  back and pad handling. Back counts as no. The dialog closes before your
  callback runs, so a callback can open a menu or another dialog. A question asked
  while another is open stacks on top of it. It pauses the game by default
  (the theme's **Confirm Pauses Game**).
- **Toast** shows a short notice in a corner, stacked, sliding in and fading out
  on its own. A message already showing or waiting is counted instead of repeated:
  ten pickups in a frame make one "Coin ×10". At most **Max Toasts** show at once;
  the rest wait their turn.
- **Banner** slams a title (and optional subtitle) across the middle of the
  screen, holds, and leaves. Banners queue, one at a time. With Essential.Juice
  installed the camera gives a light shake as each lands.
- **Float** pops text out of a world point and lifts it away: damage numbers,
  score, "CRIT!". `FloatStyle` picks the theme's color (Default, Damage, Heal,
  Critical, Pickup); Critical is also bigger. Up to 64 are on screen; past that
  the oldest is reused, so a shotgun blast allocates nothing, and numbers that
  land on the same spot at the same time stack into a column. Text is projected
  through `Popup.Camera`, which defaults to `Camera.main`.
- **Tooltip:** add a `Tooltip` component to any button, slider or image and type
  the text in. It shows after a short rest of the pointer, or when a pad or
  keyboard selects the element, below it or above it if there is no room.
- `Popup.Clear()` removes every toast, banner, floating text and tooltip, and
  closes open dialogs without answering them.

Time: toasts, banners, tooltips and dialogs run on real time, so they work under
pause and hitstop. Floating text runs on game time, so hitstop and pause freeze it
with the action.

Scene changes: loading a scene clears floating text and tooltips, and closes
open dialogs without answering (their callbacks may point at objects that no
longer exist). Toasts and queued banners carry over.

### Popups with no code

`PopupTrigger` shows any popup from the inspector. Pick the kind, type the
message, and either set **Show On** (Start, OnEnable, OnDisable) or hook `Show()`
to a UnityEvent. `Show(string)` takes the message from the event instead. A
Confirm trigger has Yes and No UnityEvents.

### Your own popup look

Every popup follows the active theme's colors, fonts and skew with no work. To go
further, run **Tools > Essential > UI > Create Popup Templates**, which writes the
built-in toast, banner, floating text and tooltip as prefabs into
`Assets/Essential/UI/Popups`. Edit one and set it on your theme (**Toast Prefab**,
**Banner Prefab**, **Float Text Prefab**, **Tooltip Prefab**, and **Confirm Prefab**
for the dialog). A prefab needs its view component on the root
(`ToastView`, `BannerView`, `FloatTextView`, `TooltipView` or `MenuConfirm`) with
its text fields assigned; the package moves, scales and fades the root.

## Screens and the stack

A screen is a uGUI prefab (or a scene object) with a `MenuScreen` on its root.
Open and close screens through the stack:

```csharp
MenuStack.Push(_pausePrefab);   // instantiated once under the UI canvas, then reused
MenuStack.Pop();
MenuStack.Close(_settings);     // close one screen wherever it is in the stack
MenuStack.Back();               // what the cancel button does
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
`UseTheme(theme)` and `Quit` (which asks first unless **Confirm Quit** is off).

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
- `UIStyle` gives a non-interactive graphic a role (backdrop, panel, accent,
  title, body), so the theme decides its color and font. **Size Override** sets
  a text's size instead of the theme's.
- `UISkew` slants a graphic into a parallelogram, by the theme's angle.
- `UISlantedLayout` is a vertical layout group whose rows lean with the theme's
  skew, so they follow a slanted panel's edge instead of standing straight
  inside it. With a skew of 0 it is an ordinary vertical layout.

Parts drawn in the accent color inside an item, such as a slider fill or a toggle
tick, go in the item's **Accent Parts** list. They switch to the selected-text
color while the row is selected, so they stay visible on the accent-colored bar.

## Themes

A `UITheme` asset holds everything about the look and feel of menus and popups:

- colors and fonts;
- skew angle and surface sprite;
- the screen transition (fade, slide or scale), its timing, stagger and easing;
- the selection spring, and whether the cursor shows;
- popup prefabs, timings, the toast corner and the floating text colors;
- sound keys, including toast and banner sounds.

Set `UITheme.Current` (or use `MenuActions.UseTheme`) and every open menu and
popup restyles immediately. Without one set, the asset at
`Resources/Essential/UITheme` is used.

The two starters are deliberately far apart:

- **Simple:** square, calm, blue, a quick fade.
- **Stylish:** slanted black-and-red panels, bold italic capitals, items
  staggering in from the left with an overshoot, and a springing cursor bar.

Sound keys are played through `UISounds.Player`. With Essential.Audio installed
that is wired automatically, and the keys are the bank's sound names. Any other
audio system can assign its own player.

## Subtitles

One line of text at the bottom of the screen, above the safe area. It sits under
menus, so the pause menu covers it.

With Essential.Audio installed, voice lines show their cues here on their own.
See [Voice lines and subtitles](Audio.md#voice-lines-and-subtitles). To show text
without a recorded line, such as in a cutscene, call it yourself:

```csharp
Subtitles.Show("Get to the ship!", speaker: "Captain");
Subtitles.Show("Hurry!", seconds: 2f);   // hides itself after 2 real-time seconds
Subtitles.Hide();
```

A new line while one is up swaps the text in place. Showing and hiding fade, on
real time, so lines still fade out while the game is paused. Whether subtitles
show (`Subtitles.Enabled`) and how big they are (`Subtitles.Size`: Small, Medium
or Large) are player settings, saved under `SettingKeys.Subtitles` and
`SettingKeys.SubtitleSize`. Turning subtitles back on mid-line shows the current
line again.

**The look is not part of the theme.** It lives on a `SubtitleStyle` asset, so
dialogue can look different from the menus. Run **Tools > Essential > UI > Create
Subtitle Style** to create it at `Resources/Essential/SubtitleStyle` and select
it. Until it exists, built-in defaults are used. It holds:

- the font, font style, text colour and alignment;
- the default colour for a speaker name the audio bank gives no colour;
- the font size for each of Small, Medium and Large;
- the box: background colour, an optional background sprite (one with borders is
  drawn sliced), its width as a share of the screen, padding and the gap from the
  bottom of the screen;
- an optional custom box: a prefab with a `SubtitleView` on its root and its
  label set. A custom box keeps its own look; only the font size is applied.

Edits made during play show on the line on screen straight away. Set
`SubtitleStyle.Current` to swap styles from code.

## Drawing through your camera

The UI draws as a Screen Space - Overlay canvas by default, which is drawn
after post-processing, so a CRT filter or vignette never touches it. To have
the effect apply, add **UI Host Canvas** (`UIHostCanvas`) to one of your own
Screen Space - Camera canvases. Menus, popups, subtitles, toasts, tooltips and
floating text then draw the way that canvas does: its render mode, camera,
plane distance and sorting layer are copied every frame, so a camera picked in
`Awake` or `Start`, or swapped mid-play, is followed.

Nothing moves under your canvas, so it can unload with its scene. The UI keeps
its own scaler (1920 x 1080, half width and half height) and sorting orders
(480 to 520) on top of the host's sorting layer.

Several hosts can be active at once. The most recently enabled one wins, and
disabling it hands back to the one before, so a cutscene canvas on another
camera can take over and give the UI back when it turns off. With no host
active, or while the top one is an overlay, has no camera or is World Space,
the UI draws as an overlay again. Scene transitions keep their own overlay
canvas.

## Settings screens with no code

`MenuBinding` connects a Slider, Toggle or `MenuChoice` to a
[game setting](Core.md#settings-that-save-themselves) by key, so a settings screen needs
no code: the row shows the live value and writes back, and saves, as the player
changes it. The settings template binds every key in `SettingKeys`.

The settings template is a hub with two pages: **Audio** (the four volumes,
subtitles on or off, and subtitle size) and **Display** (fullscreen, screen shake
and hitstop). **Create Screen Templates** never overwrites an existing prefab, so
a project that already has `SettingsScreen.prefab` keeps its old single page.
Delete it and run the menu item again to get the hub.

A bound row whose key nobody registered hides itself. The settings template
therefore works in a game without Audio or Juice.

## Debug menu

With Essential.Debug installed, the debug bar gains a **UI** menu: buttons that
fire each kind of popup, **Clear**, and live values for the menu stack, toasts,
floating text and the active theme.

## Upgrading from Essential.Menu

Essential.Menu became Essential.UI in 0.6.0. Prefabs, scenes and theme assets keep
working, because the scripts kept their file IDs. Code needs these renames:

| Before | After |
|---|---|
| `using Essential.Menus;` | `using Essential.UI;` |
| `MenuTheme` | `UITheme` |
| `MenuStack.Theme` | `UITheme.Current` |
| `MenuStack.ThemeChanged` | `UITheme.Changed` |
| `MenuStack.Confirm(prefab, message, onYes, onNo)` | `Popup.Confirm(message, onYes, onNo)`, or `Popup.Confirm(prefab, message, onYes, onNo)` for your own dialog |
| `MenuStyle`, `MenuStyleRole` | `UIStyle`, `UIStyleRole` |
| `MenuSkew`, `MenuSlantedLayout` | `UISkew`, `UISlantedLayout` |
| `MenuSounds`, `MenuSound` | `UISounds`, `UISound` |
| Assembly references `Essential.Menu` | `Essential.UI` |
| **Tools > Essential > Menu** | **Tools > Essential > UI** |

Move `Resources/Essential/MenuTheme.asset` to `Resources/Essential/UITheme.asset`
when convenient. Until then the old path is still read.

Inside `namespace Essential` code, `UI` now means `Essential.UI`, so write
`UnityEngine.UI.Image` in full there rather than `UI.Image`.
