# Save format

Saves are small binary files (`.ftsv`), written by `SaveSystem`.

| Bytes | Content |
| --- | --- |
| 4 | Magic `FTSV` |
| 4 | Format version (int32, little-endian). Currently **80**. |
| rest | Body for that version |

**Version 1 body:** world seed, tank half-size X and Z, simulated time, every random
stream (name, state, increment), the next agent id, then each agent's id, kind, position,
velocity, hunger, thirst and fatigue.

**Version 2 body:** the whole version 1 body, then:

* terrain: grid points across and deep, cell size, water level, every point's height, every
  point's ground layer (one byte: 0 soil, 1 moss, 2 sand, 3 rock);
* environment: room temperature and humidity, grid cells across and deep, every cell's
  temperature, every cell's humidity;
* devices: the next device id, then each device's id, kind (0 heater, 1 mister), position,
  on/off, two settings, supply, timer and whether it is working right now.

**Version 3 body:** the same as version 2, except that each agent's record also has, after
fatigue: comfort, goal (one byte: 0 idle, 1 wander, 2 eat, 3 drink, 4 sleep, 5 seek comfort,
6 flee), seconds on that goal, target agent id, target position X and Z, age, lifespan, wander
timer and tongue cooldown. Device kind 2 (feeder) is allowed.

**Version 4 body:** the same as version 3, except that:

* each agent's record also has, after tongue cooldown: species (one byte: 0 White's tree frog,
  1 red-eyed tree frog, 2 Oriental fire-bellied toad), sex (one byte: 0 female, 1 male), life stage
  (one byte: 0 egg, 1 tadpole, 2 froglet, 3 juvenile, 4 adult, 5 elder), growth, stress, mother id,
  father id, mate id, seconds carrying eggs, breeding cooldown, then the frog's genes and its mate's
  genes (seven floats each: size, hue, heat shift, damp shift, boldness, longevity, fertility);
* goals 7 (lay eggs), 8 (escape) and 9 (disperse) are allowed;
* after the devices comes the list of escaped frogs: a count, then each one's id, species, sex,
  age, growth, lifespan, mother id, father id, genes, reason (text) and time of escape.

**Version 5 body:** the same as version 4, except that:

* each agent's record also has, after its mate's genes: loneliness (float), seconds left backing
  off after a lost dispute (float), whether it holds a territory (one byte), and the territory's
  centre X and Z (floats);
* goals 10 (socialise), 11 (defend territory) and 12 (back off) are allowed;
* after the escaped frogs come the population controls: breeding on (one byte), frog limit
  (int32, 0 means the tank's capacity), frogs rehomed so far (int32) and eggs collected so far (int32).

**Version 6 body:** the same as version 5, except that:

* every set of genes (a frog's own, its mate's, and an escaped frog's) also has, after fertility:
  mutations (uint32, two bits per mutation giving 0, 1 or 2 copies, in the order teeth, claws, giant
  eyes, long legs, loud call, albino, blue, black, stubby legs), the other species in a hybrid (one
  byte), how much of the frog is that species (float, 0 to 0.5) and generations bred true (one byte);
* each agent's record also has, after the territory centre: the species of the father of the eggs she
  carries (one byte);
* after the population controls come: mutation boost on (one byte), mutations found so far (uint16,
  one bit each), hybrids found so far (uint64, bit = smaller species id × 8 + larger id), then the
  registered species: a count, then each one's type (int32: main species, other species, hybrid mix in
  quarters and visible mutations, see `Lineage.TypeOf`), name (text) and time registered (double).

**Version 7 body:** the same as version 6, then the building and decoration parts: the next part
id (int32), a count, then each part's id (int32), kind (one byte: 0 rock, 1 stone slab, 2 log,
3 branch, 4 hide, 5 leafy plant, 6 fern, 7 moss pad, 8 wall, 9 pillar, 10 platform, 11 ramp),
centre X and Z, turn in degrees, size (0.5 to 2), colour (three bytes: red, green, blue) and the id of
the part it stands on (int32, 0 = the ground).

Loading a version 6 or earlier save gives a tank with no parts.

**Version 8 body:** the same as version 7, then money mode: on or off (bool), money (double),
reputation (float, 0 to 100), research points (int32), researched items (uint32, one bit each, see
`Research`), visitors so far (int64), frogs sold (int32), money earned from visitors, sales and
contracts and spent on power, upkeep and the shop (six doubles), the next contract id (int32), seconds
to the next contract offer (float), the part of a visitor still to arrive (float), then a count of
open contracts and for each: id (int32), kind (one byte: 0 species, 1 mutation, 2 hybrid,
3 registered species), two bytes (species or mutation number, and the other species of a hybrid),
the wanted type (int32), frogs needed and delivered (two int32), reward (float), deadline in
simulation seconds (double) and the buyer (text).

Loading a version 7 or earlier save gives money mode off (the sandbox), so old tanks play as before.

**Version 9 body:** the same as version 8, then the style set in use (one byte, see
`TankLooks.Styles`: 0 classic, 1 rainforest, 2 desert, 3 riverbank, 4 volcanic, 5 moonlit) and the
style sets bought (uint32, one bit each). A bigger tank needs nothing new: its size was always saved.

Loading a version 8 or earlier save gives the classic style.

**Version 10 body:** the same as version 9, except that the device list may now hold smart
controllers (device kind 3). Then come how dirty the tank is (float, 0 to 100), how it is cleaned (one
byte: 0 by hand, 1 cleaning service, 2 smart), and for each device, in the same order as the device
list, its automation tier (one byte: 0 basic, 1 sensor, 2 smart) and its target (float: humidity % for
a mister, crickets per frog for a feeder).

