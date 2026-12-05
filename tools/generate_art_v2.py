# Yasin's art pass for Last Delivery (v2, houses redone in round 3).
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
# Round 3: testers said the houses looked like the same house recolored (they were), so every
# house now has its own building that says something about who lives there:
#   Nate     ranch house with a garage, hoop over the garage door
#   June     grandma's cottage: steep roof, round attic window, porch + rocking chair, veggie garden
#   Dana     boxy modern place, big window, her red scooter
#   Parks    big two-story family house, kids' bikes, chalk drawings on the path
#   Theo     narrow brick townhouse, posters in every window, balcony with lights
#   Kessler  strict little colonial: columns, picket fence, gnome, NO SOLICITING
#   Rourke   flat-roof brick rental with an AC unit and a FOR RENT sign
#   home     her own place: small, plain, dark windows, cactus, porch light always off
# Every house also gets its number on a plaque by the door. The door stays in the middle
# (x 28-36) so the scene's door positions don't move.
W, H = 64, 56
HOUSES = {
    "nate_1_elm":      dict(num="1",  wall=(240, 200, 90),  roof=(170, 60, 50),  trim=(250, 246, 236), prop="hoop"),
    "june_14_elm":     dict(num="14", wall=(80, 205, 195),  roof=(40, 40, 150),  trim=(252, 242, 222), prop="garden"),
    "dana_7_elm":      dict(num="7",  wall=(250, 160, 110), roof=(110, 60, 120), trim=(64, 52, 66),   prop="scooter"),
    "parks_22_elm":    dict(num="22", wall=(150, 210, 110), roof=(160, 70, 60),  trim=(250, 250, 240), prop="bikes"),
    "theo_5_willow":   dict(num="5",  wall=(240, 140, 190), roof=(60, 50, 110),  trim=(250, 232, 242), prop="posters"),
    "kessler_9_river": dict(num="9",  wall=(150, 165, 230), roof=(70, 60, 70),   trim=(252, 252, 252), prop="nosolicit"),
    "rourke_3_river":  dict(num="3",  wall=(210, 190, 160), roof=(120, 80, 60),  trim=(232, 222, 202), prop="forrent"),
    "home_12_mill":    dict(num="12", wall=(190, 180, 220), roof=(80, 70, 100),  trim=(232, 226, 242), prop="cactus"),
}

DIGITS = {"0": ["111", "101", "101", "101", "111"], "1": ["01", "11", "01", "01", "01"], "2": ["111", "001", "111", "100", "111"],
          "3": ["111", "001", "011", "001", "111"], "4": ["101", "101", "111", "001", "001"], "5": ["111", "100", "111", "001", "111"],
          "7": ["111", "001", "010", "010", "010"], "9": ["111", "101", "111", "001", "111"]}

def stage_color(c, s):
    """vivid stages get more saturated and brighter, faded stages drift to grey"""
    if s > 0: return hsv(c, 1 + 0.13 * s, 1 + 0.035 * s)
    if s < 0: return mix(c, GREY, [0, 0.3, 0.55, 0.8][-s])
    return c

