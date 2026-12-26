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

`title.js` draws the room with its furniture (`RoomProps`), the basic table and a stand-in planted
tank from the title camera, plus a depth picture; `tools/UiPreview/compose.py` blurs it by depth and
lays the title screen over it (set `TITLE_BG` to the picture).

    dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev
    dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev scene
    node tools/RoomPreview/title.js /tmp/roomprev /tmp/title -40 27 38 0 2 0 -0.36 -0.16
    TITLE_BG=/tmp/title.png python3 tools/UiPreview/compose.py /tmp/uiprev bg.png /tmp/uiout