Loading a version 9 or earlier save gives a clean tank cleaned by hand, and every device on Basic,
with a mister target of 75% and a feeder target of 2 crickets per frog ready for later.

**Version 11 body:** the same as version 10, then the map settings the tank was made from: biome
(one byte, see `Biomes.All`: 0 classic, 1 rainforest, 2 desert, 3 riverbank, 4 islands, 5 volcanic),
map seed (uint64), tank size (one byte, see `TankLooks.Sizes`), hills, water and plants (three floats,
0 to 2), and then the sandbox switches (uint32, one bit each, see `SandboxRules`: 1 no needs, 2 perfect
climate, 4 no stress, 8 no old age, 16 no dirt, 32 no loneliness, 64 endless feeders).

Loading a version 10 or earlier save gives the classic biome with the save's own seed and size and
normal sliders, and no sandbox switches (everything on).

**Version 12 body:** the same as version 11, then whether a scenario is being played (bool). If so:
its id (one byte, see `Scenarios.All`), its status (one byte: 1 playing, 2 won, 3 lost), when it
started and ended (two doubles, simulation seconds), frogs escaped since it started (int32), goals
reached (uint32, one bit per goal), then a count of goals (one byte) and for each, seconds its
condition has held in a row (float).

Loading a version 11 or earlier save gives a free game with no scenario.

**Version 13 body:** the same as version 12, except that building parts may now be playground pieces
(kind 12 slide, 13 spiral staircase, 14 air tunnel), and the goal byte in each agent's record holds 1
(wander) for a goal newer than version 12. Then, for each agent in the same order as the agent list:
its real goal (one byte; 13 = play), boredom (float, 0 to 1), fun (float, 0 to 1), the id of the
playground piece it is riding (int32, 0 = none) and seconds into that ride (float).

Loading a version 12 or earlier save gives every frog no boredom, no fun and no ride.

**Version 14 body:** exactly the same as version 13, except that building parts may also be
elevators (kind 15) and teleporter pads (kind 16). A version 13 save holding either is refused as
damaged. Teleporter pads pair up in the order they appear in the part list.

**Version 15 body:** exactly the same as version 14, except that building parts may also be the frog
band and rec room pieces: kind 17 stage, 18 microphone, 19 guitar, 20 bass guitar, 21 drum kit,
22 air hockey, 23 foosball, 24 ping pong, 25 cup pong and 26 skee-ball. A version 14 save holding any
of them is refused as damaged. Instruments belong to the stage they stand on (their "stands on" part
id). A frog at an instrument or a game is "riding" it (as in version 13); while it rides, its target
position X and Z say which spot it stands at (which end of a table). Whether a band is playing, and
how far into its song, is worked out from the riders and their ride times, so nothing more is saved.

**Version 16 body:** the same as version 15, then the tank build (Phase 6): Mastery earned so far
(int64), the build tree nodes taken (uint64, one bit per node, see `TankBuild.All`: bit = school × 10
+ place), minutes in a row the tank has been healthy (int32), and the bonus money earned from the
build (double: tips, gifts and finds). A save whose nodes are not a possible build (a node without
its parent, or a keystone without five others in its school) is refused as damaged.

Loading a version 15 or earlier save gives a tank with no Mastery and no build ("Fresh tank").

**Version 17 body:** the same as version 16, then the requests (Phase 6): the last day requests were
handed out, the day the free swap was last used and the week of the weekly request (three int32,
days since 1 January 2000; the week is the day / 7), the next request id (int32), seconds to the next
visitor wish (float), requests finished so far (int32), then a count of open requests and for each:
id (int32), kind (one byte, see `RequestKind`), detail (one byte: a mutation, or for a wish a species
below 100 or 100 + a mutation), target (int32), progress (float), the day it was asked (int32), flags
(one byte: 1 weekly, 2 live visitor wish), when a wish ends (double, simulation seconds), money
reward (float), Mastery reward (int32), research reward (one byte) and who asked (text).

