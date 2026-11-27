# Audio

## Setup

Run **Tools > Essential > Audio > Set Up Audio** once. It creates the bank at
`Assets/Resources/Essential/AudioBank.asset`, creates the source folders if they
are missing, and does the first build.

Then organise sounds like this:

```
Assets/AudioBank/
├── SFX/
│   ├── Heal/                  <- one folder per sound
│   │   └── heal.wav
│   └── ShieldCrack/           <- several clips = a random variant each play
│       ├── crack_01.wav
│       ├── crack_02.wav
│       └── crack_03.wav
└── BGM/
    └── BossTheme/
        └── boss.mp3
```

A folder becomes one named sound holding every clip inside it. Playing that sound
picks one clip at random, so variation costs nothing but dragging files into a
folder. A clip sitting loose in `SFX/` also becomes a sound, named after the file,
for one-offs that do not deserve a folder.

Adding or removing clips rebuilds the bank automatically. To force it, press the
**Rebuild From Folders** button on the bank, or **Ctrl+Shift+R**.

## Playing things

Folder names become compile-time constants in `Assets/Essential/Generated`, so
call sites autocomplete:

```csharp
using Essential.Audio;

AudioManager.PlaySfx(Sfx.Heal);
AudioManager.PlaySfx(Sfx.ShieldCrack, volume: 0.6f);

// Positioned in the world, so it pans and falls off with distance.
AudioManager.PlaySfxAt(Sfx.FootstepsGrass, transform.position);

```

## Looping sounds

Engines, tread rumble, hydraulics, a reverse beeper: anything that plays
continuously and is steered every frame. Create an `SfxLoop` once, keep it in a
field, and play and stop it as often as you like:

```csharp
readonly SfxLoop _engine = new SfxLoop(Sfx.ForkliftIdle);                  // 2D
readonly SfxLoop _beeper = new SfxLoop(Sfx.ReverseBeep, transform);        // follows a transform
readonly SfxLoop _hum = new SfxLoop(Sfx.MachineHum, new Vector3(4, 0, 2)); // fixed point

void OnEnable() => _engine.Play(fadeIn: 0.2f);
void OnDisable() { _engine.Stop(); _beeper.Stop(); }

void Update()
{
    _engine.Pitch = Mathf.Lerp(0.8f, 1.6f, rpm);  // multiplies the bank pitch; warp applies on top
    _engine.Volume = throttle;                    // times Master, Sfx and the entry trim
    _beeper.SetPlaying(isReversing, fadeSeconds: 0.05f);
}
```

`AudioManager.StartLoop(sound, followTarget or position, volume, fadeIn)` is the
shorthand: it creates the loop, plays it and hands it back.

- `Play` does nothing if the loop is already playing, and `SetPlaying` is safe to
  call every frame. `Volume` and `Pitch` can be set at any time and are kept
  between plays.
- A missing or empty sound warns once and leaves the loop silent. A loop is never
  null, so there's nothing to null-check.
- Positioning is chosen per loop: none for 2D (the default), `FollowTarget` to
  track a transform in 3D, or `Position` for a fixed world point. Setting one
  clears the other, and either can change while the loop plays. If the follow
  target is destroyed the loop stops; assign a new target (or null) to play it
  again.
- A loop holds a pooled source only while it plays. Loop sources are separate from
  the one-shot voices, so a burst of effects can never steal a loop and many loops
  can never silence effects. There is no cap; a warning is logged once if more
  than 16 are live, which usually means a loop that is never stopped.
- Loops always follow the warp, like music, and changes to the volume sliders reach
  them straight away. Fades use unscaled time, so they run during a pause. Loops
  keep playing while the game is paused; stop them yourself if they shouldn't.
- Doppler is off by default on every source the package creates, because a camera
  orbiting a moving object would otherwise bend the pitch. To turn it on for one
  sound, raise **Doppler Level** on its bank entry (it applies to that sound's
  one-shots and loops). To turn it on for one loop from code, set
  `loop.DopplerLevel = 1f`, or set it back to `null` to use the bank's value.

`PlaySfxLooping` is obsolete: its loop shares the one-shot voices and ignores the
warp and live volume changes.

Music loops by default and crossfades if you ask it to:

```csharp
AudioManager.PlayBgm(Bgm.BossTheme, fadeIn: 1f, fadeOut: 1f);
AudioManager.StopBgm(fadeOut: 2f);

// Stingers report when they finish, so tracks can chain.
AudioManager.PlayBgm(Bgm.MicrogameWon, loop: false).Finished += () =>
    AudioManager.PlayBgm(Bgm.NextMicrogame);
```

Volume sliders write to the manager, never to the asset:

```csharp
AudioManager.MasterVolume = slider.value;
AudioManager.SfxVolume = 0.8f;
AudioManager.BgmVolume = 0.5f;
```

The three volumes are registered as game settings, so they save and restore
themselves (see [Settings that save themselves](Core.md#settings-that-save-themselves)).

Nothing needs to be placed in a scene. The runtime builds itself the first time a
sound plays and survives scene loads.

## From the inspector

For sounds picked by designers rather than by code, use `SfxRef` or `BgmRef`. They
draw as a searchable dropdown of everything in the bank:

```csharp
public class Pickup : MonoBehaviour
{
    [SerializeField] SfxRef _collectSound;

    void OnTriggerEnter(Collider other) => AudioManager.PlaySfx(_collectSound);
}
```

There is also an `AudioTrigger` component for the no-code case: add it, pick a
sound, and either set it to fire on a lifecycle event or wire `Play()` to a
button's `onClick`.

## Per-sound tuning

Each entry on the bank carries its own volume trim, pitch range, loop default and
Doppler level (off by default), so a sound that is always too loud gets fixed
once instead of at every call site.
**Rebuilding preserves this tuning** — it is matched by name, not by position.

## Warping the soundscape

`SetWarp` bends everything that is playing: a pitch multiplier and a low-pass
muffle. Call it every frame to animate the warp, and `ClearWarp` to put sound back
to normal:

```csharp
AudioManager.SetWarp(pitchScale: 1f, lowPassCutoffHz: 800f, warpNewSounds: true);  // pause menu
AudioManager.ClearWarp();
```

Passing `warpNewSounds: false` lets sounds started during the warp cut through
cleanly. That includes sounds started earlier in the same frame, so the order of
"play the hit" and "start the warp" doesn't matter. Music and loops always warp. Juice
drives this automatically during hitstop and slow motion; see [Audio warp](Juice.md#audio-warp-with-essentialaudio).

