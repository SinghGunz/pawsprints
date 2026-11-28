"""Extract & pixel-clean HD-2D Twilight Pixel Art sprites from generated plates -> 64 px/tile.

CatMathHouse 2.0 — HD-2D Twilight Edition (Eastward / Sea of Stars golden-hour palette):
- Flood-fill white background removal (preserves white interiors like cat paws, stucco wall, speech bubble)
- JPEG fringe cleanup around crisp dark plum outlines
- Nearest/box fitting into exact 64px/tile Unity sprite grids + twilight indigo drop shadows
- Seamless 64x64 twilight moss grass, slate cobblestone path, sunset-reflecting pond, flowers, HUD & FX
- WebGL-safe atmospheric lighting sprites: glow_amber, glow_purple, vignette, twilight fireflies

Usage: python tools/process_art.py <artifact_dir> <out_sprites_dir> [preview.png]
"""
from collections import deque
import math
import os
import sys
from PIL import Image, ImageDraw

INK = (26, 20, 42, 255)
SHAD = (20, 14, 38, 108)
SHAD_PURPLE = (48, 18, 86, 118)
WHITE = (255, 248, 236, 255)

# Harmonized HD-2D Twilight Moss palette (rich contrast for orange cat, amber lanterns & purple spirits)
GRASS_MAIN = (52, 96, 74, 255)
GRASS_HI = (84, 134, 92, 255)
GRASS_LO = (38, 74, 58, 255)
GRASS_DEEP = (28, 56, 46, 255)
LEAF_GOLD = (218, 146, 62, 255)
LEAF_CRIMSON = (188, 78, 66, 255)


