# 4. Visual direction

## 1. Idea

**"A real shop, photographed on a good day."** Neutral rooms, believable materials, colourful goods. Colour comes from boxes, lights in PCs and signs, not from tinted light.

The clearest weakness of the sample is that its rooms are dark and flat, with black ceilings. So the test for every picture here is: **can one read a face, a price tag and the ceiling?**

![Shop floor, real game picture](images/shop-inside.jpg)

## 2. Light

| Place | Look |
|---|---|
| Shop floor | Bright, even ceiling panels; warm strips in shelves and cabinets |
| Workshop | Lamp over the bench, dimmer room around it |
| Shop front | Daylight by day; in the evening the shop shines onto the street |
| Street | Sun, sky, lamps, lit windows, wet ground after rain |

- Bounced light is baked, so walls and ceilings get soft, coloured light from floor and goods. Lamps can still be changed (neutral, warm, cool, bright LED), fail in a power cut and flicker back on.
- AgX tone mapping keeps bright lamps and screens from burning out. Glow is weak and only on real light sources.
- Exposure follows place and time of day slowly, like an eye, and only a little.

## 3. Surfaces

Physically based materials in one list (`Mats.cs`): painted and brushed steel, plastic, rubber, glass, oak, card, fabric, leather, concrete, tiles, circuit boards.

- Roughness varies everywhere; large surfaces mix two scales so that no tile repeats visibly.
- Half of the surfaces are photographed (Poly Haven), half are computed by own scripts.
- Dust, fingerprints of light on film, scratches and dents exist where they mean something: old PCs, used parts, crushed cartons.

## 4. Models

| Class | Examples | Made by |
|---|---|---|
| Things to look at closely | graphics cards, boards, cases, coolers, laptops, keyboards, mice, chairs | Own scripts, real sizes from public standards (ATX, PCIe, M.2) |
| Furniture and building | shelves, counters, benches, doors, windows, fittings | Own scripts |
| Boxes | 123 prints, one packaging style per brand | Own scripts, photos rendered from the models |
| Street | houses, shop fronts, trees, signs, vans | Own scripts, some Poly Haven parts |
| Small things | plants, sofa, tools, lamps, bench, bins | Poly Haven, shortened and cleaned |

Rules: real size in metres, rounded edges, origin where the thing is held or stands, no two parts in the same place, no real logos.

## 5. People

Based on the free **Microsoft Rocketbox** library (27 shoppers and one courier), because realistic people cannot be made by script. They were its weakest point, so most work went there:

- three sets of clothes each, never two of the same in the shop at once;
- own shaders for skin, hair and cloth, shine where skin and buckles shine;
- eyes that move, blink and look at who is talking; faces and posture that follow the mood;
- recorded movements for walking, looking, waiting, talking, phoning, sitting and typing, with hands guided to the shelf, card reader or carton.

They still look a little dated from very near. Cameras at the till and in talks keep a friendly distance.

## 6. Street

A high street with houses, eleven shops with dressed windows, a café with guests, trees, lamps, bicycles, bins and parked cars, side streets with parking bays, passers-by, delivery van and courier. Day, dusk and night; sun, cloud, rain with umbrellas and wet ground, storm, snow.

## 7. Interface

- Like good shop software: dark graphite, one accent colour (teal). Green, amber and red only for good, careful and bad, always with a word or an icon.
- One typeface (Barlow) with even figures; own icon set.
- Charts show thin marks, quiet axes and exact values under the pointer.
- Little on the screen while walking; details appear on the thing one looks at.
- Four sizes for texts and windows. Windows that would not fit are drawn smaller instead of being cut off.

![Shop computer](images/computer.jpg)

## 8. A thing is finished when

it has the right size and origin, touches the ground, does not poke through others, looks right in sun, shade and at night, still looks acceptable on *Low*, and its source is listed in [ASSET-LICENCES.md](ASSET-LICENCES.md).
