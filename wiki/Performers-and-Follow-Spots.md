## Mark your stage

**Setup > Stage area > Add** places a box. Move and scale it to cover your stage. Lights that follow aim at whoever is inside.

- **Follow Spot** lights always follow.
- Other moving lights do when their group is set to **Follow** on the desk.
- With several people on stage, the groups share them out.
- With nobody on stage, lights aim at the console's **Follow Target**, or glide back to where they point.
- **Follow Glide** on the console is the time they take to glide to another person or back.

## Performer console

**(beta)** A console for backstage or a green room. Add it with **Setup > Performer console**.

![Performer console](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/performer-console.jpg)

| Part | What it does |
|---|---|
| **FOLLOW ME** | The spots follow you on stage, shared with the others. This is the normal setting |
| **ONLY ME** | All follower lights on you, for a solo |
| **NO SPOT** | No light follows you. Good for crew and shy drummers |
| **Color, SPOTS** | Color and brightness of the follow spots. Everyone sees it, and the lighting desk moves along |
| **LESS GLARE** | How much lights that shine into your eyes are softened. Only you see it, and VRChat remembers it |
| **Less strobe** | Soft pulses in place of strobes, only for you |
| **READY, WAIT, 5 MINUTES, HELP** | A signal to the lighting desk, with your name. Press again to take it back |

- Color and brightness work on follow spots that are in a group.
- You can write your own **Signals** in the Inspector, with their own **Signal Minutes** and **Signal Colors**. Press **Update models** afterwards.
- Tick **Restricted** to allow the spot keys and signals only for operators and the names under **Performers** on the lighting desk.
- Did you change the groups of your follow spots, or the lighting desk? Press **Connect** in Setup.

### What the operator sees

![Call sign on the lighting desk](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/call-sign.jpg)

1. The sign below the middle screen and the light strips of the desk flash in the color of the signal. The sign says who it is and how long ago it was sent.
2. The operator presses the sign. It stops flashing, and the performer reads that the desk has seen it.
3. **5 MINUTES** stays on the sign and counts down. When the time is up it flashes again for 20 seconds.

Up to four performers can send a signal at the same time.

## Performer button

**Setup > Performer button** adds a stand for the stage. Whoever presses it gets every following light, for a solo. Pressing again gives the light back.

## Performers are not blinded

**(beta)** Lights that shine into the eyes of someone on stage are softened, but only in that person's own view.

![What a performer sees: before and now](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/performer-view.jpg)

- It works for everyone in the stage area and for whoever has the performer button.
- The audience, photos and the stream camera still get the full light.
- Performers set how much with **LESS GLARE** on the performer console. **Soften On Stage** on the lighting desk is what everyone starts with; 0 switches it off.
- Anyone can press **Less glare** on the [settings panel](Settings-Panel-and-Bloom) to have it everywhere.

## Only certain people

Guests jump on stage? Write the VRChat names of your performers into **Performers** on the console. Everyone else is ignored.

## Switch it off

**FOLLOW** on the desk switches all of it: follow spots go dark, other lights stop tracking.
