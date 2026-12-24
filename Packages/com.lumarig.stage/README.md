![LumaRig](Documentation~/logo.png)

# LumaRig Stage Lighting

Free volumetric stage lights, lasers, trusses and a synced lighting desk for VRChat worlds.
Public worlds that use it must credit **LumaRig by Grimwald**. LumaRig itself may not be sold. See `LICENSE.md`.
Version 0.8.4, for PC worlds on Unity 2022.3.22f1.

## Install

1. Make a VRChat **Worlds** project in the Creator Companion.
2. Add LumaRig in the Creator Companion, or unzip a release into `Packages/com.lumarig.stage`.
3. If Unity asks to import TextMeshPro Essentials, accept. The desk labels need it.
4. Optional: add **AudioLink** in the Creator Companion and put its prefab in the scene.

## First five minutes

1. Open **Tools > LumaRig > Demos** and build a venue. It opens in a new scene, ready to upload.
2. Turn on **Always Refresh** in the Scene view's effects menu, or press Play.
3. To build your own: **Truss** tab, pick a shape, size it in the Inspector. Keep it selected, go to **Fixtures**, pick a light by its picture, choose how many, and press **Hang**. Hover over a picture to see the light at work; double-click to place it straight away.
4. Select several fixtures to get **Spread**: waves, fans and beats that travel along the row.

Every scene needs one depth light. The Setup tab adds it. Without it, beams do not stop at walls.

## AudioLink

Each fixture has a band, an amount and a delay, and can take its colour from the AudioLink theme or ColorChord.
Without AudioLink in the scene, fixtures pulse at a stand-in 120 BPM. Set **Audio Amount** to 0 for steady light.

**Setup > Automatic sound level** makes quiet and loud videos drive the lights equally. AudioLink levels the sound by itself, but gives up on videos below about 10% volume; the button lowers that limit to about 1% (its **Autogain Derate**, from 0.1 to 0.005). After a very loud video, a very quiet one takes some ten seconds to catch up. Leave **Autogain** on in the AudioLink panel.

## Colours from the video screen

Lights can take their colours from the video that is playing. A light on the left reads the left of the picture, a light up high the top.

1. **Setup > Video colours > Add.** Until a video plays, lights follow a moving test picture. Untick **Demo Picture** on the object if you want their own colours instead.
2. Add a video player. **VizVid** is a good free one; Setup then shows a button that makes it share its picture.
3. Choose which lights follow: press **Video** in the desk's colour row, or set **Color Source** on a fixture to **Video Where It Hangs** or **Video Whole Picture**.

| Video player | What to do |
|---|---|
| VizVid | Press **Share the picture** in Setup |
| VideoTXL | Turn on **Set Global VideoTex** on its Screen Manager |
| ProTV 3 | Turn on **Global Video Texture** on its TVManager |
| Others | Drag the object that shows the video into **Screen** on the Video Colours object |

**Vivid** makes pale videos stronger, **Smoothing** slows changes down, and **Follow Brightness** sets how much dark scenes dim the lights. **Fill Dark** keeps lights on that sit at black bars or dark edges of the video: they show the colour of the whole picture. After adding lights, press **Spread the picture over all lights**. If your audience does not look along +Z, turn the box so that its right side is the audience's right.

**Add LED video wall** in Setup places a screen that shows the same picture.

## Demo venues

| Venue | What it shows |
|---|---|
| Festival | Roof, towers, crowd lights, and most fixture types at once |
| Club | A ring as the centrepiece, trusses at 45 degrees, lines in the ceiling, side lights that follow the screen |
| Warehouse | One truss repeated eight times, with delays that send the beat down the hall |
| Arena | Three arches, pods that move on cables, lasers, key light, follow spots, a runway to a second stage, and the big desk with sixteen groups |
| Theatre | Warm and cool front light, back light, side light, a lit backdrop. No music reaction |
| Light showcase | Every fixture with its name, and keys to try its brightness and colour |

The four new ones have signs that explain the lights. The numbers up at the lights are their groups on the desk.

## Credit

**Setup > Credit tile** hangs a tile with the logo on the wall you look at, or puts it on feet when there is no wall. VRChat worlds cannot open web pages, so it has a QR code to scan and the address of the project page in a field that visitors can click and copy. It is one way to give the credit that public worlds need; the desk counts as well.

## Blacklight and neon paint

