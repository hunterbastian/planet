# untitled — Unity

Open this folder in **Unity 2022.3.62f1**, open `Assets/Scenes/Main.unity`, and press Play. This is the Unity version; the browser prototype in the repository root is a reference.

Use **WASD / arrow keys** or **click** land to walk. Use the scroll wheel or the Zoom button to get closer. On a touchscreen, tap to walk and pinch to zoom. The island is free to explore, with no timer or objectives.

The project uses Unity's Built-in Render Pipeline. The Main scene is already in Build Settings; select your installed target module to make a standalone, WebGL, or iOS build. iOS is configured for landscape.

## Engine-free check

From this directory:

```sh
mcs -langversion:7.2 -out:/tmp/untitled-island-tests.exe Assets/Scripts/Core/*.cs Tests/IslandMapTests.cs
mono /tmp/untitled-island-tests.exe
```
