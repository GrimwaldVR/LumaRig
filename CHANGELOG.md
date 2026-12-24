# Changelog

The format follows [Keep a Changelog](https://keepachangelog.com). Versions before the first public release were development builds.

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