The **Blacklight Bar** gives hardly any light of its own, but everything painted with the **LumaRig/Neon Paint** shader glows in it. Pick the Blacklight Bar in the **Fixtures** tab, select walls, props or clothes, and press **Give the selected objects neon paint**. They keep their colour and picture. Paint outside the light stays dull, and dimming the bar on the desk dims the paint.

## Housings

Set **Housing Color** and **Housing Polish** per fixture: black, white, chrome, anything. **Accent Color** is the background glow of the Honeycomb blinders; it stays on between flashes.
All housings share one material, `Luma Body`. Raise its **Fill light** if housings are hard to see in a very dark world, and add a reflection probe for the best metal.

## Room

**Setup > Room** builds a plain dark room around your rig, at the size you set. Give its walls any material you like; building it again with another size keeps them. A plain Unity cube does not work as a room: it is see-through from the inside.

## Light and walls

Light stops at walls, floors and props, also when you look from behind or from below. The editor measures the surroundings of every fixture and stores them in `Assets/LumaRig/Light Blocking` (18 KB per fixture). Nothing is calculated in VRChat.

- New and moved fixtures are measured by themselves. **After moving walls or props, press Setup > Measure walls again.**
- Does not block: trusses, fixtures, transparent materials, objects with a Rigidbody, and everything on the TransparentFX layer. Use that layer for doors and other things that move.
- Players do not cast shadows into the beams.
- Lights on a moving truss are measured about every 0.7 m of its way, so each one takes that many times 18 KB.

## The desk

Every key is explained, with a numbered picture, in the [desk guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/DESK.md). To try the big desk, visit [LumaRig - Arena Demo Stage](https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230) in VRChat.

A console with live screens, in two sizes. The small one is 3.3 m wide and has eight groups. The big one is 4.9 m wide and adds a fader wing, for sixteen groups. Pick the size under **Setup > Lighting desk**; switching keeps names, cues and settings. Stand on the side with the armrest.

- **Faders:** hold and move. In VR your hand moves the cap, on desktop your view does. Eight or sixteen groups, master, haze, speed and strobe.
- **Select** picks the group that colour, motion, pixels, speed and Clear work on. **All groups** picks everything.
- **On** switches a group off and on without moving its fader. **Clear** gives fixtures their own look back.
- **Video** in the colour row makes the selected groups follow the video screen. Other places, such as cues, use the number 101 for it.
- **Colour sheet:** hold and move to pick any colour for the selected groups.
- **Names:** click a name above the faders to type a new one. Everyone sees it.
- **Follow:** switches the follower lights on or off. The field beside it shows who they are on.
- **Stage screen** (the middle one): a live plan of your own rig. Every light is a dot where it hangs, with its real colour and level, and a short pointer that moves with it. Lights that are off stay visible in grey. Pick a group and its lights get an orange ring, whole beams and a circle where they land, while the others step back. Trusses, stage, video wall and the people the lights follow are drawn too. The bottom line shows the group, master, haze and strobe. Press the screen to swap to a softer view with full, glowing beams and back; only you see the change. It runs in play mode and in VRChat; the Scene view shows an example.
- **Cues** set every group at once. The key of the active cue pulses and its name stands on the stage screen. Press the key again to turn the cue off: lights get their own look back, faders stay. Blackout, strobe and auto cue show up the same way. **Auto cue** steps through them. Edit them on the LumaConsole component.
- **My presets:** press **SAVE**, then a number from 1 to 5, to keep the look of the whole desk. Press the number to bring it back for everyone. VRChat remembers the presets for each player in that world. Group names are not part of a preset.
- **Less strobe** only affects the player who presses it. Please keep Less strobe reachable: flashing light can trigger seizures.

To sort lights into groups, select them, choose a group in the **Fixtures** tab and press **Move selected lights here**. **Select this group** shows what is in it.

Everyone sees the same state. Tick **Restricted** on the console to limit it to the instance owner and named operators.
The whole desk is one mesh and one material, and its labels are a second one. Keys, meters and screens read the show state on the GPU. The logo and "Designed by Grimwald" are cut into the model itself, so every desk carries the credit the licence asks for.

## Moving trusses

Straight trusses, rectangles, circles and half circles can hang on cables and move up and down, with everything that hangs on them. They can also lean and tilt. The [truss guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/TRUSSES.md) has pictures.

