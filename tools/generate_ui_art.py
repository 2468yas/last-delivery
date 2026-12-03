# Generates the pixel-art UI for Last Delivery into Resources/Art/UI (loaded at runtime by UIArt,
# so no import settings are needed):
#   menu_storefront.png  320x180  main menu: Corner Slice at night, lamppost, chalkboard menu board
#   notebook.png         260x160  pause menu: her delivery notebook (two pages, spiral, coffee ring)
#   slip.png              64x24   order slip (receipt with a torn bottom edge)
#   bell.png              16x16   bell icon for the HUD
#   memory_full.png       10x12   memory polaroid (kept)
#   memory_empty.png      10x12   memory polaroid (empty slot)
# Run from the repo root:  python tools/generate_ui_art.py
# Needs Pillow:  pip install pillow
import os, random, sys
from PIL import Image, ImageDraw

OUT = sys.argv[1] if len(sys.argv) > 1 else "LastDelivery/Assets/Resources/Art/UI"
os.makedirs(OUT, exist_ok=True)
random.seed(7)

INK = (22, 18, 30, 255)
CLEAR = (0, 0, 0, 0)

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))
def blend(img, x, y, color, alpha):
    if 0 <= x < img.width and 0 <= y < img.height:
        r, g, b, a = img.getpixel((x, y))
        img.putpixel((x, y), (int(r + (color[0] - r) * alpha), int(g + (color[1] - g) * alpha), int(b + (color[2] - b) * alpha), 255))

# ---------------- main menu: Corner Slice at night ----------------
W, H = 320, 180
img = Image.new("RGBA", (W, H), (0, 0, 0, 255)); d = ImageDraw.Draw(img)

# sky
for y in range(0, 150):
    d.line([(0, y), (W, y)], fill=lerp((8, 11, 28), (26, 28, 62), y / 150) + (255,))
for _ in range(40):
    x, y = random.randrange(W), random.randrange(70)
    img.putpixel((x, y), (150, 160, 200, 255) if random.random() < 0.7 else (220, 220, 255, 255))

# distant rooftops with a few lit windows
x = 0
while x < W:
    bw, bh = random.randint(18, 40), random.randint(30, 70)
    d.rectangle([x, 150 - bh, x + bw, 150], fill=(17, 20, 44, 255))
    for wy in range(150 - bh + 6, 146, 9):
        for wx in range(x + 4, x + bw - 4, 7):
            if random.random() < 0.12:
                d.rectangle([wx, wy, wx + 2, wy + 3], fill=(200, 170, 90, 255))
    x += bw + random.randint(0, 6)

# sidewalk, curb, road
d.rectangle([0, 140, W, 156], fill=(58, 58, 74, 255))
for x in range(0, W, 16): d.line([(x, 140), (x, 156)], fill=(48, 48, 62, 255))
d.rectangle([0, 156, W, 158], fill=(96, 96, 110, 255))
d.rectangle([0, 159, W, H], fill=(28, 30, 42, 255))
for x in range(6, W, 40): d.rectangle([x, 170, x + 18, 171], fill=(120, 110, 70, 255))   # lane dashes

# --- Corner Slice (x 40..200) ---
SX0, SX1 = 40, 200
d.rectangle([SX0 + 4, 48, SX1 - 4, 140], fill=(86, 64, 58, 255), outline=INK)          # wall
for y in range(56, 140, 6):                                                            # brick rows
    d.line([(SX0 + 5, y), (SX1 - 5, y)], fill=(76, 56, 52, 255))
d.rectangle([SX0, 28, SX1, 48], fill=(104, 24, 28, 255), outline=INK)                  # sign board
d.rectangle([SX0 + 3, 31, SX1 - 3, 45], fill=(70, 16, 22, 255))
for x in range(SX0 + 4, SX1 - 4, 10):                                                  # awning
    d.polygon([(x, 49), (x + 5, 49), (x + 5, 60), (x, 58)], fill=(150, 30, 34, 255))
    d.polygon([(x + 5, 49), (x + 10, 49), (x + 10, 58), (x + 5, 60)], fill=(160, 150, 150, 255))
d.line([(SX0 + 4, 49), (SX1 - 4, 49)], fill=INK)

def lit_window(x0, y0, x1, y1):
    d.rectangle([x0 - 2, y0 - 2, x1 + 2, y1 + 2], fill=(52, 36, 30, 255), outline=INK)
    for y in range(y0, y1 + 1):
        t = abs((y - (y0 + y1) / 2) / ((y1 - y0) / 2))
        d.line([(x0, y), (x1, y)], fill=lerp((255, 214, 140), (232, 150, 70), t) + (255,))
    d.rectangle([x0, y1 - 8, x1, y1], fill=(120, 70, 40, 255))                             # counter
    d.line([(x0, y1 - 8), (x1, y1 - 8)], fill=(80, 46, 28, 255))

