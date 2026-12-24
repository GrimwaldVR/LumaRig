# The lighting desk

One desk runs the whole show. Everyone in the instance sees the same state, and people who join late catch up. Every key and fader works in VR and on desktop.

**Try it now:** [LumaRig - Arena Demo Stage](https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230) in VRChat has the big desk with sixteen groups. PC only.

*This page describes version 0.8.4.*

![Numbered overview of the LumaRig lighting desk for VRChat](images/desk-numbered.jpg)

| | Part | What it does |
|---|---|---|
| 1 | **Group faders** | Brightness of each group. Hold and move: in VR your hand moves the cap, on desktop your view does |
| 2 | **Group names** | Click a name to type a new one, such as "Blinders". Everyone sees it |
| 3 | **Select** | Picks the group that colour, motion, pixels, speed and Clear work on |
| 4 | **On** | Switches a group off and on. The fader keeps its place |
| 5 | **Cues** | Seven complete looks, one press each. Press the active one again to turn it off |
| 6 | **Colour** | Eight colours, the lights' own colour, or the colours of the video |
| 7 | **Motion** | How moving lights move |
| 8 | **Pixels** | How the lamps of bars, blinders and pixel lights play together |
| 9 | **Show keys** | Blackout, strobe, auto cue, all groups, clear, less strobe |
| 10 | **Follower lights** | Shows who the follow spots are on. **Follow** switches them off and on |
| 11 | **Colour sheet** | Any colour you like. Hold and move to pick |
| 12 | **My presets** | Save the whole desk under a number and bring it back later |
| 13 | **Master faders** | Master, haze, speed and strobe |
| 14 | **Groups screen** | Level, colour, motion and pixel effect of every group |
| 15 | **Stage screen** | Your own rig, live. Press it to swap the view |
| 16 | **Sound screen** | What the lights hear: four bands of the music |

<sub>Pictures on this page are preview renders made with the package's own models and shaders, not VRChat screenshots.</sub>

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

- **Plan** (left): every light is a dot where it hangs, in its real colour, with a pointer that moves along with it. Lights that are off stay visible in grey.
- **Show** (right): full, glowing beams, light on the floor and the video picture.
- **Press the screen** to swap the two. Only you see the change.
- The lights of the group you selected get an **orange ring**. In the plan they also show their whole beams and where they land, while all other lights step back.
- The people the follow spots are on appear as small figures.
- The active cue or preset, blackout and strobe are named at the top. The bottom line shows the group you work on, master, haze and strobe.

## Changing a group

1. Press **Select** below a group, or **ALL GROUPS**. The group gets an orange frame on the screens.
2. Pick a colour, a motion or a pixel effect. **Own** gives the lights back what they were set to in Unity.
3. Set how fast it moves with the **Speed** fader.

**Clear** puts the selected group back to its own look, at full level.

| Motion | |
|---|---|
| Still | Holds its position |
| Sweep, Nod | Side to side, up and down |
| Circle, Eight | Round, or in a figure of eight |
| Ballyhoo | Wanders all over, every light on its own path |
| Snap | Jumps to a new position, holds, jumps again |
| Bounce | Moves with the music |
| Follow | Aims at the people on stage |

| Pixels | |
|---|---|
| Chase, Wave | One lamp after the other, or soft waves |
| Sparkle | Random lamps |
| Centre | From the middle outwards |
| Meter | A level meter for the music |
| Ripple | The beat runs from the middle to the ends |

## Cues

Warm, Ocean, Fire, Neon, Drop, Calm and Screen come with the desk. A cue sets colour, motion, speed and pixels of every group; the faders stay where they are. Odd and even groups get different colours, so a look has two tones.

- The key of the active cue **pulses**, so nobody wonders why the lights changed. Press it again and the lights get their own look back.
- **Auto cue** moves on to the next cue every 12 seconds.
- **Screen** takes the colours from the video.
- Names, colours, motion and speed of all cues can be changed on the LumaConsole component in Unity.

## Your own presets

1. Set the desk the way you like it.
2. Press **SAVE**. It blinks, and so do the numbers.
3. Press a number from **1** to **5** within eight seconds. A look that was already there is replaced. Press **SAVE** again to cancel.

Press the number later to bring the look back, for everyone in the instance.

- The number that is running is bright, saved ones glow softly, empty ones are dark.
- A preset keeps the faders, colours, motion, speed, pixels and On keys of all groups, plus master, haze, strobe and Follow. Group names are not part of it.
- As soon as anyone changes something on the desk, the number is no longer shown as running. Press it again to go back to the saved look.
- Presets are yours alone: VRChat remembers them for you, for each world. Other people have their own five.
- Recalling a preset stops auto cue and blackout.

## Masters and show keys

| | |
|---|---|
| **Master** | Brightness of all lights |
| **Haze** | How much of the beams you see in the air, from none to double |
| **Speed** | Tempo of the selected group, up to three times |
| **Strobe** | Flashes per second, up to 20 |
| **Blackout** | Everything off. Press it again, move the master or start a cue to come back |
| **STROBE** key | Eight flashes per second, on and off |
| **Less strobe (me)** | Calms all flashing, for yourself only |

> Strobes can trigger seizures in people with photosensitive epilepsy. Warn your visitors and keep **Less strobe** easy to reach.

## Lights that follow people

Mark your stage in Unity with **Setup > Stage area**. Whoever stands in it is followed by the follow spots, and by every group set to **Follow**. With several people on stage the groups share them out.

- The field at the top shows who the lights are on. **Follow** switches follower lights off.
- A **performer button** on stage brings all of these lights to one person, for a solo.
- To ignore guests who jump on stage, enter the names of your performers on the console.

## Colours from the video

**Video** in the colour row makes a group follow whatever plays on the screen: every light takes the colour of the spot nearest to it. It works with VizVid, VideoTXL and ProTV, and with other players through their screen object.

## Who may use it

Everyone, unless you tick **Restricted** on the console. Then only the instance owner and the people you name can use it. **Less strobe** and the view of the stage screen stay open to all.

## Settings for every visitor

![Personal settings panel](images/panel.jpg)

A separate board lets each visitor set brightness, quality, bloom, strobe and more for themselves. Nobody else sees the change, and VRChat remembers it for the next visit. High is fine for playing, Medium or Low help in a full instance. **Ultra is extremely heavy** and only meant for recording.

## Tips for VR

- Stand within about a metre and lean in: only the rear half of the desk is solid.
- Point and click to press a key. Hold the trigger to move a fader or pick a colour. Keys work from up to about four metres.

Trusses that move have [a console of their own](TRUSSES.md).

More about setting it up is in the [manual](../Packages/com.lumarig.stage/README.md#the-desk).
