# 2. Game design

The game as it is built now. The tables with amounts are written by `Tools/dev/design.py` from the tables of the game in `Game/Data/`, so they are always the ones that count.

## 1. Idea

*You do not manage a computer shop from a menu. You run one with your hands, and every shortcut comes back through the door.*

1. **Hands on.** Every important action happens in the room: carrying, scanning, building, packing.
2. **Everything is connected.** One stock, one account, one reputation. Selling a card in the shop takes it out of the online store in the same moment.
3. **Consequences return.** An unpadded parcel arrives broken, a cheap supplier sends dead parts, an ignored customer writes a review.
4. **Growth you can see.** Rooms, shelves, people, light and visitors change with the business.

The scarce thing is **attention**. Early on nobody can be at the till, the bench and the packing table at once. Layout, prices, equipment and staff are ways to buy attention back.

## 2. A day

| Phase | Clock | What happens |
|---|---|---|
| Morning | 08:30, stands still | Bring in deliveries, fill shelves, set prices, read letters, plan |
| Open | 09:00 to 20:00 | One game minute is one real second, so about 11 real minutes |
| Closing | after 20:00 | The last customers finish |
| Night | stands still | End the day: rent, power, wages, loans, and the daily report |

The clock also stops while the pause menu or the shop computer is open, but only when playing alone. A season lasts 28 days; weather (sun, cloud, rain, storm, snow) depends on it and changes how many people come. Sales tax is paid every seventh day. Each month has a big sale weekend.

## 3. Start, levels, goals

- <!-- start -->**Career** starts with ৳5,00,000, a few cartons and the basic furniture. **Free play** starts with ৳60,00,000 and everything unlocked. The rent of the first shop is ৳2,500 a day.<!-- / -->
- A new game can change starting money, sales tax (0 to 25 %, standard 5 %), number of visitors, how much market prices move, shoplifters and power cuts.
- Ten levels, earned by sales, good reviews and finished jobs. Twenty goals lead from the first carton to the twentieth finished job; most pay a small reward.

| Level | New |
|---|---|
| 1 | Retail, repairs, City Parts Depot |
| 2 | Custom PCs, laptops, employees, Nordhall Distribution, electric screwdriver |
| 3 | Online store, used parts, loyalty cards, Second Life Refurb, board tester |
| 4 | Company orders, unit next door, Farport Import, service drive, counter scanner, gaming stations |
| 5 | Box sealer |
| 6 | Shop manager, back rooms, Signature Partners |
| 2 to 8 | Better products at every level |

## 4. Products

<!-- products -->
146 products of 14 invented brands in 29 categories. 14 of them appear later as **launches**.

| Group | Products | Prices at the start |
|---|---|---|
| CPU | 12 | ৳8,300 to ৳78,000 |
| Graphics cards | 14 | ৳19,100 to ৳2,04,000 |
| Boards | 8 | ৳8,900 to ৳49,100 |
| Memory | 6 | ৳3,850 to ৳23,900 |
| SSD | 7 | ৳4,700 to ৳34,700 |
| Hard drives | 5 | ৳5,200 to ৳38,900 |
| Power supplies | 5 | ৳5,400 to ৳38,300 |
| Cases | 6 | ৳5,900 to ৳26,300 |
| Coolers | 5 | ৳3,000 to ৳21,500 |
| Fans, paste | 5 | ৳960 to ৳5,900 |
| Monitors | 6 | ৳13,100 to ৳1,08,000 |
| Keyboards, mice, pads | 13 | ৳1,440 to ৳22,700 |
| Headsets, speakers | 8 | ৳1,900 to ৳22,700 |
| Microphones, webcams | 6 | ৳1,650 to ৳18,900 |
| Controllers | 5 | ৳2,900 to ৳32,900 |
| Network | 4 | ৳2,300 to ৳26,300 |
| Battery backups | 3 | ৳7,200 to ৳21,900 |
| Cables, adapters, accessories | 14 | ৳1,080 to ৳14,500 |
| Chairs | 3 | ৳15,500 to ৳45,500 |
| Laptops, complete PCs | 4 | ৳47,900 to ৳1,92,000 |
| Laptop parts | 7 | ৳3,500 to ৳13,100 |
<!-- / -->

Amounts are Bangladeshi Taka, counted in whole Taka and written with the digits and commas used in Bangladesh (৳১,০০,০০০); the settings also offer 0 to 9.

