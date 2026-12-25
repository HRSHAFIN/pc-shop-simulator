# Developer notes

Read this before changing code or art. The larger picture is in [Technical architecture](03-Technical-Architecture.md).

## 1. Rules that keep the game together

1. **One door.** The state changes only through `World.Do(actor, cmd)`. A handler has the form `Msg? Handler(int actor, in Cmd c, bool apply)`: first all reasons to refuse, then `if (!apply) return null;`, then the change. `World.Check` runs the first part only and must not change anything, not even create a missing entry.
2. **Same start + same commands = same shop.** In `Sim/` no clock, no `Random`, no `Math.Pow/Exp/Sin` (use `Det`), no loops over unordered collections. Break this and co-op runs apart.
3. **Seven random streams** (`_rCust _rMarket _rJobs _rStaff _rWeb _rMisc _rLife`). Take the one of your subject, so that other subjects keep their luck.
4. **Money** is the type `Taka`, whole Taka, and moves only through `Book`, `Pay`, `Earn`, `EarnTaxed`. Only `Taka.Write` turns it into text; the view calls it through `Money.Text`. There is no conversion from plain numbers: write `Taka.Of(12)`.
5. **A unit is in one place.** Move it with `Move(unit, place, id)`.
6. **The view decides nothing.** It reads `World`, sends commands and listens to `SimEvent`s.
7. **New things in the saved state** get a default value. What a default cannot repair goes into `World.CatchUp()` (new products, for example). `SaveTests` plays a game from an older version; add a file of today before you change the format. `Net.Version` goes up as soon as two versions of the game exist that must not play together.
8. **No text in the code.** Everything a player reads has an id in `Game/Data/text/en.json`: `T("group.id", args)`. In `Sim/` this makes a `Msg`, which keeps the id and is translated when it is shown, so a saved game follows the language. In `Game/` it makes a string at once. Ids are always written out, never put together, so that a test can check them. Decisions look at codes, never at sentences.
9. **No tuning numbers in the code.** They are in `Game/Data/*.json`: `economy` (rent, wages, fees, difficulty), `suppliers`, `market`, `staff`, `people`, `building`, `furniture`, `products`.
10. Tests must pass and `check.sh` must not report anything before a change is finished.

## 2. Commands

Git Bash, in the project folder. Everything runs off screen and without sound, with standard settings, and keeps its saved games in `user://test`: a player's settings and games are never touched. Pictures go to `%TEMP%/pcshop/shots`.

