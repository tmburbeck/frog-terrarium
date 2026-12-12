# Music bank tool

Cuts the game's small instrument bank (`Assets/Resources/FrogTerrarium/Music/MusicBank.bytes`) from the
free **GeneralUser GS** SoundFont by S. Christian Collins (v2.0.3, licence in
`Assets/Resources/FrogTerrarium/Music/GeneralUser-GS-LICENSE.txt`: free for any use, including commercial).

Only the 20 instruments the music uses are kept (piano, kalimba, marimba, nylon guitar, strings,
pizzicato, harp, flute, clarinet, bassoon, cello, glockenspiel, celesta, steel drums, warm pad,
acoustic bass, clean and overdrive guitar, finger bass and a drum kit), resampled to 32 kHz. That makes
about 11 MB instead of 31 MB.

You only need this to change which instruments are in the bank:

```
git clone --depth 1 https://github.com/mrbumpy409/GeneralUser-GS.git /tmp/GeneralUser-GS
dotnet run -c Release --project tools/MusicBank -- /tmp/GeneralUser-GS/GeneralUser-GS.sf2
```

The list of instruments is `Picks` in `Program.cs`; the reader is `Assets/Scripts/Simulation/Looks/MusicBank.cs`.