Every single item is tracked: what it cost, who supplied it, its condition, how long its warranty lasts, and whether it is dead, unstable or scratched. Goods that are not new carry a coloured sticker and sell for less:

<!-- conditions -->
| Condition | Cheaper than new | Warranty | People value it at |
|---|---|---|---|
| Opened box | 8 % | as new | 95 % |
| Refurbished | 22 % | 90 days | 85 % |
| Used | 30 % | 15 days | 75 % |
<!-- / -->

A faulty item that comes back within its warranty is a justified complaint, after that it is goodwill.

Products are real objects: they have a box with its own print, a size that decides how many fit on a shelf or in a carton, and a detailed model that can be turned and looked at (R). Large cases, complete PCs and chairs need a bulk shelf; the order list, the product sheet, the overview and the shelf itself say so.

A person can carry one carton, or up to eight loose items. Big ones fill the hands faster: two monitors, or one chair.

## 5. Market

`target price = base × age × (demand / supply)^0.35 × (1 + noise)`; the price moves 45 % of the way to its target each night.

- Demand and supply return to normal by 10 % a day. News push them: shortages, gluts, hypes, term start, heatwave, storms, street festival, roadworks, a sale at the rival *MegaByte Market*.
- **Launches:** about every week a maker shows a new model. Suppliers take orders four days ahead. In its first week everybody asks for it, each shop gets only a few cartons, and the older model starts to lose value.
- Products slowly age even without a successor.
- The Market page shows two months of prices, the rival's price and what moves it.

Shoppers compare with the market price. Bargain hunters react about three times as strongly as enthusiasts. Accessories leave good margins, graphics cards and processors very small ones, as in real shops.

## 6. Customers

| Type | Reacts to price | Patience | Knows a lot | Comes for |
|---|---|---|---|---|
| Budget shopper | strongly | medium | no | the cheapest that will do |
| Student | strongly | high | some | drives, headsets, laptops |
| First-time buyer | medium | high | no | screens, complete PCs, advice |
| Gamer | medium | medium | some | graphics cards, mice, chairs |
| Enthusiast | little | low | yes | the best parts (from level 2) |
| Video editor | little | medium | some | memory, drives, microphones (from level 2) |
| Office buyer | medium | low | no | several of the same (from level 3) |
| Bargain hunter | very strongly | medium | yes | comparing prices (from level 2) |

Others come with a broken PC or laptop, a wish for a custom PC, something to return, a part to sell, or to collect an online order, a finished job or a company order.

**A visit:** they come along the street, look for shelves with what they want, look at the goods, compare price and performance with their need and budget, and then take it, ask (**?**), haggle (**%**), wait for a free place, try a demo station or a chair, or leave. Why they left is counted and shown on the Reviews page. At the till they queue, sit down when the line is long, lose patience and pay in cash, by card or by phone.

**Satisfaction** (0 to 100) = 25 fit + 20 price + 20 waiting + 15 service + 20 look of the shop. Very happy and very unhappy people review more often. The rating changes how many people come. Whoever is really happy becomes a **regular** with a name, comes back every few days and remembers how it went. Loyalty cards (bought once) give regulars 3 % off and bring them back sooner.

## 7. Till

Scan each item (click, or Space for the next one), then take the payment. For cash, count out the change from the drawer in notes from ৳1,000 to ৳10 and coins of ৳5, ৳2 and ৳1; mistakes end up in the books. The receipt comes out line by line and goes to the customer. Discounts come from special offers, haggling and loyalty cards. A second counter or a service counter splits the queue.

## 8. Suppliers and deliveries

<!-- suppliers -->
| Supplier | Level | Time | Minimum, fee | Price of the market | Bad items | Bad cartons | Pays for them |
|---|---|---|---|---|---|---|---|
| City Parts Depot | 1 | same day | none, ৳300 | 94.5 % | 1 % | 1.2 % | 100 % |
| Nordhall Distribution | 2 | 1 to 2 days | ৳40,000, ৳800 | 90.5 % | 1.5 % | 2 % | 100 % |
| Second Life Refurb (used) | 3 | 2 to 3 days | ৳25,000, ৳600 | 55 % | 9 % | 3 % | 80 % |
| Farport Import | 4 | 4 to 6 days | ৳1,00,000, ৳2,500 | 84.5 % | 6 % | 6.5 % | 60 % |
| Signature Partners | 6 | 2 days | ৳1,20,000, none | 87 % | 0.4 % | 0.5 % | 100 % |
<!-- / -->

