"""Generate 100% handcrafted pixel-art 9-slice RPG UI kit & 16-bit dithered twilight cover sky/vista.

Zero AI painterly gloss — authentic Stardew Valley / Eastward / Sea of Stars integer pixel art:
- 9-slice RPG frames (dark twilight slate-gold, carved walnut wood, recessed inset badge)
- 3D-beveled tactile pixel buttons (primary amber CTA, secondary twilight plum, active emerald-teal)
- Pixel RPG progress bar track & shiny striped fill + brass slider knob
- Crisp 16x16->32x32 pixel UI icons (speaker, star/coin, clock, dash lightning, scroll, title crest)
- Native 320x180 -> 1280x720 (4x nearest-neighbor) 16-bit Bayer-dithered twilight sky & meadow vista
  designed to sit behind LIVE animated in-game pixel sprites (houses, cat, owl, lamps, fireflies).

Usage: python tools/make_ui_and_cover.py <out_sprites_dir> [preview_ui.png]
"""
import math
import os
import random
import sys
from PIL import Image, ImageDraw

INK = (20, 14, 34, 255)


def upscale(img, factor):
    return img.resize((img.width * factor, img.height * factor), Image.Resampling.NEAREST)


def chamfer_mask(pix, w, h, cut=2):
    """Clear outer corner pixels for authentic chamfered RPG pixel-art corners."""
    for y in range(cut):
        for x in range(cut - y):
            pix[x, y] = (0, 0, 0, 0)
            pix[w - 1 - x, y] = (0, 0, 0, 0)
            pix[x, h - 1 - y] = (0, 0, 0, 0)
            pix[w - 1 - x, h - 1 - y] = (0, 0, 0, 0)


def draw_bevel_box(size, fill, border_hi, border_mid, border_lo, inner_shad, rivets=True, cut=2, corner_accent=None):
    """Draw a crisp native-pixel 9-slice RPG panel at 32x32, then 2x upscale -> 64x64."""
    w, h = size
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pix = img.load()

    # Outer dark ink silhouette
    d.rectangle((0, 0, w - 1, h - 1), fill=INK)
    # Main beveled frame
    d.rectangle((1, 1, w - 2, h - 2), fill=border_mid)
    # Top & left metallic/wood highlight
    d.line([(2, 1), (w - 3, 1)], fill=border_hi)
    d.line([(1, 2), (1, h - 3)], fill=border_hi)
    # Bottom & right shadow bevel
    d.line([(2, h - 2), (w - 3, h - 2)], fill=border_lo)
    d.line([(w - 2, 2), (w - 2, h - 3)], fill=border_lo)
    # Inner dark separator line
    d.rectangle((3, 3, w - 4, h - 4), outline=INK)
    # Interior fill
    d.rectangle((4, 4, w - 5, h - 5), fill=fill)
    # Subtle top interior drop-shadow for physical recessed depth
    d.line([(4, 4), (w - 5, 4)], fill=inner_shad)
    d.line([(4, 5), (w - 5, 5)], fill=inner_shad)

    # Chamfered pixel corners (with crisp diagonal dark ink pixel)
    chamfer_mask(pix, w, h, cut=cut)
    if cut == 2:
        for (cx, cy) in [(1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)]:
            pix[cx, cy] = INK
        for (cx, cy) in [(2, 2), (w - 3, 2), (2, h - 3), (w - 3, h - 3)]:
            pix[cx, cy] = border_hi if cy < h // 2 else border_lo

    if rivets:
        rc = corner_accent or border_hi
        for (rx, ry) in [(4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5)]:
            pix[rx, ry] = rc
            # tiny shadow under rivet
            if ry + 1 < h - 4:
                pix[rx, ry + 1] = inner_shad

    return upscale(img, 2)


def make_panel_dark():
    """Twilight slate-plum RPG HUD/Dialog frame with gilded antique-brass double bevel (64x64, border 16)."""
    return draw_bevel_box(
        (32, 32),
        fill=(28, 23, 46, 242),
        border_hi=(238, 194, 108, 255),
        border_mid=(176, 126, 62, 255),
        border_lo=(98, 64, 42, 255),
        inner_shad=(19, 15, 34, 248),
        rivets=True,
        cut=2,
        corner_accent=(255, 226, 150, 255),
    )


