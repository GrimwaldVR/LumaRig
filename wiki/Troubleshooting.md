## Nothing moves in the Scene view
Turn on **Always Refresh** in the effects menu of the Scene view, or press Play.

## Beams go through walls
- No depth light in the scene: **Setup > Generate depth light**.
- You moved walls: **Setup > Measure walls again**.
- The wall is transparent, has a Rigidbody or is on the TransparentFX layer. Those do not block light.

## Lights are dark
- The group is off or its fader is down. Look at **ALL OFF**, **BLACKOUT** and **Master**: keys that keep the lights dark pulse slowly.
- The light only reacts to music and none is playing. Set **Audio Amount** to 0 to check.
- A video plays that shows black, and the group follows the **Video**.

## Lights do not react to the music
- AudioLink needs to hear your player. Its own panel shows whether it does.
- Press **Level the sound** in Setup.

## The autopilot does the wrong thing
- It shows no BPM: AudioLink hears nothing, or the music has no clear beat.
- It is too quiet or too wild for the song: press **EDM**, **BAND** or **ORCHESTRA** yourself.
- Looks light the wrong lamps: press **Update models**, and keep one kind of light in each group.

## Follow spots are dark
**FOLLOW** on the desk is off, or nobody is in the stage area.

## Labels on the desk are missing
Import TextMeshPro Essentials: **Window > TextMeshPro > Import TMP Essential Resources**. Then press **Rebuild fixture models** in Setup.

## New keys do not appear after an update
Press **Setup > Update models**, save the scene and upload again.

## It is slow
See [Performance](Performance). Check **Fast haze** first.

## It looks wrong on Quest
Quest and mobile are not supported. They have no depth texture, which the beams rely on.

## Something else
[Report it](https://github.com/GrimwaldVR/LumaRig/issues/new/choose) with a screenshot, your LumaRig version, and red text from the Unity Console or the VRChat log if there is any.