The margin also depends on the goods. Large parts leave little, small things much, as in real shops:

<!-- margins -->
| Share of the list price that a shop pays | Goods |
|---|---|
| 97 % | processors, graphics cards, laptops |
| 96.5 % | desktop PCs |
| 94 % | motherboards, memory, SSD storage, hard drives, monitors |
| 91 % | power supplies, cases, CPU cooling, networking, battery backup |
| 86 % | keyboards, mice, headsets, speakers, microphones, webcams, controllers, chairs |
| 80 % | laptop parts |
| 76 % | fans |
| 72 % | mouse pads |
| 70 % | accessories |
| 68 % | thermal paste, adapters |
| 66 % | cables |
<!-- / -->

Buying often from the same supplier earns up to 5 % off.

Cartons stand on the pavement in front of the shop and have to be carried in. From day 3 some arrive **crushed** (visible from outside) or with up to a third **missing** (noticed when somebody lifts them). They can be reported until the evening of the next day: send a crushed carton back, or keep it for 40 % of its value and risk scratched or dead items in it.

Minimum stock per product can be set; *Fill up what sells* suggests an order.

## 9. Workshop

**Building.** Customers name use, points, memory, storage, budget and sometimes a colour. The player fetches the parts and puts them in by hand: board, processor, thermal paste, cooler, memory, drives, graphics card, power supply, fans, then every cable (board, processor, front panel, graphics card, drives, fans). Screen, keyboard and power are plugged in at the back. Then switch on, install the system and run the benchmark.

**Rules that are checked:** socket, memory type, board size, card length, cooler height, radiator size, drive slots, plugs and power. Impossible parts are refused in plain words; possible but poor choices have results: too little power crashes under load, too little cooling throttles or switches off, missing plugs show as a dead PC, a code on the board or a black screen.

**Repairing.** The game first breaks one real thing in a real PC; what the customer notices follows from it. So searching always works, and any working spare part proves it. 15 faults in PCs (dead or loose parts, plugs, dust, dry paste, damaged system, malware) and 13 in laptops (battery, screen, keyboard, screen cable, drive, memory, cooling, software). Upgrades of memory, storage or graphics are asked for too. Each late day takes 15 % off the bill.

**Used parts.** People sell parts at the service counter. Test first, then offer. Used goods carry an orange sticker and are sold only in the shop, not online.

**Returns.** Customers bring back dead, unstable or scratched goods some days after buying: refund, replace or refuse. Suppliers pay 72 % of the market price for faulty goods.

## 10. Online store (from level 3)

Every free item can be listed. Orders reserve their goods. At the packing table: fetch the goods, choose one of four boxes (small to extra large), add padding, a note, tape and the label. The courier comes at 12:00 and 17:00.

<!-- shipping -->
| Way | Customer pays | It costs you | Time |
|---|---|---|---|
| Standard | ৳130 | ৳100 | 2 to 4 days |
| Express | ৳280 | ৳210 | next day |
| Pick-up in shop | nothing | nothing | when they come by |
| Local delivery | ৳150 | ৳100 | next day |
<!-- / -->

Damage risk: 0.8 % with padding, 7 to 23 % without, more for screens, cases and PCs. Late or broken parcels cost refunds and stars.

## 11. Employees (from level 2)

<!-- staff -->
| Job | Usual pay a day | From level | Work |
|---|---|---|---|
| Cashier | ৳700 | 2 | Works a till, takes in repairs and hands over finished PCs. |
| Stock clerk | ৳600 | 2 | Brings deliveries in, refills the shelves and finds a place for new products. |
| Technician | ৳1,000 | 3 | Repairs and builds PCs with parts from your stock. |
| Packer | ৳600 | 3 | Collects, packs and labels online orders. |
| Sales adviser | ৳800 | 4 | Answers questions on the shop floor and handles haggling. |
| Delivery worker | ৳700 | 4 | Takes local online orders to customers in town on the same day. |
| Shop manager | ৳1,500 | 6 | Reorders stock to your minimums, reports bad deliveries, keeps prices at the market and motivates the team. |
<!-- / -->

