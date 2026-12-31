LumaRig comes with 65 lights. The [picture list](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/FIXTURES.md) shows every one with its beam.

## Place lights

Open **Tools > LumaRig > Fixtures**.

- **Hang a row:** select a truss, pick a light, choose how many, press **Hang**.
- **Place one:** with no truss selected, press **Place in front of the Scene view**, or double-click a picture. Tick **Stand on floor, light up** for floor lights.
- **Hover** over a picture to see its beam.

## Groups

The desk controls lights in **groups**. Pick the group before you place a light, or select lights later, choose a group and press **Move selected lights here**. **Select this group** shows what is in it.

A good start: one group per kind of light, such as front, beams, blinders, lasers.

> In the Inspector, **Group** counts from 0. Group 0 is the first one on the desk. -1 means that only Master controls the light.

## Decoration (beta)

Some lights belong to the room, not to the show: a hallway, the bar, backstage. Tick **Decoration** on them, or before you place them in the **Fixtures** tab.

- The desk leaves them alone, also with Master, Blackout, Strobe and Haze.
- They are not on the desk's stage screen.
- To change many at once, select them, tick **Decoration** in the Fixtures tab and press **Make selected lights decoration**.

They still react to music if **Audio Amount** is above 0, and visitors can still dim them on the settings panel.

## Settings on a light

| Setting | What it does |
|---|---|
| **Color, Intensity** | Its own color and brightness. The desk works on top of them |
| **Angle, Length** | How wide the beam is and how far it reaches |
| **Softness** | 0 is a hard edge, 1 fully soft |
| **Haze** | How visible the beam is in the air |
| **Strobe** | Flashes per second. 0 is steady |
| **Pattern, Pattern Spin** | A picture inside the beam, and how fast it turns |
| **Pixel Effect** | How several lamps of one light play together |
| **Pan, Tilt** | Where it points |
| **Motion, Speed, Pan Size, Tilt Size** | How it moves, how fast and how far |
| **Phase** | Offset inside the movement. Different values make waves |
| **Band, Audio Amount, Audio Delay** | See [Music and AudioLink](Music-and-AudioLink) |
| **Color Source** | Where the color comes from: the light or desk, AudioLink, a rainbow, or the [video](Colors-from-the-Video) |
| **Housing Color, Housing Polish** | Black, white, chrome, anything |
| **Accent Color** | Second color, for lights that have one |

## Spread

Select two or more lights to get **Spread** in the Fixtures tab:

- **Movement wave** gives neighbors a different phase, so movement runs along the row.
- **Audio delay** sends the beat along the row.
- **Fan out** points them apart like a fan.

## Duo Beam Bar (beta)

![Duo Beam Bar on a stage](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/duo-beam-bar.jpg)

Five heads with a lens on both ends, glowing rings and four amber flash panels.

- **Motion: Spin** opens the heads into a turning star, **Nod** sends a wave through them, **Sweep** moves all five together.
- **Accent Color** is the color of the back beams. Black makes both ends the same.
- **Accent Intensity** is the brightness of the rings. **Ring Color** gives them a color of their own.
- **Flash Color** and **Flash Intensity** set the panels. 0 switches them off.
- For the floor, turn it upside down (Z rotation 180), so the panels still face the audience.
- Rings and panels can also be controlled [from the desk](Lighting-Desk#color).