**Version 18 body:** the same as version 17, then the play moments (Phase 6): seconds to the next
choice event (float); whether a choice is waiting (bool) and if so its kind (one byte, see
`ChoiceKind`), detail (one byte: the stray frog's species) and when it goes away (double); a count of
answer marks (one byte, 12) and each mark (int32, index = kind x 2 + option); a count of frog records
and for each, sorted by frog id: frog id, rides, shows, froglets, discoveries, fights won, escapes
(seven int32) and when it became a star (double, negative if not a star); the favourite frog id
(int32, 0 for none); a count of hall of fame lines and each line (text); when the show ends and when
the next show may start (two doubles); and the species seen (uint32, one bit per species).
Highlight pings are not saved. Loading a version 17 or earlier save gives no records, no waiting
choice and no show.

Loading a version 16 or earlier save gives no requests yet; today's three arrive as soon as it plays.

**Version 19 body:** the same as version 18, then for each building part, in the same order as the
parts in the version 7 block: its material (one byte, see `PartMaterial`: 0 classic, 1 brick, 2 cobble,
3 slate, 4 timber) and its pattern (one byte, see `PartPattern`: 0 running bond, 1 stacked, 2
herringbone, 3 basket weave). Only walls, posts, slabs, decks and ramps take a material, and only
block materials (and the classic stone wall) take a pattern; anything else is read as classic,
running. Loading a version 18 or earlier save makes every part classic.

**Version 20 body:** the same as version 19, then story mode: whether this is a story game (bool).
If so: the chapter and the beat in it (two bytes, from 1 and from 0; see `Story.Chapters`), whether
the written chapters are over (bool), the ids of Pip and its mate (two int32), the visitors (int64),
buyers' order money (double) and research count (int32) when the beat started, seconds the health
goal has held (float), Sheen Pets' visitors (float), then a count of story marks (one byte) and each
mark (one byte: 0 not chosen yet, else the option + 1; mark 0 is Brett's partnership, mark 1 the
founding lineage). Which tips were seen is kept on the computer, not in saves. Loading a version 19
or earlier save gives a game that is not a story.

**Version 21 body:** the same as version 20, then whether Chaos mode is on (bool), and for a story
game: when the current beat started (double, simulation seconds) and the Frog Fair score (int32).
Story marks 2 to 4 are now used too: 2 whether Brett was reported at the fair, 3 the fair result
(1 gold, 2 silver), 4 the ending (1 order restored, 2 let it ride). Loading a version 20 or earlier
save gives Chaos mode off.

**Version 22 body:** the same layout as version 21. Part kinds 27 (stepping stones), 28 (gravel path),
29 (paved path, which takes a material and pattern like a wall) and 30 (boardwalk) are allowed; a
version 21 or earlier save holding one of them is refused as damaged.

**Version 23 body:** the same layout as version 21. Part kinds 31 (picket fence), 32 (rail fence),
33 (iron railings), 34 (hedge) and 35 (gate) are allowed; a version 22 or earlier save holding one of
them is refused as damaged.

**Version 24 body:** the same layout as version 21. Part kinds 36 (lamp post), 37 (path light),
38 (string lights) and 39 (mushroom lamp) are allowed; a version 23 or earlier save holding one of
them is refused as damaged. How dark it is (`World.Night`) is not saved: the game sets it from the
clock every frame.

**Version 25 body:** the same layout as version 21. Part kinds 40 (tall wall), 41 (retaining wall),
42 (arched wall), 43 (ruined wall) and 44 (steps) are allowed, all taking a material and pattern; a
version 24 or earlier save holding one of them is refused as damaged. A retaining wall stands on the
ground just in front of it (see `PartStore.GroundUnder`), so a filled terrace behind it never moves it.

**Version 26 body:** the same layout as version 21. Part kinds 45 (brick), 46 (column), 47 (roof),
48 (bridge), 49 (well), 50 (archway) and 51 (tower) are allowed; all but the brick take a material
and pattern. A version 25 or earlier save holding one of them is refused as damaged. A bridge rests on
the ground under its two ends (never below the water), and frogs over it stand on its deck (their saved
height is just where they were), so nothing else changes.

**Version 27 body:** everything in version 21's layout, then for each part (in the same order as the
parts list) two bytes: its weathering (0 = new, 255 = fully mossy or rusty; see `Ageing`) and a flag
(1 = the player kept its look, so it no longer weathers; anything above 1 is refused as damaged).
Older saves load with every part as new.

**Version 28 body:** everything in version 27, then the table the tank stands on (one byte, see
`TankLooks.Tables`: 0 basic table, 1 aquarium cabinet, 2 rustic log table; any other number is refused
as damaged) and the tables bought (uint32, one bit each). Older saves load on the basic table with no
tables bought. Tables are looks only, and shared map files don't carry them yet.

**Version 29 body:** everything in version 28, then the back wall choice (one byte, see
`TankLooks.BackWalls`: 0 follows the style set, 1 to 5 the style sets' own panels, 6 jungle roots,
7 temple ruins, 8 mushroom cave, 9 waterfall rock), its height (one byte, percent of the glass, 40 to
100), whether there is no back wall (bool), the room behind the glass (one byte: 0 automatic, 1 home,
2 shop, 3 plain) and the back walls bought (uint32, one bit each). Anything out of range is refused as
damaged. Older saves load with the style's own back wall at full height and the automatic room (these
were computer settings before, not saved).

**Version 30 body:** everything in version 29, then whether the back wall is in deep relief (one byte,
0 or 1) and whether deep relief has been bought (one byte, 0 or 1; anything above 1 is refused as
damaged). Part kinds 52 (wall ledge), 53 (vine net) and 54 (wall planter) are allowed: the climbing
wall pieces, which always stand against the back glass facing out. A version 29 or earlier save
holding one of them is refused as damaged. Older saves load with flat relief, not bought. The
Climbing wall research (number 14) is just another bit in the researched bits.

**Version 31 body:** everything in version 30, then the table's finish (one byte, see
`TableShapes.Finishes`: 0 natural, 1 dark stain, 2 light wash, 3 painted sage, 4 painted black) and
the add-ons on the table top (one byte, one bit each, see `TableShapes.AddOnNames`: desk lamp, potted
plant, coffee mug, cricket tub, spray bottle). Anything out of range is refused as damaged. Tables 3
(modern white table) and 4 (stack of books) are allowed: a version 30 or earlier save standing on one
is refused as damaged. Older saves load with the natural finish and nothing on the table.

Shared map files are format 4 when the table, back wall or room is not a new tank's: format 3, then
the table, back wall choice, height, no-back-wall flag and room (five bytes, as above). They are
format 5 when the back wall is in deep relief: format 4, then one byte (1). A new game from such a
map gets deep relief as bought. They are format 6 when the table has a finish or add-ons or is
table 3 or 4: format 5 (its deep relief byte may be 0), then the finish and add-on bytes. A map
older than format 6 on table 3 or 4 is refused as damaged.

**Version 32 body:** the same as version 31. The room choice may now be 4 to 9 (classroom, lab,
museum, cabin, beach house, Frog Fair tent; see `RoomLooks.RoomNames`): a version 29 to 31 save
holding one of them is refused as damaged. Map files need no new format: their room byte (format 4
on) is checked against `RoomLooks.RoomNames`, so an older game refuses a map with a new room.