Employees do the real work in the room with the same actions as the player. Skill decides speed and mistakes; it grows with practice, courses and a senior colleague. The Staff page sets days off, pay, training and job, shows what everybody got done and how busy they were, and says what they need. From skill 6 somebody can be promoted to senior. Overwork, low pay and no free days spoil the mood until people quit.

## 12. Money

Every booking has a kind, so the pages can show profit per day and where the money went. Daily: rent (by size), power, water and internet (depends on the devices), wages, insurance, loan payments.

<!-- loans -->
| Loan | Interest | Days | Level |
|---|---|---|---|
| ৳2,00,000 | 6 % | 14 | 1 |
| ৳8,00,000 | 9 % | 28 | 3 |
| ৳25,00,000 | 12 % | 42 | 6 |
<!-- / -->

Below zero for five days, the bank helps once with an emergency loan. The second time the shop is lost; free play cannot be lost.

<!-- adverts -->
| Advertising | Price | Days | Visitors | Level |
|---|---|---|---|---|
| Flyers | ৳2,000 | 2 | +18 % | 1 |
| Local radio | ৳7,500 | 4 | +30 % | 3 |
| Social media | ৳13,000 | 6 | +38 % | 4 |
| Billboard | ৳32,000 | 10 | +50 % | 6 |
| Gaming evening | ৳7,000 | 1 | +5 % | 4 |
<!-- / -->

A gaming evening fills the shop with gamers from 17:00 and needs a demo station.

## 13. The shop grows

- **Space:** two extensions, see below.
- **Furniture:** <!-- furniture -->28 kinds from ৳650 to ৳85,000<!-- / -->, placed freely in steps of 5 cm. A layout that blocks the entrance or the counter is refused.
- **Look:** 6 floors, 5 walls, 6 accent walls, 4 ceiling lights. Together with plants, seats and pictures they make the *atmosphere*, which brings visitors and patience. LED ceilings use 250 W instead of 400 W per part of the shop.
- **Equipment,** bought once for all workplaces and employees.

<!-- space -->
| Space | Price | Level | Rent a day afterwards |
|---|---|---|---|
| Unit next door | ৳2,20,000 | 4 | ৳5,000 |
| Back rooms | ৳1,90,000 | 6 | ৳6,500 |
<!-- / -->

<!-- tools -->
| Equipment | Price | Level | What it does |
|---|---|---|---|
| Electric screwdriver | ৳4,500 | 2 | For the workbench. Parts are screwed down as you put them in, and come loose as you take them out. |
| Board tester | ৳9,500 | 3 | For the workbench. When a PC or a laptop has a fault, it names the part and says what is wrong with it. |
| Service drive | ৳14,000 | 4 | For the workbench. Installing the system, malware scans and benchmarks take half the time. |
| Counter scanner | ৳22,000 | 4 | For every till. It reads all the goods on the counter in one go. |
| Box sealer | ৳17,000 | 5 | For the packing table. It tapes the box and sticks the label on in one step. |
<!-- / -->

## 14. Surprises

| Event | What the player can do |
|---|---|
| Shoplifter (from day 4) | Cameras and advisers warn; stop them before the door. Innocent people take offence |
| Power cut (more likely with many devices) | Reset the main switch in the store room; tills, screens and cameras are dead until then |
| Company order (from level 4) | Accept, order what is missing, set aside, hand over. Broken promises cost money and stars |
| Letters | Door repair, air conditioning, school, blog, fire inspection, insurance, remaining stock |
| Emergency repairs | Come true only sometimes when a warning was ignored |

## 15. Playing together

Up to four people share one shop, one account and one reputation. Everybody can do everything, also two at the same PC or parcel; if two reach for the same thing, the first one gets it and the other is told why. More players bring 25 % more visitors each. The shop belongs to the host's save, friends can come and go, and the clock never pauses. There is a text chat.

## 16. Interface, controls, sound

The screen shows time, money, level, the current goal and short messages. Everything else is on the shop computer (12 pages) or directly on the thing: price tags, people, counters. Speech stands in bubbles. Text size, keys, mouse and stick speed, head movement and key hints can be set.

Sound follows place, hour, weather and how busy the shop is: footsteps by floor, fans of running PCs, keyboards, scanner, printer, tape, rain, traffic. People have no spoken lines; a murmur stands for their talk. Music: six quiet pieces, and a livelier one for gaming evenings.
