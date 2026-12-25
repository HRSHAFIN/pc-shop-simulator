# PC Shop Simulator

Run a computer shop with your own hands: stock the shelves, serve the till, build and repair PCs, pack online orders, hire people and grow from one small room to a large store. First person, alone or with up to three friends.

![The shop in the evening](docs/images/shop-evening.jpg)

## What you can do

- **Sell:** unpack deliveries, fill shelves, set prices, advise customers, scan, count change.
- **Build and repair:** PCs with every screw, cable and drop of paste; 28 faults in PCs and laptops, each with a real cause.
- **Send:** list goods online, pack parcels by hand, meet the courier.
- **Manage:** five suppliers, a market that moves, employees, loans, taxes, advertising, a rival across town.
- **Grow:** two extensions, free placement of furniture, ten levels, company orders, gaming evenings.
- **Together:** up to four players share one shop.

## Play

Open `Build/PC Shop Simulator/` and double-click **PC Shop Simulator.exe**. Nothing has to be installed.

- Windows may warn about an unknown publisher, because the program is not signed. Choose *More info*, then *Run anyway*.
- To play on another PC, copy the whole folder. The program, the `.pck` file and the `data_…` folder in it belong together.
- **Needs:** Windows 10 or 11 (64 bit), a graphics card with Vulkan and at least 2 GB of its own memory, 3 GB of free main memory and 1.3 GB on the disk.
- **Speed:** on the first start the game measures the graphics card and picks a quality level. You can change it in *Settings → Picture*. It has only been tried on one fast card (RTX 5070 Ti).
- **Saved games** are in `%APPDATA%\PC Shop Simulator\saves`. The game saves by itself every morning and when you leave; the pause menu saves at any time. Shops from version 1.0 can still be played; their amounts are changed into Taka.

### Controls

| | Keyboard and mouse | Controller |
|---|---|---|
| Walk, look | W A S D, mouse | Sticks |
| Run, crouch | Shift, Ctrl | RB or left stick, right stick |
| Use, talk | E | A |
| Take, put on a shelf | Left mouse button | RT |
| Put back, take one | Right mouse button | LT |
| Put down | Q | B |
| Look closely, turn | R | X |
| Fold a carton, remove a label | X | Y |
| Show stock levels | F | LB |
| Shop computer | Tab | D-pad up |
| Move furniture | B | D-pad down |
| Next step at the till, bench and packing table | Space | Y |
| Pause | Esc | Start |

All keys can be changed in the settings. In menus the left stick moves a pointer. The first goals on screen teach the game, and the *Handbook* on the shop computer explains everything else.

### Playing together

One player opens a shop: *Play together* in the main menu, or in the pause menu while playing. Others in the same network see it in their list. Over the internet they type the host's address, and the host's router must let port 27350 (UDP) through. Everybody needs the same version of the game.

## Status and known limits

**Version 1.0 is finished. Version 4.0 is being built in twenty steps,** and the game stays playable after each one. Done so far: Bangladeshi Taka, 146 products with condition and warranty, texts that can be translated, saves that survive damage. Next: hands you can see, employees you can assign freely, shortages, live temperatures, liquid damage, data recovery, festivals. The [status page](docs/v4/STATUS.md) shows what is done, open and known to be broken.

- Tried on one computer with one fast graphics card.
- Playing together was tested between two copies on one computer, not over the internet.
- English only. People look dated from very near.
- Brands and products are invented.

## The project

| Folder | What is in it |
|---|---|
| `Build/` | The finished game |
| `Sim/` | The rules of the game in plain C#, without any engine |
| `Game/` | The Godot project: world, people, interface, sound |
| `ArtSource/` | Scripts that make every model, texture, box print, sound and piece of music, and the free sources they use |
| `Tests/` | Automatic tests, and a program that plays shops for weeks to check the balance |
| `Tools/` | Portable tools (engine, Blender, Python) and the scripts in `Tools/dev/` |
| `docs/` | The documents below |

| Task | Command (Git Bash, in this folder) |
|---|---|
| Build the game code | `bash Tools/dev/build.sh` |
| Run all tests | `bash Tools/dev/test.sh` |
| Tests and long play-throughs | `bash Tools/dev/check.sh` |
| Make the finished game | `bash Tools/dev/export.sh` |

## Documents

### Plan for version 4.0

| Document | Content |
|---|---|
| [Status](docs/v4/STATUS.md) | Done, open, bugs, decisions, test results |
| [1 Technical audit](docs/v4/1-Technical-Audit.md) | State of the game, gaps, defects |
| [2 Visual assessment](docs/v4/2-Visual-Assessment.md) | What looks good, what does not, where the shop could be |
| [3 Architecture proposal](docs/v4/3-Architecture-Proposal.md) | The new systems |
| [4 Roadmap](docs/v4/4-Roadmap.md) | Twenty milestones and their order |
| [Brief 4.0](docs/Brief-v4.0.md) | The assignment |

### Version 1.0

| Document | Content |
|---|---|
| [1 Project audit](docs/01-Existing-Project-Audit.md) | What the sample game does well and badly |
| [2 Game design](docs/02-Game-Design-Document.md) | The game as it was built, with its numbers |
| [3 Technical architecture](docs/03-Technical-Architecture.md) | Engine, structure, co-op, saving, speed |
| [4 Visual direction](docs/04-Visual-Direction.md) | Look, light, models, people, interface |
| [5 Features](docs/05-Feature-Breakdown.md) | Every point of the brief: built, changed or left out |
| [6 Roadmap](docs/06-Development-Roadmap.md) | How it was built, and what could come next |
| [7 Risks](docs/07-Risk-Assessment.md) | What has not been tested, and known limits |
| [Developer notes](docs/DEV-NOTES.md) | Read this before changing code or art |
| [Asset licences](docs/ASSET-LICENCES.md) | Where everything free comes from |

| | |
|---|---|
| ![Shop floor](docs/images/shop-inside.jpg) | ![Workbench](docs/images/workbench.jpg) |
| ![Till](docs/images/till.jpg) | ![Shop computer](docs/images/computer.jpg) |
