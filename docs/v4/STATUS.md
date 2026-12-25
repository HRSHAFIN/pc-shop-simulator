# Development status

Updated 26 December 2026. This page is brought up to date after every step of the [roadmap](4-Roadmap.md).

**Now:** step 2 (M4, products and inventory with the foundations) is being built. Version 1.0 stays playable on `main` until it is finished.

## Steps

| Step | Milestone | State |
|---|---|---|
| 1 | M1 Audit and architecture | **Done**, approved |
| 2 | M4 Products and inventory, with the foundations | In progress |
| 3 | M2 Movement and interactions | Pending |
| 4 | M12 AI employees | Pending |
| 5 | M3 Shop and graphics foundation | Pending |
| 6 | M6 Till and retail | Pending |
| 7 | M7 Suppliers and logistics | Pending |
| 8 | M13 Market and shortages | Pending |
| 9 | M8 Packing and online store | Pending |
| 10 | M9 PC building and compatibility | Pending |
| 11 | M5 Customers | Pending |
| 12 | M10 Benchmarks, heat, systems | Pending |
| 13 | M11 Repairs | Pending |
| 14 | M14 Surroundings | Pending |
| 15 | M15 Growth | Pending |
| 16 | M16 Single player | Pending |
| 17 | M17 Co-op | Pending |
| 18 | M18 Polish | Pending |
| 19 | M19 Speed | Pending |
| 20 | M20 Complete test and release | Pending |

## Finished features

Everything in version 1.0; see the [list of features](../05-Feature-Breakdown.md). What is missing for 4.0 is in the [audit, section 5](1-Technical-Audit.md#5-brief-40-compared-with-the-game).

## Bugs

Causes and fixes are in the [audit, section 6](1-Technical-Audit.md#6-defects).

| No. | Severity | System | Bug | Confirmed in | Planned in | State |
|---|---|---|---|---|---|---|
| D1 | High | Workbench, employees | You and a technician work on the same PC | Finished build | M2 | Open |
| D2 | High | Till, employees | A cashier keeps the counter from you | Finished build | M2 | Open |
| D3 | High | Saves | A damaged save cannot be recovered | Finished build | M4 | Open |
| D4 | Medium | Employees | Technicians only pretend to build | Finished build | M12 | Open |
| D5 | Medium | Shop | The first shop looks empty | Finished build | M3 | Open |
| D6 | Medium | Light | The gaming evening turns everything purple | Finished build | M3 | Open |
| D7 | Low | Interface | Chart labels are cut from $20,000 on | Finished build | M4 | Open |
| D8 | Medium | Hardware | Several facts on the boxes have no effect | Code | M10, M4 | Open |
| D9 | Medium | Compatibility | The power limit of a board is ignored | Code | M9 | Open |
| D10 | Medium | Rules | Decisions depend on English sentences | Code | M4 | Open |
| D11 | Medium | Texts | Texts are inside the code | Code | M4 | Open |
| D12 | Low | Employees, saves | Wages of 0 in older shops until the next morning | Code | M4 | Open |

## Known limits

- Tried on one computer with one fast graphics card.
- Co-op tested with two copies on one computer, never over the internet.
- No real controller and no loudspeakers in the tests; sound was only measured.
- The program is not signed, so Windows warns at the first start.
- Names of the game and brands have not been checked for trademarks.

## Technical decisions

| Date | Decision | Reason |
|---|---|---|
| 24 Dec 2026 | Godot 4.8 with C#, portable | Nothing has to be installed; you asked for it |
| 24 Dec 2026 | Invented brands only | No rights of others |
| 26 Dec 2026 | Stay with Godot for 4.0 | [Comparison](3-Architecture-Proposal.md#1-engine) |
| 26 Dec 2026 | Order of the milestones follows what needs what | [Reasons](3-Architecture-Proposal.md#13-what-needs-what) |
| 26 Dec 2026 | Git with large files in LFS; `main` stays stable, one branch per step | Section 25 of the brief |
| 26 Dec 2026 | The shop stays in the present town | Your decision; [the choice](2-Visual-Assessment.md#5-direction-where-is-this-shop) |
| 26 Dec 2026 | Private repository on GitHub | Your permission |
| Open | New people | After the test in M3 |

## Assets needed next

| For | What | From where |
|---|---|---|
| M4 | Typeface Anek Bangla | Free (OFL), found and tested |
| M4 | About 20 products with boxes | Made here |
| M2 | Arms, hand positions, tools | Made here |
| M12 | Work clothes, movements for cleaning and carrying | Made here; movements from the free library already in use |
| M3 | Wall and ceiling elements, signs, furniture for staff room and office | Made here |
| M3 | One test person | MakeHuman, free (CC0), each part checked |

## Commits

| Date | Tag or branch | Content | On GitHub |
|---|---|---|---|
| 26 Dec 2026 | `v1.0` | The finished version 1.0 | No, needs your permission |
| 26 Dec 2026 | `milestone-01-audit` | Brief 4.0, audit, proposal, roadmap, new test scripts | No |

## Test results

| Date | What | Result |
|---|---|---|
| 26 Dec 2026 | Automatic tests | 84 of 84 passed |
| 26 Dec 2026 | Six shops, 24 days each | No crash, no bankruptcy, books correct |
| 26 Dec 2026 | Fresh copy from Git, built and tested | 84 of 84 passed |
| 26 Dec 2026 | Finished build, 25 scripted sessions | All ran to the end; D1 to D7 found |
| 26 Dec 2026 | Damaged saves | Not recovered: D3 |
| 26 Dec 2026 | Speed on *High* | 6.5 ms in the full shop, 4.4 ms in the street |

## Ratings

| Date | Graphics | Environment | 3D models | Gameplay | Hardware | Customers | Employees | Repair | Business | Interface | Speed | Stability | Overall |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 26 Dec 2026, before the work | 6 | 6 | 7 | 6 | 5 | 6 | 4 | 6 | 6 | 7 | 8 | 7 | **6** |
