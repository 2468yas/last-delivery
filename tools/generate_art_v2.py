# Yasin's art pass (v2) for Last Delivery.
# Redraws the Bellrum sprites with more detail and adds 7 memory stages per house:
#   faded3, faded2, faded1, normal, vivid1, vivid2, vivid3   (house score -3 ... +3)
# Outputs (same names/sizes as generate_sprites.py, so nothing in the scenes has to move):
#   Art/Bellrum:            house_<id>_<vivid|normal|faded>[_back].png  (editor scene build)
#                           corner_slice, player, tree, lamppost, mailbox, pond, car, pizza_box
#   Resources/Art/Houses:   house_<id>_<stage>[_back].png  (HouseVisual loads these at runtime)
#   Resources/Art:          shade, wisp, doorkeeper, memory_shard, tip_coin, static_bolt, bell_ring, car, pizza_box
# Run from the repo root:  python tools/generate_art_v2.py
import colorsys, os, random, sys
from PIL import Image, ImageDraw

OUT = sys.argv[1] if len(sys.argv) > 1 else "LastDelivery/Assets/Art/Bellrum"
RES_OUT = sys.argv[2] if len(sys.argv) > 2 else "LastDelivery/Assets/Resources/Art"
STAGE_OUT = os.path.join(RES_OUT, "Houses")
for p in (OUT, RES_OUT, STAGE_OUT): os.makedirs(p, exist_ok=True)

INK = (30, 24, 36, 255)
CLEAR = (0, 0, 0, 0)
GREY = (150, 150, 158)

def rgba(c, a=255): return (int(c[0]), int(c[1]), int(c[2]), a)

def hsv(c, sat=1.0, val=1.0):
    h, s, v = colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)
    r, g, b = colorsys.hsv_to_rgb(h, min(1, s * sat), min(1, v * val))
    return (int(r * 255), int(g * 255), int(b * 255))

def mix(a, b, t): return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(3))

def darker(c, k=0.78): return hsv(c, 1.0, k)
def lighter(c, k=1.15): return hsv(c, 0.9, k)

STAGES = [("faded3", -3), ("faded2", -2), ("faded1", -1), ("normal", 0), ("vivid1", 1), ("vivid2", 2), ("vivid3", 3)]
LEGACY = {"faded": -2, "normal": 0, "vivid": 2}

# ---------------- houses (64x56) ----------------
W, H = 64, 56
HOUSES = {
    "nate_1_elm":      dict(wall=(240, 200, 90),  roof=(170, 60, 50),  prop="hoop"),
    "june_14_elm":     dict(wall=(80, 205, 195),  roof=(40, 40, 150),  prop="garden"),
    "dana_7_elm":      dict(wall=(250, 160, 110), roof=(110, 60, 120), prop="scooter"),
    "parks_22_elm":    dict(wall=(150, 210, 110), roof=(160, 70, 60),  prop="bikes"),
    "theo_5_willow":   dict(wall=(240, 140, 190), roof=(60, 50, 110),  prop="posters"),
    "kessler_9_river": dict(wall=(150, 165, 230), roof=(70, 60, 70),   prop="nosolicit"),
    "rourke_3_river":  dict(wall=(210, 190, 160), roof=(120, 80, 60),  prop="forrent"),
    "home_12_mill":    dict(wall=(190, 180, 220), roof=(80, 70, 100),  prop="cactus"),
}

def stage_color(c, s):
    """vivid stages get more saturated and brighter, faded stages drift to grey"""
    if s > 0: return hsv(c, 1 + 0.13 * s, 1 + 0.035 * s)
    if s < 0: return mix(c, GREY, [0, 0.3, 0.55, 0.8][-s])
    return c