1. Select the truss and press **Hang on cables, so it can move**. The winches go to the ceiling above it, or a bit above its highest point when there is none.
2. On its **Moving Truss** component, set how far it may go **Down** and **Up** from its place in the scene, and how far it may **Lean**. Blue boxes in the Scene view show both ends. Keep the lowest point well above people's heads: nobody can move it lower in VRChat.
3. **Setup > Truss console > Add** gives you a console for up to eight trusses: six shapes, AUTO, STOP, faders for height, lean, tilt and speed, and five presets for every player. Setup shows **Connect** when you add or remove a truss later.

Without the console, trusses move by themselves. **Show** on the component picks how: still, a wave, or one shape after the other.

Everyone sees the same movement, also people who join in the middle of it. Tick **Restricted** on the truss console to limit who may use it; it has its own list, separate from the lighting desk. A moving truss has no colliders. After changing **Down** or **Up** the light blocking measures itself again.

From a script: `trussConsole.Press("Shape", 1);` (0 high, 1 V, 2 wave, 3 roof, 4 stairs, 5 low, 6 auto) or `trussConsole.Press("TrussStop", 0);`.

## Performers

**Setup > Stage area** adds a box; move and scale it to cover your stage. Everyone inside is followed by the lights that follow, and lights glide from one person to the next. With several people on stage the groups share them out: group 1 takes the first, group 2 the second, and so on.

- **Follow Spot** fixtures always follow. Other moving lights do when their group's motion is set to **Follow**. Cues never take a following group off its performer.
- **Performer button** (optional): a stand for the stage. Pressing it brings every following light to that person, for a solo. Pressing again gives the light back.
- **Follow** on the desk switches all of this off and on: follow spots go dark, other lights stop tracking.
- **Performers** on the console: fill in names to ignore guests who jump on stage.
- With nobody on stage, lights aim at the console's Follow Target object, or rest at their own pan and tilt.

## Settings panel and bloom

**Setup > Settings panel** adds a board where every visitor sets the lights for themselves: brightness of all lights, beams, surface light, lasers, mirror balls, fixtures and bloom, plus quality, less strobe, haze detail and lights in mirrors. Nobody else sees the change, and VRChat remembers it for the next visit. The values on the LumaPanel component are what new visitors start with. Use one panel per world.

Quality sets how small the beams are drawn before they are laid over the picture (Low a quarter of the width, Medium a third, High two fifths, Ultra half; small windows use up to half) and how many haze samples they take. Low drops the haze detail. **Ultra is extremely heavy** and meant for recording videos on your own.

**Setup > Bloom** says what is missing for bloom to show in VRChat and sets it up.

## Performance

**LumaRig Fast Haze (keep)** comes into the scene with your first fixture; Setup adds it to older scenes. It draws all beams together at a smaller size and lays them over the picture once, with clean edges around people and props. Without it, someone who stands between the lights looks through dozens of full-size layers. It works in play mode and in VRChat, in mirrors and cameras too. The Scene view keeps drawing beams one by one.

Fixtures and trusses switch to models with about half the triangles at a distance. Blinders, tubes and panels throw one combined cone instead of one per lamp, and plain beams take fewer samples where it does not show. For a dark venue, use the depth light from Setup and turn off the shadows of your sun light: a shadow-casting sun draws every fixture once more.

## From your own scripts

From your own UdonSharp script: `console.Press("Cue", 2);` or change a fixture's fields and call `fixture.Apply();`.

## Add a fixture

Open `Editor/FixtureLibrary.cs` and copy an entry. Housings live in `Editor/Housings.cs` and are built from bevelled boxes, lofts, plates and straps, plus one `Emit` per lens. The light, movement and glow follow from that. Afterwards press **Rebuild fixture models** in the Setup tab.

## How it works

- One instanced draw call per fixture type for housings and one for light, if they share a material.
- Movement, colour, audio and strobe run in the shaders. A fixture runs no Udon after Start.
- Each beam pixel solves the cone exactly, takes a few haze samples up to the scene depth, then lights the surface it hits. The light on surfaces only costs something where a beam really meets one. Change **Haze samples** on the `Luma Beam` material to trade quality for speed.
- The cost is overdraw: many wide floods facing the player are the expensive case.

## Limits

- PC only. Quest has no depth texture, so it needs separate shaders.
- Avatars are lit in screen space: the beam tints and brightens what is already on screen. Avatars with transparent shaders that write no depth are not lit.
- Nothing casts a shadow inside the beams except walls, floors and props that were measured in the editor.
- No DMX yet.

The logo's lettering is based on Saira Black (SIL Open Font License).
