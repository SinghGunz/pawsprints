"""Extract & pixel-clean commercial cozy pixel art sprites from generated plates -> 64 px/tile.

- Flood-fill white background removal (preserves white interiors like cat paws, stucco wall, speech bubble)
- JPEG fringe cleanup around crisp dark outlines
- Nearest/box fitting into exact 64px/tile Unity sprite grids + soft ground drop shadows
- Seamless 64x64 meadow grass, warm village cobble-dirt path, shimmering pond, flowers, HUD & FX

Usage: python tools/process_art.py <artifact_dir> <out_sprites_dir> [preview.png]
"""
from collections import deque
import os
import random
import sys
from PIL import Image, ImageDraw

INK = (27, 31, 43, 255)
SHAD = (28, 76, 46, 85)
WHITE = (255, 252, 245, 255)

# Harmonized sunlit meadow palette matching art_menu_bg & Image 3
GRASS_MAIN = (134, 212, 86, 255)
GRASS_HI = (158, 226, 102, 255)
GRASS_LO = (106, 188, 72, 255)
GRASS_DEEP = (72, 154, 66, 255)


def flood_remove_white(img, thresh=226, sat_max=34):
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
                if (r + g + b) / 3.0 >= 165 and (max(r, g, b) - min(r, g, b)) <= 45:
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


def extract_sprite(cell_img, target_w, target_h, fill_ratio=0.92, shadow_box=None, align_bottom=True, pixel_snap=True):
    """Extract isolated transparent sprite, trim tight, fit cleanly into (target_w, target_h)."""
    clean = flood_remove_white(cell_img)
    bbox = clean.getbbox()
    if bbox is None:
        return Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    cropped = clean.crop(bbox)

    # Preserve aspect ratio inside target canvas
    max_w = int(target_w * fill_ratio)
    max_h = int(target_h * fill_ratio)
    scale = min(max_w / cropped.width, max_h / cropped.height)
    nw = max(1, int(round(cropped.width * scale)))
    nh = max(1, int(round(cropped.height * scale)))

    # Box/Lanczos then hard-alpha threshold preserves crisp pixel outlines without fuzzy edges!
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    if pixel_snap:
        rpix = resized.load()
        for y in range(nh):
            for x in range(nw):
                r, g, b, a = rpix[x, y]
                rpix[x, y] = (r, g, b, 255) if a >= 135 else (0, 0, 0, 0)

    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    if shadow_box is not None:
        d = ImageDraw.Draw(canvas)
        d.ellipse(shadow_box, fill=SHAD)

    ox = (target_w - nw) // 2
    oy = (target_h - nh - 2) if align_bottom else (target_h - nh) // 2
    canvas.alpha_composite(resized, (ox, max(0, oy)))
    return canvas


def bounce_frame(img, dy=2):
    """Create a subtle cute step/bounce frame from a 64x64 sprite."""
    w, h = img.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    # Slight vertical squash-and-lift for bouncy pixel animation
    squashed = img.resize((w, h - dy), Image.Resampling.NEAREST)
    out.alpha_composite(squashed, (0, dy))
    return out


# ---------- Seamless 64x64 Environment Tiles & Cozy FX ----------
def make_grass(variant):
    img = Image.new("RGBA", (64, 64), GRASS_MAIN)
    d = ImageDraw.Draw(img)
    if variant == 1:
        d.ellipse((6, 10, 40, 38), fill=(144, 218, 92, 255))
    elif variant == 2:
        d.ellipse((20, 18, 56, 52), fill=(124, 204, 80, 255))

    # Crisp 2px-block grass tufts (matching 64px cozy scale)
    spots = [(12, 18), (44, 46)] if variant == 0 else [(38, 16), (14, 50)] if variant == 1 else [(26, 30), (50, 14), (10, 48)]
    for cx, cy in spots:
        d.rectangle((cx, cy, cx + 1, cy + 2), fill=GRASS_LO)
        d.rectangle((cx - 2, cy - 2, cx - 1, cy), fill=GRASS_LO)
        d.rectangle((cx + 2, cy - 2, cx + 3, cy), fill=GRASS_LO)
        d.rectangle((cx, cy - 4, cx + 1, cy - 2), fill=GRASS_HI)
    return img


