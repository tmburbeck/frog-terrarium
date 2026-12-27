# Architecture

The rule everything follows: **the simulation is separate from presentation.** Simulation
code is plain C# with no Unity references, runs on a fixed tick, and keeps its data in plain
arrays. Unity code reads that data to draw it and never writes to it.

```
Assets/
  Scripts/
    Simulation/        FrogTerrarium.Simulation  (no UnityEngine; testable with plain .NET)
      Core/            SimulationLoop, World, AgentStore, SeededRandom, RandomService,
                       Moments (highlights, choices, star frogs, shows; MomentSystem at 1 Hz),
                       Guides (mini tutorials shown when features unlock)
      Terrain/         TerrainGrid (heightmap + paint), TerrainBrush (+ undo history), MapGenerator (biomes),
                       MapSettings (biome, seed, size, sliders, map codes)
      Environment/     EnvironmentField (temperature, humidity, water), DeviceStore (heater, mister, feeder)
      Agents/          Species (6 frog species + cricket), Genome, Mutations, Lineage (hybrids, new species), SpatialHash, BehaviourTree (+ UtilityGoalPicker)
      Systems/         EnvironmentSystem (5 Hz), NeedsSystem (10 Hz), BrainSystem (10 Hz),
                       MovementSystem (30 Hz), LifecycleSystem (1 Hz), FeederSystem (2 Hz),
                       EconomySystem (1 Hz), BuildSystem (1 Hz), AlertSystem (1 Hz), SimulationFactory
      Economy/         Economy (money, prices, sale values, research), Contract (buyers' orders),
                       TankBuild (Mastery, the six-school build tree, keystones, build codes and badges),
                       Requests (daily, weekly and live visitor requests; RequestSystem at 1 Hz)
      Building/        Parts (part catalogue, footprints), PartStore (placing, snapping, stacking,
                       cover and perch maps), Blueprint (saved builds as text), Playground (rides)
      Scenarios/       Scenario (built-in scenarios, goals, winning and losing, ScenarioSystem at 1 Hz),
                       Story (story mode chapters and beats, StorySystem at 1 Hz)
      Save/            SaveSystem (versioned binary save/load), ShareFiles (map and species files to share)
    Game/              FrogTerrarium.Game  (Unity MonoBehaviours)
                       SandboxBootstrap, SimulationRunner, DebugOverlay, OrbitCamera,
                       TerrainView, DeviceView, PartView, ToolController (+ .Build), GameHud (+ .Build, .Money),
                       BlueprintFiles, PerformanceBenchmark
  Shaders/             Terrain (vertex-coloured ground), Water (see-through surface)
  Resources/FrogTerrarium/   material assets (see "Materials" below)
    Editor/            FrogTerrarium.Editor  (scene setup, CI build entry point)
  Tests/
    EditMode/          fast logic tests (also run by tools/SimCoreTests with .NET)
    PlayMode/          tests that start the sandbox and check it really runs
```

## Fixed-tick loop

`SimulationLoop.Advance(frameSeconds)` is called once per rendered frame. Each system has its
own tick rate and its own time accumulator, and runs as many fixed steps as are due. So needs
tick exactly 10 times per simulated second and movement 30 times, whatever the frame rate.
If one frame is very slow, catch-up is capped at 0.25 s so the game never spirals.
`TimeScale` handles pause and fast-forward.

## Agent data

`AgentStore` holds one array per field (`PosX`, `Hunger`, ...). Agent *i* is the *i*-th entry
of every array. Removing an agent moves the last one into the gap; refer to specific agents by
`Id`, not by index. This layout suits Unity Jobs and Burst later without a rewrite.

## Randomness

All randomness goes through `World.Random.Get("<stream name>")`. Each system has its own
stream derived from the world seed and the stream name, so the same seed always produces the
same tank, and adding a new system never changes another system's numbers. Never use
`UnityEngine.Random` or `System.Random` in simulation code.

## Terrain

`TerrainGrid` is a heightmap: one height and one painted ground layer (soil, moss, sand, rock)
per point, every 0.25 m. Anything below `WaterLevel` is under water, so digging below the water
line makes a pool and raising ground out of a pool drains it. The grid is split into 16 x 16
cell chunks; every edit bumps the version of the chunks it touched, and `TerrainView` rebuilds
only those meshes. `TerrainHistory` keeps the last 50 strokes for undo and redo (not saved).

## Environment

`EnvironmentField` holds temperature (°C) and humidity (%) on 0.5 m cells, plus the share of
each cell that is water, moss or dry ground (worked out from the terrain when it changes).
`EnvironmentSystem` runs 5 times a second: every cell drifts toward the room's conditions,
water raises humidity, moss holds it, sand and rock lose it, the heater warms (with a
thermostat, never above 35 °C) and dries the air, and the mister sprays on a timer. Heat and
moisture then spread to neighbouring cells. Frogs will read these values for comfort.

**Micro-climate (Phase 8 part 1).** `MicroClimate` turns the grid into what an animal feels at its
exact spot, in one of three zones: `Open` ground (exactly the grid), `Shaded` ground under a part
(up to 3 °C cooler and up to 8 points damper, by `PartStore.ShadeAt`, a 0.25 m shade map) and
`PerchTop` for climbing frogs on a perch (+1 °C rising warm air, +1.5 °C under the lamps by day,
up to +2.5 °C near a working heater). Humidity follows warmth with the Tetens formula (same water,
warmer air, lower relative humidity). A climbing frog on a plant takes whichever of top or underneath
is comfier (`BestZone`). Needs, torpor, overheating, pace, comfort search, alerts, the frog card and
the Heat and Humidity views all read it. Worked out on the spot, never saved, no randomness.

**Surface water (Phase 8 part 2).** `SurfaceWater.Step` runs inside `EnvironmentSystem` on the same
cells: `EnvironmentField.Wet` (0 dry to 1 a full puddle) is raised under a spraying mister, water
above `Hold` runs to lower neighbours by ground height (`EnvironmentField.Ground`), joins ponds,
soaks in (sand fast, moss slowly) and evaporates by vapour pressure deficit (raising the cell's
humidity, so heated cells dry first). `GlassFog[4]` rises toward a target from the dew point of the
air along each wall against a glass temperature half way to the room, or from spray hitting it.
Frogs drink from puddles (`PuddleFrom`). `TerrainView` darkens wet ground (redrawing only chunks whose
wetness changed) and `TankVisuals` passes each wall's fog to the Glass shader (`_Fog`: film, beads,
drips). Saved from version 57.

**Living plants (Phase 8 part 3).** `PlantSystem` (1 Hz) runs `PlantLife.Step` on every plant part
(plant, fern, moss pad, climbing vine). Each has `Growth` (0 to 1, fills out over an hour; vines in
25 minutes, faster near a lamp and slower at night, and a young vine turns to face the nearest
lamp) and `Vigor`, which falls while the plant is too dry, sits in a puddle (soggy) or is near a
heater or above 34 C (scorched), and comes back once things are right. `PartView` tints sick
plants brown or yellow, scales grown plants up to 20% and draws vines from 8 growth steps
(`NatureShapes.Vine`). Every 30 sim seconds `CreepMoss` turns up to 3 soil points beside moss into
moss where the air is damp. The inspector shows health and a Trim button. Saved from version 58.

**Bioactive soil (Phase 8 part 4).** `SoilSystem` (1 Hz) runs `SoilLife.Step` over the environment
cells: `Waste` (droppings left where frogs sit, dead crickets), `Mold` (grows on waste in wet or
very humid cells and creeps to damp neighbours), and `Springtails` and `Isopods` (populations per
cell, not agents) that breed where the soil is damp, best under plants or on moss, die off on sand,
in dry air or heat, wander into neighbouring cells and eat the waste and mold. `World.Dirt` is now
worked out from the waste and mold (100 x their average per cell), so comfort, visitors, alerts and
auto-cleaning read it as before; setting it (Clean, old saves) scales the waste. The Health screen
sells cultures and describes the crew; `TerrainView` darkens waste and paints mold, and
`InsectRenderer.DrawCrew` draws up to 200 stand-in bugs near the camera. Saved from version 59.

**Morph genetics (Phase 8 part 5).** Besides the blended traits and mutations, `Genome` carries
colour-morph genes (`Morphs`: Golden dominant, Powder and Red and Patternless recessive, Banded
blended, two bits each) and three pattern genes (spots, spot size, bands, -1 to 1). Wild frogs
sometimes carry a single hidden copy; eggs get one copy of each from each parent. They draw from
their own random stream (`World.MorphStream`), so the older genetics give the same results for
the same seed. `FrogSkin` turns them into colours and pattern numbers (spot size and band width
reach the skin shader in `_SkinExtra.zw`). `BreedingOdds` works out exact chances for the frog
card's "Breeding odds" (pick one frog, open another of the other sex). Saved from version 60.

**Frog bodies (Phase 8 part 6).** Drawing only, no save change. `FrogBody` (engine-free, tested)
holds the maths and `FrogRenderer` uses it for close-up frogs: a sitting frog leans to lie along the
slope under it (`GroundTilt`, four surface-height samples) and each front hand reaches down to what
it sits on (`TwoBone` IK); the tongue is a 7-point chain that overshoots, wobbles and reels back
(`TongueOut`, `Tongue`) toward the cricket it struck at; bumping into the glass or landing from a hop
sets off a squash spring (`AgainstGlass`, `SquishStep`) applied to the body matrix; skin wetness
eases toward a target from the frog's micro-climate, rain, puddles, thirst and swimming
(`WetTarget`, `EaseWet`) and changes gloss and colour (`ApplyWet`). The skin shader adds cheap wrap
lighting for light soaking into the skin, and lets more light through wet skin.

**Prey (Phase 8 part 7).** Three new parts: Leaf litter and Cork bark are cover, so crickets creep
into them by day (`BrainSystem.CricketWander`); a frog only notices a cricket sitting in its daytime
cover (`BrainSystem.HiddenInCover`) from within `HiddenSense` (0.5 m). The Fruit dish's fruit rots
over about half an hour (`PlacedPart.Growth`, faster when warm). `FruitFlies` keeps a swarm per
0.5 m cell (`EnvironmentField.Flies`): ripe fruit feeds its own and nearby cells, flies breed there
and die off elsewhere, so the swarm stays round the dish; wild flies arrive once fruit is ripe and a
culture can be bought on the Health screen. Rotting fruit drops waste on the soil. Hungry frogs with
no cricket in sight snap flies out of the swarm (`BrainSystem.FlyPatch`; a snap is a quarter of a
cricket meal) and froglets go for flies first. `InsectRenderer.DrawFlies` draws at most 150 specks
near the camera; `PartView` draws the dish in four rot steps. No randomness in the flies. Saved from
version 61.

**Ground that gives (Phase 8 part 8).** `Substrate` runs once a second, before movement. A frog on
soft ground presses the nearest terrain point down a millimetre a second, up to about 12 mm sitting
still or 4 mm while moving (sand deeper, moss shallower, rock never, scaled by frog size). Frogs
with the Claws mutation that stay put for 15 s dig in to 45 mm. Dents are whole millimetres in
`TerrainGrid.Dent` and are taken straight off `Height`; each springs back 1 mm every 20 s once nobody
sits in it. Walking packs `TerrainGrid.Firm` (0-255), and packed ground takes fewer prints, so busy
routes turn into firm paths. That packing wears off slowly. These changes bump only
`TerrainGrid.LookVersion`, not `Version`, so the climate fields are not refreshed and `TerrainView`
redraws at most two ground chunks per check for them (dents show as darker turned earth, packed
paths a little darker). New brushes: `BrushMode.Dig` lowers the middle, heaps half the earth in a
ring just outside and turns dug moss to soil; `BrushMode.Pack` flattens gently and packs the ground
hard. No randomness. Saved from version 62.

**Keeping pixels cheap.** On the Snapdragon laptop nearly all the time goes on colouring pixels, not on
shapes or the simulation. `NatureFine` and `TerrainFine` skip fine noise once a pixel is too big to
show it; `TerrainNearCell` looks in 4 cells instead of 9 for things within 0.65 of a cell centre.
The nature shader's fade-out (`clip`) exists only with the `_FROG_FADES` keyword, set by `RoomView` for
walls and furniture: a shader that may drop pixels stops the chip from skipping hidden surfaces early.
With High detail off, ambient occlusion is worked out at half size (`GraphicsSafety`). The speed test
also measures the ground's detail (`_FrogPlainGround`) and the painted room (`RoomView.Plain`).

**Macro lens, thick glass and living sound (Phase 8 part 9).** No simulation or save change. The
numbers live in the engine-free `MacroLens` and `TankSounds` (both tested by `MacroAndSoundTests`).
`GameSettings.Lens` (Settings, or the M key) picks Normal (no blur: the whole tank is sharp at any zoom), Macro (85 mm)
or Tilt-shift (135 mm, opened up, a touch more colour and contrast so the tank looks like a model).
`GameSettings.HighDetail` defaults off on ARM chips (Snapdragon laptops) and on elsewhere;
`TankVisuals.UseRichLooks` also needs graphics above Simple and effects not paused by
`AutoSharpness`. With it, the focus blur is Bokeh and the shader globals `_FrogGlassBend` and
`_FrogCaustics` are 1; without it, the cheaper Gaussian blur of what is behind the subject is used and
both globals are 0. `Glass.shader` always draws the green edges of a thick pane (each glass mesh's
second UV channel holds the pane size in metres) and a slightly greener slant view; on High detail
it also shifts what is behind the pane's edges by sampling the opaque texture. `Water.shader` on
High detail lights the ground under the water with a moving caustic net, placed from the depth
texture (no extra pass). `FrogAudio` adds event-only sounds through its existing 12 voices: leaf
rustles (`SoundKind.Rustle`) when a frog or a watched cricket moves through a plant or leaf litter,
and a muffled room sound (`SoundKind.Room`) behind the camera every 40-120 s
(three times rarer at night). Calls play `TankSounds.ChorusPitch` higher and start
`TankSounds.ChorusTempo` times more often with the frog's own temperature (base 24 C).