def flood_remove_white(img, thresh=224, sat_max=36):
    """Remove solid white background using border flood-fill + 2-pass halo trim."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    pix = rgba.load()
    visited = [[False] * w for _ in range(h)]
    q = deque()

    def is_bg(r, g, b):
        return min(r, g, b) >= thresh and (max(r, g, b) - min(r, g, b)) <= sat_max

    for x in range(w):
        for y in (0, h - 1):
            r, g, b, a = pix[x, y]
            if is_bg(r, g, b):
                visited[y][x] = True
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if not visited[y][x]:
                r, g, b, a = pix[x, y]
                if is_bg(r, g, b):
                    visited[y][x] = True
                    q.append((x, y))

    while q:
        x, y = q.popleft()
        pix[x, y] = (0, 0, 0, 0)
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx]:
                r, g, b, a = pix[nx, ny]
                if is_bg(r, g, b):
                    visited[ny][nx] = True
                    q.append((nx, ny))

    # Trim pale JPEG fringe pixels adjacent to transparent background (never touches dark outline!)
    for _ in range(2):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = pix[x, y]
                if a == 0:
                    continue
                if (r + g + b) / 3.0 >= 168 and (max(r, g, b) - min(r, g, b)) <= 46:
                    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and pix[nx, ny][3] == 0:
                            to_clear.append((x, y))
                            break
        for x, y in to_clear:
            pix[x, y] = (0, 0, 0, 0)

    return rgba


def crop_cell(plate, cols, rows, col, row, margin=0.015):
    w, h = plate.size
    cw, ch = w / cols, h / rows
    x0 = int((col + margin) * cw)
    y0 = int((row + margin) * ch)
    x1 = int((col + 1 - margin) * cw)
    y1 = int((row + 1 - margin) * ch)
    return plate.crop((x0, y0, x1, y1))


def extract_sprite(cell_img, target_w, target_h, fill_ratio=0.92, shadow_box=None, align_bottom=True, pixel_snap=True, shadow_color=SHAD, remove_interior_white=False):
    """Extract isolated transparent sprite, trim tight, fit cleanly into (target_w, target_h)."""
    clean = flood_remove_white(cell_img)
    if remove_interior_white:
        cw, ch = clean.size
        cpix = clean.load()
        for y in range(ch):
            for x in range(cw):
                r, g, b, a = cpix[x, y]
                if a > 0 and min(r, g, b) >= 225 and (max(r, g, b) - min(r, g, b)) <= 28:
                    cpix[x, y] = (0, 0, 0, 0)
    bbox = clean.getbbox()
    if bbox is None:
        return Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    cropped = clean.crop(bbox)

    max_w = int(target_w * fill_ratio)
    max_h = int(target_h * fill_ratio)
    scale = min(max_w / cropped.width, max_h / cropped.height)
    nw = max(1, int(round(cropped.width * scale)))
    nh = max(1, int(round(cropped.height * scale)))

    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    if pixel_snap:
        rpix = resized.load()
        for y in range(nh):
            for x in range(nw):
                r, g, b, a = rpix[x, y]
                rpix[x, y] = (r, g, b, 255) if a >= 120 else (0, 0, 0, 0)

    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    if shadow_box is not None:
        d = ImageDraw.Draw(canvas)
        d.ellipse(shadow_box, fill=shadow_color)

    ox = (target_w - nw) // 2
    oy = (target_h - nh - 2) if align_bottom else (target_h - nh) // 2
    canvas.alpha_composite(resized, (ox, max(0, oy)))
    return canvas


def bounce_frame(img, dy=3):
    """Create a subtle cute step/bounce frame from a 64x64 sprite."""
    w, h = img.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    squashed = img.resize((w, h - dy), Image.Resampling.NEAREST)
    out.alpha_composite(squashed, (0, dy))
    return out


# ---------- Seamless 64x64 HD-2D Twilight Tiles & Lighting ----------
def make_grass(variant):
    img = Image.new("RGBA", (64, 64), GRASS_MAIN)
    d = ImageDraw.Draw(img)
    if variant == 1:
        d.ellipse((6, 10, 42, 40), fill=(58, 104, 78, 255))
    elif variant == 2:
        d.ellipse((18, 16, 56, 54), fill=(46, 86, 68, 255))

    spots = [(12, 18), (44, 46)] if variant == 0 else [(38, 16), (14, 50)] if variant == 1 else [(26, 30), (50, 14), (10, 48)]
    for cx, cy in spots:
        d.rectangle((cx, cy, cx + 1, cy + 2), fill=GRASS_LO)
        d.rectangle((cx - 2, cy - 2, cx - 1, cy), fill=GRASS_LO)
        d.rectangle((cx + 2, cy - 2, cx + 3, cy), fill=GRASS_LO)
        d.rectangle((cx, cy - 4, cx + 1, cy - 2), fill=GRASS_HI)

    # Occasional tiny fallen autumn maple speck for rich twilight village atmosphere
    if variant == 1:
        d.rectangle((48, 44, 50, 45), fill=LEAF_GOLD)
        d.rectangle((49, 45, 51, 46), fill=LEAF_CRIMSON)
    elif variant == 2:
        d.rectangle((14, 14, 16, 15), fill=LEAF_GOLD)
    return img


def make_path():
    """HD-2D twilight slate cobblestone village road with warm golden sunset highlights (seamless 64x64)."""
    img = Image.new("RGBA", (64, 64), (72, 74, 98, 255))  # twilight slate mortar base
    d = ImageDraw.Draw(img)
    stones = [
        (3, 3, 29, 19),
        (33, 3, 60, 19),
        (14, 23, 44, 41),
        (48, 23, 61, 41),
        (2, 23, 10, 41),
        (4, 45, 31, 61),
        (35, 45, 60, 61),
    ]
    for i, (x0, y0, x1, y1) in enumerate(stones):
        base = (118, 120, 148, 255) if i % 2 == 0 else (110, 114, 142, 255)
        hi = (158, 152, 174, 255) if i % 3 != 0 else (178, 156, 152, 255)  # subtle warm sunset catch-light
        dk = (86, 88, 116, 255)
        d.rounded_rectangle((x0, y0 + 2, x1, y1 + 1), radius=4, fill=dk)
        d.rounded_rectangle((x0, y0, x1, y1 - 1), radius=4, fill=base)
        d.rounded_rectangle((x0 + 2, y0 + 2, x1 - 3, y0 + 6), radius=2, fill=hi)
    # Warm golden dust flecks in mortar
    for px0, py0 in [(30, 20), (46, 43), (12, 43), (54, 20)]:
        d.rectangle((px0, py0, px0 + 1, py0 + 1), fill=(196, 154, 116, 255))
    return img


def make_water(with_lily=False):
    """Deep twilight indigo-teal reflective pond with golden sunset shimmer (64x64)."""
    img = Image.new("RGBA", (64, 64), (38, 86, 128, 255))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 63, 4), fill=(28, 66, 104, 255))
    # Sunset golden-amber & sky reflections on water ripples
    for x0, y0, ln, col in [
        (8, 14, 16, (255, 212, 138, 255)),
        (36, 28, 18, (158, 218, 246, 255)),
        (12, 44, 18, (255, 198, 126, 255)),
        (42, 54, 12, (164, 224, 250, 255)),
    ]:
        d.rectangle((x0, y0, x0 + ln, y0 + 1), fill=col)
        d.rectangle((x0 + 2, y0 + 2, x0 + ln - 2, y0 + 3), fill=(68, 134, 178, 255))
    if with_lily:
        d.ellipse((30, 10, 52, 26), fill=(48, 132, 86, 255), outline=INK, width=2)
        d.polygon([(41, 10), (45, 18), (41, 18)], fill=(38, 86, 128, 255))
        d.ellipse((35, 14, 41, 18), fill=(86, 178, 114, 255))
        d.ellipse((43, 14, 50, 20), fill=(255, 186, 204, 255), outline=INK)
        d.rectangle((46, 16, 47, 17), fill=(255, 232, 128, 255))
    return img


def make_flower(kind):
    """Twilight wildflowers: glowing moon-daisies, sunset marigolds, and glowing forest mushrooms."""
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if kind == "white":
        for cx, cy in [(16, 18), (46, 42), (22, 50)]:
            for dx, dy in ((-4, 0), (4, 0), (0, -4), (0, 4), (-2, -2), (2, -2), (-2, 2), (2, 2)):
                d.rectangle((cx + dx - 1, cy + dy - 1, cx + dx + 1, cy + dy + 1), fill=(255, 244, 214, 255))
            d.rectangle((cx - 2, cy - 2, cx + 2, cy + 2), fill=(255, 196, 72, 255))
            d.rectangle((cx - 1, cy + 5, cx + 1, cy + 8), fill=GRASS_DEEP)
    elif kind == "blue":
        for cx, cy, col in [
            (18, 22, (255, 168, 76, 255)),
            (44, 18, (242, 114, 152, 255)),
            (32, 46, (158, 198, 255, 255)),
        ]:
            for dx, dy in ((-3, 0), (3, 0), (0, -3), (0, 3)):
                d.rectangle((cx + dx - 1, cy + dy - 1, cx + dx + 1, cy + dy + 1), fill=col)
            d.rectangle((cx - 1, cy - 1, cx + 1, cy + 1), fill=WHITE)
            d.rectangle((cx - 1, cy + 4, cx + 1, cy + 7), fill=GRASS_DEEP)
    else:
        for mx, my, s in [(20, 38, 10), (40, 44, 8)]:
            d.ellipse((mx - s, my + 2, mx + s, my + 10), fill=SHAD)
            d.rounded_rectangle((mx - s // 2, my - 2, mx + s // 2, my + 7), radius=2, fill=(246, 232, 206, 255), outline=INK, width=2)
            d.ellipse((mx - s, my - s - 2, mx + s, my + 2), fill=(224, 86, 78, 255), outline=INK, width=2)
            d.ellipse((mx - s // 2, my - s + 1, mx - s // 2 + 4, my - s + 5), fill=(255, 238, 196, 255))
            d.ellipse((mx + 2, my - s + 3, mx + 5, my - s + 6), fill=(255, 238, 196, 255))
    return img


def make_radial_glow(size, rgb, max_alpha):
    """Smooth radial atmospheric light halo (WebGL-safe, zero shader overhead)."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    pix = img.load()
    cx = (size - 1) / 2.0
    r_max = size / 2.0
    r0, g0, b0 = rgb
    for y in range(size):
        for x in range(size):
            dist = math.hypot(x - cx, y - cx) / r_max
            if dist < 1.0:
                falloff = (1.0 - dist) ** 2.1
                a = int(max_alpha * falloff)
                if a > 0:
                    pix[x, y] = (r0, g0, b0, a)
    return img