def make_panel_wood():
    """Carved warm-walnut wooden RPG plaque with brass corner studs (64x64, border 18)."""
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pix = img.load()

    # Outer dark ink
    d.rectangle((0, 0, 31, 31), fill=INK)
    # Carved warm oak border
    d.rectangle((1, 1, 30, 30), fill=(116, 72, 46, 255))
    d.line([(2, 1), (29, 1)], fill=(182, 126, 78, 255))
    d.line([(1, 2), (1, 29)], fill=(158, 102, 62, 255))
    d.line([(2, 30), (29, 30)], fill=(68, 38, 28, 255))
    d.line([(30, 2), (30, 29)], fill=(68, 38, 28, 255))

    # Inner gold trim line
    d.rectangle((3, 3, 28, 28), outline=(228, 182, 92, 255))
    # Deep cozy espresso-plum interior
    d.rectangle((4, 4, 27, 27), fill=(36, 26, 48, 246))
    # Subtle horizontal timber plank lines inside
    for y in (8, 14, 20, 25):
        d.line([(5, y), (26, y)], fill=(30, 21, 41, 246))
    d.line([(4, 4), (27, 4)], fill=(22, 16, 32, 250))

    chamfer_mask(pix, 32, 32, cut=2)
    for (cx, cy) in [(1, 1), (30, 1), (1, 30), (30, 30)]:
        pix[cx, cy] = INK
    # Brass corner brackets
    for (bx, by) in [(2, 2), (29, 2), (2, 29), (29, 29)]:
        pix[bx, by] = (250, 214, 124, 255)
    for (rx, ry) in [(5, 5), (26, 5), (5, 26), (26, 26)]:
        pix[rx, ry] = (232, 184, 96, 255)

    return upscale(img, 2)


def make_panel_inset():
    """Recessed dark plum-slate badge/portrait frame with subtle gold lip (64x64, border 14)."""
    return draw_bevel_box(
        (32, 32),
        fill=(20, 15, 34, 245),
        border_hi=(116, 98, 148, 255),
        border_mid=(78, 64, 108, 255),
        border_lo=(168, 134, 82, 255),
        inner_shad=(13, 10, 24, 252),
        rivets=False,
        cut=2,
    )


def make_button(face, hi, lo, lip, rim):
    """3D tactile beveled pixel RPG button (32x24 -> 64x48, border 14)."""
    w, h = 32, 24
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pix = img.load()

    # Outer crisp ink outline
    d.rectangle((0, 0, w - 1, h - 1), fill=INK)
    # Bottom 3D thickness lip (3px tall)
    d.rectangle((1, h - 4, w - 2, h - 2), fill=lip)
    # Main button face
    d.rectangle((1, 1, w - 2, h - 4), fill=face)
    # Crisp top highlight bevel + left glint
    d.line([(2, 1), (w - 3, 1)], fill=hi)
    d.line([(2, 2), (w - 3, 2)], fill=hi)
    d.line([(1, 2), (1, h - 5)], fill=rim)
    # Lower face shade right above the 3D lip
    d.line([(2, h - 5), (w - 3, h - 5)], fill=lo)
    d.line([(w - 2, 2), (w - 2, h - 5)], fill=lo)

    # Pixel-cut corners
    chamfer_mask(pix, w, h, cut=2)
    for (cx, cy) in [(1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)]:
        pix[cx, cy] = INK
    # Tiny bright specular pixel top-left
    pix[3, 3] = hi
    pix[4, 3] = hi

    return upscale(img, 2)


def make_bar_track():
    """Sleek recessed pixel progress bar track (24x12 -> 48x24, border 8)."""
    w, h = 24, 12
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pix = img.load()
    d.rectangle((0, 0, w - 1, h - 1), fill=INK)
    d.rectangle((1, 1, w - 2, h - 2), fill=(110, 82, 58, 255))
    d.line([(2, 1), (w - 3, 1)], fill=(208, 162, 92, 255))
    d.rectangle((2, 2, w - 3, h - 3), fill=(18, 14, 30, 255))
    d.line([(2, 2), (w - 3, 2)], fill=(12, 9, 22, 255))
    chamfer_mask(pix, w, h, cut=1)
    return upscale(img, 2)