## Agents: how a frog decides what to do

Every 10 Hz brain tick, for each agent:

1. **Needs** (`NeedsSystem`): hunger, thirst and tiredness rise; sleep and sitting in water bring
   them down; comfort follows the temperature and humidity where the frog sits.
2. **Utility goal picker** (`UtilityGoalPicker`): every goal gets a score from the needs (eat from
   hunger, drink from thirst, sleep from tiredness, seek comfort from low comfort, explore a small
   constant). The highest score wins. The current goal gets a bonus so frogs do not flip between
   two goals with similar scores.
3. **Behaviour tree** (`BtNode`): each goal has a small tree of steps, for example Eat = "if I have
   prey and it is in tongue reach, strike; otherwise stalk it; if I have no prey, search". Trees are
   shared by all agents and re-run from the top every tick; per-agent memory (target, timers) lives
   in the agent arrays, so it is saved with the game.

The brain only sets a velocity; `MovementSystem` moves agents along it 30 times per second.
`SpatialHash` files agents into 1 m squares so "nearest cricket" and "frogs nearby" are fast.
Crickets flee frogs that move faster than 0.4 m/s, so frogs hop toward prey and creep the last
1.4 m. `LifecycleSystem` ages agents, removes crickets that die of old age and lets adults breed on
soil or moss up to the tank's capacity. `FeederSystem` releases crickets from feeders.
`AlertSystem` groups problems by cause ("3 frogs are too dry") with a suggested fix.

## Frog lives, families and genes (Phase 2)

Every frog is one agent from egg to old age. `AgentStore` holds its species, sex, life stage,
growth, stress, parents' ids, genes and, for a female carrying eggs, the father's id and genes.

* **Species** (`SpeciesCatalog.Frogs`): White's tree frog, red-eyed tree frog and Oriental
  fire-bellied toad, each with its own comfort zone, size, colour, clutch size and lifespan. Saves
  store the index, so new species only ever go on the end of the list. There are twelve now; see "More
  species" below.
* **Growing up** (`LifecycleSystem`, 1 Hz): growth adds up each second, at full speed only when the
  frog is fed and comfortable (eggs and tadpoles: when the water is warm enough). The stage follows
  from growth: egg, tadpole, froglet, juvenile, adult; an adult becomes an elder by real age and dies
  at the end of its lifespan. Eggs and tadpoles must stay in water (`MovementSystem` keeps tadpoles
  in) and die if the pool is drained under them.
* **Breeding**: a calm, fed adult female pairs with a ready male of her species within 8 m, heads for
  water (goal LayEggs) and lays a clutch there. Sexes alternate within a clutch. Breeding stops
  while the tank is full (one frog per 15 square metres, eggs included) or food is short (fewer than
  four insects per frog), so populations level off on their own.
* **Genes** (`Genome`): size, colour, heat and humidity preference, boldness, longevity and
  fertility. A child gets a random point between its parents for each trait, plus a small wobble,
  using the "Genetics" random stream. Every trait has hard limits. Phase 3 adds mutations and hybrids (see below).
* **Stress and escapes** (`NeedsSystem`, `BrainSystem`): comfort also drops when more than two frogs
  are within 0.7 m. Stress rises while a frog is uncomfortable, starving or parched (faster for shy
  frogs) and fades when it is comfortable. At 0.5 the player is warned; at 1 the frog heads for the
  nearest wall and tries to climb out. Escaped frogs go into `World.Escaped` (saved) and can all be
  brought back from the alert.
* **Juveniles** in a crowd move off to a roomier spot (goal Disperse).

## Social life, territories and population controls (Phase 2, part 2)

* **Loneliness** (`NeedsSystem`): each species has a `Sociability` (fire-bellied toads 0.9, White's
  0.4, red-eyed 0.2). With no land frog of its species within 2 m, a frog's `Social` value rises by
  Sociability/240 per second; with company it falls. Above 0.7 it costs comfort, and above 0.5 the
  frog may pick the Socialise goal and hop to the nearest frog of its kind. That is what makes
  fire-bellied toads gather in groups.
* **Territories** (`LifecycleSystem` claims, `BrainSystem` defends): an adult male of a species with
  a `TerritoryRadius` claims the dry, comfortable spot he is on if no other male of his species has
  a home within twice the radius. He explores inside it. A rival adult male of his species inside it
  and within 3 m triggers the Defend goal: he charges, and when they meet they wrestle. Strength is
  size gene times (0.6 + boldness), with a home advantage and some luck. The loser gets the Retreat
  goal for 6 s, a little stress, and a spot just outside the territory; if the owner loses, the
  winner takes the territory. Elders give theirs up.
* **Keeping clear**: froglets and juveniles flee (goal Flee) from grown frogs of another species that
  are clearly bigger than them and within 1 m.
* **Population controls** (`World`): `BreedingEnabled` and `BreedingLimit` (0 = the tank's capacity;
  it can only lower it) feed `FrogLimit`, which breeding respects. `CollectEggs`, `Rehome` and
  `RehomeExtras` (elders first, then oldest adults, never the last adult of a sex in a species) are
  used by the Frogs panel in `GameHud` and the frog inspector. All of this is saved (version 5).
* **Level of detail** (`BrainSystem`): the game sets `World.HasFocus`/`FocusX`/`FocusZ`/`FocusRadius`
  from the camera each frame (not saved). Agents outside that circle only pick a goal and run their
  tree on one brain tick in three, staggered by id; in between they keep moving and stop at their
  target. With 500 animals the whole simulation takes well under 1 ms per frame in plain .NET.

## Player commands

Rendering only reads the simulation. The one exception is `ToolController`, which applies the
player's commands (sculpt, paint, place or remove a device, change a setting) on the main
thread between simulation ticks.

## Materials

A player build only includes shaders that an asset uses, so every material lives as an asset in
`Resources/FrogTerrarium` and is listed in `GameMaterials.Names` with its expected shader. The
build check (`Editor/ShaderBuildCheck.cs`) fails the build if any of them would draw pink, and a
play-mode test checks each material got its shader (a shader with a compile error shows up as
`Hidden/InternalErrorShader`).

## Debug overlay

Shows smoothed and worst frame time, agent counts, total sim time per frame, and per-system
milliseconds per tick and tick counts. O (or F3, or the Stats button) toggles it.

## Adding a new system

1. Create a class implementing `ISimSystem` in `Simulation/Systems`.
2. Register it in `SimulationFactory.CreateDefault`.
3. If it has state that must survive a save, add it to the save format (see SAVE_FORMAT.md).
4. Add edit-mode tests.

## Mutations, hybrids and new species (Phase 3)

* **Per-frog numbers**: `SpeciesCatalog.FrogOf(agents, i)` returns the numbers a particular frog
  lives by. Pure-bred frogs without mutations get the shared species object. Hybrids get
  `FrogSpecies.Blend` of their two species, and mutations then change some numbers
  (`Mutations.Apply`). These variants depend only on fixed data, so they are made once and cached.
  The simulation systems all use this, so a mutation's effect is just a change of numbers.
* **Mutations** (`Mutations`, stored in `Genome.Alleles`, two bits each): teeth (bigger meals, fight
  bonus), claws (a bit quicker, fight bonus, 2.5 times better at climbing out), giant eyes (sees 40%
  further, tires sooner), long legs (25% faster, hungrier), loud call (heard 60% further, bigger
  territory) are dominant; albino (poor eyesight, dislikes heat), blue (looks only), black (likes it
  1.5 °C cooler) and stubby legs (slow, needs less food) are recessive. Each egg gets one copy from
  each parent (a random one when a parent has a single copy). A brand-new mutation happens in 1% of
  eggs, up to 4 times more with a stressed mother, twice with hybrid parents, 25 times with the
  sandbox `World.MutationBoost`.
