"""Generate all pixel-art sprites for CatMathHouse.

Usage: python make_sprites.py <out_dir> [preview.png]
Every sprite is drawn in code (no external assets), 16 px = 1 tile.
"""
import os, random, sys
from PIL import Image, ImageDraw

PAL = {
    '.': None,
    'k': (59, 36, 23),     # outline
    'o': (242, 158, 76),   # orange fur
    'd': (200, 105, 42),   # stripe
    'w': (255, 244, 224),  # white
    'p': (244, 163, 180),  # pink
    'e': (26, 26, 26),     # eye
    'b': (140, 98, 57),    # owl brown
    'c': (238, 214, 170),  # owl belly
    'v': (190, 160, 110),  # belly marks
    'y': (255, 214, 64),   # owl iris
    'a': (240, 140, 40),   # beak / feet
    'g': (40, 40, 40),     # glasses
}


def from_rows(rows, mirror=False):
    if mirror:
        rows = [r + r[::-1] for r in rows]
    h, w = len(rows), len(rows[0])
    assert all(len(r) == w for r in rows), [len(r) for r in rows]
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if PAL[ch]:
                img.putpixel((x, y), PAL[ch] + (255,))
    return img


def shift_down(img, n=1):
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    out.paste(img.crop((0, 0, img.width, img.height - n)), (0, n))
    return out


# ---------- cat (left halves, mirrored) ----------
CAT_HEAD = [
    "........",
    "...k....",
    "..kok...",
    "..kpokkk",
    "..kooooo",
    ".koooood",
]
CAT_FRONT = CAT_HEAD + [
    ".kooweoo",
    ".kooeeoo",
    ".koowwwp",
    ".kowwwwk",
    "..kowwww",
    "...kkkkk",
    "..koooww",
    "..kodoww",
    "..kooooo",
    "..kwwk..",
]
CAT_BACK = CAT_HEAD + [
    ".kodoooo",
    ".kooodoo",
    ".koooooo",
    ".kodoooo",
    "..kooooo",
    "..kooodo",
    "..koodoo",
    "..kodooo",
    "..kooooo",
    "..kook..",
]
# side view, facing right (full 16 wide)
CAT_SIDE = [
    "................",
    "........k....k..",
    ".......kok..kok.",
    ".......kpokkopk.",
    "......koooooooook"[:16],
    "......kooodooook"[:16],
    "......kooooowe.k".replace('.', 'o'),
    "......koooooeeok",
    "......koooooowwp",
    "k.....koooowwwkk".replace('kk', 'k.'),
    "dk.kkkkkoowwwwk.",
    ".dkooooookkkkk..",
    ".kodoodooooowk..",
    ".kooodooodooowk.",
    "..kooooooooooook"[:16],
    "..kwwk....kwwk..",
]
CAT_SIDE[0] = "................"
CAT_SIDE[6] = "......" + "kooooowe" + "ok"
CAT_SIDE[4] = "......k" + "o" * 8 + "k"
CAT_SIDE[5] = "......k" + "ooodoooo" + "k"
CAT_SIDE[14] = "..k" + "o" * 11 + "k."

OWL = [
    "........",
    "..k.....",
    "..kk....",
    "..kbkkkk",
    ".kbbbbbb",
    ".kbwwwwb",
    ".kgggggb",
    ".kgyeyg.",
    ".kgggggb",
    ".kbbbbba",
    ".kbccccc",
    ".kbcvcvc",
    ".kbccccc",
    "..kbcvcv",
    "..kkkkkk",
    "...aa...",
]
OWL[7] = ".kgyeygb"
OWL[6] = ".kbgggggg"[:8]
OWL[8] = ".kbggggg"


# ---------- tiles ----------
def noise_tile(base, dots, seed):
    rnd = random.Random(seed)
    img = Image.new('RGBA', (16, 16), base + (255,))
    for _ in range(28):
        img.putpixel((rnd.randrange(16), rnd.randrange(16)), rnd.choice(dots) + (255,))
    return img


