"""Generate cozy pastel 32px/tile pixel-art sprites for pawsprints 2.0.

Art direction inspired by cozy Nintendo / indie top-down pixel art:
- Crisp deep-ink (#1B1F2B) pixel outlines on every entity & prop
- Smooth sunlit pastel-lime meadow grass (no muddy speckle noise)
- Layered conical emerald trees (+ apple tree variant) with soft shadows
- Pale-cream cobblestone stepping paths & shimmering sky-blue pond tiles
- Cozy gable-roofed cottages with overhang shadows, flower boxes, and clear riddle details
- Chibi Cat & Owl with glossy eyes and rosy pastel cheeks

Usage: python make_sprites.py <out_dir> [preview.png]
"""
import math
import os
import random
import sys
from PIL import Image, ImageDraw

INK = (27, 31, 43, 255)         # crisp dark-navy outline (#1B1F2B)
SHAD = (28, 72, 46, 95)         # soft grass drop shadow
WHITE = (255, 252, 245, 255)

# Pastel meadow palette (Image 3 vibe)
GRASS_MAIN = (126, 209, 84, 255)    # #7ED154 sunlit meadow
GRASS_HI = (156, 226, 102, 255)     # #9CE266 bright lime accent
GRASS_LO = (96, 184, 72, 255)       # #60B848 gentle tuft
GRASS_DEEP = (66, 152, 68, 255)     # #429844 subtle shadow tuft


def px(img, x, y, col):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), col)


def add_outline(img, outline=INK):
    """Add crisp 1px 4-neighbor pixel outline around opaque pixels."""
    w, h = img.size
    out = img.copy()
    src = img.load()
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] > 180:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 180:
                    dst[x, y] = outline
                    break
    return out


def composite_shadow(img, box):
    """Place a soft translucent oval drop shadow underneath the sprite."""
    base = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(base)
    d.ellipse(box, fill=SHAD)
    base.alpha_composite(img)
    return base


def shift_y(img, dy=1):
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    if dy >= 0:
        out.paste(img.crop((0, 0, img.width, img.height - dy)), (0, dy))
    else:
        out.paste(img.crop((0, -dy, img.width, img.height)), (0, 0))
    return out


# ---------- 32x32 Ground & Environment Tiles ----------
def make_grass(variant):
    img = Image.new("RGBA", (32, 32), GRASS_MAIN)
    rnd = random.Random(101 + variant * 37)
    # Soft sunlit patch (subtle, never noisy)
    if variant == 1:
        d = ImageDraw.Draw(img)
        d.ellipse((4, 6, 20, 20), fill=(134, 214, 88, 255))
    elif variant == 2:
        d = ImageDraw.Draw(img)
        d.ellipse((12, 10, 28, 26), fill=(120, 203, 80, 255))

    # 2-3 crisp little V-shaped grass tufts (classic Image 3 look)
    spots = [(6, 9), (21, 22)] if variant == 0 else [(18, 8), (8, 24)] if variant == 1 else [(13, 15), (24, 7), (5, 25)]
    for cx, cy in spots:
        px(img, cx, cy, GRASS_LO)
        px(img, cx - 1, cy - 1, GRASS_LO)
        px(img, cx + 1, cy - 1, GRASS_LO)
        px(img, cx, cy - 2, GRASS_HI)
        if rnd.random() < 0.5:
            px(img, cx + 1, cy, GRASS_DEEP)
    return img


def make_path():
    """Cute pale-cream cobblestone stepping stones over meadow grass (Image 3 style)."""
    img = Image.new("RGBA", (32, 32), (118, 200, 82, 255))
    d = ImageDraw.Draw(img)
    stone_hi = (242, 245, 232, 255)
    stone_mid = (218, 228, 210, 255)
    stone_lo = (176, 194, 174, 255)
    stone_edge = (84, 134, 76, 255)

    # 4 cozy rounded cobblestones fitting seamlessly across tile edges
    stones = [
        (2, 2, 16, 14),
        (18, 3, 29, 13),
        (3, 17, 13, 29),
        (15, 16, 29, 29),
    ]
    for x0, y0, x1, y1 in stones:
        d.rounded_rectangle((x0, y0 + 1, x1, y1 + 1), radius=3, fill=stone_edge)
        d.rounded_rectangle((x0, y0, x1, y1), radius=3, fill=stone_lo)
        d.rounded_rectangle((x0 + 1, y0, x1 - 1, y1 - 2), radius=2, fill=stone_mid)
        d.line((x0 + 2, y0 + 1, x1 - 3, y0 + 1), fill=stone_hi)
    return img