**Version 33 body:** the same as version 31. The table may now be 5 to 10, the Mastery reward
tables (see `TankLooks.FirstRewardTable`): a version 31 or 32 save standing on one is refused as
damaged. Their unlocks are bits in the tables bought, as before. Map files need no new format: the
table byte (format 4 on) is checked against `TankLooks.Tables`, so an older game refuses it.

**Version 34 body:** everything in version 31 (and 33), then whether the living wall is on (one byte,
0 or 1) and whether it has been bought (one byte, 0 or 1; anything above 1 is refused as damaged).
Older saves load with no living wall, not bought.

Shared map files are format 7 when the back wall is a living wall: format 6, then one byte (1). A
new game from such a map gets the living wall as bought, like deep relief.

**Version 35 body:** everything in version 34, then the back wall sections (buildable backdrop
part 1): how many sections the wall is split into (one byte, 1 to 4), then sections 2 to 4's
theme (three bytes, as the version 29 back wall choice) and height (three bytes, 40 to 100), then
whether sections have been bought (one byte, 0 or 1). Section 1 is the version 29 back wall and
height. Older saves load as one section.

Shared map files are format 8 when the back wall is split: format 7, then the number of sections
and sections 2 to 4's themes and heights (as in the save). A new game from such a map gets the
sections and their themes as bought.

**Version 36 body:** everything in version 35, then the wall brush's shaping of the back wall
(buildable backdrop part 2): the number of columns (int16, 2 to 256), then 14 rows of that many
points from the bottom up (sbyte each, -127 carved back to 127 pushed out; -128 is refused as
damaged), then whether the wall brush has been bought (one byte, 0 or 1). The grid's points are
0.4 apart, centred on the middle of the back wall; a load lines it up by the middle with a grid
sized for the tank. Older saves load with a flat wall and the brush not bought.

Shared map files are format 9 when the wall has been shaped: format 8, then the shaping as in the
save (columns and points). A new game from such a map gets the brush as bought.

**Version 37 body:** everything in version 36, then the side walls (buildable backdrop part 3: one
byte, bit 1 the left side, bit 2 the right; anything above 3 is refused as damaged) and whether
they have been bought (one byte, 0 or 1). Older saves load with clear side glass.

Shared map files are format 10 when there are side walls: format 9 (with the wall shaping written
even when flat), then the side wall byte. A new game from such a map gets side walls as bought.

**Version 38 body:** the same as version 37. The wall features (buildable backdrop part 4: part
kinds 55 wall waterfall, 56 wall cave, 57 basking rock and 58 cricket colony) are allowed; a save
of version 30 to 37 holding one is refused as damaged. Research bit 15 (wall features) can be set.

**Version 39 body:** the same as version 38. The ancient landmarks (themed landmarks part 1: part
kinds 59 pyramid, 60 obelisk, 61 frog sphinx, 62 stepped temple and 63 ball court) are allowed; a
save of version 38 holding one is refused as damaged (older ones already refuse kinds from 55). Research
bit 16 (ancient wonders) can be set.

**Version 40 body:** everything in version 39, then the front glass's curve (buildable backdrop
part 5: one byte, 0 flat, 1 bowfront, 2 deep bow; anything above 2 is refused as damaged) and
whether curved glass has been bought (one byte, 0 or 1). Older saves load with a flat front.

Shared map files are format 11 when the front glass is curved: format 10 (with the wall shaping and
side wall byte written even when there are none), then the curve byte. A new game from such a map
gets curved glass as bought.

**Version 41 body:** the same as version 40. The Japanese garden (themed landmarks part 2: part
kinds 64 pagoda, 65 torii gate, 66 moon bridge, 67 stone lantern and 68 tea house) is allowed; a
version 39 or 40 save holding one is refused as damaged. Research bit 17 (Japanese garden) can be set.

**Version 42 body:** the same as version 40. The Chinese garden (themed landmarks part 3: part
kinds 69 garden pavilion, 70 moon gate, 71 zigzag bridge, 72 great wall section and 73 watchtower)
is allowed; a version 41 save holding one is refused as damaged. Research bit 18 (Chinese garden)
can be set.

**Version 43 body:** the same as version 40. The old churches (themed landmarks part 4: part kinds
74 Gothic chapel, 75 onion-dome church, 76 bell tower and 77 cloister arches) are allowed; a version
42 save holding one is refused as damaged. Research bit 19 (Old churches) can be set.

**Version 44 body:** the same as version 40. The famous landmarks (themed landmarks part 5: part
kinds 78 leaning tower, 79 iron lattice tower, 80 clock tower, 81 standing stones and 82 arena
ruin) are allowed; a version 43 save holding one is refused as damaged. Research bit 20 (Famous
landmarks) can be set. The clock tower's hands follow the computer's clock and are not saved.

**Version 45 body:** the same as version 40. The Nordic lands (themed landmarks part 6, the first
world tour set: part kinds 83 stave church, 84 Viking longhouse, 85 longship, 86 rune stone and 87
red fishing cabin) are allowed; a version 44 save holding one is refused as damaged. Research bit 21
(World tour: Nordic lands) can be set. A longship's height follows the water, so nothing new is saved.

**Version 46 body:** the same as version 40. The Middle East and North Africa (themed landmarks part
7: part kinds 88 domed palace, 89 minaret, 90 courtyard fountain, 91 souk stall, 92 desert tent and
93 windcatcher) are allowed; a version 45 save holding one is refused as damaged. Research bit 22
(World tour: Middle East & North Africa) can be set.

**Version 47 body:** the same as version 40. Mexico and Latin America (themed landmarks part 8: part
kinds 94 mission church, 95 hacienda, 96 papel picado and 97 Andean terraces) are allowed; a version
46 save holding one is refused as damaged. Research bit 23 (World tour: Mexico & Latin America) can
be set.