* **Hybrids** (`Lineage`): each species has one relative in its genus (White's and White-lipped,
  red-eyed and Morelet's, fire-bellied and yellow-bellied, and the pairs under "More species"). When a female finds no ready male of her
  species in call range, there is a 30% chance per try that she accepts a related one. The young's
  mix is worked out from both parents (`Genome.HybridSpecies`, `HybridShare` up to 0.5; the main
  species, `AgentStore.Species`, is whichever it has most of). Hybrids count as their main species for
  company and territory. Hybrid fertility is 1 − 0.8 × share (a first cross: 60%), applied to pairing
  and clutch size.
* **New species**: a frog's type is its main species, its mix to the nearest quarter and its visible
  mutations (`Lineage.TypeOf`). `Genome.Generation` counts how many generations in a row parents and
  child were of the same type. A new type (hybrid or mutant) with a frog at generation 3 or more can
  be registered with a name (`World.Register`); frogs of that type then show that name.
* **Discoveries**: when a froglet first shows a mutation or a hybrid mix not seen before in this tank,
  `World.NoteDiscoveries` sets a news line that `AlertSystem` shows for 90 seconds. All of this is
  saved (version 6).
* **Looks** (`SimulationRunner`): until real models arrive, frogs are built from primitive shapes:
  body, eyes and back legs, plus teeth, claws, a throat sac, longer, shorter or fatter legs and
  bigger eyes for the mutations. Colours are rounded so look-alike frogs share a draw batch.

## Building parts and blueprints (Phase 3, part 2)

* **Parts** (`Parts.All`, `PartKind`): twelve kinds, each with a size in metres, a natural colour,
  what it does for frogs (shade, damp, cover, perch), whether other parts can stand on it, and snap
  points (`Socket`: a spot on the edge and the direction it faces). A placed part (`PlacedPart`) has
  a spot, a turn in degrees clockwise from above (the same as Unity's `Quaternion.Euler(0, r, 0)`),
  a size from 0.5 to 2 times, a colour and the id of the part it stands on (0 = the ground).
* **Rules** (`PartStore.Check`): a part must be fully inside the tank, a stacked part's middle must
  be on the part below, and parts at the same height may touch but not overlap (a separating-axis
  test on the two turned rectangles). At most 600 parts.
* **Snapping** (`PartStore.Snap`): first grid rounding (25 cm, 45°) if grid placement is on; then
  the part stands on the highest stackable part under its middle; then, if it has snap points, the
  nearest snap point of another part at the same level within 35 cm pulls it over and turns it so
  the two face each other. `PartStore.Move` moves a part and carries everything stacked on it.
* **Effects**: `EnvironmentSystem` treats shady and damp parts as weak devices (up to 1.5 °C cooler
  underneath; plants and moss add humidity). `PartStore` keeps a cover map and a perch map in
  50 cm cells, rebuilt when parts change. `NeedsSystem` raises comfort near cover and (for tree
  frogs) perches, and stress fades 1.5 times faster under cover. `BrainSystem` counts the same
  bonuses when a frog looks for a comfier spot.
* **Blueprints** (`Blueprint`): parts with spots measured from the build's middle, each pointing at
  the part below by position in the list. `PlaceInto` places all of them or none. `ToText` writes a
  small binary form as base64 after `FTBP1:`; `FromText` checks it carefully, since it may come
  from anyone. In the game, `BlueprintFiles` keeps them as `.ftbp` files in the game's
  `blueprints` folder.
* **Drawing** (`PartView`): placeholder shapes from Unity's cube, sphere and cylinder, batched by
  colour. The part being placed is drawn as a green (fits) or red (does not fit) ghost.
* Saved from save version 7.

## Money mode (Phase 3, part 3)

* **State** (`World.Economy`): on or off, money, reputation (0 to 100), research points and
  researched items, open contracts and running totals. Off is the sandbox: `Spend` always succeeds
  and `Has` says everything is researched, so the rest of the code does not need two paths.
* **Prices**: species `Value` (also what a calm adult sells for), part `Cost` times size squared,
  device, cricket and refill prices in `Economy`. Removing a part or device gives half back.
* **Sale value** (`Economy.SaleValue`): the species value (blended for hybrids, then up to 1.75
  times for the mix), 1.6 times for each mutation shown, twice for a registered species, a little more
  for each generation bred true, less for young, old or stressed frogs.
* **EconomySystem** (1 Hz): power for active heaters and misters, upkeep, appeal every 10 seconds
  (species, hybrids, mutations, registered species, number of frogs, and decoration variety, all
  scaled by how calm the frogs are), visitors (each pays a ticket), reputation drifting toward
  appeal, and contracts offered every 3 minutes (up to 3; from the "Economy" random stream) and
  expired after 15 minutes. Escapes and missed orders cost reputation.
* **Research** (`Economy.AllResearch`): points and money unlock species to buy, parts, the feeder,
  the mutation boost and marketing. Points come from `World.NoteDiscoveries`, `World.Register`,
  `World.Deliver` and visitors.
* The player's purchases are charged in `ToolController`. Saved from version 8.

## Tank sizes and style sets (Phase 3, part 3b)

* **Sizes** (`TankLooks.Sizes`): Standard 20 × 12 m, Large 26 × 16 m, Huge 32 × 20 m.
  `World.ResizeTank` swaps in a bigger `TerrainGrid` and `EnvironmentField` with the old ones copied
  into the middle (same grid spacing, so the copy is exact) and dry flat soil around them. Animals,
  devices and parts keep their spots because positions are measured from the middle. The game
  notices the new terrain object and rebuilds its meshes and the undo history. Tanks never shrink.
* **Style sets** (`TankLooks.Styles`, `World.Style`): ground colours for soil, moss, sand and rock,
  a backdrop colour and six part colours. Looks only. In money mode each style is bought once
  (`Economy.StylesOwned`). Saved from version 9.

## Automation, cleaning and tank health (Phase 3, part 4)

* **Automation tiers** (`DeviceMode` on each `Device`): Basic (heater thermostat, mister and feeder
  timers), Sensor (a mister switches on below `Target` humidity and off above it, reading the
  average air within 1.5 m; a feeder checks on its timer and releases only when there are fewer
  than `Target` crickets per frog, and refills itself when low, paying for it) and Smart. Heaters
  have no Sensor tier. In money mode, Sensor needs Automation research and Smart needs Smart
  controller research.
* **Smart controller** (`DeviceKind.Controller`, `AutomationSystem`, once a second): while one is
  switched on, every Smart device gets its target from the land frogs within 6 m of it (or all
  frogs if none are that close): the middle of their liked temperature or humidity (species plus
  genes), or 1.5 to 4 crickets per frog depending on how hungry they are. Without one, Smart
  devices keep their last targets and work like Sensor ones.
* **Cleaning** (`World.Dirt`, `World.Cleaning`): each land frog adds 0.003 dirt a second (0 to
  100). Above 50 every frog loses up to 0.2 comfort (`NeedsSystem.DirtCost`), and appeal to
  visitors drops by up to 40%. Cleaning by hand costs $10; the cleaning service cleans at 60, and
  Smart cleaning with a controller at 30.
* **Tank health** (`TankHealth.Compute`): a score from average comfort, stress, food, water and
  cleanliness (minus 10 for each critical alert), per-species comfort and the temperatures and
  humidities they sit in against what they like. Alerts carry an `AlertCategory` so the Health
  screen can group them.
* Saved from version 10. Also fixed: feeders used to add humidity as if they were misters.

## Generated maps and sandbox rules (Phase 4)

`MapSettings` holds everything that decides a map: the biome, a 64-bit seed (typed words are turned
into a number with FNV-1a, so "froggy" is the same map everywhere), the tank size and three sliders
(hills, water, plants, 0 to 2). `MapGenerator.Generate(world, settings)` builds the ground from the
"mapgen" random stream with value noise shaped per biome: classic hills, rainforest pools, desert
dunes (stretched, folded noise), a riverbank stream (a sine curve dug below the water line), islands
(the water line cuts the noise, with one guaranteed island) and a volcanic cone. Six more came in save
version 74: cloud forest (a slope cut into steps by `Terrace`), mangrove (channels where a noise field
crosses zero), canyon (terraced cliffs either side of a stream running front to back), savanna (a
waterhole and rock outcrops), snowy peaks (folded noise along the back; the sand layer is painted as
snow) and cavern (a lake and random stalagmite cones). The classic biome
with normal sliders is exactly the starter tank of earlier versions, so old seeds are unchanged.
`World.CreateTank` adds the biome's room conditions, style set, devices (moved onto dry land if
needed) and starting species. A map code (`FTMAP1:biome:seed:size:hills:water:plants`) rebuilds the
same map on another computer.

`World.Rules` is a set of sandbox switches (`SandboxRules`) that turn parts of the simulation off:
needs, climate comfort, loneliness, stress, old age, dirt and feeder supply. Each system checks
`World.Has(rule)`, which is false whenever money mode is on, so money games always run everything.

## Scenarios (Phase 4)

`Scenarios.All` lists the built-in scenarios. Each `ScenarioInfo` gives a map (`MapSettings`), the
starting frogs and money (or the sandbox with its rules), a time limit in simulated minutes, how many
escapes are allowed, and a list of goals (`ScenarioGoal`: frogs, species, money, reputation,
visitors, hybrids, mutations, registered species, building parts, tank health held for some
minutes, or minutes survived). `Scenarios.Start` makes the world and puts a `ScenarioState` in
`World.Scenario`. `ScenarioSystem` runs once a second: a goal stays ticked once reached; all goals
ticked wins (3 stars within half the time limit, 2 within four fifths, else 1); time running out,
too many escapes or no frogs left loses. The game keeps the best stars per scenario in PlayerPrefs.

## Sharing files (Phase 4)

`MapFile` copies a tank's ground exactly (every height and layer), the room, style, devices and
parts, and `MapFile.CreateWorld` starts a game on it. `SpeciesFile` carries a registered species'
name and type with a female's and a male's genes; `AddTo` registers it in another tank and adds the
pair. `ShareText` packs both as text with a fingerprint and tells shared texts apart by prefix. In
the game, `SharedFiles` lists the "shared" and "blueprints" folders and the Files window uses them.

## Settings and keys (Phase 4)

`GameSettings` (Game assembly) holds the player's settings in PlayerPrefs, never in saves: the
keys, menu size, colour-blind colours, high-contrast menus and camera speeds. Code never asks for a
key directly: it calls `GameSettings.Pressed(GameAction.X)` or `Held` from `Update`, or
`IsKeyEvent` from `OnGUI`, and shows `KeyFor(action)` in hints. Those return false while a text box
has the keyboard or the Settings window is waiting for a key. `KeyBindings` keeps two keys per
action, stores them by name, and never lets one key do two things. To add an action, add it to
`GameAction` with a default key and a name; old settings keep working. Colours for good, so-so and
bad come from `GameSettings.Good`, `Warn` and `Bad` so the colour-blind setting reaches them.

`SaveCompatibilityTests` keeps a frozen sample of every save version and of each shared file
format (see `docs/SAVE_FORMAT.md`).


## Frog playground (Phase 5, part 1)

* **Pieces** are ordinary parts (`PartKind.Slide`, `SpiralStairs`, `AirTunnel`), so they snap, stack,
  save and go into blueprints and map files with no extra code. `Playground.All` adds what makes them
  playground pieces: a route (`RidePoint`s in the piece's own space, each with a speed and an optional
  wait), how many frogs fit at once, how much boredom a ride takes away and whether it uses power.
  `PartStore.PlayPieces` lists the pieces in the tank. Money mode needs the Frog playground research.
* **Boredom** (`AgentStore.Play`, `NeedsSystem`): rises only while the tank has a piece, at
  `Playground.BoredomRate` (froglets and juveniles faster, elders slower, bold frogs faster). With no
  pieces nothing changes, so old tanks play exactly as before. After a ride, `Fun` starts at 1 and
  fades over 90 seconds, adding up to 0.06 comfort.
* **Choosing** (`BrainSystem`, goal `Play`): scores 0.16 to about 0.6 once boredom passes 0.35
  (bold frogs higher), so hunger, thirst, sleep and stress always come first. `FindPiece` keeps the
  piece already chosen, or picks the cheapest of: distance, plus a fixed per-frog liking for each piece
  (`Favourite`, 0 to 3 m), plus 1.5 m per rider. Full pieces are skipped, and shy frogs (boldness under
  0.35) skip pieces with a rider or a crowd at the entry. The frog walks to the entry and boards when
  there is room, otherwise it waits its turn.
* **Riding** (`Playground.Advance`, from `MovementSystem`): a riding frog has `RidePart` set and
  `RideTime` counting up. `RidePath` turns the route into tank space for that placed piece: a hop from
  the ground to the piece's base, the route (sized and turned with the piece), and a drop to the ground
  at the end, so pieces stacked on platforms work. The brain skips riding frogs. If the piece is removed
  mid-ride the frog is put down where it is. The game draws riders at the route's height and spins them
  when they go fast (tumbling out of the tunnel, leaping off the stairs).
* **Chains**: on landing, if the frog is still a little bored and lands within 0.75 m (times the
  piece's size) of another piece's entry with room, it starts that ride straight away. Pieces snapped
  end to end line up their exits and entries, so they chain.
* **Money**: tunnels use 0.02 a second while a frog is inside. Appeal gains 1.5 per piece (up to 10)
  and 3 per frog riding (up to 8). `World.PlayRides` and `PlayChains` count rides for tests and are
  not saved.
* Saved from version 13.

## More playground pieces and traits (Phase 5, part 2)

* **Elevator** (`PlayInfo.Elevator`): the car runs on its own timetable (`Playground.ElevatorPhase`:
  3 s at the bottom with the doors open, 3.5 s up, 4 s at the top, 3.5 s down; each lift is offset by
  its id), so it needs no saved state and the game draws the car from the same numbers. Frogs board
  only while the doors are open, stand in the car (each in its own spot), and get off at the front
  when the doors open again after a trip up. Three fit; when a third squeezes in, every rider gets a
  little stress (`World.PlaySquabbles` counts these).
* **Teleporter pads**: pads pair up in the order they were placed (`Playground.PartnerOf`: first with
  second, third with fourth), so blueprints and map files keep the pairs without new data. A ride
  charges on pad A, jumps in no time to pad B (a route point with infinite speed) and hops off B's
  front. A lone pad cannot be used and shows one grouped Info alert (`AlertSystem.UnpairedPadCause`).
  Removing either pad mid-trip puts the frog down where it is.
* **Traits** (`Playground.StyleFor`): long-legged frogs (the long legs mutation) bound up the slide
  ladder and the stairs in a couple of leaps (`JumpRoute`). Frogs with sticky toe pads (every tree
  frog, `FrogSpecies.LikesPerches`) or claws may climb back up a slide the wrong way for a second go
  (`StickyRoute`); which slides a frog does this on is fixed by `BrainSystem.Favourite`, so each frog
  has its own habits without saving anything.
* **Noise**: powered pieces (tunnel, elevator, teleporter) with a rider bother shy frogs (boldness
  under 0.35) within 1.5 m: 0.1 less comfort (`NeedsSystem`).
* Teleporters need the Teleporters research (5 points, $300); the elevator comes with Frog playground.
* Saved from version 14 (same layout as 13; the new part kinds are what changed).

## Tutorial (Phase 5, part 3)

* The steps live in the simulation (`Simulation/Core/Tutorial.cs`), so they are tested without
  Unity. Each `TutorialStep` has a title, text (a function of the world, so money mode can say
  "research it first") and a `Done` check that looks at the tank, at `TutorialEvent` flags the game
  reports (camera moved, frog clicked, Health opened, sped up, saved), and at `TutorialCounts` taken
  when the step started (water points, cover parts, insects, feeders, playground pieces, eggs and
  tadpoles). So "dig a pool" wants six more points under water than the tank had, not the pool it
  started with. A new tank (new game or load) is counted afresh.
* `TutorialProgress` holds the step, the events seen, and Finished/Hidden. A done step shows its
  praise for 2.5 real seconds, then moves on. It is written as one line of text
  (`"food;9;0;0"`: step id, events, finished, hidden) under the PlayerPrefs key
  `FrogTerrarium.Tutorial`, separate from Settings. It is not in saves, so no new save version.
* Step text names keys as `{key:Speed2}`; `GameHud.Tutorial.cs` swaps in the player's own key.
  The HUD checks the step in `Update` (not `OnGUI`) and draws the panel at the bottom right,
  sliding left of an open inspector. Settings has **Restart tutorial** and, when hidden, **Show
  tutorial**.

## Frog looks, moves and sounds (Phase 5, part 4)

* Everything is made from code, so there are no downloaded assets to license, and genes can
  reshape it later. The engine-free parts live in `Simulation/Looks` and are tested with plain .NET:
  * `FrogBuild` holds the proportions of each genus (snout, eyes, waist, legs, toe pads), and
    `FrogSculpt` models the body from them like clay: soft lumps melted together, with eye sockets
    and lid rims, turned into a mesh by casting rays from the spine. `FrogLimbs` makes each leg as
    one piece, laid out straight. Both come in three levels (close, middle, far), are made the first
    time they are needed, and are kept. `FrogShapes` still has the ball, horn and tadpole tail.
  * `FrogMoves` gives `FrogPose` (back-leg stretch, front-leg reach, lift, pitch, splay, squash) for a
    hop, a swimming kick, sitting and sleeping, plus breathing, blinking, the calling throat and the
    tadpole tail swish. Every move is a smooth function of a phase from 0 to 1.
  * `SoundSynth` makes every sound as samples: each species' call from its voice numbers
    (`FrogSpecies.CallPitch`, `CallPulses`, `CallRate`, `CallPurity`; hybrids blend them), and the
    other sounds (`SoundKind`). It has its own small noise maker and never uses `World.Random`.
    Calls are made like a real frog's voice (source and filter): a train of slightly uneven clicks
    (slow for a rough croak, at the pitch for a pure hoot) rings two resonators at `CallPitch` and
    2.3 times it, plus a low body ring for rough voices. Rough voices split each note into a
    "rib-bit". `Call(sp, seed)` gives a different take per seed (`CallTakes`), and
    `Call(sp, seed, 1)` a single croak. `Call(sp, CallKind, take)` gives the kinds of call a frog
    has (Song with a note more or less per take, a fast rival Trill, a low Chuckle, a single Croak,
    a rising scared Squeak) and the note rate it used; `VoiceOf(id)` gives each frog its own voice
    (about 7% higher or lower). Sounds that play often must not pop: `Make` starts and ends every
    clip at silence (tested in `LooksTests`). Splashing, eating, laying eggs, dripping water and
    pressing a button are silent, because short wet sounds and taps are heard as pops.
* `Game/FrogRenderer` poses each frog every frame: a uniform-scale root (position, facing, pitch
  about the hips), the body, eyes with lids that blink, and legs whose three bones are slerped
  between folded, stretched and kicking poses, with hands and feet planted on the ground. The
  shader bends the one-piece leg along those bones (`FrogLegBend`, copied in C# as
  `FrogLimbs.Bend` for tests). Then teeth, claws, the throat sac and the tongue. The hop phase advances by distance covered,
  so faster frogs hop more often. Drawn with GPU instancing in batches of one shape and one colour.
* `Game/FrogAudio` turns the sounds into clips once (a species' calls are worked out on a helper
  thread by `PrepareVoice` as soon as one of its frogs, or a new hybrid or mutant, is first seen, and
  a frog whose calls aren't ready yet just keeps quiet that once, so making them never stalls a
  frame), plays them from a pool of 12 positional
  sources, starts calls for settled adult males (at most 4 at a time; others of the same species
  answer more readily for 5 s, a chorus), lets any nearby awake grown or juvenile frog give a single
  short croak or chuckle now and then, sometimes trills when answering a rival, squeaks when
  startled, plays each frog in its own voice, picks a random take of each call or sound so repeats differ, and notices
  rides starting. A sound is never cut off to
  make room for another (that clicks): if all 12 sources are busy the new one is left out, and a band
  part that stops fades out over 0.25 s.
  `ThroatOf(id)` tells the renderer how full a caller's throat is. Volume and Background are new
  settings (PlayerPrefs, not saves). Nothing here changes the save format.

## Background music (music plan, part 1)

* `Simulation/Looks/MusicDirector.cs` (engine-free, tested) decides when music plays and its
  `MusicMood` (Title, Day, Night, Building, Awakened) from `MusicCues` read each frame. A piece plays, then
  15 to 40 s of quiet (at most 8 s while building; it was 2 to 6 minutes, which sounded like the
  music had stopped); the title theme repeats; leaving the title
  fades it and waits 10 s; a playing frog band fades the music out and holds the rest; paused play
  is half as loud. Each piece's seed comes from the tank's map seed and the piece number.
* `ScoreComposer` writes a `Score` (notes with start, length, pitch, velocity, instrument, pan) from
  a mood and seed: key, tempo by mood, chord progressions, a left-hand pattern held as if pedalled,
  and a two-bar motif answered and varied over A A B A sections. Every note is in the key.
* `ScoreRenderer` plays a score into 32 kHz stereo 16-bit samples: a code-made piano (overtones
  that fade, stiff-string stretch), a Freeverb-style room echo, then evened out to a set peak.
* `Game/GameMusic` asks the director each frame, renders new pieces with `Task.Run`, and mixes
  tracks itself in `OnAudioFilterRead` (fades, resampling to the output rate). It dips under audible
  frog calls (`FrogAudio.AudibleCalls`). `GameSettings.Music` is the new Music slider (PlayerPrefs).
  Nothing here changes the save format. `GameMusic` keeps its silent source at top priority and starts
  it again if anything stops it (Unity stops every sound when headphones are plugged in or out).

* Part 2, recorded instruments: `MusicBank` (plain C#) holds 20 instruments cut from the free
  GeneralUser GS SoundFont by `tools/MusicBank` into `Resources/FrogTerrarium/Music/MusicBank.bytes`
  (11 MB, 32 kHz). `SoundFont` is a small SF2 reader used only by the tool. `ScoreRenderer.Render`
  takes the bank and plays each note like a SoundFont player (zone by key and loudness, pitch by
  resampling, loop while held, volume envelope, darker when soft); without it, the code-made piano.
  `GameMusic.Bank` loads it once from Resources.

* Part 3, moods with colour: `ScoreComposer.Compose(mood, seed, MusicColour)` picks a lineup (lead,
  a second lead for the B section, hands, and optional pad, bass, bells and percussion) from the
  mood, then the season (winter bells, spring woodwinds, summer guitar, autumn cello) and the biome
  (rainforest marimba and hand drums, desert guitar and more minor keys, riverbank harp, island
  steel drums, volcanic low strings and toms, cloud forest flute, mangrove clarinet or bassoon, canyon
  guitar and flute, savanna kalimba and hand drums, snowy bells and harp, cavern drifting pad and cello). Notes are moved by octaves into each instrument's
  range (`RangeOf`); `ScoreRenderer.TrimDb` evens out how loud each recording is. `Score.Lineup`
  names who plays. The title theme ignores colour.

* Part 4, reacting to the game: `MusicMoments` watches the game's own counters (story chapter and
  beat, `Requests.Completed`, discovered mutations and hybrids) and returns a `Sting` (Discovery,
  Quest, Chapter, Milestone); the first look after a load only remembers. Menus call
  `GameMusic.Cheer()` for milestones (research, contracts, upgrades). `ScoreComposer.ComposeSting`
  writes a 2 to 5 second flourish in the key of the music playing; the piece dips under it, and
  stings are at least 6 s apart. `MusicMoments.Trouble` (a critical alert) brings in a looping
  tension layer (`ComposeTension`: pizzicato heartbeat, low cello, uneasy strings), rendered once
  per tank with `forLooping` so it has no end fade. Building already has its own mood.

* Part 5, the band: `MusicSynth.Compose` now picks a `BandGenre` (rock, swamp blues, surf rock,
  reggae, lullaby; techno and drum and bass once awakened frogs have a dynamo) with its own
  tempo, length (`Song.Bars`: 16 with a verse and chorus, 12 for the blues, 8) and swing.
  `BandScore` writes each part's notes for the genre and `RenderRecorded` plays guitar, bass and
  drums on the music bank, folds the ring-out over the start so the loop is seamless, and makes it
  mono at the band's 22 kHz. Vocals stay code-made in the singer's own voice, now with syllables
  (a consonant onset and a vowel glide). `FrogAudio` makes recorded stems on another thread and
  each instrument joins in when its stem is ready.

* Part 6, the title theme: `ScoreComposer.ComposeTheme` is a hand-written original tune in F major
  ("Time for Frog": a hopping clarinet melody over a bouncy piano, wood-block tick-tock for the
  title's clock, a flute middle section), exactly `ThemeBars` bars. `ScoreRenderer.RenderLoop` lays
  the ring-out over the start so the title loops seamlessly.

* Alternative reality: an awakened tank's mood is `Awakened`, whatever the time of day.
  `ElectroComposer` writes the pieces and `ElectroRenderer` makes their sound (synthesizers and a drum
  machine from maths, echoes, room, and the kick pushing the synths down). `ElectroComposer.PartOf`
  splits the stages into parts, and a new part changes the music at once: dark electro (stages 0-1);
  techno, drum and bass and dark electro in turn (2-4); drum and bass and techno (5-6); drifting synths
  with no drums (7). At night pieces are darker. The tension layer keeps out of the way of the beat.

## Crash reports and playtest stats (Phase 5, part 5)

* `Simulation/Core/Playtest.cs` (engine-free, tested): `PlaytestLog.Header` and `Row(loop)` make one
  CSV row about the tank (always with dots for decimals), and `PlaytestLog.Clock` says when a row is
  due (straight away for a new tank, then every game minute). `CrashReports` builds the report
  text, the file name (`crash-YYYYMMDD-HHMMSS.txt`), a signature so a repeating error writes one
  report, and which old reports to delete (the newest 20 are kept). (Named `CrashReports` because
  Unity already has a `CrashReport` class.)
* `Game/Diagnostics` listens to Unity's log. On an exception, error or failed assert it writes a
  report to `<persistentDataPath>/crash-reports`, with short facts (game and Unity version, system,
  graphics, memory, screen, tank size and mode) and the last 30 log lines. It never includes
  folders or account names. The HUD shows a note for 30 seconds with "Open folder".
* Playtest stats are off unless the player ticks **Record playtest stats** in Settings
  (`GameSettings.ShareStats`). Rows go to `<persistentDataPath>/playtest/playtest-<start time>.csv`,
  one file per session. Nothing is uploaded: there is no server, and sharing is the player's choice.

## Rendering (graphics part 1)

The game draws with Unity's **Universal Render Pipeline (URP)** in linear colour.

* `Assets/Settings/Rendering` holds the pipeline asset (HDR, 4x MSAA, soft shadows with 4
  cascades over 60 units, depth and opaque textures for the water) and its renderer.
  `ProjectSettings` is not kept in git, so `Editor/RenderPipelineSetup` points Unity's fresh
  settings at that asset whenever the editor starts and before every build, switches on linear
  colour, adds screen-space ambient occlusion to the renderer, and re-links any material whose
  shader went missing. If the asset cannot be read it builds an equivalent one from code.
* Materials in `Resources/FrogTerrarium` use `Universal Render Pipeline/Lit` (colour slot
  `_BaseColor`, see `GameMaterials.ColourProperty`) or one of our shaders in `Assets/Shaders`:
  `Terrain` (vertex colours plus noise grain and bumps, lit with shadows and SSAO), `Water`
  (refraction from the opaque texture, depth absorption, Fresnel reflection, lamp glint, soft
  shore), `Glass` (two-sided, Fresnel reflection), `Mist` (soft depth-faded puff) and
  `Backdrop` (the room gradient used as the sky).
* `Game/TankVisuals` makes the lamp (main light, soft shadows) and a cool fill light, the room
  colours (skybox, trilight ambient and a code-made reflection cube map with a soft lamp patch,
  all from the style set's backdrop colour), the glass walls, metal frame and wooden stand (rebuilt
  when the tank grows), and a global post-processing `Volume`: ACES tonemapping, colour
  adjustments, white balance, bloom, vignette and Bokeh depth of field. Focus follows the orbit
  camera's distance; it only runs with the macro or tilt-shift lens (`MacroLens.Blurs`), so normal
  play is sharp everywhere. The Settings window's "Camera focus blur" (`GameSettings.DepthOfField`)
  switches it off for those lenses too.

## Frog skin and eyes (graphics part 2)

* `Simulation/Looks/FrogSkin` works out a `SkinLook` for each frog: back, marking, belly, toe and
  iris colours, how much of each kind of marking it has (spots, blotches, flank bars, lip stripe),
  warts, gloss, pupil shape and a pattern seed. It comes from the species numbers in
  `FrogSpecies` (blended for hybrids by `FrogSpecies.Blend`), colour mutations (albino, blue,
  melanistic), the colour gene, old age, and the frog's id (the seed). Nothing new is saved: the
  same frog always gets the same look.
* `Shaders/FrogSkin` paints the body, leg bones, feet and tadpoles from those numbers, which
  arrive per instance (`_SkinBack`, `_SkinMark`, `_SkinBelly`, `_SkinPattern`, `_SkinToe`,
  `_SkinExtra`; `_SkinMark.a` says which piece: 0 body, 1 leg, 2 eyelid or horn, 3 tadpole). It
  draws the mouth line, pale belly, lip stripe, eardrums, nostrils, leg crossbands, toe colour,
  spots and blotches (noise in the frog's own space, moved by the seed), bump-mapped warts, a fine
  grain that fades out with distance, a wet highlight on top of URP's lighting and a little light through thin skin.
* `Shaders/FrogEye` paints a whole eyeball whose +Z looks outwards: an iris with fibres and
  veins, a wide or slit pupil (`_EyeIris.a`), a very shiny wet surface and the lamp's glint.
* `Game/FrogRenderer` keeps one skin batch per shape and one eye batch, and sends the numbers
  with `MaterialPropertyBlock.SetVectorArray` in chunks of up to 1023. Per-instance arrays are
  not colour-converted by Unity, so it turns colours linear itself. If the skin materials are
  missing it falls back to the old plain colours.
* `tools/FrogPreview` draws frogs with this same code without opening Unity (see its README).

## Smooth motion (graphics part 5)

* The simulation moves everyone 30 times a second; the screen draws more often. Before each
  movement step, `MovementSystem` calls `AgentStore.RememberPositions`, which copies `PosX/Y/Z`
  into `PrevX/Y/Z`. These arrays are for drawing only: they are not saved (loading a tank sets
  them equal to the positions), so the save format did not change.
* `SimulationRunner` sets `Game/RenderClock.Alpha` each frame from the movement system's
  `Entry.Alpha` (how far it is towards the next step). Everything that draws an agent asks
  `RenderClock.PositionOf`, which blends the two positions with `Simulation/Looks/SmoothMotion.Smoothed`.
  An agent that moved more than `SmoothMotion.SnapDistance` in one step (a teleporter) is drawn where
  it is, with no slide.
* Turning: `FrogRenderer` and `InsectRenderer` keep each animal's heading and turn it towards
  its velocity with `SmoothMotion.TurnToward` (short way round, eased, never overshooting). An animal
  that stops keeps facing the same way; one that has never moved gets its own direction.
* Hops: the simulation moves a frog at a steady speed. `SmoothMotion.HopTravel` makes the drawn frog
  cover 85% of each hop while airborne and the rest in a short landing slide, so it is drawn
  slightly ahead of its simulated spot (`SmoothMotion.HopLead`, at most a fifth of a hop), meeting it
  again at the start of every hop. The lead is eased, so stopping or turning never makes a frog
  jump. Long-legged frogs also hop higher.
* Rides, bands and games: riders interpolate like everyone else; a frog in an elevator stands
  on the car floor worked out for the frame, so it moves exactly with the car `PartView` draws.
  `Gatherings.State` adds the time since the last movement step to a band's or match's time,
  so beats, balls, pucks and paddles move every frame instead of 30 times a second.
* All of this is CPU maths on numbers the game already had: no new shaders or render features,
  so the Simple graphics fallback and Tim's Snapdragon laptop are unaffected.

## The room and the back wall (graphics part 6)

* `Shaders/Backdrop` (the sky) now draws a whole room around the tank. The room's look lives in
  `Shaders/RoomBackdrop.hlsl`: for each sky pixel it follows the line of sight from the camera's
  real position to the room's floor, ceiling or a wall (a box 120 by 104 units, floor at
  `TankVisuals.FloorHeight`), so the room shifts as you orbit. Everything is drawn with soft
  edges (out of focus) from maths, no textures: a living room (window, curtains, cat, bookshelf,
  TV, lamp, sofa, doorway) or a frog shop (shelves of glowing tanks, counter, OPEN sign, shop
  window onto the street), people walking past, the view outside, and the season's weather.
  `_RoomOn = 0` gives the old gradient. The same file compiles as GLSL for the preview tool in
  `tools/RoomPreview` (so: decimals on every number, no casts, no `fmod`).
* `Simulation/Looks/RoomLooks` turns the computer's date and time into a `RoomLook`: season
  (northern hemisphere), holiday (winter lights 1 Dec to 6 Jan, Halloween 15 to 31 Oct),
  daylight, lamps, sky, ground and tree colours, and how busy the room is (the shop is busiest
  9 to 18). `RoomLooks.KindFor` reads the "Room behind the glass" setting: Automatic is the shop
  in money mode, home otherwise. Since save version 32 there are six more rooms (`_Kind` 2 to 7):
  classroom, lab, museum, cabin, beach house and Frog Fair tent, each drawn by its own function in
  `RoomBackdrop.hlsl` with its own floor and ceiling. `RoomLooks.WallColour` gives each its wall
  colour and `RoomLooks.IsHomely` says which keep home hours (home, cabin, beach house, greenhouse,
  ship's cabin) rather than opening hours. Save version 76 added six more (`_Kind` 8 to 13):
  greenhouse, library, ship's cabin, concert hall, diner and space station. Their floors and ceilings
  are in `RoomFloorMore` and `RoomCeilingMore`. `RoomLooks.IsFurnished` says which rooms get the real
  furniture of `RoomProps` (the homely ones and the library).
* `Simulation/Looks/BackWallShapes` builds the panel behind the back glass, shaped in depth, one
  kind per style set (rock face, cork bark, sandstone layers, river stones, lava rock). It sits
  just outside the glass, so frogs and parts never touch it.
* `Game/RoomView` (added by `TankVisuals`) passes the room look to the sky material every few
  seconds and `_RoomTime` every frame, and draws the panel with its own copy of the Nature
  material. `RoomLooks.BackWallFade` fades the panel (Nature's new `_Fade`, a scattered pixel
  clip in the colour and depth passes) as the camera swings behind the tank, then hides it.
* The table now has legs down to the room's floor.
* Settings (stored with the other settings, not in saves): `GameSettings.Room`, `Decorations`
  and `BackWall`. Nothing in the save file changed.
* Cost on weak chips: one extra mesh of about 4,600 corners and arithmetic in the sky shader; no
  render textures or new effects. Simple graphics (`_FrogSimple`) skips the falling snow and
  leaves.

## Tables (room upgrades, tables 1)

* `TankLooks.Tables` lists the tables the tank can stand on (0 basic table, 1 aquarium cabinet,
  2 rustic log table; add new ones to the end). `World.Table` and `Economy.TablesOwned` are saved
  from version 28. `TankLooks.UseTable` buys a table in money mode (once) and switches to it; in the
  sandbox every table is free. Tables are looks only.
* `Simulation/Looks/TableShapes` builds each table in real metres (so the Nature shader's wood grain
  and bark come out the right size) from the top, where the tank stands, down to the room's floor.
  Longer tables get more legs (`LegsAlong`) or more cabinet doors (`Doors`).
* `TankVisuals.BuildTable` draws it with its own copy of the Nature material, scaled by
  `TableShapes.UnitsPerMetre`, and rebuilds it when the tank grows or another table is chosen. If the
  Nature shader can't run, the old plain box table stands in. One mesh of a few hundred to a few
  thousand corners: nothing new for weak chips.
* The table buttons are in the Build menu's Tank tab, on the Table page.

## Back walls and the room, per tank (room upgrades, backdrops 1)

* `BackWallShapes` now has nine panel kinds: the five style-set panels plus jungle roots (bark tubes
  over dark earth), temple ruins (Nature `Blocks` with pillars, a ledge and a carved frog face),
  mushroom cave (glowing `Glow` caps on `Plastic` stalks) and waterfall rock (shiny `Plastic` water
  sheets in worn channels). `Build(kind, style, width, height)`; `ForStyle` picks a style's own.
* `TankLooks.BackWalls` is the menu list (0 "Match the style", then one per kind; the four new ones
  cost money in money mode, `Economy.BackWallsOwned`). `World.BackWall`, `BackWallHeight` (40 to
  100%), `BackWallHidden` and `Room` are saved from version 29; before that the room and the panel
  on/off were computer settings (`GameSettings.Room` and `BackWall`, now gone).
* `RoomView` rebuilds the panel when the kind, style, size or height changes. Shared map files are
  format 4 when these (or the table) differ from a new tank's.

## Picture back walls

* Kinds 9 to 11 of `BackWallShapes` are realistic pictures: sunken ship, city skyline and outer space (`IsPicture`).
  The pictures are ours, painted by maths: `tools/BackWallPainter` has the recipe for each (`ship.glsl`, `city.glsl`,
  `space.glsl`) and its README says how to paint them again. They are the game's only image files, in
  `Resources/FrogTerrarium/Walls`, 8192 by 1024 pixels for 48 by 5 units, and their left edge meets their right edge.
* `BackWallPictures.Place` says which part of the picture is where on a panel: the middle of a one-piece wall shows the
  middle, sections carry the picture on from one to the next, and a low wall shrinks it a little and then cuts the top.
* `BackWallPictures.Near` (written by `depth.py`) is a small map of how near things are. The panel is raised by it, so
  the hull and the mountains stand out (the city stays flat, or its towers would lean; only its river comes forward), and deep relief, the wall brush and the living wall work as usual.
* `Surface.Picture` (14 in `Nature.shader`) shows the texture `_Picture`. The picture has its own light and shade, so
  the room's light falls on it almost as if it were flat; its last number is how much it shines by itself, and its
  brightest spots (lit windows, stars) glow at night. `RoomView` loads a picture when a wall first needs it and lets it
  go when none does.
* Bought like the others (`TankLooks.BackWalls` 10 to 12), saved from version 77. Look at them without Unity
  with `tools/RoomPreview` (the last number of a scene is the wall kind).

## More tables, finishes and add-ons (room upgrades, tables 2)

* `TankLooks.Tables` gains the modern white table (glossy slab, black steel legs, a shelf) and the
  stack of books (a board across piles of old books, made from boxes in `TableShapes.Books`).
* `World.TableFinish` (`TableShapes.Finishes`: a colour for the table's paintable parts, through
  `TableShapes.BaseColour(table, finish)`) and `World.TableAddOns` (bits: desk lamp, potted plant,
  coffee mug, cricket tub, spray bottle, built into the table mesh at `TableShapes.AddOnSpot`, on the
  overhang beside the glass) are free looks, saved from version 31 and in map format 6.

## Living wall (room upgrades, backdrops level 4)

* `BackWallShapes.Build(..., living: true)` grows plants over the panel: moss cushions (squashed
  balls, more low down), fern clumps (blades fanning out from a crack) and vines trailing from the top
  edge with leaves along them. Plant colours are their own (paint 0), whatever the rock. Everything
  stays behind the glass (z above 0) and below the panel's top; the biggest deep, living wall still
  fits one mesh.
* `World.BackWallLiving` and `Economy.LivingWallOwned` ($300 once, `TankLooks.UseLivingWall`), saved
  from version 34 and in map format 7. `RoomView` rebuilds the panel when it changes.

## Back wall sections (buildable backdrop part 1)

* The back wall can be split into 1 to 4 equal sections side by side (`World.BackWallSections`), each
  with its own theme and height (`World.SectionWalls`, `World.SectionHeights`; entry 0 is the old
  `BackWall` and `BackWallHeight`, which now read and write it). `TankLooks.SetWallSections` ($250 once
  in money mode, `Economy.WallSectionsOwned`) copies the left neighbour into a new section, so a split
  changes nothing until a section is changed. `TankLooks.UseBackWall(w, section, theme)`,
  `SetBackWallHeight(w, section, percent)`, `BackWallKind(w, section)` and `SectionSpan` (where each
  section sits) work per section. Deep relief and the living wall apply to the whole wall.
* `BackWallShapes.Build(..., variant)` shuffles the rock for each section (variant 0 is the old
  layout), so two sections of one theme never look copied.
* `RoomView` keeps four panels, one per section with its own material (for its colour), and rebuilds
  them when a fingerprint of size, style, relief, living wall and each section's kind and height
  changes. Saved from version 35; map format 8 when the wall is split.

## Wall brush (buildable backdrop part 2)

* `World.WallSculpt` (`Simulation/Building/WallSculpt.cs`) is a grid of points 0.4 apart over the
  whole back wall (all sections), each -127 (carved back) to 127 (pushed out towards the glass).
  `Apply(WallBrush, x, y, radius, strength, dt)` is a soft round brush: push out, carve, smooth or
  erase. It keeps its own undo and redo (`BeginStroke`, `EndStroke`, `Undo`, `Redo`, `Clear`), and
  `Version` goes up at every change. `World.ResizeTank` keeps the shaping in place by the middle.
* `BackWallShapes.Build(..., sculpt)` takes the shaping at each point of the panel: pushed out moves
  the surface towards the glass (never closer than 0.04), carved moves it back by up to
  `CarveDepth` (the panel's back moves back to make room) and darkens it. Roots, mushrooms,
  waterfalls and plants follow the new surface.
* `ToolController` has `Tool.SculptWall` and `WallBrushMode`; the cursor is where the mouse ray meets
  the plane of the back glass (`WallPoint`), and `DeviceView.DrawWallRing` shows the brush.
  Ctrl+Z / Ctrl+Y undo the wall while the wall brush is the tool. `RoomView` rebuilds the wall at
  most every 0.12 s while it is being shaped. The Build menu's Tank section has the Wall brush
  button ($200 once in money mode, `Economy.WallSculptOwned`), the four modes, size, strength and
  Clear shaping. Saved from version 36; map format 9 when the wall is shaped.

## Side walls (buildable backdrop part 3)

* `World.SideWalls` (bits `TankLooks.SideWallLeft` 1 and `SideWallRight` 2) puts a wall panel behind
  each chosen side glass, as deep as the tank. Each matches the back wall section next to it
  (`TankLooks.SideWallSection`: its theme and height), with deep relief and the living wall, but not
  the wall brush's shaping. The front glass is never covered. `TankLooks.SetSideWalls` ($150 once in
  money mode, `Economy.SideWallsOwned`).
* `RoomView` builds them with the back wall (turned 90 degrees, front facing into the tank) and fades
  each with `RoomLooks.BackWallFade` along x, so the one on the side you look in from disappears.
  "No back wall" takes them away too. Saved from version 37; map format 10 when there are any.

## Wall features (buildable backdrop part 4)

* Four more back wall parts (`PartInfo.OnBackWall`), shapes in `MadeShapes.WallFeatures.cs`:
  `WallWaterfall` (damp, shady, and frogs drink from its pool: `PartInfo.Drink`), `WallCave` (cover
  and deep shade), `BaskingRock` (`PartInfo.Warmth`: `EnvironmentSystem` pulls nearby air toward
  ambient + warmth) and `CricketColony` (`PartInfo.Colony`).
* `PartStore.DrinkAt` / `DrinkSpots` mark the pools on the part map; `NeedsSystem` lowers thirst
  there and `BrainSystem`'s drink branch walks to the nearest water or pool (`FindDrink`).
* `CricketColonySystem` lets out crickets every 30 s while there are fewer than 2 per frog.
* Waterfall, cave and rock are also playground spots (sit under, hide, bask). In money mode they need
  the Wall features research. Saved as normal parts; version 38 marks saves that may hold them.

## Bowfront tank (buildable backdrop part 5)

* `World.Bowfront` (0 flat, 1 bowfront, 2 deep bow; `TankLooks.SetBowfront`, $300 once in money
  mode, `Economy.BowfrontOwned`). Looks only: the frogs' ground stays the same rectangle.
* `BowShapes` (engine-free) gives the curve: `Depth` (a share of the tank's length, capped so the
  glass stays on the table top), `Offset` (a smooth arc, 0 at the corner posts) and `Outward`.
* `TankVisuals` draws the front glass and the front top and bottom rails along the curve;
  `TerrainView` fills the space between the ground's front edge and the glass with a sand and
  pebble bank ("Bowfront Sand") and a soil face behind the glass. Saved from version 40; map format 11.

## Round tanks and tall glass

* `World.Round` (`TerrainGrid.Round`, `TankLooks.SetRound`, $600 once in money mode) makes the tank a circle of radius
  `HalfSizeX`. The ground is still a square grid, but only points inside the circle count: ask `TerrainGrid.Contains`,
  `Inside` or `KeepInside` instead of comparing with the half-sizes, and `Area` instead of multiplying them.
  `TankSize.Radius` gives each size about the floor space of its rectangle.
* `World.Reshape` changes the shape or size. It refuses, naming a piece, if something would stick out; animals, devices and
  faction ground move in, and pieces on the back wall move along with it.
* The back wall reaches 75 degrees round each side of the back (`RoundShapes.WallArc`). It is built flat, then
  `RoundShapes.Bend` curves it and thins its two ends. Side walls and the bowfront don't apply to a round tank.
* `World.Glass` (0, 1, 2; `TankLooks.GlassHeights`, `SetGlass`, $350 once) is how tall the glass is. Fewer frogs climb out
  (`ClimbOutFactor`) and climbing frogs enjoy perches more (`PerchFactor`). The back wall grows with it.
* `TankVisuals` draws the round glass as four quarters and the frame as two rings; `TerrainView` pulls the outermost ground
  points in to the circle. Saved from version 79; map format 12.

## Mastery reward tables

* Tables 5 to 10 (`TankLooks.FirstRewardTable` on) are rewards, one per Mastery school: museum
  plinth (Showroom), lab bench (Breeder's Lab), tree stump (Wild Habitat), arcade cabinet
  (Funhouse), gear stand (Clockwork) and frog statue (Chaos). Their shapes are in
  `Simulation/Looks/TableShapes.Rewards.cs`.
* `TankTable.Keystone` names the keystone node that unlocks one. `TankLooks.TableOwned` is true
  while the tank has that keystone, and `BuildSystem` calls `TankLooks.UnlockRewardTables` each
  second so the table's bit in `Economy.TablesOwned` is set for good (it stays after a respec) and
  announces it. They cost nothing. A shared map shows its reward table but does not unlock it.
* Save version 33 keeps the version 31 layout; a version 31 or 32 save on table 5 or above is
  refused. Map format 6 already carries the table byte, and an older game refuses an unknown one.
  `TankVisuals` rebuilds the table when either changes.

## More tables (save version 76)

* Tables 11 to 16 (`TankLooks.FirstThirdSetTable` on) are bought like the first five: potting bench,
  travel trunks, treasure barrels, grand piano, giant toadstools and diner counter. Their shapes are in
  `Simulation/Looks/TableShapes.More.cs`, and each repeats its pieces as the tank gets longer.
* Rules for any table: the top is exactly the size of `TopHalf` at y = 0, nothing sticks out at the
  back or sides, and at most 5 cm sticks out at the front (`TableTests` checks this).

## Deep relief and the climbing wall (room upgrades, backdrops 2)

* `BackWallShapes.Build(kind, style, width, height, deep)`: deep relief reaches `DeepDepth` (1.4 m)
  back instead of `Depth` (0.6 m), with stronger shapes and big outcrops and hollows. Looks only.
  `World.BackWallDeep` and `Economy.DeepReliefOwned` (bought once, $200, `TankLooks.UseDeepRelief`)
  are saved from version 30; `RoomView` rebuilds the panel when it changes.
* Three new part kinds hang on the back wall, inside the glass: `WallLedge`, `VineNet` and
  `WallPlanter` (`PartInfo.OnBackWall`). `PartStore.Snap` turns them to face out and pushes them back
  against the glass (`ToBackWall`), they only snap side by side to each other, and `Check` refuses
  one that is anywhere else (`OnTheBackWall`). `World.ResizeTank` moves them back with the wall.
* They are playground pieces (`Playground.All`): bored frogs climb the vine, net or twig ladder, sit
  or rest up high, and leap down in front, using the same routes, rides, chains and fun as slides.
  Their shapes are in `MadeShapes.Climbing.cs`. In money mode they need the Climbing wall research.

## Bigger tanks (room upgrades, bigger tanks 1)

* `TankLooks.Sizes` gains Grand (44 × 24, $2,500) and Wall-length (64 × 28, $5,000). Frog capacity
  (`World.FrogCapacity`) and cricket capacity (`LifecycleSystem.InsectCapacity`) already grow with
  the floor, so a full wall-length tank holds about 120 frogs and 600 crickets; the plain .NET run
  takes well under a millisecond a tick for that.
* `RoomLooks.RoomHalfX/RoomHalfZ` copy the room's size from `RoomBackdrop.hlsl`; a test checks every
  size's table leaves space round it. The back wall panel of the biggest tank stays under 65,535
  corners (one mesh).
* The New game window shows the sizes three to a row.
* The room tank (80 × 36, $10,000) is the last size: the biggest whose table still leaves 15 units
  to walk round inside the room (so the room itself did not need to grow). Full, it holds about 190
  frogs and 950 crickets; the plain .NET run takes under a millisecond a tick for that.

## Tank builds (Phase 6)

`TankBuild` (in `World.Build`, saved from version 16) holds the tank's Mastery and the build tree
nodes it has taken. Mastery comes from visitors, discoveries, registered species, finished orders,
rides and shows, and healthy-tank minutes (money mode only); each Mastery level is one point. The
sandbox has every point. Six schools (Showroom, Breeder's Lab, Wild Habitat, Funhouse, Clockwork,
Chaos) have ten nodes each: nine small bonuses and one keystone that changes a rule.

Small nodes add to a `BuildStat`; the systems they change read `Build.Stat(...)` or
`Build.Times(...)` (1 plus the stat), which is 0 and 1 with no build, so a tank with no build plays
exactly as before. Keystones are checked with `Build.Has(TankBuild.StarFrog)` and so on.
`BuildSystem` does the build's own work once a second (healthy-minute Mastery, picking the star
frog, escaped frogs coming home with Open lid). Node numbers are saved as bits: never renumber them.

## Daily requests (Phase 6)

`RequestBoard` (in `World.Requests`, saved from version 17) holds the open requests. The game sets
`Requests.Today` from the computer's date every frame; the simulation never reads the clock. When the
day changes, `RequestSystem` hands out three requests for each day missed (up to three days back) and
one weekly request, using the "Requests" random stream and weighting kinds toward the tank's build.
Counted kinds (visitors, rides, shows, froglets, orders) are bumped by `Requests.Note` from the
systems where those things happen; kinds about the tank as it is (riders, parts, species, wishes) are
checked once a second, and the healthy streak once a minute. Requests only run in money mode.

## Play moments (Phase 6)

`MomentBoard` (in `World.Moments`) holds the small optional fun things. Systems call its `Note...`
methods when something happens (a ride ends, a band or match finishes, a froglet grows up, a new
mutation or hybrid is born, a squabble, an escape). Those fill a `FrogRecord` per frog; a frog whose
score reaches 30 becomes a star with a title and a life log, and stars that leave go into the hall of
fame. Rare moments also add a `Highlight` (not saved, at most one per kind every 30 s) that the HUD
shows as a ping the player can click to fly the camera there (`GameHud.Moments.cs`). `MomentSystem`
offers a two-option `Choice` about every 10 minutes in money mode, using the "Moments" random stream;
answers are counted in `Marks` for the story to come. `StartShow` runs a 3-minute show that adds
visitors and ticket money in `EconomySystem`. Photos are taken by the game layer only
(`GameHud.Album.cs`, PNGs in the album folder); the simulation just keeps `SpeciesSeen` for the
collection page. Everything but highlights is saved from version 18.

## Story mode and tips (Phase 6)

`Story` (in `Simulation/Scenarios/Story.cs`) holds the chapters as data: each `StoryBeat` has who
speaks, the words, and either goals (`StoryGoal`), a two-option `StoryChoice`, or nothing (a card the
player reads and closes). `StoryState` (in `World.Story`, null outside story games, saved from version
20) says where the player is. `StorySystem` checks the goals once a second and moves on; `Story.Finish`
and `StartBeat` do the few beat-specific effects (opening the shop, the rival race, the toothed clutch,
the Mastery points, the fair's judging, the storm) by beat id. A beat with `OnlyMark` plays only after a
matching earlier choice. `World.Chaos` (saved from version 21) is Chaos mode: the choice timer,
new-mutation chance, climb-out chance and event pay check it. Chapter 1 reuses the tutorial's step checks: the HUD notes what the
player does on screen into `StoryState.Events` while a story runs, instead of into the tutorial.
The HUD draws it in `GameHud.Story.cs`, and the Story tab of the New game window starts it.

`Guides` (in `Simulation/Core/Guides.cs`) lists the mini tutorials: when each is due and its steps,
each naming an anchor (a button or panel). The HUD records where those are drawn (`Anchor` and
`AnchorRect` in `GameHud.Guides.cs`), dims the screen around the one a step names, and moves on when
the player opens it or clicks Next. Seen tips are kept in PlayerPrefs; the ? button replays them.

## Menu look (UI skin)

The menus are drawn with Unity's immediate-mode GUI. `HudSkin.Apply()` (called first in every
`OnGUI`) swaps Unity's grey default skin for one built in code: rounded panels with a soft shadow,
buttons with resting, hover, pressed and switched-on looks, check boxes, slider knobs, scroll bars and
text boxes, plus the game's fonts (Nunito for writing, Fredoka for window titles, in
`Resources/FrogTerrarium/Fonts`). The pictures come from `Simulation/Looks/UiLooks.cs`
(`UiShapes`, engine-free and tested), in one of three styles (`UiTheme`): Field journal (the
default: paper and wood), Moss glass and Lab console, picked in Settings and kept in PlayerPrefs.
High contrast keeps the shapes but makes panels solid and writing stronger. Windows have a title row
with a ✕ (`TitleRow`), and Esc closes the window on top. On the pale Field journal panels, coloured
writing (warnings, good news) changes the ink colour (`TintText`/`EndTint`) instead of tinting,
because a tint can only darken dark ink. `tools/UiPreview` draws a rough preview without Unity.
`tools/HudTests` opens and presses the real menus without Unity, and fails on errors and cut-off words.

The tool bar (`GameHud.Toolbar.cs`) groups big picture buttons under small captions (Pick, Shape
ground, Paint, Devices, Life, Tools); the pictures come from `UiIcons` (engine-free, drawn once at
56 px and shown smaller, so they stay crisp at big menu sizes). Every button carries a tip
(`GUIContent` tooltip, "Title\nwhat it does", with its key when it has one), drawn last by
`DrawTooltip`. Rarely used windows (New game, Files, Settings, photo, Stats, Speed test) sit in the
Menu button's pop-up list. On a narrow screen the bar folds: captions and button words go, and the
rows split.

Feedback (`GameHud.Feedback.cs`): whenever `ToolController.LastAction` changes, a short note pops up
above the tool bar for 3.5 s, with a tick, an "i" or a warning sign (`UiFeedback.Classify` sorts the
message by its wording; a new note within 0.6 s replaces the last, so the every-frame drag message
stays one note). `MoneyTally` watches the money and floats "+$25" / "−$60" off the counter (spending
always, earnings once they add up to $5). Alerts have an icon and a coloured edge. `Panel()` slides a
menu up 14 px over 0.14 s when it wasn't showing the frame before (recognised by its x, y and width;
Settings "Menus slide in"). `UiAudio` plays the menu sounds from `UiSounds` (made with maths, like
`SoundSynth`): a chime for earnings of $20 or more, a bonk
for a problem or a new critical alert, two notes for research and finished contracts (Settings
"Menu sounds"). None of this is saved.

Cards (`GameHud.Cards.cs`): the frog card has a portrait from `FrogPortrait` (engine-free; a sticker
face drawn from the same `SkinLook` as the 3D frog, plus visible mutations and life stage; kept as a
texture per look, eyes shut while asleep and for a blink every few seconds), chips for sex, stage,
hybrid, mutations, hidden genes, breeding true, territory and star (hover for what they mean), and
tabs: Needs (bars with pictures), Family (genes, parents, young) and Mind (the brain's goal scores as
bars). Device cards start with the device's picture and a coloured status chip (`DeviceStatus`).

Big windows have tabs so each page is short: the species book (`GameHud.Book.cs`: Species, Hybrids,
Mutations, Yours; cards with portraits, "???" grey faces for what isn't found yet), Settings (Look,
Camera, Sound, Keys, Help and testing), Build (Parts, Tank, Blueprints) and the album (Photos,
Collection with portraits, Star frogs). `BookTab`, `SettingsTab`, `BuildTab` and `AlbumTab` are public
so play-mode tests can draw every page.

Photo journal (`GameHud.Snap.cs`, `GameHud.Journal.cs`, engine-free `PhotoJudge` and `PhotoJournal` in
`Simulation/Looks`). The photo key opens the camera viewfinder (`SnapMode`: other menus hidden, clicks
go to the camera, `IsPointerOverUi` is true); click or the key again takes the picture. At that moment
`FindSubjects` lists every frog and tadpole in view (viewport position, size in the frame, what it is
doing: eating, mid-leap from `FrogRenderer.IsAirborne`, asleep, swimming, playing, chasing, by a light
at night) and `PhotoJudge` grades it 0-3 stars (size and centring, plus bonuses for action, company,
mutations and lights) and lists its journal pages (species, mutation, moment). `PhotoJournal` keeps the
best shot per page and three wanted shots (fixed order, no randomness; $40 each in money mode) in
`album/journal.txt` beside the photos: per computer, like the photos, so no save version. Album
thumbnails are shrunk on the processor (no render textures).

Title screen (`GameHud.Title.cs`, pictures and camera sums in `Simulation/Looks/TitleArt.cs`): shown
once per run when the game starts (not in batch-mode test runs). The camera (`OrbitCamera.inputLocked`
and `frameShift`) stands back in the room with the tank up to the right and sways slowly; on the left,
over a dark fade, the logo (ribbon, outlined Lilita One letters, lily pad clock "O", a blinking frog),
a funny line (`TitleArt.Taglines`, the first on the first run; PlayerPrefs `TitleRuns`), and a text menu
(mouse or arrow keys + Enter): Continue (the newest save, quick or automatic, if there is one), New game and Settings (both
open over the title), Play this tank, Quit. Dust drifts in the light and `TitleArt.FrogFacts` take turns
in the corner. Play, Continue, Esc or starting a new game calls `LeaveTitle`, which flies the camera back
to where it was before the title over `TitleArt.FlyInSeconds`. Nothing else is saved.
The tank behind it is one of the finished tanks in `Simulation/Scenarios/Showcase.cs` (they take turns by
run; `SimulationRunner.ShowTitleTank`): sandbox tanks built from a fixed map and list of pieces, so "Play
this tank" opens the one on screen, and New game over the title starts from the ordinary choices instead of
copying it. `TitleArt.ShotFor` steps back for longer, deeper (round) and taller tanks, and the fly-in lands
where the whole tank fits (`CameraMoves.WholeTankDistance`). `tools/RoomPreview/title.js` draws them.

Camera (`OrbitCamera`, sums in `Simulation/Looks/CameraMoves.cs`): the wheel zooms toward the pointer.
The target first slides along the line of sight to the depth of what is under the mouse (nothing moves on
screen), then camera and target both scale about that point, so zooming in always arrives there. The
target stays inside the tank. Over a menu the wheel only scrolls the menu. A double-click with the Select
tool (`DoubleClick`, `ToolController.CentreCamera`) glides to the clicked frog (and follows it), to the
spot, or outside the tank to the whole-tank view. The first click may open a card under the mouse, so
`GameHud.OnGUI` swallows the second press (`ToolController.OwnsClick`).

Autosave (`SimulationRunner.KeepTank`, files in `Simulation/Save/Autosaves.cs`): every
`GameSettings.AutosaveMinutes` of play, on quitting, before the speed test, and before another tank takes
this one's place (`LeaveTank`). The files are ordinary saves: `autosave.ftsv` is the current tank,
`autosave-2` and `autosave-3` the tanks before it; the quick save is never touched. The world is copied to
memory on the main thread and written in the background. Nothing is saved from the title screen's tank, or
in batch-mode test runs (`AutosaveOn`). The Files window lists and opens every save.

Room furniture (`Simulation/Looks/RoomProps.cs`, drawn by `RoomView`): a rug, a big leafy plant, a floor
lamp, a cabinet of books, a stool and supplies on the room's floor round the table, in the homely rooms
only, leaving out pieces that would not fit beside a big table. Each piece fades (dotted, like the back
wall) when the camera comes close.

## Build menu themes

* `Simulation/Building/BuildThemes` sorts the Build menu's pieces: everyday themes (rocks, plants, walls,
  lights, playground...), then one theme per landmark set, taken from `ThemeSets`. A new piece must be added
  to one theme; `BuildThemeTests` fails if it is in none or in two. Nothing about themes is saved.
* `GameHud.Build` shows the list of themes first, then one theme's pieces with their size, material and
  colour. The Find box looks in names first, then in theme names and descriptions (`BuildThemes.Find`).
  A piece picked elsewhere (hotbar, copy, race flags) turns the menu to its theme.
* The Tank tab has four pages: Ground, Table, Walls and Room.

## Realistic behaviour: body heat, water and the daily rhythm (behaviour part 1)

`Simulation/Agents/Physiology.cs` holds the rules for how the tank's weather works on cold-blooded
bodies. Everything is worked out on the spot from where the animal sits, so nothing new is saved.

* **Thermal performance** (`Physiology.Performance`): 1 across the species' comfortable range (shifted
  by the heat gene), falling to 0.2 at 8 °C below it and by 0.15 per °C above it. `BrainSystem` sets
  `_pace` from it around each behaviour tree tick and `MoveToward` scales every speed by it, so cold
  frogs creep. Tongue strikes land `0.55 + 0.45 × pace` as often. Crickets use
  `CricketPerformance` (best 27-34 °C, barely moving near 12 °C).
