# Architecture proposal for version 4.0

26 December 2026, approved on the same day. What is already built is on the [status page](STATUS.md). How the present game works is described in the [technical architecture](../03-Technical-Architecture.md).

## 1. Engine

**Stay with Godot 4.8 and C#.**

| | Stay with Godot | Move to Unity 6 | Move to Unreal 5 |
|---|---|---|---|
| Gain | – | Larger choice of ready-made assets | Bounce light in real time, very good people |
| Rules (7,700 lines of C#) | Stay | Stay | Rewrite in C++ or bridge |
| World and interface (14,650 lines) | Stay | Rewrite | Rewrite |
| Light, materials, shaders | Stay | Redo | Redo |
| Installation, account, licence terms | None | Yes | Yes, very large |
| Risk | Low | High: everything visible has to be built again before the game is back where it is now | Very high |

What Godot lacks can be solved here: bounce light is baked and mixed live, and better people need better models, not another engine.

## 2. What stays

1. **The shop does not know that a screen exists.** Rules live in `Sim/`, pictures and interface in `Game/`.
2. **One command path.** You, friends and employees use the same commands; the rules accept or refuse them.
3. **Every item is in exactly one place,** and a self-audit checks it.
4. **Same start and same commands give the same shop** on every computer. Co-op, saving and automatic long runs depend on this.

## 3. New systems as own modules

Today all rules share one large class, spread over 25 files. That works, but every part can reach every other part. New systems get their own class with their own part of the state and a narrow entrance; old parts move out when a milestone touches them anyway. There is no big rewrite.

```text
 Player   Friends   Employees                          tables in Game/Data
    \        |        /                       (economy, staff, market, suppliers,
     \       |       /                         calendar, jobs, hardware, texts)
      one command path                                        |
             |                                                |
   +---------v------------------------------------------------v---------+
   |  World: order of a step, stock, money                              |
   |                                                                    |
   |  TaskBoard    Market       Fit + Quote    Hardware     Repairs     |
   |  who does     stock,       what fits,     heat, tests, steps,      |
   |  what next    shortages    offers         system       chances     |
   |                                                                    |
   |  Calendar     PowerGrid    Cleanliness    Customers    Orders      |
   +---------+----------------------------------------------------------+
             |  events with names and values, never sentences
             v
   World view, people, interface, sound: show it in the player's language
```

### Every module the brief names

| Module | Today | In 4.0 |
|---|---|---|
| Player controller, interaction | `Play/Player`, `Interact`, `Aim` | Extended: hands, free display, taking over from employees |
| NPC movement | `Nav`, `World.Move` | Stays; path search spread over several steps |
| Customer AI | `World.Customers`, `World.Regulars` | Own module; consultation |
| Employee AI, **task scheduler** | `World.Staff`, one routine per job | **New: `TaskBoard`** (section 5) |
| Product database | `products.json` | More fields and products |
| Inventory | `World.Stock` | Stays; condition and warranty per item |
| Economy | `World.Money` | Stays; type `Taka`, table `economy.json` |
| Market simulation | `World.Market`, `World.Launches` | Own module; supplier stock, shortages |
| Suppliers, purchasing | `World.Market`, `World.Claims` | Own module |
| Cashier | `World.Till` | Stays; Taka cash |
| Orders, delivery | `World.Web`, `World.Delivery` | Stays; payment status, returns |
| PC assembly | `Pc`, `BenchMode` | Stays; cable order |
| **Compatibility** | Inside `Pc` | **New: `Fit`**, one check for everybody |
| **Benchmarks, heat** | One function | **New: `Hardware`** |
| Repairs | `World.Jobs`, `World.Laptops` | **New: `Procedure`** for repairs in steps |
| **System installation** | One command | **New: `Setup`** |
| **Surroundings** | Parts of `World.Money`, `World.Security` | **New: `Calendar`, `PowerGrid`, `Cleanliness`** |
| Interface | `UI/` | Stays; language tables |
| Save and load | `Saves` | Format 2 with backups |
| Co-op | `Net` | Stays; version 2 |

## 4. Foundations

### Taka

One type for money, one place that writes it.

```csharp
public readonly record struct Taka(long N);   // whole Taka, no poisha
Show.Money(new Taka(100000))                  // ৳১,০০,০০০
```

- The compiler then points at every place that still uses plain numbers, so none can be forgotten.
- Rules pass amounts; only the interface writes them. A setting switches between ৳১,০০,০০০ and ৳1,00,000.
- The five examples of the brief (৳৫০০ to ৳১০,০০,০০০) become tests.

**Price levels.** 1 dollar becomes about 120 Taka for goods. A mid-range gaming PC then costs about ৳১,০০,০০০, as in your example and in real shops in Bangladesh, where such PCs are offered for about ৳87,000 to ৳1,19,000. Wages follow the brief. Because wages are far lower than today, profit per item has to shrink from today's 24 % and more to a realistic 6–20 %, or money would lose its meaning. The long runs decide the final numbers.

### Texts and languages

- Rules send a name and values: `staff.hired {name, wage}`. The interface turns them into a sentence.
- Texts are in `Game/Data/text/en.json`. A Bangla file can be added without touching code.
- In co-op everybody sees their own language.
- Tests: every text exists, every language has the same names and values, no sentence is left in the rules.

### Tables instead of numbers in the code

Wages, departments, rent, fees, loans, taxes, suppliers, shortages, festivals, repairs and hardware data move into files. A new game can change the important ones: starting money, customers, wages, shortages, load-shedding, thieves.

### Saves, format 2

| Problem | Solution |
|---|---|
| Damage is noticed too late | Checksum; every save is read back after writing |
| The only copy is damaged | The last three copies stay, plus one from the start of each of the last three days |
| The player is left alone | "This save is damaged. The copy from day 12, 19:40 is fine. Open it?" |
| Damaged saves disappear from the list | They are shown as damaged |
| Older versions | Numbered steps from version to version, each tested with a real save |

**Your present shops stay playable:** amounts are converted, jobs become departments.

## 5. Employees

![Design draft of the employee page](images/draft-employees.png)

*Design draft, not a picture from the game. The names are examples.*

### Hiring

- **No levels, no tiers, no limit by shop size.** Whoever can pay the daily wage can hire. A technical limit of 24 people protects speed.
- Applicants are always there, from day one. Wages from the table: assistant ৳৫০০, cashier ৳৭০০, technician ৳১,০০০, specialist ৳১,৫০০.
- **Anybody may be sent to any department.** Skill changes speed and mistakes, never permission. An assistant at the workbench is slow and slips now and then; a specialist hardly ever.
- Days off, training, mood and promotion remain as extras. None of them is needed to hire or assign.

### Departments

The twelve of the brief (customer assistance, sales, cashier, inventory, shelf restocking, packaging, dispatch, delivery, PC assembly, diagnostics, repair, warehouse), plus cleaning and shop management. Each has several kinds of task; every person gets a department, a first and a second task, and the choice whether to help elsewhere when idle.

### The task board

```text
 once a second   the board looks at the shop:  what is open?
                 parcel 512 · shelf 4 · customer 77 · dirt at the door ...
 every task has  kind, place, urgency 0-100, who has it
 a free person   first task > second task > department > help elsewhere
                 then urgency, then the shorter way
 then            claim it > walk > work with the same commands as you > report > next
```

- **Nobody does the same thing twice,** because a task belongs to one person at a time.
- **Urgent things rise by themselves:** the courier comes in an hour, four people wait, a carton stands in the rain.
- **You decide what comes first** by an order for the whole shop and by first and second tasks for each person.
- **Interruptions:** if the way is blocked, goods are gone or the power fails, the task goes back to the board. After three failures the page says why.
- **No standing about:** who has nothing to do restocks, tidies or cleans, unless you forbid it.

### You always have precedence

- What you begin is yours at once: a counter, a workbench, a carton, a parcel. Whoever was on it steps back within a second and takes another task; finished work remains.
- Any person can be paused, and so can everybody together.
- You can point at a thing and give it to somebody.

### Work that can be seen

Technicians put in one part after the other, packers fold and tape, stock clerks carry what is really in the carton. No more finished PC out of nowhere.

### In co-op

Human players, friends and employees claim tasks on the same board. The host's order decides, as it does today with goods, so nobody does another's work.

## 6. Market and shortages

- **Suppliers have stock.** It is filled up every night, and an order takes from it. What is missing comes later or not at all.
- **A shortage has four phases:** rumour, scarce, peak, recovery. It lowers supplies, raises prices, lengthens deliveries and brings more buyers. The rival can sell out too.
- **Customers react by character:** pay more, leave a phone number and wait, haggle, take another model, go to the rival.
- **Adjustable:** how often, how hard, how fast it recovers, or off.
- **Fair:** not in the first days, only one large shortage at a time, with a rest in between, and never the whole group sold out everywhere.

## 7. Fit, offers, consultation

**One check for everybody.** `Fit` looks at a list of parts and returns findings: socket, chipset, memory type, form, lengths, heights, radiator, plugs, watts, power limit of the board, drive connections. The workbench, offers, employees and product pages all use it, so they can never disagree.

**Consultation:** a customer names purpose and budget ("a gaming PC within ৳১,০০,০০০"). You put together an offer on a tablet or let the game suggest a start. It shows price, fit, delivery day and expected frames per second. The customer weighs performance, price, fit and availability by character and says yes, asks for cheaper or faster, thinks about it, or leaves. A yes becomes a workshop order with exactly these parts.

## 8. Heat, tests, games

- **Heat over time:** processor, graphics card and board warm up and cool down every second, depending on load, cooler, paste, fans, dust, cables and the open or closed case. Too hot means a lower clock, and you see it in the curve.
- **Tests:** processor with one and all cores, graphics, memory, storage, stress, stability. Errors appear where the fault is.
- **Games:** six invented ones with different demands. Each frame takes as long as the slower of processor and graphics card; too little memory makes it stutter. Shown are frames per second, frame time, usage and temperatures.
- **Every fact on a box gets an effect.** Memory speed, video memory, cores and efficiency have none today.

## 9. System installation

Boot stick, boot order, partitions, format, copying, drivers, updates, programs, settings. Two systems with own names, one like Windows and one like Linux. Mistakes have consequences: formatting the wrong drive deletes the customer's data. After some installations by hand, a prepared stick does several steps at once, so that the hundredth is not tedious.

## 10. Repairs in steps

A repair is a list of steps with tool, place, duration and risk. Before you accept, you see difficulty, chance and price.

- **Liquid damage:** inspect, disconnect the battery, take apart, find the wet zones, clean, dry, replace, test. The sooner, the better the chance; corrosion grows by the hour.
- **Data recovery:** damaged disk, failing SSD, corrupted files, lost partitions. First make a copy, then rescue from the copy. Some data cannot be saved, and saying so honestly is good for your reputation.

## 11. Surroundings

- **Calendar:** Eid, New Year, back to school, Black Friday, Christmas, gaming events. Each with decoration, demand, visitors and offers.
- **Power:** bill by consumption, load-shedding with announced and unannounced cuts, UPS for till and workbench, generator with fuel, noise and cost.
- **Cleanliness:** dirt from shoes and rain, dust on displays, waste from unpacking. It affects how the shop is liked, and it is work for the board.

## 12. Budgets

| | Limit | Today |
|---|---|---|
| Rules, average step | 0.3 ms | 0.09–0.18 ms |
| Rules, longest step | 8 ms | 24 ms |
| Picture on *High*, full shop | 9 ms | 6.5 ms |
| Main memory | 2.5 GB | 1.8 GB |
| Saving | 100 ms, 1 MB | about 0.1 MB |
| People | 40 visitors, 24 employees | not yet tested with that many |

## 13. What needs what

```text
 Taka, texts, tables, saves ──┬─> employees ──> cleanliness, visible work
                              ├─> suppliers ──> shortages ──> waiting customers
                              ├─> fit check ──> offers ──> consultation
                              └─> hardware model ──> system, repairs, liquid, data
 claims by the player ────────> employees
 all of it ───────────────────> single player ──> co-op ──> polish ──> release
```

This is why the [roadmap](4-Roadmap.md) does not follow the numbers of the brief one by one.

## Sources for price levels

- [PC House, budget builds](https://www.pchouse.com.bd/budget-build-offer)
- [Tech Land, gaming PC with Ryzen 5 and RTX 5060](https://www.techlandbd.com/amd-ryzen-5-8400f-6-cores-gaming-pc)
