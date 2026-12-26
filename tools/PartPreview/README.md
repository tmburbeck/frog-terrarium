# Part preview

A look at building parts without opening Unity. It draws the real meshes with the surface code cut out of the
real `Assets/Shaders/Nature.shader`, under a stand-in sun, sky, grass and stream. The light is not the tank's,
so judge shapes and textures here, not brightness.

    dotnet run --project tools/PartPreview -- /tmp/parts RopeBridge Gazebo Rock Fern
    python3 tools/PartPreview/shader.py /tmp/parts
    node tools/PartPreview/render.js /tmp/parts scene.json out.png

`dotnet run --project tools/PartPreview` alone lists how many corners each made part has. A scene:

    { "w": 1400, "h": 800, "fov": 32, "eye": [-2.9, 1.35, 1.9], "at": [0, 0.2, 0], "sun": [-0.5, 0.9, 0.25], "stream": 1.0,
      "objects": [ { "mesh": "RopeBridge", "rgb": [146, 118, 88] },
                   { "mesh": "Fern", "rgb": [52, 92, 42], "x": -0.9, "z": 1.35, "turn": 40, "scale": 1, "two": 1 } ] }

`stream` (leave it out for flat ground) is half the stream's width, along X. `wear` (0 to 1) on an object weathers it,
`two` draws both sides (leaves). Needs .NET 8, Node with Playwright, `glslang-tools` and `spirv-cross`.
