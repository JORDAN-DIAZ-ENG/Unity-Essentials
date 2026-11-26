# Juice

Juice works with no setup. The first call builds what it needs, nothing goes in
the scene, and every value starts from a sensible default.

## Shake

Shake is trauma-based. Each hit adds trauma (0 to 1), trauma drains over time,
and the visible shake is trauma squared times smooth noise. Hits in quick
succession build into a bigger shake instead of restarting a small one.

```csharp
using Essential.Juice;

Juice.Shake(ShakeStrength.Light);
Juice.Shake(ShakeStrength.Heavy);

// Weaker the farther it is from the camera, so a distant explosion only rumbles.
Juice.ShakeAt(ShakeStrength.Heavy, explosion.position);

// Raw trauma, for shake scaled by something like damage dealt.
Juice.AddTrauma(damage / 100f);

// One push that springs back, rather than a rattle. Use it for recoil or hit direction.
Juice.Kick(-aimDirection, 0.15f);

Juice.StopShake();   // e.g. before a cutscene
```

Orthographic cameras shake in the view plane and roll, scaled by
`orthographicSize` so the shake looks the same at any zoom. Perspective cameras
also pitch and yaw. The shake runs on real time, so it keeps going through a
hitstop.

The offset is applied only while the camera renders and is removed straight
afterwards. Follow scripts, Cinemachine and raycasts from the camera never see
it, and nothing fights over the camera's transform. The shaken camera is
`Camera.main` by default; set `Juice.Camera` to use a different one.

## Hitstop

```csharp
Juice.Hitstop(HitstopStrength.Light);
Juice.Hitstop(0.12f);                  // seconds of real time
```

Overlapping hitstops extend to whichever ends last instead of adding up, so ten
hits in one frame freeze once.

Hitstop and slow motion are a layer of [`GameTime`](Core.md#game-time). Pause and slow
the game through `GameTime`, not by writing `Time.timeScale` yourself. Hitstop
and slow motion multiply on top and give the game's own scale back intact when
they end. That avoids the classic bug where a hitstop finishing under a pause
menu unpauses the game. `Juice.TimeScale` still works; it is the same value as
`GameTime.Scale`.

## Slow motion

```csharp
Juice.SlowMotion(0.2f, holdSeconds: 0.6f);        // drop, hold, ease back
Juice.SlowMotion(0.1f, 1f, recoverSeconds: 1.5f); // let a final kill linger
Juice.EndSlowMotion(0.3f);                        // cut it short
```

Slow motion drops time at once, holds it for real-time seconds, then eases back
to full speed. A new call replaces the one running. It layers with hitstop, so
**hitstop, then slow-mo** is the classic final-blow combo. For smooth physics
while time is slowed, turn on interpolation on the Rigidbodies that matter.

## Hit flash

```csharp
Juice.Flash(enemy.gameObject);                    // settings color and length
Juice.Flash(enemy.gameObject, Color.red, 0.15f);
```

Flash turns every mesh and sprite renderer on the object and its children into a
solid silhouette, then puts the original materials back. Particles, trails and
lines are left alone. Because it swaps materials instead of setting a shader
property, it works with any shader. Flashing an object that is already lit
changes the color and extends the flash.

## Punch, squash and stretch

```csharp
Juice.PunchScale(coin, 0.3f);                     // pop 30% bigger and wobble back
Juice.Squash(player.visual, 0.3f);                // landing
Juice.Stretch(player.visual, 0.3f);               // jump
Juice.PunchPosition(enemy.visual, hitDirection, 0.3f);
Juice.PunchRotation(button, new Vector3(0, 0, 15));
```

Punches are damped springs, so they overshoot and settle instead of easing in a
straight line, and several punches on one transform layer together. The offset
is added after every `LateUpdate` and removed before the next frame's physics and
scripts. Game code always reads and writes the real pose, so an enemy can be
knocked while its own AI moves it.

Point punches at a **visual child**, not at an object with a Rigidbody, and
not at a transform an Animator also drives.

## Dust puffs

`PuffEmitter` throws soft puffs of dust, smoke or splash on demand. Unlike the
rest of Juice it is a component: add one to any object in the scene and keep a
reference to it.

```csharp
[SerializeField] private PuffEmitter _puffs;

void Land(float fallSpeed)
{
    // Strength 0 to 1 (up to 2 for something huge) scales the count, size and speed.
    _puffs.Puff(transform.position, fallSpeed / 12f);
}
```

- A puff spreads out along the ground from the point you give it, rises a
  little, slows, grows and fades.
- It builds its own particle system and a soft round material at runtime, so it
  works with no art set up. Assign **Material** to restyle it, and **Color** to
  tint it.
- One emitter serves any number of puffs anywhere in the world; a puff of
  strength 0 or less does nothing.
- **Particles At Full Strength**, **Size**, **Speed** and **Lifetime** tune a
  strength-1 puff.

Typical uses: landings scaled by fall speed, footsteps while sprinting, a skid
when turning sharply, and the spot where a projectile hits the floor.

## Audio warp (with Essential.Audio)

Sound reacts to time automatically, with no calls needed:

- **Hitstop** muffles the soundscape and drops its pitch slightly, then clears
  over a short tail. The impact sound fired with the hit stays crisp and punches
  through the muffle, whichever order you call `PlaySfx` and `Hitstop` in.
- **Slow motion** pitches down and muffles in proportion to how slow time is,
  then opens back up as it eases out. Sounds fired during slow motion slow down
  with everything else.

Turn it off or tune pitch, cutoff and recovery under **Audio Warp** on
`JuiceSettings`. It only affects sound played through Essential.Audio. The link
lives in a small `Essential.Juice.Audio` bridge assembly, so Juice and Audio
still don't reference each other.

## Screen effects (URP)

With URP installed, every shake also pulses chromatic aberration and vignette
(and lens distortion, if you turn it on in the settings), scaled by trauma. Hits
smear the screen in proportion to how hard they shake it, with no extra calls.
The effects run on Juice's own high-priority Volume, so your volumes are never
edited. The camera needs **Post Processing** ticked. This part is a separate
assembly that only compiles when URP is present.

## Accessibility

```csharp
Juice.ShakeIntensity = 0.5f;   // 0 turns shake, kicks and screen effects off
Juice.HitstopEnabled = false;
```

As with the audio volumes, these live at runtime and never touch the settings
asset. Both are registered as game settings, so a player's choice is saved and
applied again at the next launch, before the first hit lands.

## From the inspector

The `JuiceTrigger` component fires any mix of shake, kick, hitstop, slow motion,
flash and a scale pop, squash or stretch. Either set it to fire on a lifecycle
event, or wire `Play()` to a UnityEvent. An explosion prefab with
**Play On: Start** shakes, flashes and pops with no code at all. Give it a
**Visual** to flash and punch a child instead of the object itself.

## Tuning

Run **Tools > Essential > Juice > Set Up Juice** to create
`Assets/Resources/Essential/JuiceSettings.asset`. It holds everything that is
not passed in a call: the trauma and hitstop length for each preset, decay
speed, maximum offsets and angles, the `ShakeAt` falloff distances, the kick and
punch springs, the flash color and length, the slow-motion recovery time and the
screen-effect strengths. Without the asset, the same values are used as built-in
defaults.

