# Room preview

A rough look at the room behind the glass and the back wall panels without opening Unity. It
runs the real `Assets/Shaders/RoomBackdrop.hlsl` (as GLSL) in headless Chromium, with a plain
stand-in tank and table. No frogs, plants, glass or Nature-shader detail, simple lighting.

    dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev
    node tools/RoomPreview/render.js /tmp/roomprev preview.png home:0:12:10:15:0:16:26 shop:3:5:5:12:0:16:26

A scene is `kind:style:month:day:hour:yaw:pitch:distance` (kind `home`, `shop`, `classroom`, `lab`,
`museum`, `cabin`, `beach`, `tent`, `greenhouse`, `library`, `ship`, `concert`, `diner` or `space`; style 0 to 5).
Two more numbers are optional: the table under the tank (its number in `TankLooks.Tables`), and the height the
camera looks at (1.2 is the tank, -8 the middle of the table), for example `diner:0:6:5:20:25:8:34:16:-7`.
A third is the back wall kind (its number in `BackWallShapes`), for example `home:0:6:5:20:0:14:22::2:9` (the sunken ship).
`PREVIEW_WIDTH=1920` in front of the command draws bigger scenes.
Needs .NET 8 and Node with Playwright.

## Title screen preview

`title.js` draws the title's own tanks (`Showcase.All`, numbered from 0) from the title camera, in their
rooms with the furniture, using the surface code of the game's `Nature.shader` and `Terrain.shader`
(`title_shader.py` cuts it out). The light is close to the game's but not exact, and there are no
animals. `scene` takes an optional month, day and hour. `tools/UiPreview/compose.py` lays the title
screen over the picture (set `TITLE_BG` to it, and `TITLE_LINE` and `TITLE_FACT` to choose the words).

    apt-get install glslang-tools spirv-cross
    dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev scene
    python3 tools/RoomPreview/title_shader.py /tmp/roomprev
    node tools/RoomPreview/title.js /tmp/roomprev 0 /tmp/title.png
    dotnet run --project tools/UiPreview/SkinDump -- /tmp/uiprev
    TITLE_BG=/tmp/title.png python3 tools/UiPreview/compose.py /tmp/uiprev bg.png /tmp/uiout
