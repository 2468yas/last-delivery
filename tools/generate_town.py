# Bellrum town generator (Shubh, round 4): turns the world atlas map into the game's town.
#
# One layout, defined below in world units (1 unit = 16 pixels), becomes:
#   LastDelivery/Assets/Resources/Town/town.json         walk grid, terrain zones, houses, buildings,
#                                                         trees, lamps, props, car roads, crosswalks...
#                                                         (read by TownMap at runtime and TownSetup in the editor)
#   LastDelivery/Assets/Resources/Art/Town/ground_C_R.png baked roads, sidewalks, hill, park, pond, river,
#                                                         bridge (1024 px chunks, drawn over the grass)
#   LastDelivery/Assets/Resources/Art/Town/*.png          downtown buildings, fog, the bridge gate,
#                                                         the unknown house past the bridge, the minimap
#   tools/town_preview.png                                a picture of the whole town to check the layout
#
# Areas (from docs/concepts world atlas):
#   Downtown      flat street grid around Corner Slice, the only streets with traffic
#   Bell Hill     narrow switchback road up to June's cottage: the stack leans downhill, turns jolt it
#   Willow Pond   calm park, the stack barely wobbles; Theo lives on the far side of the pond
#   Pine Ave      the road that loops back onto Main St (it shouldn't)
#   Riverside Ln  winds south past Rourke's and Kessler's into the fog
#   Mill Rd       Main St's east end, past her own place to Mill Bridge (closed until Friday)
#
# Uses the street textures from Yasin's generate_art_v2.py (Resources/Art/Street/tile_*.png),
# so the town matches the art pass. Run from the repo root:  python tools/generate_town.py
# Needs Pillow and numpy:  pip install pillow numpy
import json, math, os, random
import numpy as np
from PIL import Image, ImageDraw

ROOT = "LastDelivery/Assets"
OUT_JSON = f"{ROOT}/Resources/Town/town.json"
OUT_ART = f"{ROOT}/Resources/Art/Town"
STREET_ART = f"{ROOT}/Resources/Art/Street"
HOUSE_ART = f"{ROOT}/Resources/Art/Houses"
PREVIEW = "tools/town_preview.png"
os.makedirs(os.path.dirname(OUT_JSON), exist_ok=True)
os.makedirs(OUT_ART, exist_ok=True)
rng = random.Random(385)

PPU = 16
XMIN, YMIN, XMAX, YMAX = -50.0, -52.0, 74.0, 48.0
CELL = 0.5
GW, GH = int((XMAX - XMIN) / CELL), int((YMAX - YMIN) / CELL)
ROAD = 1.6          # half width of a street's asphalt
WALK = 0.9          # sidewalk width
HILL = 1.3          # half width of the hill road
CHUNK = 1024

# ======================================================================================
# layout
# ======================================================================================
MAIN_Y, ELM_Y = 8.0, -8.0
HILL_X, CENTER_X, EAST_X = -14.0, -4.0, 14.0
NORTH_FRONT = lambda y: y + ROAD + WALK        # where a building north of a street stands
SOUTH_BACK = lambda y: y - ROAD - WALK         # roof line of a building south of a street

def arc(cx, cy, r, a0, a1, n=14):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]

# streets: asphalt + sidewalks. "cars": traffic drives along it (east-west streets only)
STREETS = [
    dict(name="Main St", pts=[(-36, MAIN_Y), (43.5, MAIN_Y)], cars=True),
    dict(name="Elm St", pts=[(-36, ELM_Y), (40, ELM_Y)], cars=True),
    dict(name="Pine Ave", pts=arc(-36, 0, 8, 90, 270), cars=False),
    dict(name="Hill Rd", pts=[(HILL_X, -19), (HILL_X, 14)], cars=False),
    dict(name="Center St", pts=[(CENTER_X, ELM_Y), (CENTER_X, MAIN_Y)], cars=False),
    dict(name="East Ave", pts=[(EAST_X, MAIN_Y), (EAST_X, ELM_Y)], cars=False),
    dict(name="Riverside Ln", pts=[(EAST_X, ELM_Y), (EAST_X, -16), (19, -24), (22, -34), (22, -48)], cars=False),
]
# Bell Hill switchbacks (narrow, no sidewalks). Each leg climbs; "down" is which way the stack leans.
SWITCHBACKS = [(-14, 14), (-14, 19), (-28, 21), (-28, 25), (-16, 27), (-16, 31), (-26, 33), (-26, 36)]
PLATEAU = (-26.0, 38.0, 3.2)
# past the bridge: a path into the fog (only walkable on Friday, when the gate opens)
FOG_PATH = [(55.5, 8), (60, 9.5), (65, 12)]

RIVER = [(57, 50), (52.5, 30), (49.5, 8), (47, -15), (45, -55)]
RIVER_HALF = 4.0
BRIDGE = (43.5, 55.5, 6.3, 9.7)            # x0, x1, y0, y1
GATE = (43.5, 44.6, 5.8, 10.2)
PARK = (-24.0, -29.0, 15.0, 14.0)          # ellipse cx, cy, rx, ry
POND = (-24.0, -27.5, 8.0, 4.5)
HILL_SHAPE = (-21.0, 29.0, 17.0, 14.0)     # where the hill is drawn (ellipse)

# crosswalks: (x, y, horizontal_street?) at the middle of each band
CROSSWALKS = []
for sx in (HILL_X, CENTER_X, EAST_X):
    for sy in (MAIN_Y, ELM_Y):
        if sx == CENTER_X or sy == MAIN_Y or sx == EAST_X or sx == HILL_X:
            for side in (-1, 1):
                CROSSWALKS.append((sx + side * 3.8, sy, True))      # across the east-west street
            for side in (-1, 1):
                if (sy == MAIN_Y and side > 0 and sx != HILL_X) or (sy == ELM_Y and side < 0 and sx == CENTER_X):
                    continue                                        # no street arm there
                CROSSWALKS.append((sx, sy + side * 3.8, False))     # across the north-south street
CROSSWALKS += [(5, ELM_Y, True), (5, MAIN_Y, True), (36, MAIN_Y, True), (-30, ELM_Y, True), (26, ELM_Y, True)]

