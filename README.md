# Frog Terrarium

A sandbox terrarium builder and management sim. You design living habitats and run a
frog-keeping business while hundreds of frogs and insects live their own need-driven
lives inside them. Built solo in Unity 6 as a hobby project.

* **Design brief and pillars:** [docs/DESIGN_BRIEF.md](docs/DESIGN_BRIEF.md)
* **How the code is organised:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
* **Branches and pull requests:** [docs/BRANCHING.md](docs/BRANCHING.md)
* **Automatic builds (one-time licence setup):** [docs/CI_SETUP.md](docs/CI_SETUP.md)
* **Save file format rules:** [docs/SAVE_FORMAT.md](docs/SAVE_FORMAT.md)
* **Art and audio licences:** [docs/ASSET_LOG.md](docs/ASSET_LOG.md)
* **Releasing a build for players (GitHub Releases and itch.io):** [docs/RELEASING.md](docs/RELEASING.md)

## Opening the project

1. Install [Unity Hub](https://unity.com/download) (free) and sign in with a free Unity account.
2. In Unity Hub, install editor **6000.3.29f1** (Unity 6.3 LTS). Using exactly this version
   matters: the automatic builds use the same one. Add the **Windows Build Support (Mono)** module.
3. Unity Hub > **Add** > **Add project from disk** > choose this folder.
4. The first open takes a few minutes. The **Sandbox** scene is created and opened for you
   (or use the menu **Frog Terrarium > Create or Open Sandbox Scene**).
5. Press **Play**. You should see a tank of hilly ground with a pool, a heater, a mister and a
   feeder, green frog blobs hunting dark cricket specks, the build bar along the bottom, and the
   debug overlay in the top-left corner. Click a frog to see its needs and what it is thinking.

### Controls in the sandbox

These are the starting keys. Every key in this list except Esc, Shift, Ctrl and the mouse can be
changed in the **Settings** window (Settings button or F1).

| Key / mouse | Action |
| --- | --- |
| Left mouse | Use the current tool from the build bar (sculpt, paint, place, select) |
| Right mouse drag | Orbit the camera |
| Middle mouse drag, or WASD / arrow keys | Pan |
| Scroll wheel | Zoom toward the mouse pointer (Settings can switch it to the middle of the screen) |
| Double-click (Select tool) | Centre the camera on that frog or spot; outside the tank, see the whole tank |
| [ and ] | Smaller / bigger brush |
| Ctrl+Z / Ctrl+Y | Undo / redo a terrain stroke (last 50) |
| Delete | Remove the selected device or building part |
| R / Shift+R | Turn the part or blueprint being placed (or the selected part) |
| G | Switch between grid placement (25 cm steps, 45° turns) and free placement |
| Esc | Back to the Select tool |
| H | Show or hide the tank health screen (also the Health button) |
| O or F3 | Show or hide the stats overlay (also the Stats button) |
| B or F8 | Run the 20-second speed test with 500 animals (also the Speed test button) |
| F5 / F9 | Quick-save / quick-load (also the Save and Load buttons). The game also autosaves every 5 minutes, on quitting and before another tank replaces yours: Menu > Files |
| F1 | Settings: keys, menu size, colour-blind colours, high contrast, camera speeds |
| P | Pause |
| Quit button | At the end of the tool bar (also in Menu). Asks first, and says whether your tank will be saved |
| 1 / 2 / 3 | Speed x1 / x2 / x4 (also the 1x 2x 4x buttons at the top left) |
| F | First-person build mode: walk around inside the tank (also the Walk in button) |

In first-person build mode: the mouse looks around, WASD walks, Shift runs, Space hops (press it
twice quickly to fly; then Space goes up and Shift down), V switches between frog size and builder
size, and E frees the mouse to use the menus (right click picks it up again). The crosshair aims the
Build tool: left click places the piece (hold it and walk to lay a run of paths or walls), right
click removes the piece you look at, middle click copies it into the hotbar. 1-9 or the scroll wheel
pick a hotbar piece. F or Esc goes back to the orbit camera.

## Running the tests

In Unity: **Window > General > Test Runner**, then **Run All** on the *EditMode* and *PlayMode*
tabs. The same tests run automatically on GitHub for every push.

## Status

Phase 0 (foundations) is done. Phase 1 (the vertical slice) has terrain sculpting and painting
with undo, water pools, temperature and humidity driven by the terrain, a heater and a mister,
White's tree frogs with hunger, thirst, sleep and comfort, house crickets that breed, wander and
flee, a feeder, a frog inspector, grouped alerts, and a speed test (B key or the Speed test button). The art is
still placeholder shapes.

Phase 2 adds whole frog lives (egg, tadpole, froglet, juvenile, adult, elder), breeding and family
trees, genes passed from parents, the red-eyed tree frog and the Oriental fire-bellied toad, stress
and escapes, loneliness, territorial males, and a **Frogs** button for population controls
(breeding on or off, a frog limit, collect eggs, rehome extras).

Phase 3 has started with mutations and hybrids: three more real species (White-lipped tree frog,
Morelet's tree frog, yellow-bellied toad), each a close relative of a starting species so the two
can make hybrids, nine mutations that show on the frog and change how it lives (teeth, claws, giant
eyes, long legs, loud call, albino, blue, black, stubby legs), and a **Species** button with the
species book, where a new kind of frog that has bred true for three generations can be named and
registered as a new species. The **Frogs** panel has a sandbox **Mutation boost** switch.

There are now twelve species. The newest are three more pairs of relatives: yellow-banded and blue dart
frogs (tiny, bold, out by day), Vietnamese mossy and pied warty frogs (they play dead when scared), and
ornate and Cranwell's horned frogs (they sit still and wait for dinner to walk past).

Phase 3 part 2 adds building: a **Build** button opens a menu of twelve parts (rock, slab, log,
branch, hide, plant, fern, moss pad, wall, pillar, platform, ramp) that snap together, stack on
slabs and platforms, turn, resize (50% to 200%) and take any colour. Grid or free placement (G).
Click a placed part to resize, turn, recolour, move (what stands on it comes along), copy or delete
it. Parts matter to frogs: hides, logs, plants and platforms give cover that calms them, tree frogs
like to perch on logs, branches, plants and ramps, plants shade the ground, and plants and moss
keep the air damp. A build can be saved as a **blueprint**, a short line of text starting `FTBP1:`
that is also saved as a `.ftbp` file and copied to the clipboard, so it can be placed again (turned
or elsewhere) or shared with someone else, who pastes it in with **Paste from clipboard**.

Phase 3 part 3 adds **money mode**, on for new games (the **Money** button at the top left can switch
back to the free sandbox; tanks from older saves stay in the sandbox). Frogs, crickets, devices and
parts cost money; heaters and misters use power and the tank has upkeep. Money comes from visitors
(more come to a tank with many species, hybrids, mutations, new species, frogs and varied
decorations, and a good reputation), from selling frogs (rare ones are worth much more: hybrids,
mutations and registered species) and from buyers' orders. Research points from discoveries, new
species, orders and visitors unlock more species, parts, the feeder, the mutation boost and
marketing.

Phase 3 part 3b adds **bigger tanks** and **style sets**, both in the Build menu's Tank section.
A tank can grow from 20 × 12 m to 26 × 16 m and 32 × 20 m, and (room upgrades) on to a grand
44 × 24 m, a wall-length 64 × 28 m tank that runs along most of the room's back wall, and finally an
80 × 36 m room tank, as big as the room allows; everything stays where it is and new
flat ground is added around it. Six style sets (classic, rainforest, desert, riverbank, volcanic,
moonlit) change the ground and backdrop colours and add matching part colours. The same section
picks the **table** the tank stands on: the basic wooden table (free), an aquarium cabinet, a
rustic log table, a modern white table or a stack of books (or, in money mode, a reward table
unlocked by each Mastery school's keystone: a museum plinth, lab bench, tree stump, arcade cabinet,
gear stand or frog statue), in any of five finishes, with a desk lamp,
potted plant, coffee mug, cricket tub or spray bottle standing beside the tank if you like; bigger tanks get longer tables with more legs or doors. Below that, the **back
wall** behind the glass (the style's own, any of the five stone and cork panels, or jungle roots,
temple ruins, a mushroom cave or waterfall rock), how tall it is, whether it is in **deep relief**
(bolder rock with big outcrops and hollows), whether it is a **living wall** (moss, ferns and
trailing vines growing over it), and the **room** behind the tank: a living room, the frog shop, or a classroom, a science lab, a
museum, a log cabin, a beach house or the Frog Fair tent. The **climbing wall**
(a research in money mode) adds a wall ledge, a vine net and a wall planter to the parts list: they
hang on the back wall, and frogs climb up to them by themselves to sit, clamber about or rest.

Phase 3 part 4 adds **automation** and the **tank health screen**. Each device can run on its
basic setting (thermostat or timer), on a **sensor** (misters spray when the air gets too dry,
feeders release crickets when food runs short and refill themselves) or **smart**, where a smart
controller sets it to suit the frogs near it, so every corner can have its own climate. Frogs make
the tank dirty over time; clean it by hand, with a cleaning service or with the controller. The
Health button (or H) shows one score for the tank, how each species is doing against what it likes,
food, water, cleaning, and all warnings grouped by what they are about.

Phase 4 part 1 adds **new games on generated maps**. The **New** button opens the New game window:
pick one of twelve biomes (Classic, Rainforest, Desert, Riverbank, Islands, Volcanic, Cloud forest,
Mangrove, Canyon, Savanna, Snowy peaks, Cavern), type any word or
number as the seed, choose the tank size and how hilly, wet and green it is, and start in money mode
or the sandbox. A preview shows the map as you change things. Every map has a **map code** such as
`FTMAP1:rainforest:48213:large:120:80:100`; paste one into the window to make exactly the same map.
In the sandbox, the Money menu lists **sandbox rules** that switch off hunger and thirst, climate,
loneliness, stress and escapes, old age, dirt or the feeders running out.

Phase 4 part 2 adds **scenarios**: the Scenarios tab of the New game window has six ready-made
challenges, such as rescuing frogs from a desert tank with everything switched off, or breeding a
hybrid and a mutation in a rainforest. Each has goals, usually a time limit, and sometimes a limit on
escapes. A tracker at the top left shows how you are doing; finish in half the time for 3 stars.

Phase 4 part 3 adds the **Files** window for sharing. Save this tank's map as a `.ftmap` file (the
ground exactly as you sculpted it, the devices and every building part), or share a registered
species as a `.ftsp` file with a breeding pair. Send the file, or copy its text into a message; your
friend pastes it into their Files window and can play the map or add the pair. Every file shows a
fingerprint, so you can check you both have exactly the same thing. Blueprints show up here too.

Phase 4 part 4 adds the **Settings** window (Settings button or F1). Change any key (each action
can have two), make the menus and text bigger or smaller, switch on colour-blind friendly colours
(blue and orange instead of green and red) or high-contrast menus, and set how fast the camera
turns, moves and zooms. Settings are kept on this computer, not in saves. New tests also prove
that every save the game has ever written, and the shared map, species and blueprint files, still
load and upgrade cleanly.

Phase 5 part 1 adds the **frog playground**. Research **Frog playground** (in money mode; it is
free in the sandbox) and the Build menu gains a **slide**, a **spiral staircase** and an **air
tunnel**. Nobody has to tell the frogs: while there is something to play on, frogs slowly get bored
(young and bold frogs sooner), then walk over and ride a piece, and come away a little happier.
Snap pieces end to end (a tunnel into a slide into a pool) and frogs go straight from one to the
next. Shy frogs wait for a quiet moment; the tunnel takes one frog at a time and uses a little
power per ride. Visitors love watching frogs play. Click a frog to see its **Bored** bar.

Phase 5 part 2 adds an **elevator** (a little lift up to a lookout ledge; three frogs fit, and they
squabble when it is full) and **teleporter pads** (research **Teleporters**; place two and frogs step
on one and pop out of the other). Traits now matter: long-legged frogs bound up the stairs in big
leaps, and tree frogs with sticky toes sometimes climb back up a slide the wrong way for another go.
Shy frogs dislike the whirr of a busy tunnel, lift or teleporter, so where you put them matters.

Phase 5 part 3 adds a **tutorial** for your first half hour. It starts by itself the first time you
play and sits in the bottom right corner: look around, click a frog, check the Health screen, dig a
pool, place some cover, add food, speed up time, build a playground piece, save, and wait for the
first eggs. Each step ticks itself off when you do it. You can skip a step, hide the panel, or skip
the whole thing, and **Restart tutorial** in Settings starts it again. There are now **|| 1x 2x 4x**
speed buttons in the bar at the top left too.

Phase 5 part 4 gives the frogs a **real body** instead of blobs: a frog-shaped body with a pale (or
red, or yellow) belly, eyes that blink, back legs that fold under and kick out when they hop,
front legs that prop them up and reach to land, webbed feet (big sticky toe pads on tree frogs),
a throat that swells when a male calls, a tongue that flicks out at insects, and tadpoles with
swishing tails. Frogs swim with a proper frog kick. And the tank has **sound**: every species has
its own call (hybrids sound in between their parents), with crickets
and a sound for each playground piece. All of it is made in code, so there are no asset
licences to worry about. **Settings** has Volume and Background sliders.

Phase 5 part 5 adds **crash reports** and **opt-in playtest stats**. If something goes wrong in the
code, the game keeps running, writes a readable report to a `crash-reports` folder and shows a note
with a button to open it. In **Settings** you can switch on **Record playtest stats**: every game
minute a line of numbers about your tank (frogs, food, comfort, money, rides and so on) is added to a
spreadsheet file in a `playtest` folder. Both stay on your computer; nothing is sent anywhere. Share
the files if you want to help find bugs and balance the game. Settings has buttons to open both
folders.

Phase 5 part 6 gets the game ready for a **free public build on itch.io**. A Release workflow
builds the game stamped with a version number, puts the zip on a GitHub Release (a download that
does not expire) and uploads it to itch.io once you add an itch.io key. The steps and a draft
store page are in [docs/RELEASING.md](docs/RELEASING.md) and [docs/ITCH_PAGE.md](docs/ITCH_PAGE.md).
The version shows at the bottom of the Settings window.

## Troubleshooting

* **Camera or keys do nothing:** open **Edit > Project Settings > Player > Other Settings** and set
  **Active Input Handling** to **Both** (or **Input Manager (Old)**). The new Input System comes later.
* **"Editor version not installed" in Unity Hub:** install exactly 6000.3.29f1 from the Hub's
  **Installs > Install Editor > Archive** link.