**Version 48 body:** the same as version 40. Africa (themed landmarks part 9: part kinds 98 stone
enclosure, 99 round thatched hut, 100 painted wall and 101 baobab tree house) is allowed; a version
47 save holding one is refused as damaged. Research bit 24 (World tour: Africa) can be set.

**Version 49 body:** the same as version 40. South and Southeast Asia (themed landmarks part 10: part
kinds 102 palace with chhatris, 103 stepwell, 104 Thai stilt house and 105 temple tower) are allowed;
a version 48 save holding one is refused as damaged. Research bit 25 (World tour: South & Southeast
Asia) can be set.

**Version 50 body:** the same as version 40. Europe and the Pacific (themed landmarks part 11: part
kinds 106 Dutch windmill, 107 Swiss chalet, 108 Greek island chapel, 109 Venetian bridge, 110 moai
heads and 111 overwater hut) are allowed; a version 49 save holding one is refused as damaged.
Research bit 26 (World tour: Europe & the Pacific) can be set. The windmill's sails turn with the
game's clock and are not saved.

**Version 51 body:** the same as version 40. The Western frontier town (themed landmarks part 12: part
kinds 112 saloon, 113 general store and sheriff's office, 114 water tower, 115 hitching rail and 116
frontier chapel) is allowed; a version 50 save holding one is refused as damaged. Research bit 27
(Wild West: frontier town) can be set.

**Version 52 body:** the same as version 40. The wild West's open range (themed landmarks part 13: part
kinds 117 saguaro cacti, 118 tumbleweeds, 119 covered wagon, 120 mine entrance, 121 wind pump, 122 log
cabin and 123 campfire) is allowed; a version 51 save holding one is refused as damaged. Research bit 28
(Wild West: the open range) can be set. The rolling tumbleweed and the wind pump's wheel move with the
game's clock and are not saved.

**Version 53 body:** the same as version 40. Themed landmarks part 14, theme sets: the tank style may
also be 6 (Zen garden), 7 (Meadow), 8 (Red rock) or 9 (Savanna), and a request may be kind 11 (have
some pieces of a landmark theme set in the tank; its detail byte is the set, 0 to 12, see `ThemeSets`).
A save from version 52 or older holding either is refused as damaged. Which set the music leans toward
is worked out from the parts in the tank and is not saved.

**Version 54 body:** the same as version 40, then Alternative reality (Phase 7 part 1): on (bool), and
only when on: stage (byte, 0 waiting for the first leap, 1 sudden leaps, up to 6), leaps so far (int32),
leap progress and the progress the next leap needs (two floats), the simulation time the tank was
awakened and of its first leap (two doubles, -1 = not yet), the id of the first frog to wake and of the
latest leap's frog (two int32), the last tank health score looked at (byte), seconds until the next
look (float), the story cards seen (uint16, one bit each, see `AwakeningCard`) and the card waiting
(byte, its number + 1, or 0). Mutation 9 (the Spark, two bits 18 and 19 in a set of genes) is allowed
from this version; a save from version 53 or older with a sparked frog is refused as damaged, and so
is a version 54 save with a sparked frog in a tank that is not awake.

**Version 55 body:** the same as version 54, then how used to the keeper each agent is (realistic
behaviour part 3): one byte per agent (0 wild to 255 fully tame), in the same order as the agents. Goal
14 (hide after a scare) is never written: a frog hiding is saved as wandering (goal 1), because a scare
is over in moments. Older saves load with every frog wild (0).

**Version 56 body:** the same as version 55, then each agent's favourite resting spot (realistic
behaviour part 4), in the same order as the agents: whether it has one (bool), then its X and Z (two
floats) only if it has. Older saves load with no favourite spots.

**Version 57 body:** the same as version 56, then the water lying on the ground (Phase 8 part 2, see
`SurfaceWater`): whether any cell is wet (bool), then, only if so, every environment cell's water
(float, 0 to 1, in the same order as the temperatures); then the fog on the four glass walls (four
floats, 0 to 1: front, back, left, right). Older saves load with dry ground and clear glass.

**Version 58 body:** the same as version 57, then, for each plant part (leafy plant, fern, moss pad and
the new climbing vine, part kind 124) in the same order as the parts: how far it has grown and how
healthy it is (one byte each, 0 to 255 for 0 to 1) and its trouble (one byte: 0 none, 1 dry, 2 soggy,
3 scorched). See `PlantLife`. Older saves load with every plant healthy and as planted.

**Version 59 body:** the same as version 58, then a bool: is there anything in the living soil? If so,
for every environment cell (row by row, as the humidity grid) four float32s: waste, mold (0 to 1),
springtails (0 to 1) and isopods (0 to 1). The tank's dirt is worked out from the waste and mold
(see `SoilLife`); the version 10 dirt number is still written, and older saves spread it evenly over
the ground with no cleanup crew.

**Version 60 body:** the same as version 59, then a bool: does any frog carry colour-morph or pattern
genes? If so, for every agent (in order) its genes and then its mate's genes, and then for every
escaped frog its genes, each as: morph genes (uint16, two bits per morph: 0, 1 or 2 copies; morphs
are Golden, Powder, Banded, Red, Patternless), then three float32 pattern genes (spots, spot size,
bands, each -1 to 1). See `Morphs`. Older saves load with no morph genes and the species' own pattern.

**Version 61 body:** the same as version 60, then a bool: are there any fruit flies? If so, every
cell's flies (float32, 0 to 1, in `EnvironmentField` order). Then for every fruit dish, in the same
order as the parts, how rotten its fruit is (one byte, 0 fresh to 255 spent). See `FruitFlies`. Older
saves load with no flies.

