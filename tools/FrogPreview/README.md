# Frog preview

A look at the frogs without opening Unity. It runs the game's own `FrogRenderer.cs` on a small stand-in for Unity
and paints the result with the surface code cut out of `FrogSkin.shader` and `FrogEye.shader`. The sun, sky and
ground are stand-ins, so judge shapes, poses and markings here, not brightness.

    dotnet run --project tools/FrogPreview -- scene.json /tmp/frogs
    python3 tools/FrogPreview/shader.py /tmp/frogs
    node tools/FrogPreview/render.js /tmp/frogs scene.json out.png

A scene:

    { "w": 1000, "h": 720, "fov": 24, "eye": [0.7, 0.24, 0.66], "at": [0, 0.075, 0], "same": 1, "fine": 2,
      "frogs": [ { "species": 0 }, { "species": 1, "x": 0.5, "turn": 140, "hop": 0.3 } ] }

For the scene: `same` makes every species the same size, `pixels` is how big a frog counts as being on the screen
(60 and 20 show the simpler far-away shapes), `water` floods the ground that deep, `throat` (0 to 1) blows up the
throat sacs, `settle` gives frogs that many tenths of a second to stand up or roll over, `sun` and `time` do what
they say, and `fine` draws more dots per pixel.

For a frog: `pose` (`sleep`, `eat`, `scared`), `hop` (0 to 1 through a hop), `mutations` (names, such as `"Teeth"`),
`wear` (1 to 4, clothes), `role` (0 to 2, faction stripes), `size`.

Needs .NET 8, Node with Playwright, `glslang-tools` and `spirv-cross`.