def make_bar_fill():
    """White tintable pixel progress fill with crisp top specular sheen (24x10 -> 48x20, border 6)."""
    w, h = 24, 10
    img = Image.new("RGBA", (w, h), (230, 230, 230, 255))
    d = ImageDraw.Draw(img)
    d.line([(0, 0), (w - 1, 0)], fill=(255, 255, 255, 255))
    d.line([(0, 1), (w - 1, 1)], fill=(255, 255, 255, 255))
    d.line([(0, h - 1), (w - 1, h - 1)], fill=(175, 175, 175, 255))
    d.line([(0, h - 2), (w - 1, h - 2)], fill=(200, 200, 200, 255))
    return upscale(img, 2)


def make_slider_knob():
    """Tactile beveled golden-brass pixel slider knob (12x14 -> 24x28)."""
    w, h = 12, 14
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pix = img.load()
    d.rectangle((0, 0, w - 1, h - 1), fill=INK)
    d.rectangle((1, 1, w - 2, h - 2), fill=(244, 186, 86, 255))
    d.line([(2, 1), (w - 3, 1)], fill=(255, 238, 178, 255))
    d.line([(2, h - 2), (w - 3, h - 2)], fill=(154, 92, 42, 255))
    d.line([(4, 4), (4, h - 5)], fill=(176, 114, 52, 255))
    d.line([(7, 4), (7, h - 5)], fill=(176, 114, 52, 255))
    chamfer_mask(pix, w, h, cut=2)
    for (cx, cy) in [(1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)]:
        pix[cx, cy] = INK
    return upscale(img, 2)


def make_title_emblem():
    """Cute handcrafted pixel-art cat-ears & twilight star emblem crest (48x20 -> 96x40)."""
    w, h = 48, 20
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    gold = (248, 204, 92, 255)
    gold_hi = (255, 242, 176, 255)
    gold_lo = (168, 110, 42, 255)
    plum = (58, 38, 86, 255)

    # Winged scroll ribbons left & right
    d.polygon([(3, 12), (16, 10), (16, 15), (6, 16)], fill=gold, outline=INK)
    d.polygon([(44, 12), (31, 10), (31, 15), (41, 16)], fill=gold, outline=INK)
    d.line([(5, 12), (15, 11)], fill=gold_hi)
    d.line([(32, 11), (42, 12)], fill=gold_hi)

    # Central cat-ear medallion crest
    d.polygon([(17, 16), (17, 6), (21, 9), (26, 9), (30, 6), (30, 16)], fill=gold, outline=INK)
    d.rectangle((19, 10, 28, 15), fill=plum)
    # Tiny inner pink ears
    d.point((19, 8), fill=(242, 134, 138, 255))
    d.point((28, 8), fill=(242, 134, 138, 255))
    # Bright 5-pixel twilight star in center
    for (sx, sy) in [(23, 12), (24, 12), (23, 11), (24, 13), (22, 12), (25, 12)]:
        d.point((sx, sy), fill=gold_hi)
    # Little top sparkle above crest
    d.point((23, 3), fill=gold_hi)
    d.point((24, 3), fill=gold_hi)
    d.point((23, 2), fill=gold)
    d.point((24, 4), fill=gold_lo)
    return upscale(img, 2)


def make_icon_sound():
    """Crisp 16x16 -> 32x32 pixel speaker icon."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = (255, 232, 168, 255)
    d.rectangle((2, 6, 5, 10), fill=c, outline=INK)
    d.polygon([(5, 6), (9, 3), (9, 13), (5, 10)], fill=c, outline=INK)
    d.line([(11, 6), (12, 8), (11, 10)], fill=c)
    d.line([(13, 4), (14, 8), (13, 12)], fill=c)
    return upscale(img, 2)


def make_icon_star():
    """Crisp 16x16 -> 32x32 pixel golden score star."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(8, 1), (10, 6), (15, 6), (11, 9), (12, 14), (8, 11), (4, 14), (5, 9), (1, 6), (6, 6)]
    d.polygon(pts, fill=(255, 210, 74, 255), outline=INK)
    d.rectangle((7, 6, 8, 8), fill=(255, 250, 212, 255))
    return upscale(img, 2)