# houses: id, shown address, resident, x, base y, front/back, area
HOUSES = [
    dict(id="nate_1_elm", address="1 Elm St", resident="Nate", x=20, side="north", street=ELM_Y, area="Elm St"),
    dict(id="dana_7_elm", address="7 Elm St", resident="Dana", x=8, side="south", street=ELM_Y, area="Elm St"),
    dict(id="parks_22_elm", address="22 Hill Rd", resident="The Parks", x=-8.2, side="north", street=MAIN_Y, area="Main St"),
    dict(id="home_12_mill", address="12 Mill Rd", resident="???", x=35, side="north", street=MAIN_Y, area="Mill Rd"),
    dict(id="june_14_elm", address="14 Bell Hill", resident="June", x=-26, base=40.4, area="Bell Hill"),
    dict(id="theo_5_willow", address="5 Willow Ln", resident="Theo", x=-24, base=-40.0, area="Willow Pond"),
    dict(id="rourke_3_river", address="3 Riverside", resident="Mr. Rourke", x=27.5, base=-21.0, area="Riverside Ln", drive=(19.0, -21.35)),
    dict(id="kessler_9_river", address="9 Riverside", resident="Mr. Kessler", x=30.5, base=-37.0, area="Riverside Ln", drive=(23.8, -37.35)),
]
HOUSE_W, HOUSE_H = 4.0, 3.5
SHOP = dict(x=5.0, base=NORTH_FRONT(ELM_Y), w=5.0, h=3.75)

# downtown buildings that aren't deliveries (art made below)
BUILDINGS = [
    dict(sprite="bld_library", x=5.0, side="north", street=MAIN_Y, label="Library"),
    dict(sprite="bld_diner", x=-9.0, side="north", street=ELM_Y, label="Diner"),
    dict(sprite="bld_gas", x=-25.0, side="north", street=ELM_Y, label="Gas"),
    dict(sprite="bld_laundromat", x=26.6, side="north", street=ELM_Y, label="Laundromat"),
    dict(sprite="bld_hardware", x=21.0, side="north", street=MAIN_Y, label="Hardware"),
    dict(sprite="bld_boarded_back", x=-6.0, side="south", street=ELM_Y, label="?????"),
    dict(sprite="bld_bakery_back", x=24.0, side="south", street=ELM_Y, label="Bakery"),
]
BUILDING_SIZES = {"bld_library": (6, 4.5), "bld_diner": (4.5, 3.5), "bld_gas": (6, 3.75), "bld_laundromat": (4.5, 3.5),
                  "bld_hardware": (5, 3.75), "bld_boarded_back": (4.5, 3.5), "bld_bakery_back": (4.5, 3.5)}

