"""The product range. Writes Game/Data/products.json. All brands and models are invented.
Row: id, model, tagline, market price in Taka, accent colour, unlock level, spec, look. Run: python catalogue.py"""
import json, os

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = []
# category: (box w, h, d in cm; units per carton; warranty days; yearly value loss)
CAT = {
    "cpu": ((13, 11, 8), 8, 1095), "gpu": ((36, 20, 9), 4, 1095), "motherboard": ((33, 27, 7), 4, 1095), "ram": ((17, 12, 3), 12, 1825), "ssd": ((11, 14, 3), 12, 1825),
    "hdd": ((16, 13, 5), 8, 730), "psu": ((30, 20, 11), 4, 2555), "case": ((26, 50, 48), 1, 730), "cooler": ((17, 20, 14), 6, 1825), "fan": ((13, 15, 5), 12, 1825), "paste": ((8, 14, 3), 16, 365),
    "monitor": ((62, 40, 14), 2, 1095), "keyboard": ((46, 16, 5), 6, 730), "mouse": ((13, 18, 7), 8, 730), "headset": ((20, 24, 11), 6, 730), "speaker": ((26, 20, 17), 4, 730), "mousepad": ((30, 26, 3), 10, 365),
    "controller": ((18, 16, 8), 6, 365), "microphone": ((14, 25, 13), 6, 730), "webcam": ((13, 13, 8), 8, 730), "networking": ((28, 22, 8), 6, 730), "ups": ((22, 28, 34), 2, 730),
    "cable": ((11, 18, 3), 20, 365), "adapter": ((11, 16, 4), 16, 365), "accessory": ((11, 16, 5), 12, 365), "laptop": ((42, 30, 8), 3, 730), "desktop": ((28, 48, 48), 1, 730),
    "mobile": ((13, 11, 3), 12, 730), "chair": ((84, 27, 55), 1, 1095),
}


def add(cat, brand, rows, box=None):
    dims, pack, warranty = CAT[cat]
    for r in rows:
        pid, model, tag, price, accent, unlock, spec, look = r
        spec = dict(spec)
        b = spec.pop("Box", None) or box or dims; news = {k: spec.pop(k) for k in ("Launch", "Replaces") if k in spec}
        OUT.append(dict(Id=f"{cat}-{pid}", Category=cat, Brand=brand, Model=model, Tagline=tag, BoxSizeCm=list(b), Price=price, WarrantyDays=warranty, AccentHex=accent, UnlockLevel=unlock,
                        PackSize=spec.pop("Pack", pack), **news, Look=look, Spec=spec))


