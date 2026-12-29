## What you need

- A VRChat **Worlds** project made with the Creator Companion
- Unity 2022.3.22f1
- VRChat SDK 3.8.1 or newer
- A PC world. Quest and mobile are not supported.

## Install

1. Open the [LumaRig page](https://grimwaldvr.github.io/LumaRig/) and press **Add to VCC**.
2. In the Creator Companion, open **Manage Project** for your world.
3. Add **LumaRig Stage Lighting**.
4. Open the project in Unity. If it asks to import **TextMeshPro Essentials**, accept. The desk needs it for its labels.
5. You now have a menu **Tools > LumaRig**.

**Nothing happens when you press Add to VCC?** In the Creator Companion, open **Settings > Packages**, and add this address:

```
https://grimwaldvr.github.io/LumaRig/index.json
```

## Get the beta

Beta versions are hidden until you ask for them.

1. In the Creator Companion, open **Settings > Packages** and turn on **Show Pre-Release Packages**.
2. Go back to your project and pick the version that ends in **-beta**.

Make a backup of your project first. To go back, pick an older version in the same list. Desks and lights that only exist in the beta will not work there.

## Without the Creator Companion

Download the zip from [Releases](https://github.com/GrimwaldVR/LumaRig/releases) and unzip it into `Packages/com.lumarig.stage` in your project.

## Useful extras

| Package | What for |
|---|---|
| **AudioLink** | Lights react to the music. See [Music and AudioLink](Music-and-AudioLink) |
| **VizVid** or another video player | Plays videos, and lights can take their colors. See [Colors from the video](Colors-from-the-Video) |

Next: [Your first stage](Your-First-Stage)