def grass(seed):
    img = noise_tile((106, 190, 48), [(90, 168, 40), (128, 206, 70)], seed)
    rnd = random.Random(seed + 99)
    for _ in range(3):  # tiny blades
        x, y = rnd.randrange(1, 15), rnd.randrange(2, 15)
        img.putpixel((x, y), (70, 140, 30, 255))
        img.putpixel((x, y - 1), (70, 140, 30, 255))
    return img


def path():
    return noise_tile((217, 160, 102), [(196, 140, 86), (232, 186, 130)], 7)


def tree():
    img = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle((6, 11, 9, 15), fill=(102, 57, 49))
    d.ellipse((0, 0, 15, 13), fill=(34, 110, 50), outline=(20, 60, 30))
    d.ellipse((3, 2, 10, 8), fill=(55, 148, 70))
    d.point([(5, 4), (8, 3), (11, 6)], fill=(90, 190, 90))
    return img


def flower(color):
    img = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    for (cx, cy) in [(4, 5), (11, 10)]:
        for dx, dy in [(0, -1), (0, 1), (-1, 0), (1, 0)]:
            img.putpixel((cx + dx, cy + dy), color + (255,))
        img.putpixel((cx, cy), (255, 230, 80, 255))
    return img


def rock():
    img = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((3, 6, 13, 14), fill=(150, 150, 160), outline=(80, 80, 90))
    d.ellipse((5, 7, 9, 10), fill=(190, 190, 200))
    return img


def bubble():
    img = Image.new('RGBA', (8, 10), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 7, 7), fill=(255, 255, 255), outline=(40, 40, 40))
    d.line((3, 2, 3, 4), fill=(220, 40, 40)); d.line((4, 2, 4, 4), fill=(220, 40, 40))
    d.point([(3, 6), (4, 6)], fill=(220, 40, 40))
    d.point([(3, 8), (4, 8), (3, 9)], fill=(40, 40, 40))
    return img