# --- processors: two makers, two sockets each generation
cpu = lambda sock, cores, perf, tdp, igpu, mem="DDR5": dict(Socket=sock, Cores=cores, Perf=perf, Watts=tdp, Igpu=igpu, Mem=mem)
add("cpu", "Corvane", [
    ("corvane-c3", "Cadence 3", "6 cores, integrated graphics", 14300, "3C7DD9", 1, cpu("CV5", 6, 62, 65, True), {"Lid": 0}),
    ("corvane-c5", "Cadence 5", "10 cores for gaming", 26300, "3C7DD9", 1, cpu("CV5", 10, 100, 105, True), {"Lid": 0}),
    ("corvane-c7", "Cadence 7", "16 cores, high clock", 45500, "2B5FC0", 4, cpu("CV5", 16, 138, 150, True), {"Lid": 0}),
    ("corvane-c9", "Cadence 9", "24 cores, unlocked", 70500, "1F3F96", 7, cpu("CV5", 24, 172, 220, True), {"Lid": 0}),
    ("corvane-c2", "Cadence 2 SE", "4 cores, value", 8300, "7FA6DD", 1, cpu("CV4", 4, 40, 58, True, "DDR4"), {"Lid": 0}),
])
add("cpu", "Orrin", [
    ("orrin-a4", "Anvil 4", "6 cores, value", 13100, "D9572B", 1, cpu("OR7", 6, 60, 65, True), {"Lid": 1}),
    ("orrin-a6", "Anvil 6", "8 cores for gaming", 27500, "D9572B", 2, cpu("OR7", 8, 108, 95, True), {"Lid": 1}),
    ("orrin-a8", "Anvil 8 X", "8 cores, stacked cache", 50500, "B8401C", 5, cpu("OR7", 8, 150, 120, True), {"Lid": 1}),
    ("orrin-a9", "Anvil 9 X", "16 cores, stacked cache", 78000, "8E2A10", 8, cpu("OR7", 16, 185, 170, True), {"Lid": 1}),
])
# --- graphics cards
gpu = lambda perf, vram, w, mm, plugs, slots: dict(Perf=perf, Vram=vram, Watts=w, LengthMm=mm, Plugs=plugs, Slots=slots)
S = (28, 18, 8)
add("gpu", "Tesselax", [
    ("tesselax-tx50", "TX-50", "8 GB graphics card", 27500, "7CCBC1", 1, dict(gpu(58, 8, 115, 205, 1, 2), Box=S), {"Fans": 2}),
    ("tesselax-tx60", "TX-60", "12 GB graphics card", 39500, "18A999", 2, gpu(84, 12, 160, 245, 1, 2), {"Fans": 2}),
    ("tesselax-tx70", "TX-70", "12 GB graphics card", 66000, "18A999", 3, gpu(118, 12, 220, 304, 1, 3), {"Fans": 3}),
    ("tesselax-tx80", "TX-80", "16 GB graphics card", 108000, "C98A1E", 6, gpu(155, 16, 300, 304, 2, 3), {"Fans": 3}),
    ("tesselax-tx90", "TX-90", "24 GB graphics card", 180000, "E0A030", 8, gpu(200, 24, 420, 336, 3, 3), {"Fans": 3}),
])
add("gpu", "Orrin", [
    ("orrin-s3", "Slate 3", "6 GB graphics card", 19100, "8FB0EA", 1, dict(gpu(42, 6, 75, 170, 0, 2), Box=S), {"Fans": 1}),
    ("orrin-s5", "Slate 5", "8 GB graphics card", 33500, "4C7DD9", 1, gpu(74, 8, 150, 240, 1, 2), {"Fans": 2}),
    ("orrin-s7", "Slate 7", "16 GB graphics card", 57500, "3560BD", 4, gpu(110, 16, 230, 280, 2, 2), {"Fans": 3}),
    ("orrin-s9", "Slate 9 XT", "20 GB graphics card", 114000, "24458F", 7, gpu(162, 20, 335, 320, 2, 3), {"Fans": 3}),
])
# --- motherboards
mb = lambda sock, form, mem, slots, m2, sata, maxw: dict(Socket=sock, Form=form, Mem=mem, MemSlots=slots, M2=m2, Sata=sata, MaxCpuWatts=maxw)
MATX, ITX = (27, 27, 7), (21, 21, 8)
add("motherboard", "Varnholt", [
    ("varnholt-b1", "Base B1", "Micro-ATX, CV5, DDR5", 13100, "5F7C8A", 1, dict(mb("CV5", "mATX", "DDR5", 2, 1, 4, 125), Box=MATX), {"Form": "mATX", "Style": 0}),
    ("varnholt-b5", "Forge B5", "ATX, CV5, DDR5, Wi-Fi", 22700, "2F8FB5", 2, mb("CV5", "ATX", "DDR5", 4, 2, 4, 180), {"Form": "ATX", "Style": 1}),
    ("varnholt-z9", "Summit Z9", "ATX, CV5, overclocking", 46700, "8E5BC0", 7, mb("CV5", "ATX", "DDR5", 4, 4, 6, 280), {"Form": "ATX", "Style": 2}),
    ("varnholt-e4", "Base E4", "Micro-ATX, CV4, DDR4", 8900, "8AA0AA", 1, dict(mb("CV4", "mATX", "DDR4", 2, 1, 4, 95), Box=MATX), {"Form": "mATX", "Style": 0}),
])
add("motherboard", "Halden", [
    ("halden-a1", "Stem A1", "Micro-ATX, OR7, DDR5", 13700, "B5763A", 1, dict(mb("OR7", "mATX", "DDR5", 2, 1, 4, 125), Box=MATX), {"Form": "mATX", "Style": 0}),
    ("halden-a5", "Mast A5", "ATX, OR7, DDR5, Wi-Fi", 23900, "D98A2B", 2, mb("OR7", "ATX", "DDR5", 4, 2, 4, 180), {"Form": "ATX", "Style": 1}),
    ("halden-ai", "Skiff A5i", "Mini-ITX, OR7, Wi-Fi", 27500, "C0563A", 5, dict(mb("OR7", "ITX", "DDR5", 2, 2, 2, 170), Box=ITX), {"Form": "ITX", "Style": 1}),
    ("halden-a9", "Flagship A9", "ATX, OR7, overclocking", 49100, "A23B2A", 8, mb("OR7", "ATX", "DDR5", 4, 4, 6, 280), {"Form": "ATX", "Style": 2}),
])
# --- memory and storage
ram = lambda mem, gb, sticks, mhz: dict(Mem=mem, SizeGb=gb, Sticks=sticks, Speed=mhz)
add("ram", "Nyvane", [
    ("nyvane-8", "Pace 8 GB", "2 x 4 GB DDR4-3200", 3850, "D8A29A", 1, ram("DDR4", 8, 2, 3200), {"Style": 0}),
    ("nyvane-16d4", "Pace 16 GB", "2 x 8 GB DDR4-3200", 5900, "D6857A", 1, ram("DDR4", 16, 2, 3200), {"Style": 0}),
    ("nyvane-16", "Pace 16 GB D5", "2 x 8 GB DDR5-5600", 7700, "D65A4A", 1, ram("DDR5", 16, 2, 5600), {"Style": 1}),
    ("nyvane-32", "Pace 32 GB", "2 x 16 GB DDR5-6000", 13100, "D65A4A", 2, ram("DDR5", 32, 2, 6000), {"Style": 1}),
    ("nyvane-64", "Pace 64 GB", "2 x 32 GB DDR5-6000", 23900, "8E5BC0", 5, ram("DDR5", 64, 2, 6000), {"Style": 1}),
    ("nyvane-32g", "Prism 32 GB", "2 x 16 GB DDR5-7200, RGB", 19100, "B23BD0", 4, ram("DDR5", 32, 2, 7200), {"Style": 2}),
])
sd = lambda kind, gb, mb_s: dict(Kind=kind, SizeGb=gb, Speed=mb_s)
SATA = (12, 13, 3)
add("ssd", "Brackwell", [
    ("brackwell-500", "Drift 500 GB", "M.2 NVMe solid state drive", 5400, "7CC08E", 1, sd("M2", 500, 3500), {"Kind": "M2", "Sink": 0}),
    ("brackwell-1t", "Drift 1 TB", "M.2 NVMe solid state drive", 9500, "3FA35B", 1, sd("M2", 1000, 5000), {"Kind": "M2", "Sink": 0}),
    ("brackwell-2t", "Drift 2 TB", "M.2 NVMe solid state drive", 16700, "2F8FB5", 3, sd("M2", 2000, 7000), {"Kind": "M2", "Sink": 0}),
    ("brackwell-4t", "Drift Pro 4 TB", "M.2 NVMe with heatsink", 34700, "22527F", 6, sd("M2", 4000, 12000), {"Kind": "M2", "Sink": 1}),
    ("brackwell-s500", "Harbour 500 GB", "2.5 inch SATA drive", 4700, "9AB87C", 1, dict(sd("SATA", 500, 550), Box=SATA), {"Kind": "SATA"}),
    ("brackwell-s2t", "Harbour 2 TB", "2.5 inch SATA drive", 14300, "6E9A48", 3, dict(sd("SATA", 2000, 550), Box=SATA), {"Kind": "SATA"}),
])
add("hdd", "Brackwell", [
    ("brackwell-h1", "Anchor 1 TB", "3.5 inch hard drive", 5200, "7A97A8", 1, sd("SATA", 1000, 160), {}),
    ("brackwell-h2", "Anchor 2 TB", "3.5 inch hard drive", 7100, "4A6E86", 1, sd("SATA", 2000, 180), {}),
    ("brackwell-h4", "Anchor 4 TB", "3.5 inch hard drive", 11500, "3C5F78", 2, sd("SATA", 4000, 190), {}),
    ("brackwell-h8", "Anchor 8 TB", "3.5 inch hard drive", 20300, "2E4B60", 4, sd("SATA", 8000, 220), {}),
    ("brackwell-h16", "Anchor Pro 16 TB", "3.5 inch hard drive, helium filled", 38900, "1D3344", 6, sd("SATA", 16000, 270), {"Sealed": 1}),
])
# --- power, cases, cooling
psu = lambda w, eff, mod: dict(Watts=w, Efficiency=eff, Modular=mod)
add("psu", "Halden", [
    ("halden-450", "Keel 450 W", "Bronze power supply", 5400, "C7A27A", 1, psu(450, 82, False), {}),
    ("halden-600", "Keel 600 W", "Bronze power supply", 7800, "D9A65F", 1, psu(600, 85, False), {}),
    ("halden-750", "Keel 750 W", "Gold, modular", 11900, "D98A2B", 2, psu(750, 90, True), {}),
    ("halden-1000", "Keel 1000 W", "Platinum, modular", 21500, "B4631A", 6, psu(1000, 92, True), {}),
    ("halden-1300", "Keel 1300 W", "Titanium, modular", 38300, "7F3D10", 8, psu(1300, 94, True), {}),
])
case = lambda forms, gpu_mm, cool_mm, rad, fans: dict(Forms=forms, GpuMaxMm=gpu_mm, CoolerMaxMm=cool_mm, RadMm=rad, Fans=fans)
add("case", "Pellory", [
    ("pellory-one", "Hutch One", "Compact micro-ATX case", 5900, "6D7B86", 1, dict(case(["mATX", "ITX"], 290, 158, 120, 1), Box=(24, 44, 42)), {"Style": 0, "Color": "black", "Size": [210, 400, 380]}),
    ("pellory-flow", "Hutch Flow", "Mesh front ATX case", 10700, "38A3A5", 1, case(["ATX", "mATX", "ITX"], 360, 168, 280, 2), {"Style": 1, "Color": "black", "Size": [220, 460, 440]}),
    ("pellory-floww", "Hutch Flow White", "Mesh front ATX case, white", 11400, "9BD0CF", 2, case(["ATX", "mATX", "ITX"], 360, 168, 280, 2), {"Style": 1, "Color": "white", "Size": [220, 460, 440]}),
    ("pellory-view", "Gallery", "Panoramic glass ATX case", 19100, "7B5CC0", 4, case(["ATX", "mATX", "ITX"], 400, 165, 360, 3), {"Style": 2, "Color": "black", "Size": [270, 450, 450]}),
    ("pellory-vieww", "Gallery White", "Panoramic glass ATX case, white", 20300, "C0A8EA", 5, case(["ATX", "mATX", "ITX"], 400, 165, 360, 3), {"Style": 2, "Color": "white", "Size": [270, 450, 450]}),
    ("pellory-monolith", "Monolith", "Silent full tower", 26300, "30363C", 7, dict(case(["ATX", "mATX", "ITX"], 440, 185, 420, 4), Box=(28, 53, 52)), {"Style": 3, "Color": "black", "Size": [240, 500, 480]}),
])
cool = lambda kind, w, h, rad: dict(Kind=kind, CoolWatts=w, HeightMm=h, RadMm=rad)
add("cooler", "Frostholm", [
    ("frostholm-low", "Rime Low", "Low-profile air cooler", 3000, "9CC7E0", 1, dict(cool("Air", 95, 65, 0), Box=(14, 14, 10)), {"Kind": "low"}),
    ("frostholm-t1", "Rime Tower", "120 mm tower cooler", 4700, "5DA9D6", 1, cool("Air", 160, 155, 0), {"Kind": "tower"}),
    ("frostholm-t2", "Rime Twin", "Dual tower, two fans", 10700, "2F7FB5", 4, dict(cool("Air", 240, 165, 0), Box=(20, 21, 17)), {"Kind": "twin"}),
    ("frostholm-l24", "Glacier 240", "240 mm liquid cooler", 14300, "2466C0", 4, dict(cool("AIO", 260, 0, 240), Box=(38, 22, 14), Pack=3), {"Kind": "aio240"}),
    ("frostholm-l36", "Glacier 360", "360 mm liquid cooler", 21500, "1B3F96", 6, dict(cool("AIO", 340, 0, 360), Box=(46, 24, 14), Pack=3), {"Kind": "aio360"}),
])
add("fan", "Frostholm", [
    ("frostholm-f1", "Breeze 120", "120 mm case fan", 1680, "7CB7D8", 1, dict(SizeMm=120), {"Rgb": 0}),
    ("frostholm-f2", "Breeze RGB", "120 mm RGB fan", 2300, "C2459A", 2, dict(SizeMm=120), {"Rgb": 1}),
    ("frostholm-f5", "Hush 120", "Very quiet 120 mm fan", 3700, "3F8E8C", 4, dict(SizeMm=120), {"Rgb": 0, "Blades": 7, "Tint": 1}),
    ("frostholm-f3", "Breeze RGB x3", "Three 120 mm RGB fans", 5900, "B23BD0", 3, dict(SizeMm=120, Count=3, Box=(16, 18, 14), Pack=6), {"Rgb": 1}),
])
add("paste", "Frostholm", [
    ("frostholm-p1", "Contact 4 g", "Thermal paste", 960, "8AA0AA", 1, dict(Uses=8), {}),
])
# --- displays and peripherals
mon = lambda inch, res, hz, perf: dict(Inches=inch, Res=res, Hz=hz, Perf=perf)
add("monitor", "Lumeric", [
    ("lumeric-24", "Plane 24", "24 inch, 1080p, 100 Hz", 13100, "6BA4C8", 1, mon(24, "1080p", 100, 40), {"Inches": 24, "Style": 0}),
    ("lumeric-24g", "Plane 24 G", "24 inch, 1080p, 180 Hz", 19100, "3E86B8", 2, mon(24, "1080p", 180, 65), {"Inches": 24, "Style": 1}),
    ("lumeric-27g", "Plane 27 G", "27 inch, 1440p, 180 Hz", 32300, "2B6CA3", 3, dict(mon(27, "1440p", 180, 90), Box=(69, 40, 15)), {"Inches": 27, "Style": 1}),
    ("lumeric-27u", "Studio 27", "27 inch, 4K, colour accurate", 54000, "8A8F96", 5, dict(mon(27, "4K", 60, 120), Box=(69, 40, 15)), {"Inches": 27, "Style": 2}),
    ("lumeric-34", "Arc 34", "34 inch ultrawide, 165 Hz", 66000, "E0672B", 6, dict(mon(34, "UW1440p", 165, 135), Box=(88, 40, 17), Pack=1), {"Inches": 34, "Style": 1}),
])
q = lambda perf, **k: dict(Perf=perf, **k)
add("keyboard", "Quillon", [
    ("quillon-k1", "Note K1", "Quiet membrane keyboard", 2300, "9AA5AE", 1, q(25), {"Layout": "full", "Style": 0}),
    ("quillon-k5", "Stride K5", "Mechanical keyboard", 8300, "D9466F", 2, q(60), {"Layout": "full", "Style": 1}),
    ("quillon-k7", "Stride K7 TKL", "Mechanical, RGB, compact", 11900, "B23BD0", 3, dict(q(80), Box=(39, 16, 5)), {"Layout": "tkl", "Style": 1}),
    ("quillon-k9", "Atelier 65", "Aluminium custom keyboard", 22700, "C8A46A", 6, dict(q(115), Box=(34, 16, 6)), {"Layout": "65", "Style": 2}),
])
add("mouse", "Quillon", [
    ("quillon-m1", "Note M1", "Office mouse", 1440, "9AA5AE", 1, q(22), {"Style": 0}),
    ("quillon-m5", "Stride M5", "Gaming mouse, 12K sensor", 4700, "D9466F", 1, q(60), {"Style": 1}),
    ("quillon-m7", "Stride M7 Air", "58 g wireless gaming mouse", 10700, "8A46D9", 4, q(95), {"Style": 1}),
    ("quillon-m8", "Contour", "Ergonomic wireless mouse", 8300, "4F6E86", 3, q(75), {"Style": 2}),
])
add("mousepad", "Quillon", [
    ("quillon-p1", "Field M", "Cloth mouse pad", 1440, "56616B", 1, q(30), {"Size": 0}),
    ("quillon-p3", "Field XL", "Desk-size mouse pad", 3500, "D9466F", 2, dict(q(60), Box=(42, 9, 9), Pack=8), {"Size": 1}),
    ("quillon-p5", "Field Glow", "Firm mouse pad with a lit edge", 5900, "8A46D9", 4, dict(q(85), Box=(40, 30, 4), Pack=8), {"Make": "glowpad", "Tilt": 38}),
])
add("headset", "Sondry", [
    ("sondry-h1", "Call H1", "Stereo headset", 2900, "8FA3B0", 1, q(25), {"Style": 0}),
    ("sondry-h5", "Echo H5", "Gaming headset, surround", 8300, "E0672B", 2, q(62), {"Style": 1}),
    ("sondry-h7", "Echo H7 Wireless", "Wireless gaming headset", 16700, "C04A18", 5, q(95), {"Style": 1}),
])
add("speaker", "Sondry", [
    ("sondry-s1", "Dot S1", "USB speakers, 6 W", 1900, "4F9FB0", 1, dict(q(22), Box=(20, 13, 12), Pack=8), {"Make": "dots"}),
    ("sondry-s2", "Pair S2", "2.0 desktop speakers", 5400, "B58A5A", 2, q(50), {"Make": "pair"}),
    ("sondry-s3", "Bar S3", "Sound bar for the desk, 30 W", 7900, "3D7A6A", 3, dict(q(62), Box=(52, 12, 11), Pack=4), {"Make": "bar", "Yaw": -24, "Tilt": 8}),
    ("sondry-s5", "Stage S5", "2.1 speakers with a bass box, 120 W", 13900, "A8402E", 4, dict(q(92), Box=(36, 32, 30), Pack=1), {"Make": "stage", "Yaw": -18}),
])
add("microphone", "Sondry", [
    ("sondry-m0", "Clip Mic", "Microphone for the collar, USB-C", 1650, "8A9A3F", 1, dict(q(22), Box=(11, 14, 5), Pack=12), {"Make": "clip", "Tilt": 38, "Yaw": -16}),
    ("sondry-m1", "Studio USB", "Condenser USB microphone", 10700, "D9A02B", 3, q(80), {}),
    ("sondry-m3", "Studio Arm", "Broadcast microphone on a sprung arm", 18900, "B5522B", 5, dict(q(112), Box=(40, 18, 16), Pack=2), {"Make": "arm", "Yaw": -10}),
])
add("webcam", "Sondry", [
    ("sondry-w0", "Glance 720", "HD webcam", 2700, "9AA77F", 1, dict(q(25), Box=(11, 11, 8), Pack=10), {"Make": "cam"}),
    ("sondry-w1", "Glance 1080", "Full HD webcam", 5900, "7C9A5A", 2, q(50), {}),
    ("sondry-w4", "Glance 4K", "4K webcam with a ring light", 14900, "566FA8", 4, dict(q(98), Box=(14, 16, 11), Pack=6), {"Make": "campro", "Yaw": -26}),
])
add("controller", "Quillon", [
    ("quillon-c0", "Grip Wired", "Game controller with a cable", 2900, "2F9E8F", 1, q(28), {"Style": 2}),
    ("quillon-c1", "Grip Pad", "Wireless game controller", 6500, "2B6CA3", 2, q(60), {}),
    ("quillon-j1", "Vector Stick", "Flight stick with throttle", 12500, "D07A2B", 4, dict(q(95), Box=(25, 29, 24), Pack=2), {"Make": "stick", "Tilt": 10, "Yaw": -34}),
    ("quillon-w1", "Apex Wheel", "Racing wheel with three pedals", 32900, "C8342E", 5, dict(q(145), Box=(48, 36, 34), Pack=1), {"Make": "wheel", "Tilt": 8, "Yaw": -22}),
])
# --- networking and accessories
add("networking", "Meridex", [
    ("meridex-r5", "Relay R5", "Wi-Fi 6 router", 9500, "48A07A", 2, q(55), {"Kind": "router"}),
    ("meridex-r9", "Relay R9", "Wi-Fi 7 router", 26300, "2B7F5E", 6, dict(q(110), Box=(34, 26, 10), Pack=4), {"Kind": "router"}),
    ("meridex-w1", "Link USB", "USB Wi-Fi adapter", 2300, "8CC4A8", 1, dict(q(25), Box=(11, 16, 4), Pack=16), {"Kind": "usb"}),
    ("meridex-s8", "Switch 8", "8-port gigabit switch", 3500, "5F9E86", 3, dict(q(40), Box=(20, 14, 5), Pack=8), {"Kind": "switch"}),
])
add("ups", "Halden", [
    ("halden-u5", "Ballast 500", "Battery backup, 500 VA", 7200, "B08A3C", 2, dict(q(38), Box=(25, 15, 34), Pack=2), {"Make": "flat", "Tilt": 24, "Yaw": -24}),
    ("halden-u7", "Ballast 700", "Battery backup, 700 VA", 11900, "6E6A62", 4, q(60), {}),
    ("halden-u12", "Ballast 1200", "Battery backup with display, 1200 VA", 21900, "4A8A9A", 5, dict(q(105), Box=(24, 40, 44), Pack=1), {"Make": "tower"}),
])
add("cable", "Oakline", [
    ("oakline-hdmi", "HDMI 2 m", "Ultra high speed HDMI cable", 1440, "C46A3A", 1, q(30), {"Kind": "hdmi"}),
    ("oakline-dp", "DisplayPort 2 m", "DisplayPort cable", 1680, "A85A8A", 1, q(30), {"Kind": "dp"}),
    ("oakline-usbc", "USB-C 1 m", "100 W charging cable", 1320, "5A8AA8", 1, q(30), {"Kind": "usbc"}),
    ("oakline-eth", "Ethernet 5 m", "Cat 6 network cable", 1200, "4A9A6A", 1, q(30), {"Kind": "eth"}),
])
add("adapter", "Oakline", [
    ("oakline-dongle", "USB-C to HDMI", "4K screen on a USB-C port", 1900, "3F8FA8", 1, dict(q(28), Box=(9, 15, 4), Pack=16), {"Make": "dongle", "Tilt": 40}),
    ("oakline-hub", "USB-C Hub 6-in-1", "HDMI, USB, card reader", 4700, "6A7AC0", 2, q(50), {}),
    ("oakline-dock", "Dock 11-in-1", "Two screens, network, 100 W charging", 14500, "4F5DB5", 5, dict(q(95), Box=(26, 13, 11), Pack=6), {"Make": "dock", "Tilt": 24}),
])
add("accessory", "Oakline", [
    ("oakline-stick", "Memory stick 128 GB", "USB 3.2 flash drive", 1680, "E0B03A", 1, q(30), {"Kind": "stick"}),
    ("oakline-ext", "Pocket SSD 1 TB", "External USB-C drive", 10700, "D9702B", 3, q(70), {"Kind": "ext"}),
    ("oakline-air", "Clean Air", "Compressed air duster", 1080, "58B0D0", 1, q(30), {"Kind": "air"}),
    ("oakline-tools", "Builder Kit", "24-piece screwdriver set", 3250, "C03A3A", 1, dict(q(45), Box=(18, 14, 5), Pack=8), {"Kind": "tools"}),
    ("oakline-strip", "Power Strip 6", "Surge protection, two USB ports", 2200, "D0662E", 1, dict(q(34), Box=(44, 11, 9), Pack=8), {"Make": "strip", "Tilt": 34, "Yaw": -18}),
    ("oakline-stand", "Headset Stand", "Aluminium, with two USB ports", 2900, "7A5CC0", 2, dict(q(42), Box=(17, 30, 16), Pack=4), {"Make": "stand", "Yaw": -30}),
    ("oakline-arm", "Monitor Arm", "Gas spring, up to 9 kg", 6900, "2F8F7F", 3, dict(q(60), Box=(44, 26, 13), Pack=3), {"Make": "screenarm", "Yaw": -14}),
])
# --- complete computers
lap = lambda perf, ram_gb, ssd, inch: dict(Perf=perf, SizeGb=ram_gb, Ssd=ssd, Inches=inch)
add("laptop", "Lumeric", [
    ("lumeric-l1", "Folio 14", "14 inch, 8 GB, 256 GB", 47900, "7F8C99", 2, lap(45, 8, 256, 14), {"Style": 0}),
    ("lumeric-l5", "Folio 15 Pro", "15 inch, 16 GB, 1 TB", 102000, "4C5F73", 4, lap(85, 16, 1000, 15), {"Style": 0}),
])
add("laptop", "Tesselax", [("tesselax-l9", "Blade 16", "16 inch gaming laptop", 192000, "18A999", 7, dict(lap(130, 32, 1000, 16), Pack=2), {"Style": 1})])
# --- spare parts for laptops
mob = lambda kind, box, pack, **k: dict(Kind=kind, Box=box, Pack=pack, **k)
add("mobile", "Nyvane", [
    ("nyvane-8", "Pocket 8 GB", "Laptop memory, 8 GB DDR5", 4100, "8FC7B0", 1, mob("SODIMM", (13, 11, 3), 12, Mem="DDR5", SizeGb=8, Sticks=1, Speed=5600), {"Kind": "sodimm"}),
    ("nyvane-16", "Pocket 16 GB", "Laptop memory, 2 x 8 GB", 7450, "4FA88A", 1, mob("SODIMM", (13, 11, 3), 12, Mem="DDR5", SizeGb=16, Sticks=2, Speed=5600), {"Kind": "sodimm"}),
    ("nyvane-32", "Pocket 32 GB", "Laptop memory, 2 x 16 GB", 13100, "2F7F66", 3, mob("SODIMM", (13, 11, 3), 12, Mem="DDR5", SizeGb=32, Sticks=2, Speed=5600), {"Kind": "sodimm"}),
])
add("mobile", "Halden", [("halden-cell", "Cell 60", "Laptop battery, 60 Wh", 5900, "D98A2B", 1, mob("BATTERY", (30, 13, 4), 8), {"Kind": "battery"})])
add("mobile", "Lumeric", [("lumeric-pane", "Pane", "Laptop screen, 14 to 16 inch", 10700, "3E86B8", 1, mob("PANEL", (42, 29, 4), 4, Inches=15), {"Kind": "panel"})])
add("mobile", "Quillon", [("quillon-deck", "Note Deck", "Laptop keyboard", 4200, "9AA5AE", 1, mob("KEYS", (38, 16, 4), 6), {"Kind": "keys"})])
add("mobile", "Frostholm", [("frostholm-slim", "Rime Slim", "Laptop fan with heat pipe", 3500, "5DA9D6", 1, mob("FAN", (24, 15, 4), 8, CoolWatts=75), {"Kind": "slim"})])
add("desktop", "Pellory", [
    ("pellory-d1", "Hutch Office PC", "6 cores, 16 GB, 500 GB", 66000, "6D7B86", 2, dict(Perf=50, SizeGb=16, Ssd=500), {"Style": 0}),
])

