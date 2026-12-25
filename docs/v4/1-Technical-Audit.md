# Technical audit for version 4.0

26 December 2026. State of the project before the work on [brief 4.0](../Brief-v4.0.md) begins, tagged `v1.0` in Git.

## 1. Summary

**The base is sound. Keep the engine and the structure, and extend them.** The game runs, has 84 passing tests and covers most of the subjects in the brief. What it lacks is depth in some places and freedom in others.

The largest gaps:

1. **Employees** are locked behind levels, have one fixed job each, cannot be paused or given priorities, and do not step aside for you. The brief gives this the highest priority.
2. **Taka** is missing. All amounts are US dollars, and the present typeface contains neither ৳ nor Bengali digits.
3. **Hardware simulation is flat after the assembly:** one total score, one end temperature, a one-button system installation. Several facts on the boxes have no effect.
4. **Repairs** lack liquid damage, data recovery, charging faults and motherboard faults.
5. **Surroundings** lack festivals, load-shedding, UPS, generator and everything about cleanliness.
6. **The first hours look empty,** and people look dated from near. See the [visual assessment](2-Visual-Assessment.md).

Inspecting the finished build also turned up [12 defects](#6-defects), three of them serious.

## 2. What was inspected

**"The existing project" is the game in this folder.** The sample game you named first is another studio's finished product. It is a reference for the genre and nothing in it can be extended; see [its study](../01-Existing-Project-Audit.md).

| Method | Extent |
|---|---|
| Reading | All rules in `Sim/`, the interface and the work places in `Game/` |
| Tests | 84 of 84 passed |
| Long runs | Six shops of 24 days each, played by the automatic shopkeeper: no crash, no bankruptcy, no wrong books |
| Pictures | About 165 from 25 scripted sessions, most of them in the finished build: shop at all hours, street, weather, till, packing, workbench, laptops, every computer page, menus |
| Window shapes | 16:9, 21:9, 4:3 and 4K, small and very large text |
| Co-op | Two copies of the finished build on one computer |
| Damaged saves | One cut off in the middle, one filled with noise |
| Speed | Graphics time per picture at four quality levels, loading time, memory, processor load |

**Not tested:** other graphics cards, two real computers, the internet, a real controller, sound by ear, and whether the game is fun over many hours.

## 3. Technical profile

| Item | State |
|---|---|
| Engine | Godot 4.8 stable with .NET, portable, in `Tools/godot` |
| Language | C# 14 on .NET 10; art scripts in Python for Blender |
| Renderer | Forward+ on Vulkan, AgX tone mapping, 24 own shaders |
| Structure | `Sim/`: rules without any engine code, 7,700 lines. `Game/`: world, people, interface, sound, 14,650 lines |
| Way of changing anything | One command path, `World.Do(actor, command)`, for players, friends and employees; 84 commands |
| Goods | Every item is one object in exactly one place, checked by a self-audit |
| Physics | No physics engine. Own collision for walking; goods lie in fixed places. Stable and cheap, but nothing can fall or be thrown |
| Walking | Own path search on a 25 cm grid that follows the furniture |
| People | 28 characters, 55 recorded movements each for women and men, gaze, mood, hands guided to their target |
| Interface | Built in code from one kit (`Ui.cs`); 12 computer pages, 4 text sizes, full controller support |
| Light | Reflected light baked in three layers and mixed live; area lights, contact shadows, screen-space reflections |
| Materials | About 100 physically based surfaces from one list |
| Products | 123 in 29 categories from 14 invented brands, in one data file |
| Saves | Compressed JSON of the whole state; older versions are caught up |
| Co-op | Lockstep: all computers run the same rules, only commands travel; up to four players |
| Dependencies | Engine, .NET, xUnit for tests. No plugins, no online services |
| Size | Finished game 1.3 GB; repository 973 MB in 3,700 files |

## 4. Reuse, improve, rebuild, replace, remove

| Decision | What | Why |
|---|---|---|
| **Reuse** | Command path, tracking of single items, self-audit, path search, seeded chance, lockstep co-op, 84 tests and test tools | Proven; everything new can be built on them |
| **Reuse** | Workbench with screws, paste and every plug; 282 product and furniture models; box prints; light baking; sounds; interface kit | The strongest parts of the game |
| **Improve** | Market, suppliers, customers, till, packing, online store, part checks, faults, computer pages, day and night | They work and need more depth |
| **Rebuild** | Employee control, temperatures and benchmarks, system installation, saving with backups, first shop, street in front of it | The present form cannot carry what the brief asks for |
| **Replace** | Dollars by Taka; texts in the code by language tables; decisions made by reading English sentences; people, step by step, if a test convinces | Needed for Bangladesh and further languages |
| **Remove** | Level locks for employees; the limit of the team by shop size | The brief forbids them |

No file is to be deleted. Whatever is replaced stays in the Git history.

### Is another engine needed?

**No.** Everything in the brief can be done here. A change would cost a rewrite of 14,650 lines and all light work, and Unity or Unreal would have to be installed with an account, which you ruled out. The comparison is in the [architecture proposal](3-Architecture-Proposal.md#1-engine).

## 5. Brief 4.0 compared with the game

"M" numbers are the milestones in the [roadmap](4-Roadmap.md).

| § | The game has | Missing for 4.0 | M |
|---|---|---|---|
| 3 Shop | All areas except the last two; everything can be carried, turned, inspected, placed and moved | Staff room, real office, section signs, unpacked display pieces, livelier first shop | 3 |
| 4 Products | All listed kinds, stock, minimum stock, demand, suppliers | Condition beyond new and used; warranty that counts; more choice where only one or two products exist (speakers, microphones, webcams, UPS, hard disks) | 4 |
| 5 Market | Supply, demand, ageing, launches, news, a rival | Supplier stock that runs out, longer deliveries, a rival that sells out, waiting customers, settings for shortages | 13 |
| 6 Customers | Eight kinds of shoppers plus repairs, returns, orders; compare, ask, haggle, complain, review, return as regulars | Consultation: you propose a configuration, the customer weighs performance, price, fit and availability | 5 |
| 7 Building | Every step by hand; socket, memory, size, length, height, radiator, plugs | Chipset, power limit of the board, cable management, monitor, keyboard and mouse as own steps | 9 |
| 8.1–8.3 Tests | One score, end temperatures, stable or not | Separate tests, live temperatures, fan speed, throttling, games with frames per second | 10 |
| 8.4 Faults | 15 PC faults | Motherboard faults, memory errors under test, more random switch-offs | 11 |
| 8.5 System | One button | Boot stick, BIOS, partitions, format, drivers, updates, programs, two systems | 10 |
| 9 Repairs | 13 laptop faults, upgrades, invoice | Charging, liquid damage, data recovery, chances of success, prices by difficulty | 11 |
| 10 Till | Scan, tax, cash with change, card, phone, receipt; discounts by label, haggling and loyalty | Discount at the counter, Taka notes and coins | 6 |
| 10 Online | Listings, orders, packing by hand, courier, tracking, refunds, shared stock | Payment status, returns by buyers, a dispatch place | 8 |
| 11 Suppliers | Five with price, time, reliability, minimum; crushed and short cartons, complaints | Supplier stock, wrong goods, checking a delivery, marked places in the store | 7 |
| 12 Employees | Seven jobs with real work, days off, training, mood, results | Free hiring, 12 departments, primary and secondary task, pause, priorities, task list, giving way to the player | 12 |
| 13 Taka | Nothing | Currency, digits, grouping, one formatter, languages | 4 |
| 14 Surroundings | Day, night, seasons, weather, power bill, power cuts at the fuse box | Festivals, load-shedding, UPS, generator, cleanliness, waste, more background life | 14 |
| 15 Growth | Two extensions, 28 kinds of furniture, contracts, used parts, advertising, loyalty cards | Refurbishing, premium showroom, gaming café, warranty business | 15 |
| 16 Graphics | Most of the list | Visible hands, running people, work that can be seen, better people | 3, 18 |
| 17 Interface | All pages except three | Task board for employees, benchmark page, customer list | 12, 10, 5 |
| 18 Architecture | Rules and picture separated; tables for products and furniture | Tables for wages, market, suppliers, festivals; new systems as own modules | 4 |
| 19 Co-op | Complete, tested on one computer | Test between real computers | 17 |
| 20 Saves | Several saves, autosave, older versions | Checksum, backups, recovery | 4 |

## 6. Defects

Severity: **high** hurts play or data; **medium** is noticeable; **low** is cosmetic. No critical defect was found. **Test status: all twelve are open.** Whether a fix works is recorded in the [status document](STATUS.md).

### Verified in the finished build

| No. | Severity | System | Defect | Cause | Fix |
|---|---|---|---|---|---|
| D1 | **High** | Workbench, employees | You and a technician can work on the same PC at once. The technician fills your view ([picture](images/bench-conflict.jpg)) | [Interact.cs](../../Game/Code/Play/Interact.cs#L276) offers a bench without asking who uses it; [World.Staff.cs](../../Sim/World/World.Staff.cs#L494) knows nothing of players at benches | Work is claimed by one person; the technician steps back and takes another task |
| D2 | **High** | Till, employees | You cannot take the counter from a cashier, and you are sent away when one arrives | [TillMode.cs](../../Game/Code/Play/TillMode.cs#L165) and [Interact.cs](../../Game/Code/Play/Interact.cs#L273) give the employee precedence | You always have precedence |
| D3 | **High** | Saves | A damaged save is lost. A cut-off one is listed as good and fails with a programmer's message ([picture](images/save-error.jpg)); a badly damaged one disappears without a word | [Saves.cs](../../Game/Code/Core/Saves.cs#L29) checks only the first line and keeps no older copy | Checksum, rolling backups, offer to open the last good copy |
| D4 | Medium | Employees | Technicians mime. The bench stays empty while they build, and the finished PC appears at the end | [World.Staff.cs](../../Sim/World/World.Staff.cs#L536) puts in all parts when the time is up | One part after the other, with the same commands you use |
| D5 | Medium | Shop | The first shop looks empty: bare walls, one shelf | Few objects before you buy some | [Visual assessment](2-Visual-Assessment.md), M3 |
| D6 | Medium | Light | The gaming evening bathes room and faces in flat purple | Coloured lamps replace too much of the white light | White base light, colour only as accents |
| D7 | Low | Interface | Charts cut amounts from $20,000 on: "$20,00" ([picture](images/chart-cut.jpg)). Longer Taka amounts would suffer more | Fixed margin in [Charts.cs](../../Game/Code/UI/Charts.cs#L11) | Margin by the longest label |

### Verified in the code

| No. | Severity | System | Defect | Cause | Fix |
|---|---|---|---|---|---|
| D8 | Medium | Hardware | Memory speed, video memory, number of cores, power supply efficiency, modular cables, monitor size and picture rate, and the warranty period have no effect | [Pc.cs](../../Sim/World/Pc.cs#L209) uses one performance number per part; no rule reads the others | New hardware model, M10; warranty rules, M4 |
| D9 | Medium | Compatibility | The power limit of a board is ignored when you build | Only the generator of customers' PCs reads it ([World.Jobs.cs](../../Sim/World/World.Jobs.cs#L127)) | Part of the new fit check, M9 |
| D10 | Medium | Rules | 23 places decide by reading English sentences, for example whether a text starts with "Installing". Any translation would break them | Grown that way | Named states, M4 |
| D11 | Medium | Texts | About 3,700 pieces of text are inside the code | Only English was planned | Language tables, M4 |
| D12 | Low | Employees, saves | In a shop from an older version, the staff page shows wages of 0 until the next morning | The counter of days worked is not filled when catching up | One line in the catch-up |

### Suspected, not reproduced

- **D1 may have a second effect:** the technician's countdown and your running installation use the same counter. Starting an installation on a technician's PC may finish the technician's work too early.
- **Weaker computers** may need lower settings than the first start picks. Only one graphics card was available.
- **Co-op over the internet** may show delays that two copies on one computer cannot.
- **Names** of the game and brands have not been checked for trademarks.

## 7. Speed

Time of the graphics card for one picture. RTX 5070 Ti, Ryzen 9 9900X, 1920 × 1080. 60 pictures a second allow 16.7 ms.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Full shop | 1.7 ms | 3.6 ms | 6.5 ms | 9.6 ms |
| Street | 1.1 ms | 3.0 ms | 4.4 ms | 7.5 ms |

Measured on 26 December, except *Low* in the full shop and both *Ultra* values, which come from the longer measurement of 25 December. A short run on the 26th gave lower values for *Ultra* (7.1 and 6.6 ms); the table shows the cautious ones.

| Measured in the finished build | |
|---|---|
| From start to menu | 1.4 s |
| New shop, full shop | 0.8 s, 0.5 s |
| Main memory: menu, new shop, busy shop | 1.3, 1.6, up to 1.8 GB |
| Processor in the busy shop | 0.8 to 1.7 cores in four runs, mostly about 1.5 |
| One step of the rules | 0.09 to 0.18 ms on average; ten steps a second |
| Longest step | 24 ms. 96 of a million steps took more than 8 ms |

The start times are those of a warm computer; the very first start prepares shaders and takes longer. There is ample room for the new systems. The rare long steps should be spread out in M19.

## 8. Rating before the work

Measured against the demands of brief 4.0, not against version 1.0. 10 would be a polished commercial game with everything the brief asks for.

| Category | Rating | Reason |
|---|---|---|
| Graphics | 6 | Light and materials are good; the gaming evening and close-ups of people are not |
| Environment | 6 | Rich street, but the first shop and back rooms are bare; no festivals, no cleanliness |
| 3D modelling | 7 | Products are detailed; people are not |
| Gameplay | 6 | Complete loop; nobody but you has played it yet, and you only briefly |
| Hardware simulation | 5 | Assembly is good; tests, heat and system are thin |
| Customer AI | 6 | Believable shoppers; no consultation |
| Employee AI | 4 | Real work, but locks, no priorities, no giving way |
| Repair mechanics | 6 | 28 faults with honest causes; two whole subjects missing |
| Business simulation | 6 | Broad; suppliers never run out |
| UI/UX | 7 | Consistent and scalable; English and dollars only |
| Performance | 8 | Very fast, on one strong computer |
| Stability | 7 | No fault in 144 shop days; damaged saves are lost |
| **Overall** | **6** | A complete game that needs depth |

## 9. Repository

The first commit was made after the checks the brief asks for: tests passed, no credentials, sources and licences listed, no build output, large files through Git LFS. The author address is GitHub's anonymous one.

**Before this project is ever made public:** check the names of game and brands, and decide whether the brief itself should be public. A private repository avoids both questions for now.
