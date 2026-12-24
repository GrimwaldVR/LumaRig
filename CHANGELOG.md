# Changelog

The format follows [Keep a Changelog](https://keepachangelog.com). Versions before the first public release were development builds.

## 0.8.4

**The stage moves.** Trusses can hang on cables and rise, sink, lean and tilt with all their lights. A console of its own controls them.

![Moving trusses in four shapes](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/moving-trusses.jpg)

Every key is explained in the [truss guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/TRUSSES.md).

### Updating from 0.8.2

1. Make a backup of your project, then update LumaRig in the Creator Companion.
2. Open your scene and press **Tools > LumaRig > Setup > Update models**.
3. Do you use the Arena demo? Press **Make the pods move** in Setup. It adds the truss console as well.
4. Save the scene and upload your world again.

This release also contains everything from 0.8.3, which had no release of its own: **five presets of your own on the lighting desk**. Press SAVE and a number to keep the look, and the number to bring it back.

### Added
- Moving trusses: straight trusses, rectangles, circles and half circles can hang on cables from winches. The world creator sets the lowest and the highest point.
- Truss console for up to eight trusses: High, Low, V, Roof, Stairs, Wave, AUTO and STOP, faders for height, lean, tilt and speed, and five presets for every player.
- Its screen shows every truss live, with the colour of its lights and a dashed outline where it is going.
- Everyone sees the same movement, also people who join in the middle of it.
- The three pods of the Arena demo move.
- Setup can build a plain dark room around your rig, at the size you set.

### Changed
- Light on moving trusses still stops at walls and floors: those lights are measured at several heights.
- The stage screen of the lighting desk draws moving trusses where they are.

## 0.8.3

**Save your own looks on the desk.** Set the lights the way you like them, press **SAVE** and a number, and bring the look back whenever you want.

### Updating from 0.8.2

1. Update LumaRig in the Creator Companion.
2. Open your scene, press **Tools > LumaRig > Setup > Update models**, save and upload your world again. The new keys only appear after this step.

### Added
- Five personal presets on both desks. They keep the faders, colours, motion, pixel effects and the On keys of every group, plus master, haze, strobe and Follow. VRChat remembers them for each player in that world.
- The stage screen names the preset that is running.

### Changed
- The colour sheet is a little lower in height, to make room for the preset keys.

## 0.8.2

The first version made for standing on the stage, not only for looking at it.

- **Much faster in the middle of the light.** All beams are now drawn together at a smaller size, instead of dozens of full-size layers over your view.
- **A big desk with sixteen groups**, next to the small one with eight.
- **A live stage screen.** The desk shows your own rig, with every light in its real colour. Press it to swap the view.
- **Smooth light on avatars**, without visible polygons.

**Try it:** [LumaRig - Arena Demo Stage](https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230) in VRChat (PC only). Every key is explained in the [desk guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/DESK.md).

### Updating from 0.8.0

1. Make a backup of your project, then update LumaRig in the Creator Companion.
2. Open your scene and press **Tools > LumaRig > Setup > Update models**. In every other scene with LumaRig, press **Rebuild fixture models**. Without this step the faster beams, the stage screen and the desk fixes are missing.
3. Did you build the Arena demo with an older version? Press **Update this arena** in Setup. The desk faders start fresh, because the groups are new.
4. Check that **Fast haze** has a tick in Setup, save the scene and upload your world again.

This release also contains everything from 0.8.1, which had no release of its own.

### Added
- Big desk with sixteen groups for large venues: the desk plus a fader wing with eight more faders and a screen of its own. The small desk with eight groups stays. Switch between them in Setup.
- Automatic sound level: one button in Setup lets AudioLink follow quiet videos, so nobody has to turn its gain up.
- Lasers in the Arena demo: five over the crowd, four behind the band.
- The active cue, blackout, strobe and auto cue pulse on the desk, and the stage screen names them.
- Pressing an active cue again turns it off.
- Every light in the showcase has keys to try its brightness and colour, synced for everyone.
- Invisible walls around the showcase and the festival stage, so nobody falls off the edge.
- A [desk guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/DESK.md) with a numbered picture of every key.
- Neon paint: objects with the LumaRig/Neon Paint shader glow under the Blacklight Bar. The Fixtures tab paints selected objects.
- Credit tile with the logo, a QR code and the address of the project page to copy. Setup hangs it on the wall you look at. The demos have one.
- The stage screen on the desk is a live plan of your own rig: every light is a dot where it hangs, with its real colour, level and a pointer that moves with it, plus trusses, stage, video wall and the people the lights follow. The group you work on gets orange rings and whole beams. The bottom line shows the group, master, haze and strobe. Press the screen to swap between the plan and a view with glowing beams.
- Buttons to move selected lights to a group and to select everything in a group. Groups show their names in the LumaRig window.
- **Update this arena** in Setup brings an Arena built with an older version up to date without touching your own objects.

### Changed
- The numbers up at the lights of the demo venues are now the groups on the desk, and the signs name their groups.
- The showcase shows what sets lights apart: one colour per row, every light at its real job (on a wall, a figure, neon paint), and width, edge and reach on its plate.
- The Blacklight Bar gives hardly any light of its own. Before, it was a violet flood.
- Standing between the lights is much faster. All beams are drawn together at a smaller size and laid over the picture once, with clean edges around people and props. New scenes get the **LumaRig Fast Haze** object by themselves, **Rebuild fixture models** adds it to older ones.
- Haze is thinner right in front of your eyes, so you see more when you stand on stage.
- Low, Medium and High quality are lighter than before. Ultra keeps full quality for recordings; its key is red and warns that it is extremely heavy.
- The Arena has one group per kind of light and place, sixteen in all. Before, follow spots shared faders with blinders and movers.

### Fixed
- With colours from the video, lights at the edge of the rig went dark when the video had black bars. They now show the colour of the whole picture. **Fill Dark** on the Video Colours object sets how bright.
- Scanners: the motor poked through the mirror, the mirror of the Scanner left its hood when it panned, and the drum of the Roller Scanner turned sideways through its frame.
- Clicking a light or truss in the Scene view picks the whole object. Before, it picked only the housing, so a duplicate left a second housing that did not move. **Rebuild fixture models** removes such copies.
- Avatars under the lights showed every single polygon. Light now runs smoothly over them.
- Desk in VR: the solid part no longer fills the front half, so you can lean in and reach the top row.
- Pointing at keys: the click areas stood taller than the keys and caught pointers aimed at the row behind. They are now as flat as the keys look.
- The Centre pixel effect jumped back to the middle at the end of every round. It now flows without a gap, and Chase fades in as well.

## 0.8.1

### Changed
- The logo and the names on the desk are engraved: openings with walls and a lit bottom, part of the desk's one model. Before, they were separate signs and texts that could be deleted. The desk also needs two draw calls less.
- "Designed by Grimwald" is written with a capital D.

### Fixed
- The Console filled with "Cannot set a global property" after scripts were recompiled in a scene with video colours.

## 0.8.0

### Added
- Lights can take their colours from the video screen, by where they hang or from the whole picture. Works with VizVid, VideoTXL and ProTV, and with other players through their screen object.
- **Video** key and **Screen** cue on the desk.
- LED video wall, with a moving test picture for worlds without a video player.
- Pictures of every fixture and truss in the LumaRig window, with search and categories. Hover to see the light at work.
- Four demo venues: club, warehouse, arena and theatre, with signs that explain why each light hangs where it does.
- Demos can be built in a new scene that is ready to upload.

### Changed
- Demo buttons moved from Setup to their own tab.

### Fixed
- Desks with different cues in different scenes no longer share one model.
- Light blocking of a scene that was never saved could be deleted by the next unsaved scene.

## 0.7.2

### Changed
- New licence. LumaRig stays free, also for worlds that earn money, but it may not be sold, and public worlds must credit "LumaRig by Grimwald".

### Fixed
- Beams now light avatars and surfaces in their own colour. Before, they mostly made them brighter.

## 0.7.1

### Added
- LumaRig logo on the desk and in the editor window.
- **Generate depth light** in Setup and in the Hierarchy's right-click menu, and a hint when a sun light costs performance.

## 0.7.0

### Changed
- Beams need about 60% fewer samples on the demo stage, with no visible difference. Blinders, tubes and panels throw combined cones.
- Lighter models for fixtures and trusses at a distance.

## 0.6

### Added
- Performer tracking: stage area, solo button and a follower switch on the desk.
- Colour sheet for any colour, and group names that can be typed in VRChat.
- Follow spots on the demo stage.

## 0.5.0

### Added
- Personal settings panel, remembered between visits.
- Bloom setup that finds and fixes common mistakes.

### Fixed
- Patterns no longer jitter when a moving head points straight down.

## 0.4

### Added
- New full-size lighting desk with faders and live screens.
- Festival demo stage, and a showcase hall with every fixture.
- Light stops at walls and floors from every side.

### Fixed
- Mirror ball and honeycomb blinders were see-through.
- A script error that kept fixture settings from loading in VRChat.

## 0.1 to 0.3

- First volumetric beams, lasers, AudioLink support, truss builder and synced console.
- All fixture models rebuilt in higher quality. Scanners, strobes and honeycomb blinders added.
