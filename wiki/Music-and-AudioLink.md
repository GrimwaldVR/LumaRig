## Set it up

1. Add **AudioLink** in the Creator Companion.
2. Put its prefab into the scene and connect it to your video player, as AudioLink explains.
3. In **Tools > LumaRig > Setup**, press **Level the sound**. Quiet and loud videos then drive the lights equally.

Leave **Autogain** on in the AudioLink panel. Without AudioLink, lights pulse at a stand-in 120 BPM.

## On a light

| Setting | |
|---|---|
| **Band** | Bass, low mids, high mids or treble |
| **Audio Amount** | 0 is steady light, 1 is lit by the music only |
| **Audio Delay** | Reacts later. Rising values along a truss send the beat across it. **Spread** sets this for you |

## On the desk (beta)

The **Sound** page of the Pro Max does the same for a whole group, while the world runs. **Runs from light to light** needs different **Phase** values on the lights, which **Spread > Movement wave** sets.

**Good starting points**

- Blinders and strobes: bass, amount 1
- Beams and spots: low mids, amount 0.5
- Lasers: high mids, amount 0.5
- Front light and washes: amount 0, so people stay visible