def make_water():
    """Bright sky-blue pond water with crisp white shimmer ripples (Image 3 style)."""
    img = Image.new("RGBA", (32, 32), (56, 176, 242, 255))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 31, 3), fill=(42, 152, 224, 255))
    # White shimmer dashes
    for x0, y0, length in [(4, 8, 7), (18, 15, 9), (7, 24, 8), (22, 27, 5)]:
        d.line((x0, y0, x0 + length, y0), fill=(235, 252, 255, 255))
        d.line((x0 + 1, y0 + 1, x0 + length - 1, y0 + 1), fill=(140, 220, 255, 255))
    # Tiny cute lily pad
    d.ellipse((19, 4, 27, 11), fill=(76, 198, 92, 255), outline=INK)
    px(img, 23, 5, (56, 176, 242, 255))
    px(img, 23, 6, (56, 176, 242, 255))
    px(img, 21, 7, (148, 232, 120, 255))
    return img


def make_tree(with_apples=False):
    """Lush 3-tier conical pastel tree with crisp #1B1F2B outline & shadow (Image 3)."""
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    # Sturdy cute trunk
    d.rectangle((12, 23, 19, 29), fill=(140, 86, 52, 255))
    d.rectangle((12, 23, 14, 29), fill=(112, 64, 38, 255))
    d.rectangle((17, 24, 19, 28), fill=(168, 112, 72, 255))

    # 3 layered canopy lobes (bottom -> middle -> sunlit top)
    deep = (26, 130, 82, 255)
    mid = (52, 178, 86, 255)
    bright = (128, 218, 88, 255)
    peak = (174, 238, 112, 255)

    # Bottom lush tier
    d.ellipse((2, 12, 29, 26), fill=deep)
    d.ellipse((4, 12, 27, 23), fill=mid)
    # Mid tier
    d.ellipse((5, 6, 26, 19), fill=mid)
    d.ellipse((7, 6, 24, 15), fill=bright)
    # Top conical crown
    d.ellipse((9, 2, 22, 12), fill=bright)
    d.ellipse((11, 3, 20, 8), fill=peak)

    # Scalloped foliage highlight dots
    for cx, cy in [(8, 18), (15, 19), (22, 18), (11, 12), (19, 12)]:
        d.rectangle((cx, cy, cx + 2, cy + 1), fill=bright)
    for cx, cy in [(6, 22), (14, 23), (22, 22)]:
        d.rectangle((cx, cy, cx + 3, cy + 1), fill=deep)

    if with_apples:
        for ax, ay in [(8, 15), (20, 17), (15, 9)]:
            d.ellipse((ax, ay, ax + 4, ay + 4), fill=(238, 76, 72, 255), outline=INK)
            px(fg, ax + 1, ay + 1, (255, 208, 196, 255))

    fg = add_outline(fg)
    return composite_shadow(fg, (4, 24, 27, 31))


def make_flower(kind):
    """Delicate Image-3 tiny daisies, bluebells, or pastel bush sprouts."""
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if kind == "white":
        # Cute little white daisies (signature detail of Image 3!)
        for cx, cy in [(8, 9), (23, 20), (12, 25)]:
            for dx, dy in ((-2, 0), (2, 0), (0, -2), (0, 2), (-1, -1), (1, -1), (-1, 1), (1, 1)):
                px(img, cx + dx, cy + dy, WHITE)
            px(img, cx, cy, (255, 212, 72, 255))
            px(img, cx, cy + 3, GRASS_DEEP)
    elif kind == "blue":
        # Cute sky-blue & pink tiny flowers + clover leaves
        for cx, cy, col in [(9, 12, (112, 190, 255, 255)), (22, 9, (255, 152, 186, 255)), (17, 23, (255, 224, 102, 255))]:
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                px(img, cx + dx, cy + dy, col)
            px(img, cx, cy, WHITE)
            px(img, cx, cy + 2, GRASS_DEEP)
    else:
        # Soft round pastel bush (decorative non-blocking tiny shrub)
        fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        fd = ImageDraw.Draw(fg)
        fd.ellipse((7, 10, 25, 25), fill=(48, 174, 84, 255))
        fd.ellipse((9, 10, 23, 20), fill=(122, 216, 88, 255))
        fd.ellipse((12, 11, 20, 16), fill=(166, 234, 108, 255))
        # Tiny berry/flower dots on bush
        px(fg, 11, 16, (255, 146, 172, 255))
        px(fg, 20, 15, (255, 224, 102, 255))
        px(fg, 16, 20, WHITE)
        fg = add_outline(fg)
        img = composite_shadow(fg, (7, 21, 25, 28))
    return img


