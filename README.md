# Unity Essentials

Reusable game systems that survive between projects. Built for game jams: drop the
package in, point it at a folder of sounds, and start calling things.

Requires Unity 6 (6000.0) or newer, including Unity 7. Each system is its own assembly, so a project
only compiles the parts it uses.

## Modules

Each module has its own guide in [`Documentation~`](Documentation~).

| Module | What it gives you | Guide |
|---|---|---|
| **Essential.Core** | The foundation every module builds on: game time (pause, time scale and hit effects that never undo each other), settings that save themselves, and the maths Unity leaves out (frame-rate independent smoothing, springs, easing). | [Core](Documentation~/Core.md) |
| **Essential.Audio** | Sound effects, music and voice lines addressed by name, with free randomisation, pitch variation, voice pooling and music crossfades. Voice lines queue, pause with the game, duck the music and carry timed subtitles you stamp against a waveform. | [Audio](Documentation~/Audio.md) |
| **Essential.Juice** | Screen shake, camera kicks, hitstop, slow motion, hit flashes, punch/squash/stretch on any transform, dust puffs, and trauma-driven post effects on URP. Accessibility controls built in. | [Juice](Documentation~/Juice.md) |
| **Essential.Camera** | A third-person orbit camera that follows smoothly, pulls in at walls, swings round behind a moving target and reframes for speed. | [Camera](Documentation~/Camera.md) |
| **Essential.ProceduralAnimation** | Two-bone IK and bone aiming for animating any rig in code. | [Procedural Animation](Documentation~/ProceduralAnimation.md) |
| **Essential.Debug** | An in-game debug bar. Game code adds buttons, toggles, sliders, live values and panels with one line each. Editor and development builds only. | [Debug](Documentation~/Debug.md) |
| **Essential.UI** | Menus and popups on one theme. Confirm dialogs, toasts, banners, floating damage numbers and tooltips in one call each, with no setup. Subtitles for voice lines (or any text), with their own style asset and player settings for on/off and size. uGUI menus without the boilerplate: a screen stack with back and focus handling, themed springy items, settings screens with no code, and starter screens. One theme asset swaps the whole look. | [UI](Documentation~/UI.md) |
| **Essential.Transition** | Scene changes behind a cover with one call: fades, an iris, wipes, a dissolve or any mask texture. Restart and next-level shortcuts, a scene picker that survives renames, a no-code trigger, and fades for cutscenes and respawns. | [Transition](Documentation~/Transition.md) |

## Install

In the target project, open **Window > Package Manager > + > Install package from
git URL** and paste:

```
https://github.com/JORDAN-DIAZ-ENG/Unity-Essentials.git
```

To pin a version, append a tag:

```
https://github.com/JORDAN-DIAZ-ENG/Unity-Essentials.git#v0.7.0
```

Or add it straight to `Packages/manifest.json`:

```json
"com.jordan-diaz-eng.essentials": "https://github.com/JORDAN-DIAZ-ENG/Unity-Essentials.git"
```

## Using it with an AI agent

[`Skills~/unity-essentials`](Skills~/unity-essentials) is an agent skill (Claude
Code format). It teaches an agent which module to reach for, the package's rules
(never write `Time.timeScale`, no managers in the scene, sounds by folder), and
how to verify features in the live Editor through the `unity` CLI rather than
Unity MCP. Copy the folder into the game project's `.claude/skills/` to enable it.

## Developing it

This repository is the package folder itself, so clone it directly into a project's
`Packages` folder. Name the destination after the package rather than the repo, so
the folder name matches the id in `package.json`:

```bash
git clone https://github.com/JORDAN-DIAZ-ENG/Unity-Essentials.git "Packages/com.jordan-diaz-eng.essentials"
```

Unity then treats it as an embedded package: fully editable, listed in the Package
Manager under **In Project**, and committable straight from that folder. A project
can have it embedded this way *or* installed from the git URL, never both — two
copies of the same package id conflict.

To add a module, follow [Adding a module](Documentation~/AddingAModule.md).

## License

MIT. See [LICENSE.md](LICENSE.md).
