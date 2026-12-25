# 3. Technical architecture

How the game is built and why. For daily work on the code, see the [developer notes](DEV-NOTES.md).

## 1. Engine: portable Godot 4.8 with C#

The first plan was Unity. It changed when the requirement became clear that nothing may have to be installed and no account created.

| Need | Godot 4.8 (.NET) |
|---|---|
| Nothing to install | One folder in `Tools/godot`; the finished game is a normal Windows program |
| Everything can be made by scripts | Scenes are built in code, exports run from the command line |
| Modern light | Forward+ renderer: area lights, soft shadows, screen-space reflections and bounce light, AgX tone mapping |
| Free of cost and duties | MIT licence, no fees |

What it lacks compared with Unity or Unreal: cheap real-time global illumination good enough for rooms (solved by baking, see 5) and ready-made asset shops (not wanted anyway).

Versions: Godot 4.8 stable mono, .NET 10, C# 14, Vulkan, Windows 64 bit. The game carries its own .NET runtime.

## 2. One rule above all: the shop does not know that a screen exists

```text
   Keyboard, controller, interface        Friends (network)        Employees
                 \                               |                    /
                  \------------  one command  ---+-------------------/
                                    |
                                    v
             World.Do(actor, command)  ->  refused with a reason, or done
                                    |
     Sim/   stock, money, market, customers, jobs, staff, web, letters ...
                                    |
                                    v
                      events ("sale", "delivery", "review" ...)
                                    |
     Game/  3D world, people, interface, sound: only read and show
```

- **`Sim/`** is plain C# with no engine types. A whole day takes less than a second to compute, so weeks of play are tested in seconds.
- **`Game/`** draws the state between two steps and sends commands. It decides nothing.
- **Players, friends and employees use the same commands.** Nobody can do something the rules do not allow.

## 3. The simulation

| Topic | Solution |
|---|---|
| Time | Ten steps a second |
| Changes | `World.Do(actor, Cmd)`: first check, then apply. Refusals are sentences for the player |
| State | One tree of plain objects (`ShopState`), saved as JSON |
| Stock | Every item is a `Unit` in exactly one place: shelf, carton, hand, basket, PC, parcel, sold |
| Reservations | Online orders, company orders and baskets reserve items before they take them |
| Money | Whole cents. Every booking has a kind and a note |
| Chance | Seven separate seeded generators, so that a change in one system does not shift the others |
| Same result everywhere | No clock, no unordered collections, own maths functions (`Det`) instead of the system's |
| Self-check | `Audit()` looks for lost or doubled items and wrong lists; the tests run it all the time |
| Walking | A* on a 25 cm grid that follows the furniture |

Because the same start and the same commands always give the same shop, saving, co-op and automatic play-throughs came almost for free.

### Parts of the rules

One file per subject in `Sim/World`: stock, layout, customers, till, market, claims, launches, web, delivery, jobs, PC, laptops, equipment, contracts, staff, careers, regulars, security, letters, money. They share the state but call each other only through a few named methods.

### Tables

Products, furniture, floor plan, people and sounds are JSON files in `Game/Data`. Scripts write most of them, tests check them: every product fits its carton and some shelf, every category can be sold early enough, every furniture size matches its model.

## 4. Playing together

**Lockstep.** The host puts all commands in order and sends them with the number of the step in which they happen. Every computer runs the same simulation.

| Topic | Solution |
|---|---|
| Transport | ENet over UDP, port 27350; search in the local network on 27351 |
| Traffic | Only commands and body positions, not the state of the shop |
| Two people reach for the same thing | The host's order decides, the other one sees the reason |
| Differences | A checksum is compared regularly; if it differs, the host sends the whole shop again |
| Joining | The host sends a compressed copy of the shop, then the running steps |
| Hiccups | Two steps in reserve; a longer backlog is worked off faster |
| Host leaves | The session ends; the shop is saved on the host's computer |
| Trust | Meant for friends. Commands are checked by the rules, there is no further protection against cheating |

