"""Furniture the player can buy. Writes Game/Data/furniture.json. Sizes in metres; must match furniture.py (a test compares them)."""
import json, os
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
L = lambda y, depth, clear, front, side=1: dict(Y=y, Depth=depth, Clear=clear, Front=front, Side=side)
F = []


def add(id, name, kind, group, w, d, h, price, unlock=1, appeal=0, watts=0, text="", model=None, levels=(), usable=0, **k):
    F.append(dict(Id=id, Name=name, Model=model or "Furniture/" + id, Kind=kind, Group=group, Text=text, W=w, D=d, H=h, Price=price, UnlockLevel=unlock, Appeal=appeal, Watts=watts, UsableWidth=usable, Levels=list(levels), **k))


add("WallShelf", "Wall shelf", "shelf", "Shelving", 1.2, 0.5, 2.2, 8500, 1, 2, 40, "Four lit shelves. The workhorse of any shop.", usable=1.16, levels=[L(.12, .46, .46, .235), L(.62, .46, .41, .235), L(1.07, .46, .38, .235), L(1.49, .46, .42, .235)])
add("Gondola", "Island shelf", "shelf", "Shelving", 1.2, 0.95, 1.42, 11000, 1, 2, 40, "Low shelf open on both sides. Keeps the shop airy.", usable=1.16,
    levels=[L(.12, .42, .40, .45), L(.56, .36, .38, .39), L(.98, .36, .40, .39), L(.12, .42, .40, .45, -1), L(.56, .36, .38, .39, -1), L(.98, .36, .40, .39, -1)])