**Version 62 body:** the same as version 61, then a bool: is any terrain point dented? If so, one byte
per terrain point (in `TerrainGrid` order): its dent in millimetres. The heights saved earlier already
include the dents. Then a bool: is any point packed? If so, one byte per point: how packed it is
(0-255). See `Substrate`. Older saves load with no dents and loose ground.

**Version 63 body:** the same as version 62, then a bool: is there anything on the goal board? If so, for
each goal size (quick, session, long): goals finished (int32); a bool and, if true, the picked goal; the
number of offers (byte, at most 3) and each offer. Then the number of the player's own goals (byte, at
most 6) and each as a string. A goal is its kind, A and B (a byte each), then type, target and the next
frog id when it was picked (int32 each), then its progress (float32). See `GoalBoard`. The layout of
choice events and orders did not change, but choice kinds 6-17 and order kinds 4-5 are only allowed from
this version, and the choice marks (which have always had their own length) are now 36 long. Older saves
load with an empty board, which fills with offers within a few seconds.

**Version 64 body:** the same as version 63, then a bool: is there anything on the commission board? If
so: commissions finished, stars and rank points won (int32 each); the past work (a byte count, at most 30,
then client, size and stars, a byte each); the offers (a byte count, at most 3, then each brief); and a
bool for whether one is being worked on. If so, its brief, then the first part id that counts (int32), the
last and best scores (int32, -1 for none), when the opening ends and when the next may start (float64),
the act (byte), and the guests and seconds counted so far (float32 each). A brief is its client and size
(a byte each), then its lines (a byte count, then need and A as bytes and the target as an int32). See
`CommissionBoard`. Older saves load with no commissions, and three clients come within a second.

**Version 65 body:** the same as version 64, then a bool: is there any frog culture (Alternative reality
stage 2)? If so: the firsts already announced (uint16, one bit each) and seconds to the next piece
(float); the styles (a byte count, one per species: known (bool), encouraged form and colour (two bytes,
0 = none), and when known the hue and richness (floats), things made (int32), then the liking for each of
the 5 art forms and 4 wearables (floats, 0 to 1)); the frog-made pieces (a byte count, at most 48: part
id and maker's id (int32), species (byte), hue (float), kept (bool)); the outfits (int32 count: frog id
(int32), wearable (byte), hue (float), red, green, blue); the order (a bool, then frog id (int32, 0 for
art), wearable, form, size, colour (bytes), x, z); the piece being made (a bool, then frog id (int32),
wearable, form (bytes), scale, turn, x, z, where the frog stands (x, z), seconds done and left (floats),
ordered (bool), colour (byte)); the three show themes on offer (bytes); shows held, their stars and rank
points (int32), the rest left (float); and the models of a show that is on (a byte count, 0 or 4: their
ids (int32), then theme (byte), x, z, seconds left and seconds in place (floats)). See `CultureState`. The
frog-made parts (kinds 128 pebble stack, 129 pebble spiral, 130 shell ring, 131 leaf fan and 132 insect
dish) are allowed from this version; an older save with one is refused.

**Version 66 body:** the same layout as version 65. Alternative reality's ties to the rest of the game are
allowed: goals 19 to 25, requests 12 to 15, wishes for an outfit (A from 200) or a frog-made piece (A from
210), brief needs 11 to 13, clients 10 to 12 and choice cards 18 to 21 (so there are eight more answer
counts). An older save with one of these is refused.

**Version 67 body:** version 66, then expeditions: a flag (bool), and if it is set the plants and curios
found (uint16, one bit per part kind from 133), the number of places (byte, 5) and trips finished to each
(uint16), finds brought home in all (int32), the money unit of the finds at home (float) and those finds.
Then whether a trip is out (bool), and if so its place, what it looks for, its range and stops done (four
bytes), seconds of walking left (float), whether it is heading home (bool), its money unit (float), what
happened last (string, at most 300 characters), the finds in the pack and the ways on (a count byte, 0 or 2,
then kind and rarity bytes). Finds are a count byte, then five bytes each: kind (0 frog, 1 plant, 2 curio),
rarity (0 to 2), place, species and sex. See `ExpeditionBoard`. Parts 133 to 142 (bromeliad, amber, living
stones, desert rose, pitcher plant, ammonite, beach orchid, giant clam shell, glow fungus, geode) and goals
26 and 27 are allowed from this version; an older save with one is refused.

**Version 68 body:** version 67, then trouble to prepare for: a flag (bool, false for a tank that still has the
starting settings), and if it is set the level (byte: 0 off, 1 calm, 2 normal, 3 wild), seconds to the next
warning and seconds of settling left (floats), the number of kinds (byte, 5) and how often each was met
(int32), how many were handled, stars and rank points (int32), the last kind (byte) and its score (sbyte, -1
for none). Then whether one is here (bool), and if so its kind (byte), whether it is running (bool), seconds
left (float), the plan (byte), whether that was paid for (bool) and its price (float), three needs (check
byte, target int32), and points for being ready, comfort added up and seconds counted (floats). See
`TroubleBoard`. Goal 28 is allowed from this version; an older save with it is refused.

**Version 69 body:** version 68, then the frog derby: a flag (bool, false for a tank that never raced or trained
a frog), and if it is set the cups won (byte, 0 to 6), grudge matches won (int32, only once all cups are won),
races run and rank points (int32). Then a ushort count of trained or raced frogs, each with its id (int32), what
it is training (sbyte, -1 for nothing), races and wins (int32) and five floats of skill learnt (sprint, swim,
climb, nerve, stamina; 30 in all at most). A race that is on is not saved: after loading, the frog is simply
where it was. See `DerbyBoard`. Part 143 (race flag) and goals 29 to 31 are allowed from this version; an older
save with one is refused.

