# Roadmap for version 4.0

26 December 2026. A proposal, waiting for approval. The [technical audit](1-Technical-Audit.md) explains the gaps and defects (D1 to D12), the [architecture proposal](3-Architecture-Proposal.md) the systems.

## 1. Order

All twenty milestones of the brief are here with their numbers. The **order** follows what needs what, as the brief suggests: money and texts first, because everything prints them; employees early, because they have the highest priority; co-op is kept working all the time and tested in depth near the end.

| Step | Milestone | Main result | My time |
|---|---|---|---|
| 1 | **M1** Audit and architecture | These documents | done |
| 2 | **M4** Products and inventory, with the foundations | Taka everywhere, texts in tables, safe saves | 2.5 h |
| 3 | **M2** Movement and interactions | Visible hands; you have precedence over employees | 1 h |
| 4 | **M12** AI employees | Free hiring, departments, task board | 2 h |
| 5 | **M3** Shop and graphics foundation | Living first shop, new street, better gaming evening | 3 h |
| 6 | **M6** Till and retail | Taka cash, discounts, digital payment | 0.5 h |
| 7 | **M7** Suppliers and logistics | Supplier stock, wrong goods, checking deliveries | 1 h |
| 8 | **M13** Market and shortages | Shortages one can see coming and profit from | 1 h |
| 9 | **M8** Packing and online store | Payment status, cash on delivery, returns | 1 h |
| 10 | **M9** PC building and compatibility | Chipsets, one fit check, cable order | 1.5 h |
| 11 | **M5** Customers | Consultation within a budget | 1.5 h |
| 12 | **M10** Benchmarks, heat, systems | Tests, games, live temperatures, installation | 2 h |
| 13 | **M11** Repairs | Liquid damage, data recovery, charging | 2 h |
| 14 | **M14** Surroundings | Festivals, load-shedding, cleanliness | 2 h |
| 15 | **M15** Growth | Refurbishing, showroom, gaming café | 1.5 h |
| 16 | **M16** Single player | A balanced career from day 1 to day 60 | 1 h |
| 17 | **M17** Co-op | Tested between real computers | 1 h |
| 18 | **M18** Polish | People, movements, close-ups, sound | 2 h |
| 19 | **M19** Speed | No long steps, stable memory | 1 h |
| 20 | **M20** Complete test and release | Ratings, defect report, release | 1 h |

**About 28 hours of my working time in all.** This is a rough estimate. For comparison: version 1.0 took 11.5 hours of work, spread over 27 hours. Your play tests and answers come on top.

After every step there is a playable build. You can stop, play and change direction at any point.

## 2. What counts as done, for every step