lit_window(52, 70, 104, 118)
d.ellipse([60, 100, 76, 109], fill=(250, 196, 90, 255), outline=(150, 80, 40, 255))      # pizza on the counter
for px, py in ((65, 103), (70, 105), (68, 102)): img.putpixel((px, py), (200, 50, 40, 255))
d.rectangle([84, 84, 92, 109], fill=(70, 40, 40, 255))                                    # Sal behind the counter
d.ellipse([83, 77, 93, 87], fill=(70, 40, 40, 255))
lit_window(136, 70, 188, 118)
d.rectangle([146, 76, 178, 90], fill=(40, 20, 34, 255))                                   # OPEN sign backing (text in Unity)

d.rectangle([110, 82, 130, 140], fill=(60, 36, 24, 255), outline=INK)                     # door
for y in range(86, 112):
    d.line([(113, y), (127, y)], fill=lerp((255, 220, 150), (230, 160, 80), (y - 86) / 26) + (255,))
d.rectangle([126, 114, 127, 116], fill=(220, 190, 100, 255))                              # handle
d.rectangle([106, 140, 134, 142], fill=(110, 110, 120, 255))                              # step

# warm light spilling onto the sidewalk
for (cx, w) in ((78, 34), (120, 16), (162, 34)):
    for y in range(141, 156):
        spread = w + (y - 141)
        for x in range(cx - spread, cx + spread):
            blend(img, x, y, (255, 180, 100), 0.28 * (1 - (y - 141) / 16) * (1 - abs(x - cx) / spread))
