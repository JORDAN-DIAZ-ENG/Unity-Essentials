# Core

Everything here is in the root `Essential` namespace, so one `using Essential;`
brings it in. Every other module depends on Core; Core depends on nothing.

## Game time

`GameTime` is the one owner of `Time.timeScale`. Three layers combine, so a pause
menu, the debug menu and a hitstop can never undo each other:

```csharp
using Essential;

GameTime.Scale = 0.5f;      // the game's own speed, e.g. a slow-motion power-up
GameTime.Pause(this);       // any open pause holds time at 0...
GameTime.Resume(this);      // ...and each pauser only releases its own
```

Hitstop and slow motion from Juice multiply on top and hand `Scale` back intact
when they end. Menus pause under their own key, and so does the debug menu, so
closing the pause menu cannot unpause a debug pause. Write these rather than
`Time.timeScale`, which is rewritten whenever any layer changes.

`GameTime.Reset()` withdraws every pause and puts `Scale` back to 1, leaving hit
effects to finish on their own. [Transition](Transition.md) calls it on every scene
change, so a level never starts paused or in slow motion.

The easing curves include `InOutQuad` and `InOutCubic`, which start and end
gently. Transitions use them by default.

## Settings that save themselves

`GameSettings` registers a setting by key and saves it to PlayerPrefs. The saved
value applies the moment it is registered, before any menu opens:

```csharp
GameSettings.Float("game.difficulty", () => _difficulty, v => _difficulty = v, 0f, 2f);
GameSettings.Bool("game.subtitles", () => _subtitles, v => _subtitles = v);
GameSettings.Choice("game.language", () => _languages, () => _languageIndex, i => SetLanguage(i));
```

The package registers these for you (see `SettingKeys`):

- display: fullscreen, resolution, quality, vsync;
- with Essential.Audio: master, effects and music volume;
- with Essential.Juice: screen shake intensity and hitstop on/off.

`GameSettings.Find(key)` returns a `GameSetting` to read, write (which saves) and
query for its range or options, for building any settings UI. Essential.Menu's
`MenuBinding` does this with no code.

## Maths

Only what Unity does not already have. Everything is a static method or a struct,
with no allocation, so a call costs the same as calling `Mathf`.

```csharp
// Smoothing that looks the same at 30 fps and 240 fps, unlike Lerp(a, b, 0.1f).
_position = Vector3.Lerp(_position, target, Smooth.Factor(10f, Time.deltaTime));

// A damped spring: lag, overshoot and settle. Tuned in Hz and a damping ratio
// (below 1 overshoots, 1 arrives without overshooting).
_follow.Step(target, Time.deltaTime, frequencyHz: 2f, dampingRatio: 0.4f);
_wobble.Kick(Vector3.up * 0.3f, 4f, 0.3f);   // first swing peaks at 0.3

// Easing, by name or picked in the inspector with EaseType.
float eased = Ease.OutBack(t);
float picked = Ease.Evaluate(_easeType, t);
```

- **`Vector3Spring`** and **`Vector4Spring`** step in fixed substeps, so they behave
  the same at any frame rate. `StepUntilSettled` snaps onto the target once at rest
  and returns false, so callers can stop work. `ClampDistance` keeps a spring from
  lagging too far behind. They are mutable structs: keep them in a plain field,
  not a `readonly` one or a property, or each step changes a copy.
- **`Ease`** covers `OutQuad`, `OutCubic`, `OutBack` and `OutExpo`.

