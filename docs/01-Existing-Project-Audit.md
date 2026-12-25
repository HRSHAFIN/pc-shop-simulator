# 1. The sample game

A look at the game that was given as an example, before the work on this one began. It is about another studio's product and was used as a reference for the genre only.

> The state of **this** project is described in the [technical audit for version 4.0](v4/1-Technical-Audit.md).

## 1. What it is

*PC Store Together* is a finished commercial game by other studios, released for Windows in November 2026. It is a compiled program: there are no scenes, no source files and no project settings that could be extended.

- **Nothing was taken from it.** No code, model, picture, sound, name or text. All of that belongs to its makers and to those who licensed parts to them.
- **It served as a competitor reference.** Rules and habits of a genre may be learned from; its art, texts and code may not be copied.

What follows rests on the store page, eight public pictures and general facts about the program. The game was not played for this study.

## 2. What it does well and badly

| Area | Impression |
|---|---|
| Building and repairing by hand | Its strongest side: screws, paste, slots, temperatures, fault finding |
| Till, shelves, customers | Complete, with patience, mood and budget |
| Decoration | Much praised |
| Market | Light: some demand rules, little movement |
| Employees | Narrow: a cashier and a stock assistant |
| Online orders, rival suppliers, warranty, theft | No clear sign of them |
| Light | Rooms are dark; ceilings turn black and faces become shadows between shelves |
| Models | Even level, but simple; large bare walls and long rows of the same box |
| People | Look like plastic, hardly differ in build |

**What followed from this:** building by hand has to be as good as there. The open space is the business around it: online orders, rival suppliers, employees who really work, consequences after the sale, and clearly better light.

## 3. Aims and result

Written when version 1.0 was finished.

| Area | Result | Different from the plan |
|---|---|---|
| Graphics | Lamps with real surfaces, reflected light, eyes that adjust slowly to light and dark | Reflected light is computed beforehand and mixed live, not computed anew in every picture. It has no noise and costs the graphics card less |
| 3D models | 282 own models, median 4,900 triangles; graphics cards 24,000 to 41,000 | |
| Environment | High street with eleven dressed shops, traffic, passers-by, weather, day and night | |
| Gameplay | Building, repairing and selling by hand, plus online shop, packing, rival suppliers, complaints, theft, contracts, staff | |
| Customers | They compare, ask, haggle, complain and come back as regulars | |
| Economy | Prices move, models age and get successors, shortages, a competitor, reputation | |
| Architecture | The rules are a project of their own without any engine code; 84 tests | Godot instead of Unity, because nothing should have to be installed |
| Performance | Four quality levels, every render step measured; the first start picks one for the graphics card | Measured on one computer only |

**Where the sample is probably still ahead:** it has been played by many people, runs through Steam and has been tried on many computers. This game has not.

## Sources

- [PC Store Together on Steam](https://store.steampowered.com/app/4990940/PC_Store_Together/)
- [Steam community page](https://steamcommunity.com/app/4990940)