def make_icon_dash():
    """Crisp 16x16 -> 32x32 pixel lightning bolt icon for Dash [Shift]."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(9, 1), (3, 9), (8, 9), (6, 15), (13, 7), (8, 7)]
    d.polygon(pts, fill=(142, 255, 178, 255), outline=INK)
    d.line([(8, 3), (6, 7)], fill=(238, 255, 242, 255))
    return upscale(img, 2)


def make_icon_clock():
    """Crisp 16x16 -> 32x32 pixel pocket-watch icon."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle((6, 1, 9, 2), fill=(246, 198, 96, 255), outline=INK)
    d.ellipse((2, 3, 13, 14), fill=(246, 198, 96, 255), outline=INK)
    d.ellipse((4, 5, 11, 12), fill=(32, 24, 52, 255))
    d.line([(8, 6), (8, 9), (10, 9)], fill=(255, 232, 156, 255))
    return upscale(img, 2)


# ---------- 100% Handcrafted 16-bit Pixel-Art Twilight Vista Cover Backdrop ----------
def make_pixel_twilight_vista():
    """Authentic 320x180 -> 1280x720 (4x nearest) 16-bit Bayer-dithered twilight sky & village meadow.

    Designed specifically to pair with LIVE animated in-game sprites in Menu.unity
    (cottages, maple trees, street lamps, cat, owl, chimney smoke, golden fireflies) —
    ZERO AI gloss, ZERO mismatched resolution!
    """
    W, H = 320, 180
    img = Image.new("RGBA", (W, H), (24, 18, 46, 255))
    pix = img.load()
    d = ImageDraw.Draw(img)

    # 1. Classic 16-bit twilight sunset sky with 4x4 Bayer ordered pixel dithering
    bayer = [
        [0, 8, 2, 10],
        [12, 4, 14, 6],
        [3, 11, 1, 9],
        [15, 7, 13, 5],
    ]
    sky_stops = [
        (0, (24, 19, 48)),      # midnight twilight indigo
        (26, (40, 30, 74)),     # deep dusk violet
        (52, (68, 44, 92)),     # twilight plum
        (76, (118, 58, 92)),    # sunset magenta-rose
        (96, (176, 84, 78)),    # twilight coral
        (110, (224, 134, 78)),  # warm sunset amber
        (120, (248, 188, 108)), # golden horizon glow
    ]

    sky_h = 120
    for y in range(sky_h):
        # Find surrounding palette stops
        i = 0
        while i + 1 < len(sky_stops) and y >= sky_stops[i + 1][0]:
            i += 1
        y0, c0 = sky_stops[i]
        y1, c1 = sky_stops[min(i + 1, len(sky_stops) - 1)]
        t = 0.0 if y1 == y0 else (y - y0) / float(y1 - y0)
        for x in range(W):
            thresh = (bayer[y % 4][x % 4] + 0.5) / 16.0
            col = c1 if t > thresh else c0
            pix[x, y] = (*col, 255)

    # 2. Crisp 1-pixel stars & twinkling cross-sparkles in upper twilight sky
    rng = random.Random(42)
    for _ in range(46):
        sx = rng.randint(6, W - 7)
        sy = rng.randint(4, 68)
        bright = rng.random()
        if bright > 0.86:
            # Tiny 16-bit 5-pixel diamond twinkle
            col = (255, 246, 214, 255)
            dim = (196, 182, 232, 255)
            pix[sx, sy] = col
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                pix[sx + dx, sy + dy] = dim
        elif bright > 0.45:
            pix[sx, sy] = (232, 224, 250, 255)
        else:
            pix[sx, sy] = (158, 146, 204, 255)

    # 3. Crisp 16-bit pixel crescent moon (upper-left sky)
    mx, my = 46, 24
    for dy in range(-11, 12):
        for dx in range(-11, 12):
            r_outer = dx * dx + dy * dy
            r_cut = (dx - 5) * (dx - 5) + (dy + 2) * (dy + 2)
            if r_outer <= 92 and r_cut > 66:
                if r_outer >= 76:
                    pix[mx + dx, my + dy] = (242, 214, 134, 255)
                else:
                    pix[mx + dx, my + dy] = (255, 244, 196, 255)

    # 4. Crisp pixel-art twilight clouds (flat pixel puffs with golden sunset under-rim!)
    def draw_pixel_cloud(cx, cy, puffs):
        # Top violet shade, mid rose, lit amber underside
        for px, py, rx, ry in puffs:
            d.ellipse((cx + px - rx, cy + py - ry, cx + px + rx, cy + py + ry), fill=(84, 54, 102, 255))
        for px, py, rx, ry in puffs:
            d.ellipse((cx + px - rx + 1, cy + py - ry + 2, cx + px + rx - 1, cy + py + ry), fill=(154, 82, 98, 255))
        for px, py, rx, ry in puffs:
            d.ellipse((cx + px - rx + 2, cy + py + 1, cx + px + rx - 2, cy + py + ry), fill=(238, 158, 96, 255))

    draw_pixel_cloud(54, 62, [(-20, 2, 16, 6), (-4, -3, 18, 8), (16, 1, 15, 6), (30, 3, 10, 4)])
    draw_pixel_cloud(262, 54, [(-24, 3, 14, 5), (-6, -2, 19, 8), (15, 0, 17, 7), (32, 3, 12, 4)])
    draw_pixel_cloud(162, 74, [(-18, 2, 14, 5), (0, -1, 16, 6), (18, 2, 13, 5)])

    # 5. Far silhouetted mountain ridge (deep plum-indigo)
    far_ridge = []
    for x in range(W):
        h = 104 - int(14 * math.sin(x * 0.022 + 0.5) + 7 * math.sin(x * 0.055) + 3 * math.cos(x * 0.11))
        far_ridge.append((x, h))
    d.polygon([(0, H)] + far_ridge + [(W - 1, H)], fill=(54, 38, 76, 255))

    # 6. Mid distant pine-forest hill silhouette (rich twilight spruce)
    mid_ridge = []
    for x in range(W):
        base = 113 - int(7 * math.sin(x * 0.032 - 1.1) + 4 * math.cos(x * 0.07))
        # Tiny jagged pixel conifer treetops along the ridge
        pine = (x % 5 in (2, 3)) * 2 + (x % 5 == 2) * 1
        mid_ridge.append((x, base - pine))
    d.polygon([(0, H)] + mid_ridge + [(W - 1, H)], fill=(36, 56, 58, 255))

    # 7. Foreground twilight village meadow (harmonized exact match to in-game grass_0/1/2!)
    for y in range(118, H):
        for x in range(W):
            if y < 123:
                col = (40, 74, 58) if (x + y) % 2 == 0 else (46, 84, 64)
            elif y < 138:
                col = (48, 88, 68)
            else:
                col = (52, 96, 74)
            pix[x, y] = (*col, 255)

    # Subtle meadow grass tufts & tiny fallen autumn maple leaves (matching in-game ground!)
    for _ in range(70):
        gx = rng.randint(4, W - 5)
        gy = rng.randint(122, H - 5)
        d.rectangle((gx, gy, gx + 1, gy), fill=(38, 74, 58, 255))
        d.point((gx, gy - 1), fill=(84, 134, 92, 255))
    for _ in range(28):
        lx = rng.randint(6, W - 6)
        ly = rng.randint(124, H - 4)
        col = (218, 146, 62, 255) if rng.random() > 0.4 else (188, 78, 66, 255)
        d.rectangle((lx, ly, lx + 1, ly), fill=col)

    # 8. Cozy horizontal twilight cobblestone village lane across foreground + cottage garden paths
    def draw_cobble_pixel(x, y, y_base):
        row_idx = (y - y_base) // 5
        in_row = (y - y_base) % 5
        offset = 4 if row_idx % 2 else 0
        in_col = (x + offset) % 9
        if in_row == 0 or in_col == 0:
            pix[x, y] = (64, 68, 92, 255)  # twilight slate mortar
        elif in_row == 1:
            pix[x, y] = (154, 148, 174, 255) if ((x // 9) + row_idx) % 3 else (178, 156, 152, 255)
        elif in_row == 4:
            pix[x, y] = (84, 88, 114, 255)
        else:
            pix[x, y] = (116, 120, 148, 255) if ((x // 9) + row_idx) % 2 else (108, 112, 140, 255)

    # Main winding horizontal village cobblestone lane (spacious plaza for Cat & Owl!)
    for x in range(W):
        wave = int(round(3.0 * math.sin(x * 0.025 + 0.6)))
        y0 = 152 + wave
        y1 = 171 + wave
        if 0 <= y0 - 1 < H:
            pix[x, y0 - 1] = (34, 58, 50, 255)
        if 0 <= y1 + 1 < H:
            pix[x, y1 + 1] = (34, 58, 50, 255)
        for y in range(max(0, y0), min(H, y1 + 1)):
            draw_cobble_pixel(x, y, 148)

    # Short stepping-stone walkways linking left cottage & right cottage down to the main lane
    for (cx, w_half) in [(62, 12), (256, 14)]:
        for y in range(134, 158):
            for x in range(cx - w_half, cx + w_half + 1):
                if 0 <= x < W and 0 <= y < H:
                    draw_cobble_pixel(x, y, 134)
            if 0 <= cx - w_half - 1 < W:
                pix[cx - w_half - 1, y] = (34, 58, 50, 255)
            if 0 <= cx + w_half + 1 < W:
                pix[cx + w_half + 1, y] = (34, 58, 50, 255)

    # 9. Tiny pixel wildflowers scattered on meadow sides
    flower_cols = [(255, 242, 206, 255), (255, 176, 88, 255), (242, 126, 158, 255), (164, 206, 255, 255)]
    for _ in range(36):
        fx = rng.randint(6, W - 7)
        fy = rng.randint(125, H - 6)
        if pix[fx, fy][:3] in ((48, 88, 68), (52, 96, 74)):
            pix[fx, fy] = rng.choice(flower_cols)
            pix[fx, fy + 1] = (28, 56, 46, 255)

    return upscale(img, 4)  # 320x180 -> exact 1280x720 crisp 4x4 pixel blocks!


def build_all(out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    ui = {}

    ui["ui_panel_dark"] = make_panel_dark()
    ui["ui_panel_wood"] = make_panel_wood()
    ui["ui_panel_inset"] = make_panel_inset()

    ui["ui_btn_amber"] = make_button(
        face=(244, 172, 68, 255),
        hi=(255, 226, 138, 255),
        lo=(208, 126, 44, 255),
        lip=(146, 76, 32, 255),
        rim=(255, 206, 112, 255),
    )
    ui["ui_btn_plum"] = make_button(
        face=(66, 54, 102, 255),
        hi=(116, 98, 158, 255),
        lo=(48, 38, 78, 255),
        lip=(32, 24, 54, 255),
        rim=(92, 76, 134, 255),
    )
    ui["ui_btn_teal"] = make_button(
        face=(56, 154, 124, 255),
        hi=(118, 218, 176, 255),
        lo=(38, 116, 96, 255),
        lip=(26, 78, 68, 255),
        rim=(88, 188, 152, 255),
    )
    ui["ui_btn_disabled"] = make_button(
        face=(54, 48, 72, 255),
        hi=(76, 70, 96, 255),
        lo=(42, 36, 58, 255),
        lip=(28, 24, 42, 255),
        rim=(66, 60, 86, 255),
    )

    ui["ui_bar_track"] = make_bar_track()
    ui["ui_bar_fill"] = make_bar_fill()
    ui["ui_slider_knob"] = make_slider_knob()
    ui["ui_title_emblem"] = make_title_emblem()
    ui["ui_icon_sound"] = make_icon_sound()
    ui["ui_icon_star"] = make_icon_star()
    ui["ui_icon_dash"] = make_icon_dash()
    ui["ui_icon_clock"] = make_icon_clock()

    # Replace AI-looking menu_bg.png with our authentic 16-bit dithered twilight vista!
    vista = make_pixel_twilight_vista()
    vista.save(os.path.join(out_dir, "menu_bg.png"))

    for name, img in ui.items():
        img.save(os.path.join(out_dir, name + ".png"))

    if preview_path:
        cols = 5
        rows = (len(ui) + cols - 1) // cols
        sheet = Image.new("RGBA", (150 * cols, 110 * rows), (28, 23, 46, 255))
        for i, (k, img) in enumerate(ui.items()):
            scale = min(124 / img.width, 84 / img.height)
            big = img.resize((max(1, int(img.width * scale)), max(1, int(img.height * scale))), Image.Resampling.NEAREST)
            ox = (i % cols) * 150 + (150 - big.width) // 2
            oy = (i // cols) * 110 + (110 - big.height) // 2
            sheet.alpha_composite(big, (ox, oy))
        sheet.save(preview_path)

    print(f"Exported {len(ui)} handcrafted 9-slice pixel UI sprites + 16-bit twilight vista -> {out_dir}")


if __name__ == "__main__":
    build_all(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
