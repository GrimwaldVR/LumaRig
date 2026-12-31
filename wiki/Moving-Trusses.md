![Truss pods above a stage in four shapes: high, V, stairs and low](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/moving-trusses.jpg)

**(beta)** A truss can hang on cables and rise, sink, lean and tilt with all its lights.

## Make a truss move

1. Select a straight truss, rectangle, circle or half circle.
2. In the Inspector, press **Hang on cables, so it can move**.
3. On the **Moving Truss** component, set how far it may go **Down** and **Up**, and how far it may **Lean**. Blue boxes in the Scene view show both ends.

The winches sit at the ceiling above the truss. Without a ceiling they hang in the air, a bit above the highest point. The ceiling needs a collider.

> Keep the lowest point well above people's heads. Nobody can move a truss lower than that in VRChat.

## The truss console

![Truss console](https://raw.githubusercontent.com/GrimwaldVR/LumaRig/main/docs/images/truss-console.jpg)

**Setup > Truss console > Add** gives you a console for up to eight trusses or groups of trusses, separate from the lighting desk. It has six shapes, AUTO, STOP, faders for height, lean, tilt and speed, and five presets for every player.

More than eight, or two that should move as one? Give them the same **Group** on their Moving Truss component. **Mirror** tilts one the other way, like a pair of wings.

Did you add or remove a truss later? Press **Connect** in Setup.

Without the console, trusses move by themselves. **Show** on the component picks how.

Every key is explained in the [truss guide](https://github.com/GrimwaldVR/LumaRig/blob/main/docs/TRUSSES.md).
