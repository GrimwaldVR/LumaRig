# Moving trusses

A truss can hang on cables and rise, sink, lean and tilt, with every light on it. The same rig makes a different stage for every song.

![Truss pods above a VRChat stage in four shapes: high, V, stairs and low](images/moving-trusses.jpg)

*This page describes version 0.8.5-beta.*

## The truss console

It is separate from the [lighting desk](DESK.md), so one person can run the lights and another the trusses.

![Numbered overview of the LumaRig truss console for VRChat](images/truss-console.jpg)

| | Part | What it does |
|---|---|---|
| 1 | **Shapes** | All trusses glide into a shape and arrive together |
| 2 | **AUTO** | One shape after the other |
| 3 | **STOP** | Everything slows down and stays where it is |
| 4 | **Faders move** | Picks the truss for the faders, or all of them. It turns orange on the screen |
| 5 | **Faders** | Height, lean to the crowd or away, tilt to the side, and speed |
| 6 | **My presets** | Save the place of every truss under a number and bring it back later |
| 7 | **Screen** | Every truss, live |

<sub>Pictures on this page are preview renders made with the package's own models and shaders, not VRChat screenshots.</sub>

| Shape | |
|---|---|
| High | All at the top, leaning to the crowd |
| Low | All at the lowest point, level |
| V | The outer ones up, the middle down |
| Roof | The middle up, the outer ones down |
| Stairs | From low on the left to high on the right |
| Wave | Slowly up and down, one after the other |

## Good to know

- **Faders set a goal.** You can pull one down quickly, the truss still glides. The dashed outline on the screen shows where it is going.
- **Change your mind at any time.** A truss rolls out of its movement and into the new one.
- **Shapes and faders work together.** Press **V**, then pick truss 2 and lower only that one.
- **LEAN and TILT are level in the middle.**
- **Speed** counts from the next move on. Wave and AUTO change right away.
- **Presets are yours alone.** VRChat remembers them for each world. Recalling one moves the trusses for everyone. Light presets on the lighting desk never move a truss.
- **Everyone sees the same**, also people who join in the middle of a move.

## Hang your own

1. Select a truss and press **Hang on cables, so it can move**. It works with straight trusses, rectangles, circles and half circles. The others stand on legs.
2. On its **Moving Truss** component, set how far it may go **Down** and **Up**, and how far it may **Lean**. Blue boxes in the Scene view show both ends.
   The winches sit at the ceiling above the truss, and the truss stops below it. Without a ceiling they hang in the air, a bit above the highest point. The cables adjust by themselves when you change the truss, its way or the ceiling. The ceiling needs a collider.
   Set the size with **Width** rather than the Scale tool, so the tubes keep their real thickness.
3. Press **Tools > LumaRig > Setup > Truss console > Add**. One console moves up to eight trusses, or groups of them, counted from left to right. Trusses with the same **Group** on their Moving Truss component move together, and **Mirror** tilts one the other way.
4. Did you add or remove a truss later? Press **Connect** in Setup.

> Keep the lowest point well above people's heads. Nobody can move a truss lower than that in VRChat.

Without the console, trusses move by themselves. **Show** on the component picks how: still, a wave, or one shape after the other.

## Who may use it

Everyone, unless you tick **Restricted** on the truss console. Then only the instance owner and the people you name there can use it. The list is separate from the one of the lighting desk.

More about setting it up is in the [manual](../Packages/com.lumarig.stage/README.md#moving-trusses).