* **Torpor and overheating**: 6 °C below its range a frog is torpid; `ScoreSleep` returns
  `TorporScore` (1.2, only escaping beats it). 2 °C above its range it is overheating and
  `ScoreDrink` is at least `CoolOffScore` (1.0) when there is water, so it goes to soak.
* **Metabolism** (`NeedsSystem`): hunger rises at `Physiology.Metabolism` times the species rate,
  Q10 = 2 around the middle of its range (kept within 0.35-1.8).
* **Skin water loss** (`NeedsSystem`): thirst rises at `Physiology.WaterLoss` times the species rate:
  the vapour pressure deficit (Tetens formula) relative to 25 °C / 60% (kept within 0.25-3), times
  0.6 under cover.
* **Daily rhythm**: `FrogSpecies.Nocturnal` (true for tree frogs, false for Bombina toads) and
  `InsectSpecies.Nocturnal`. `Physiology.RestTime` is 0-1 from `World.Night`, and always 0 unless
  `World.DailyRhythm` is on (the game sets it from the "Animals keep day and night hours" setting; tests
  and tools leave it off, so older tests play as before). In rest time fatigue builds 2.5 times as fast,
  a frog naps from fatigue 0.12 and dozes on for up to `NapSeconds` unless hunger or thirst pass 0.6.
  Crickets wander slower, pause more and by day creep into cover (`CricketWander`, target id -2) and stay.