def make_path():
    """Cozy warm sunlit sandy-dirt village path with soft rounded stepping stones (seamless 64x64)."""
    img = Image.new("RGBA", (64, 64), (232, 206, 162, 255))  # warm sunlit cream-sand
    d = ImageDraw.Draw(img)
    # Soft subtle sand texture patches (not noisy)
    d.ellipse((6, 8, 28, 26), fill=(240, 218, 178, 255))
    d.ellipse((34, 34, 58, 56), fill=(224, 196, 150, 255))
    # Cute scattered rounded stepping stones (gentle low-contrast cream pebbles)
    stones = [
        (6, 6, 26, 22),
        (36, 10, 56, 24),
        (10, 36, 30, 52),
        (38, 36, 58, 54),
    ]
    for x0, y0, x1, y1 in stones:
        d.rounded_rectangle((x0, y0 + 2, x1, y1 + 2), radius=5, fill=(192, 166, 126, 255))
        d.rounded_rectangle((x0, y0, x1, y1), radius=5, fill=(242, 232, 210, 255))
        d.rounded_rectangle((x0 + 2, y0 + 2, x1 - 2, y1 - 4), radius=4, fill=(250, 243, 228, 255))
    # Tiny warm pebbles
    for px0, py0 in [(31, 28), (52, 30), (16, 29), (34, 56)]:
        d.rectangle((px0, py0, px0 + 2, py0 + 2), fill=(196, 170, 130, 255))
    return img


def make_water(with_lily=False):
    """Sparkling sky-blue village pond water (64x64)."""
    img = Image.new("RGBA", (64, 64), (62, 184, 244, 255))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 63, 4), fill=(48, 162, 228, 255))
    for x0, y0, ln in [(8, 16, 14), (36, 28, 18), (12, 46, 16), (42, 54, 10)]:
        d.rectangle((x0, y0, x0 + ln, y0 + 1), fill=(238, 253, 255, 255))
        d.rectangle((x0 + 2, y0 + 2, x0 + ln - 2, y0 + 3), fill=(142, 224, 255, 255))
    if with_lily:
        d.ellipse((32, 10, 52, 26), fill=(76, 198, 92, 255), outline=INK, width=2)
        d.polygon([(42, 10), (46, 18), (42, 18)], fill=(62, 184, 244, 255))
        d.ellipse((36, 14, 42, 18), fill=(146, 234, 118, 255))
        # Tiny pink lotus blossom on lily pad!
        d.ellipse((43, 14, 50, 20), fill=(255, 164, 194, 255), outline=INK)
        d.rectangle((46, 16, 47, 17), fill=(255, 230, 108, 255))
    return img