**Version 70 body:** version 69, then factions (Alternative reality stage 3): a flag (bool, false for a tank whose
frogs never had families), and if it is set the next family id (int32), seconds to the next meeting and until
talks can be held again (floats), meetings held, feuds settled and rank points (int32). Then the families (a byte
count, at most 8): id (int32), species (byte), whether it is a faction yet (bool), and if so its name (string, 1
to 28 characters), hue (float), what it values (byte, 0 to 3), the middle of its ground (x, z), how far it reaches
compared to others its size (float) and its leader's frog id (int32). Then who belongs to which (an int32 count,
then frog id and family id), and how they get on (a byte count: two family ids, lower first, standing from -100
to 100 (float), a byte of bits: 1 feuding, 2 allied, 4 were allies before, and meetings held (int32)). Then
whether a meeting is on (bool), and if so its kind and talk (bytes), what was paid (float), the two family ids,
each side's delegates (a byte count of at most 3, then frog ids), x, z, seconds done and seconds left (floats).
See `FactionState`.

**Version 71 body:** version 70, then the last three stages of Alternative reality, each a flag (bool) and, if it is
set, its state.
*Language* (`LanguageState`): words learned, worked out and rank points (int32), seconds to the next question, the
next saying and until the player can speak again (floats). Then the languages (a byte count, at most 8): faction id
(int32), known words (uint32, one bit each) and 24 times a word (string) and how often it was heard (byte, 0 to
24). Then whether a question is open (bool), and if so its faction id (int32), word, topic and three answers (bytes).
*Technology* (`TechState`): what is invented (uint16, one bit each), 9 times the work done (float) and the inventor's
frog id (int32), what frogs built (a uint16 count, then part id and faction id), what the player wants next (byte: 0
for nothing, else the invention + 1), whether copies are allowed and a spot was picked (bools), the spot (x, z),
seconds to the next project, until the player can help and until the next frog stands up (floats) and rank points
(int32). Then whether something is being built (bool), and if so what (byte), the faction id, x, z, rotation, seconds
left (floats) and the builders (a byte count of 1 to 3, then frog ids).
*Far future* (`FutureState`): the visions on offer (a byte count of at most 3, then bytes), the chosen one (byte: 0 for
none, else the vision + 1), what was counted when it began (int32), calm seconds, seconds left and seconds to the
next offer (floats), visions fulfilled and rank points (int32), the Line's faction id (int32, 0 for none) and
mutation (byte), whether the Hush was found (bool), and the finished Lines (a byte count of at most 24, then strings).
Parts 144 to 152, mutation 10 (upright), requests 16 to 18 and stages 4 to 6 are allowed from this version; an older
save with one is refused.

**Version 72 body:** version 71, then one flag byte about Alternative reality: 1 if the tank knows the copy kept from
before it was awakened, 2 if anything of the last stage is worth saving. With 1, the copy's name (uint64; its file is
`before-awakening-<16 hex digits>.ftsv`). With 2, the *last stage* (`BeyondState`): what they are letting go of (byte: 0
machines, 1 bodies, 2 data, 3 nothing left), quiet seconds before the stage and seconds to the next thing (floats),
whether the player asked them to wait (bool), machines gone (int32), kinds of data let go of (byte, 0 to 6), and the
frogs that are light (an int32 count, then ids).
Stage 7 and story cards 12 to 15 are allowed from this version; an older save with one is refused.