# ---------- houses (top-down 3/4 view) ----------
def house(w, h, roof, roof_dark, wall, wall_dark, door, style):
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    roof_h = int(h * 0.55)
    ol = (40, 28, 24)
    # walls
    d.rectangle((2, roof_h - 2, w - 3, h - 1), fill=wall, outline=ol)
    if style == 'wood':
        for y in range(roof_h + 2, h - 1, 4):
            d.line((3, y, w - 4, y), fill=wall_dark)
    elif style == 'brick':
        for i, y in enumerate(range(roof_h + 1, h - 1, 3)):
            d.line((3, y, w - 4, y), fill=wall_dark)
            for x in range(4 + (i % 2) * 3, w - 4, 6):
                d.line((x, y, x, y + 2), fill=wall_dark)
    # roof (trapezoid overhang)
    d.polygon([(0, roof_h), (w - 1, roof_h), (w - 5, 2), (4, 2)], fill=roof, outline=ol)
    for y in range(6, roof_h, 4):
        d.line((3, y, w - 4, y), fill=roof_dark)
    d.line((4, 3, w - 5, 3), fill=tuple(min(255, c + 40) for c in roof))
    # door
    dw = 10 if w > 60 else 8
    dx = w // 2 - dw // 2
    d.rectangle((dx, h - 14, dx + dw - 1, h - 1), fill=door, outline=ol)
    d.point((dx + dw - 3, h - 7), fill=(255, 220, 90))
    # windows
    for wx in ([6, w - 16] if w > 60 else [5, w - 13]):
        if wx + 9 >= dx and wx <= dx + dw:
            continue
        d.rectangle((wx, roof_h + 3, wx + 8, roof_h + 10), fill=(150, 220, 255), outline=ol)
        d.line((wx + 4, roof_h + 3, wx + 4, roof_h + 10), fill=ol)
    if style == 'main':
        d.rectangle((w - 18, 0, w - 12, 10), fill=(120, 80, 70), outline=ol)  # chimney
        for wx in [6, w - 16]:
            d.rectangle((wx, roof_h + 11, wx + 8, roof_h + 13), fill=(120, 70, 40))
            d.point([(wx + 2, roof_h + 11), (wx + 6, roof_h + 11)], fill=(240, 80, 120))
        # star sign above door
        d.rectangle((w // 2 - 6, roof_h - 1, w // 2 + 5, roof_h + 5), fill=(255, 230, 120), outline=ol)
        d.point([(w // 2 - 1, roof_h + 2), (w // 2, roof_h + 2), (w // 2 - 1, roof_h + 1), (w // 2, roof_h + 3)], fill=(220, 60, 60))
    return img


# ---------- small effect sprites ----------
def star():
    rows = [
        "...y...",
        "...y...",
        "..yyy..",
        "yyywyyy",
        ".yyyyy.",
        "..yyy..",
        ".yy.yy.",
    ]
    pal = {'y': (255, 214, 64), 'w': (255, 255, 230)}
    return small(rows, pal)


def heart():
    rows = [
        ".rr.rr.",
        "rwrrrrr",
        "rrrrrrr",
        ".rrrrr.",
        "..rrr..",
        "...r...",
    ]
    return small(rows, {'r': (240, 80, 110), 'w': (255, 200, 210)})


def dust():
    rows = [".ww.", "wwww", "wwww", ".ww."]
    return small(rows, {'w': (240, 225, 200)})


def smoke():
    rows = ["..ww..", ".wwww.", "wwwwww", "wwwwww", ".wwww.", "..ww.."]
    return small(rows, {'w': (225, 225, 230)})


def confetti():
    return small(["ww", "ww", "ww"], {'w': (255, 255, 255)})  # tinted in Unity


def butterfly(open_wings):
    if open_wings:
        rows = ["pp.k.pp", "pwpkpwp", "ppp.ppp", ".pp.pp.", ".p...p."]
    else:
        rows = [".......", ".pwkwp.", "..pkp..", "..p.p..", "......."]
    return small(rows, {'p': (250, 150, 200), 'w': (255, 230, 120), 'k': (60, 40, 40)})


# ---------- mini-quest & HUD sprites ----------
def quest_key():
    rows = [
        "................",
        ".....kkkkk......",
        "....kYYYYYk.....",
        "...kYYkkkYYk....",
        "...kYk...kYk....",
        "...kYYkkkYYk....",
        "....kYYYYYk.....",
        ".....kkYkk......",
        "......kYk.......",
        "......kYkkk.....",
        "......kYYYk.....",
        "......kYkkk.....",
        "......kYkk......",
        "......kYYk......",
        "......kkkk......",
        "................",
    ]
    return small(rows, {'k': (70, 45, 20), 'Y': (255, 212, 64)})


def quest_fish():
    rows = [
        "................",
        "................",
        "................",
        "......kkkkkk....",
        "....kkbbbbbbkk..",
        "..kkbllbbbbwbbk.",
        ".kbbllbbbbbebbk.",
        ".kbbbbbbbbbbbbk.",
        "kkbbbbbbbbbbbbk.",
        "kbbbkkbbbbbbbkk.",
        ".kbb..kkkkkkk...",
        "..kk............",
        "................",
        "................",
        "................",
        "................",
    ]
    return small(rows, {
        'k': (35, 50, 75),
        'b': (100, 175, 235),
        'l': (175, 225, 255),
        'w': (255, 255, 255),
        'e': (20, 25, 35),
    })


def quest_box():
    rows = [
        "................",
        "..kkkkkkkkkkkk..",
        ".kYYYYYYYYYYYYk.",
        ".kYbbbbbbbbbbYk.",
        ".kYbYYbYYbYYbYk.",
        ".kkkkkkkkkkkkkk.",
        ".kYbbkYYYYkbbYk.",
        ".kYbbkYkkYkbbYk.",
        ".kYbbkkbbYkbbYk.",
        ".kYbbbbkYYkbbYk.",
        ".kYbbbbkYkkbbYk.",
        ".kYbbbbkkbbbbYk.",
        ".kYbbbbkYkbbbYk.",
        ".kYYYYYYYYYYYYk.",
        "..kkkkkkkkkkkk..",
        "................",
    ]
    return small(rows, {'k': (59, 36, 23), 'b': (165, 105, 55), 'Y': (255, 212, 64)})


def heart_hud(full):
    rows = [
        "..kkk...kkk..",
        ".krrrk.krrrk.",
        "krwrrrkrrrrrk",
        "krrrrrrrrrrrk",
        "krrrrrrrrrrrk",
        ".krrrrrrrrrk.",
        "..krrrrrrrk..",
        "...krrrrrk...",
        "....krrrk....",
        ".....krk.....",
        "......k......",
    ]
    if full:
        pal = {'k': (70, 20, 30), 'r': (235, 65, 95), 'w': (255, 205, 215)}
    else:
        pal = {'k': (65, 65, 75), 'r': (115, 115, 128), 'w': (145, 145, 158)}
    return small(rows, pal)


def path_dot():
    rows = [
        "...kkkk...",
        "..kYYYYk..",
        ".kYYwwYYk.",
        "kYYwwwwYYk",
        "kYYwwwwYYk",
        ".kYYwwYYk.",
        "..kYYYYk..",
        "...kkkk...",
    ]
    return small(rows, {'k': (120, 75, 20), 'Y': (255, 215, 70), 'w': (255, 250, 210)})


def small(rows, pal):
    img = Image.new('RGBA', (len(rows[0]), len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in pal:
                img.putpixel((x, y), pal[ch] + (255,))
    return img


def build_all():
    s = {}
    front = from_rows(CAT_FRONT, mirror=True)
    back = from_rows(CAT_BACK, mirror=True)
    side = from_rows(CAT_SIDE)
    s['cat_down_0'], s['cat_down_1'] = front, shift_down(front)
    s['cat_up_0'], s['cat_up_1'] = back, shift_down(back)
    s['cat_side_0'], s['cat_side_1'] = side, shift_down(side)
    owl = from_rows(OWL, mirror=True)
    s['owl_0'], s['owl_1'] = owl, shift_down(owl)
    s['grass_0'], s['grass_1'], s['grass_2'] = grass(1), grass(2), grass(3)
    s['path'] = path()
    s['tree'] = tree()
    s['flower_red'] = flower((230, 70, 90))
    s['flower_blue'] = flower((90, 140, 240))
    s['rock'] = rock()
    s['bubble'] = bubble()
    s['house_red'] = house(48, 48, (200, 60, 50), (160, 40, 35), (245, 235, 215), (220, 205, 180), (120, 70, 40), 'plain')
    s['house_blue'] = house(48, 48, (60, 110, 200), (40, 80, 160), (230, 210, 180), (180, 120, 100), (90, 60, 40), 'brick')
    s['house_hut'] = house(48, 48, (225, 190, 90), (190, 150, 60), (150, 100, 60), (110, 70, 40), (80, 50, 30), 'wood')
    s['house_main'] = house(80, 64, (130, 70, 170), (100, 50, 135), (250, 245, 235), (225, 215, 200), (150, 40, 50), 'main')
    s['fx_star'], s['fx_heart'], s['fx_dust'] = star(), heart(), dust()
    s['fx_smoke'], s['fx_confetti'] = smoke(), confetti()
    s['butterfly_0'], s['butterfly_1'] = butterfly(True), butterfly(False)
    s['quest_key'], s['quest_fish'], s['quest_box'] = quest_key(), quest_fish(), quest_box()
    s['heart_full'], s['heart_empty'] = heart_hud(True), heart_hud(False)
    s['path_dot'] = path_dot()
    return s


if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    sprites = build_all()
    for name, img in sprites.items():
        img.save(os.path.join(out, name + '.png'))
    if len(sys.argv) > 2:  # contact sheet for eyeballing
        sheet = Image.new('RGBA', (90 * 6, 90 * ((len(sprites) + 5) // 6)), (60, 60, 60, 255))
        for i, img in enumerate(sprites.values()):
            big = img.resize((img.width * 80 // max(img.size), img.height * 80 // max(img.size)), Image.NEAREST)
            sheet.paste(big, ((i % 6) * 90 + 5, (i // 6) * 90 + 5), big)
        sheet.save(sys.argv[2])
    print(len(sprites), 'sprites ->', out)