# reflections on the wet road
for (cx, col) in ((78, (255, 190, 110)), (162, (255, 190, 110)), (120, (255, 120, 90)), (120, (255, 90, 170))):
    for y in range(160, H, 2):
        half = 8 + ((y // 2) % 3) * 2
        for x in range(cx - half, cx + half, 1):
            if (x + y // 2) % 5 != 0: blend(img, x, y, col, 0.16 * (1 - (y - 160) / 22))

# lamppost + glow
LX = 212
d.rectangle([LX, 52, LX + 2, 150], fill=(40, 44, 58, 255))
d.rectangle([LX - 3, 150, LX + 5, 152], fill=(40, 44, 58, 255))
d.rectangle([LX - 4, 46, LX + 6, 52], fill=(40, 44, 58, 255))
d.rectangle([LX - 2, 48, LX + 4, 51], fill=(255, 236, 170, 255))
for y in range(0, 156):
    for x in range(LX - 47, LX + 49):
        dist = ((x - LX - 1) ** 2 + ((y - 50) * 0.7) ** 2) ** 0.5
        if dist < 46 and not (52 <= y <= 150 and LX <= x <= LX + 2):
            blend(img, x, y, (255, 220, 150), 0.18 * (1 - dist / 46))

# player waiting by the door (the same 16x32 sprite as in game)
PX, PY = 140, 108
d.rectangle([PX + 4, PY + 2, PX + 11, PY + 5], fill=(200, 40, 40, 255))
d.rectangle([PX + 10, PY + 5, PX + 14, PY + 6], fill=(200, 40, 40, 255))
d.rectangle([PX + 5, PY + 6, PX + 10, PY + 12], fill=(232, 180, 140, 255))
img.putpixel((PX + 9, PY + 8), INK)
d.rectangle([PX + 3, PY + 6, PX + 4, PY + 13], fill=(90, 50, 30, 255))
d.rectangle([PX + 3, PY + 13, PX + 12, PY + 23], fill=(200, 40, 40, 255))
d.rectangle([PX + 6, PY + 15, PX + 9, PY + 16], fill=(250, 250, 250, 255))
d.rectangle([PX + 4, PY + 24, PX + 6, PY + 30], fill=(40, 40, 60, 255))
d.rectangle([PX + 9, PY + 24, PX + 11, PY + 30], fill=(40, 40, 60, 255))
for i, y in enumerate((PY + 9, PY + 12, PY + 15)):                                          # stack of boxes in her arms
    d.rectangle([PX + 10, y + 2, PX + 21, y + 4], fill=(205, 150, 90, 255), outline=(120, 80, 40, 255))

# chalkboard menu board (Unity puts the buttons on it)
BX0, BX1, BY0, BY1 = 228, 308, 76, 150
d.polygon([(BX0 + 4, BY1), (BX0 + 10, BY0 + 10), (BX0 + 14, BY0 + 10), (BX0 + 10, BY1)], fill=(100, 66, 40, 255))
d.polygon([(BX1 - 4, BY1), (BX1 - 10, BY0 + 10), (BX1 - 14, BY0 + 10), (BX1 - 10, BY1)], fill=(100, 66, 40, 255))
d.rectangle([BX0, BY0, BX1, BY1 - 8], fill=(126, 84, 50, 255), outline=INK)
d.rectangle([BX0 + 3, BY0 + 3, BX1 - 3, BY1 - 11], fill=(30, 40, 36, 255))
for _ in range(60):                                                                          # chalk dust
    blend(img, random.randint(BX0 + 4, BX1 - 4), random.randint(BY0 + 4, BY1 - 12), (200, 210, 200), 0.18)
d.line([(BX0 + 8, BY0 + 15), (BX1 - 8, BY0 + 15)], fill=(150, 160, 150, 255))               # line under "TONIGHT"
d.polygon([(BX1 - 18, BY1 - 24), (BX1 - 8, BY1 - 24), (BX1 - 13, BY1 - 14)], outline=(220, 200, 120, 255))  # chalk slice

img.save(f"{OUT}/menu_storefront.png")

# ---------------- pause menu: delivery notebook ----------------
NW, NH = 260, 160
img = Image.new("RGBA", (NW, NH), CLEAR); d = ImageDraw.Draw(img)
d.rounded_rectangle([0, 4, NW - 1, NH - 1], radius=6, fill=(20, 14, 18, 120))              # shadow
d.rounded_rectangle([2, 0, NW - 3, NH - 5], radius=6, fill=(110, 58, 40, 255), outline=INK)  # cover
PAPER, LINE, MARGIN = (244, 233, 202, 255), (160, 190, 220, 255), (230, 120, 120, 255)
for (x0, x1) in ((8, 127), (133, NW - 9)):
    d.rectangle([x0, 6, x1, NH - 11], fill=PAPER, outline=(200, 186, 150, 255))
    for y in range(26, NH - 14, 9): d.line([(x0 + 2, y), (x1 - 2, y)], fill=LINE)
d.line([(24, 8), (24, NH - 13)], fill=MARGIN)
d.line([(149, 8), (149, NH - 13)], fill=MARGIN)
for y in range(12, NH - 14, 10):                                                             # spiral
    d.ellipse([124, y, 136, y + 5], outline=(120, 124, 136, 255))
    d.point((126, y + 2), fill=(70, 70, 80, 255)); d.point((134, y + 2), fill=(70, 70, 80, 255))
for a in range(0, 360, 6):                                                                   # coffee ring
    import math
    for r in (13, 14):
        x = int(220 + r * math.cos(math.radians(a))); y = int(124 + r * 0.8 * math.sin(math.radians(a)))
        if random.random() < 0.8: blend(img, x, y, (170, 120, 70), 0.35)
d.polygon([(14, 130), (28, 130), (21, 144)], outline=(200, 140, 60, 255))                    # pizza doodle
for px, py in ((19, 133), (23, 134), (21, 137)): img.putpixel((px, py), (200, 70, 50, 255))
for i, col in enumerate(((230, 120, 80), (110, 170, 220), (240, 200, 90))):                  # tabs on the right edge
    d.rectangle([NW - 9, 20 + i * 22, NW - 3, 36 + i * 22], fill=col + (255,), outline=INK)
img.save(f"{OUT}/notebook.png")

# ---------------- order slip ----------------
SW, SH = 64, 24
img = Image.new("RGBA", (SW, SH), CLEAR); d = ImageDraw.Draw(img)
d.rectangle([0, 0, SW - 1, SH - 4], fill=(246, 238, 214, 255))
for x in range(0, SW, 4):                                                                     # torn bottom edge
    d.polygon([(x, SH - 4), (x + 2, SH - 1), (x + 4, SH - 4)], fill=(246, 238, 214, 255))
d.rectangle([0, 0, SW - 1, 2], fill=(200, 50, 45, 255))                                       # Corner Slice red strip
d.line([(0, 0), (0, SH - 4)], fill=(190, 178, 150, 255)); d.line([(SW - 1, 0), (SW - 1, SH - 4)], fill=(190, 178, 150, 255))
img.save(f"{OUT}/slip.png")

# ---------------- bell icon ----------------
img = Image.new("RGBA", (16, 16), CLEAR); d = ImageDraw.Draw(img)
d.rectangle([7, 1, 8, 2], fill=INK)
d.polygon([(4, 12), (5, 5), (7, 3), (9, 3), (11, 5), (12, 12)], fill=(250, 200, 70, 255), outline=INK)
d.rectangle([2, 12, 13, 13], fill=(220, 160, 50, 255), outline=INK)
d.rectangle([7, 14, 8, 15], fill=INK)
d.line([(6, 5), (6, 10)], fill=(255, 240, 170, 255))
img.save(f"{OUT}/bell.png")

# ---------------- memory polaroids ----------------
for name, photo in (("memory_full", (240, 160, 80)), ("memory_empty", None)):
    img = Image.new("RGBA", (10, 12), CLEAR); d = ImageDraw.Draw(img)
    if photo:
        d.rectangle([0, 0, 9, 11], fill=(250, 246, 236, 255), outline=INK)
        d.rectangle([2, 2, 7, 7], fill=photo + (255,))
        d.rectangle([2, 6, 7, 7], fill=(200, 110, 60, 255))
        img.putpixel((6, 3), (255, 230, 150, 255))
    else:
        d.rectangle([0, 0, 9, 11], outline=(120, 130, 160, 255))
        d.rectangle([2, 2, 7, 7], outline=(80, 90, 120, 255))
    img.save(f"{OUT}/{name}.png")

print("UI art written to", OUT)
