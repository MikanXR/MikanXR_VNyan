# MikanXR VNyan Plugin

A [VNyan](https://vnyan.net) plugin that mirrors a running [MikanXR](https://github.com/MikanXR/MikanXR) editor into VNyan's scene and renders the avatar back into the editor's composite. The editor's stages, anchors, stencils and cameras appear under a Mikan root in VNyan; each Mikan camera renders the VNyan scene with the editor's calibrated lens, cuts the avatar out behind the editor's stencils, catches its shadow on them, and publishes color, depth and shadow buffers to the editor through Spout.

The plugin is one managed assembly plus a shader bundle. It compiles the [MikanXR Unity package](https://github.com/MikanXR/MikanXR_Unity) against VNyan's own Unity, VNyanInterface, KlakSpout and Newtonsoft.Json assemblies, so it loads no native library of its own.

## Layout

- `MikanXR_VNyan.csproj`: the plugin assembly. It compiles `Runtime/**/*.cs` of the Unity package by link plus `Source/`.
- `Source/`: the VNyan side. The plugin manifest VNyan starts, the settings store over VNyan's own, the plugin window, the free camera with its settings window, and the binder that marks VNyan's avatar for recording.
- `MikanXR_VNyanSDK/`: a Unity 2022.3.62f3 project with the VNyan SDK and the package, for VNyan-side Unity work such as custom objects.
- `install.bat`: copies the assembly and the shader bundle into a VNyan install.
- `tools/package.py`: writes the release zip from the built assembly and shader bundle, or checks one.

## Building

Requirements: the .NET SDK, VNyan 2022.3.62f3 or later installed, and a checkout of `MikanXR_Unity` beside this one (`..\MikanXR_Unity`), with its bindings fetched from a MikanXR client SDK.

```bat
dotnet build MikanXR_VNyan.csproj -c Release
```

`VNyanDir` defaults to `D:\tools\vnyan`; pass `-p:VNyanDir=<path>` or set `VNYAN_DIR` for another install. `MikanUnityPackageDir` points the build at another package checkout.

The shader bundle comes from the Unity package: open `MikanXR_Unity` in Unity and run `MikanXR / Build Shader Bundle`, or in batch mode:

```bat
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -projectPath ..\MikanXR_Unity -executeMethod MikanXR.Unity.Editor.MikanShaderBundleBuild.BuildShaderBundle -outputDir %CD%\Build
```

## Installing

```bat
install.bat D:\tools\vnyan
```

puts `MikanXR_VNyan.dll` in `Items\Assemblies` and `mikanxr_shaders.bundle` in `Items\Assemblies\MikanXR`. Turn on "Allow 3rd party Mods/Plugins" in VNyan's Misc settings and restart VNyan. A MikanXR button appears in the Plugins window.

## Releasing

A release is one zip, `MikanXR_VNyan_<version>.zip`, attached to a GitHub release tagged `v<version>`. It holds `plugin.json`, `MikanXR_VNyan.dll` and `mikanxr_shaders.bundle` at its root, which is the layout [MikanLauncher](https://github.com/MikanXR/MikanLauncher) installs the plugin from. The version is written once, in `<Version>` of `MikanXR_VNyan.csproj`: the build stamps it into the assembly, the plugin manifest VNyan reads reports it from there, and the packaging script names the zip and fills `plugin.json` from it.

The zip is built locally. The assembly compiles against the Unity and VNyanInterface assemblies of a VNyan install, which are not in this repository, and the bundle needs the Unity editor, so a hosted runner can build neither.

1. Set `<Version>` in `MikanXR_VNyan.csproj` and commit.
2. Build the assembly and the shader bundle as under Building, from the `MikanXR_Unity` commit the release should carry.
3. Run `python tools/package.py`. It writes `dist/MikanXR_VNyan_<version>.zip`, checks it, and prints the SHA-256 of each file.
4. Tag the commit `v<version>`, push the tag, and draft the release:

   ```bat
   gh release create v0.2.0 dist\MikanXR_VNyan_0.2.0.zip --draft --verify-tag --generate-notes
   ```

5. Check the draft with `gh workflow run release.yml -f tag=v0.2.0`, then publish it with `gh release edit v0.2.0 --draft=false`.

The Release check workflow downloads the zip from the release and runs `tools/package.py --verify` on it: the file list, `plugin.json`, and a version that matches the tag, the zip's name and the assembly. It runs again when the release is published.

## Using

The window shows the connection, what a take would record of the avatar, the editor host and port, the world scale (Unity units per Mikan meter, 10 by default since VNyan avatars are human sized and the editor's scenes are tabletop sized), and the render settings: whether stencils render as knockouts, whether shadows are caught on them, whether the depth buffer is published (off by default, since the knockout already handles occlusion), whether camera frustums are drawn, whether the stencils show in VNyan's own view as translucent previews and the spot light cones as outlines, whether the editor's light environment and DMX spot lights light the VNyan scene and at what intensity scale, and the shadow strength. Below them, the Mikan root's placement in the VNyan scene and, per stage, the stage's placement. Editing a stage's fields pins it: the editor's own transform for that stage is ignored until "Follow editor". Everything persists in `MikanXRPlugin.cfg` under VNyan's profile.

### Free camera

The "Free camera (hold RMB)" toggle in the window replaces VNyan's orbit camera with a fly camera. While the right mouse button is held:

- moving the mouse turns the view
- WASD moves in the view plane
- Q and E move down and up
- Shift moves faster
- the scroll wheel changes the move speed

A right button press over VNyan's UI is left to the UI. "Camera settings" opens the speed, look sensitivity and acceleration settings, an invert Y toggle, a reset button, and the gamepad toggle. Gamepad controls are off by default because VNyan's gamepad nodes can read the same pad for the avatar. With them on:

- the left stick moves
- the right stick looks
- the triggers move down and up
- the shoulder buttons step the speed
- clicking the right stick resets the view

VNyan's camera presets still place the camera, and the free camera continues from where they put it. Node graphs can call the `MikanFreeCameraOn`, `MikanFreeCameraOff` and `MikanFreeCameraToggle` triggers, for example from a hotkey. The free camera settings persist in `MikanXRFreeCamera.cfg`.

### Recording the avatar

When the editor records a take, the plugin adds the avatar's performance to each shot, and the [MikanXR_Blender](https://github.com/MikanXR/MikanXR_Blender) add-on rebuilds the avatar in the shot from its VRM file and the recorded poses. Nothing needs setting up: the plugin marks whatever avatar VNyan has loaded, and follows it when another model is loaded. The recording itself is the Unity package's, and its README describes what a record holds.

What records, for each picture the shot's Mikan camera renders:

- every transform under the avatar's root as a joint, named as the VRM file names its nodes
- the weights of the avatar's mesh blend shapes, by name
- where the avatar stands in the editor's stage

The model file is the one VNyan loaded the avatar from. The plugin reads its path from VNyan when the avatar appears, hashes the file, and uploads it to the editor once per recording. The third line of the plugin window says which avatar would record and whether its model file is known.

Limits:

- Only a `.vrm` file travels with a take. An avatar loaded from another kind of file, such as a `.vsfavatar`, records its poses with no model, and the add-on skips an avatar with no model.
- VNyanInterface does not give the avatar's file, so the plugin reads `UiManager.CurrentAvatarFilePath`, a public member of VNyan itself. A VNyan build without it logs a warning, and avatars then record with no model.
- Hashing takes a second or two for a large model. An avatar loaded while a take is recording joins it once the hash is known, as another avatar.
- Blend shapes record as the mesh has them. An expression that changes a material or a texture does not record.
- UniVRM adds a `secondary` object under the root for the spring bones of a VRM 0.x model. It records as a joint that matches no node of the file.
- The avatar records at the size it has in the editor's scene. With a world scale of 10 it is a tenth of its VNyan size there, as it is in the composite.

### Scene triggers

When the editor's current scene changes (and once when the plugin connects and learns it), the plugin fires two node graph triggers: `MikanSceneChanged`, with the scene id in value1 and the scene name in text1, and `MikanScene_<scene name>` (`MikanScene_SCN_Desk` for a scene named `SCN_Desk`), so each scene can have a trigger node of its own. The `MikanSceneId` and `MikanSceneName` parameters hold the current scene for a graph that reads it outside the event.

To move the avatar per scene, save a position slot for each scene in VNyan's Position Settings, then wire that scene's `MikanScene_<name>` trigger node to an Avatar Position node loading the slot. The plugin does not move the avatar itself: VNyan owns the avatar transform and resets a write to it on the next frame, so its own position slots are the way to place it.

In the editor, each scene owns one compositor. The compositor of a scene that should carry VNyan's avatar uses `unity_client_shadow_graph.compgraph` with a client texture source named `VNyan`, the plugin's client id. The Mikan cameras render every layer but VNyan's UI, and the plugin's own helpers hide themselves from them, so the avatar and VNyan's world both appear.

## Status

Builds against VNyan 2022.3.62f3 and the Unity package's test suite covers the shared runtime. A runtime transform gizmo for placing the root and the stages by dragging, carried over from the previous plugin, is not part of this version; the window's fields cover placement.