* **Game side**: the frog card shows `GameHud.BodyLine` (body temperature, lively/sluggish/torpid,
  dry air); `FrogAudio.CallMood` scales male calls by rest time, liveliness and humidity; cricket
  chirps follow `Physiology.ChirpRate` (Dolbear's law) and are rarer by day.

## Realistic behaviour: rain and misting (behaviour part 2)

`Simulation/Environment/Rain.cs`: the mister plays the part of rain. `Rain.At` is 1 within 60% of a
spraying mister's reach, otherwise 0 below 80% humidity rising to 1 at 95% (the damp spell after a
shower fades as the humidity field dries). Worked out on the spot, so nothing new is saved.

* **Frogs come out**: rest time is cut by `Rain.Wakes` (0.8) × rain, in `ScoreSleep` and in the
  resting-hours tiredness in `NeedsSystem`.
* **Feeding spree**: `ScoreEat` is at least `Rain.HuntScore` × rain (0.35) for a frog over 0.15 hunger
  when rain is above 0.5.
* **Dew drinking** (`NeedsSystem`): out of the water, thirst falls by `DrinkPerSecond × 0.12 × rain`.
* **Rain breeding** (`LifecycleSystem`): pairing chance × (1 + 2 × rain) at the female's spot.
* **Crickets** (`CricketWander`): a cricket in a mister's spray heads straight out of it.
* **Game side**: `FrogAudio.CallMood` × (1 + 2 × rain), and rain also lifts the resting-hours hush (a
  rain chorus); the frog card says "Out hunting in the rain" and "Rain: lively, and soaking up the wet".