**Version 73 body:** version 72, then, only while a choice card of kinds 22 to 29 is waiting, what it is about (two
int32: two faction ids, one faction id, or an invention; whatever the card doesn't use is ignored). If that is no longer
in the tank, the card is dropped when the save is loaded. Goals 32 to 46 and choice cards 22 to 29 (Alternative reality,
stages 3 to 6) are allowed from this version; an older save with one is refused. For goals 35, 37, 40 and 45, the "next
frog id when it was picked" is what was counted by then instead (words learned, words worked out, inventions, visions).

**Version 74 body:** the same as version 73. The map's biome may also be 6 (cloud forest), 7 (mangrove), 8 (canyon),
9 (savanna), 10 (snowy peaks) or 11 (cavern), and the tank style 10 (Cloud forest), 11 (Mangrove), 12 (Snowy peaks) or
13 (Cavern). An older save with one is refused. Shared map files and map codes may hold the new biomes too, with no new
format: an older game says it doesn't have that biome.

**Version 75 body:** the same as version 74. Frog species 6 to 11 (yellow-banded dart frog, blue dart frog, Vietnamese
mossy frog, pied warty frog, ornate horned frog, Cranwell's horned frog) and research 29 (dart frogs) are allowed from
this version; an older save with such a frog is refused. The discovered hybrids (uint64, since version 6) stay an 8 by 8
table: a pair of species 0 to 7 is bit `lower * 8 + higher`, and a pair of species 8 to 15 is bit
`(higher - 8) * 8 + (lower - 8)`, on the other side of the diagonal, which older saves never used.

**Version 76 body:** the same layout as version 75. It marks saves that may use rooms 10 to 15 (greenhouse, library,
ship's cabin, concert hall, diner, space station) or tables 11 to 16 (potting bench, travel trunks, treasure barrels,
grand piano, giant toadstools, diner counter); an older save with one is refused. Map files already carry both numbers and
check them against `RoomLooks.RoomNames` and `TankLooks.Tables`, so an older game refuses a map that uses a new one.

**Version 77 body:** the same layout as version 76. It marks saves that may use back walls 10 to 12 of
`TankLooks.BackWalls` (sunken ship, city skyline, outer space), in any section or bought; an older save
with one is refused. Map files already carry the numbers and check them, so an older game refuses a map that uses one.

**Version 78 body:** the same layout as version 77. Part kinds 153 (rope bridge) and 154 (gazebo) are allowed from this
version; an older save with one is refused. Map files and blueprints check part kinds, so an older game refuses those too.

**Version 79 body:** everything in version 78, then four bytes: whether the tank is round (0 or 1; a round tank's half-size X
and Z are equal, both its radius), the glass height (0 normal, 1 tall, 2 extra tall; anything above 2 is refused as damaged),
whether round tanks have been bought and whether tall glass has been bought (0 or 1 each). Older saves load as a rectangle
with normal glass.

**Version 80 body:** the same layout as version 79. Part kinds 155 (wattle fence) and 156 (bamboo fence) are allowed from this
version; an older save with one is refused. Map files and blueprints check part kinds, so an older game refuses those too.

Shared map files are format 12 when the tank is round or its glass is taller: format 11 (with the curve byte written even
when the front is flat), then the round byte and the glass byte. A new game from such a map gets them as bought. Other maps
keep the older formats, so older games can still open them.

Since the room upgrades' bigger tanks, the map settings' tank size byte (version 11 onwards, and in
map files) may also be 3 (grand, 44 × 24), 4 (wall-length, 64 × 28) or 5 (room tank, 80 × 36). This needed no new version:
the tank's own half-sizes were always saved, so an older game that doesn't know these sizes still
loads the right tank and only names its map size "standard".

Shared map files are format 3 when some part is not classic: format 2 (the build's nodes, even if 0),
then each part's material and pattern (two bytes). Blueprints (`FTBP1:`) are format 2 in the same
case: format 1, then each part's material and pattern. Classic-only maps and blueprints keep the
older formats, so older games can still open them.

Shared map files (`FTMF1:`) are now format 2 when the tank has a build: format 1, then the build's
nodes (uint64). A map with no build is still written as format 1, so older games can open it.

Loading a version 5 or earlier save makes every frog pure-bred with no mutations and generation 0,
with eggs being carried for a male of the mother's own species, the mutation boost off, and nothing
found or registered yet.

Loading a version 4 or earlier save gives every frog no loneliness and no territory (males claim
one again within a few seconds), with breeding on, no limit, and both counts at zero.

Loading a save from version 3 or earlier makes every frog a grown White's tree frog with average
genes and no known parents; odd ids become female and even ids male, and each frog gets a lifespan
worked out from its id that leaves it at least 20 more minutes.

Loading a version 2 save gives frogs an adult age and crickets a lifespan worked out from
their id. Loading a version 1 save gives flat ground at the default height, no devices, and room
conditions, with every agent placed on the ground.

Saves are written to a temporary file and then swapped in, so a crash while saving never
destroys the previous save. Quick-saves go to Unity's `Application.persistentDataPath/saves/`.

## Rules for changing the format

1. **Never change how an existing version is read.** Old saves and shared files must keep loading.
2. To add or change data: bump `CurrentVersion`, change `Write`, add a `ReadV2` (etc.) and a
   `case` for it in `Read`. Older readers fill new fields with sensible defaults.
3. Keep a frozen sample of **every** version, including the current one. The samples are stored
   as text so both Unity and the plain .NET tests can read them: `Version1Sample` to
   `Version11Sample` in `Assets/Tests/EditMode/SaveSystemTests.cs`, and `Version12Sample`,
   `Version13Sample` to `Version21Sample` (and later ones) in `Assets/Tests/EditMode/SaveCompatibilityTests.cs`. After bumping the version,
   save a small tank with the new game (`System.Convert.ToBase64String(SaveSystem.ToBytes(world))`),
   add it as `Version22Sample` (and so on), add it to the `Samples` list, and write a short
   `Version22Save_StillLoads` test for what is new.
4. Files from a *newer* game are refused with a clear message instead of being misread.

### What the compatibility tests check

`SaveCompatibilityTests` runs on every push, in Unity and in plain .NET:

* there is a sample for every version from 1 to `CurrentVersion`, and each really is that version;
* every sample loads, upgrades to the current version without losing the tank (frogs, parts,
  devices, ground, money, registered species, map), saves the same way twice in a row, and then
  plays on for a minute of game time without anything breaking;
* the newest sample saves back **byte for byte**. If someone changes what is saved but forgets to
  bump the version, this test fails and says what to do;
* frozen samples of a shared map, species and blueprint still open, and a map played and shared
  again has the same fingerprint (so two computers really end up with the same map).

## Shared files (maps, species, blueprints)

Shared files are plain text so they can be pasted into a message. Each starts with a prefix that
says what it is, then the data packed with Deflate and written as base64, then a dot and an 8-digit
fingerprint (FNV-1a of the unpacked data). A file whose fingerprint does not match is refused as
damaged, and two players can compare fingerprints to check they have exactly the same thing.

* **Map files** (`.ftmap`, prefix `FTMF1:`): format version (int32, 1), name, author, the map
  settings (as in save version 11), tank half-size X and Z, cell size, water level, the number of
  ground points and every point's height (float) and layer (byte), room temperature and humidity,
  style set, the devices (kind, position, on/off, two settings, automation tier, target) and the
  building parts (as in save version 7). No animals.
* **Species files** (`.ftsp`, prefix `FTSP1:`): format version (int32, 1), name, author, the type
  (see `Lineage.TypeOf`), then a female's species and genes and a male's species and genes (genes
  as in save version 6). Both frogs must be of the file's type.
* **Blueprints** (`.ftbp`, prefix `FTBP1:`) are described in `Blueprint.cs`.

The same rules apply as for saves: never change how an existing format version is read, and keep
the frozen samples in `SaveCompatibilityTests` passing.