class Painter:
    """small helpers shared by every house; everything goes through the memory stage colors"""
    def __init__(self, img, s, rnd):
        self.img, self.d, self.s, self.rnd = img, ImageDraw.Draw(img), s, rnd
        self.windows = []
        self.plaques = []

    def C(self, c): return rgba(stage_color(c, self.s))

    def texture(self, box, kind, color):
        d, x0, y0, x1, y1 = self.d, *box
        d.rectangle(box, fill=self.C(color), outline=INK)
        dark, light = self.C(darker(color, 0.88)), self.C(lighter(color, 1.06))
        if kind == "lap":                        # horizontal siding boards with a lit top edge
            for y in range(y0 + 3, y1, 3):
                d.line([(x0 + 1, y), (x1 - 1, y)], fill=dark)
                d.line([(x0 + 1, y + 1), (x1 - 1, y + 1)], fill=light)
        elif kind == "shingle":                  # scalloped cottage shingles
            for row, y in enumerate(range(y0 + 3, y1, 3)):
                for x in range(x0 + 1 + (row % 2) * 2, x1 - 1, 4):
                    d.point((x, y), fill=dark); d.point((x + 1, y + 1), fill=dark); d.point((x + 2, y), fill=dark)
        elif kind == "brick":
            for row, y in enumerate(range(y0 + 2, y1, 3)):
                d.line([(x0 + 1, y), (x1 - 1, y)], fill=self.C(darker(color, 0.75)))
                for x in range(x0 + 1 + (row % 2) * 3, x1, 6):
                    d.line([(x, y - 2), (x, y - 1)], fill=self.C(darker(color, 0.75)))
                for _ in range((x1 - x0) // 10):  # a few lighter and darker bricks so it isn't flat
                    bx = self.rnd.randint(x0 + 1, x1 - 4)
                    d.line([(bx, y - 2), (bx + 3, y - 2)], fill=light if self.rnd.random() < 0.5 else dark)
        elif kind == "board":                    # board and batten
            for x in range(x0 + 4, x1, 5):
                d.line([(x, y0 + 1), (x, y1 - 1)], fill=dark)
        elif kind == "stucco":
            for _ in range((x1 - x0) * (y1 - y0) // 9):
                d.point((self.rnd.randint(x0 + 1, x1 - 1), self.rnd.randint(y0 + 1, y1 - 1)), fill=dark if self.rnd.random() < 0.6 else light)

    def gable(self, x0, x1, ytop, ybot, color, peak_w=0):
        """roof: from a peak (or a flat top peak_w wide) down to the eave"""
        d, mid = self.d, (x0 + x1) / 2
        top_l, top_r = mid - peak_w / 2, mid + peak_w / 2
        d.polygon([(x0, ybot), (top_l, ytop), (top_r, ytop), (x1, ybot)], fill=self.C(color), outline=INK)
        for y in range(ytop + 3, ybot, 3):        # shingle rows
            f = (y - ytop) / max(1, ybot - ytop)
            l = int(top_l + (x0 - top_l) * f) + 2; r = int(top_r + (x1 - top_r) * f) - 2
            d.line([(l, y), (r, y)], fill=self.C(darker(color, 0.8)))
            for x in range(l + (y % 2) * 2, r, 4): d.point((x, y - 1), fill=self.C(darker(color, 0.9)))
        d.line([(top_l + 1, ytop + 1), (top_r - 1, ytop + 1)], fill=self.C(lighter(color, 1.3)))
        d.line([(x0 + 1, ybot), (x1 - 1, ybot)], fill=self.C(darker(color, 0.6)))      # eave shadow
        self.roof = (x0, ytop, x1, ybot)

    def window(self, x0, y0, x1, y1, trim, kind="cross", shutters=None, box=True, curtains=(220, 70, 100), dark=False):
        d, s = self.d, self.s
        self.windows.append((x0, y0, x1, y1))
        if shutters is not None:
            d.rectangle([x0 - 3, y0, x0 - 1, y1], fill=self.C(shutters), outline=INK)
            d.rectangle([x1 + 1, y0, x1 + 3, y1], fill=self.C(shutters), outline=INK)
            for y in range(y0 + 2, y1, 2):
                d.point((x0 - 2, y), fill=self.C(darker(shutters, 0.7))); d.point((x1 + 2, y), fill=self.C(darker(shutters, 0.7)))
        lit = s >= 1 and not dark
        glass = (255, 214, 120) if lit else (60, 64, 80) if dark else (176, 212, 238)
        if s == 3 and lit: glass = (255, 228, 150)
        if kind == "round":
            d.ellipse([x0, y0, x1, y1], fill=self.C(trim), outline=INK)
            d.ellipse([x0 + 1, y0 + 1, x1 - 1, y1 - 1], fill=rgba(glass) if s >= 0 else self.C(glass))
            d.line([((x0 + x1) // 2, y0 + 1), ((x0 + x1) // 2, y1 - 1)], fill=self.C(trim))
            return
        d.rectangle([x0, y0, x1, y1], fill=self.C(trim), outline=INK)
        d.rectangle([x0 + 1, y0 + 1, x1 - 1, y1 - 1], fill=rgba(glass) if s >= 0 else self.C(glass))
        mx, my = (x0 + x1) // 2, (y0 + y1) // 2
        if kind == "cross":
            d.line([(mx, y0 + 1), (mx, y1 - 1)], fill=self.C(trim)); d.line([(x0 + 1, my), (x1 - 1, my)], fill=self.C(trim))
        elif kind == "tall":
            d.line([(x0 + 1, my), (x1 - 1, my)], fill=self.C(trim))
        elif kind == "grid":
            for x in range(x0 + 3, x1 - 1, 3): d.line([(x, y0 + 1), (x, y1 - 1)], fill=self.C(trim))
            d.line([(x0 + 1, my), (x1 - 1, my)], fill=self.C(trim))
        if s >= 0 and not dark: d.point((x0 + 2, y0 + 2), fill=(255, 255, 255, 255))      # glint
        if lit and curtains:                         # curtains open when the memory is warm
            d.rectangle([x0 + 1, y0 + 1, x0 + 2, y1 - 1], fill=rgba(curtains))
            d.rectangle([x1 - 2, y0 + 1, x1 - 1, y1 - 1], fill=rgba(curtains))
        if lit and s >= 2:                           # someone's home: a little silhouette in one window
            if self.rnd.random() < 0.35:
                d.rectangle([mx - 1, y1 - 4, mx + 1, y1 - 1], fill=rgba((150, 90, 70)))
                d.point((mx, y1 - 5), fill=rgba((150, 90, 70)))
        if box and s >= 2:                            # flower box
            d.rectangle([x0, y1 + 1, x1, y1 + 3], fill=self.C((150, 90, 50)), outline=INK)
            for fx in range(x0 + 1, x1, 2):
                d.point((fx, y1 + (1 if fx % 4 else 0)), fill=[(255, 90, 160, 255), (255, 220, 60, 255), (255, 255, 255, 255)][fx % 3])

    def door(self, x0, y0, x1, y1, color, trim, kind="panel", glass=False):
        d = self.d
        d.rectangle([x0 - 2, y0 - 2, x1 + 2, y1], fill=self.C(trim), outline=INK)
        d.rectangle([x0, y0, x1, y1], fill=self.C(color), outline=INK)
        if kind == "panel":
            d.rectangle([x0 + 1, y0 + 2, x1 - 1, y0 + 7], fill=self.C(darker(color, 0.8)))
            d.rectangle([x0 + 1, y0 + 10, x1 - 1, y1 - 2], fill=self.C(darker(color, 0.8)))
        elif kind == "modern":
            d.line([(x0 + 2, y0 + 2), (x0 + 2, y1 - 2)], fill=self.C(lighter(color, 1.3)))
        if glass:
            g = (255, 214, 120) if self.s >= 1 else (176, 212, 238)
            d.rectangle([x0 + 2, y0 + 2, x1 - 2, y0 + 6], fill=self.C(g))
        d.point((x1 - 1, (y0 + y1) // 2 + 1), fill=(240, 210, 90, 255))     # knob
        d.rectangle([x0 - 4, y1 - 1, x1 + 4, y1], fill=self.C((168, 168, 172)))   # step
        self.door_box = (x0, y0, x1, y1)

    def plaque(self, x, y, num, bg=(250, 248, 240), fg=(40, 34, 40)):
        self.plaques.append((x, y, num, bg, fg))   # drawn after everything else so nothing covers the number

    def draw_plaques(self):
        for x, y, num, bg, fg in self.plaques: self._plaque(x, y, num, bg, fg)

    def _plaque(self, x, y, num, bg, fg):
        w = sum(len(DIGITS[c][0]) + 1 for c in num) + 1
        self.d.rectangle([x, y, x + w, y + 6], fill=self.C(bg), outline=INK)
        cx = x + 1
        for c in num:
            for ry, row in enumerate(DIGITS[c]):
                for rx, bit in enumerate(row):
                    if bit == "1": self.d.point((cx + rx, y + 1 + ry), fill=self.C(fg))
            cx += len(DIGITS[c][0]) + 1

    def lamp(self, x, y, always_off=False):
        on = self.s >= 1 and not always_off
        self.d.rectangle([x, y, x + 1, y + 3], fill=(255, 232, 140, 255) if on else self.C((84, 84, 88)), outline=INK)
        if on and self.s >= 2:
            for px, py in ((x + 2, y - 1), (x - 1, y - 1), (x + 2, y + 4), (x - 1, y + 4)):
                self.d.point((px, py), fill=(255, 240, 170, 170))

    def foundation(self, x0, x1, y=53):
        self.d.rectangle([x0, y, x1, 55], fill=self.C((124, 114, 108)), outline=INK)
        self.d.line([(x0 + 1, y + 1), (x1 - 1, y + 1)], fill=self.C((150, 140, 132)))

# ---------- the eight houses ----------
def house_nate(p, I, back):
    d = p.d
    p.gable(1, 62, 9, 20, I["roof"], peak_w=30)                  # low hip roof
    p.texture((3, 20, 60, 54), "lap", I["wall"])
    p.foundation(3, 60)
    # garage on the left with a panel door; the hoop hangs over it
    d.rectangle([5, 31, 24, 54], fill=p.C(I["trim"]), outline=INK)
    d.rectangle([7, 33, 22, 54], fill=p.C((205, 205, 200)), outline=INK)
    for y in range(36, 54, 4): d.line([(8, y), (21, y)], fill=p.C((165, 165, 160)))
    if not back:
        d.rectangle([7, 53, 22, 55], fill=p.C((150, 150, 150)))                       # driveway edge
        p.door(28, 36, 36, 54, (120, 64, 36), I["trim"], "panel")
        p.plaque(38, 31, I["num"])
        p.lamp(25, 37)
    else:
        p.door(29, 39, 35, 54, (120, 64, 36), I["trim"], "plain", glass=True)
    p.window(42, 26, 56, 38, I["trim"], "cross", shutters=darker(I["roof"], 0.9))
    p.eave = 21
    # hoop over the garage
    d.rectangle([10, 22, 20, 28], fill=p.C((250, 250, 250)), outline=INK)
    d.rectangle([13, 24, 17, 27], outline=p.C((220, 60, 40)))
    d.line([(12, 29), (18, 29)], fill=p.C((250, 120, 30)), width=2)
    d.line([(13, 30), (14, 33)], fill=p.C((235, 235, 235))); d.line([(17, 30), (16, 33)], fill=p.C((235, 235, 235)))
    d.ellipse([40, 49, 45, 54], fill=p.C((240, 120, 30)), outline=INK)         # ball on the lawn
    d.line([(40, 51), (45, 51)], fill=INK)

def house_june(p, I, back):
    d = p.d
    # stone chimney
    d.rectangle([44, 2, 50, 14], fill=p.C((150, 140, 135)), outline=INK)
    for y in (5, 8, 11): d.line([(45, y), (49, y)], fill=p.C((115, 108, 104)))
    if p.s >= 1:   # smoke = someone's cooking
        for i, (sx, sy) in enumerate(((47, 0), (49, -2))): d.point((sx, sy + 1), fill=(230, 230, 235, 200))
    p.gable(4, 59, 2, 24, I["roof"])                         # steep cottage roof
    p.window(28, 9, 35, 16, I["trim"], "round", box=False)   # attic window
    p.texture((6, 24, 57, 54), "shingle", I["wall"])
    p.foundation(6, 57)
    p.eave = 25
    # porch roof + posts across the front
    d.rectangle([4, 30, 59, 32], fill=p.C(darker(I["roof"], 1.15)), outline=INK)
    for x in (6, 26, 38, 56): d.rectangle([x, 33, x + 1, 52], fill=p.C(I["trim"]))
    d.line([(6, 45), (57, 45)], fill=p.C(I["trim"]))                                  # porch railing
    for x in range(8, 56, 3):
        if not 26 <= x <= 39: d.line([(x, 45), (x, 52)], fill=p.C(I["trim"]))
    if not back:
        p.door(29, 36, 35, 53, (160, 60, 60), I["trim"], "panel", glass=True)
        p.plaque(37, 34, I["num"])
        # rocking chair on the porch
        d.line([(47, 40), (47, 50)], fill=p.C((120, 80, 50))); d.line([(47, 46), (52, 46)], fill=p.C((120, 80, 50)))
        d.line([(52, 46), (52, 50)], fill=p.C((120, 80, 50))); d.arc([45, 49, 54, 53], 0, 180, fill=p.C((120, 80, 50)))
    else:
        p.door(30, 38, 34, 53, (160, 60, 60), I["trim"], "plain")
    p.window(10, 35, 21, 44, I["trim"], "cross", box=True, curtains=(240, 150, 170))
    if back: p.window(44, 35, 54, 44, I["trim"], "cross", box=True, curtains=(240, 150, 170))

def house_dana(p, I, back):
    d = p.d
    # boxy modern place: flat roof slab + a slanted clerestory section
    d.polygon([(30, 4), (60, 10), (60, 14), (30, 14)], fill=p.C(I["roof"]), outline=INK)
    d.rectangle([3, 12, 61, 15], fill=p.C(darker(I["roof"], 0.85)), outline=INK)
    p.roof = (3, 4, 61, 15)
    p.texture((5, 15, 59, 54), "stucco", I["wall"])
    d.rectangle([5, 15, 24, 54], fill=p.C(darker(I["wall"], 0.85)), outline=INK)    # darker wood-clad block
    for x in range(8, 24, 3): d.line([(x, 16), (x, 53)], fill=p.C(darker(I["wall"], 0.75)))
    p.foundation(5, 59)
    p.eave = 16
    p.window(38, 19, 56, 33, (40, 36, 44), "tall", box=False, curtains=(250, 200, 80))   # big window
    p.window(9, 20, 20, 27, (40, 36, 44), "single", box=False, curtains=None)
    if not back:
        p.door(28, 35, 36, 54, (50, 44, 52), I["trim"], "modern")
        p.plaque(38, 37, I["num"], bg=(40, 36, 44), fg=(250, 210, 120))
        p.lamp(25, 36)
    else:
        p.door(29, 38, 35, 54, (50, 44, 52), I["trim"], "modern")
    # planter
    d.rectangle([40, 47, 55, 53], fill=p.C((70, 70, 76)), outline=INK)
    for x in range(42, 54, 3): d.line([(x, 46), (x + 1, 43)], fill=p.C((70, 150, 80)))

def house_parks(p, I, back):
    d = p.d
    p.gable(2, 61, 1, 13, I["roof"], peak_w=22)
    p.texture((4, 13, 59, 54), "board", I["wall"])
    d.line([(5, 32), (58, 32)], fill=p.C(I["trim"]))           # floor line between stories
    p.foundation(4, 59)
    p.eave = 14
    for x in (8, 26, 44):                                       # upstairs: three windows, one with a drawing taped up
        p.window(x, 17, x + 10, 27, I["trim"], "cross", box=False, curtains=(120, 180, 255))
    d.rectangle([28, 19, 31, 22], fill=p.C((255, 255, 255))); d.point((29, 20), fill=p.C((230, 60, 60)))
    p.window(8, 36, 20, 46, I["trim"], "cross", shutters=darker(I["roof"], 0.9))
    p.window(44, 36, 56, 46, I["trim"], "cross", shutters=darker(I["roof"], 0.9))
    if not back:
        p.door(28, 37, 36, 54, (60, 110, 170), I["trim"], "panel", glass=True)
        p.plaque(27, 28, I["num"])
        p.lamp(25, 38)
        # chalk drawings on the path (sun + hopscotch)
        for c, (x, y) in zip([(255, 230, 90), (255, 140, 200), (140, 220, 255)], ((22, 55), (38, 55), (41, 55))):
            d.point((x, y), fill=p.C(c))
    else:
        p.door(29, 39, 35, 54, (60, 110, 170), I["trim"], "plain")

def house_theo(p, I, back):
    d = p.d
    # narrow brick townhouse
    d.rectangle([9, 2, 54, 7], fill=p.C(I["roof"]), outline=INK)                      # cornice
    for x in range(11, 53, 3): d.point((x, 6), fill=p.C(lighter(I["roof"], 1.4)))
    p.roof = (9, 2, 54, 7)
    p.texture((10, 7, 53, 54), "brick", I["wall"])
    p.foundation(10, 53)
    p.eave = 8
    p.window(14, 11, 23, 22, I["trim"], "tall", box=False, curtains=(140, 60, 200))
    p.window(40, 11, 49, 22, I["trim"], "tall", box=False, curtains=(140, 60, 200))
    p.window(27, 11, 36, 22, I["trim"], "tall", box=False, curtains=(140, 60, 200))
    # balcony with railing (string lights when vivid)
    d.rectangle([12, 25, 51, 26], fill=p.C((50, 50, 56)), outline=INK)
    for x in range(13, 51, 2): d.line([(x, 27), (x, 30)], fill=p.C((50, 50, 56)))
    d.line([(12, 30), (51, 30)], fill=p.C((50, 50, 56)))
    if p.s >= 1:
        for x in range(13, 51, 3): d.point((x, 24 + (x // 3) % 2), fill=[(255, 220, 120, 255), (255, 120, 200, 255), (130, 220, 255, 255)][x % 3])
    p.window(14, 34, 23, 45, I["trim"], "tall", box=True, curtains=(140, 60, 200))
    p.window(40, 34, 49, 45, I["trim"], "tall", box=True, curtains=(140, 60, 200))
    if not back:
        # stoop: three steps up to the door
        p.door(28, 35, 36, 50, (40, 40, 60), I["trim"], "panel", glass=True)
        for i, y in enumerate((51, 53, 55)): d.rectangle([26 - i, y - 1, 38 + i, y], fill=p.C((170, 165, 160)), outline=INK)
        p.plaque(38, 32, I["num"], bg=(40, 40, 60), fg=(255, 220, 120))
    else:
        p.door(29, 38, 35, 54, (40, 40, 60), I["trim"], "plain")

def house_kessler(p, I, back):
    d = p.d
    p.gable(3, 60, 4, 18, I["roof"])
    # neat little pediment over the door with two columns
    p.texture((5, 18, 58, 54), "lap", I["wall"])
    p.foundation(5, 58)
    p.eave = 19
    if not back:
        d.polygon([(24, 31), (32, 25), (40, 31)], fill=p.C(I["trim"]), outline=INK)
        for x in (24, 39): d.rectangle([x, 32, x + 1, 53], fill=p.C(I["trim"]), outline=INK)
        p.door(28, 35, 36, 54, (30, 70, 50), I["trim"], "panel")
        p.plaque(30, 27, I["num"], bg=(30, 70, 50), fg=(240, 220, 120))
    else:
        p.door(29, 38, 35, 54, (30, 70, 50), I["trim"], "plain")
    # perfectly symmetrical windows with lace (white curtains)
    for x in (9, 44):
        p.window(x, 23, x + 10, 34, I["trim"], "grid", shutters=(40, 60, 90), box=False, curtains=(250, 250, 250))
    # trimmed hedges + picket fence along the front
    for x in (6, 45):
        d.rounded_rectangle([x, 42, x + 13, 52], 3, fill=p.C((50, 120, 60)), outline=INK)
        d.point((x + 4, 45), fill=p.C((80, 160, 90))); d.point((x + 9, 47), fill=p.C((80, 160, 90)))
    for x in range(4, 60, 3):
        if 22 <= x <= 41: continue
        d.line([(x, 49), (x, 55)], fill=p.C((250, 250, 250))); d.point((x, 48), fill=p.C((250, 250, 250)))
    d.line([(4, 52), (60, 52)], fill=p.C((235, 235, 235)))
    # the gnome
    d.polygon([(20, 50), (22, 46), (24, 50)], fill=p.C((220, 40, 40)), outline=INK)
    d.rectangle([21, 50, 23, 54], fill=p.C((60, 100, 200)))
    d.point((22, 50), fill=p.C((250, 220, 190)))

def house_rourke(p, I, back):
    d = p.d
    # flat-roof brick rental: parapet, AC unit, rusty downspout
    d.rectangle([3, 8, 60, 12], fill=p.C(darker(I["roof"], 0.9)), outline=INK)
    d.rectangle([48, 3, 57, 8], fill=p.C((170, 175, 180)), outline=INK)            # rooftop AC
    for x in range(50, 56, 2): d.line([(x, 4), (x, 7)], fill=p.C((120, 124, 130)))
    p.roof = (3, 3, 60, 12)
    p.texture((4, 12, 59, 54), "brick", mix(I["wall"], (190, 110, 80), 0.6))
    p.foundation(4, 59)
    p.eave = 13
    d.line([(58, 12), (58, 53)], fill=p.C((120, 90, 70)), width=2)                  # downspout
    for x in (8, 42):                                                              # one window has a broken blind
        p.window(x, 16, x + 13, 27, (200, 196, 186), "single", box=False, curtains=None)
        d.line([(x + 1, 18), (x + 12, 18)], fill=p.C((230, 225, 210))); d.line([(x + 1, 20), (x + 9, 21)], fill=p.C((230, 225, 210)))
    p.window(8, 33, 21, 43, (200, 196, 186), "single", box=False, curtains=None)
    # wall AC unit dripping
    d.rectangle([44, 33, 54, 39], fill=p.C((190, 192, 196)), outline=INK)
    for x in range(45, 54, 2): d.point((x, 35), fill=p.C((120, 124, 130)))
    d.point((49, 41), fill=p.C((120, 160, 220)))
    if not back:
        p.door(28, 36, 36, 54, (90, 90, 96), (200, 196, 186), "modern")
        p.plaque(38, 36, I["num"], bg=(200, 196, 186))
        # mailbox stuffed with letters
        d.rectangle([22, 39, 26, 44], fill=p.C((60, 60, 66)), outline=INK)
        d.line([(23, 38), (25, 37)], fill=p.C((250, 250, 245)))
    else:
        p.door(29, 39, 35, 54, (90, 90, 96), (200, 196, 186), "plain")

def house_home(p, I, back):
    d = p.d
    p.gable(8, 56, 10, 22, I["roof"])
    p.texture((10, 22, 54, 54), "board", I["wall"])
    p.foundation(10, 54)
    p.eave = 23
    # her own place: the windows stay dark, the lamp stays off, mail piles up
    p.window(14, 28, 25, 38, I["trim"], "cross", box=False, dark=p.s < 3, curtains=None)
    p.window(40, 28, 50, 38, I["trim"], "cross", box=False, dark=p.s < 2, curtains=None)
    if not back:
        p.door(28, 36, 36, 54, (70, 60, 90), I["trim"], "panel")
        p.plaque(38, 40, I["num"])
        p.lamp(24, 38, always_off=True)
        for i in range(3): d.rectangle([30 + i * 2, 53 - i, 33 + i * 2, 54 - i], fill=p.C((245, 242, 230)), outline=INK)   # mail on the step
        d.rectangle([38, 47, 46, 53], fill=p.C((70, 60, 60)), outline=INK)                    # doormat... "WELCOME"
        d.line([(40, 50), (44, 50)], fill=p.C((150, 130, 110)))
    else:
        p.door(29, 39, 35, 54, (70, 60, 90), I["trim"], "plain")

BUILD = {"nate_1_elm": house_nate, "june_14_elm": house_june, "dana_7_elm": house_dana, "parks_22_elm": house_parks,
         "theo_5_willow": house_theo, "kessler_9_river": house_kessler, "rourke_3_river": house_rourke, "home_12_mill": house_home}

def draw_house(hid, info, s, back=False):
    rnd = random.Random(sum(map(ord, hid)) * 100 + s * 31 + (7 if back else 0))
    img = Image.new("RGBA", (W, H), CLEAR)
    p = Painter(img, s, rnd)
    p.roof = (0, 0, W, 14); p.eave = 16
    BUILD[hid](p, info, back)
    d = p.d
    draw_prop(d, info["prop"], s, p.C)
    p.draw_plaques()
    if back:   # back yard bits so the south-side houses don't look like a copy of the front
        d.rectangle([47, 49, 51, 54], fill=p.C((90, 110, 100)), outline=INK)     # trash can
        d.line([(47, 50), (51, 50)], fill=INK)

    # --- vivid extras ---
    if s >= 1:   # flowers along the front
        for i in range([0, 3, 6, 10][s]):
            fx = 6 + (i * 37) % 52
            if 24 <= fx <= 40: fx += 18
            if fx > 58: continue
            d.point((fx, 53), fill=[(255, 90, 160, 255), (255, 220, 60, 255), (255, 140, 60, 255)][i % 3])
            d.point((fx, 54), fill=(60, 150, 60, 255))
    if s >= 3:   # string lights under the eave + sparkles
        x0, _, x1, _ = p.roof
        for x in range(int(x0) + 3, int(x1) - 2, 3):
            d.point((x, p.eave + (1 if (x // 3) % 2 else 0)), fill=[(255, 230, 120, 255), (255, 120, 160, 255), (140, 220, 255, 255)][(x // 3) % 3])
        for _ in range(6):
            d.point((rnd.randint(2, 61), rnd.randint(2, 50)), fill=(255, 250, 200, 255))

    # --- faded damage ---
    if s <= -1 and p.windows:   # a crack running from the first window
        x0, y0, x1, y1 = p.windows[0]
        d.line([(x1 + 2, y0), (x1 + 5, y0 + 6), (x1 + 3, y1 + 4)], fill=(110, 110, 118, 255))
    if s <= -2:
        if len(p.windows) > 1:   # board up the last window
            x0, y0, x1, y1 = p.windows[-1]
            for y in range(y0 + 2, y1, 4):
                d.line([(x0 - 1, y + 1), (x1 + 1, y - 1)], fill=(125, 105, 85, 255), width=2)
        rx0, ry0, rx1, ry1 = p.roof   # missing chunk off the right side of the roof
        d.polygon([(rx1 - 10, ry0), (rx1 + 1, ry0), (rx1 + 1, ry1), (rx1 - 6, ry1)], fill=CLEAR)
        d.line([(rx1 - 10, ry0), (rx1 - 6, ry1)], fill=INK)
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
    return img

def draw_prop(d, prop, s, C):
    """the clue on each order slip; drawn on both the front and the back so it's always findable"""
    if prop == "garden":
        for i in range(4):
            gx = 8 + i * 4
            d.rectangle([gx, 48, gx + 2, 54], fill=C((40, 130, 40)), outline=C((25, 90, 30)))
            if s >= -1:
                d.point((gx + 1, 49), fill=C((230, 50, 40))); d.point((gx + 1, 52), fill=C((250, 140, 30)))
        d.line([(6, 55), (24, 55)], fill=C((110, 75, 45)))
        for x in range(6, 25, 3): d.line([(x, 51), (x, 55)], fill=C((240, 235, 220)))    # tiny garden fence
    elif prop == "bikes":
        for bx, col in ((42, (220, 40, 40)), (51, (40, 120, 230))):
            d.ellipse([bx, 49, bx + 4, 53], outline=C((40, 40, 40)))
            d.ellipse([bx + 5, 49, bx + 9, 53], outline=C((40, 40, 40)))
            d.line([(bx + 2, 51), (bx + 5, 47), (bx + 7, 51)], fill=C(col))
            d.line([(bx + 5, 47), (bx + 6, 45)], fill=C((40, 40, 40)))
    elif prop == "posters":   # posters in the ground floor windows (band names in pixels)
        for x, c in ((15, (250, 70, 70)), (41, (60, 60, 230))):
            d.rectangle([x, 35, x + 7, 43], fill=C(c), outline=INK)
            d.line([(x + 1, 37), (x + 6, 37)], fill=C((250, 230, 80)))
            d.point((x + 3, 40), fill=C((255, 255, 255))); d.point((x + 4, 41), fill=C((255, 255, 255)))
    elif prop == "nosolicit":
        d.rectangle([29, 37, 35, 41], fill=C((250, 250, 245)), outline=INK)       # sign right on the door
        d.line([(30, 38), (34, 38)], fill=C((220, 30, 30))); d.line([(30, 40), (33, 40)], fill=C((60, 60, 60)))
    elif prop == "forrent":
        d.line([(16, 42), (16, 55)], fill=C((110, 80, 50)), width=2)
        d.rectangle([9, 41, 24, 49], fill=C((230, 40, 40)), outline=INK)
        d.rectangle([11, 43, 22, 47], fill=C((250, 250, 250)))
        d.line([(12, 45), (21, 45)], fill=C((60, 60, 60)))
    elif prop == "scooter":
        d.ellipse([8, 50, 13, 55], fill=INK); d.ellipse([18, 50, 23, 55], fill=INK)
        d.point((10, 52), fill=C((160, 160, 160))); d.point((20, 52), fill=C((160, 160, 160)))
        d.polygon([(10, 50), (21, 50), (19, 45), (13, 45)], fill=C((220, 40, 40)), outline=INK)
        d.line([(21, 50), (22, 42)], fill=INK)
        d.rectangle([14, 41, 19, 44], fill=C((240, 200, 60)), outline=INK)
    elif prop == "hoop":
        pass   # drawn with the house (it hangs over the garage)
    elif prop == "cactus":   # in the right window, still alive even when nothing else is
        d.rectangle([44, 31, 46, 36], fill=C((60, 150, 70)))
        d.rectangle([42, 32, 43, 34], fill=C((60, 150, 70))); d.rectangle([47, 31, 48, 33], fill=C((60, 150, 70)))
        d.rectangle([43, 36, 47, 37], fill=C((180, 90, 50)))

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
