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

Engines, tread rumble, a charging beam: anything that plays continuously and is
driven every frame. `StartLoop` hands back an `SfxLoop` to steer it:

```csharp
SfxLoop engine = AudioManager.StartLoop(Sfx.ForkliftIdle, transform, fadeIn: 0.2f);

engine.Pitch = Mathf.Lerp(0.8f, 1.6f, rpm);  // multiplies the bank pitch; warp applies on top
engine.Volume = throttle;                    // times Master, Sfx and the entry trim

engine.Stop(fadeOut: 0.3f);
```

- Loops play on sources of their own, never on the one-shot voices, so a burst of
  effects can never steal a loop and many loops can never silence effects. There
  is no cap; a warning is logged once if more than 16 are live, which usually
  means a `StartLoop` without a `Stop`.
- Pass a transform to play in 3D at its position (updated every frame); pass null
  for 2D. If the transform is destroyed, the loop stops itself.
- Loops always follow the warp, like music, and changes to the volume sliders reach
  them straight away. Fades use unscaled time, so they run during a pause.
- After `Stop`, every member of the handle does nothing, so holding on to an old
  handle is harmless.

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

Each entry on the bank carries its own volume trim, pitch range and loop default,
so a sound that is always too loud gets fixed once instead of at every call site.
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

