## From your own UdonSharp scripts

```csharp
public LumaConsole console;
public LumaTrussDesk trussConsole;
public LumaFixture fixture;

console.Press("Cue", 2);            // third cue
console.Press("Blackout", 0);       // on and off
console.LoadPreset(0);              // first preset of this player
trussConsole.Press("Shape", 1);     // 0 high, 1 V, 2 wave, 3 roof, 4 stairs, 5 low, 6 auto

fixture.color = Color.red;
fixture.Apply();                    // after changing any field
```

`Press` works on the group that is selected on the desk. `console.Press("Select", 3);` picks the fourth group, -1 all of them.

| Action | Value |
|---|---|
| Cue, CueOff, AutoCue | Number of the cue (100 to 123: the looks of the Show page, column by column), 0, seconds between cues |
| Select, Toggle | Group, from 0 |
| Color | Palette entry, -1 own, 101 video, 102 rainbow, 103 music |
| Motion | -1 own, 0 still, 1 sweep, 2 nod, 3 circle, 4 eight, 5 ballyhoo, 6 snap, 7 spin, 8 bounce, 9 follow |
| Pixels | 0 own, 1 chase, 2 wave, 3 sparkle, 4 center, 5 meter, 6 ripple |
| Laser | 0 own, 1 fan, 2 tunnel, 3 wave, 4 cross, 5 burst, 6 web, 7 sheet, 8 all |
| Blackout, AllOff, Clear, Follow | 0 |
| Strobe | Flashes per second. Lasts until the player who called it lets go of the use button, so for a lasting strobe call `console.SetFader(11, 0.4f, true);` (1 = 20 a second) |
| Pilot | 0, on and off |
| Music | 1 EDM, 2 band, 3 orchestra. The same again: by itself |
| Rate | 0 half, 1 normal, 2 double speed |
| Smooth | 0, on and off |

A desk that is **Restricted** ignores calls from players who may not use it.

## Add a light of your own

Open `Editor/FixtureLibrary.cs` and copy an entry. Housings are in `Editor/Housings.cs`, built from boxes, lofts, plates and straps, plus one `Emit` per lens. Press **Rebuild fixture models** afterwards.

How to send it in is in the [contributing guide](https://github.com/GrimwaldVR/LumaRig/blob/main/CONTRIBUTING.md).

## How it works

- Movement, color, sound and strobe run in the shaders. A light runs no Udon after it has started.
- One draw call per kind of light for the housings and one for the beams.
- Each beam pixel solves the cone exactly and takes a few haze samples up to the depth of the scene.
- All beams are drawn together at a smaller size and laid over the picture once.
