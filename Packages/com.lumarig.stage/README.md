![LumaRig](Documentation~/logo.png)

# LumaRig Stage Lighting

Free volumetric stage lights, lasers, trusses and a synced lighting desk for VRChat worlds.
Public worlds that use it must credit **LumaRig by Grimwald**. LumaRig itself may not be sold. See `LICENSE.md`.
Version 0.8.5-beta.3, for PC worlds on Unity 2022.3.22f1.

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

Each fixture has a band, an amount and a delay, and can take its color from the AudioLink theme or ColorChord.
Without AudioLink in the scene, fixtures pulse at a stand-in 120 BPM. Set **Audio Amount** to 0 for steady light.

**Setup > Automatic sound level** makes quiet and loud videos drive the lights equally. AudioLink levels the sound by itself, but gives up on videos below about 10% volume; the button lowers that limit to about 1% (its **Autogain Derate**, from 0.1 to 0.005). After a very loud video, a very quiet one takes some ten seconds to catch up. Leave **Autogain** on in the AudioLink panel.

## Colors from the video screen

Lights can take their colors from the video that is playing. A light on the left reads the left of the picture, a light up high the top.

1. **Setup > Video colors > Add.** Until a video plays, lights follow a moving test picture. Untick **Demo Picture** on the object if you want their own colors instead.
2. Add a video player. **VizVid** is a good free one; Setup then shows a button that makes it share its picture.
3. Choose which lights follow: press **Video** on the desk, or set **Color Source** on a fixture to **Video Where It Hangs** or **Video Whole Picture**.

| Video player | What to do |
|---|---|
| VizVid | Press **Share the picture** in Setup |
| VideoTXL | Turn on **Set Global VideoTex** on its Screen Manager |
| ProTV 3 | Turn on **Global Video Texture** on its TVManager |
| Others | Drag the object that shows the video into **Screen** on the Video Colors object |

**Vivid** makes pale videos stronger, **Smoothing** slows changes down, and **Follow Brightness** sets how much dark scenes dim the lights. **Fill Dark** keeps lights on that sit at black bars or dark edges of the video: they show the color of the whole picture. After adding lights, press **Spread the picture over all lights**. If your audience does not look along +Z, turn the box so that its right side is the audience's right.

**Add LED video wall** in Setup places a screen that shows the same picture.

## Demo venues

| Venue | What it shows |
|---|---|
| Festival | Roof, towers, crowd lights, and most fixture types at once |
| Club | A ring as the centerpiece, trusses at 45 degrees, lines in the ceiling, side lights that follow the screen |
| Warehouse | One truss repeated eight times, with delays that send the beat down the hall |
| Arena | Three arches, pods that move on cables, lasers, key light, follow spots, a runway to a second stage, and the big desk with sixteen groups |
| Theater | Warm and cool front light, back light, side light, a lit backdrop. No music reaction |
| Light showcase | Every fixture with its name, and keys to try its brightness and color |

The four new ones have signs that explain the lights. The numbers up at the lights are their groups on the desk.

## Credit

**Setup > Credit tile** hangs a tile with the logo on the wall you look at, or puts it on feet when there is no wall. VRChat worlds cannot open web pages, so it has a QR code to scan and the address of the project page in a field that visitors can click and copy. It is one way to give the credit that public worlds need; the desk counts as well.

## Blacklight and neon paint

The **Blacklight Bar** gives hardly any light of its own, but everything painted with the **LumaRig/Neon Paint** shader glows in it. Pick the Blacklight Bar in the **Fixtures** tab, select walls, props or clothes, and press **Give the selected objects neon paint**. They keep their color and picture. Paint outside the light stays dull, and dimming the bar on the desk dims the paint.

## Housings

Set **Housing Color** and **Housing Polish** per fixture: black, white, chrome, anything. **Accent Color** is the second color: the background glow of the Honeycomb blinders, the back beams of the Duo Beam Bar, every second beam of the Laser Bloom and Laser Star.
The Duo Beam Bar also has **Ring Color** and **Flash Color**. Set **Ring Group** or **Flash Group** if they should listen to a group of their own on the desk.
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

A console with live screens, in two sizes and two layouts. Pick both under **Setup > Lighting desk**; switching keeps names, cues and settings. Stand on the side with the armrest.

- **Size:** the small one is 3.3 m wide and has eight groups. The big one is 4.9 m wide and adds a fader wing, for sixteen groups.
- **Layout:** the **Pro Max** has a touch screen with seven pages (Show, Color, Lasers, Move, Pixels, Sound, Presets). The **Classic** has all keys in rows, and fewer settings. Desks from older versions stay Classic until you switch them.

What both have:

- **Faders:** hold and move. In VR your hand moves the cap, on desktop your view does.
- **Select** picks the group that everything else works on. **All groups** picks everything. **On** switches a group off and on without moving its fader. **Clear** gives fixtures their own look back.
- **Names:** click a name above the faders to type a new one. Everyone sees it.
- **Cues** set every group at once. Press the active one again to turn it off. Edit them on the LumaConsole component. Color number 101 stands for the video there.
- **My presets:** press **SAVE**, then a number from 1 to 5. VRChat remembers the presets for each player in that world. Group names are not part of a preset.
- **Follow** switches the follower lights on or off. The field beside it shows who they are on.
- **Stage screen** (the middle one): a live plan of your own rig. Press it to swap to a softer view with glowing beams; only you see the change.
- **On stage**, lights that shine into your own eyes are softened, so follow spots do not blind the performer. Only that person sees the difference; photos keep the full light. **Soften On Stage** on the console sets how much, 0 switches it off.
- **Decoration** on a light takes it off the desk: no group, Master or Blackout, and it is not on the stage screen. For hallways, bars and backstage.
- **Performer console:** **Setup > Performer console** adds one for backstage or a green room. FOLLOW ME, ONLY ME or NO SPOT, color and brightness of the follow spots, less glare for yourself, and four signals to the lighting desk. A sign below its middle screen flashes until somebody presses it; 5 MINUTES counts down. Texts, colors and minutes are in the Inspector. Tick **Restricted** on it to keep guests off the spot keys.
- **Less strobe** turns strobes into soft pulses, for the player who presses it. Please keep it reachable: flashing light can trigger seizures.

