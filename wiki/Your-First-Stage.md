There are two ways to start: from a finished venue, or from an empty scene.

## The quick way: a finished venue

1. Open **Tools > LumaRig > Demos**.
2. Leave **Build in a new scene, ready to upload** ticked.
3. Pick a venue and press **Build**.
4. Press **Play**, or turn on **Always Refresh** in the effects menu of the Scene view. Otherwise nothing moves.

| Venue | Good for learning |
|---|---|
| **Festival** | Most kinds of lights at once |
| **Club** | A ring as the centerpiece, side lights that follow the screen |
| **Warehouse** | One truss repeated eight times, with a beat that runs down the hall |
| **Arena** | Three arches, moving trusses, lasers, follow spots, the big desk |
| **Theater** | Warm and cool front light, back light, a lit backdrop |
| **Light showcase** | Every light with its name, and keys to try it |

The signs in front of the stage explain why each light hangs where it does. Take the venue apart and keep what you like.

| | |
|---|---|
| ![Club](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/venue-club.jpg) | ![Arena](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/venue-arena.jpg) |

## The other way: your own rig

1. **Depth light.** Open **Tools > LumaRig > Setup** and press **Generate depth light**. It is invisible, and beams need it to stop at walls.
2. **A truss.** In the **Truss** tab, pick a section and a shape, then **Add this truss**. Set its size in the Inspector and move it above your stage.
3. **Lights.** Keep the truss selected and open the **Fixtures** tab. Pick a light, choose **How many**, and press **Hang**.
4. **Bring them to life.** The new lights are still selected. Under **Spread**, set **Movement wave** and **Audio delay**, and press **Apply spread**. Now movement and beat run along the row.
5. **A desk.** In **Setup > Lighting desk**, pick a size.
6. Press **Play**.

> Every scene needs one depth light and one desk at most.

Next: [Lights](Lights), [Lighting desk](Lighting-Desk)
