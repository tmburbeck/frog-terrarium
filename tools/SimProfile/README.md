# Heavy-tank profiler

Builds the biggest tank (the room tank, 80 x 36 m) and fills it with frogs, crickets and building
parts of every kind, runs the simulation for a while at 60 frames per second, and prints:

* how long the whole simulation takes per frame on average, at worst, and at the 99th percentile,
  and how many frames went over the 4 ms budget;
* the same for each system (brain, movement, environment...);
* how much memory each system allocates per frame. Allocations are what make the garbage
  collector pause the game now and then, which shows as a stutter;
* a "tank fingerprint". The same settings always give the same fingerprint, so a speed-up that
  should not change how frogs behave can be checked by comparing it before and after.

It needs only the .NET 8 SDK, not Unity. From the repository folder:

```
dotnet run -c Release --project tools/SimProfile -- 300 600 400 60
```

The numbers are frogs, crickets, parts and seconds (those are the defaults). Set the environment
variable `PROFILE_SPIKES=1` to list every frame over budget.

This measures only the simulation. Drawing (the frogs, parts, lights and room) is measured in the
game itself with the speed test (press B).

Results on the cloud test machine, 300 frogs, 600 crickets, 400 parts, 60 s (December 2026):

| | Average per frame | Worst frame |
|---|---|---|
| Before the stability pass | 1.50 ms | 26.5 ms (frog brains looking for playground rides) |
| After part 1 | 0.31 to 0.35 ms | 2.5 to 5 ms (varies run to run with the machine) |

A Snapdragon laptop is likely to be slower than this machine, so leave plenty of room.