# --- chairs
add("chair", "Pellory", [
    ("pellory-p1", "Perch Mesh", "Office chair with a mesh back", 15500, "6D7B86", 2, q(35), {"Style": 0}),
    ("pellory-p5", "Perch Sport", "Gaming chair, reclines to 155 degrees", 26300, "D9466F", 3, q(70), {"Style": 1}),
    ("pellory-p9", "Perch Command", "Gaming chair, cold foam, wide seat", 45500, "38A3A5", 5, q(110), {"Style": 2}),
])
# --- new models: they come out one after another while the game goes on, each a step ahead of an older one
new = lambda day, old, spec: dict(spec, Launch=day, **({"Replaces": old} if old else {}))
add("gpu", "Orrin", [("orrin-s6", "Slate 6", "10 GB graphics card", 35900, "3F86E8", 2, new(6, "gpu-orrin-s5", gpu(92, 10, 155, 245, 1, 2)), {"Fans": 2, "Gen": 2})])
add("headset", "Sondry", [("sondry-h9", "Echo H9", "Wireless headset that cancels noise", 22700, "C04A18", 4, new(9, "headset-sondry-h7", q(125)), {"Style": 2})])
add("cpu", "Corvane", [("corvane-c5p", "Cadence 5 Plus", "12 cores for gaming", 28700, "2F9BE0", 2, new(12, "cpu-corvane-c5", cpu("CV5", 12, 122, 95, True)), {"Lid": 0})])
add("gpu", "Tesselax", [("tesselax-tx160", "TX-160", "16 GB graphics card", 43100, "22C3AA", 3, new(17, "gpu-tesselax-tx60", gpu(112, 16, 165, 250, 1, 2)), {"Fans": 2, "Gen": 2})])
add("controller", "Quillon", [("quillon-c2", "Grip Pad 2", "Game controller with back buttons", 8300, "E0672B", 2, new(20, "controller-quillon-c1", q(85)), {"Style": 1})])
add("ssd", "Brackwell", [("brackwell-g2t", "Gale 2 TB", "M.2 drive, twice as fast", 20300, "3FA3D9", 3, new(23, "ssd-brackwell-2t", sd("M2", 2000, 14000)), {"Kind": "M2", "Sink": 1})])
add("mouse", "Quillon", [("quillon-m9", "Stride M9 Air", "45 g wireless gaming mouse", 13100, "22B8A0", 4, new(27, "mouse-quillon-m7", q(125)), {"Style": 1})])
add("gpu", "Orrin", [("orrin-s8", "Slate 8 XT", "16 GB graphics card", 63500, "2B62D9", 4, new(31, "gpu-orrin-s7", gpu(142, 16, 245, 290, 2, 2)), {"Fans": 3, "Gen": 2})])
add("cpu", "Orrin", [("orrin-a10", "Anvil 10 X", "10 cores, stacked cache", 55000, "C4371A", 5, new(35, "cpu-orrin-a8", cpu("OR7", 10, 182, 125, True)), {"Lid": 1})])
add("monitor", "Lumeric", [("lumeric-32o", "Studio 32 OLED", "32 inch, 4K, 240 Hz", 108000, "B58A2B", 6, new(39, "monitor-lumeric-27u", dict(mon(32, "4K", 240, 175), Box=(80, 44, 16), Pack=1)), {"Inches": 32, "Style": 2})])
add("gpu", "Tesselax", [("tesselax-tx180", "TX-180", "24 GB graphics card", 117500, "E8B23A", 6, new(43, "gpu-tesselax-tx80", gpu(205, 24, 320, 310, 2, 3)), {"Fans": 3, "Gen": 2})])
add("keyboard", "Quillon", [("quillon-k8", "Stride K8 Mag", "Magnetic switches, instant trigger", 15500, "5B6CF0", 3, new(47, "keyboard-quillon-k7", dict(q(105), Box=(39, 16, 5))), {"Layout": "tkl", "Style": 1})])
add("cpu", "Corvane", [("corvane-c10", "Cadence 10", "28 cores, unlocked", 75500, "16307F", 7, new(52, "cpu-corvane-c9", cpu("CV5", 28, 214, 230, True)), {"Lid": 0})])
add("gpu", "Tesselax", [("tesselax-tx190", "TX-190", "32 GB graphics card", 204000, "F0C24A", 8, new(58, "gpu-tesselax-tx90", gpu(262, 32, 450, 340, 3, 3)), {"Fans": 3, "Gen": 2})])

ids = [p["Id"] for p in OUT]
assert len(ids) == len(set(ids)), "duplicate id"
if __name__ == "__main__":
    with open(os.path.join(ROOT, "Game", "Data", "products.json"), "w", encoding="utf8", newline="\n") as f:
        f.write("[\n" + ",\n".join("  " + json.dumps(p, ensure_ascii=False) for p in OUT) + "\n]\n")
    from collections import Counter
    c = Counter(p["Category"] for p in OUT)
    print(len(OUT), "products in", len(c), "categories:", dict(c))
