# Menu checks (HudTests)

Unity's own test runner never draws the menus, so a mistake in them only shows up when someone plays.
This project compiles the game's real menu code (`GameHud*.cs`) against a small stand-in for Unity
(`Fake*.cs`), opens the windows and presses the buttons, with plain .NET and no Unity licence.

    dotnet test tools/HudTests/HudTests.csproj

* `PressEverythingTests` presses things at random in many kinds of tank, on four screen sizes. It fails
  when the game logs an error, or when words or buttons don't fit where they are drawn.
  `HUD_STEPS=500 HUD_SEED=7 dotnet test ...` makes a longer run with other presses.
* `MenuTests` checks things that once went wrong.
* `Pictures` writes rough pictures of about 50 windows as web pages:
  `HUD_PICTURES=/some/folder dotnet test tools/HudTests/HudTests.csproj --filter Name=Write`

The stand-in follows Unity's layout rules and uses the game's real fonts, but it is not Unity: text can
differ by a pixel or two, and it says nothing about the 3D tank. When the menus start using a Unity call
that is missing here, add it to the matching `Fake*.cs` file.