## Realistic behaviour: stress and alarm (behaviour part 3)

`Simulation/Agents/Alarm.cs` holds the rules; `BrainSystem.StartleFrogs` applies them each brain tick.

* **Disturbances** (`World.Disturbances`, not saved): `World.Disturb(x, z, radius, strength)` for the
  keeper's tools (`ToolController`: every press in the tank except Select and the wall sculptor, reach
  `HandReach` 1.5 m; terrain brush strokes at 0.7 within brush radius + 1.5 m) and `World.Touch(id)` when a
  frog is clicked (0.45). The list is cleared once the brains have looked.
* **Effect** = strength × (1 − distance/radius) × (1.5 − boldness) × (1 − 0.85 × tameness) × 0.7 if asleep.
  From 0.25 the frog is startled: `Alarm` (per-agent seconds, not saved) = 1.5 + 2 × effect, goal 14 `Hide`,
  stress + 0.06 × effect, tameness + 0.1 × effect. A startled frog with effect over 0.5 spreads alarm to
  frogs of its own species within 1.5 m (strength 1, never spread again).
* **Hide** (`ScoreHide` 1.6 while frozen, 0.5 for 10 s after): frozen still while `Alarm` lasts, then
  `HideAway`: Bombina toads (`Defence.ShowBelly`) head for water within 4 m, others for cover within 3 m (`FindCover`, rings
  nearest first), else stay crouched.