Only on the Pro Max:

- **Show page:** 24 ready-made looks for calm parts, grooves, build-ups and drops. They know which groups are washes, moving beams, lasers, strobes or pixels. Lights on faces stay as they are.
- **AUTOPILOT** listens to AudioLink, finds the tempo and picks the looks by itself. More under [Autopilot](#autopilot).
- **Speed:** HALF, NORMAL or DOUBLE for everything that moves, and **SMOOTH** for heads that float in their own time.
- **Aim pad** on the Move page: TURN swings all picked lights together, SPOT points them at one place, 3D opens a model of your stage with a ball to put where they should point.
- **STROBE** strobes while you hold it. The strobe fader is for a strobe that stays on.
- **MULTI** picks several groups, and faders, On keys and pages then work on all of them.
- **ALL OFF** switches every group off; a second press brings back the ones that were on. **FLASH** gives full light while you hold it.
- Sliders for beams, width, size and speed. Those with a mark leave the fixture as it is set when they are in the **middle**.
- Colors and levels of their own for second beams, rings and flash panels.

To sort lights into groups, select them, choose a group in the **Fixtures** tab and press **Move selected lights here**. **Select this group** shows what is in it.

Everyone sees the same state. Tick **Restricted** on the console to limit it to the instance owner and named operators.
The whole desk is one mesh and one material, and its labels are a second one. Keys, meters and screens read the show state on the GPU. The logo and "Designed by Grimwald" are cut into the model itself, so every desk carries the credit the license asks for.

## Autopilot

Needs AudioLink in the scene. Turn it on with **AUTOPILOT** on the Show page of the Pro Max desk.

- **Tempo:** it finds the beats per minute within about 5 to 20 seconds and shows them on the desk. Heads, pixel effects, lasers and strobes then turn around on the beat, and looks change on the beat.
- **Bass hits** bring every lit group to full. People with **Less strobe** see a soft pulse.
- **Kind of music:** EDM gets build-ups and drops, a band steady looks, an orchestra soft swells without hits. The half lit key shows what it hears. Press EDM, BAND or ORCHESTRA to choose it yourself, and again to let it find out. For a show with a known song, choose before it starts.
- Picking a look by hand keeps it for 40 seconds, then the autopilot goes on.
- The looks need to know what hangs in each group. Setup fills that in, so press **Update models** once in scenes made with an older version.

## Light on trusses and avatars (test)

- **Setup > Stage glow:** trusses take the color of the lamps around them, live and without real lights.
- **Setup > Light Volumes** appears when [VRC Light Volumes](https://github.com/REDSIM/VRCLightVolumes) 3.0 or newer is in the project. Avatars and materials that support it then take the light of the show. How strong is set with **Intensity** on the LumaRig Light Volume object.

## Moving trusses

Straight trusses, rectangles, circles and half circles can hang on cables and move up and down, with everything that hangs on them. They can also lean and tilt. The [truss guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/TRUSSES.md) has pictures.

1. Select the truss and press **Hang on cables, so it can move**. The winches go to the ceiling above it, or a bit above its highest point when there is none.
2. On its **Moving Truss** component, set how far it may go **Down** and **Up** from its place in the scene, and how far it may **Lean**. Blue boxes in the Scene view show both ends. Keep the lowest point well above people's heads: nobody can move it lower in VRChat.
3. **Setup > Truss console > Add** gives you a console for up to eight groups of trusses (choose the **Group** on the Moving Truss component): six shapes, AUTO, STOP, faders for height, lean, tilt and speed, and five presets for every player. Setup shows **Connect** when you add or remove a truss later.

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

Open `Editor/FixtureLibrary.cs` and copy an entry. Housings live in `Editor/Housings.cs` and are built from beveled boxes, lofts, plates and straps, plus one `Emit` per lens. The light, movement and glow follow from that. Afterwards press **Rebuild fixture models** in the Setup tab.

## How it works

- One instanced draw call per fixture type for housings and one for light, if they share a material.
- Movement, color, audio and strobe run in the shaders. A fixture runs no Udon after Start.
- Each beam pixel solves the cone exactly, takes a few haze samples up to the scene depth, then lights the surface it hits. The light on surfaces only costs something where a beam really meets one. Change **Haze samples** on the `Luma Beam` material to trade quality for speed.
- The cost is overdraw: many wide floods facing the player are the expensive case.

## Limits

- PC only. Quest has no depth texture, so it needs separate shaders.
- Avatars are lit in screen space: the beam tints and brightens what is already on screen. Avatars with transparent shaders that write no depth are not lit.
- Nothing casts a shadow inside the beams except walls, floors and props that were measured in the editor.
- No DMX yet. It is planned for 1.0.

The logo's lettering is based on Saira Black (SIL Open Font License).
