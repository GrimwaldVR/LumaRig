# Contributing

## Report a problem

Use the [bug form](../../issues/new/choose). A screenshot or short video helps more than a long description. For errors in VRChat, include the red text from the log.

## Change something

1. Fork the repo and clone it.
2. Make a VRChat Worlds project and place `Packages/com.lumarig.stage` in its `Packages` folder.
3. Test in Unity **and** with Build & Test in VRChat. Udon is stricter than Unity: code that runs in the editor can still fail there.
4. Open a pull request that says what changed and how you tested it.

A new fixture is a good first contribution. The manual explains [how to add one](Packages/com.lumarig.stage/README.md#add-a-fixture).

Real stage lights are the best reference, and many LumaRig fixtures are modelled after real ones. Two rules keep that safe:

- **No brands.** Leave out logos, maker names and model names, and give the fixture a plain name of its own.
- **Build it yourself.** Use photos as reference, but do not import 3D models, textures or manuals from manufacturers or other creators.

By contributing you agree that your work is released under LumaRig's [license](LICENSE).

## Make a release (maintainer)

1. Raise the version in `Packages/com.lumarig.stage/package.json` and add it to `CHANGELOG.md`.
2. Push it, then press the button on GitHub: **Actions > Release > Run workflow**. It makes the release and updates the Creator Companion page.

GitHub then builds the zip, publishes the release and updates the Creator Companion page.

**Beta versions:** a version with a dash, such as `0.8.5-beta`, becomes a pre-release. People only see it in the Creator Companion after turning on **Settings > Packages > Show Pre-Release Packages**.

## Change the wiki

The pages live in the [wiki](wiki) folder, so changes to them can be reviewed like code. **Actions > Wiki > Run workflow** copies them to the [Wiki tab](../../wiki). Edits made in the tab itself are replaced the next time.
