# Changelog

All notable changes to this package are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.8.2] - 2026-12-19

### Fixed

- The package compiles in Unity 7, which removed the TextMeshPro resource
  importer. Its fonts and shaders ship inside uGUI there, so nothing needs
  importing.
- The debug menu appears in Unity 7 development builds. Unity 7 dropped the
  `DEVELOPMENT_BUILD` symbol and compiles development builds like release ones,
  so the menu checks the build type at runtime there. `DebugMenu.IsAvailable` is
  now a property instead of a constant.
- Juice no longer subscribes to the built-in pipeline's camera events in Unity 7,
  where they are deprecated.

## [0.8.1] - 2026-12-18

### Fixed

- Rebuilding the AudioBank, and the setup menus for Audio, Juice, Debug,
  Transition and UI, save only the assets they write. They used to save every
  unsaved asset in the project, so unrelated files (a URP renderer, say) were
  rewritten and showed up as changed in version control.

## [0.8.0] - 2026-12-17

### Added

- `UIHostCanvas`: add it to a Screen Space - Camera canvas and Essential.UI
  draws through that canvas's camera, so post-processing such as a CRT filter
  applies to menus, popups and subtitles. Render mode, camera, plane distance
  and sorting layer are mirrored every frame; nothing is reparented. With
  several hosts the most recently enabled wins and hands back when disabled.
  See [Drawing through your camera](Documentation~/UI.md#drawing-through-your-camera).

### Fixed

- Floating text and tooltips land in the right place when the UI canvas draws
  through a camera instead of as an overlay.

## [0.7.2] - 2026-12-16

### Added

- `SfxLoop.Muffle`, from 0 (clear) to 1 (heard through a wall), cuts a loop's
  high frequencies for sounds behind walls or in the next room. It shares the
  warp's low-pass filter, and the lower cutoff wins. Applied live and kept
  between plays.

## [0.7.1] - 2026-12-16

### Added

- `SfxLoop.HearingRange`: full volume within `x` meters, fading linearly to
  silence at `y`, for hums and fans that should stay in their own area. Null
  keeps Unity's default falloff. Applied live and kept between plays.

## [0.7.0] - 2026-12-12

**Voice lines with subtitles.** Audio gets a third kind of sound next to effects
and music, and UI shows its subtitles on its own. See
[Voice lines and subtitles](Documentation~/Audio.md#voice-lines-and-subtitles)
and [Subtitles](Documentation~/UI.md#subtitles).

### Added

- Voice lines: one folder per line under `Assets/AudioBank/Voicelines` (exactly
  one clip; extra clips are ignored with a warning), a generated `Voice` class,
  and `VoiceRef` for the inspector. **Set Up Audio** creates the folder.
- `AudioManager.PlayVoice(voice, follow, volume)`, `SkipVoice()` and `StopVoice()`.
  Lines queue and never interrupt each other, and a line that is already playing
  or queued is ignored. Lines pause with `GameTime.IsPaused` (not hitstop or slow
  motion), duck the music, are never pitch-shifted or warped, and a full scene
  load clears the queue. With `follow`, a line is positional up close and blends
  to plain 2D with distance, so it stays audible.
- Voice state and events: `IsVoicePlaying`, `CurrentVoice`, `CurrentVoiceCue`,
  `CurrentVoiceTime`, `VoiceQueueCount`, `QueuedVoices`, and `VoiceLineStarted`,
  `VoiceCueChanged`, `VoiceLineEnded` and `VoiceQueueEmptied`.
- `AudioManager.VoiceVolume`, saved as the `audio.voice` setting.
- Bank settings for voice: its mixer group, music duck level and fade time, near
  and far distances for followed lines, and a **Speakers** list of names and the
  colour each name shows in.
- Subtitle cues on each voice entry (start time, speaker, text). Each cue shows
  until the next one starts. Rebuilding the bank keeps them.
- **Tools > Essential > Audio > Voice Line Editor**: a window for timing cues
  against the line's waveform, with play, pause, scrubbing, Add Cue At Playhead
  and Set To Playhead. Every edit can be undone. The bank inspector has a button
  that opens it.
- `Subtitles` in Essential.UI: `Show(line, speaker, speakerColor, seconds)`,
  `Hide()`, `Enabled`, `Size` (Small, Medium or Large) and `IsShowing`. Subtitles
  sit under menus, so the pause menu covers them. The `ui.subtitles` and
  `ui.subtitleSize` settings save the player's choices.
- `SubtitleStyle`, an asset for the subtitle look, kept apart from the menu theme:
  font, font style, text colour, alignment, default speaker colour, a font size
  for each of Small, Medium and Large, the box (colour, sprite, width, padding,
  bottom gap) and an optional custom `SubtitleView` prefab. **Tools > Essential >
  UI > Create Subtitle Style** creates it at `Resources/Essential/SubtitleStyle`.
  Edits during play apply to the line on screen.
- Bridges: with Audio and UI both installed, voice line cues drive the subtitles,
  with no code (`Essential.UI.Audio`).
- `AudioTrigger` can queue a voice line: set **Kind** to **Voice Line**.
  **Positional** makes it follow the object, and **Play Once** ignores later
  calls until the object is loaded again.
- Debug bar: a **Voice** volume slider; **Audio > Voice** with the current line,
  the current subtitle, the queue, **Skip line** and **Stop and clear queue**; and
  voice lines in the sound browser.

### Changed

- The settings template is now a hub with two pages. **Audio** has the four
  volumes, subtitles on or off and subtitle size. **Display** has fullscreen,
  screen shake and hitstop. **Create Screen Templates** never overwrites a
  prefab, so a project that already has `SettingsScreen.prefab` keeps its old
  page, without the voice and subtitle rows. Delete it and run the menu item again
  to get the hub.
- A speaker colour's alpha is ignored, and the colour picker no longer shows it.
  New list entries start fully transparent, which drew an invisible name that
  still pushed the line sideways.

## [0.6.0] - 2026-12-05

**Essential.Menu is now Essential.UI**, which also holds the new popups. Menus
and popups share one theme. See [UI](Documentation~/UI.md), including its
upgrade table.

### Added

- `Popup`, one call per popup, with nothing to place in the scene and no prefab:
  - `Popup.Confirm(message, onYes, onNo, yes, no)`: a modal yes/no dialog on the
    menu stack. Back counts as no, questions stack, and it pauses by default.
  - `Popup.Toast(message)`: corner notices that stack, slide in and fade out.
    Repeats merge into "Saved ×3", and extras wait their turn.
  - `Popup.Banner(title, subtitle)`: a big centre announcement. Banners queue.
  - `Popup.Float(text, worldPosition, style)`: floating text such as damage
    numbers, pooled up to 64. Numbers that land on the same spot together stack
    into a column. It runs on game time, so hitstop freezes it. The
    styles are Default, Damage, Heal, Critical and Pickup.
  - `Popup.Clear()`, `Popup.Camera` and `Popup.IsConfirmOpen`.
- `Tooltip`: add it to a UI element and type the text. It shows on hover or on
  pad/keyboard selection.
- `PopupTrigger`: shows any popup from the inspector or a UnityEvent.
- Popup settings on the theme: prefab overrides, timings, the toast corner and
  count, floating text colours, and toast and banner sounds. **Tools > Essential
  > UI > Create Popup Templates** writes the built-in popups as prefabs to restyle.
- `MenuStack.Close(screen)` closes a screen that is not on top, and
  `MenuStack.Contains(screen)` checks whether one is open.
- `UIStyle.SizeOverride` sets a text's size instead of the theme's.
- Bridges: banners give a light camera shake (Juice, which the theme can turn
  off), and the debug bar gets a UI menu to fire popups and watch the stack (Debug).
- Loading a scene clears floating text and tooltips, and closes open dialogs
  without answering them.

### Changed (breaking)

- The namespace is now `Essential.UI` (it was `Essential.Menus`). The assemblies
  are now `Essential.UI`, `Essential.UI.Audio` and `Essential.Transition.UI`.
  The menu paths are **Tools > Essential > UI** and **Add Component > Essential > UI**.
- `MenuTheme` is now `UITheme`, and `MenuStack.Theme` and `MenuStack.ThemeChanged`
  are now `UITheme.Current` and `UITheme.Changed`. The default theme now loads from
  `Resources/Essential/UITheme`. The old `Resources/Essential/MenuTheme` path is
  still read as a fallback.
- `MenuStyle`, `MenuStyleRole`, `MenuSkew`, `MenuSlantedLayout`, `MenuSounds` and
  `MenuSound` are now `UIStyle`, `UIStyleRole`, `UISkew`, `UISlantedLayout`,
  `UISounds` and `UISound`.
- `MenuStack.Confirm(prefab, …)` is replaced by `Popup.Confirm(…)`, or by
  `Popup.Confirm(prefab, …)` for your own dialog.
- `MenuActions.Quit` now asks before quitting even when no dialog prefab is set,
  using the theme's dialog. Turn off **Confirm Quit** to quit straight away.
- Existing prefabs, scenes and theme assets keep working without changes, because
  every script kept its GUID.

## [0.5.0] - 2026-12-02

### Added

- **Essential.Transition**, a new module for scene changes behind a cover.
  `Transition.To(scene)`, `Transition.Reload()` and `Transition.Next()` cover the
  screen, load the scene in the background and uncover it. `Fade.Out()` and
  `Fade.In()` do the same without changing scene, for cutscenes and respawns.
  Every call returns an `Awaitable` and takes an optional callback. See
  [Transition](Documentation~/Transition.md).
- Built-in cover shapes: fade, circle (iris), horizontal, vertical, diagonal and
  dissolve, plus any greyscale mask texture. Set them per call, or with reusable
  `TransitionStyle` assets that can cover and reveal with different looks.
- `SceneRef`, a scene field with a picker that survives renames and moves and can
  add its scene to the build list.
- `TransitionTrigger`, a no-code component that fires on Start, on a button click,
  on a trigger collider, or from a UnityEvent.
- Optional `TransitionSettings`: a default style, the minimum hold, and revealing
  the first scene on boot. **Tools > Essential > Transition > Set Up Transition**
  creates the settings and six starter styles.
- Bridges: music fades out with the screen (Audio), menus close once the screen is
  covered (Menu), and the debug bar's Scenes menu loads through transitions and
  gains a Transition menu (Debug). Each can be switched off.
- `GameTime.Reset()` withdraws every pause and puts the time scale back to 1.
  Transitions call it on every scene change.
- `EaseType.InOutQuad` and `EaseType.InOutCubic`.

## [0.4.2] - 2026-11-29

### Changed

- The debug menu now switches the game's mouse off while its bar is open, so
  clicking and dragging in the menu no longer also looks around or fires. This
  covers Input System mice. It's on by default, and you can turn it off with
  `DebugMenuSettings` → **Block Game Mouse While Open**. The legacy Input Manager
  can't be blocked, so games on it should skip mouse input while `DebugMenu.IsOpen`
  is true.

## [0.4.1] - 2026-11-27

`SfxLoop` is now a reusable loop you create once, with 2D, follow-target and
fixed-position modes. Doppler is now off by default and opt-in per sound.

This patch breaks 0.4.0's `SfxLoop` shape. 0.4.0 had a single consumer, which is
being updated alongside it.

### Changed (breaking)

- `SfxLoop` is no longer a single-use handle. Create it with `new SfxLoop(sound)`
  (2D), `new SfxLoop(sound, followTarget)` or `new SfxLoop(sound, position)`, then
  `Play(fadeIn)`, `Stop(fadeOut)` and `SetPlaying(shouldPlay, fadeSeconds)` as
  often as you like. `Play` while playing does nothing, and a stopped loop can be
  played again straight away, even mid fade-out.
- `Volume` and `Pitch` can be set at any time and are kept between plays. In
  0.4.0 they were dropped while the loop wasn't playing.
- A missing or empty sound warns once per loop and leaves it silent.
  `AudioManager.StartLoop` now always returns a loop, never null.
- `SfxLoop.Key` is replaced by `SfxLoop.Sound`.

### Added

- Positioning per loop: `FollowTarget` (3D, tracks a transform, stops if it is
  destroyed), `Position` (3D at a fixed world point) or neither (2D, the default).
  Setting one clears the other, and both take effect while the loop plays.
  `IsPositional` reports which kind it is.
- `SfxLoop.ClipIndex` to pick a variant.
- `AudioManager.StartLoop(sfx, Vector3 position, volume, fadeIn, clipIndex)`.
- Per-sound Doppler: a **Doppler Level** tuning field on each bank entry
  (`AudioEntry.DopplerLevel`, 0 to 5) applies to that sound's one-shots and loops
  and survives bank regeneration. `SfxLoop.DopplerLevel` overrides it for one loop
  from code, live; leave it null to use the bank's value.

### Fixed

- Doppler now defaults to off (`dopplerLevel = 0`) on every source the package
  creates, instead of Unity's 1. Sources are moved by copying positions, so a
  camera orbiting a followed vehicle used to bend the loop's pitch. Each play sets
  the level from the sound's settings, so a pooled voice never carries one sound's
  Doppler into the next.

## [0.4.0] - 2026-11-26

Looping sounds you can drive every frame, for engines, treads, hydraulics and
beepers.

### Added

- `AudioManager.StartLoop(sfx, followTarget, volume, fadeIn)` returns an `SfxLoop`
  handle with `Pitch`, `Volume`, `IsPlaying` and `Stop(fadeOut)`.
  - Loops play on sources of their own, separate from the one-shot voices, so a
    burst of effects can never steal a loop and many loops can never silence
    effects. There is no cap; a warning is logged once when more than 16 loops
    are live, to catch a `StartLoop` with no `Stop`.
  - With a follow target the loop plays in 3D at the target's position, updated
    every frame, and stops itself if the target is destroyed. With none it plays
    in 2D.
  - `Pitch` multiplies the pitch rolled from the bank entry, and the warp applies
    on top, so a game-set pitch survives hitstop and slow motion. Loops always
    warp, like music, even under `SetWarp(..., warpNewSounds: false)`.
  - `Volume` is mixed with the master, effects and entry volumes, and slider
    changes reach playing loops straight away. Fades use unscaled time.
  - After `Stop`, every member of the handle is a no-op, so a stale handle can
    never touch a source another loop has reused.
- PlayMode tests for the audio loops (`Essential.Audio.Tests`).

### Changed

- Changing `AudioManager.SfxVolume` now re-applies the volume to playing loops
  (it previously only affected sounds started afterwards).

### Deprecated

- `AudioManager.PlaySfxLooping`. Use `StartLoop`: the old loop shares the
  one-shot voices, so it can be stolen, and it ignores live volume changes and
  resets its pitch whenever the warp changes.

## [0.3.0] - 2026-11-25

Five new modules (Core, Camera, Procedural Animation, Debug and Menu) and an
audio warp that reacts to hitstop and slow motion. Core is the shared foundation
every module now builds on.

### Added

- `Essential.Core` assembly (namespace `Essential`), the foundation every other
  module references. It depends on nothing.
  - `GameTime`, the one owner of `Time.timeScale`. It combines the game's own
    `Scale`, pause requests by key (each pauser releases only its own) and the
    hitstop and slow-motion layer from Juice, so a pause menu, the debug pause
    and a hitstop can never undo each other.
  - `GameSettings`, `GameSetting` and `SettingKeys`: settings registered by key,
    saved to PlayerPrefs and applied the moment they are registered. Fullscreen,
    resolution, quality and vsync are registered for you.
  - Maths Unity leaves out: `Smooth.Factor` for frame-rate independent smoothing,
    `Vector3Spring` and `Vector4Spring` (substepped damped springs with `Kick`,
    `StepUntilSettled` and `ClampDistance`), and `Ease`/`EaseType`. Static methods
    and structs only, with no allocation.
- `Essential.Camera` assembly (namespace `Essential.Cameras`) with `OrbitCamera`, a
  third-person camera that orbits a target, follows it smoothly and pulls in when
  walls block the view. It reads no input; the game feeds it through `Look`, so it
  works with any input system. `FollowHeading` eases it round behind a moving
  target once the player stops looking around, and `SetFraming` with a
  `CameraFraming` pulls back, looks ahead or widens the view. Juice shake composes
  on top with no setup.
- `Essential.ProceduralAnimation` assembly for animating any skeleton in code.
  `TwoBoneIk` solves shoulder-elbow-wrist or hip-knee-ankle limbs analytically,
  with a pole for the bend and a clamp at full stretch. `TwoBoneIkChain` drives
  three rig transforms, reading bone lengths and axes from the bind pose.
  `BoneAim` turns a bone to face a frame whatever its local axes are.
- `Essential.Debug` assembly (namespace `Essential.Debugging`): an IMGUI debug bar
  that opens with backquote or L3 + R3. Game code registers `Button`, `Toggle`,
  `Slider`, `Watch` and free-form `Panel` items by path, optionally tied to an
  owner object so they clean up when it is destroyed. It exists only in the editor
  and development builds; `ESSENTIAL_DEBUG_MENU` forces it on.
  - Pinning: any group can be pinned as a floating panel that stays on screen with
    the bar closed, from its dropdown header or with `DebugMenu.Pin`. Panels stack,
    can be dragged, and the layout is remembered between sessions.
  - Built-in Stats, Time (pause, single-frame step, time scale) and Scenes menus.
    The `Essential.Debug.Juice` and `Essential.Debug.Audio` bridges add Juice and
    Audio menus, the latter with a searchable sound browser.
  - Optional `DebugMenuSettings` asset, created by
    `Tools > Essential > Debug > Set Up Debug Menu`.
- `Essential.Menu` assembly (namespace `Essential.Menus`): uGUI menus built on a
  `MenuStack` of `MenuScreen`s. It handles the back button, keeps focus on the top
  screen, remembers each screen's selection, pauses through `GameTime`, and creates
  an EventSystem if the scene has none.
  - `MenuItem` adds themed colors and fonts, spring-driven selection and press
    motion, staggered entrances and sounds to any uGUI selectable. Also included:
    `MenuChoice` (left/right option row), `MenuCursor` (springing highlight),
    `MenuStyle` (theme roles for plain graphics), `MenuSkew` (slanted shapes),
    `MenuSlantedLayout` (a vertical layout whose rows follow a slanted panel),
    `MenuOpener`, `MenuActions` and `MenuConfirm`.
  - `MenuTheme` asset covering colors, fonts, skew, transitions, selection springs
    and sound keys. Switching `MenuStack.Theme` restyles every open menu.
  - `MenuBinding` connects a Slider, Toggle or `MenuChoice` to a game setting by
    key, so a settings screen needs no code. The `Essential.Menu.Audio` bridge
    plays menu sounds through `AudioManager`.
  - `Tools > Essential > Menu` items that write Simple and Stylish themes,
    Pause/Settings/Confirm screen templates and a demo scene into the project,
    importing TextMeshPro essentials if needed.
- `AudioManager.SetWarp` and `ClearWarp`: bend all playing audio with a pitch
  multiplier and a low-pass muffle, optionally sparing sounds started during the
  warp. Music always warps. Useful on its own, for example to muffle sound behind
  a pause menu.
- `Essential.Juice.Audio`, a bridge that warps audio during hitstop (muffle and
  pitch dip, with the impact sound left crisp) and slow motion (pitch and muffle
  that follow time). On by default; tuned under **Audio Warp** on `JuiceSettings`.
- `PuffEmitter` in Juice: soft dust puffs on demand with `Puff(position, strength)`.
  It builds its own particle system and material, so it works with no art set up.
- `Juice.SlowMotionTimeScale`, the current slow-motion multiplier.
- One guide per module under `Documentation~`; the README is now an overview that
  links to them.
- Edit-mode tests for Core's maths and `GameTime`, and for the IK solvers.

### Changed

- **The package now requires Unity 6 (6000.0)** and depends on `com.unity.ugui`
  2.0, which bundles TextMeshPro.
- Hitstop and slow motion are now a layer of `GameTime`. `Juice.TimeScale` keeps
  working and is the same value as `GameTime.Scale`.
- Audio volumes and Juice's `ShakeIntensity` and `HitstopEnabled` now save and
  restore themselves as game settings, applied before the first scene loads. A
  game that saved these itself can drop that code.

## [0.2.0] - 2026-10-10

### Added

- `Essential.Juice` assembly with a static `Juice` API that needs no scene
  object. The runtime builds itself on first use and survives scene loads.
- Trauma-based screen shake: `Shake(ShakeStrength)`, `AddTrauma`, and the
  distance-faded `ShakeAt`/`AddTraumaAt`. Orthographic and perspective cameras
  are detected automatically and shaken appropriately for each.
- `Kick`, a directional camera push on a damped spring, for recoil and hit
  direction.
- Hitstop with `Hitstop(HitstopStrength)` or `Hitstop(seconds)`. Overlapping
  hitstops extend instead of adding up.
- `Juice.TimeScale`, which owns `Time.timeScale` so a hitstop can never undo a
  pause or slow motion.
- `ShakeIntensity` and `HitstopEnabled` accessibility controls. `ShakeIntensity`
  also scales the screen effects.
- The shake offset is applied only while the camera renders, so it never conflicts
  with follow scripts or Cinemachine. Works with URP, HDRP and the built-in
  pipeline.
- Optional `JuiceSettings` asset for tuning, created by
  `Tools > Essential > Juice > Set Up Juice`. Built-in defaults apply without it.
- `SlowMotion` and `EndSlowMotion`: drop time, hold it, then ease back to full
  speed. Layers with hitstop and with the game's own `TimeScale`.
- `Flash`, which turns an object's mesh and sprite renderers into a solid
  silhouette for a moment. Works with any shader, because it swaps materials
  rather than setting a property.
- `PunchScale`, `Squash`, `Stretch`, `PunchPosition` and `PunchRotation`:
  spring-driven punches on any transform. They are applied only between the
  game's last script and the next frame's first one, so they never fight the
  game's own movement.
- `Essential.Juice.URP`, an optional assembly that pulses chromatic aberration,
  vignette and lens distortion with trauma. It compiles only when URP is
  installed.
- `JuiceTrigger` component for firing shake, kick, hitstop, slow motion, flash
  and scale punches from lifecycle events or UnityEvents without writing a
  script.

## [0.1.1] - 2026-10-03

### Fixed

- With domain reload disabled, volume changes from one play session could carry
  into the next when no bank was loaded. `AudioManager` now resets every static
  field on entering play mode, not just the bank reference.

## [0.1.0] - 2026-08-21

First release as a package. Extracted from the Unity Essentials project, where the
audio system lived under `Assets/Packages/Essentials/Audio`.

### Added

- `Essential.Audio` assembly with a static `AudioManager` API that needs no scene
  object: the runtime builds itself on the first sound and survives scene loads.
- Voice pooling for sound effects, so overlapping sounds each get their own pitch
  instead of sharing one source.
- Music crossfades via two alternating sources, with `fadeIn` and `fadeOut` on
  `PlayBgm` and `StopBgm`.
- Per-sound volume trim, pitch range and loop default on each bank entry. Rebuilds
  preserve this tuning by name.
- `SfxRef` and `BgmRef` serializable references, drawn as a searchable dropdown of
  the bank's sounds, with missing keys flagged rather than silently reset.
- `AudioTrigger` component for wiring sounds to lifecycle events or UnityEvents
  without writing a script.
- Automatic rebuild when clips are added to or removed from the source folders.
- `Tools > Essential > Audio > Set Up Audio` for one-click setup in a new project.

### Changed

- **Sounds are addressed by name, not by index.** The generated `SfxId`/`BgmId`
  enums are replaced by `Sfx`/`Bgm` classes of string constants. Call sites read
  the same (`Sfx.Heal` in place of `SfxId.Heal`), but inserting a folder no longer
  shifts every other id and silently repoints serialized references.
- Generated constants are written to the consuming project under
  `Assets/Essential/Generated` rather than into the package, which a git install
  makes read-only.
- The bank is a `ScriptableObject` loaded from `Resources` rather than a
  `MonoBehaviour` on a prefab, so no prefab has to be placed or wired up.
- Source folders, the generated scripts folder and the generated namespace are all
  configurable on the bank instead of hardcoded to `Assets/AudioBank`.

### Fixed

- `PlayBGM`'s `loop` argument was accepted and then ignored, so music never looped.
- Random pitch on `PlayOneShot` had no effect: the pitch was restored on the shared
  source immediately after the call, which one-shots follow.
- `PlayOneShotControlled` created and destroyed a `GameObject` per sound effect.

### Removed

- `AudioBank.prefab` and `AudioManager.prefab`. Neither is needed now that the
  runtime bootstraps itself.
- The `Sound` class, which was unused.