def make_rock():
    """Rounded cozy lavender-gray boulder with crisp outline and shadow (Image 3)."""
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    d.ellipse((5, 10, 26, 26), fill=(126, 132, 166, 255))
    d.ellipse((6, 10, 24, 22), fill=(166, 172, 204, 255))
    d.ellipse((9, 11, 18, 17), fill=(210, 215, 236, 255))
    # Tiny moss patch on rock
    d.ellipse((18, 12, 23, 16), fill=(104, 204, 82, 255))
    fg = add_outline(fg)
    return composite_shadow(fg, (4, 21, 27, 29))


def make_bubble():
    """Crisp speech bubble with bold red ! (Image 3 speech indicator)."""
    fg = Image.new("RGBA", (20, 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    d.rounded_rectangle((2, 2, 17, 15), radius=3, fill=WHITE)
    d.polygon([(8, 15), (12, 15), (10, 19)], fill=WHITE)
    fg = add_outline(fg)
    d = ImageDraw.Draw(fg)
    d.rectangle((9, 5, 10, 10), fill=(232, 62, 68, 255))
    d.rectangle((9, 12, 10, 13), fill=(232, 62, 68, 255))
    return fg


# ---------- 32x32 Chibi Cat & Owl (Image 3 Cute Style with Rosy Cheeks!) ----------
def make_cat_front(step=0):
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    fur = (246, 154, 72, 255)
    fur_hi = (255, 194, 118, 255)
    fur_dk = (206, 110, 44, 255)
    cream = (255, 246, 228, 255)
    cheek = (255, 154, 176, 255)

    # Paws (alternate tiny step bounce)
    ly = 26 if step == 0 else 25
    ry = 25 if step == 0 else 26
    d.rounded_rectangle((9, ly - 3, 14, ly + 2), radius=2, fill=cream)
    d.rounded_rectangle((17, ry - 3, 22, ry + 2), radius=2, fill=cream)

    # Chubby cute body
    d.rounded_rectangle((9, 19, 22, 27), radius=4, fill=fur)
    d.ellipse((12, 21, 19, 26), fill=cream)

    # Pointy ears
    d.polygon([(7, 11), (8, 4), (14, 8)], fill=fur)
    d.polygon([(24, 11), (23, 4), (17, 8)], fill=fur)
    d.polygon([(9, 10), (9, 6), (12, 9)], fill=cheek)
    d.polygon([(22, 10), (22, 6), (19, 9)], fill=cheek)

    # Big round chibi head
    d.rounded_rectangle((6, 7, 25, 21), radius=6, fill=fur)
    d.rounded_rectangle((8, 8, 23, 13), radius=3, fill=fur_hi)
    # Cute tabby forehead stripes
    d.rectangle((14, 8, 17, 11), fill=fur_dk)
    d.rectangle((11, 9, 12, 11), fill=fur_dk)
    d.rectangle((19, 9, 20, 11), fill=fur_dk)
    # Cream muzzle
    d.ellipse((11, 15, 20, 20), fill=cream)

    fg = add_outline(fg)
    d = ImageDraw.Draw(fg)
    # Glossy big eyes + white catchlight
    d.rectangle((10, 13, 12, 16), fill=INK)
    d.rectangle((19, 13, 21, 16), fill=INK)
    px(fg, 10, 13, WHITE)
    px(fg, 19, 13, WHITE)
    # Rosy pastel cheeks (signature Image 3 cuteness!)
    d.rectangle((8, 16, 10, 17), fill=cheek)
    d.rectangle((21, 16, 23, 17), fill=cheek)
    # Tiny pink nose & smile
    d.rectangle((15, 16, 16, 17), fill=(242, 116, 136, 255))
    px(fg, 14, 18, INK)
    px(fg, 17, 18, INK)
    return composite_shadow(fg, (7, 25, 24, 31))


def make_cat_back(step=0):
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    fur = (246, 154, 72, 255)
    fur_hi = (255, 194, 118, 255)
    fur_dk = (206, 110, 44, 255)
    cream = (255, 246, 228, 255)

    ly = 26 if step == 0 else 25
    ry = 25 if step == 0 else 26
    d.rounded_rectangle((9, ly - 3, 14, ly + 2), radius=2, fill=cream)
    d.rounded_rectangle((17, ry - 3, 22, ry + 2), radius=2, fill=cream)
    d.rounded_rectangle((9, 19, 22, 27), radius=4, fill=fur)
    # Cute wagging tail
    tx = 15 if step == 0 else 17
    d.rounded_rectangle((tx - 1, 21, tx + 2, 28), radius=2, fill=fur_dk)
    px(fg, tx, 27, cream)

    # Ears & round back of head
    d.polygon([(7, 11), (8, 4), (14, 8)], fill=fur)
    d.polygon([(24, 11), (23, 4), (17, 8)], fill=fur)
    d.rounded_rectangle((6, 7, 25, 21), radius=6, fill=fur)
    d.rounded_rectangle((8, 8, 23, 13), radius=3, fill=fur_hi)
    # Back stripes
    d.rectangle((14, 9, 17, 12), fill=fur_dk)
    d.rectangle((12, 14, 19, 16), fill=fur_dk)
    d.rectangle((13, 21, 18, 23), fill=fur_dk)

    fg = add_outline(fg)
    return composite_shadow(fg, (7, 25, 24, 31))


def make_cat_side(step=0):
    """Side view facing right (flipped for left in Unity)."""
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    fur = (246, 154, 72, 255)
    fur_hi = (255, 194, 118, 255)
    fur_dk = (206, 110, 44, 255)
    cream = (255, 246, 228, 255)
    cheek = (255, 154, 176, 255)

    # Cute curled tail on left
    ty = 18 if step == 0 else 16
    d.rounded_rectangle((4, ty, 9, ty + 6), radius=2, fill=fur_dk)
    d.rounded_rectangle((4, ty, 7, ty + 3), radius=1, fill=cream)

    # Legs (stride alternation)
    ax = 9 if step == 0 else 11
    bx = 20 if step == 0 else 18
    d.rounded_rectangle((ax, 23, ax + 4, 28), radius=2, fill=cream)
    d.rounded_rectangle((bx, 23, bx + 4, 28), radius=2, fill=cream)

    # Body
    d.rounded_rectangle((8, 18, 23, 26), radius=4, fill=fur)
    d.rectangle((12, 19, 16, 22), fill=fur_dk)
    d.rectangle((15, 23, 21, 25), fill=cream)

    # Ears + chibi head facing right
    d.polygon([(12, 10), (14, 4), (18, 8)], fill=fur)
    d.polygon([(19, 10), (22, 4), (24, 9)], fill=fur)
    d.polygon([(20, 9), (22, 6), (23, 9)], fill=cheek)
    d.rounded_rectangle((10, 7, 27, 20), radius=6, fill=fur)
    d.rounded_rectangle((12, 8, 25, 12), radius=3, fill=fur_hi)
    d.ellipse((20, 14, 27, 19), fill=cream)

    fg = add_outline(fg)
    d = ImageDraw.Draw(fg)
    # Eye + sparkle + rosy cheek + nose
    d.rectangle((21, 12, 23, 15), fill=INK)
    px(fg, 22, 12, WHITE)
    d.rectangle((18, 15, 20, 16), fill=cheek)
    px(fg, 26, 15, (242, 116, 136, 255))
    return composite_shadow(fg, (6, 25, 25, 31))


def make_owl(flap=0):
    """Adorable chibi professor owl with glasses & rosy cheeks."""
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    brown = (156, 106, 66, 255)
    brown_hi = (188, 138, 92, 255)
    brown_dk = (118, 76, 46, 255)
    belly = (250, 234, 200, 255)
    speck = (196, 158, 112, 255)
    gold = (255, 214, 72, 255)
    beak = (246, 152, 54, 255)
    cheek = (255, 158, 174, 255)

    # Cute orange feet
    d.rectangle((10, 26, 14, 28), fill=beak)
    d.rectangle((17, 26, 21, 28), fill=beak)

    # Wings (flap slightly on frame 1)
    wy = 15 if flap == 0 else 13
    d.rounded_rectangle((4, wy, 10, wy + 9), radius=3, fill=brown_dk)
    d.rounded_rectangle((21, wy, 27, wy + 9), radius=3, fill=brown_dk)

    # Ear tufts
    d.polygon([(7, 9), (8, 3), (13, 7)], fill=brown_dk)
    d.polygon([(24, 9), (23, 3), (18, 7)], fill=brown_dk)

    # Round body & head
    d.rounded_rectangle((6, 6, 25, 26), radius=8, fill=brown)
    d.rounded_rectangle((9, 7, 22, 11), radius=3, fill=brown_hi)

    # Cream belly with tiny feather marks
    d.ellipse((9, 16, 22, 25), fill=belly)
    for fx, fy in [(12, 19), (16, 19), (19, 19), (14, 22), (17, 22)]:
        d.rectangle((fx, fy, fx + 1, fy + 1), fill=speck)

    # Soft facial discs
    d.ellipse((8, 9, 15, 16), fill=belly)
    d.ellipse((16, 9, 23, 16), fill=belly)

    fg = add_outline(fg)
    d = ImageDraw.Draw(fg)
    # Round glasses frames + bright golden eyes
    d.rectangle((9, 10, 14, 15), fill=gold, outline=INK)
    d.rectangle((17, 10, 22, 15), fill=gold, outline=INK)
    d.line((15, 12, 16, 12), fill=INK)
    d.rectangle((11, 12, 12, 13), fill=INK)
    d.rectangle((19, 12, 20, 13), fill=INK)
    px(fg, 11, 11, WHITE)
    px(fg, 19, 11, WHITE)
    # Beak + rosy cheeks
    d.polygon([(14, 15), (17, 15), (15, 18), (16, 18)], fill=beak)
    d.rectangle((8, 16, 10, 17), fill=cheek)
    d.rectangle((21, 16, 23, 17), fill=cheek)
    return composite_shadow(fg, (6, 25, 25, 31))


# ---------- Cozy Gable Cottages (96x96 & 160x128 — 32px/tile Image 3 Style!) ----------
def make_house(w, h, roof_main, roof_hi, roof_dk, wall_main, wall_sh, wall_trim, door_col, style):
    fg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)

    pad_x = 6
    wall_top = int(h * 0.48)
    wall_bot = h - 6

    # --- Walls ---
    d.rectangle((pad_x + 2, wall_top, w - pad_x - 3, wall_bot), fill=wall_main)
    # Warm shaded bottom trim
    d.rectangle((pad_x + 2, wall_bot - 6, w - pad_x - 3, wall_bot), fill=wall_sh)

    if style == "brick":
        # Crisp warm brick pattern (key visual clue for blue house!)
        for row, y in enumerate(range(wall_top + 4, wall_bot - 3, 6)):
            d.line((pad_x + 3, y, w - pad_x - 4, y), fill=wall_trim)
            offset = 6 if (row % 2) else 0
            for x in range(pad_x + 6 + offset, w - pad_x - 5, 12):
                d.line((x, y, x, min(wall_bot - 2, y + 6)), fill=wall_trim)
    elif style == "wood":
        # Warm natural wood cabin planks (key visual clue for straw hut!)
        for y in range(wall_top + 4, wall_bot - 2, 6):
            d.line((pad_x + 3, y, w - pad_x - 4, y), fill=wall_trim)
            d.line((pad_x + 3, y + 1, w - pad_x - 4, y + 1), fill=wall_sh)
    elif style == "main":
        # Timber frame pillars on cozy grand cottage
        d.rectangle((pad_x + 2, wall_top, pad_x + 8, wall_bot), fill=wall_trim)
        d.rectangle((w - pad_x - 9, wall_top, w - pad_x - 3, wall_bot), fill=wall_trim)

    # Soft roof overhang shadow cast on top of wall
    d.rectangle((pad_x + 2, wall_top, w - pad_x - 3, wall_top + 6), fill=wall_sh)

    # --- Cozy Pitched Roof (trapezoid with crisp shingles/scallops) ---
    roof_top = 8 if style != "main" else 12
    roof_bot = wall_top + 4
    poly = [(2, roof_bot), (w - 3, roof_bot), (w - 14, roof_top), (13, roof_top)]
    d.polygon(poly, fill=roof_main)
    # Bright sunlit ridge strip along top
    d.polygon([(14, roof_top), (w - 15, roof_top), (w - 12, roof_top + 7), (11, roof_top + 7)], fill=roof_hi)

    # Shingle / straw courses
    step_y = 8
    for r, y in enumerate(range(roof_top + 9, roof_bot - 2, step_y)):
        frac = (y - roof_top) / max(1, (roof_bot - roof_top))
        lx = int(13 - frac * 10)
        rx = int((w - 14) + frac * 10)
        d.line((lx, y, rx, y), fill=roof_dk, width=2)
        if style == "wood":
            # Scalloped golden straw tufts
            for sx in range(lx + 4 + (r % 2) * 4, rx - 4, 8):
                d.line((sx, y - 3, sx, y + 1), fill=roof_hi)
        else:
            # Shingle vertical notches
            for sx in range(lx + 6 + (r % 2) * 6, rx - 6, 12):
                d.line((sx, y - step_y + 2, sx, y), fill=roof_dk)

    # Deep eave band at roof bottom
    d.rectangle((2, roof_bot - 4, w - 3, roof_bot), fill=roof_dk)

    # --- Chimney for Main House (key visual clue!) ---
    if style == "main":
        cx = w - 36
        d.rectangle((cx, 3, cx + 16, 26), fill=(168, 92, 76, 255))
        d.rectangle((cx + 2, 3, cx + 6, 25), fill=(198, 122, 102, 255))
        d.rectangle((cx - 2, 2, cx + 18, 7), fill=(128, 66, 56, 255))
        d.line((cx, 13, cx + 16, 13), fill=(122, 62, 52, 255))
        d.line((cx, 19, cx + 16, 19), fill=(122, 62, 52, 255))

    # --- Door (cute rounded arch door like Image 3!) ---
    dw = 22 if style == "main" else 18
    dh = 28 if style == "main" else 24
    dx = w // 2 - dw // 2
    dy = wall_bot - dh
    d.rounded_rectangle((dx - 2, dy - 2, dx + dw + 1, wall_bot), radius=6, fill=INK)
    d.rounded_rectangle((dx, dy, dx + dw - 1, wall_bot), radius=5, fill=door_col)
    # Door plank detail + golden doorknob
    d.line((dx + dw // 2, dy + 4, dx + dw // 2, wall_bot - 1), fill=INK)
    d.ellipse((dx + dw - 6, dy + dh // 2, dx + dw - 3, dy + dh // 2 + 3), fill=(255, 224, 96, 255))

    # --- Cozy Windows ---
    win_fill = (164, 232, 255, 255) if style == "plain" else (255, 234, 152, 255)
    win_hi = WHITE if style == "plain" else (255, 250, 214, 255)
    win_w, win_h = (22, 18) if style == "main" else (16, 15)
    wy = wall_top + 11
    wx_list = [pad_x + 14, w - pad_x - 14 - win_w] if style == "main" else [pad_x + 7, w - pad_x - 7 - win_w]
    for wx in wx_list:
        d.rounded_rectangle((wx - 2, wy - 2, wx + win_w + 1, wy + win_h + 1), radius=3, fill=INK)
        d.rectangle((wx, wy, wx + win_w - 1, wy + win_h - 1), fill=win_fill)
        d.line((wx + 2, wy + 2, wx + 6, wy + 2), fill=win_hi, width=2)
        d.line((wx + win_w // 2, wy, wx + win_w // 2, wy + win_h - 1), fill=INK, width=2)
        d.line((wx, wy + win_h // 2, wx + win_w - 1, wy + win_h // 2), fill=INK, width=2)

        if style == "main":
            # Cute blooming flower boxes under main house windows!
            d.rectangle((wx - 2, wy + win_h + 1, wx + win_w + 1, wy + win_h + 7), fill=(142, 86, 50, 255), outline=INK)
            for fx in range(wx + 1, wx + win_w - 2, 5):
                d.ellipse((fx, wy + win_h - 2, fx + 4, wy + win_h + 2), fill=(76, 194, 86, 255))
                d.rectangle((fx + 1, wy + win_h - 2, fx + 2, wy + win_h - 1), fill=(255, 114, 156, 255))

    # --- Golden Star Plaque above Main House Door (key visual clue!) ---
    if style == "main":
        px0, py0 = w // 2 - 14, wall_top + 5
        d.rounded_rectangle((px0, py0, px0 + 28, py0 + 14), radius=3, fill=(255, 224, 96, 255), outline=INK, width=2)
        # Cute red-gold star/gem emblem
        mx, my = px0 + 14, py0 + 7
        d.polygon([(mx, my - 4), (mx + 4, my), (mx, my + 4), (mx - 4, my)], fill=(238, 78, 92, 255))
        px(fg, mx, my - 1, WHITE)

    fg = add_outline(fg)
    # Crisp internal roof/wall divider line
    d = ImageDraw.Draw(fg)
    d.line((3, roof_bot, w - 4, roof_bot), fill=INK, width=2)
    return composite_shadow(fg, (4, h - 10, w - 5, h - 1))


# ---------- 32x32 Mini-Quest Objects (Image 3 Crisp Style) ----------
def make_quest_key():
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    gold = (255, 212, 68, 255)
    gold_hi = (255, 242, 162, 255)
    gold_dk = (212, 146, 36, 255)
    # Big cute round key bow
    d.ellipse((9, 4, 22, 17), fill=gold)
    d.ellipse((11, 6, 19, 12), fill=gold_hi)
    d.ellipse((13, 8, 18, 13), fill=(0, 0, 0, 0))
    # Shaft & teeth
    d.rectangle((14, 16, 17, 27), fill=gold)
    d.rectangle((14, 16, 15, 27), fill=gold_dk)
    d.rectangle((17, 20, 22, 22), fill=gold)
    d.rectangle((17, 24, 21, 26), fill=gold)
    fg = add_outline(fg)
    return composite_shadow(fg, (8, 25, 23, 31))


def make_quest_fish():
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    blue = (88, 184, 246, 255)
    hi = (174, 232, 255, 255)
    dk = (52, 136, 206, 255)
    # Cute tail fin
    d.polygon([(4, 10), (11, 16), (4, 22)], fill=dk)
    # Plump chibi fish body
    d.ellipse((8, 9, 27, 23), fill=blue)
    d.ellipse((11, 10, 24, 16), fill=hi)
    # Top & bottom fins
    d.polygon([(14, 9), (18, 5), (20, 9)], fill=dk)
    d.polygon([(15, 23), (18, 26), (20, 23)], fill=dk)
    fg = add_outline(fg)
    d = ImageDraw.Draw(fg)
    # Glossy eye + cute cheek
    d.rectangle((21, 13, 23, 15), fill=INK)
    px(fg, 22, 13, WHITE)
    d.rectangle((19, 17, 20, 18), fill=(255, 164, 184, 255))
    return composite_shadow(fg, (6, 23, 26, 29))


def make_quest_box():
    fg = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    wood = (196, 126, 62, 255)
    wood_dk = (148, 88, 42, 255)
    gold = (255, 214, 76, 255)
    gold_hi = (255, 244, 176, 255)
    # Cozy mystery chest
    d.rounded_rectangle((4, 6, 27, 26), radius=3, fill=gold)
    d.rectangle((7, 9, 24, 23), fill=wood)
    d.rectangle((7, 13, 24, 14), fill=wood_dk)
    d.line((6, 7, 25, 7), fill=gold_hi)
    # Bold golden '?' mark
    d.rectangle((12, 11, 19, 13), fill=gold_hi)
    d.rectangle((17, 13, 19, 16), fill=gold_hi)
    d.rectangle((14, 15, 18, 17), fill=gold_hi)
    d.rectangle((14, 17, 16, 19), fill=gold_hi)
    d.rectangle((14, 20, 16, 22), fill=gold_hi)
    fg = add_outline(fg)
    return composite_shadow(fg, (4, 24, 27, 30))


# ---------- HUD & FX Sprites ----------
def make_heart(full):
    fg = Image.new("RGBA", (24, 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    if full:
        main, hi, dk = (244, 78, 108, 255), (255, 188, 204, 255), (196, 42, 74, 255)
    else:
        main, hi, dk = (116, 122, 136, 255), (156, 162, 176, 255), (84, 90, 102, 255)
    d.ellipse((2, 3, 12, 13), fill=main)
    d.ellipse((11, 3, 21, 13), fill=main)
    d.polygon([(2, 9), (21, 9), (12, 19), (11, 19)], fill=main)
    d.polygon([(5, 13), (18, 13), (12, 19), (11, 19)], fill=dk)
    d.rectangle((5, 5, 7, 7), fill=hi)
    return add_outline(fg)


def make_path_dot():
    """Cute glowing golden star-bead breadcrumb for Stack Pathfinding."""
    fg = Image.new("RGBA", (20, 20), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    d.ellipse((4, 4, 15, 15), fill=(255, 206, 62, 255))
    d.ellipse((6, 6, 13, 13), fill=(255, 248, 192, 255))
    return add_outline(fg, (132, 78, 24, 255))


def make_star():
    fg = Image.new("RGBA", (18, 18), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    pts = [(9, 1), (11, 6), (16, 7), (12, 11), (13, 16), (9, 13), (5, 16), (6, 11), (2, 7), (7, 6)]
    d.polygon(pts, fill=(255, 222, 76, 255))
    d.ellipse((7, 7, 11, 11), fill=WHITE)
    return add_outline(fg, (164, 106, 24, 255))


def make_fx_heart():
    return make_heart(True).resize((16, 15), Image.NEAREST)


def make_dust():
    fg = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    d.ellipse((2, 2, 9, 9), fill=(246, 238, 218, 255))
    return fg


def make_smoke():
    fg = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    d.ellipse((2, 3, 13, 13), fill=(242, 246, 250, 255))
    d.ellipse((4, 4, 10, 9), fill=WHITE)
    return fg


def make_confetti():
    img = Image.new("RGBA", (6, 8), WHITE)
    return img


def make_butterfly(open_wings):
    fg = Image.new("RGBA", (16, 14), (0, 0, 0, 0))
    d = ImageDraw.Draw(fg)
    wing = (255, 164, 208, 255)
    spot = (255, 236, 136, 255)
    if open_wings:
        d.ellipse((1, 2, 7, 9), fill=wing)
        d.ellipse((8, 2, 14, 9), fill=wing)
        d.ellipse((2, 7, 7, 12), fill=wing)
        d.ellipse((8, 7, 13, 12), fill=wing)
        d.rectangle((3, 4, 4, 5), fill=spot)
        d.rectangle((11, 4, 12, 5), fill=spot)
    else:
        d.ellipse((4, 3, 7, 10), fill=wing)
        d.ellipse((8, 3, 11, 10), fill=wing)
    d.rectangle((7, 3, 8, 10), fill=INK)
    return add_outline(fg)


def build_all():
    s = {}
    s["cat_down_0"], s["cat_down_1"] = make_cat_front(0), make_cat_front(1)
    s["cat_up_0"], s["cat_up_1"] = make_cat_back(0), make_cat_back(1)
    s["cat_side_0"], s["cat_side_1"] = make_cat_side(0), make_cat_side(1)
    s["owl_0"], s["owl_1"] = make_owl(0), make_owl(1)

    s["grass_0"], s["grass_1"], s["grass_2"] = make_grass(0), make_grass(1), make_grass(2)
    s["path"] = make_path()
    s["water"] = make_water()
    s["tree"] = make_tree(with_apples=False)
    s["tree_apple"] = make_tree(with_apples=True)
    s["flower_red"] = make_flower("white")
    s["flower_blue"] = make_flower("blue")
    s["bush"] = make_flower("bush")
    s["rock"] = make_rock()
    s["bubble"] = make_bubble()

    # 4 Cozy Gable Cottages matching Image 3 + clear visual riddle details
    s["house_red"] = make_house(
        96, 96,
        roof_main=(242, 104, 88, 255), roof_hi=(255, 156, 134, 255), roof_dk=(196, 66, 56, 255),
        wall_main=(255, 249, 236, 255), wall_sh=(234, 222, 198, 255), wall_trim=(214, 196, 170, 255),
        door_col=(188, 108, 66, 255), style="plain"
    )
    s["house_blue"] = make_house(
        96, 96,
        roof_main=(74, 158, 244, 255), roof_hi=(132, 202, 255, 255), roof_dk=(46, 114, 198, 255),
        wall_main=(236, 184, 148, 255), wall_sh=(208, 148, 112, 255), wall_trim=(174, 110, 78, 255),
        door_col=(128, 76, 48, 255), style="brick"
    )
    s["house_hut"] = make_house(
        96, 96,
        roof_main=(246, 198, 82, 255), roof_hi=(255, 230, 138, 255), roof_dk=(202, 148, 44, 255),
        wall_main=(194, 132, 78, 255), wall_sh=(160, 100, 56, 255), wall_trim=(122, 72, 38, 255),
        door_col=(104, 62, 36, 255), style="wood"
    )
    s["house_main"] = make_house(
        160, 128,
        roof_main=(156, 106, 224, 255), roof_hi=(198, 158, 252, 255), roof_dk=(114, 68, 182, 255),
        wall_main=(255, 247, 232, 255), wall_sh=(234, 218, 196, 255), wall_trim=(168, 110, 68, 255),
        door_col=(186, 64, 78, 255), style="main"
    )

    s["fx_star"], s["fx_heart"], s["fx_dust"] = make_star(), make_fx_heart(), make_dust()
    s["fx_smoke"], s["fx_confetti"] = make_smoke(), make_confetti()
    s["butterfly_0"], s["butterfly_1"] = make_butterfly(True), make_butterfly(False)
    s["quest_key"], s["quest_fish"], s["quest_box"] = make_quest_key(), make_quest_fish(), make_quest_box()
    s["heart_full"], s["heart_empty"] = make_heart(True), make_heart(False)
    s["path_dot"] = make_path_dot()
    return s


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    sprites = build_all()
    for name, img in sprites.items():
        img.save(os.path.join(out, name + ".png"))
    if len(sys.argv) > 2:
        cols = 6
        rows = (len(sprites) + cols - 1) // cols
        sheet = Image.new("RGBA", (110 * cols, 110 * rows), (56, 78, 66, 255))
        for i, img in enumerate(sprites.values()):
            scale = max(1, 96 // max(img.size))
            big = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
            ox = (i % cols) * 110 + (110 - big.width) // 2
            oy = (i // cols) * 110 + (110 - big.height) // 2
            sheet.alpha_composite(big, (ox, oy))
        sheet.save(sys.argv[2])
    print(len(sprites), "sprites ->", out)