add("BulkShelf", "Bulk shelf", "shelf", "Shelving", 1.2, 0.6, 2.2, 9500, 1, 1, 30, "Deep, tall shelves for cases, monitors and PCs.", usable=1.16, levels=[L(.12, .56, .59, .285), L(.76, .56, .59, .285), L(1.40, .56, .56, .285)])
add("GlassCabinet", "Glass cabinet", "cabinet", "Shelving", 0.9, 0.45, 1.98, 18000, 3, 6, 60, "Lit and locked. Shoppers trust expensive parts shown behind glass.", usable=0.84, levels=[L(.172, .38, .43, .19), L(.62, .38, .42, .19), L(1.06, .38, .42, .19), L(1.50, .38, .40, .19)])
add("DisplayTable", "Demo table", "table", "Shelving", 1.6, 0.8, 0.9, 9500, 2, 5, 120, "Shoppers try products on top; stock sits below.", usable=1.44, levels=[L(.261, .62, .56, .31)])
add("ChairStand", "Chair on display", "try", "Shelving", 0.9, 0.9, 1.1, 5500, 2, 5, 10, "Shoppers sit down first. Then more of them buy a chair, and mind the price less.")
add("Counter", "Sales counter", "counter", "Counters", 2.2, 0.75, 1.02, 22000, 1, 3, 60, "With till, card terminal and cash drawer.")
add("ServiceCounter", "Service counter", "service", "Counters", 1.6, 0.75, 1.02, 18000, 2, 3, 40, "Repairs, builds, returns and pick-ups queue here instead of at the till.")
add("StockRack", "Stock rack", "rack", "Back room", 1.5, 0.6, 2.1, 5500, 1, 0, 0, "Holds twelve cartons.", usable=1.38, levels=[L(.10, .56, .46, .28), L(.65, .56, .46, .28), L(1.20, .56, .46, .28), L(1.75, .56, .46, .28)])
add("Workbench", "Workbench", "bench", "Back room", 1.8, 0.8, 1.95, 15000, 1, 0, 80, "Build and repair PCs here.")
add("PackingTable", "Packing table", "packing", "Back room", 1.8, 0.8, 1.78, 12000, 1, 0, 30, "Pack online orders here.")
add("JobShelf", "Job shelf", "jobs", "Back room", 1.2, 0.55, 2.0, 6500, 1, 0, 20, "Customer PCs wait here. Holds six.", usable=1.16, levels=[L(.12, .52, .55, .26), L(.72, .52, .55, .26), L(1.32, .52, .60, .26)])
add("OfficeDesk", "Office desk", "desk", "Back room", 1.4, 0.7, 0.74, 8500, 1, 0, 150, "With the shop computer.")
add("Sofa", "Sofa", "seat", "Comfort", 1.81, 0.82, 0.71, 16000, 2, 8, 0, "Waiting feels shorter when sitting down.", model="Decor/Sofa")
add("ArmChair", "Armchair", "seat", "Comfort", 0.82, 0.99, 1.02, 7500, 2, 5, 0, "A seat for one.", model="Decor/ArmChair")
add("CoffeeTable", "Coffee table", "decor", "Comfort", 1.2, 0.6, 0.39, 4500, 2, 3, 0, "For magazines and coffee cups.", model="Decor/CoffeeTable")
add("Plant", "Potted plant", "decor", "Comfort", 0.5, 0.5, 1.2, 900, 1, 5, 0, "Makes any corner friendlier.", model="Decor/Plant")
add("PlantTall", "Tall plant", "decor", "Comfort", 0.7, 0.7, 1.8, 2200, 2, 7, 0, "A real statement.", model="Decor/PlantTall")
add("DemoStation", "Gaming demo station", "demo", "Comfort", 1.4, 1.4, 1.3, 85000, 4, 14, 500, "Shoppers play, stay longer and spend more.", model="Furniture/DemoStation")
add("WaterCooler", "Water cooler", "decor", "Comfort", 0.35, 0.35, 1.3, 6500, 3, 4, 90, "People wait more patiently.", model="Furniture/WaterCooler")
add("Rug", "Rug", "decor", "Comfort", 2.0, 1.4, 0.012, 3500, 1, 4, 0, "Marks out a waiting area.", model="Furniture/Rug", Walkable=True)
add("Poster1", "Framed poster", "decor", "Walls", 0.7, 0.05, 1.0, 800, 1, 3, 0, "Build something great.", model="Furniture/Poster", Walkable=True, Wall=True, MountY=1.05)
add("Poster2", "Framed poster", "decor", "Walls", 0.7, 0.05, 1.0, 800, 1, 3, 0, "A mountain of cooling power.", model="Furniture/Poster", Walkable=True, Wall=True, MountY=1.05)
add("Poster3", "Framed poster", "decor", "Walls", 0.7, 0.05, 1.0, 800, 1, 3, 0, "Know your parts.", model="Furniture/Poster", Walkable=True, Wall=True, MountY=1.05)
add("WallScreen", "Wall screen", "decor", "Walls", 1.3, 0.08, 0.75, 38000, 3, 9, 120, "Plays product films. Shoppers notice featured items.", model="Furniture/WallScreen", Walkable=True, Wall=True, MountY=1.45)
add("NeonSign", "Neon sign", "decor", "Walls", 1.2, 0.06, 0.5, 9500, 4, 8, 40, "A warm glow and a photo spot.", model="Furniture/NeonSign", Walkable=True, Wall=True, MountY=1.75)
add("Clock", "Wall clock", "decor", "Walls", 0.32, 0.05, 0.32, 650, 1, 1, 0, "Always shows shop time.", model="Decor/Clock", Walkable=True, Wall=True, MountY=2.25)
add("Camera", "Security camera", "decor", "Walls", 0.12, 0.34, 0.18, 4500, 3, 0, 15, "Discourages shoplifting.", model="Decor/Camera", Walkable=True, Wall=True, MountY=2.45)
if __name__ == "__main__":
    with open(os.path.join(ROOT, "Game", "Data", "furniture.json"), "w", encoding="utf8", newline="\n") as f:
        f.write("[\n" + ",\n".join("  " + json.dumps(p) for p in F) + "\n]\n")
    print(len(F), "pieces of furniture")
