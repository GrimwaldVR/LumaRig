<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/logo-dark.svg">
    <img src="docs/images/logo-light.svg" alt="LumaRig" width="520">
  </picture>
</p>

<h1 align="center">LumaRig: free stage lighting for VRChat worlds</h1>

<p align="center"><b>LumaRig is a free Unity package for VRChat world creators.</b> Volumetric stage lights, moving heads, lasers, trusses and a synced lighting desk for clubs, concerts and theaters, with AudioLink support. No DMX setup, no extra software.</p>

<p align="center">
  <a href="https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230"><img src="docs/images/buttons/try.svg" alt="Try it in VRChat" height="52"></a>
  <a href="https://grimwaldvr.github.io/LumaRig/"><img src="docs/images/buttons/add.svg" alt="Add to Creator Companion" height="52"></a>
</p>

<p align="center">
  <a href="docs/FIXTURES.md"><img src="docs/images/buttons/lights.svg" alt="All 65 lights and trusses, with pictures" height="42"></a>
  <a href="docs/DESK.md"><img src="docs/images/buttons/desk.svg" alt="The lighting desk" height="42"></a>
  <a href="docs/TRUSSES.md"><img src="docs/images/buttons/trusses.svg" alt="Moving trusses" height="42"></a>
  <a href="../../wiki"><img src="docs/images/buttons/wiki.svg" alt="Wiki" height="42"></a>
  <a href="Packages/com.lumarig.stage/README.md"><img src="docs/images/buttons/manual.svg" alt="Manual" height="42"></a>
  <a href="CHANGELOG.md"><img src="docs/images/buttons/changelog.svg" alt="Changelog" height="42"></a>
  <a href="ROADMAP.md"><img src="docs/images/buttons/roadmap.svg" alt="Roadmap" height="42"></a>
</p>

![LumaRig festival stage for VRChat with volumetric moving heads, lasers and blinders](docs/images/stage.jpg)