* **Tameness** (`AgentStore.Tame`, save v55 byte): fades by 1/7200 per second in `NeedsSystem`.
* **Stress**: `ScoreEat` × `StressAppetite` (1 up to 0.3 stress, 0.3 at full); `FindComfierSpot` adds
  `HideWhenStressed` × stress for covered spots.
* **Game side**: `FrogMoves.Frozen` and `FrogMoves.Unken` poses (`Alarm.Unken`: a Bombina frozen with more
  than 1 s left), wide-open eyes while frozen, a squeak, card texts and "Used to you: N%".

## More species (dart, mossy and horned frogs)

Species 6 to 11 are three pairs of relatives, each with a few numbers of `FrogSpecies` that older species leave
at their defaults:

* **Dart frogs** (yellow-banded, blue): out by day, `Skittish` 0.5 to 0.6 (scares count for less), and `LikesFlies`
  (they go for a fruit fly swarm before crickets). `Contrast` makes their markings stark.
* **Mossy frogs** (Vietnamese mossy, pied warty): `Defence.PlayDead` freezes them 2.5 times longer, rolled on
  their backs (`FrogMoves.PlayingDead`).
* **Horned frogs** (ornate, Cranwell's): `Defence.PuffUp` keeps them where they are (`FrogMoves.PuffedUp`), and
  `Ambush` makes them keep still for prey within 2 m until hunger reaches 0.6. `Girth` and `Horns` shape the body.
  They have a sociability of 0, so they never get lonely.

The catalogue has room for 16 species: `FrogFor` packs a species into four bits, and `Lineage.HybridBit` needs two
relatives to be in the same block of eight ids. Adding a species means an entry in `SpeciesCatalog.Frogs`, a line in
`Economy.SpeciesUnlocked` (otherwise it is free from the start), a save version, and, if it should turn up in the
wild, a place in `ExpeditionBoard.Places`. `NewSpeciesTests` checks the rules above.

## Realistic behaviour: habitat changes (behaviour part 4)

`Simulation/Agents/Haunts.cs`.

* **Favourite resting spot** (`AgentStore.HasHaunt/HauntX/HauntZ`, save v56): the Sleep tree is now
  `WantsHaunt → GoToHaunt`, else `Doze`. A juvenile or adult that has dozed 20 s on a good retreat
  (`Haunts.GoodRetreat`: cover, or a perch for tree frogs, not water) adopts it if it has no spot or its
  spot is over 6 m away. A tired frog within 6 m walks back first (not when torpid, nearly exhausted, or
  after 30 s of trying). Within 1 m of a spot that is no longer good, it forgets it (`SpotsLost`).
  `NeedsSystem` only counts a frog as asleep once it has stopped moving.
* **New pieces** (`BrainSystem.News`, a `NewPieces`, not saved): watches `PartStore.Version` and lists
  parts added since it first saw the tank, for 150 s. Each time a wandering frog picks a new target,
  `MaybeInvestigate` may send it to within 0.3-0.55 m of the nearest new piece within 5 m, with chance
  0.6 × (0.2 + 1.6 × boldness) × 0.5 (target id `Exploring`, -4; `Investigations` counts them). Only asks
  the dice when something new is near, so older tests play as before.
* Building near frogs also startles them (part 3's `World.Disturb` from every tool press in the tank).
* **Game side**: a sleeping-goal frog that is still moving hops instead of gliding in the sleep pose;
  card texts "Heading back to its favourite resting spot" and "Checking out something new in the tank".

## Frog culture (Alternative reality, stage 2)

`CultureState` (in `World.Culture`, saved from version 65) runs once a second while an awakened tank is in
stage 2, which `AwakeningState.Step` opens when a quarter of the grown frogs (and at least 4) carry the
Spark. All its dice come from the "culture" stream.

* **Making things.** Every 100 to 180 s one free, content sparked frog gets an `ArtJob`: a piece of art at a
  dry free spot, or something to wear. `PlaceFor` tells `BrainSystem` where that frog is wanted; its Wander
  score rises to `CalledScore`, which beats play and naps but not real hunger or fright, so a neglected tank
  simply makes less. Pieces are ordinary parts (kinds 128 to 132) the player cannot build: the Build menu,
  goals and commissions leave them out (a kept piece does count in an exhibit).
* **Tidy by itself.** At most 8 loose pieces stand at once: the frogs take the oldest apart. Kept and ordered
  pieces stay until the player removes them.
* **Styles.** One `ColonyStyle` per species: a liking for each form and outfit, a hue and a richness, made up
  on first use. Each new piece copies it with small mistakes. Encouraging, keeping, sending back, ordering and
  winning a show pull it one way.
* **Fashion shows.** Four dressed frogs, one of three themes, 75 s: 60 points for the theme, 20 for looks and
  20 for being in place. Rank points add to `GoalBoard.BonusPoints` along with the commissions'.
* **Ties to the rest of the game** (save version 66). All of it needs `Awakening.On`, so ordinary tanks play
  and roll their dice as before.
  * *Tank builds*: `TankBuild.Awakened(world, school)` is true with 3 nodes in a school. The effects sit where
    they act: `LeapRate` and `Step` in `AwakeningState`, the rest in `CultureState`. Their names and texts are
    in `TankBuild.Schools`, which the Mastery window and the Culture tab show.
  * *Requests, goals, commissions, choice cards*: new kinds at the end of the usual enums, with a
    `NeedsAwakening` or `Awake` flag. The goal board always makes one of its three offers an awakened one.
  * *Photos*: `AwakeShots.Of` says what a frog does that only awakened frogs do, for the journal's Awakening
    chapter and the photo goal. These pages are never on the wanted list.
  * *Riding on purpose*: a hungry sparked frog that sees no crickets rides an elevator as a lookout
    (`BrainSystem.LookOut`), then heads for the nearest one within 14 m.
* **Game side**: `GameHud.Culture.cs` (a tab in the Goals panel, opened from the Era meter),
  `FrogArtShapes` for the pieces and `FrogOutfits` for the clothes, which `FrogRenderer` draws as a few balls
  on the body in its usual colour batches.

## Factions (Alternative reality, stage 3)

`FactionState` (in `World.Factions`, saved from version 70) runs once a second from stage 2 on. All its dice come
from the "factions" stream, and `BrainSystem` only asks them in a tank that has reached stage 3.

* **Families.** Every sparked frog belongs to one: its mother's, else its father's, else the biggest of its
  species. They are counted from stage 2 so the Era meter can show how close stage 3 is: two families of 6 grown
  frogs. A family with no other big one to deal with splits in two at 12, so one species is enough.
* **Factions.** In stage 3 a family of 6 gets a name, colour, value, leader, elders and ground. A wandering frog
  with no patch of its own stays on its faction's ground 70% of the time. A leader who is gone is replaced.
* **Meetings.** Every 120 to 200 s up to three delegates from each of two factions walk to a spot between their
  grounds (`World.CalledTo`, the same way culture calls frogs). Once both sides have been there for 20 s their
  standing moves by the sum of `Reasons` and a little luck. The tab shows the same list, so nothing is hidden.
  At -40 they feud (until -15), at 60 they are allies (until 40).
* **Talks.** The player picks two factions and one of four kinds. `TalkGain` is the number on the button. If one
  side never turns up, the money and the wait come back.
* **No lasting harm.** A stand-off adds stress to the losing delegates up to 0.55 at most, well below escaping.
* **Game side**: `GameHud.Factions.cs` (a tab in the Goals panel, opened from the Era meter). `FrogRenderer` draws
  the stripes (`FactionMarks`) and the border stones, which a switch in the tab hides.

## Language (Alternative reality, stage 4)

`LanguageState` (in `World.Language`, saved from version 71) opens once factions have met 10 times. It runs once a
second, its dice come from the "language" stream, and nothing in an ordinary tank asks it anything.

* **Words.** Each faction has a made-up word for each of 24 meanings, built from a few croaky sounds of its own. A
  faction that starts beside one of its own species speaks a dialect: about two words in three are the same.
* **Talking.** Every 5 to 10 s a frog says two words about what it is really doing (`TopicOf`). The subtitle shows
  known words in English and the rest in frog.
* **Learning.** Hearing a word 24 times teaches it. The tab also asks what a word means: the clue is what the frog
  was doing, and the wrong answers are always ones the clue rules out.
* **Borrowing.** After a friendly meeting one side picks up a word, and shared words are a reason to get on.
* **Talking back.** Four sayings, each needing two words. "Come here" uses `World.CalledTo`, like culture does.

## Technology ages (Alternative reality, stage 5)

`TechState` (in `World.Tech`, saved from version 71) opens with 12 words learned and 15 frog-made things.

* **Projects.** Up to three frogs of one faction walk to a clear, dry spot and work on an invention. What they
  finish is an ordinary part (kinds 144 to 152) that only frogs can build. Work is never lost if they give up.
* **Ages.** Two inventions make an age: stone, iron, electricity, modern. Each invention does something small
  (`Effects`). The dynamo lets `MusicSynth.Compose` pick techno and drum and bass for the frog band.
* **The player** can pick what is next and where, and lend a hand. If there is no room, the tab says so.
* **Upright frogs.** The Iron age brings the `Upright` mutation. It is inherited, never random. `FrogMoves` has the
  walk, and `FrogRenderer` tips the ordinary body back and eases between the two poses.

## The far future (Alternative reality, stage 6)

`FutureState` (in `World.Future`, saved from version 71) opens with the thinking machine. The lore is our own.

* **The Hush.** Grown frogs with a Spark from both parents share calm: stress only ever goes down, and none is lonely.
* **Visions.** The dream stone offers up to three goals that are possible in this tank. One can be chosen for 20
  minutes. Letting it fade costs nothing.
* **The Line.** A breeding plan for one faction and one mutation: eggs of parents that carry it get an extra copy
  half the time (`Guide`), until five of the faction show it.
* Three visions and one Line bring the last story card of the stage. After a quiet minute and a half it leads into the end.

**Game side** of all three: `GameHud.Language.cs`, `GameHud.Tech.cs` and `GameHud.Future.cs` (tabs in the Goals
panel). The Era meter has a button for the newest stage and the one before it.

## Goals and choice cards of stages 3 to 6 (Alternative reality)

* **Goals** (`TankGoalKind` 32 to 46). Each stage has a quick one, one for this sitting and a long one, added by
  `GoalBoard.AddLaterStages` once that stage is open. `StageAllows` is the one place that says what a goal needs: it
  decides what is offered, and takes an offer down when the tank changes. Goals that count from the pick keep the count
  at that moment in `SinceId` (`CountSoFar`); things that simply happen (talks held, something said, a hand lent, a Line
  finished) are reported with `GoalBoard.Note`.
* **Choice cards** (`ChoiceKind` 22 to 29), two for each stage. `Choice.First` and `Second` hold the factions or the
  invention a card is about, and `Choice.Look` finds their names again every second, so a renamed faction reads right
  and a card about a faction that is gone goes away.
* The last stage takes all of them down (`World.DropAwakeAsks`).

## Letting go (Alternative reality, stage 7, the end)

`BeyondState` (in `World.Beyond`, saved from version 72) is the final state. It takes about ten minutes, in order:

* **Machines.** What the frogs built comes apart, one piece at a time.
* **Bodies.** One by one they turn into orbs of light, the first frog to wake last. A frog of light is still an agent, so
  picking and saving it work as ever, but `NeedsSystem`, `LifecycleSystem` and `BrainSystem` pass over it: it needs
  nothing, never ages, has no young and only drifts. `PowerShare` takes its energy off the power bill.
* **Data.** Six kinds of facts go. `Blur` rubs the letters out of what a frog's card says.

`AwakeningState.Doing(stage)` is true from a stage on until this one, so stages 2 to 6 are simply over: their systems
stop and their tabs go. The player can hold it (`Hold`), hurry it (`GoOn`) or ask the frogs something (`Ask`).

**Beginning again.** `SimulationRunner.AwakenThisTank` keeps a copy of the tank in a file of its own, named by
`AwakeningState.KeptAs`. `BeginAgain` opens it. Tanks awakened before version 72 shared one file, which is only used if its
seed and time show it is this tank. With no copy, `World.EndAwakening` turns the tank ordinary where it stands.

**Game side**: `GameHud.Beyond.cs` (the tab, a frog of light's card, the question before beginning again) and
`FrogRenderer.AddOrb` (a glowing core, a halo from `Halo.shader` and two rings of sparks). An orb is drawn in two
places at once until it is picked. `Constellation` works out twice a second which orbs to join with beams, so that
every one can be reached from every other.

## Expeditions (Phase 9, part 3)

`ExpeditionBoard` (in `World.Expeditions`, saved from version 67) gives the player something to plan and gamble
on. It moves once a second, only while the game runs, and never touches the tank unless the player unpacks
a frog.

* **A trip**: a place (`Places`: species, a colour gene, a mutation, a plant and a curio each), what to look
  for, and how far (2, 3 or 4 stops). Between stops it walks for 40 s; at a stop it waits as long as the player
  likes with an easy trail, a hard trail and the way home.
* **Risk**: `Chance` shows the real odds: 92, 74 or 55% by rarity, 4 points less per stop, 3 points more per
  earlier trip there (up to 4). A trail that goes wrong loses the newest find only.
* **Unpacking**: frogs move in with the place's genes (`Keep`), a rare plant or curio joins the Build menu for
  good (`Economy.LearnPart`), and anything can go to the museum (`Donate`). The museum always pays less than
  the trip cost, so trips are for finds, not for income.
* **Find-only parts**: kinds 133 to 142. `Economy.PartUnlocked` says no to them until they are found, in the
  sandbox too, and `Economy.NeededFor` words the reason. Shapes are in `FindShapes`.
* **Game side**: `GameHud.Expeditions.cs`, a tab in the Goals panel, plus a line in the goal list.

## Trouble to prepare for (Phase 9, part 4)

`TroubleBoard` (in `World.Troubles`, saved from version 68) now and then sends a storm, a heatwave, a burst
pipe, a rival's stunt or a night prowler. It runs once a second, and never during a scenario or early story.

* **Course**: a warning (300 s, or until the player lets it come), then 120 s of it, then a score. The player
  can sit it out for free, and `SetLevel` picks Off, Calm, Normal or Wild. The kind met least comes next.
* **Being ready**: three `TroubleNeed`s counted live in the tank, with targets a little above what it has at the
  warning, and one of three plans. A free plan is worth more the better the need it leans on is met; a paid one
  is always worth full points. Three nodes in the right Mastery school add 10 points.
* **What it does** is real, but only while it runs: `RoomHeat`, `RoomDamp` and `PowerOut` are read by
  `EnvironmentSystem`, `VisitorTimes` by `EconomySystem`, `Dark` by `NightLights`. No setting of the tank is
  changed, so there is nothing to put right afterwards.
* **No lasting harm**: `CapStress` (called by `NeedsSystem`) keeps frogs below the point where they climb out
  while it runs and for 240 s after.
* **Game side**: `GameHud.Troubles.cs`, a tab in the Goals panel, plus a line in the goal list.

## Frog derby (Phase 9, part 5)

`DerbyBoard` (in `World.Derby`, saved from version 69) races one of the player's frogs against three from Sheen
Pets, in the real tank.

* **Course**: `DerbyCourse` joins the race flags (part 143) in the order they were placed, and looks at the tank
  every 0.25 m: flat, water, climbing (steep ground or a piece up to 0.75 m tall to hop over) or beside a
  playground piece. Fences, walls and taller pieces block it. It is worked out again only when a part or the
  ground changes.
* **Racer**: five skills. `Talent` comes from species, genes and mutations; training adds up to 30 points in all,
  faster when the course has a lot of what is being learnt. Ground decides which skill counts (`Pace`).
* **Race**: `DerbySystem` runs 30 times a second after `MovementSystem`. The brain and movement skip the racing
  frog (`RacingId`) and the derby moves it. The rivals live in their own small `AgentStore` (`Rivals`), so they
  never count as frogs of the tank; `FrogRenderer` draws them with the rest. Tactic and two pushes spend energy.
* **Cups**: six in order, each asking something of the course and each paid once, then grudge matches that get
  harder with every win. No entry fee, no clock, no loss.
* **Game side**: `GameHud.Derby.cs`: a tab in the Goals panel, a small panel while a race is on, and dots and
  numbers along the course.

## Frogs on wall tops

`WallWalks` and `WallPath` (in `Building/WallWalks.cs`) let an exploring frog climb a wall, amble along the tops
and leap down at the far end.

* **Who and when**: `BrainSystem.MaybeWalkWall` rolls the dice only when there is a wall within 2.5 m that the frog
  can get up. Tree frogs (and frogs with claws) climb up to 2.5 m; the others jump onto walls up to 0.8 m.
* **Route**: from the wall it climbed, on to the next wall end within 0.32 m at about the same height, up to 10
  pieces. It steps over a pillar in between, and stops short of a wall with something on it or low over it.
* **Moving**: `MovementSystem` follows the route instead of the ground. It is worked out again when parts or ground
  change; a frog left too far from its route drops to the ground.
* **Saving**: it uses the playground ride fields (`RidePart` = the wall climbed, `RideTime`, and the target position
  = the foot of the climb), so there is no new save version. An older build puts such a frog on the ground.