1. All tests and six shops of 24 days run without a fault.
2. Two shops with the same commands stay equal, so co-op keeps working.
3. Shops saved before the step can still be played.
4. The new things were played in the finished build and looked at in pictures, at three window shapes.
5. Speed stays within the [budgets](3-Architecture-Proposal.md#12-budgets).
6. Documents, [status](STATUS.md) and ratings are up to date.
7. The work is on its own branch, then in `main`, with a tag. It is uploaded if you have approved GitHub.
8. You get a short report: built, tested, open, ratings, commit.

The tables below name only what comes on top of this.

## 3. The steps

### Step 1: M1 Audit and architecture

| | |
|---|---|
| Objectives | Know the state, agree on direction and order |
| Systems | None |
| Assets | None |
| Dependencies | None |
| Risks | A wrong idea of what you want. Hence your approval |
| Tests | 84 tests, long runs, about 165 pictures, co-op, damaged saves, speed |
| Done when | You approve |

### Step 2: M4 Products and inventory, with the foundations

| | |
|---|---|
| Objectives | One currency, one way to write it. Texts and numbers outside the code. No shop can be lost |
| Systems | `Taka` and its formatter; language tables; tables for economy, wages, suppliers; save format 2; conversion of old shops; condition (new, opened, refurbished, used) and warranty for every item. Removes D3, D7, D10, D11, D12 and the warranty part of D8 |
| Assets | Typeface Anek Bangla; about 20 products with boxes for thin categories: speakers, microphones, webcams, UPS, hard disks, fans, controllers |
| Dependencies | None |
| Risks | A forgotten amount or text; prices out of balance |
| Tests | The five amounts from the brief; a picture of every page and slip; a made-up test language that reveals leftover English; five kinds of damaged saves; a shop from version 1.0 plays on |
| Done when | No dollar is left anywhere; a damaged save is recovered with two clicks; no shop goes bankrupt in the long runs |

### Step 3: M2 Movement and interactions

| | |
|---|---|
| Objectives | You see your hands. You always have precedence |
| Systems | Work claimed by players, the first half of the task board; taking over counter, bench and packing table; free placing and turning of unpacked products for display. Removes D1 and D2 |
| Assets | A pair of arms with about ten hand positions; screwdriver, paste, scanner, tape and cloth in the hand |
| Dependencies | Step 2 |
| Risks | Hands look stiff or block the view. They can be switched off, and the bench is tried first |
| Tests | Every handling with keyboard and simulated controller; three fields of view; you, a friend and an employee reach for the same thing |
| Done when | D1 and D2 no longer occur in the finished build; hands are visible when carrying, at the till, bench and packing table |

### Step 4: M12 AI employees

| | |
|---|---|
| Objectives | Hire whenever you can pay; assign, pause and prioritise freely |
| Systems | `TaskBoard`; twelve departments plus cleaning and management; first and second task; order of priorities; pause for one or all; warnings; visible work step by step. Removes D4 and all level locks |
| Assets | Work clothes by department; movements for sweeping, wiping and carrying |
| Dependencies | Step 2 for wages, step 3 for precedence |
| Risks | People block each other; the shop runs so well by itself that nothing is left for you; speed |
| Tests | Your example with employees A to F; every department alone for three days; 24 employees with 40 visitors; blocked ways, missing goods, power cuts; no task done twice, checked by the self-audit |
| Done when | Somebody can be hired on day one; everything on your list for the dashboard works; people with open work stand idle less than 15 % of the time |

### Step 5: M3 Shop and graphics foundation

| | |
|---|---|
| Objectives | A first shop one likes to stand in; a street that fits the game; no flat purple evening |
| Systems | Dressed first shop; section signs; staff room and office; new street with its weather; gaming evening. Removes D5 and D6 |
| Assets | With direction A: about eight houses, ten shop fronts with signs in Bangla and English, cables, rickshaw, auto-rickshaw, tea stall, trees. In any case: wall and ceiling elements, one new test person |
| Dependencies | Your decision about the place; otherwise none |
| Risks | Wrong or clichéd details, so please look closely here; cost per picture |
| Tests | Same places before and after at four hours and four quality levels |
| Done when | The rules in the [visual assessment](2-Visual-Assessment.md#8-how-the-visual-work-is-judged) are met; the decision about people is made |

### Step 6: M6 Till and retail

| | |
|---|---|
| Objectives | Selling feels right in Taka |
| Systems | Cash with Taka notes and coins, discount at the counter, payment by phone, invoice and receipt with VAT setting |
| Assets | Notes from 10 to 1000 and coins in an own design. Real banknotes are not copied |
| Dependencies | Step 2 |
| Risks | Counting large sums gets tedious, so the exact change can be suggested |
| Tests | Thousands of random payments: cash, stock and books agree |
| Done when | Cash, card and phone work for you, a friend and a cashier |

### Step 7: M7 Suppliers and logistics

| | |
|---|---|
| Objectives | Suppliers differ in what they really have |
| Systems | Stock for every supplier, partial deliveries, wrong goods, checking on arrival, marked places in the store, order status |
| Assets | Delivery notes, rack labels, receiving area |
| Dependencies | Steps 2 and 4 |
| Risks | Wrong goods only annoy. They must offer a choice: return, keep at a discount, complain |
| Tests | Every kind of faulty delivery; employees check deliveries correctly |
| Done when | Stock at suppliers rises and falls visibly; no order gets lost |

### Step 8: M13 Market and shortages

| | |
|---|---|
| Objectives | A shortage is a chance, not a punishment |
| Systems | Four phases, prices, delivery times, a rival that sells out, customers who wait or leave, settings for frequency, strength and recovery |
| Assets | News pictures, market page |
| Dependencies | Step 7 |
| Risks | Hoarding becomes the only good strategy; bad luck ruins a young shop |
| Tests | 200 game days for each setting: number, length, recovery; profit with and without hoarding |
| Done when | Shortages always recover, never hit the first days, and careful buying pays off |

### Step 9: M8 Packing and online store

| | |
|---|---|
| Objectives | The online store is complete from click to return |
| Systems | Payment status, cash on delivery with refused parcels, returns with inspection, dispatch place, tracking |
| Assets | Dispatch rack, slips, new parcel labels |
| Dependencies | Steps 4 and 6 |
| Risks | Reserved goods block shop sales |
| Tests | Long runs with many orders; every way an order can end |
| Done when | Shop and online stock never disagree; every order reaches one clear end |

### Step 10: M9 PC building and compatibility

| | |
|---|---|
| Objectives | One truth about what fits |
| Systems | `Fit` with chipset, board power limit, slots, drive connections; cable order that affects airflow; monitor, keyboard and mouse as steps. Removes D9 |
| Assets | Rear side of cases, cable ties, connectors |
| Dependencies | Step 2 |
| Risks | Too many rules for beginners, so every message explains itself |
| Tests | Every pair of parts against the check; every wrong combination has a visible result |
| Done when | Bench, offers, employees and product pages always agree |

### Step 11: M5 Customers

| | |
|---|---|
| Objectives | Advice becomes a skill of the player |
| Systems | Consultation with offers, judgement by character, waiting list, memory of purchases and repairs, customer page |
| Assets | Tablet for offers, new talking movements |
| Dependencies | Steps 8 and 10 |
| Risks | One offer fits all. Purposes and characters must really differ |
| Tests | Hundreds of offers per type of customer; results compared with expectations |
| Done when | "A gaming PC within ৳১,০০,০০০" can be played from the question to the delivered PC |

### Step 12: M10 Benchmarks, heat, systems

| | |
|---|---|
| Objectives | Every fact on a box means something |
| Systems | `Hardware` with heat over time and throttling; five tests; six invented games with frames per second; `Setup` for two systems. Removes D8 |
| Assets | Screens for tests, games, BIOS and two desktops; boot stick |
| Dependencies | Step 10 |
| Risks | Waiting is boring, so tests run while you do other things; numbers must be believable |
| Tests | Known good and bad PCs give expected results; wrong paste, dust, missing fan, weak power supply |
| Done when | Two PCs with different parts differ clearly and for understandable reasons |

### Step 13: M11 Repairs

| | |
|---|---|
| Objectives | Repairs with difficulty, risk and choice |
| Systems | `Procedure`; liquid damage, data recovery, charging, motherboard and memory faults; chance and price before accepting |
| Assets | Charging parts, corroded boards, cleaning bath, brush and alcohol, opened disk, docking station |
| Dependencies | Step 12 |
| Risks | Pure luck feels unfair, so skill, tools and speed raise the chance visibly |
| Tests | Every fault from arrival to pick-up, by you and by an employee |
| Done when | All cases in section 9 of the brief can be played, with both good and bad endings |

### Step 14: M14 Surroundings

| | |
|---|---|
| Objectives | The year is felt in the shop |
| Systems | `Calendar`, `PowerGrid`, `Cleanliness`; more background life |
| Assets | Decorations for five festivals, UPS, generator, broom, mop, bins, dirt layers, sounds |
| Dependencies | Step 4, because cleaning is a department; step 5 for the street |
| Risks | Chores without joy, so cleaning is quick and can be handed over |
| Tests | A full game year; power cuts with and without UPS; a shop nobody cleans |
| Done when | Every festival changes look and demand; dirt and power have consequences one can prevent |

### Step 15: M15 Growth

| | |
|---|---|
| Objectives | Goals for a large shop |
| Systems | Refurbishing and selling with warranty, premium showroom, gaming café corner, warranty business. Branches stay an idea for later, as in the brief |
| Assets | Showroom and café furniture |
| Dependencies | Steps 4, 8 and 13 |
| Risks | Too much at once. What adds nothing is left out |
| Tests | Long runs with and without each branch of business |
| Done when | Each one can pay off and none is a must |

### Step 16: M16 Single player

| | |
|---|---|
| Objectives | One balanced career |
| Systems | Difficulty, goals, first-day guidance, handbook |
| Assets | None |
| Dependencies | Steps 2 to 15 |
| Risks | Machines cannot measure fun. **Your play test matters here** |
| Tests | Careers of 60 days in all difficulties |
| Done when | No dead ends; you have played it and your notes are worked in |

### Step 17: M17 Co-op

| | |
|---|---|
| Objectives | Safe play between real computers |
| Systems | Version 2 of the connection, reconnecting, clear messages |
| Assets | None |
| Dependencies | Step 16 |
| Risks | I have one computer only. **A second one, or a friend, is needed for the last test** |
| Tests | Four copies with artificial delay and losses; everybody grabs at once; leaving and joining |
| Done when | An hour together without a difference; remaining limits are written down |

### Step 18: M18 Polish

| | |
|---|---|
| Objectives | Look and handling of a commercial game |
| Systems | People after the test in step 5, running, visible packing and repair, glass, close-ups, sounds |
| Assets | Up to 28 people, movements, finer surfaces |
| Dependencies | Step 5 |
| Risks | People stay the weakest point if the test fails |
| Tests | Close-ups of everybody in all light |
| Done when | No area is rated below 7 |

### Step 19: M19 Speed

| | |
|---|---|
| Objectives | No stutter, room for weaker computers |
| Systems | Long steps spread out, memory, quality levels |
| Assets | Simplified models where needed |
| Dependencies | Step 18 |
| Risks | Only one graphics card available |
| Tests | Three hours without growing memory; full shop with 40 visitors and 24 employees |
| Done when | All budgets are kept |

### Step 20: M20 Complete test and release

| | |
|---|---|
| Objectives | An honest final state |
| Systems | None |
| Assets | Pictures for the README |
| Dependencies | All |
| Risks | Names of the game and brands belong to somebody else. To be checked before anything becomes public |
| Tests | Every item in section 22 of the brief, in the finished build |
| Done when | Ratings, defect report, README and licences are complete, no critical or high defect is open, and the release is uploaded if you approve |

## 4. Where you are needed

| When | What for |
|---|---|
| Now | Approval, the place of the shop, GitHub |
| After step 5 | A look at the street and the test person |
| After steps 4, 8, 13 and 16 | Half an hour of play; your list of wishes |
| Step 17 | A second computer or a friend |

## 5. Risks of the whole plan

| Risk | Answer |
|---|---|
| Much is changed at once and something old breaks | One branch per step; tests before `main`; every earlier state can be brought back |
| Depth turns into work instead of play | Every tedious task can be shortened by tools or handed to employees |
| Co-op runs apart | Two equal shops in every test |
| People remain the weak point | Test first, then decide |
| The balance tips after the change to Taka | Long runs after every step |
| Repository grows too large | About 1 GB today; the free GitHub plan includes 10 GiB for large files and 10 GiB of traffic a month |

## Sources

- [GitHub: limits for large files](https://docs.github.com/billing/managing-billing-for-git-large-file-storage/about-billing-for-git-large-file-storage)
