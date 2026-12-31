![The Pro Max lighting desk with its touch screen](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/desk-numbered.jpg)

One desk runs the whole show, and everyone sees the same. Add it under **Tools > LumaRig > Setup > Lighting desk**.

| Number | Part |
|---|---|
| 1 to 4 | Faders, names, **Select** and **On** of every group |
| 5, 6 | Page tabs and the open page |
| 7, 8 | Show keys and selection keys, always visible |
| 9 | Master, haze, speed, strobe |
| 10 to 12 | Screens: groups, your stage live, sound |

## Which desk?

| | |
|---|---|
| **Pro Max (beta)** | Touch screen with pages, bigger keys, more settings |
| **Classic** | All keys in rows |
| **Small** | 8 groups, 3.3 m wide |
| **Big** | 16 groups, 4.9 m wide |

Switch any time in Setup. Names, cues and settings stay. Desks from older versions stay Classic until you change them.

## How to work with it

1. **Select** a group.
2. Open a page and change it.
3. **Own** gives the lights back what you set in Unity. Sliders with a mark do that in the middle.

**Several groups:** press **MULTI**, then Select on each group. Faders, On keys and pages now work on all of them.

**Only a few groups on:** press **ALL OFF**, then **On** for the ones you want. Pressing ALL OFF again brings back the ones that were on before.

**FLASH** gives full light while you hold it. **STROBE** strobes while you hold it.

## The pages

### Show
![Show page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-show.jpg)

Ready-made looks for calm parts, grooves, build-ups and drops, colors for all of them, and the speed of everything that moves. **SMOOTH** lets the heads float instead of moving to the beat.

**AUTOPILOT** picks the looks by itself. See [Music and AudioLink](Music-and-AudioLink).

### Color
![Color page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-color.jpg)

Pick the part first: **Beam**, **Second color**, **Rings** or **Flash panels**. Rings and panels go up and down with the beams until you move their slider. **Own** ties them together again.

### Lasers
![Lasers page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-lasers.jpg)

One row of patterns for all lasers, and sliders for beams, width and speed. More on the [Lasers](Lasers) page.

### Move
![Move page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-move.jpg)

How moving lights move, how fast and how far. The pad points them: **TURN** swings them together, **SPOT** aims them at one place, **3D** opens a model of your stage with a ball to aim with.

### Pixels
![Pixels page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-pixels.jpg)

How several lamps of one light play together, and a strobe for this group alone.

### Sound
![Sound page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-sound.jpg)

What the group listens to. See [Music and AudioLink](Music-and-AudioLink).

### Presets
![Presets page](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/page-presets.jpg)

- **Cues** are complete looks for every group. Press the active one again to turn it off.
- **My presets:** press **SAVE**, then a number. VRChat remembers them for you, in each world. Recalling one changes the lights for everyone.
- **Follow** switches the [follower lights](Performers-and-Follow-Spots).

## Your own cues

Select the console in Unity. The lists **Cue Names**, **Cue Color A** and **B**, **Cue Motion**, **Cue Speed**, **Cue Pixels** and **Cue Strobe** belong together: the first entry of each is the first cue. Press **Rebuild fixture models** in Setup afterwards, so the keys get the new names.

## Who may use it

Everyone, unless you tick **Restricted** on the console. Then only the instance owner and the people in **Operators** can. **Less strobe** stays open to all.

The [desk guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/DESK.md) has every key in detail, also for the Classic desk.
