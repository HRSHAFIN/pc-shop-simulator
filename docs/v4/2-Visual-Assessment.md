# Visual assessment for version 4.0

26 December 2026. All pictures come from the finished build of version 1.0 at quality *High*, taken for this assessment.

## 1. Verdict

**Products, workbench, light and interface already look like a commercial game. Three things do not: the first shop, the people from near, and the gaming evening.** A fourth was a matter of direction: whether the shop moves to Bangladesh. It stays in the present town (section 5).

| Area | Rating | Good | Weak | Milestone |
|---|---|---|---|---|
| Products and PC parts | 8 | Real sizes, readable details, own design for each brand | Close-up surfaces could carry more fine wear and print | 18 |
| Workbench | 8 | Tools, lamp, live screen, every plug visible | Glass side panels look milky | 18 |
| Boxes and shelves | 7 | 123 prints, clear brands | Upper shelves often empty; no section signs | 3 |
| Grown shop | 7 | Warm floor, bright shelves, view onto the street | Large plain ceiling | 3 |
| **First shop** | **4** | Clean light | Bare walls, one shelf, nothing to look at | 3 |
| Back rooms | 5 | Racks, posters, packing table | Long blank walls | 3 |
| Street | 7 | Eleven dressed shop fronts, traffic, weather, lamps at night | Few people do anything but walk | 3 |
| **Gaming evening** | **4** | An event one notices at once | Everything turns flat purple; faces go dark red | 3 |
| **People from near** | **4** | Gaze, blinking, moods, three sets of clothes | Blurred skin, painted hair, empty look | 3, 18 |
| Movements | 6 | Recorded, no sliding feet, hands reach their target | Nobody runs; building, repairing and packing are only hinted at | 12, 18 |
| **Your own hands** | **missing** | | Carried boxes float; no tools in hand | 2 |
| Interface | 8 | Consistent, scalable, readable from 1280 × 720 to 4K | One cut chart label; dollars | 4 |

## 2. What works

![Grown shop in the morning](images/grown-shop.jpg)

*The grown shop. Light falls evenly, goods are readable, the street is alive behind the glass.*

![Graphics card and liquid cooler](images/products.jpg)

*Products unpacked. These models can stay as they are.*

## 3. What does not

![The first shop](images/first-shop.jpg)

*The first shop, as every new player sees it. The room is right, but there is nothing in it. This is the picture that decides whether somebody keeps playing.*

![A customer from near](images/person.jpg)

*A customer from talking distance. The skin is blurred, the hair looks painted on. The characters come from a free library of 2020 and are at their limit.*

![Gaming evening and back room](images/evening-and-backroom.jpg)

*Left: the gaming evening. The brief rightly warns of "unnatural saturation" and "flat lighting", and this is both. Right: the second workshop with its blank wall.*

![Technician in the way](images/bench-conflict.jpg)

*Left: the game invites you to work on a PC that a technician is already building; her bench is empty although she is "building". Right: what you see when you accept.*

## 4. The brief's list for graphics

| Demand | State |
|---|---|
| Global illumination | Baked in three layers and mixed live, with bounce light on the screen from *High* |
| Shadows, ambient occlusion | Soft sun shadows, area lights, contact shadows. Slight grain on *High* in close-ups |
| Reflections | Probes per room plus screen-space reflections |
| Smooth edges | Four methods to choose from |
| Exposure, colour | AgX, slow adaptation, weak glow |
| Physically based materials | All seven kinds in use |
| Animations | Walking, reaching, paying, talking: yes. Running, visible assembly, repair and packing: no |
| Low to Ultra | Yes; 1.7 to 9.6 ms in the full shop |

## 5. Direction: where is this shop?

**Decided on 26 December 2026: B, the present town stays.** The comparison below is kept for the record.

The brief asks for Taka, Bengali digits, Eid, load-shedding and wages of ৳৫০০ a day, but does not name a place. Today the street shows brick houses, awnings and, in winter, snow.

![Today's street](images/street.jpg)

*Today's street: alive and carefully made, but a town in Europe.*

| | A: a shop street in a Bangladeshi city | B: stay in the present town |
|---|---|---|
| Fits Taka, Eid, load-shedding, wages | Yes, everything belongs together | No, they would seem pasted on |
| Stands out among PC shop games | Clearly: I know of no other one set there | Hardly |
| Street | New houses, shop signs in Bangla and English, overhead cables, rickshaws, auto-rickshaws, tea stall, trees | Ready |
| Weather | Heat, monsoon rain, winter fog instead of snow | Ready |
| People | Local names; more fitting looks and clothes | Ready, looks mixed |
| Work | Most of milestone 3; clothes such as panjabi, kameez and sari have to be made, because free libraries lack them | None |
| Risk | Must look respectful and true, not like a cliché. Your eye is needed here | A game without a home |

**Recommendation: A.** It turns a currency setting into a world of its own. No real shops, streets or brands would be shown. The shop itself, all products and all furniture stay.

## 6. People: test first, then decide

1. Make **one** new person with the free MakeHuman tools for Blender. Their basic bodies, skins and hair are free for any use (CC0); every single part gets checked and listed.
2. Put this person next to one of today's in the same light, near and far, and measure the cost.
3. Show you both. Only if the new one is clearly better, replace the others step by step. Movements, gaze and moods are reused.

If the test fails, today's people stay, get sharper skin and hair, and talks keep their distance.

## 7. Taka on the screen

![Taka amounts in the style of the game](images/taka-sample.png)

*A sample rendered with the engine, not a picture from the game.*

- Today's typeface (Barlow) has neither ৳ nor Bengali digits. **Anek Bangla** joins it: free licence (OFL), digits as tall as the Latin capitals, good on price tags.
- Another candidate, Hind Siliguri, failed the check: its ১ is broken in the medium weight.
- The engine also joins Bengali letters correctly, so a Bangla version of the interface is possible later.

## 8. How the visual work is judged

Every change gets a picture from the same place before and after, in the morning, at noon, in the evening and at night, on all four quality levels, with its cost in milliseconds. It counts as done when

- a face, a price tag and the ceiling can be read at every hour;
- no wall longer than four metres is bare;
- nothing floats, pokes through or flickers;
- *High* stays below 9 ms on this computer, leaving room for weaker ones;
- its sources are in the [licence list](../ASSET-LICENCES.md).

## Sources

- [MPFB, the MakeHuman tools for Blender](https://extensions.blender.org/add-ons/mpfb/)
- [MakeHuman licence](https://static.makehumancommunity.org/about/license.html)
- [Anek Bangla](https://fontsource.org/fonts/anek-bangla/about)