def make_flower(kind):
    """Delicate 64x64 wildflowers, white daisies, and cute red-spotted mushrooms."""
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if kind == "white":
        for cx, cy in [(16, 18), (46, 42), (22, 50)]:
            for dx, dy in ((-4, 0), (4, 0), (0, -4), (0, 4), (-2, -2), (2, -2), (-2, 2), (2, 2)):
                d.rectangle((cx + dx - 1, cy + dy - 1, cx + dx + 1, cy + dy + 1), fill=WHITE)
            d.rectangle((cx - 2, cy - 2, cx + 2, cy + 2), fill=(255, 214, 72, 255))
            d.rectangle((cx - 1, cy + 5, cx + 1, cy + 8), fill=GRASS_DEEP)
    elif kind == "blue":
        for cx, cy, col in [
            (18, 22, (112, 190, 255, 255)),
            (44, 18, (255, 152, 186, 255)),
            (32, 46, (255, 224, 102, 255)),
        ]:
            for dx, dy in ((-3, 0), (3, 0), (0, -3), (0, 3)):
                d.rectangle((cx + dx - 1, cy + dy - 1, cx + dx + 1, cy + dy + 1), fill=col)
            d.rectangle((cx - 1, cy - 1, cx + 1, cy + 1), fill=WHITE)
            d.rectangle((cx - 1, cy + 4, cx + 1, cy + 7), fill=GRASS_DEEP)
    else:  # cute cozy mushroom pair
        for mx, my, s in [(20, 38, 10), (40, 44, 8)]:
            d.ellipse((mx - s, my + 2, mx + s, my + 10), fill=SHAD)
            d.rounded_rectangle((mx - s // 2, my - 2, mx + s // 2, my + 7), radius=2, fill=(255, 242, 218, 255), outline=INK, width=2)
            d.ellipse((mx - s, my - s - 2, mx + s, my + 2), fill=(238, 86, 78, 255), outline=INK, width=2)
            d.ellipse((mx - s // 2, my - s + 1, mx - s // 2 + 4, my - s + 5), fill=WHITE)
            d.ellipse((mx + 2, my - s + 3, mx + 5, my - s + 6), fill=WHITE)
    return img


def make_heart(full):
    img = Image.new("RGBA", (48, 44), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if full:
        main, hi, dk = (244, 78, 108, 255), (255, 198, 212, 255), (196, 42, 74, 255)
    else:
        main, hi, dk = (116, 124, 140, 255), (156, 164, 180, 255), (84, 90, 104, 255)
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
    d.ellipse((6, 6, 29, 29), fill=(255, 206, 62, 255), outline=(136, 80, 24, 255), width=3)
    d.ellipse((11, 11, 24, 24), fill=(255, 250, 204, 255))
    return img


def make_star():
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(16, 2), (20, 11), (30, 12), (22, 19), (24, 29), (16, 24), (8, 29), (10, 19), (2, 12), (12, 11)]
    d.polygon(pts, fill=(255, 222, 76, 255), outline=(164, 106, 24, 255))
    d.ellipse((12, 12, 20, 20), fill=WHITE)
    return img


def make_dust():
    img = Image.new("RGBA", (22, 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((3, 3, 18, 18), fill=(248, 240, 222, 255))
    return img


def make_smoke():
    img = Image.new("RGBA", (28, 28), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((3, 5, 24, 24), fill=(242, 247, 252, 255))
    d.ellipse((7, 7, 19, 17), fill=WHITE)
    return img


def make_confetti():
    return Image.new("RGBA", (10, 14), WHITE)


def make_butterfly(open_wings):
    img = Image.new("RGBA", (32, 28), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    wing = (255, 166, 212, 255)
    spot = (255, 238, 138, 255)
    if open_wings:
        d.ellipse((2, 4, 15, 17), fill=wing, outline=INK, width=2)
        d.ellipse((16, 4, 29, 17), fill=wing, outline=INK, width=2)
        d.ellipse((5, 14, 15, 24), fill=wing, outline=INK, width=2)
        d.ellipse((16, 14, 26, 24), fill=wing, outline=INK, width=2)
        d.ellipse((6, 8, 10, 12), fill=spot)
        d.ellipse((21, 8, 25, 12), fill=spot)
    else:
        d.ellipse((8, 6, 15, 20), fill=wing, outline=INK, width=2)
        d.ellipse((16, 6, 23, 20), fill=wing, outline=INK, width=2)
    d.rectangle((14, 6, 17, 21), fill=INK)
    return img


def find_latest(art_dir, prefix):
    matches = sorted(f for f in os.listdir(art_dir) if f.startswith(prefix) and f.endswith((".jpg", ".png")))
    if not matches:
        raise FileNotFoundError(f"No file matching {prefix}* in {art_dir}")
    return os.path.join(art_dir, matches[-1])


def build_all(art_dir, out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    s = {}

    # 1. Houses (2x2 orthographic plate)
    houses = Image.open(find_latest(art_dir, "art_houses_ortho_"))
    s["house_red"] = extract_sprite(crop_cell(houses, 2, 2, 0, 0), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_blue"] = extract_sprite(crop_cell(houses, 2, 2, 1, 0), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_hut"] = extract_sprite(crop_cell(houses, 2, 2, 0, 1), 192, 192, 0.94, (14, 172, 178, 191))
    s["house_main"] = extract_sprite(crop_cell(houses, 2, 2, 1, 1), 256, 256, 0.95, (14, 232, 242, 254))

    # 2. Characters (3x3 plate — top 2 rows are cat 3 dirs + owl 2 frames + bubble; row 3 col 2 has happy owl!)
    chars = Image.open(find_latest(art_dir, "art_characters_final_"))
    cat_d = extract_sprite(crop_cell(chars, 3, 3, 0, 0, 0.02), 64, 64, 0.90, (12, 50, 52, 62))
    cat_u = extract_sprite(crop_cell(chars, 3, 3, 1, 0, 0.02), 64, 64, 0.90, (12, 50, 52, 62))
    cat_s = extract_sprite(crop_cell(chars, 3, 3, 2, 0, 0.02), 64, 64, 0.90, (10, 50, 54, 62))
    s["cat_down_0"], s["cat_down_1"] = cat_d, bounce_frame(cat_d, 3)
    s["cat_up_0"], s["cat_up_1"] = cat_u, bounce_frame(cat_u, 3)
    s["cat_side_0"], s["cat_side_1"] = cat_s, bounce_frame(cat_s, 3)

    s["owl_0"] = extract_sprite(crop_cell(chars, 3, 3, 0, 1, 0.02), 64, 64, 0.92, (12, 50, 52, 62))
    s["owl_1"] = extract_sprite(crop_cell(chars, 3, 3, 1, 1, 0.02), 64, 64, 0.92, (12, 50, 52, 62))
    s["bubble"] = extract_sprite(crop_cell(chars, 3, 3, 2, 1, 0.02), 40, 44, 0.92, None, align_bottom=False)

    # 3. Portraits & Mini-Quest Items (3x2 plate)
    pi = Image.open(find_latest(art_dir, "art_portraits_items_final_"))
    s["portrait_cat"] = extract_sprite(crop_cell(pi, 3, 2, 0, 0, 0.015), 220, 220, 0.94, None, align_bottom=True)
    s["portrait_owl"] = extract_sprite(crop_cell(pi, 3, 2, 1, 0, 0.015), 220, 220, 0.94, None, align_bottom=True)
    s["portrait_box"] = extract_sprite(crop_cell(pi, 3, 2, 2, 0, 0.015), 220, 220, 0.92, None, align_bottom=False)
    s["quest_key"] = extract_sprite(crop_cell(pi, 3, 2, 0, 1, 0.02), 64, 64, 0.88, (14, 50, 50, 61))
    s["quest_fish"] = extract_sprite(crop_cell(pi, 3, 2, 1, 1, 0.02), 64, 64, 0.88, (12, 48, 52, 60))
    s["quest_box"] = extract_sprite(crop_cell(pi, 3, 2, 2, 1, 0.02), 64, 64, 0.88, (10, 48, 54, 61))

    # 4. Village Props (3x3 plate)
    props = Image.open(find_latest(art_dir, "art_props_4apples_"))
    s["tree"] = extract_sprite(crop_cell(props, 3, 3, 0, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["tree_apple"] = extract_sprite(crop_cell(props, 3, 3, 1, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["tree_sakura"] = extract_sprite(crop_cell(props, 3, 3, 2, 0, 0.015), 64, 64, 0.96, (8, 50, 56, 63))
    s["bush"] = extract_sprite(crop_cell(props, 3, 3, 0, 1, 0.02), 64, 64, 0.84, (10, 46, 54, 60))
    s["rock"] = extract_sprite(crop_cell(props, 3, 3, 1, 1, 0.02), 64, 64, 0.84, (10, 46, 54, 60))
    s["prop_sign"] = extract_sprite(crop_cell(props, 3, 3, 2, 1, 0.02), 64, 64, 0.88, (14, 50, 50, 61))
    s["prop_garden"] = extract_sprite(crop_cell(props, 3, 3, 0, 2, 0.02), 64, 64, 0.94, (6, 46, 58, 61))
    s["prop_picnic"] = extract_sprite(crop_cell(props, 3, 3, 1, 2, 0.02), 96, 96, 0.94, None, align_bottom=False)
    s["prop_lamp"] = extract_sprite(crop_cell(props, 3, 3, 2, 2, 0.02), 64, 64, 0.92, (20, 52, 44, 62))

    # 5. Menu Backdrop (1280x720)
    menu_bg = Image.open(find_latest(art_dir, "art_menu_bg_")).convert("RGBA").resize((1280, 720), Image.Resampling.LANCZOS)
    s["menu_bg"] = menu_bg

    # 6. Seamless 64x64 Tiles & FX
    s["grass_0"], s["grass_1"], s["grass_2"] = make_grass(0), make_grass(1), make_grass(2)
    s["path"] = make_path()
    s["water"] = make_water(with_lily=False)
    s["water_lily"] = make_water(with_lily=True)
    s["flower_red"] = make_flower("white")
    s["flower_blue"] = make_flower("blue")
    s["mushroom"] = make_flower("mushroom")

    s["heart_full"], s["heart_empty"] = make_heart(True), make_heart(False)
    s["path_dot"] = make_path_dot()
    s["fx_star"] = make_star()
    s["fx_heart"] = make_heart(True).resize((28, 26), Image.Resampling.NEAREST)
    s["fx_dust"] = make_dust()
    s["fx_smoke"] = make_smoke()
    s["fx_confetti"] = make_confetti()
    s["butterfly_0"], s["butterfly_1"] = make_butterfly(True), make_butterfly(False)

    for name, img in s.items():
        img.save(os.path.join(out_dir, name + ".png"))

    if preview_path:
        items = [(k, v) for k, v in s.items() if k != "menu_bg"]
        cols = 7
        rows = (len(items) + cols - 1) // cols
        sheet = Image.new("RGBA", (116 * cols, 116 * rows), (134, 212, 86, 255))
        for i, (k, img) in enumerate(items):
            scale = min(100 / img.width, 100 / img.height)
            big = img.resize((max(1, int(img.width * scale)), max(1, int(img.height * scale))), Image.Resampling.NEAREST)
            ox = (i % cols) * 116 + (116 - big.width) // 2
            oy = (i // cols) * 116 + (116 - big.height) // 2
            sheet.alpha_composite(big, (ox, oy))
        sheet.save(preview_path)

    print(f"Exported {len(s)} commercial 64px sprites -> {out_dir}")


if __name__ == "__main__":
    build_all(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