def make_vignette(w=512, h=288):
    """Subtle HD-2D twilight plum edge vignette (transparent center so gameplay is 100% crisp)."""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pix = img.load()
    for y in range(h):
        ny = (y / (h - 1.0)) * 2.0 - 1.0
        for x in range(w):
            nx = (x / (w - 1.0)) * 2.0 - 1.0
            d = math.hypot(nx * 0.92, ny * 1.02)
            if d > 0.62:
                t = min(1.0, (d - 0.62) / 0.68)
                a = int(112 * (t ** 1.8))
                pix[x, y] = (20, 12, 36, a)
    return img


def make_heart(full):
    img = Image.new("RGBA", (48, 44), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if full:
        main, hi, dk = (246, 78, 110, 255), (255, 208, 218, 255), (186, 38, 72, 255)
    else:
        main, hi, dk = (88, 84, 114, 255), (122, 118, 148, 255), (56, 52, 80, 255)
    d.ellipse((4, 6, 24, 26), fill=main, outline=INK, width=3)
    d.ellipse((23, 6, 43, 26), fill=main, outline=INK, width=3)
    d.polygon([(5, 19), (42, 19), (24, 40), (23, 40)], fill=main)
    d.line([(5, 20), (23, 40), (24, 40), (42, 20)], fill=INK, width=3)
    d.polygon([(12, 26), (35, 26), (24, 37)], fill=dk)
    d.ellipse((10, 11, 16, 17), fill=hi)
    return img


def make_path_dot():
    img = Image.new("RGBA", (36, 36), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((2, 2, 33, 33), fill=(255, 186, 56, 70))
    d.ellipse((7, 7, 28, 28), fill=(255, 204, 68, 255), outline=(112, 62, 24, 255), width=3)
    d.ellipse((12, 12, 23, 23), fill=(255, 252, 214, 255))
    return img


def make_star():
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(16, 2), (20, 11), (30, 12), (22, 19), (24, 29), (16, 24), (8, 29), (10, 19), (2, 12), (12, 11)]
    d.polygon(pts, fill=(255, 214, 78, 255), outline=(144, 82, 24, 255))
    d.ellipse((12, 12, 20, 20), fill=WHITE)
    return img


def make_dust():
    img = Image.new("RGBA", (22, 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((3, 3, 18, 18), fill=(246, 224, 186, 255))
    return img


def make_smoke():
    img = Image.new("RGBA", (28, 28), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((3, 5, 24, 24), fill=(236, 234, 248, 255))
    d.ellipse((7, 7, 19, 17), fill=WHITE)
    return img


def make_confetti():
    return Image.new("RGBA", (10, 14), WHITE)


def make_firefly(bright):
    """Magical twilight golden firefly sprite (replaces daytime butterfly)."""
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if bright:
        d.ellipse((3, 3, 28, 28), fill=(255, 206, 76, 68))
        d.ellipse((8, 8, 23, 23), fill=(255, 226, 110, 160))
        d.ellipse((12, 12, 19, 19), fill=(255, 254, 232, 255))
    else:
        d.ellipse((7, 7, 24, 24), fill=(255, 186, 66, 52))
        d.ellipse((11, 11, 20, 20), fill=(255, 218, 98, 200))
        d.ellipse((13, 13, 18, 18), fill=(255, 250, 218, 255))
    return img


def find_latest(art_dir, prefix):
    matches = sorted(f for f in os.listdir(art_dir) if f.startswith(prefix) and f.endswith((".jpg", ".png")))
    if not matches:
        raise FileNotFoundError(f"No file matching {prefix}* in {art_dir}")
    return os.path.join(art_dir, matches[-1])


def build_all(art_dir, out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    s = {}

    # 1. Houses (2x2 orthographic twilight plate)
    houses = Image.open(find_latest(art_dir, "tw_houses_v2_"))
    s["house_red"] = extract_sprite(crop_cell(houses, 2, 2, 0, 0), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_blue"] = extract_sprite(crop_cell(houses, 2, 2, 1, 0), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_hut"] = extract_sprite(crop_cell(houses, 2, 2, 0, 1), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_main"] = extract_sprite(crop_cell(houses, 2, 2, 1, 1), 256, 256, 0.95, (14, 232, 242, 254))

    # 2. Characters & Storm Spirit Enemy (3x3 twilight plate)
    chars = Image.open(find_latest(art_dir, "tw_chars_enemies_"))
    cat_d = extract_sprite(crop_cell(chars, 3, 3, 0, 0, 0.02), 64, 64, 0.90, (12, 50, 52, 62))
    cat_u = extract_sprite(crop_cell(chars, 3, 3, 1, 0, 0.02), 64, 64, 0.90, (12, 50, 52, 62))
    cat_s = extract_sprite(crop_cell(chars, 3, 3, 2, 0, 0.02), 64, 64, 0.92, (10, 50, 54, 62))
    s["cat_down_0"], s["cat_down_1"] = cat_d, bounce_frame(cat_d, 3)
    s["cat_up_0"], s["cat_up_1"] = cat_u, bounce_frame(cat_u, 3)
    s["cat_side_0"], s["cat_side_1"] = cat_s, bounce_frame(cat_s, 3)

    s["owl_0"] = extract_sprite(crop_cell(chars, 3, 3, 0, 1, 0.02), 64, 64, 0.92, (12, 50, 52, 62))
    s["owl_1"] = extract_sprite(crop_cell(chars, 3, 3, 1, 1, 0.02), 64, 64, 0.92, (12, 50, 52, 62))
    s["bubble"] = extract_sprite(crop_cell(chars, 3, 3, 2, 1, 0.02), 40, 44, 0.92, None, align_bottom=False)

    s["enemy_0"] = extract_sprite(crop_cell(chars, 3, 3, 0, 2, 0.015), 64, 64, 0.92, (12, 52, 52, 62), shadow_color=SHAD_PURPLE)
    s["enemy_1"] = extract_sprite(crop_cell(chars, 3, 3, 1, 2, 0.015), 64, 64, 0.92, (12, 52, 52, 62), shadow_color=SHAD_PURPLE)

    # 3. Portraits & Mini-Quest Items (3x3 twilight plate — custom column bounds avoid cat/owl overlap)
    pi = Image.open(find_latest(art_dir, "tw_portraits_items_"))
    pw, ph = pi.size
    s["portrait_cat"] = extract_sprite(pi.crop((0, int(ph * 0.02), int(pw * 0.375), int(ph * 0.35))), 220, 220, 0.94, None, align_bottom=True)
    s["portrait_owl"] = extract_sprite(pi.crop((int(pw * 0.38), int(ph * 0.02), int(pw * 0.68), int(ph * 0.35))), 220, 220, 0.94, None, align_bottom=True)
    s["portrait_box"] = extract_sprite(pi.crop((int(pw * 0.68), int(ph * 0.02), pw, int(ph * 0.35))), 220, 220, 0.92, None, align_bottom=False)
    s["quest_key"] = extract_sprite(crop_cell(pi, 3, 3, 0, 2, 0.018), 64, 64, 0.90, (14, 50, 50, 61), remove_interior_white=True)
    s["quest_fish"] = extract_sprite(crop_cell(pi, 3, 3, 1, 2, 0.018), 64, 64, 0.90, (12, 48, 52, 60))
    s["quest_box"] = extract_sprite(crop_cell(pi, 3, 3, 2, 2, 0.018), 64, 64, 0.90, (10, 48, 54, 61))

    # 4. Village Maze Props & Trees (3x3 twilight plate)
    props = Image.open(find_latest(art_dir, "tw_props_"))
    s["tree"] = extract_sprite(crop_cell(props, 3, 3, 0, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["tree_apple"] = extract_sprite(crop_cell(props, 3, 3, 1, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["tree_sakura"] = extract_sprite(crop_cell(props, 3, 3, 2, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["hedge"] = extract_sprite(crop_cell(props, 3, 3, 0, 1, 0.015), 64, 64, 0.96, (4, 52, 60, 63))
    s["bush"] = extract_sprite(crop_cell(props, 3, 3, 0, 1, 0.015), 64, 64, 0.80, (10, 48, 54, 61))
    s["fence"] = extract_sprite(crop_cell(props, 3, 3, 1, 1, 0.015), 64, 64, 0.96, (4, 48, 60, 60), align_bottom=False, remove_interior_white=True)
    s["rock"] = extract_sprite(crop_cell(props, 3, 3, 2, 1, 0.018), 64, 64, 0.86, (10, 48, 54, 61))
    s["prop_lamp"] = extract_sprite(crop_cell(props, 3, 3, 0, 2, 0.018), 64, 64, 0.94, (18, 52, 46, 62))
    s["prop_sign"] = extract_sprite(crop_cell(props, 3, 3, 1, 2, 0.018), 64, 64, 0.92, (12, 50, 52, 62))
    s["prop_garden"] = extract_sprite(crop_cell(props, 3, 3, 2, 2, 0.018), 64, 64, 0.92, (6, 48, 58, 61))

    # 5. Menu Backdrop (1280x720 HD-2D Twilight)
    menu_bg = Image.open(find_latest(art_dir, "tw_menu_bg_")).convert("RGBA").resize((1280, 720), Image.Resampling.LANCZOS)
    s["menu_bg"] = menu_bg

    # 6. Seamless 64x64 Twilight Tiles, Lighting & FX
    s["grass_0"], s["grass_1"], s["grass_2"] = make_grass(0), make_grass(1), make_grass(2)
    s["path"] = make_path()
    s["water"] = make_water(with_lily=False)
    s["water_lily"] = make_water(with_lily=True)
    s["flower_red"] = make_flower("white")
    s["flower_blue"] = make_flower("blue")
    s["mushroom"] = make_flower("mushroom")

    s["glow_amber"] = make_radial_glow(192, (255, 184, 76), 115)
    s["glow_purple"] = make_radial_glow(128, (164, 82, 255), 110)
    s["vignette"] = make_vignette(512, 288)

    s["heart_full"], s["heart_empty"] = make_heart(True), make_heart(False)
    s["path_dot"] = make_path_dot()
    s["fx_star"] = make_star()
    s["fx_heart"] = make_heart(True).resize((28, 26), Image.Resampling.NEAREST)
    s["fx_dust"] = make_dust()
    s["fx_smoke"] = make_smoke()
    s["fx_confetti"] = make_confetti()
    s["butterfly_0"], s["butterfly_1"] = make_firefly(True), make_firefly(False)

    for name, img in s.items():
        img.save(os.path.join(out_dir, name + ".png"))

    if preview_path:
        items = [(k, v) for k, v in s.items() if k not in ("menu_bg", "vignette")]
        cols = 8
        rows = (len(items) + cols - 1) // cols
        sheet = Image.new("RGBA", (116 * cols, 116 * rows), GRASS_MAIN)
        for i, (k, img) in enumerate(items):
            scale = min(100 / img.width, 100 / img.height)
            big = img.resize((max(1, int(img.width * scale)), max(1, int(img.height * scale))), Image.Resampling.NEAREST)
            ox = (i % cols) * 116 + (116 - big.width) // 2
            oy = (i // cols) * 116 + (116 - big.height) // 2
            sheet.alpha_composite(big, (ox, oy))
        sheet.save(preview_path)

    print(f"Exported {len(s)} HD-2D Twilight 64px sprites -> {out_dir}")


if __name__ == "__main__":
    build_all(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