> **Beta 0.8.5 is here:** a desk with a touch screen, moving trusses and three new lights, and since beta 3 an autopilot that follows the music. [What is new](CHANGELOG.md#085-beta3) and [how to get it](CHANGELOG.md#085-beta).

> **Early version.** LumaRig works in VRChat, a few parts still need testing. See [what works today](#what-works-today).

## Try it in VRChat

Visit **[LumaRig - Arena Demo Stage](https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230)**: three truss arches, lasers, blinders, follow spots, a video wall and the big lighting desk, ready to play with. Walk up to the desk and press something, everybody sees it. PC only.

If it runs slowly, set the quality on the settings panel beside the desk to Medium or Low. The world has flashing lights; the same panel has a **Less strobe** key.

## What it does

- **65 fixtures:** moving heads, spots, floods, pixel bars, blinders, strobes, scanners, lasers, mirror balls and more.
- **Beams that belong to the world:** they stop at walls and floors from every side, and light up avatars in their own color.
- **Blacklight and neon paint:** paint walls, props or clothes, and they glow only where the blacklight hits them.
- **Truss builder:** straight runs, towers, arches, circles and stage roofs. Pick a shape, set the size, and hang a whole row of lights at once. Every light and truss has a picture in the window.
- **Moving trusses:** hang a truss on cables, and it rises, sinks and leans with its lights. [How it works](docs/TRUSSES.md).
- **Lighting desk:** for eight or sixteen groups, with a touch screen, faders, cues, presets and live screens, synced for everyone. Its stage screen shows your own rig, live. [Everything it can do](docs/DESK.md).
- **Autopilot:** nobody at the desk? It listens to the music, finds the beats per minute and picks looks for calm parts, build-ups and drops. [How it works](docs/DESK.md#show)
- **Made for standing on stage:** all beams are drawn together at a smaller size, so being in the middle of the light costs far less than drawing them one by one.
- **Performer tracking:** mark your stage, and follow spots track whoever is on it.
- **Colors from the video:** lights follow whatever plays on the screen, each one the spot nearest to it.
- **AudioLink:** every light can follow a band, with delays that send the beat across a truss. Works without AudioLink too, at a stand-in 120 BPM.
- **Performer console:** backstage, performers set their follow spot, soften the glare for their own eyes and signal the lighting desk.
- **Personal settings panel:** each visitor sets brightness, quality, bloom and strobe for themselves.

| | |
|---|---|
| ![VRChat lighting desk with faders, cues and live screens](docs/images/console.jpg) | ![On stage](docs/images/stage-close.jpg) |
| ![Side of the desk](docs/images/console-side.jpg) | ![Settings panel](docs/images/panel.jpg) |

### New lights in 0.8.5

![Laser Bloom above a VRChat stage: twelve lasers on swinging arms](docs/images/laser-bloom.jpg)

| | |
|---|---|
| ![Duo Beam Bar on a VRChat stage, with beams out of both ends](docs/images/duo-beam-bar.jpg) | ![Laser Star, whose beams jump between mirrors](docs/images/laser-star.jpg) |

**Laser Bloom** (top) opens and closes like a flower. **Duo Beam Bar** (left) shines out of both ends of every head. The beams of the **Laser Star** (right) jump between its mirrors.

### The lighting desk

![Big VRChat lighting desk with a fader wing and sixteen groups](docs/images/console-big.jpg)

- **A touch screen with seven pages:** Show, Color, Lasers, Move, Pixels, Sound and Presets
- **8 or 16 groups** with names you can type in VRChat. Pick several and change them together
- **24 ready-made looks** and an autopilot that knows the tempo
- **7 cues**, auto cue, blackout, all off, and strobe and flash keys to hold
- **5 presets of your own:** save the whole desk and bring it back with one key
- **Any color** from the sheet, eight color keys, a rainbow, or the colors of the video, separately for beams, rings and flash panels
- **9 motions, 6 pixel effects and 8 laser patterns**, with sliders for speed, size and width
- **Follower lights** that track the people on stage, and a solo button for performers
- **A live plan of your stage**, which turns into a view with glowing beams when you press it

![The two views of the stage screen: plan and show](docs/images/desk-stage-views.jpg)

![The Show page of the desk](docs/images/page-show.jpg)

The [desk guide](docs/DESK.md) explains every key, with a numbered picture. Prefer all keys in rows? The **Classic** desk is still there.

### Moving trusses

![Truss pods above a VRChat stage in four shapes: high, V, stairs and low](docs/images/moving-trusses.jpg)

- **Six shapes with one key each**, or AUTO for one after the other
- **Height, lean and tilt** of every single truss on faders
- **A console of its own**, so one person can run the lights and another the trusses
- **Slow, soft movement** that everyone sees the same

The [truss guide](docs/TRUSSES.md) shows the console and how to hang your own.

### Venues to learn from

Five finished venues come with the package. In the four shown here, numbered signs explain why each light hangs where it does.

| | |
|---|---|
| ![VRChat club with stage lights, lasers and a mirror ball](docs/images/venue-club.jpg) | ![VRChat concert stage with video wall, blinders and follow spots](docs/images/venue-arena.jpg) |
| ![VRChat techno warehouse with rows of beam lights](docs/images/venue-warehouse.jpg) | ![VRChat theater with warm and cool front light](docs/images/venue-theatre.jpg) |

<sub>Preview renders made with the package's own models and shaders, not VRChat screenshots.</sub>

## Install

You need a VRChat **Worlds** project on Unity 2022.3 with SDK 3.8.1 or newer. PC only.

1. Open the [LumaRig page](https://grimwaldvr.github.io/LumaRig/) and press **Add to VCC**.
2. In the Creator Companion, open your project's **Manage Project** and add **LumaRig Stage Lighting**.
3. In Unity, open **Tools > LumaRig > Setup**. Press **Generate depth light**, then build a venue in the **Demos** tab.

Without the Creator Companion: download the zip from [Releases](../../releases) and unzip it into `Packages/com.lumarig.stage` in your project.

The [wiki](../../wiki) takes you from there step by step. The [manual](Packages/com.lumarig.stage/README.md) has everything on one page.

## What works today

| Feature | State |
|---|---|
| Fixtures, movement, patterns, colors | Works in VRChat |
| Beams stop at walls and floors | Works in VRChat |
| Colored light on avatars | Works in VRChat |
| Colors from the video screen | Works in VRChat |
| Bloom setup | Works in VRChat |
| Lighting desk: keys, cues, groups, names, faders, color sheet | Works in VRChat, also in VR |
| Desk in sync between players | Works in VRChat |
| Touch screen desk (Pro Max), MULTI, ALL OFF, FLASH | New in 0.8.5-beta, works in Unity, needs testing in VRChat |
| Show page, autopilot, speed keys, 3D aiming | New in 0.8.5-beta.3, work in Unity, need testing in VRChat with several people |
| VRC Light Volumes, stage glow | New in 0.8.5-beta.3 as a test |
| Laser Bloom, Laser Star, Duo Beam Bar | New in 0.8.5-beta, work in Unity, need testing in VRChat |
| Save your own presets on the desk | New in 0.8.5-beta, works in Unity, needs testing in VRChat |
| Moving trusses and truss console | New in 0.8.5-beta, works in Unity, needs testing in VRChat with several people |
| Live stage screen on the desk | Works in VRChat, new in 0.8.2 |
| Follow spots that track people on stage, solo button | Works in VRChat |
| Neon paint and blacklight | Works in VRChat, new in 0.8.2 |
| Truss builder, demo venues, light showcase | Works |
| Frame rate on stage | Good since 0.8.2, not yet measured in a full instance |
| Settings panel remembers your choices | Needs testing |

### Not supported

- **Quest and mobile.** They have no depth texture, which the beams rely on.
- **DMX.** Planned, see the [roadmap](ROADMAP.md).
- **Shadows of players** inside the beams.

## Flashing lights

LumaRig has strobes and fast effects that can trigger seizures in people with photosensitive epilepsy. Please warn your visitors, and keep the settings panel or the desk's **Less strobe** key easy to reach.

## Help out

Testing is what the project needs most right now, above all in VR and with several people. [Report a bug](../../issues/new/choose), or read [how to contribute](CONTRIBUTING.md).

## Credits and license

Made by **Grimwald**. Everyone who helped is in the [credits](CREDITS.md).

| You may | You may not |
|---|---|
| Use LumaRig for free in any world | Sell LumaRig or a changed version of it |
| Earn money with worlds and events that use it | Put it behind a paywall or membership |
| Be paid to build a world with it | Include it in asset packs, prefabs or templates that you sell |
| Change it and share it for free, under the same license | Leave out the credit in a public world |

**If your world is public, it must visibly say:**

> LumaRig by Grimwald

The easiest way is **Setup > Credit tile**. A credits sign of your own, the LumaRig name on the lighting desk, or a line in the world's description count as well. Private and test worlds need no credit.

This is the short version; the [license](LICENSE) is what counts.

LumaRig is not affiliated with VRChat or with any maker of stage equipment.
