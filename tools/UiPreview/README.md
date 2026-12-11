# Menu (UI) preview

A rough look at the menus in each menu style without opening Unity. `SkinDump` writes the real
menu pictures (panels, buttons, check boxes, slider knobs, the close cross) from
`Assets/Scripts/Simulation/Looks/UiLooks.cs`, and `compose.py` lays them out by hand, with the
game's own fonts, as the top bar, tool bar, a feeder's inspector and the Settings window, over a
background picture. Spacing is close to the game's but not exact; the game itself is the truth.

    dotnet run --project tools/UiPreview/SkinDump -- /tmp/uiprev
    python3 tools/UiPreview/compose.py /tmp/uiprev background.png /tmp/uiout

Needs .NET 8 and Python 3 with Pillow.
