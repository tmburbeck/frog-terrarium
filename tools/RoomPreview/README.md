# Room preview

A rough look at the room behind the glass and the back wall panels without opening Unity. It
runs the real `Assets/Shaders/RoomBackdrop.hlsl` (as GLSL) in headless Chromium, with a plain
stand-in tank and table. No frogs, plants, glass or Nature-shader detail, simple lighting.

    dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev
    node tools/RoomPreview/render.js /tmp/roomprev preview.png home:0:12:10:15:0:16:26 shop:3:5:5:12:0:16:26

A scene is `kind:style:month:day:hour:yaw:pitch:distance` (kind `home`, `shop`, `classroom`, `lab`, `museum`, `cabin`, `beach` or `tent`; style 0 to 5).
Needs .NET 8 and Node with Playwright.