# ======================================================================================
# geometry helpers (vectorised over a grid of world points)
# ======================================================================================
def seg_dist(px, py, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    L2 = dx * dx + dy * dy
    t = np.clip(((px - ax) * dx + (py - ay) * dy) / L2, 0, 1)
    qx, qy = ax + t * dx, ay + t * dy
    return np.hypot(px - qx, py - qy), t

def poly_dist(px, py, pts):
    best = np.full(px.shape, 1e9); along = np.zeros(px.shape); seg = np.zeros(px.shape, dtype=int)
    run = 0.0
    for i in range(len(pts) - 1):
        d, t = seg_dist(px, py, pts[i], pts[i + 1])
        L = math.dist(pts[i], pts[i + 1])
        m = d < best
        best = np.where(m, d, best); along = np.where(m, run + t * L, along); seg = np.where(m, i, seg)
        run += L
    return best, along, seg

def ellipse(px, py, e):
    cx, cy, rx, ry = e
    return ((px - cx) / rx) ** 2 + ((py - cy) / ry) ** 2

def in_rect(px, py, r):
    x0, x1, y0, y1 = r
    return (px >= x0) & (px <= x1) & (py >= y0) & (py <= y1)

def crosswalk_rect(cw):
    x, y, horiz = cw
    return (x - 1.1, x + 1.1, y - ROAD, y + ROAD) if horiz else (x - ROAD, x + ROAD, y - 1.1, y + 1.1)

def house_rect(h):
    x0 = h["x"] - HOUSE_W / 2
    if h.get("side") == "south":
        top = SOUTH_BACK(h["street"]) - 0.1
        return (x0, x0 + HOUSE_W, top - HOUSE_H, top)
    base = h["base"] if "base" in h else NORTH_FRONT(h["street"])
    return (x0, x0 + HOUSE_W, base, base + HOUSE_H)

def building_rect(b):
    w, hgt = BUILDING_SIZES[b["sprite"]]
    if b["side"] == "south":
        top = SOUTH_BACK(b["street"]) - 0.1
        return (b["x"] - w / 2, b["x"] + w / 2, top - hgt, top)
    base = NORTH_FRONT(b["street"])
    return (b["x"] - w / 2, b["x"] + w / 2, base, base + hgt)

# ======================================================================================
# 1. walk grid + zones (cell centres)
# ======================================================================================
gx = XMIN + (np.arange(GW) + 0.5) * CELL
gy = YMIN + (np.arange(GH) + 0.5) * CELL
PX, PY = np.meshgrid(gx, gy)                         # row 0 = bottom (YMIN)

walk = np.full(PX.shape, ".", dtype="<U1")
zone = np.full(PX.shape, "0", dtype="<U1")

# park first (streets and water go on top)
park = ellipse(PX, PY, PARK) <= 1.0
walk[park] = "p"; zone[park] = "P"

for s in STREETS:
    d, _, _ = poly_dist(PX, PY, s["pts"])
    side = (d <= ROAD + WALK) & (walk != "r")
    walk[side & (walk != "p")] = "s"
    walk[side & park] = "s"
    walk[d <= ROAD] = "r"
    z = "L" if s["name"] == "Pine Ave" else "R" if s["name"] == "Riverside Ln" else "D"
    zone[(d <= ROAD + WALK) & ~park] = z
# Mill Rd: Main St east of the downtown blocks
zone[(zone == "D") & (PX > 30.5) & (np.abs(PY - MAIN_Y) < 3)] = "M"
zone[(zone == "R") & (PY > ELM_Y - 2.6)] = "D"       # the top of Riverside is still downtown

# Bell Hill: narrow road, plateau, and which way each leg leans
hd, _, hseg = poly_dist(PX, PY, SWITCHBACKS)
hill_cells = hd <= HILL
plateau = np.hypot(PX - PLATEAU[0], PY - PLATEAU[1]) <= PLATEAU[2]
walk[hill_cells | plateau] = "h"
leg_lean = []
for i in range(len(SWITCHBACKS) - 1):
    (ax, ay), (bx, by) = SWITCHBACKS[i], SWITCHBACKS[i + 1]
    if abs(bx - ax) < 1: leg_lean.append("N")              # straight up: wobble, no sideways lean
    else: leg_lean.append("E" if ax > bx else "W")          # climbing west = the stack slides back east
for i, c in enumerate(leg_lean):
    zone[hill_cells & (hseg == i)] = c
zone[plateau] = "T"
zone[(walk == "s") & (zone == "D") & (PY > 11) & (np.abs(PX - HILL_X) < 3)] = "N"   # top of Hill Rd starts to climb

# crosswalks replace asphalt
for cw in CROSSWALKS:
    m = in_rect(PX, PY, crosswalk_rect(cw)) & (walk == "r")
    walk[m] = "c"

# driveways down to Riverside Ln
for h in HOUSES:
    if "drive" in h:
        x0, y = h["drive"]
        m = in_rect(PX, PY, (x0, h["x"] + 0.6, y - 0.6, y + 0.6)) & (walk == ".")
        walk[m] = "d"; zone[m] = "R"

# water, bridge, gate, fog path
pond = ellipse(PX, PY, POND) <= 1.0
walk[pond] = "w"
rd, _, _ = poly_dist(PX, PY, RIVER)
river = rd <= RIVER_HALF
walk[river] = "w"
fd, _, _ = poly_dist(PX, PY, FOG_PATH)
fogpath = (fd <= 1.1) & ~river
walk[fogpath] = "f"; zone[fogpath] = "F"
bridge = in_rect(PX, PY, BRIDGE)
walk[bridge] = "b"; zone[bridge] = "B"
gate = in_rect(PX, PY, GATE)
walk[gate] = "g"; zone[gate] = "B"

# buildings, houses and Corner Slice are solid
for h in HOUSES: walk[in_rect(PX, PY, house_rect(h))] = "."
for b in BUILDINGS: walk[in_rect(PX, PY, building_rect(b))] = "."
walk[in_rect(PX, PY, (SHOP["x"] - SHOP["w"] / 2, SHOP["x"] + SHOP["w"] / 2, SHOP["base"], SHOP["base"] + SHOP["h"]))] = "."

# trees (solid trunks): around the park, on lawns, at the hill's foot, along Riverside
TREES = []
for i in range(14):
    a = i / 14 * 2 * math.pi + 0.2
    x, y = PARK[0] + (PARK[2] - 1.4) * math.cos(a), PARK[1] + (PARK[3] - 1.4) * math.sin(a)
    if abs(x - HILL_X) < 3.5 and y > PARK[1]: continue          # keep the park entrance clear
    TREES.append((round(x, 2), round(y, 2)))
TREES += [(-34, 12.5), (-30, 13.2), (-26, 12.4), (-22, 13.0), (-18.5, 12.6),   # under Bell Hill
          (-42, 0), (-39, 4), (-39, -4),                                     # inside the loop
          (11, 12.3), (27.2, 12.4), (30.5, 12.0), (40.5, 12.6),              # north of Main
          (-1, -12.5), (2, -13.2), (14.5, -12.2) if False else (11, -12.6),  # south of Elm
          (31, -12.6), (35, -13.2), (38.5, -12.4),
          (26, -27), (30, -29), (17.5, -30), (16.5, -38), (28, -43), (19, -45), (33, -32),
          (-6, 18), (-4, 22), (-8, 24), (-36, 22), (-37, 30), (-33, 37), (-12, 36), (-10, 31)]
# a scatter of extra trees on the empty lawns, so the town doesn't look like a board game
def lawn_clear(x, y, r):
    i0, j0 = int((y - YMIN) / CELL), int((x - XMIN) / CELL)
    k = int(r / CELL)
    if i0 - k < 0 or j0 - k < 0 or i0 + k >= GH or j0 + k >= GW: return False
    return bool(np.all(walk[i0 - k:i0 + k + 1, j0 - k:j0 + k + 1] == "."))
extra, tries = 0, 0
while extra < 85 and tries < 6000:
    tries += 1
    x, y = rng.uniform(XMIN + 5, XMAX - 6), rng.uniform(YMIN + 5, YMAX - 6)
    if ellipse(np.array(x), np.array(y), HILL_SHAPE) <= 1.0 and rng.random() < 0.6: continue
    if not lawn_clear(x, y, 2.2): continue
    if any(math.dist((x, y), t) < 3.2 for t in TREES): continue
    if any(in_rect(np.array(x), np.array(y), (r[0] - 1, r[1] + 1, r[2] - 1, r[3] + 1.5)) for r in [house_rect(h) for h in HOUSES] + [building_rect(b) for b in BUILDINGS]): continue
    TREES.append((round(x, 2), round(y, 2))); extra += 1
TREE_FOOT = (0.45, 0.35)
trees_ok = []
for (x, y) in TREES:
    i, j = int((y - YMIN) / CELL), int((x - XMIN) / CELL)
    if not (0 <= i < GH and 0 <= j < GW): continue
    if walk[i, j] not in ".p": continue                         # never on a street
    if any(x0 - 0.75 < x < x1 + 0.75 and y0 - 2.0 < y < y1 for (x0, x1, y0, y1)
           in [house_rect(h) for h in HOUSES] + [building_rect(b) for b in BUILDINGS]): continue   # never covering a house
    trees_ok.append((x, y))
    walk[in_rect(PX, PY, (x - TREE_FOOT[0], x + TREE_FOOT[0], y - 0.1, y + TREE_FOOT[1] * 2))] = "."
TREES = trees_ok

# doors stay open (the player stands here to deliver)
def house_door(h):
    x0, x1, y0, y1 = house_rect(h)
    if h.get("side") == "south":
        return (h["x"], h["street"] - ROAD - WALK / 2)            # the mailbox, on the sidewalk
    return (h["x"], y0 - 0.3)

for h in HOUSES:
    dx, dy = house_door(h)
    i, j = int((dy - YMIN) / CELL), int((dx - XMIN) / CELL)
    if walk[i, j] in ".w":
        raise SystemExit(f"door of {h['id']} at {dx},{dy} is not reachable")
shop_door = (SHOP["x"], SHOP["base"] - 0.3)

# ======================================================================================
# 2. bake the ground (transparent where it's plain grass; the grass is a tinted tile in game)
# ======================================================================================
W, H = int((XMAX - XMIN) * PPU), int((YMAX - YMIN) * PPU)
px = XMIN + (np.arange(W) + 0.5) / PPU
py = YMAX - (np.arange(H) + 0.5) / PPU                     # image row 0 = top
X, Y = np.meshgrid(px, py)
img = np.zeros((H, W, 4), dtype=np.float32)

def tex(name, fallback):
    p = f"{STREET_ART}/{name}.png"
    if os.path.exists(p):
        return np.asarray(Image.open(p).convert("RGBA"), dtype=np.float32) / 255.0
    t = np.zeros((16, 16, 4), np.float32); t[...] = (*fallback, 1); return t

asphalt = tex("tile_asphalt", (0.44, 0.44, 0.46))
sidewalk = tex("tile_sidewalk", (0.82, 0.82, 0.82))
grass_t = tex("tile_grass", (0.84, 0.84, 0.84))

def sample(t):
    th, tw = t.shape[:2]
    ix = (np.arange(W) % tw)[None, :].repeat(H, 0)
    iy = (np.arange(H) % th)[:, None].repeat(W, 1)
    return t[iy, ix]

A = sample(asphalt); S = sample(sidewalk); G = sample(grass_t)

def paint(mask, rgba):
    rgba = np.asarray(rgba, np.float32)
    if rgba.ndim == 1: rgba = np.broadcast_to(rgba, img.shape)
    a = rgba[..., 3:4]
    img[mask] = img[mask] * (1 - a[mask]) + np.concatenate([rgba[..., :3], np.ones_like(a)], -1)[mask] * a[mask]

def solid(c, a=1.0): return np.array([c[0] / 255, c[1] / 255, c[2] / 255, a], np.float32)

noise = np.asarray(Image.effect_noise((W // 8 + 1, H // 8 + 1), 40).resize((W, H), Image.BILINEAR), np.float32) / 255.0

# Bell Hill: contour bands like the atlas (tan -> gold -> orange at the top), drawn over the grass
he = ellipse(X, Y, HILL_SHAPE)
for k, (lim, col) in enumerate([(1.0, (226, 206, 160)), (0.62, (232, 196, 128)), (0.34, (236, 178, 96)), (0.12, (232, 150, 80))]):
    m = he <= lim
    paint(m, solid(col, 0.9))
    edge = (he <= lim) & (he > lim - 0.035)
    paint(edge, solid((150, 110, 70), 0.55))
# little slope strokes
strokes = (he <= 1.0) & (((X * 3 + Y * 5).astype(int) % 23) == 0) & (noise > 0.55)
paint(strokes, solid((170, 130, 80), 0.6))

# park: brighter lawn, hedge ring, dirt path around the pond
pe = ellipse(X, Y, PARK)
paint(pe <= 1.0, solid((170, 230, 120), 0.35))
hedge = (pe > 1.0) & (pe <= 1.09)
hedge &= ~((np.abs(X - HILL_X) < ROAD + WALK + 0.3) & (Y > PARK[1]))
paint(hedge, solid((52, 112, 58), 1.0))
paint(hedge & (noise > 0.6), solid((76, 140, 72), 1.0))
po = ellipse(X, Y, POND)
ring = (po > 1.25) & (po <= 1.75)
paint(ring, solid((196, 168, 120), 0.95))
paint(ring & (noise > 0.65), solid((176, 148, 104), 1.0))
# a path from the hill road entrance to the pond ring, and around to Theo's door
for (a, b) in [((HILL_X, -19), (-17.5, -24)), ((-24, -33.6), (-27.4, -35)), ((-27.4, -35), (-27.4, -40.7)), ((-27.4, -40.7), (-24, -40.7))]:
    d, _ = seg_dist(X, Y, a, b)
    paint(d <= 0.7, solid((196, 168, 120), 0.95))

# streets (edges and curbs are only drawn where no other street covers them, so junctions stay clean)
DIST = [poly_dist(X, Y, s["pts"])[0] for s in STREETS]
def others(k, limit):
    m = np.ones(X.shape, bool)
    for j, dj in enumerate(DIST):
        if j != k: m &= dj > limit
    return m
for k, d in enumerate(DIST):
    side = (d <= ROAD + WALK) & (d > ROAD)
    paint(side, np.concatenate([S[..., :3], np.ones((H, W, 1), np.float32)], -1))
for k, d in enumerate(DIST):
    edge = (d <= ROAD + WALK) & (d > ROAD + WALK - 0.1) & others(k, ROAD + WALK - 0.1)
    paint(edge, solid((150, 150, 156)))
for k, d in enumerate(DIST):
    paint(d <= ROAD, np.concatenate([A[..., :3], np.ones((H, W, 1), np.float32)], -1))
for k, d in enumerate(DIST):
    curb = (d <= ROAD) & (d > ROAD - 0.11) & others(k, ROAD)
    paint(curb, solid((150, 150, 158)))
# lane dashes, but not inside intersections
centres = [poly_dist(X, Y, s["pts"])[0] for s in STREETS]
for k, s in enumerate(STREETS):
    d, along, _ = poly_dist(X, Y, s["pts"])
    near_other = np.zeros_like(d, dtype=bool)
    for j, c in enumerate(centres):
        if j != k: near_other |= c < ROAD + WALK + 0.6
    dash = (d < 0.07) & ((along % 3.0) < 1.25) & ~near_other
    paint(dash, solid((242, 228, 150)))

# crosswalk stripes
for cw in CROSSWALKS:
    x0, x1, y0, y1 = crosswalk_rect(cw)
    m = (X >= x0) & (X <= x1) & (Y >= y0 + 0.12) & (Y <= y1 - 0.12)
    stripes = (((Y - y0) % 0.45) < 0.25) if cw[2] else (((X - x0) % 0.45) < 0.25)
    paint(m & stripes, solid((240, 240, 240)))

# hill road (packed dirt-asphalt) and the plateau
hd2, along2, _ = poly_dist(X, Y, SWITCHBACKS)
plat = np.hypot(X - PLATEAU[0], Y - PLATEAU[1]) <= PLATEAU[2]
road_h = (hd2 <= HILL) | plat
paint(road_h, np.concatenate([A[..., :3] * 0.85 + np.array([0.12, 0.09, 0.05]), np.ones((H, W, 1), np.float32)], -1))
paint(road_h & ((hd2 > HILL - 0.14) & ~plat), solid((120, 96, 70)))
paint((hd2 < 0.06) & ((along2 % 2.0) < 0.6) & ~plat, solid((236, 220, 160)))

# driveways
for h in HOUSES:
    if "drive" in h:
        x0, y = h["drive"]
        m = (X >= x0) & (X <= h["x"] + 0.6) & (np.abs(Y - y) <= 0.6)
        paint(m, np.concatenate([S[..., :3], np.ones((H, W, 1), np.float32)], -1))

# water: pond and Mill River (sandy banks, waves)
rd2, ralong, _ = poly_dist(X, Y, RIVER)
bank = (rd2 <= RIVER_HALF + 0.8) & (rd2 > RIVER_HALF)
paint(bank, solid((214, 196, 150)))
water = rd2 <= RIVER_HALF
paint(water, solid((92, 160, 216)))
paint(water & (rd2 > RIVER_HALF - 0.5), solid((70, 132, 196)))
waves = water & (((ralong * 2.2 + rd2 * 3.1).astype(int) % 7) == 0) & (noise > 0.45)
paint(waves, solid((170, 214, 240)))
po2 = ellipse(X, Y, POND)
paint((po2 <= 1.25) & (po2 > 1.0), solid((214, 196, 150)))
paint(po2 <= 1.0, solid((104, 176, 222)))
paint((po2 <= 1.0) & (po2 > 0.82), solid((84, 150, 204)))
paint((po2 <= 0.8) & (((X * 4 + Y * 9).astype(int) % 17) == 0) & (noise > 0.5), solid((180, 222, 242)))

# Mill Bridge: planks + rails
br = (X >= BRIDGE[0]) & (X <= BRIDGE[1]) & (Y >= BRIDGE[2]) & (Y <= BRIDGE[3])
paint(br, solid((150, 104, 62)))
paint(br & (((X - BRIDGE[0]) % 0.5) < 0.07), solid((110, 74, 44)))
rails = br & ((Y - BRIDGE[2] < 0.25) | (BRIDGE[3] - Y < 0.25))
paint(rails, solid((88, 58, 36)))

# the path into the fog
fd2, _, _ = poly_dist(X, Y, FOG_PATH)
paint((fd2 <= 1.1) & ~water, np.concatenate([S[..., :3] * 0.9, np.ones((H, W, 1), np.float32)], -1))

# edges of her memory: the ground fades out toward the map border (the fog sprites go on top)
edge_dist = np.minimum.reduce([X - XMIN, XMAX - X, Y - YMIN, YMAX - Y])
fade = np.clip(edge_dist / 6.0, 0, 1)
img[..., 3] *= fade

out = (np.clip(img, 0, 1) * 255).astype(np.uint8)
ground = Image.fromarray(out, "RGBA")
cols, rows = math.ceil(W / CHUNK), math.ceil(H / CHUNK)
for c in range(cols):
    for r in range(rows):
        tile = Image.new("RGBA", (CHUNK, CHUNK), (0, 0, 0, 0))
        tile.paste(ground.crop((c * CHUNK, r * CHUNK, min(W, (c + 1) * CHUNK), min(H, (r + 1) * CHUNK))), (0, 0))
        tile.save(f"{OUT_ART}/ground_{c}_{r}.png")

# ======================================================================================
# 3. building art (same 16 px / unit pixel style as Corner Slice)
# ======================================================================================
FONT = {  # 3x5 pixel letters for the signs
    "A": "010101111101101", "B": "110101110101110", "C": "011100100100011", "D": "110101101101110", "E": "111100110100111",
    "F": "111100110100100", "G": "011100101101011", "H": "101101111101101", "I": "111010010010111", "K": "101101110101101",
    "L": "100100100100111", "M": "101111111101101", "N": "110101101101101", "O": "010101101101010", "P": "110101110100100",
    "R": "110101110101101", "S": "011100010001110", "T": "111010010010010", "U": "101101101101111", "W": "101101111111101",
    "Y": "101101010010010", "?": "111001010000010", " ": "000000000000000",
}

def sign_text(d, text, x, y, color):
    for k, ch in enumerate(text):
        bits = FONT.get(ch, FONT[" "])
        for i, b in enumerate(bits):
            if b == "1": d.point((x + k * 4 + i % 3, y + i // 3), fill=color)

INK = (30, 24, 36, 255)

def window(d, x, y, w, h, lit=(255, 214, 140, 255), frame=INK):
    d.rectangle([x, y, x + w, y + h], fill=frame)
    d.rectangle([x + 1, y + 1, x + w - 1, y + h - 1], fill=lit)
    d.line([(x + 1, y + 1), (x + w - 1, y + 1)], fill=(255, 240, 200, 255))

def shopfront(name, w, h, wall, trim, roof, sign, signbg, signfg, extra=None):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([1, 10, w - 2, h - 1], fill=wall + (255,), outline=INK)
    for yy in range(14, h - 1, 5): d.line([(2, yy), (w - 3, yy)], fill=tuple(int(c * 0.9) for c in wall) + (255,))
    d.rectangle([0, 2, w - 1, 11], fill=roof + (255,), outline=INK)
    tw = len(sign) * 4 + 3
    d.rectangle([w // 2 - tw // 2, 3, w // 2 + tw // 2, 10], fill=signbg + (255,), outline=INK)
    sign_text(d, sign, w // 2 - tw // 2 + 2, 4, signfg + (255,))
    door_x = w // 2 - 4
    d.rectangle([door_x, h - 16, door_x + 8, h - 1], fill=(70, 46, 32, 255), outline=INK)
    d.rectangle([door_x + 2, h - 14, door_x + 6, h - 8], fill=(255, 220, 160, 255))
    window(d, 4, h - 22, door_x - 9, 12)
    window(d, door_x + 13, h - 22, w - door_x - 18, 12)
    d.rectangle([1, h - 3, w - 2, h - 1], fill=trim + (255,))
    if extra: extra(d, w, h)
    im.save(f"{OUT_ART}/{name}.png")
    return im

def library_extra(d, w, h):
    for cx in (8, 18, w - 19, w - 9):
        d.rectangle([cx, 14, cx + 3, h - 3], fill=(236, 230, 214, 255), outline=INK)
    d.polygon([(2, 12), (w // 2, 0), (w - 3, 12)], fill=(200, 190, 170, 255), outline=INK)
    sign_text(d, "LIBRARY", w // 2 - 13, 6, INK)

def gas_extra(d, w, h):
    d.rectangle([w - 30, 14, w - 2, 18], fill=(220, 60, 50, 255), outline=INK)                # canopy
    for cx in (w - 26, w - 12):
        d.rectangle([cx, 18, cx + 3, h - 2], fill=(200, 200, 205, 255), outline=INK)
        d.rectangle([cx - 2, h - 14, cx + 5, h - 4], fill=(240, 200, 60, 255), outline=INK)  # pumps

def laundry_extra(d, w, h):
    for cx in (8, w - 16):
        d.ellipse([cx, h - 21, cx + 8, h - 13], fill=(200, 230, 250, 255), outline=INK)

def boarded_extra(d, w, h):
    for y in range(14, h - 4, 6):
        d.line([(3, y), (w - 4, y + 3)], fill=(150, 110, 70, 255), width=2)
    sign_text(d, "????", w // 2 - 8, 26, (220, 60, 160, 255))

def back_wall(name, w, h, wall, roof, sign=None, signfg=(240, 240, 240)):
    # the back of a building south of the street: roof, plain wall, a back door and a bin
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w - 1, 14], fill=roof + (255,), outline=INK)
    for x in range(3, w - 3, 6): d.line([(x, 2), (x, 12)], fill=tuple(int(c * 0.85) for c in roof) + (255,))
    d.rectangle([1, 14, w - 2, h - 1], fill=wall + (255,), outline=INK)
    d.rectangle([w - 16, h - 14, w - 9, h - 1], fill=(80, 70, 70, 255), outline=INK)
    d.rectangle([4, h - 9, 11, h - 1], fill=(70, 110, 80, 255), outline=INK)
    if sign: sign_text(d, sign, 4, 20, signfg + (255,))
    im.save(f"{OUT_ART}/{name}.png")
    return im

def px_size(name): w, h = BUILDING_SIZES[name]; return int(w * PPU), int(h * PPU)

shopfront("bld_library", *px_size("bld_library"), (180, 170, 150), (120, 110, 100), (150, 140, 125), "", (150, 140, 125), INK[:3], library_extra)
shopfront("bld_diner", *px_size("bld_diner"), (120, 200, 200), (230, 230, 240), (200, 60, 70), "DINER", (240, 240, 240), (200, 50, 60))
shopfront("bld_gas", *px_size("bld_gas"), (230, 230, 220), (80, 80, 90), (60, 120, 200), "GAS", (240, 200, 60), (40, 40, 60), gas_extra)
shopfront("bld_laundromat", *px_size("bld_laundromat"), (170, 190, 240), (240, 240, 250), (90, 100, 170), "WASH", (250, 250, 255), (60, 80, 170), laundry_extra)
shopfront("bld_hardware", *px_size("bld_hardware"), (200, 120, 80), (90, 60, 40), (110, 80, 60), "TOOLS", (240, 220, 120), (80, 50, 30))
back_wall("bld_boarded_back", *px_size("bld_boarded_back"), (140, 140, 150), (90, 90, 100), "????", (220, 60, 160))
back_wall("bld_bakery_back", *px_size("bld_bakery_back"), (240, 210, 170), (170, 90, 70))

# fog puff (soft, drawn over the edges of the map)
fog = Image.new("RGBA", (64, 40), (0, 0, 0, 0))
for _ in range(14):
    cx, cy, r = rng.randint(14, 50), rng.randint(14, 26), rng.randint(8, 13)
    for yy in range(40):
        for xx in range(64):
            dd = math.hypot(xx - cx, (yy - cy) * 1.3)
            if dd < r:
                a = int(170 * (1 - dd / r) ** 0.6)
                old = fog.getpixel((xx, yy))
                fog.putpixel((xx, yy), (226, 228, 236, max(old[3], a)))
fog.save(f"{OUT_ART}/fog.png")

# bridge gate: striped barrier + CLOSED sign (stands across the bridge's west end)
g = Image.new("RGBA", (20, 64), (0, 0, 0, 0)); gd = ImageDraw.Draw(g)
gd.rectangle([8, 2, 11, 63], fill=(240, 240, 240, 255), outline=INK)
for yy in range(4, 62, 8): gd.rectangle([9, yy, 10, yy + 3], fill=(220, 50, 50, 255))
gd.rectangle([0, 18, 19, 30], fill=(220, 50, 50, 255), outline=INK)
sign_text(gd, "SHUT", 2, 22, (250, 250, 250, 255))
g.save(f"{OUT_ART}/gate.png")

# the last address: a house she can't quite remember (dashed outline, like the atlas legend)
u = Image.new("RGBA", (64, 56), (0, 0, 0, 0)); ud = ImageDraw.Draw(u)
pts = [(6, 24), (32, 4), (58, 24), (58, 54), (6, 54), (6, 24)]
for (a, b) in zip(pts, pts[1:]):
    n = int(math.dist(a, b))
    for k in range(n):
        if (k // 3) % 2 == 0:
            x = a[0] + (b[0] - a[0]) * k / n; y = a[1] + (b[1] - a[1]) * k / n
            ud.rectangle([x - 1, y - 1, x, y], fill=(200, 205, 220, 220))
sign_text(ud, "?", 30, 30, (200, 205, 220, 255))
u.save(f"{OUT_ART}/unknown_house.png")

# ======================================================================================
# 4. lamps, props, neon spots
# ======================================================================================
LAMPS, PROPS, NEON = [], [], []
def lawn_ok(x, y):
    i, j = int((y - YMIN) / CELL), int((x - XMIN) / CELL)
    return 0 <= i < GH and 0 <= j < GW and walk[i, j] == "."
for x in range(-32, 42, 9):
    for (sy, north) in ((MAIN_Y, True), (ELM_Y, True), (ELM_Y, False)):
        y = NORTH_FRONT(sy) + 0.4 if north else SOUTH_BACK(sy) - 0.3
        if lawn_ok(x, y + (0.5 if north else -0.5)): LAMPS.append((x, round(y, 2), north))
for (x, y) in [(HILL_X + 2.6, 0.5), (HILL_X - 2.6, -14), (EAST_X + 2.6, 0), (17.5, -14.5), (25, -30), (25.5, -44)]:
    if lawn_ok(x, y + 0.5): LAMPS.append((x, y, True))
# no lampposts standing on a shop front or a house: skip any that land inside (or right against) a footprint
def _blocked(x, y):
    rects = [building_rect(b) for b in BUILDINGS] + [house_rect(h) for h in HOUSES]
    rects.append((SHOP["x"] - SHOP["w"] / 2, SHOP["x"] + SHOP["w"] / 2, SHOP["base"], SHOP["base"] + SHOP["h"]))
    return any(x0 - 0.6 <= x <= x1 + 0.6 and y0 - 0.7 <= y <= y1 + 0.7 for (x0, x1, y0, y1) in rects)
LAMPS = [l for l in LAMPS if not _blocked(l[0], l[1])]

PROP_LIST = [("hydrant", 11.5, MAIN_Y, True), ("bench", 9.2, ELM_Y, True), ("busstop", -1.0, MAIN_Y, True),
             ("trashcan", 1.4, ELM_Y, True), ("bench", -20, MAIN_Y, False), ("flowers", -18, ELM_Y, True),
             ("bush", 16.5, MAIN_Y, True), ("fence", 31, MAIN_Y, True), ("trashcan", 33, ELM_Y, True),
             ("hydrant", -30.5, ELM_Y, False), ("bench", 2.5, MAIN_Y, False), ("flowers", 15.4, ELM_Y, False),
             ("parked_car", 39.5, MAIN_Y, False), ("bush", -33, MAIN_Y, False), ("fence", 18, ELM_Y, False)]
for (name, x, sy, north) in PROP_LIST:
    y = NORTH_FRONT(sy) if north else SOUTH_BACK(sy)
    if lawn_ok(x, y + (0.4 if north else -0.4)): PROPS.append(dict(name=name, x=x, y=y, north=north))
for (cx, cy, ns) in [(HILL_X, MAIN_Y, True), (CENTER_X, ELM_Y, True), (EAST_X, ELM_Y, False), (EAST_X, MAIN_Y, True), (HILL_X, ELM_Y, False)]:
    x, y = cx + 3.0, (NORTH_FRONT(cy) if ns else SOUTH_BACK(cy))
    if lawn_ok(x, y + (0.4 if ns else -0.4)): PROPS.append(dict(name="streetsign", x=x, y=y, north=ns))
MANHOLES = [(-24, MAIN_Y + 0.8), (10, ELM_Y - 0.8), (30, MAIN_Y - 0.8), (EAST_X + 0.8, -2), (-28, ELM_Y + 0.8)]
for b in BUILDINGS:
    if b["side"] == "north":
        w, hgt = BUILDING_SIZES[b["sprite"]]
        NEON.append((b["x"] + w / 2 - 0.6, NORTH_FRONT(b["street"]) + hgt - 0.9))
NEON += [(SHOP["x"] - 1.42, SHOP["base"] + 1.8), (SHOP["x"] + 1.7, SHOP["base"] + 1.8)]
NEON += [(x + 0.55, y + 1.35) for (x, y, n) in LAMPS if n][:8]

FOG = []
for x in np.arange(XMIN, XMAX + 1, 5.5):
    FOG.append((round(float(x), 1), YMIN + rng.uniform(0.5, 3), round(rng.uniform(2.2, 3.4), 2)))
    FOG.append((round(float(x), 1), YMAX - rng.uniform(0.5, 3), round(rng.uniform(2.2, 3.4), 2)))
for y in np.arange(YMIN, YMAX + 1, 5.5):
    FOG.append((XMIN + rng.uniform(0.5, 3), round(float(y), 1), round(rng.uniform(2.2, 3.4), 2)))
    FOG.append((XMAX - rng.uniform(0.5, 3), round(float(y), 1), round(rng.uniform(2.2, 3.4), 2)))
for k in range(16):   # thick fog past the bridge and down Riverside
    FOG.append((round(rng.uniform(58, 73), 1), round(rng.uniform(0, 26), 1), round(rng.uniform(2.4, 3.6), 2)))
for k in range(8):
    FOG.append((round(rng.uniform(14, 32), 1), round(rng.uniform(-51, -45), 1), round(rng.uniform(2.4, 3.6), 2)))

# ======================================================================================
# 5. minimap (2 px per unit) for the HUD
# ======================================================================================
MM = 2
mm = np.zeros((GH, GW, 3), np.uint8)
mm[...] = (62, 112, 66)
colors = {"r": (96, 96, 104), "c": (200, 200, 204), "s": (170, 170, 176), "d": (170, 170, 176), "p": (110, 170, 90),
          "h": (204, 158, 96), "b": (150, 104, 62), "g": (210, 60, 60), "w": (80, 150, 210), "f": (120, 120, 130)}
for k, v in colors.items(): mm[walk == k] = v
mm[(ellipse(PX, PY, HILL_SHAPE) <= 1.0) & (walk == ".")] = (178, 150, 100)
for r in [house_rect(h) for h in HOUSES] + [building_rect(b) for b in BUILDINGS]:
    mm[in_rect(PX, PY, r)] = (60, 50, 70)
mm[in_rect(PX, PY, (SHOP["x"] - 2.5, SHOP["x"] + 2.5, SHOP["base"], SHOP["base"] + 3.75))] = (230, 110, 50)
mmimg = Image.fromarray(mm[::-1], "RGB").resize((int((XMAX - XMIN) * MM), int((YMAX - YMIN) * MM)), Image.NEAREST)
mmimg.save(f"{OUT_ART}/minimap.png")

# ======================================================================================
# 6. town.json
# ======================================================================================
def v(x, y): return {"x": round(float(x), 3), "y": round(float(y), 3)}
houses_out = []
for h in HOUSES:
    x0, x1, y0, y1 = house_rect(h)
    dx, dy = house_door(h)
    houses_out.append(dict(id=h["id"], address=h["address"], resident=h["resident"], area=h["area"],
                           back=h.get("side") == "south", x=h["x"], bottom=round(y0, 3), top=round(y1, 3),
                           door=v(dx, dy), mailbox=v(h["x"] + 1.3, y1 + 0.35) if h.get("side") == "south" else v(0, 0)))
bld_out = []
for b in BUILDINGS:
    x0, x1, y0, y1 = building_rect(b)
    bld_out.append(dict(sprite=b["sprite"], label=b["label"], x=b["x"], bottom=round(y0, 3), back=b["side"] == "south"))

data = dict(
    xMin=XMIN, yMin=YMIN, xMax=XMAX, yMax=YMAX, cell=CELL, width=GW, height=GH,
    walk=["".join(walk[i]) for i in range(GH)], zone=["".join(zone[i]) for i in range(GH)],
    areaCodes="DPEWNTRMBLF", areaNames=["Downtown", "Willow Pond", "Bell Hill", "Bell Hill", "Bell Hill", "Bell Hill",
                                         "Riverside Ln", "Mill Rd", "Mill Bridge", "Pine Ave", "???"],
    chunkSize=CHUNK, chunkCols=cols, chunkRows=rows, pixelsPerUnit=PPU,
    shop=dict(x=SHOP["x"], bottom=SHOP["base"], door=v(*shop_door)),
    spawn=v(SHOP["x"], ELM_Y + ROAD + WALK / 2),
    houses=houses_out, buildings=bld_out,
    trees=[v(x, y) for (x, y) in TREES],
    lamps=[dict(x=x, y=y, north=n) for (x, y, n) in LAMPS],
    props=PROPS, manholes=[v(x, y) for (x, y) in MANHOLES], neon=[v(x, y) for (x, y) in NEON],
    fog=[dict(x=x, y=y, scale=s) for (x, y, s) in FOG],
    carRoads=[dict(name=s["name"], y=s["pts"][0][1], xMin=s["pts"][0][0], xMax=s["pts"][-1][0]) for s in STREETS if s["cars"]],
    gate=dict(x=(GATE[0] + GATE[1]) / 2, y=(GATE[2] + GATE[3]) / 2),
    bridgeApproach=v(32.0, MAIN_Y),
    unknownHouse=v(66.5, 12.6),
    tutorialShade=v(-8.0, ELM_Y),
    pond=dict(x=POND[0], y=POND[1]),
)
with open(OUT_JSON, "w") as f:
    json.dump(data, f, separators=(",", ":"))

# ======================================================================================
# 7. preview (grass + ground + sprites) to check the layout
# ======================================================================================
grass_col = np.array([0.42, 0.66, 0.31]) * 1.12
gr = (np.clip(G[..., :3] * grass_col, 0, 1) * 255).astype(np.uint8)
prev = Image.fromarray(np.dstack([gr, np.full((H, W), 255, np.uint8)]), "RGBA")
prev.alpha_composite(ground)

def to_px(x, y): return int((x - XMIN) * PPU), int((YMAX - y) * PPU)
def put(im, x, bottom):
    px0, py0 = to_px(x, bottom)
    prev.alpha_composite(im, (px0 - im.width // 2, py0 - im.height))
tree = Image.open(f"{ROOT}/Art/Bellrum/tree.png").convert("RGBA") if os.path.exists(f"{ROOT}/Art/Bellrum/tree.png") else None
lamp = Image.open(f"{ROOT}/Art/Bellrum/lamppost.png").convert("RGBA") if os.path.exists(f"{ROOT}/Art/Bellrum/lamppost.png") else None
for (x, y, n) in LAMPS:
    if lamp: put(lamp, x, y)
for (x, y) in TREES:
    if tree: put(tree, x, y)
for b in bld_out: put(Image.open(f"{OUT_ART}/{b['sprite']}.png"), b["x"], b["bottom"])
put(Image.open(f"{ROOT}/Art/Bellrum/corner_slice.png").convert("RGBA"), SHOP["x"], SHOP["base"])
for h in houses_out:
    p = f"{HOUSE_ART}/house_{h['id']}_normal{'_back' if h['back'] else ''}.png"
    if os.path.exists(p): put(Image.open(p).convert("RGBA"), h["x"], h["bottom"])
put(Image.open(f"{OUT_ART}/unknown_house.png"), 66.5, 12.6)
put(Image.open(f"{OUT_ART}/gate.png"), (GATE[0] + GATE[1]) / 2, GATE[2])
fogim = Image.open(f"{OUT_ART}/fog.png")
for (x, y, s) in FOG:
    f2 = fogim.resize((int(64 * s), int(40 * s)), Image.NEAREST)
    px0, py0 = to_px(x, y); prev.alpha_composite(f2, (px0 - f2.width // 2, py0 - f2.height // 2)) if 0 <= px0 < W and 0 <= py0 < H else None
d = ImageDraw.Draw(prev)
for h in houses_out:
    x, y = to_px(h["door"]["x"], h["door"]["y"]); d.ellipse([x - 4, y - 4, x + 4, y + 4], outline=(255, 0, 255, 255), width=2)
x, y = to_px(*shop_door); d.ellipse([x - 5, y - 5, x + 5, y + 5], outline=(0, 255, 255, 255), width=2)
prev.convert("RGB").save(PREVIEW)
print(f"town: {GW}x{GH} cells, ground {W}x{H}px in {cols}x{rows} chunks, {len(TREES)} trees, {len(LAMPS)} lamps, {len(PROPS)} props")