## 5. Picture

| Part | Solution |
|---|---|
| Bounced light | Baked in Blender for each building stage in three layers (sales lamps, back lamps, daylight); a shader mixes them by hour, weather, power and lamp type |
| Direct light | Real area lights in the ceiling, sun with shadows |
| Reflections | Reflection probes per room, screen-space reflections from *High* |
| Goods | One instanced draw per box size with a texture array for all prints; hundreds of boxes cost little |
| Price tags, labels | Drawn once onto two sheets, again only when something changes |
| People | One mesh and few materials each; recorded movements, with head, eyes, arms and mood added |
| Screens | Till, monitors and laptops show real interfaces, drawn again only when they change |
| Distance | Automatic mesh levels of detail; Godot leaves out what is outside the view |

Occlusion culling is not used: from almost every place one looks through glass into the next room, so little could be left out.

**Quality levels** change shadows, reach of the lamps, contact shadows, screen-space bounce light, reflections, glow, edge smoothing, resolution and the number of passers-by. Every part can also be set alone.

### Speed

Time of the graphics card for one picture at 1920 × 1080, RTX 5070 Ti, 25 December 2026. 60 pictures a second allow 16.7 ms.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Largest shop, busy | 1.7 ms | 3.8 ms | 6.4 ms | 9.6 ms |
| Street | 1.7 ms | 3.3 ms | 4.6 ms | 7.5 ms |
| Workbench | 1.0 ms | 2.7 ms | 4.2 ms | 4.5 ms |

A step of the simulation takes 0.04 to 0.11 ms on average. The game uses 1.5 to 1.9 GB of memory. Smoothing edges over time (part of Ultra) needs a second set of all shaders and raises that to about 3 GB. Video memory at 1080p: 1.4 GB (Low) to 1.9 GB (Ultra). **No other computer has been measured.** Therefore the first start measures the graphics card behind the menu for two seconds and picks the quality by it (`FirstStart`).

People, clothes and shop windows are read in the background while the game runs. Names for actions and shader values are created once, because thousands of small objects a minute would make the memory clean-up stop the picture.

## 6. Saving

Compressed JSON with a short description in front, so that the list opens quickly. A new file is written next to the old one and then takes its place: a crash cannot destroy a game. `CatchUp()` adds whatever an older save does not know yet. Files are in `%APPDATA%\PC Shop Simulator\saves`.

## 7. Making the art

Everything is made by scripts, so every model can be changed and built again.

```text
ArtSource/scripts/*.py --Blender--> Game/Assets/Models/*.glb
                       --Python---> box prints, surfaces, signs, sounds, music
                       --Blender--> product photos, baked light
free sources (Rocketbox, Poly Haven, CC0 sounds) --> cleaned and converted by the same scripts
```

Models carry only names for their materials; `Mats.cs` decides how each surface looks. That keeps all wood, steel and plastic in the shop the same.

## 8. Testing

| Level | What | Time |
|---|---|---|
| Rules and data | 84 tests: stock, money, every fault and its repair, co-op order, saving, a game from an older version, all tables | 13 s |
| Weeks of play | An automatic shopkeeper runs whole shops; reports crashes, bankruptcy, stuck people, refused actions and wrong books | 30 s for six shops |
| Picture and handling | *Pilots*: small scripts that play the real game off screen and take pictures, also with controller input and two games connected | about 30 s each, several at once |
| Finished game | The same pilots with the exported program | as above |

What these cannot judge: how it feels, how it sounds, and other computers. See [risks](07-Risk-Assessment.md).

## 9. Size

| | |
|---|---|
| Rules | 32 files, 7,700 lines |
| Game | 85 files, 14,600 lines, 25 shaders |
| Tests | 14 files, 1,800 lines |
| Art scripts | 49 files, 6,900 lines |
| Models, sounds, people | 282, 122, 28 |
| Finished game | 1.3 GB, of which 1.0 GB pictures and models |
