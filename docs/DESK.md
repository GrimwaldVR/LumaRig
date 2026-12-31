# The lighting desk

One desk runs the whole show. Everyone in the instance sees the same state, and people who join late catch up. Every key and fader works in VR and on desktop.

**Try it now:** [LumaRig - Arena Demo Stage](https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230) in VRChat has the big desk with sixteen groups. PC only.

*This page describes version 0.8.5-beta.3.*

![Numbered overview of the LumaRig lighting desk Pro Max for VRChat](images/desk-numbered.jpg)

| | Part | What it does |
|---|---|---|
| 1 | **Group faders** | Brightness of each group. Hold and move: in VR your hand moves the cap, on desktop your view does |
| 2 | **Group names** | Click a name to type a new one, such as "Blinders". Everyone sees it |
| 3 | **Select** | Picks the group that the touch screen, Speed and Clear work on |
| 4 | **On** | Switches a group off and on. The fader keeps its place |
| 5 | **Page tabs** | Open one of the seven pages. Which page is open is up to each person |
| 6 | **The page** | Keys and sliders for the selected group. All pages are [explained below](#the-pages) |
| 7 | **Show keys** | BLACKOUT, ALL OFF, STROBE, FLASH |
| 8 | **Selection keys** | ALL GROUPS, MULTI, Clear, and Less strobe for yourself |
| 9 | **Master faders** | Master, haze, speed and strobe |
| 10 | **Groups screen** | Level, color, motion and pixel effect of every group |
| 11 | **Stage screen** | Your own rig, live. Press it to swap the view |
| 12 | **Sound screen** | What the lights hear: four bands of the music |

<sub>Pictures on this page are preview renders made with the package's own models and shaders, not VRChat screenshots.</sub>

## Pro Max or Classic

| | Pro Max | Classic |
|---|---|---|
| Layout | Touch screen with seven pages | All keys in rows |
| Bigger keys, more settings | Yes | |
| Everything at a glance | | Yes |
| MULTI, ALL OFF, FLASH, sliders, colors for rings and second beams | Yes | |

Choose in Unity under **Tools > LumaRig > Setup > Lighting desk**. Names, cues and settings stay when you switch. The keys of the Classic desk are [at the end of this page](#the-classic-desk).

## Two sizes

![Big lighting desk with a fader wing](images/console-big.jpg)

| | Small | Big |
|---|---|---|
| Groups | 8 | 16 |
| Width | 3.3 m | 4.9 m |
| Screens | Groups, stage, sound | One more, for groups 1 to 8 |
| Good for | Clubs, small stages | Arenas, festivals |

Pick the size in Unity under **Tools > LumaRig > Setup > Lighting desk**. Switching keeps names, cues and settings.

## The stage screen

![The two views of the stage screen: plan and show](images/desk-stage-views.jpg)

The middle screen draws the rig of the world it stands in. Nothing has to be set up: it reads the positions of your lights, trusses, stage and video wall.

- **Plan** (left): every light is a dot where it hangs, in its real color, with a pointer that moves along with it. Lights that are off stay visible in gray.
- **Show** (right): full, glowing beams, light on the floor and the video picture.
- **Press the screen** to swap the two. Only you see the change.
- The lights of the group you selected get an **orange ring**. In the plan they also show their whole beams and where they land, while all other lights step back.
- The people the follow spots are on appear as small figures.
- The active cue or preset, blackout and strobe are named at the top. The bottom line shows the group you work on, master, haze and strobe.

## Changing a group

1. Press **Select** below a group, or **ALL GROUPS**. The group gets an orange frame on the screens.
2. Open a page and change what you like. **Own** gives the lights back what they were set to in Unity. Sliders with a mark do that in the **middle**.
3. Set how fast it moves with the **Speed** fader.

**Clear** puts the selected group back to its own look, at full level.

### Several groups at once

![Three groups picked with MULTI](images/desk-multi.jpg)

1. Press **MULTI**. It stays lit.
2. Press **Select** on every group you want. Pressing one again takes it out.
3. The pages, one fader, one On key and FLASH now work on all of them. When you move a fader, all picked groups go to the same level.

Example, only groups 2, 5 and 7: **ALL OFF**, **MULTI**, Select 2, 5 and 7, then **On** once.

## The pages

| | |
|---|---|
| ![Color page](images/page-color.jpg) | ![Lasers page](images/page-lasers.jpg) |
| ![Move page](images/page-move.jpg) | ![Pixels page](images/page-pixels.jpg) |
| ![Sound page](images/page-sound.jpg) | ![Presets page](images/page-presets.jpg) |

### Show

![Show page](images/page-show.jpg)

**Looks.** Four columns, from left to right as a song goes: calm, groove, build and drop. Each look sets brightness, color, movement and effects of every group, and knows what kind of light hangs there. Light on faces, such as follow spots, stays as it is. Changes fade; a drop comes at once.

**Colors for all looks.** Pick one and every look uses it. Press it again and each look has its own colors.

**Speed**

| Key | |
|---|---|
| **HALF, NORMAL, DOUBLE** | How fast heads, pixel effects, lasers and changes are, for everyone |
| **SMOOTH** | Heads float in their own time instead of moving to the beat. Works together with the other three |

**AUTOPILOT** listens to the music and picks the looks. It needs AudioLink.

- It finds the beats per minute in about 5 to 20 seconds, and the desk shows them. A full round of the heads then takes about 4 beats in a drop and 8 in a groove, and looks change on the beat.
- Every bass hit brings the lit groups to full. In between, a wave of light runs through the rig.
- **EDM, BAND, ORCHESTRA:** the half lit key is what it hears. Press one to choose it yourself, press it again to let it find out. A quiet opening can sound like an orchestra until the beat comes in, so choose before the song starts if you know it.
- A look you pick by hand stays for 40 seconds.
- **NEXT LOOK** takes another one of the same column.

### Color

First pick **which part**, then its color and brightness.

| Part | Lights that have it |
|---|---|
| **Beam** | All |
| **Second color** | Duo Beam Bar (the back beams), Laser Bloom, Laser Star, Honeycomb blinders, Color Strobe |
| **Rings** | Duo Beam Bar |
| **Flash panels** | Duo Beam Bar |

Rings and flash panels normally go up and down with the beams. Move their slider and they get a level of their own, so the rings can stay on while the beams are off. **Own** ties them to the beams again.

**Video** takes the colors from the screen, **Rainbow** drifts through all of them, and **Music** uses the colors of AudioLink's theme.

### Lasers

| Key | Lasers | Laser Bloom | Laser Star |
|---|---|---|---|
| Fan | Flat fan | Petals | Fans |
| Tunnel | Cone of beams | Tunnel | Cage |
| Wave | Rippling fan | Vortex | Wild |
| Cross | Two crossed fans | Cross | Cross |
| Burst | Random beams | Crown | Crown |
| Web | Grid | Web | Polygons |
| Sheet | Liquid sky | its own | its own |
| All | One after the other | All, flowing into each other | All |

The Laser Bar always keeps its parallel beams. Below the keys are sliders for the number of beams, their width and the speed of the pattern.

### Move

| Motion | |
|---|---|
| Still | Holds its position |
| Sweep, Nod | Side to side, up and down |
| Circle, Eight | Round, or in a figure of eight |
| Ballyhoo | Wanders all over, every light on its own path |
| Snap | Jumps to a new position, holds, jumps again |
| Spin | Turns round and round |
| Bounce | Moves with the music |
| Follow | Aims at the people on stage |

**The pad**

| Key | |
|---|---|
| **TURN** | The pad swings all picked lights together, and they keep their movement |
| **SPOT** | They all point at one place on the stage |
| **3D** | A see-through model of your stage rises from the desk. Put the ball where the lights should point. Only you see the model |
| **CENTER** | Back to where they point by themselves |

### Pixels

How the lamps of bars, blinders and pixel lights play together.

| Pixels | |
|---|---|
| Chase, Wave | One lamp after the other, or soft waves |
| Sparkle | Random lamps |
| Center | From the middle outwards |
| Meter | A level meter for the music |
| Ripple | The beat runs from the middle to the ends |

This page also has a **strobe for this group** alone.

### Sound

- **Listens to:** bass, low mids, high mids or treble.
- **How strongly it reacts:** left is steady light, right is lit by the music only.
- **Runs from light to light:** sends the beat along the group. The lights need different **Phase** values for this, which **Spread** in the Fixtures tab sets for you.

### Presets

Cues, auto cue, your own presets and the follower lights. More about them below.

## Cues

Warm, Ocean, Fire, Neon, Drop, Calm and Screen come with the desk. A cue sets color, motion, speed and pixels of every group; the faders stay where they are. Odd and even groups get different colors, so a look has two tones.

- The key of the active cue **pulses**, so nobody wonders why the lights changed. Press it again and the lights get their own look back.
- **Auto cue** moves on to the next cue every 12 seconds.
- **Screen** takes the colors from the video.
- Names, colors, motion and speed of all cues can be changed on the LumaConsole component in Unity.

## Your own presets

1. Set the desk the way you like it.
2. Press **SAVE**. It blinks, and so do the numbers.
3. Press a number from **1** to **5** within eight seconds. A look that was already there is replaced. Press **SAVE** again to cancel.

Press the number later to bring the look back, for everyone in the instance.

- The number that is running is bright, saved ones glow softly, empty ones are dark.
- A preset keeps the faders, On keys and everything from the pages, for all groups, plus master, haze, strobe and Follow. Group names are not part of it.
- As soon as anyone changes something on the desk, the number is no longer shown as running. Press it again to go back to the saved look.
- Presets are yours alone: VRChat remembers them for you, for each world. Other people have their own five.
- Recalling a preset stops auto cue and blackout.

## Masters and show keys

| | |
|---|---|
| **Master** | Brightness of all lights |
| **Haze** | How much of the beams you see in the air, from none to double |
| **Speed** | Tempo of the selected groups, up to three times |
| **Strobe** | Flashes per second, up to 20 |
| **Blackout** | Everything off. Press it again, move the master or start a cue to come back |
| **ALL OFF** | Every group off. The faders stay. Press it again to bring back the groups that were on |
| **FLASH** | Full light for the selected groups while you hold it, also during a blackout |
| **STROBE** key | Eight flashes per second while you hold it. For a strobe that stays on, use the fader |
| **Less strobe (me)** | Turns strobes into soft pulses in time with the desk, fewer than three a second. For yourself only |

> Strobes can trigger seizures in people with photosensitive epilepsy. Warn your visitors and keep **Less strobe** easy to reach.

## Lights that follow people

The small screen next to the LumaRig lettering is a **clock** with your own local time. Press it to change between 24 and 12 hours; only you see the change.

Performers can have [a console of their own](https://github.com/GrimwaldVR/LumaRig/wiki/Performers-and-Follow-Spots#performer-console) backstage. Their signals, such as READY, flash on a sign below the middle screen until somebody presses it.

Mark your stage in Unity with **Setup > Stage area**. Whoever stands in it is followed by the follow spots, and by every group set to **Follow**. With several people on stage the groups share them out.

- The field on the Presets page shows who the lights are on. **Follow** switches follower lights off.
- A **performer button** on stage brings all of these lights to one person, for a solo.
- To ignore guests who jump on stage, enter the names of your performers on the console.

## Colors from the video

**Video** on the Color page makes a group follow whatever plays on the screen: every light takes the color of the spot nearest to it. It works with VizVid, VideoTXL and ProTV, and with other players through their screen object.

## Who may use it

Everyone, unless you tick **Restricted** on the console. Then only the instance owner and the people you name can use it. **Less strobe** and the view of the stage screen stay open to all.

## Settings for every visitor

![Personal settings panel](images/panel.jpg)

A separate board lets each visitor set brightness, quality, bloom, strobe and more for themselves. Nobody else sees the change, and VRChat remembers it for the next visit. High is fine for playing, Medium or Low help in a full instance. **Ultra is extremely heavy** and only meant for recording.

## Tips for VR

- Stand within about a meter and lean in: only the rear half of the desk is solid.
- Point and click to press a key. Hold the trigger to move a fader or pick a color. Keys work from up to about four meters.

## The Classic desk

![Numbered overview of the Classic desk](images/desk-classic-numbered.jpg)

| | Part | What it does |
|---|---|---|
| 1 | **Group faders** | Brightness of each group |
| 2 | **Group names** | Click a name to type a new one |
| 3 | **Select** | Picks the group that the keys work on |
| 4 | **On** | Switches a group off and on |
| 5 | **Cues** | Seven complete looks. Press the active one again to turn it off |
| 6 | **Color** | Eight colors, the lights' own color, or the colors of the video |
| 7 | **Motion** | How moving lights move |
| 8 | **Pixels** | How the lamps of bars and blinders play together |
| 9 | **Lasers** | The pattern of all lasers in the group |
| 10 | **Show keys** | Blackout, strobe, auto cue, all groups, clear, less strobe |
| 11 | **Follower lights** | Who the follow spots are on, and the key to switch them |
| 12 | **Color sheet** | Any color you like. Hold and move to pick |
| 13 | **My presets** | Save the whole desk under a number |
| 14 | **Master faders** | Master, haze, speed and strobe |
| 15-17 | **Screens** | Groups, stage and sound |

Trusses that move have [a console of their own](TRUSSES.md).

More about setting it up is in the [manual](../Packages/com.lumarig.stage/README.md#the-desk).