def draw_house(hid, info, s, back=False):
    rnd = random.Random(sum(map(ord, hid)) * 100 + s * 31 + (7 if back else 0))
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    C = lambda c: rgba(stage_color(c, s))
    wall, roof = info["wall"], info["roof"]
    door = (110, 62, 34)

    # --- chimney (behind the roof) ---
    d.rectangle([12, 0, 18, 8], fill=C(darker(roof, 0.7)), outline=INK)
    d.line([(12, 1), (18, 1)], fill=C(lighter(roof, 1.3)))

    # --- roof with shingle rows ---
    d.polygon([(2, 14), (10, 3), (54, 3), (62, 14)], fill=C(roof), outline=INK)
    for y in (6, 9, 12):
        x0 = 2 + int((14 - y) * 8 / 11) + 1
        d.line([(x0, y), (63 - x0, y)], fill=C(darker(roof, 0.82)))
        for x in range(x0 + (y % 2) * 2, 63 - x0, 4):
            d.point((x, y - 1), fill=C(darker(roof, 0.88)))
    d.line([(11, 4), (53, 4)], fill=C(lighter(roof, 1.25)))     # ridge highlight

    # --- walls: siding, trim, foundation ---
    d.rectangle([4, 14, 59, 55], fill=C(wall), outline=INK)
    for y in range(18, 52, 4):
        d.line([(5, y), (58, y)], fill=C(darker(wall, 0.92)))
    d.line([(5, 15), (58, 15)], fill=C(darker(wall, 0.72)))     # eave shadow
    d.rectangle([5, 52, 58, 54], fill=C((120, 110, 105)))       # foundation
    d.line([(5, 52), (58, 52)], fill=C((95, 88, 84)))

    # --- windows with frames, shutters and sills ---
    lit = s >= 1
    for x in (9, 42):
        d.rectangle([x - 3, 20, x - 1, 32], fill=C(darker(roof, 0.85)), outline=INK)    # shutters
        d.rectangle([x + 14, 20, x + 16, 32], fill=C(darker(roof, 0.85)), outline=INK)
        glass = (255, 210, 110) if lit else (180, 215, 240) if s >= -1 else (95, 100, 110)
        if s == 3: glass = (255, 225, 140)
        d.rectangle([x, 20, x + 13, 32], fill=rgba(stage_color((245, 245, 240), min(s, 0))), outline=INK)
        d.rectangle([x + 1, 21, x + 12, 31], fill=rgba(glass if s >= 0 else stage_color(glass, s)))
        d.line([(x + 6, 21), (x + 6, 31)], fill=rgba(stage_color((245, 245, 240), min(s, 0))))
        d.line([(x + 1, 26), (x + 12, 26)], fill=rgba(stage_color((245, 245, 240), min(s, 0))))
        if s >= 0: d.point((x + 2, 22), fill=(255, 255, 255, 255))                     # glint
        if lit:                                                                          # curtains
            d.rectangle([x + 1, 21, x + 2, 31], fill=(220, 70, 100, 255))
            d.rectangle([x + 11, 21, x + 12, 31], fill=(220, 70, 100, 255))
        d.rectangle([x - 1, 33, x + 14, 34], fill=C((235, 230, 220)), outline=INK)     # sill
        if s >= 2:                                                                       # flower box
            d.rectangle([x, 35, x + 13, 37], fill=C((150, 90, 50)), outline=INK)
            for fx in range(x + 1, x + 13, 2):
                d.point((fx, 34 if fx % 4 else 33), fill=[(255, 90, 160, 255), (255, 220, 60, 255), (255, 255, 255, 255)][fx % 3])
                d.point((fx, 35), fill=(60, 150, 60, 255))

    # --- door / back door ---
    if not back:
        d.rectangle([26, 35, 38, 55], fill=C(lighter(wall, 1.1)), outline=INK)         # frame
        d.rectangle([28, 37, 36, 55], fill=C(door), outline=INK)
        d.rectangle([29, 39, 35, 44], fill=C(darker(door, 0.8)))
        d.rectangle([29, 47, 35, 53], fill=C(darker(door, 0.8)))
        d.point((35, 46), fill=(240, 210, 90, 255))
        d.rectangle([24, 54, 40, 55], fill=C((170, 170, 170)))                          # step
        # porch lamp
        lamp_on = s >= 1
        d.rectangle([40, 38, 41, 41], fill=(255, 230, 140, 255) if lamp_on else C((80, 80, 80)), outline=INK)
        if s >= 3:
            for px, py in ((42, 37), (39, 37), (42, 42), (39, 42)): d.point((px, py), fill=(255, 240, 170, 180))
    else:
        d.line([(4, 16), (59, 16)], fill=C(darker(roof, 0.7)))
        d.rectangle([29, 39, 35, 55], fill=C(door), outline=INK)
        d.rectangle([30, 41, 34, 45], fill=rgba((255, 210, 110) if lit else stage_color((180, 215, 240), min(s, 0))))
        d.rectangle([28, 54, 36, 55], fill=C((150, 150, 150)))
        d.rectangle([38, 47, 43, 55], fill=C((90, 110, 100)), outline=INK)             # trash can
        d.line([(38, 49), (43, 49)], fill=INK)
        d.line([(6, 40), (24, 40)], fill=C((90, 90, 90)))                               # clothesline
        for i, cx in enumerate((8, 14, 19)):
            d.rectangle([cx, 41, cx + 3, 45], fill=C([(220, 80, 80), (80, 140, 220), (240, 220, 90)][i]))

    draw_prop(d, info["prop"], s, C)

    # --- vivid extras ---
    if s >= 1:   # flowers along the front
        n = [0, 3, 6, 9][s]
        for i in range(n):
            fx = 6 + i * 2 if info["prop"] in ("hoop", "bikes", "forrent", "nosolicit", "scooter") and i < 5 else 42 + (i % 8) * 2
            fx = min(fx, 58)
            d.point((fx, 51), fill=[(255, 90, 160, 255), (255, 220, 60, 255), (255, 140, 60, 255)][i % 3])
            d.point((fx, 52), fill=(60, 150, 60, 255))
    if s >= 3:   # string lights under the eave + sparkles
        for x in range(6, 58, 3):
            y = 16 + (1 if (x // 3) % 2 else 0)
            d.point((x, y), fill=[(255, 230, 120, 255), (255, 120, 160, 255), (140, 220, 255, 255)][(x // 3) % 3])
        for _ in range(6):
            x, y = rnd.randint(2, 61), rnd.randint(4, 50)
            d.point((x, y), fill=(255, 250, 200, 255))

    # --- faded damage ---
    if s <= -1:
        d.line([(7, 19), (11, 27), (9, 33)], fill=rgba(stage_color((110, 110, 118), 0)))
    if s <= -2:
        d.line([(52, 34), (56, 42), (54, 49)], fill=(110, 110, 118, 255))
        d.polygon([(54, 3), (62, 14), (49, 14), (49, 7)], fill=CLEAR)                  # missing roof chunk
        d.line([(49, 7), (49, 14)], fill=INK)
        bx = 42                                                                          # boarded window
        for y in (22, 26, 30):
            d.line([(bx, y), (bx + 13, y - 2)], fill=(125, 105, 85, 255), width=2)
    if s <= -3:   # the memory dissolving: pixels fall away from the edges, everything goes see-through
        px = img.load()
        for y in range(H):
            for x in range(W):
                if px[x, y][3] == 0: continue
                edge = min(x, W - 1 - x, y)
                chance = 0.55 if edge < 3 else 0.25 if edge < 7 else 0.06
                if rnd.random() < chance: px[x, y] = CLEAR
                else:
                    r, g, b, a = px[x, y]
                    px[x, y] = (r, g, b, int(a * 0.82))
        d.polygon([(2, 14), (10, 3), (20, 3), (12, 14)], fill=CLEAR)
    return img

def draw_prop(d, prop, s, C):
    if prop == "garden":
        for i in range(4):
            gx = 6 + i * 5
            d.rectangle([gx, 46, gx + 3, 53], fill=C((40, 130, 40)), outline=C((25, 90, 30)))
            if s >= -1:
                d.point((gx + 1, 47), fill=C((230, 50, 40))); d.point((gx + 2, 50), fill=C((250, 140, 30)))
            if s >= 2: d.point((gx + 1, 52), fill=(230, 50, 40, 255))
        d.line([(5, 54), (24, 54)], fill=C((110, 75, 45)))
    elif prop == "bikes":
        for bx, col in ((44, (220, 40, 40)), (53, (40, 120, 230))):
            d.ellipse([bx, 49, bx + 4, 53], outline=C((40, 40, 40)))
            d.ellipse([bx + 5, 49, bx + 9, 53], outline=C((40, 40, 40)))
            d.line([(bx + 2, 51), (bx + 5, 47), (bx + 7, 51)], fill=C(col))
            d.line([(bx + 5, 47), (bx + 6, 45)], fill=C((40, 40, 40)))
    elif prop == "posters":
        for x, c in ((9, (250, 70, 70)), (42, (60, 60, 230))):
            d.rectangle([x + 2, 22, x + 11, 30], fill=C(c), outline=INK)
            d.line([(x + 3, 24), (x + 10, 24)], fill=C((250, 230, 80)))
            d.point((x + 6, 27), fill=C((255, 255, 255)))
    elif prop == "nosolicit":
        d.rectangle([43, 40, 57, 47], fill=C((250, 250, 245)), outline=INK)
        d.line([(45, 42), (55, 42)], fill=C((220, 30, 30)))
        d.line([(45, 45), (53, 45)], fill=C((60, 60, 60)))
    elif prop == "forrent":
        d.line([(51, 42), (51, 55)], fill=C((110, 80, 50)), width=2)
        d.rectangle([44, 40, 60, 48], fill=C((230, 40, 40)), outline=INK)
        d.rectangle([46, 42, 58, 46], fill=C((250, 250, 250)))
        d.line([(47, 44), (57, 44)], fill=C((60, 60, 60)))
    elif prop == "scooter":
        d.ellipse([6, 50, 11, 55], fill=INK); d.ellipse([16, 50, 21, 55], fill=INK)
        d.point((8, 52), fill=C((160, 160, 160))); d.point((18, 52), fill=C((160, 160, 160)))
        d.polygon([(8, 50), (19, 50), (17, 45), (11, 45)], fill=C((220, 40, 40)), outline=INK)
        d.line([(19, 50), (20, 42)], fill=INK)
        d.rectangle([12, 41, 17, 44], fill=C((240, 200, 60)), outline=INK)
    elif prop == "hoop":
        d.rectangle([48, 34, 58, 40], fill=C((250, 250, 250)), outline=INK)
        d.rectangle([51, 36, 55, 39], outline=C((220, 60, 40)))
        d.line([(50, 41), (56, 41)], fill=C((250, 120, 30)), width=2)
        d.line([(51, 42), (52, 46)], fill=C((230, 230, 230))); d.line([(55, 42), (54, 46)], fill=C((230, 230, 230)))
        d.ellipse([8, 49, 13, 54], fill=C((240, 120, 30)), outline=INK)
        d.line([(8, 51), (13, 51)], fill=INK)
    elif prop == "cactus":
        d.rectangle([14, 25, 17, 31], fill=C((60, 150, 70)))
        d.rectangle([12, 26, 13, 28], fill=C((60, 150, 70))); d.rectangle([18, 25, 19, 27], fill=C((60, 150, 70)))
        d.rectangle([13, 30, 18, 31], fill=C((180, 90, 50)))
        d.rectangle([22, 37, 24, 40], fill=(60, 60, 60, 255))   # porch light, always off

for hid, info in HOUSES.items():
    for back in (False, True):
        suf = "_back" if back else ""
        for name, s in STAGES:
            draw_house(hid, info, s, back).save(f"{STAGE_OUT}/house_{hid}_{name}{suf}.png")
        for name, s in LEGACY.items():
            draw_house(hid, info, s, back).save(f"{OUT}/house_{hid}_{name}{suf}.png")

# ---------------- mailbox (12x18) ----------------
img = Image.new("RGBA", (12, 18), CLEAR); d = ImageDraw.Draw(img)
d.rectangle([5, 8, 6, 17], fill=(110, 80, 50, 255)); d.point((5, 9), fill=(140, 105, 70, 255))
d.rounded_rectangle([1, 2, 10, 8], radius=2, fill=(70, 90, 160, 255), outline=INK)
d.line([(3, 3), (8, 3)], fill=(120, 140, 210, 255))
d.rectangle([9, 0, 10, 4], fill=(220, 40, 40, 255))
img.save(f"{OUT}/mailbox.png")

# ---------------- Corner Slice (80x60) ----------------
img = Image.new("RGBA", (80, 60), CLEAR); d = ImageDraw.Draw(img)
d.rectangle([3, 10, 76, 59], fill=(235, 225, 205, 255), outline=INK)
for y in range(20, 58, 3):                                                   # brick rows
    for x in range(4 + (y % 2) * 3, 76, 6):
        d.line([(x, y), (x + 4, y)], fill=(222, 208, 186, 255))
d.rectangle([0, 0, 79, 10], fill=(200, 50, 45, 255), outline=INK)
d.line([(1, 1), (78, 1)], fill=(235, 90, 80, 255))
for x in range(4, 76, 8):
    d.rectangle([x, 11, x + 3, 17], fill=(210, 40, 40, 255))
    d.rectangle([x + 4, 11, x + 7, 17], fill=(250, 250, 250, 255))
for x in range(4, 76, 4): d.point((x + 1, 18), fill=(200, 40, 40, 255) if (x // 4) % 2 == 0 else (240, 240, 240, 255))
d.line([(3, 17), (76, 17)], fill=INK)
d.polygon([(34, 2), (46, 2), (40, 9)], fill=(250, 200, 80, 255), outline=INK)
for px, py in ((38, 4), (42, 4), (40, 6)): d.point((px, py), fill=(200, 40, 30, 255))
for x0 in (8, 50):
    d.rectangle([x0, 22, x0 + 22, 40], fill=(180, 220, 240, 255), outline=INK)
    d.line([(x0 + 2, 24), (x0 + 6, 24)], fill=(235, 248, 255, 255))
    d.rectangle([x0 - 1, 41, x0 + 23, 42], fill=(200, 190, 170, 255), outline=INK)
d.rectangle([52, 25, 70, 29], fill=(30, 30, 40, 255))
for x in range(54, 69, 2): d.point((x, 27), fill=(255, 90, 170, 255))
d.ellipse([13, 29, 25, 38], fill=(240, 190, 80, 255), outline=INK)
for px, py in ((16, 32), (20, 34), (22, 31)): d.point((px, py), fill=(200, 40, 30, 255))
d.rectangle([35, 34, 45, 59], fill=(110, 62, 34, 255), outline=INK)
d.rectangle([37, 36, 43, 44], fill=(180, 220, 240, 255))
d.point((43, 48), fill=(240, 210, 90, 255))
d.rectangle([33, 58, 47, 59], fill=(160, 160, 160, 255))
d.rectangle([60, 46, 72, 56], fill=(60, 60, 60, 255), outline=INK)           # chalkboard menu
d.line([(62, 49), (70, 49)], fill=(240, 240, 240, 255)); d.line([(62, 52), (68, 52)], fill=(240, 240, 240, 255))
img.save(f"{OUT}/corner_slice.png")

# ---------------- player (16x32) ----------------
img = Image.new("RGBA", (16, 32), CLEAR); d = ImageDraw.Draw(img)
red, red_d, skin = (200, 40, 40, 255), (150, 28, 32, 255), (232, 180, 140, 255)
d.rectangle([4, 2, 11, 5], fill=red); d.line([(5, 2), (10, 2)], fill=(230, 80, 70, 255))
d.rectangle([10, 5, 14, 6], fill=red_d)
d.rectangle([5, 6, 10, 12], fill=skin); d.line([(5, 11), (10, 11)], fill=(210, 150, 115, 255))
d.point((9, 8), fill=INK); d.point((8, 10), fill=(200, 110, 100, 255))
d.rectangle([3, 6, 4, 14], fill=(90, 50, 30, 255)); d.point((3, 15), fill=(90, 50, 30, 255))
d.rectangle([3, 13, 12, 23], fill=red); d.line([(3, 23), (12, 23)], fill=red_d); d.line([(3, 13), (3, 23)], fill=red_d)
d.rectangle([6, 15, 9, 16], fill=(250, 250, 250, 255))
d.rectangle([12, 15, 14, 18], fill=skin)
d.rectangle([4, 24, 6, 30], fill=(40, 40, 60, 255)); d.rectangle([9, 24, 11, 30], fill=(40, 40, 60, 255))
d.line([(4, 24), (11, 24)], fill=(30, 30, 45, 255))
d.rectangle([3, 30, 7, 31], fill=(20, 20, 20, 255)); d.rectangle([8, 30, 12, 31], fill=(20, 20, 20, 255))
d.point((4, 30), fill=(250, 250, 250, 255)); d.point((9, 30), fill=(250, 250, 250, 255))
img.save(f"{OUT}/player.png")

# ---------------- props ----------------
def pizza_box():
    img = Image.new("RGBA", (16, 5), CLEAR); d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 15, 4], fill=(214, 170, 110, 255), outline=(150, 110, 70, 255))
    d.line([(1, 1), (14, 1)], fill=(232, 196, 140, 255))
    d.line([(3, 2), (12, 2)], fill=(200, 50, 45, 255))
    d.point((7, 3), fill=(200, 50, 45, 255))
    return img
pizza_box().save(f"{OUT}/pizza_box.png"); pizza_box().save(f"{RES_OUT}/pizza_box.png")

def car():
    img = Image.new("RGBA", (32, 18), CLEAR); d = ImageDraw.Draw(img)
    body, body_d = (60, 110, 200, 255), (40, 75, 150, 255)
    d.rectangle([1, 7, 30, 14], fill=body, outline=INK)
    d.line([(2, 8), (29, 8)], fill=(110, 160, 235, 255))
    d.line([(2, 13), (29, 13)], fill=body_d)
    d.polygon([(7, 7), (10, 1), (22, 1), (25, 7)], fill=body, outline=INK)
    d.polygon([(9, 6), (11, 2), (15, 2), (15, 6)], fill=(170, 215, 245, 255))
    d.polygon([(17, 6), (17, 2), (21, 2), (23, 6)], fill=(170, 215, 245, 255))
    d.line([(16, 7), (16, 13)], fill=body_d)
    d.rectangle([12, 9, 14, 9], fill=(220, 220, 230, 255))
    d.ellipse([4, 12, 10, 17], fill=INK); d.ellipse([21, 12, 27, 17], fill=INK)
    d.point((7, 14), fill=(170, 170, 180, 255)); d.point((24, 14), fill=(170, 170, 180, 255))
    d.rectangle([28, 9, 30, 10], fill=(255, 240, 150, 255))
    d.rectangle([1, 9, 2, 10], fill=(230, 60, 50, 255))
    return img
car().save(f"{OUT}/car.png"); car().save(f"{RES_OUT}/car.png")

img = Image.new("RGBA", (24, 32), CLEAR); d = ImageDraw.Draw(img)            # tree
d.rectangle([10, 20, 13, 31], fill=(110, 70, 40, 255), outline=INK)
d.line([(11, 21), (11, 30)], fill=(140, 95, 60, 255))
d.ellipse([1, 4, 22, 23], fill=(45, 120, 55, 255), outline=INK)
d.ellipse([4, 1, 19, 15], fill=(55, 140, 65, 255))
d.arc([4, 1, 19, 15], 180, 360, fill=INK)
d.ellipse([6, 3, 13, 9], fill=(90, 170, 85, 255))
d.ellipse([3, 12, 9, 17], fill=(75, 155, 75, 255))
d.ellipse([14, 11, 19, 16], fill=(70, 150, 70, 255))
for x, y in ((8, 6), (15, 9), (6, 15), (17, 18)): d.point((x, y), fill=(140, 210, 120, 255))
img.save(f"{OUT}/tree.png")

img = Image.new("RGBA", (8, 30), CLEAR); d = ImageDraw.Draw(img)             # lamppost
d.rectangle([3, 6, 4, 29], fill=(60, 60, 70, 255)); d.line([(3, 7), (3, 28)], fill=(90, 90, 105, 255))
d.rectangle([2, 6, 5, 7], fill=(45, 45, 55, 255))
d.rectangle([1, 1, 6, 5], fill=(250, 230, 150, 255), outline=INK)
d.line([(2, 2), (5, 2)], fill=(255, 250, 210, 255))
d.point((3, 0), fill=INK); d.point((4, 0), fill=INK)
d.rectangle([1, 27, 6, 29], fill=(50, 50, 60, 255))
img.save(f"{OUT}/lamppost.png")

img = Image.new("RGBA", (96, 40), CLEAR); d = ImageDraw.Draw(img)            # Willow Pond
d.ellipse([0, 2, 95, 38], fill=(110, 170, 200, 255), outline=(60, 110, 150, 255), width=2)
d.ellipse([10, 8, 85, 32], fill=(150, 200, 225, 255))
for x in range(20, 80, 9): d.line([(x, 20), (x + 4, 20)], fill=(205, 235, 250, 255))
for x, y in ((25, 15), (60, 22), (45, 12)):
    d.ellipse([x, y, x + 6, y + 4], fill=(70, 150, 70, 255)); d.point((x + 2, y + 1), fill=(240, 140, 180, 255))
for x in (4, 8, 88, 91):
    d.line([(x, 34), (x, 26)], fill=(80, 130, 60, 255)); d.point((x, 25), fill=(120, 80, 50, 255))
img.save(f"{OUT}/pond.png")

# ---------------- enemies and pick-ups (Resources/Art) ----------------
# Shade (16x24): ragged silhouette, darker at the hem, glowing eyes, wisps trailing off
img = Image.new("RGBA", (16, 24), CLEAR); d = ImageDraw.Draw(img)
top, mid, low = (70, 60, 100, 235), (52, 44, 74, 225), (34, 28, 50, 190)
d.ellipse([3, 1, 12, 10], fill=top)
d.polygon([(2, 22), (3, 8), (12, 8), (14, 22), (11, 19), (8, 23), (5, 19)], fill=mid)
d.polygon([(3, 16), (2, 22), (5, 19), (8, 23), (11, 19), (14, 22), (13, 16)], fill=low)
d.polygon([(3, 10), (0, 15), (2, 16), (4, 13)], fill=mid); d.polygon([(12, 10), (15, 15), (13, 16), (11, 13)], fill=mid)
d.line([(4, 2), (6, 1)], fill=(95, 85, 130, 235))
for x, y in ((6, 5), (9, 5)): d.point((x, y), fill=(190, 250, 255, 255)); d.point((x, y + 1), fill=(110, 200, 230, 255))
d.point((5, 5), fill=(80, 140, 170, 150)); d.point((10, 5), fill=(80, 140, 170, 150))
for x, y in ((1, 21), (15, 20), (7, 23)): d.point((x, y), fill=(60, 50, 90, 120))
img.save(f"{RES_OUT}/shade.png")

# Static Wisp (12x12): layered glow with crackle points
img = Image.new("RGBA", (12, 12), CLEAR); d = ImageDraw.Draw(img)
d.ellipse([0, 0, 11, 11], fill=(60, 170, 230, 70))
d.ellipse([1, 1, 10, 10], fill=(80, 200, 240, 140))
d.ellipse([3, 3, 8, 8], fill=(170, 240, 255, 230))
d.ellipse([4, 4, 7, 7], fill=(230, 252, 255, 255))
d.point((5, 5), fill=(255, 255, 255, 255))
for x, y in ((0, 5), (11, 6), (6, 0), (5, 11), (2, 2), (9, 9), (9, 2)):
    d.point((x, y), fill=(230, 255, 255, 255))
d.line([(1, 8), (2, 9)], fill=(200, 250, 255, 200))
img.save(f"{RES_OUT}/wisp.png")

# Doorkeeper (20x30): tall faceless figure, long coat with buttons, hat brim shadow, holding a key
img = Image.new("RGBA", (20, 30), CLEAR); d = ImageDraw.Draw(img)
coat, coat_d, dark = (110, 110, 128, 255), (82, 82, 98, 255), (55, 55, 70, 255)
d.rectangle([5, 0, 14, 3], fill=dark); d.line([(6, 0), (13, 0)], fill=(85, 85, 100, 255))
d.rectangle([3, 3, 16, 4], fill=dark)
d.rectangle([6, 5, 13, 11], fill=(185, 185, 195, 255)); d.line([(6, 5), (13, 5)], fill=(140, 140, 152, 255))
d.point((8, 8), fill=(60, 60, 80, 255)); d.point((11, 8), fill=(60, 60, 80, 255))
d.polygon([(4, 12), (15, 12), (17, 29), (2, 29)], fill=coat, outline=INK)
d.polygon([(10, 12), (15, 12), (17, 29), (10, 29)], fill=coat_d)
d.line([(9, 13), (9, 28)], fill=dark)
for y in (15, 19, 23): d.point((8, y), fill=(200, 190, 140, 255))
d.polygon([(6, 12), (9, 15), (12, 12)], fill=(150, 150, 165, 255))         # collar
d.rectangle([1, 13, 3, 24], fill=coat, outline=INK); d.rectangle([16, 13, 18, 24], fill=coat_d, outline=INK)
d.rectangle([16, 25, 18, 26], fill=(185, 185, 195, 255))
d.line([(17, 26), (17, 29)], fill=(220, 190, 90, 255)); d.point((18, 29), fill=(220, 190, 90, 255))   # key
img.save(f"{RES_OUT}/doorkeeper.png")

img = Image.new("RGBA", (8, 10), CLEAR); d = ImageDraw.Draw(img)            # memory shard
d.polygon([(4, 0), (7, 4), (4, 9), (0, 4)], fill=(150, 210, 255, 255), outline=(80, 130, 220, 255))
d.polygon([(4, 1), (6, 4), (4, 8)], fill=(120, 185, 245, 255))
d.line([(3, 2), (3, 6)], fill=(235, 250, 255, 255)); d.point((2, 4), fill=(255, 255, 255, 255))
img.save(f"{RES_OUT}/memory_shard.png")

img = Image.new("RGBA", (8, 8), CLEAR); d = ImageDraw.Draw(img)             # tip coin
d.ellipse([0, 0, 7, 7], fill=(250, 200, 60, 255), outline=(170, 120, 20, 255))
d.ellipse([2, 2, 5, 5], outline=(225, 170, 40, 255))
d.point((2, 2), fill=(255, 245, 190, 255))
d.line([(4, 2), (4, 5)], fill=(170, 120, 20, 255))
img.save(f"{RES_OUT}/tip_coin.png")

img = Image.new("RGBA", (8, 8), CLEAR); d = ImageDraw.Draw(img)             # static bolt
d.line([(0, 3), (3, 1), (4, 5), (7, 3)], fill=(120, 220, 255, 255), width=2)
d.line([(0, 3), (3, 1), (4, 5), (7, 3)], fill=(220, 252, 255, 255), width=1)
img.save(f"{RES_OUT}/static_bolt.png")

img = Image.new("RGBA", (48, 48), CLEAR); d = ImageDraw.Draw(img)           # bell ring
d.ellipse([1, 1, 46, 46], outline=(255, 240, 160, 230), width=2)
d.ellipse([5, 5, 42, 42], outline=(255, 250, 210, 90), width=1)
for a in range(0, 360, 45):
    import math
    x, y = 24 + 22 * math.cos(math.radians(a)), 24 + 22 * math.sin(math.radians(a))
    d.point((int(x), int(y)), fill=(255, 255, 230, 255))
img.save(f"{RES_OUT}/bell_ring.png")

print("houses:", len(HOUSES), "x", len(STAGES), "stages x 2 views ->", STAGE_OUT)

# =====================================================================
# Street dressing (Resources/Art/Street) - loaded at runtime by StreetDressing.cs
# tile_* sprites are tileable (StreetDressing draws them in Tiled mode)
# =====================================================================
ST_OUT = os.path.join(RES_OUT, "Street")
os.makedirs(ST_OUT, exist_ok=True)
R = random.Random(385)

def tile(name, w, h, base, specks, lines=None):
    img = Image.new("RGBA", (w, h), rgba(base)); px = img.load()
    for col, n in specks:
        for _ in range(n): px[R.randrange(w), R.randrange(h)] = rgba(col)
    if lines: lines(ImageDraw.Draw(img))
    img.save(f"{ST_OUT}/{name}.png")

# asphalt: grey with darker/lighter grit and a thin crack
def cracks(d):
    d.line([(3, 20), (7, 23), (9, 22), (13, 26)], fill=(78, 78, 84, 255))
    d.line([(22, 5), (24, 8), (23, 11)], fill=(78, 78, 84, 255))
tile("tile_asphalt", 32, 32, (112, 112, 118), [((98, 98, 104), 90), ((128, 128, 134), 60), ((90, 90, 96), 20)], cracks)
# sidewalk: light slabs with seams
def slabs(d):
    d.line([(0, 15), (15, 15)], fill=(178, 178, 180, 255)); d.line([(15, 0), (15, 15)], fill=(178, 178, 180, 255))
    d.line([(0, 0), (15, 0)], fill=(222, 222, 224, 255)); d.line([(0, 0), (0, 15)], fill=(222, 222, 224, 255))
tile("tile_sidewalk", 16, 16, (205, 205, 207), [((192, 192, 195), 14), ((215, 215, 218), 8)], slabs)
# grass: white-ish so the day's grass color can tint it, with darker tufts and a few flowers
def tufts(d):
    for _ in range(14):
        x, y = R.randrange(32), R.randrange(32)
        d.point((x, y), fill=(150, 150, 150, 255)); d.point((x, (y + 1) % 32), fill=(175, 175, 175, 255))
    for _ in range(3):
        x, y = R.randrange(32), R.randrange(32)
        d.point((x, y), fill=(255, 255, 255, 255))
tile("tile_grass", 32, 32, (215, 215, 215), [((200, 200, 200), 80), ((230, 230, 230), 50)], tufts)

def sprite(name, w, h, fn):
    img = Image.new("RGBA", (w, h), CLEAR); fn(ImageDraw.Draw(img)); img.save(f"{ST_OUT}/{name}.png")

def hydrant(d):
    d.rectangle([3, 3, 8, 13], fill=(205, 45, 40, 255), outline=INK)
    d.rectangle([2, 2, 9, 4], fill=(225, 70, 60, 255), outline=INK)
    d.rectangle([4, 0, 7, 2], fill=(205, 45, 40, 255), outline=INK)
    d.rectangle([0, 6, 2, 8], fill=(180, 35, 35, 255), outline=INK); d.rectangle([9, 6, 11, 8], fill=(180, 35, 35, 255), outline=INK)
    d.line([(4, 4), (4, 12)], fill=(240, 110, 100, 255))
    d.rectangle([2, 13, 9, 14], fill=(90, 90, 95, 255))
sprite("hydrant", 12, 15, hydrant)

def bench(d):
    d.rectangle([0, 2, 23, 4], fill=(150, 95, 55, 255), outline=INK)        # back rest
    d.rectangle([0, 7, 23, 9], fill=(170, 110, 65, 255), outline=INK)       # seat
    d.line([(1, 3), (22, 3)], fill=(185, 125, 80, 255))
    for x in (2, 20): d.rectangle([x, 4, x + 1, 13], fill=(60, 60, 70, 255))
sprite("bench", 24, 14, bench)

def bush(d):
    d.ellipse([0, 4, 13, 15], fill=(45, 120, 55, 255), outline=INK)
    d.ellipse([8, 2, 21, 15], fill=(55, 135, 60, 255), outline=INK)
    d.ellipse([3, 6, 9, 10], fill=(85, 165, 85, 255)); d.ellipse([12, 4, 17, 8], fill=(85, 165, 85, 255))
    for x, y in ((5, 11), (15, 10), (11, 6)): d.point((x, y), fill=(130, 200, 120, 255))
sprite("bush", 22, 16, bush)

def flowers(d):
    for i, x in enumerate(range(1, 20, 3)):
        d.line([(x, 5), (x, 9)], fill=(60, 140, 60, 255))
        d.point((x, 4), fill=[(255, 90, 160, 255), (255, 220, 60, 255), (255, 255, 255, 255), (160, 120, 255, 255)][i % 4])
        d.point((x - 1, 4), fill=[(255, 140, 190, 255), (255, 235, 130, 255), (230, 230, 240, 255), (190, 160, 255, 255)][i % 4])
    d.line([(0, 9), (20, 9)], fill=(110, 75, 45, 255))
sprite("flowers", 21, 10, flowers)

def fence(d):
    d.line([(0, 4), (31, 4)], fill=(235, 235, 230, 255)); d.line([(0, 8), (31, 8)], fill=(235, 235, 230, 255))
    for x in range(1, 32, 4):
        d.polygon([(x, 2), (x + 1, 0), (x + 2, 2), (x + 2, 11), (x, 11)], fill=(245, 245, 240, 255), outline=(150, 150, 150, 255))
sprite("fence", 32, 12, fence)

def trashcan(d):
    d.rectangle([1, 3, 9, 14], fill=(80, 105, 95, 255), outline=INK)
    d.rectangle([0, 1, 10, 3], fill=(95, 125, 110, 255), outline=INK)
    for x in (3, 5, 7): d.line([(x, 5), (x, 12)], fill=(65, 88, 80, 255))
    d.rectangle([4, 0, 6, 1], fill=(60, 60, 60, 255))
sprite("trashcan", 11, 15, trashcan)

def streetsign(d):
    d.rectangle([7, 6, 8, 29], fill=(120, 120, 128, 255))
    d.rectangle([0, 0, 15, 5], fill=(40, 120, 70, 255), outline=(240, 240, 240, 255))
    d.line([(2, 2), (13, 2)], fill=(240, 240, 240, 255)); d.line([(3, 3), (9, 3)], fill=(240, 240, 240, 255))
    d.rectangle([5, 28, 10, 29], fill=(90, 90, 95, 255))
sprite("streetsign", 16, 30, streetsign)

def manhole(d):
    d.ellipse([0, 0, 13, 6], fill=(70, 70, 76, 255), outline=(50, 50, 55, 255))
    for x in range(3, 12, 3): d.line([(x, 2), (x, 4)], fill=(95, 95, 100, 255))
sprite("manhole", 14, 7, manhole)

def busstop(d):
    d.rectangle([1, 0, 4, 33], fill=(120, 120, 130, 255))
    d.rectangle([0, 0, 13, 8], fill=(40, 90, 200, 255), outline=INK)
    d.rectangle([2, 2, 11, 6], fill=(250, 250, 250, 255)); d.line([(4, 4), (9, 4)], fill=(40, 90, 200, 255))
    d.rectangle([0, 32, 5, 33], fill=(90, 90, 95, 255))
sprite("busstop", 14, 34, busstop)

def parked(d):   # a red parked car facing the other way
    body, dark = (190, 60, 55, 255), (140, 40, 40, 255)
    d.rectangle([1, 7, 30, 14], fill=body, outline=INK); d.line([(2, 8), (29, 8)], fill=(225, 100, 90, 255))
    d.polygon([(6, 7), (9, 1), (21, 1), (24, 7)], fill=body, outline=INK)
    d.polygon([(8, 6), (10, 2), (14, 2), (14, 6)], fill=(170, 215, 245, 255)); d.polygon([(16, 6), (16, 2), (20, 2), (22, 6)], fill=(170, 215, 245, 255))
    d.ellipse([4, 12, 10, 17], fill=INK); d.ellipse([21, 12, 27, 17], fill=INK)
    d.rectangle([1, 9, 3, 10], fill=(255, 240, 150, 255)); d.rectangle([29, 9, 30, 10], fill=(230, 60, 50, 255))
    d.line([(2, 13), (29, 13)], fill=dark)
sprite("parked_car", 32, 18, parked)

# neon signs: tube letters on a dark backing + a soft glow sprite drawn behind them
def neon(name, w, h, color, pattern):
    def fn(d):
        d.rounded_rectangle([0, 0, w - 1, h - 1], radius=2, fill=(25, 22, 35, 235), outline=(60, 55, 75, 255))
        for seg in pattern: d.line(seg, fill=rgba(color))
        for seg in pattern: d.point(seg[0], fill=(255, 255, 255, 255))
    sprite(name, w, h, fn)
    g = Image.new("RGBA", (w + 12, h + 12), CLEAR); gd = ImageDraw.Draw(g)
    for i, a in enumerate((25, 45, 70)):
        gd.rounded_rectangle([i * 2, i * 2, w + 11 - i * 2, h + 11 - i * 2], radius=6, fill=rgba(color, a))
    g.save(f"{ST_OUT}/{name}_glow.png")

# "OPEN"-ish pink scribble, blue pizza slice, cyan wave, orange star
neon("neon_open", 20, 9, (255, 80, 170), [[(2, 2), (2, 6), (5, 6), (5, 2), (2, 2)], [(7, 6), (7, 2), (9, 2), (9, 4), (7, 4)],
                                           [(13, 2), (11, 2), (11, 6), (13, 6)], [(11, 4), (12, 4)], [(15, 6), (15, 2), (17, 6), (17, 2)]])
neon("neon_slice", 12, 12, (255, 170, 60), [[(2, 2), (9, 2), (6, 9), (2, 2)], [(4, 4), (4, 4)], [(7, 4), (7, 4)], [(5, 6), (5, 6)]])
neon("neon_wave", 16, 8, (80, 220, 255), [[(1, 5), (3, 2), (5, 5), (7, 2), (9, 5), (11, 2), (13, 5), (14, 3)]])
neon("neon_heart", 12, 11, (255, 60, 90), [[(6, 8), (2, 4), (3, 2), (5, 2), (6, 4), (7, 2), (9, 2), (10, 4), (6, 8)]])

# weather + light
sprite("raindrop", 2, 6, lambda d: (d.line([(1, 0), (0, 5)], fill=(190, 215, 255, 200)), d.point((0, 5), fill=(235, 245, 255, 255))))
def splash(d):
    d.point((1, 2), fill=(200, 225, 255, 220)); d.point((5, 2), fill=(200, 225, 255, 220))
    d.point((2, 1), fill=(200, 225, 255, 200)); d.point((4, 1), fill=(200, 225, 255, 200)); d.point((3, 0), fill=(230, 240, 255, 200))
    d.line([(0, 3), (6, 3)], fill=(170, 200, 240, 160))
sprite("splash", 7, 4, splash)
def lamp_glow(d):
    for i, a in enumerate((18, 30, 45, 65)):
        d.ellipse([i * 4, i * 4, 39 - i * 4, 39 - i * 4], fill=(255, 225, 140, a))
sprite("lamp_glow", 40, 40, lamp_glow)
def cloud(d):
    for x, y, r in ((10, 14, 9), (22, 10, 11), (36, 14, 9), (28, 18, 9), (16, 19, 7)):
        d.ellipse([x - r, y - r, x + r, y + r], fill=(0, 0, 0, 255))
sprite("cloud_shadow", 48, 28, cloud)

print("street dressing ->", ST_OUT)