| Command | What it does | Time |
|---|---|---|
| `Tools/dev/build.sh` | Builds the game code, prints only problems | 5 s |
| `Tools/dev/import.sh` | Imports new or changed assets | 5 s and more |
| `Tools/dev/test.sh [filter]` | Rules and data | 13 s |
| `Tools/dev/words.sh [pilot…]` | Finds texts outside the language table: plays in a made-up language and lists every word that is not from it | 45 s |
| `Tools/dev/fits.sh [pilot…]` | Finds texts that are cut off or stick out, at three window shapes and with the largest letters, in English and in a longer language | 60 s |
| `python Tools/dev/texts.py add FLAT.json [LANG]` | Adds texts, `{"group.id": "text"}`, to a language file and sorts it | 1 s |
| `Tools/dev/check.sh [days] [seeds]` | Tests and automatic play at the same time | 30 s |
| `Tools/dev/soak.sh DAYS SEEDS [flags]` | Automatic play alone | |
| `Tools/dev/play.sh NAME COLS WIDTH pilot…` | Plays pilots side by side and joins their pictures. `NOBUILD=1`, `BLIND=1` without a picture, `IMPORT=1` after new assets, `EXE=1` for the finished game | 20 to 60 s |
| `Tools/dev/speed.sh [size]` | Time per picture in the full shop and the street, against the [budgets](v4/3-Architecture-Proposal.md#12-budgets); run it alone | 25 s |
| `Tools/dev/gpu.sh PILOT [size] [s]` | Time of every render step; run it alone | 50 s |
| `Tools/dev/orphans.sh [pilot…]` | Plays pilots without a picture and lists windows, texts and models that were made and never given back. Every line should say "0 left" | 3 min |
| `Tools/dev/export.sh` | Makes `Build/PC Shop Simulator/`, with the read-me and the licences. Refuses while the game is running | 20 s |
| `Tools/dev/showcase.sh` | Builds the shop behind the main menu from `showcase.txt` | 5 s |
| `Tools/dev/measure.sh [PILOT]` | Loading times, memory and processor load of the finished game; run it alone | 30 s |
| `python Tools/dev/unused.py` | Assets nobody uses | |
| `python Tools/dev/spare.py [cut]` | Texts nobody uses; `cut` takes them out of every language file | 1 s |
| `python Tools/dev/design.py` | Writes the tables of the [design document](02-Game-Design-Document.md) from `Game/Data/`. Run it after changing prices, wages or suppliers | 1 s |
| `python Tools/dev/links.py` | Checks every link, picture and line number in the documents | 1 s |
| `python Tools/dev/pck.py [file] [n]` | What takes up space in the finished game | |
| `python Tools/dev/licences.py` | Writes `docs/Licences.txt` again | |
| `python Tools/dev/spectro.py OUT.jpg COLS FILE…` | Spectrograms of sounds | |
| `python Tools/dev/loudness.py --effects` or `FILE.wav…` | How loud each effect is in the game; what sticks out in a recording | 6 s |

`soak` flags: `nostaff noweb nowork slow sandbox quiet staffed rich idle` change the game; `notes jobs people heavy counters events gaps` print more. `DATA_DIR=folder` plays with other tables. Words to look for in the output: CRASH, BANKRUPT, STUCK, refused, AUDIT.

### Pilots

A pilot is a text file in `Tools/dev/pilots`: one command per line or separated by `;`, `#` starts a comment. All commands are in `Game/Code/Dev/Pilot.cs`; the most useful ones:

| Group | Commands |
|---|---|
| Start | `start seed= days= ticks= mode=`, `load FILE`, `menu`, `preset High`, `uiscale 1.25` |
| Player | `at X Z [YAW PITCH]`, `look X Y Z`, `cam X Y Z TOX TOY TOZ [ANGLE]` for a camera anywhere (`cam off`), `tap/hold/press/release ACTION`, `key K`, `pad`, `stick L\|R x y s` |
| Windows | `page NAME`, `sheet NAME`, `ui BUTTONTEXT` (the last match), `row TEXT`, `close`, `list` |
| Work | `mode till\|bench\|pack\|build\|service\|off`, `until till`, `repair FAULT`, `laptop FAULT MODEL`, `next`, `space N` |
| World | `do OP a= b= c= x= z= s= n=`, `cash`, `level`, `hour`, `weather`, `sky`, `give`, `used\|opened\|refurbished PRODUCT [N]`, `usedall [mixed]`, `bin` for empty hands, `carton PRODUCT X Z ROT [crushed\|short]`, `alone` sends employees home, `tools`, `spoil half\|noise\|empty\|text\|bit` damages the newest test save, `thief`, `strike`, `post LETTER`, `shopper CATEGORY` |
| Sound | `record` … `record NAME` (writes NAME.wav and a `HEARD` line for each effect), `volume music 0`, `music NAME`, `sound NAME` |
| Pictures | `wait S`, `shot NAME`, `hide/show hud\|people\|goods\|lamps…`, `meter`, `census`, `textures`, `memory [orphans]` |

- `do` only works with a bench, counter or customer that already exists on screen. After buying furniture `wait 0.5`.
- `days=` lets the automatic shopkeeper play; it spends money and carries cartons.
- `@packer` stands for the number of the first packer, the same for every job. Do not write numbers of people or furniture into a pilot: they change with every new product.
- Two games at once: one pilot opens its shop with `host`, the other joins through the menu; see the pairs `coop1` and `coop2` to `coop9` and `coop10`. Unattended games only listen on this computer.

## 3. Finding things

| Folder | Content |
|---|---|
| `Sim/Core` | `Det` (same maths everywhere), `SeededRandom`, `Taka` money, `Msg` and `Lang` texts |
| `Game/Data` | All tables; `text/en.json` every text. Another language is another file there or in `%APPDATA%/PC Shop Simulator/languages`; what it lacks appears in English |
| `Sim/Data` | Reads the tables; `Packing` computes how boxes fit into cartons; `SaveFolder` reads, checks and recovers saved games; `Upgrade` converts shops of version 1.0 |
| `Sim/World` | `State.cs` everything that is saved, `World.Core.cs` list of commands and the step, one file per subject, `World.Bot.cs` the automatic shopkeeper |
| `Game/Code/Core` | `Session` (alone or together), `Net`, `Saves`, `Settings` and keys, `Pad` controller, `Sound`, `Ahead` loading in the background, `FirstStart` picking the quality, `Names` |
| `Game/Code/Play` | `Game` ties all together, `Player`, `Interact` and `Aim`, one `Mode` per workplace |
| `Game/Code/UI` | `Ui` builders and theme, `Sheet` windows, `Computer*` shop computer, `Dialogs*`, `Hud`, `Charts`, `Stage` photo studio |
| `Game/Code/View` | Shop, goods, furniture, people, street, light, materials |
| `Game/Code/Dev` | `Pilot`, `Meter`, `Calibration` |

### How to add

- **A product:** a row in `ArtSource/scripts/catalogue.py`, a look in `gear.py`, `desk.py`, `parts.py` or `products.py`, then photo and box (section 6). `Look.Make` picks a model from `desk.py` (speakers, microphones, webcams, docks and more); `Look.Tilt` and `Look.Yaw` turn it for its photo. `ONLY=<product id>,…` builds single models of the groups `gear` and `parts`. Its text comes from the row. Tests tell you if it does not fit a carton or shelf.
- **Furniture:** a row in `furniture_table.py`, a model in `furniture.py` or `fittings.py` of the same size, `Extras()` in `FurnitureView.cs` for screens and lights.
- **A fault:** `Faults`, `Break` and `FaultText` in `World.Jobs.cs`; `Simulate` in `Pc.cs` decides what one notices.
- **A letter or news:** `World.Letters.cs`, `NewsPool` in `World.Market.cs`.
- **Equipment:** `Tools` in `World.Equipment.cs`, a model in `tools.py`, its place in `Devices.cs`, `TillView.cs` or `PackView.cs`.
- **A command:** at the end of `Op`, a line in `Run`, the handler, a test.

## 4. View

- **Layers:** 1 normal, 2 building shell, 3 street, 4 glass.
- **Coordinates:** x east, z towards the street. Furniture turns in quarters: 0 faces the street, 1 east, 2 back, 3 west. Triangles are clockwise seen from outside; `Tube` and all own meshes follow that.
- **Goods** (`Goods.cs`): boxes are instances with an index into one texture array; the last number of an instance says its condition (which sticker) and whether it is worn (scratches). The stickers are drawn by the game (`StickerDrawing` in `Labels.cs`), so their percentages always follow the table. Crushed cartons have their own shader; the board may only bend inwards, or it shines through its own box in the hand.
- **Materials:** models carry names only. `Mats.For(name)` decides the surface; `P_NAME` reads `Textures/Props/NAME.json`. It also gives every material its name, because vans are painted by name. After adding a Poly Haven model run `arm.py write`: some come without shade in their surface map and would be black in the shadow.
- **People** (`Person.cs`): recorded clips are blended, then arms, spine, head, eyes and lids are set on top. `Mood` −1 to 1, `Hold` for hands, `Lean` for chairs. Bend the upper body at `Spine1`; the thighs hang on `Spine`. Rotations are mixed with an own function, because Godot refuses quaternions that are not exactly normalised.
- **Notes and coins:** `Banknote.Of(amount)` makes the notes for hands and the drawer, `Cash.Note` the ones on buttons. Both draw the same design; there are no picture files.
- **Screens:** `LiveScreen.Create(mesh, pixels, energy).Show(control)`. It is drawn again only after `Show` or a change.
- **Building fittings** (`Services.cs`) follow from the floor plan. `World.Layout` keeps furniture away from the fuse box and extinguishers.
- **Power** (`Mains`): `Level` 1 to 0 dims lamps, strips, signs and screens; `Dead` below 0.3. `Party` colours the light on gaming evenings.
- **Street** (`Outside`, `StreetLife`, `Daylight`, `Courier`, `Van`) is only for the eye. The rules send parcels on the minute; the courier picks up those that are still on the table.
- **Looking closely** (`LookSheet`, `Stage`, `ProductModel`): a small world of its own with lights, so nothing in the shop stands in the way.

### Light

- `shell.py STAGE OUT 2048 256` bakes three layers per building stage: sales lamps, back lamps, daylight. `shell.gdshader` mixes them with the global values `lamps_sales`, `lamps_back` (colours) and `skylight`. Lamp types are only other colours, no new baking.
- Lamps are `AreaLight3D`. Their unit is 4π Blender watts (`-- --calib` measures it). Every point asks each lamp in reach: reach is what costs, so quality levels shorten it and give back a little strength (`Settings.Lamps`).
- Shelf strips are computed in `shelf_light.gdshaderinc`, not real lights.
- Two reflection probes per room: one for the building without its own light, or it would replace the baked light; one for everything else. They are taken again when lamps, hour or furniture change.
- White parts that look down (`CeilingWhite`, `CeilingGrey`, `Soffit`, `Cove`, lamp frames) carry most of their light themselves. With light from the probe alone they take the full colour of a wooden floor and look brown beside the baked ceiling. Check with the pilots `ceiling` and `edges`.
- Fading by distance does not work for area lights.
- **Sun:** keep `LightAngularDistance` at 0. With a value above that the engine works out the width of a shadow's edge from the distance to the start of the shadow map. Houses beyond that start are flattened onto it and get an endless edge, so a low sun shines through them, onto the evening street and onto faces inside the shop. `ShadowBlur` in `Daylight.Tune` makes the edges soft instead.
- `ShopShell.Surround` puts blocks around the shop that only throw shadows. Without them a thin line of sun creeps in where walls meet the ceiling. Check both with the pilots `sunrooms` and `sunmore`; `gpu5` measures the cost.

### Sound

- Volumes are the `Db` in `audio.py`, which writes `sounds.json`. Order of loudness with standard settings, loudest tenth of a second: rare events (alarm, delivery, level) −10 to −14 LUFS, work by hand −15 to −17, clicks and windows −19 to −21, steps −25, background −30 and less; music about −25 on average. `loudness.py --effects` lists all.
- An effect needs a place as soon as anybody but the player can cause it: employees and friends do the same work. Without a place it is heard in the whole building.
- `Hush` lets the shop step back behind the music in the main menu. The same sound twice within 40 ms at the same place is played once.

### Interface

- Colours, sizes and builders are in `Ui`. Windows inherit from `Sheet`; big ones shrink through `Ui.FitScale` when the screen has no room.
- `Sheet.Happened(event)` always works. `Applied` and `Live` only matter when playing together: a guest sees the result of an action a moment later.
- Make a control only when it is shown. `var x = Ui.Label(…)` and later `locked ? null : x` leaves `x` in memory for ever; `orphans.sh` finds such places.
- Escape is read in `_Input`, because tooltips swallow it. `SetAnchorsPreset` keeps the old position when called in `_Ready`; set anchors directly.
- Charts: thin marks, one axis, exact values under the pointer; teal up, orange down.

### Controller (`Pad.cs`)

Walking maps buttons to the same actions as keys. In windows the left stick moves a pointer that jumps from button to button (`Pad.Virtual`), so every window works without extra code. A mode names its own points with `Spots()`. Lists that fold out get Enter and Escape from A and B. `Turns` gives the right stick to the 3D view instead of scrolling.

### Speed

- Never pass a new string as an engine name in every frame: `Names.Of("…")`. Thousands of small objects made the clean-up stop the picture for 5 to 14 ms.
- First use costs time (models, sounds, shaders). `Ahead` loads people in the background, `Loading` the rest.
- The engine keeps every shader it ever used in `%APPDATA%\PC Shop Simulator\vulkan`. A player ends up with 50 to 90 MB. After hundreds of test runs with changing shaders it was 534 MB, and the game took 1 GB more memory. Delete that folder before measuring memory; the next start makes it again.
- `Meter.Begin/End` around a suspicious part, then `meter 10` in a pilot, shows where slow frames come from. It is left out of the finished game.

### Traps

- `GD.Load<TextureLayered>` for texture arrays; the exact type fails.
- In `PCShop.View` the word `World` means Godot's; write `Sim.World`.
- A method called `Money` hides the class `Money`. `field` is a keyword inside properties.
- Program arguments must not contain spaces.
- `SetProcess(false)` before quitting. Messages about leaked objects at the end are harmless.
- The volume of a sound bus comes after its effects; loudness is set in the limiter (`PreGainDb`).

## 5. Playing together

- The host stamps commands with the step; guests carry out the same steps a moment later. They run a little faster or slower to keep about two steps in reserve. A checksum is compared every 50 steps. If it differs, the guest gets the whole shop again: look for the cause, it is a broken rule 2.
- Body positions are sent apart, twenty times a second, and never enter the rules.
- Test with two pilots: `coop1`/`coop2` and so on.

## 6. Art

Blender (x, y, z) becomes Godot (x, z, −y). Fronts face −Y in Blender. Origin: middle of the footprint on the floor.

| Task | Command |
|---|---|
| Models | `ArtSource/build.sh furniture\|trim\|parts\|gear\|packaging\|street\|…`; `ONLY=function PARTS=1` builds single ones |
| Product photos | `ArtSource/photos.sh OUT 1100 96 ID…\|all` |
| Boxes | `box_art.py PHOTODIR Game/Assets/Textures/Boxes`; the shop computer uses the photos as 256 × 256 WebP in `Textures/Photos` |
| Surfaces | `synth_textures.py`, `synth_tech.py` into `Textures/Pbr` |
| Street signs, posters, stickers, receipts | `street_art.py`, `service_signs.py`, `service_art.py`, `posters.py`, `notepad.py`, `livery.py` |
| Shop windows | `shopwindows.py`, then `shopwindows_sheet.py`: three pictures per shop at different depths |
| Free models | `props.py`, then `arm.py write` |
| People | `fetch.mjs chars`, `people.py`, `clips.py`, `outfits.py`, `people_gloss.py` |
| Sounds, music | `audio.py [name…]`, `music.py`, `party.py`; the list is `Game/Data/sounds.json` |
| Import settings | `Tools/dev/imports.py`, then `import.sh` |

Python for pictures and sound: `Tools/pyenv/Scripts/python`. Blender: `Tools/blender-dl/…`; another copy with `BLENDER=path`.

- `props.py` and `build.sh street` rebuild the whole group; use `ONLY=`.
- Stickers need a round mask in the shader. Without it, small texture levels smear them across the box.
- `shopwindows.py` can render single rows; `shopwindows_sheet.py` keeps the rows that were not rendered.
- A typeface behind another one (`Fallbacks`) must have the same line height: the engine makes every line as tall as the tallest of them.
- Laptop models, `LaptopLayout.cs` and `laptops.py` share their numbers. The same is true for `PcLayout.cs` and `parts.py`.

## 7. Before a release

1. `check.sh 24 1,2,3,4,11,12`
2. `orphans.sh`; `licences.py` if a source was added; `unused.py`.
3. `export.sh`, then `EXE=1 play.sh` with `play1`, `menus`, `oldsave`, `firststart` and a pair of `coop` pilots.
4. Play it.
