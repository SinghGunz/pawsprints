"""Class diagram for CatMathHouse -> draw.io file + PNG (for slides & itch.io).

Usage: python make_diagram.py <out.drawio> <out.png>
"""
import math
import sys
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

# name, stereotype, x, y, w, fields, methods
CLASSES = [
    ("Identity", "abstract", 460, 20, 320,
     ["+ string displayName"],
     ["+ abstract Interact(GameManager gm)"]),

    ("NPC", "", 80, 175, 290,
     ["+ Sprite[] frames", "+ Transform body"],
     ["+ override Interact(gm) : TalkToNpc"]),

    ("QuestObject", "", 440, 175, 360,
     ["+ QuestKind kind (Key/Fish/ClueBox)", "+ Transform body"],
     ["+ Setup(kind, title, icon)", "+ override Interact(gm) : CompleteMiniQuest"]),

    ("House", "Pathfinding: Stack + BFS", 855, 175, 415,
     ["+ bool isMainHouse", "+ Transform door"],
     ["+ override Interact(gm) : EnterHouse",
      "+ Bounce()",
      "+ DoorGrid() : Vector2Int",
      "+ FindPathFrom(start) : Stack<Vector2Int>",
      "+ static FindPath(start, goal) : Stack<Vector2Int>"]),

    ("Cat", "", 20, 415, 340,
     ["+ GameManager gm", "+ Transform body", "+ float moveSpeed",
      "- Stack<Vector2Int> autoPath"],
     ["- Update() : WASD / E / Pop()",
      "+ FollowPath(Stack<Vector2Int>, face)",
      "+ TryInteract()",
      "+ Teleport(pos, face)"]),

    ("GameManager", "Queue + Dictionary + Stack", 410, 405, 430,
     ["+ Cat cat / NPC npc / QuestObject questObject",
      "+ UIManager ui / House[] normalHouses / mainHouse",
      "+ GameState state / int stage / int hp (2)",
      "+ int compassLeft (2) / float playTime",
      "- Queue<House> route  (FIFO 3 random + main)",
      "- Queue<QuestStep> questQueue  (FIFO 3 steps)",
      "- Dictionary<House, string[]> clueBank  (O(1))",
      "- Stack<Vector2Int> currentPath  (LIFO steps)"],
     ["+ StartGame() / - MakeRoute() / - BuildClueBank()",
      "+ TalkToNpc() / + Answer(int index)",
      "+ CompleteMiniQuest(QuestObject obj)",
      "+ EnterHouse(House h)",
      "+ RequestPathfinding() / + StartAutoWalk()",
      "- Win() / - GameOver(reason)"]),

    ("UIManager", "", 890, 415, 380,
     ["+ TMP_Text stageText, queueText, clueText",
      "+ TMP_Text timeText, pathStatusText",
      "+ Image[] heartIcons (2 HP)",
      "+ Button pathButton / Button[] choiceButtons",
      "+ GameObject dialogPanel, overlayPanel"],
     ["+ SetHearts(hp, maxHp)",
      "+ SetHud(stage, queue, clue)",
      "+ SetPathUi(label, active, status)",
      "+ ShowQuestion(...) / + ShowMessage(...)",
      "+ ShowOverlay(...) / + static FixThai(s)"]),

    ("MathQuestion", "HashSet", 20, 695, 340,
     ["+ string text / + int answer",
      "+ int[] choices / + int correctIndex"],
     ["+ static Create(level)",
      "- MakeChoices() : HashSet<int>"]),

    ("MainMenu", "", 890, 745, 380,
     ["+ Button play, howTo, quit",
      "+ GameObject howToPanel",
      "+ TMP_Text bestText"],
     ["+ Play() : LoadScene(\"Game\")",
      "+ OpenHowTo() / CloseHowTo()",
      "+ Quit()"]),

    ("Effects", "", 20, 935, 325,
     ["+ static Effects instance",
      "+ Sprite star, heart, dust, smoke, confetti"],
     ["+ Shake(power, time) / + Spawn(...)",
      "+ Burst(...) / + Dust() / + Puff()",
      "+ Confetti() / + static PopScale(t)"]),

    ("Particle", "", 415, 935, 245,
     ["+ Vector3 velocity",
      "+ float gravity, spin, grow, life"],
     ["- Update() : move, fade, destroy"]),

    ("SoundManager", "Dictionary cache", 665, 935, 315,
     ["- AudioSource sfx, music",
      "- Dictionary<string, AudioClip> clips",
      "+ float bgmVolume, sfxVolume / muted"],
     ["+ static Play(name, volume)",
      "+ static SetBgm / SetSfx / ToggleMute"]),

    ("AudioPanel", "", 1020, 935, 250,
     ["+ Slider bgmSlider, sfxSlider",
      "+ Button toggleButton, muteButton"],
     ["+ TogglePanel() / Refresh()"]),

    ("Fader", "", 1015, 1185, 255,
     ["- float alpha / - string nextScene"],
     ["+ static LoadScene(name)"]),

    ("UIPop", "", 20, 1185, 180,
     ["+ float delay, duration"],
     ["+ Play()"]),

    ("ButtonBounce", "", 215, 1185, 210,
     ["- float targetScale"],
     ["+ OnPointerEnter / Exit"]),

    ("Bob", "", 440, 1185, 180,
     ["+ float height, speed"],
     ["- Update() : sin wave"]),

    ("Butterfly", "", 635, 1185, 180,
     ["+ Sprite[] frames"],
     ["- NewTarget()"]),

    ("Chimney", "", 830, 1185, 170,
     ["+ float interval"],
     ["- Update() : smoke"]),
]

# from, to, label, kind  (kind: inherit | assoc)
LINKS = [
    ("NPC", "Identity", "", "inherit"),
    ("QuestObject", "Identity", "", "inherit"),
    ("House", "Identity", "", "inherit"),
    ("GameManager", "Cat", "1", "assoc"),
    ("GameManager", "NPC", "1", "assoc"),
    ("GameManager", "QuestObject", "1", "assoc"),
    ("GameManager", "House", "4 (Queue+Dict)", "assoc"),
    ("GameManager", "UIManager", "1", "assoc"),
    ("GameManager", "MathQuestion", "creates", "assoc"),
    ("MainMenu", "GameManager", "load scene", "assoc"),
    ("Effects", "Particle", "creates", "assoc"),
    ("GameManager", "Effects", "uses", "assoc"),
    ("GameManager", "SoundManager", "uses", "assoc"),
    ("AudioPanel", "SoundManager", "controls", "assoc"),
]

FILL = {
    "abstract": (255, 222, 186),
    "Queue + Dictionary + Stack": (212, 237, 218),
    "Pathfinding: Stack + BFS": (212, 237, 218),
    "HashSet": (212, 237, 218),
    "Dictionary cache": (212, 237, 218),
}
FILL_HEX = {
    "abstract": "#ffdeba",
    "Queue + Dictionary + Stack": "#d4edda",
    "Pathfinding: Stack + BFS": "#d4edda",
    "HashSet": "#d4edda",
    "Dictionary cache": "#d4edda",
}

LINE_H, HEAD_H = 20, 44


def height(c):
    _, _, _, _, _, f, m = c
    return HEAD_H + max(1, len(f)) * LINE_H + 8 + max(1, len(m)) * LINE_H + 8


def drawio(path):
    cells, nid = [], 2
    ids = {}
    for c in CLASSES:
        name, st, x, y, w, fields, methods = c
        ids[name] = f"c{nid}"
        label = (f"&lt;&lt;{escape(st)}&gt;&gt;&lt;br&gt;" if st else "") + f"&lt;b&gt;{name}&lt;/b&gt;"
        style = "swimlane;fontStyle=0;childLayout=stackLayout;horizontal=1;startSize=%d;fillColor=%s;html=1;" % (
            HEAD_H, FILL_HEX.get(st, "#dae8fc")
        )
        if st == "abstract":
            style += "fontStyle=2;"
        cells.append(
            f'<mxCell id="c{nid}" value="{label}" style="{style}" vertex="1" parent="1">'
            f'<mxGeometry x="{x}" y="{y}" width="{w}" height="{height(c)}" as="geometry"/></mxCell>'
        )
        pid, nid = nid, nid + 1
        fy = HEAD_H
        for block in (fields, methods):
            text = "&lt;br&gt;".join(escape(escape(s)) for s in block) or " "
            h = max(1, len(block)) * LINE_H + 8
            cells.append(
                f'<mxCell id="c{nid}" value="{text}" style="text;align=left;verticalAlign=top;spacingLeft=6;html=1;" '
                f'vertex="1" parent="c{pid}"><mxGeometry y="{fy}" width="{w}" height="{h}" as="geometry"/></mxCell>'
            )
            nid += 1
            fy += h
    for a, b, label, kind in LINKS:
        style = "endArrow=block;endFill=0;html=1;" if kind == "inherit" else "endArrow=open;html=1;"
        cells.append(
            f'<mxCell id="c{nid}" value="{escape(label)}" style="{style}" edge="1" parent="1" '
            f'source="{ids[a]}" target="{ids[b]}"><mxGeometry relative="1" as="geometry"/></mxCell>'
        )
        nid += 1
    xml = (
        '<mxfile host="app.diagrams.net"><diagram name="CatMathHouse"><mxGraphModel grid="1" gridSize="10"><root>'
        '<mxCell id="0"/><mxCell id="1" parent="0"/>' + "".join(cells) + '</root></mxGraphModel></diagram></mxfile>'
    )
    with open(path, "w", encoding="utf8") as fp:
        fp.write(xml)


def png(path):
    W, H = 1290, 1345
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype("C:/Windows/Fonts/consola.ttf", 13)
    fb = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 17)
    fi = ImageFont.truetype("C:/Windows/Fonts/ariali.ttf", 13)
    boxes = {}
    for c in CLASSES:
        name, st, x, y, w, fields, methods = c
        h = height(c)
        boxes[name] = (x, y, w, h)

    def center(n):
        x, y, w, h = boxes[n]
        return x + w / 2, y + h / 2

    def edge_point(n, tx, ty):
        x, y, w, h = boxes[n]
        cx, cy = x + w / 2, y + h / 2
        dx, dy = tx - cx, ty - cy
        s = min((w / 2) / abs(dx) if dx else 1e9, (h / 2) / abs(dy) if dy else 1e9)
        return cx + dx * s, cy + dy * s

    for a, b, label, kind in LINKS:
        (ax, ay), (bx, by) = center(a), center(b)
        p1, p2 = edge_point(a, bx, by), edge_point(b, ax, ay)
        d.line([p1, p2], fill=(60, 60, 60), width=2)
        ang = math.atan2(p1[1] - p2[1], p1[0] - p2[0])
        pts = [
            p2,
            (p2[0] + 14 * math.cos(ang + 0.4), p2[1] + 14 * math.sin(ang + 0.4)),
            (p2[0] + 14 * math.cos(ang - 0.4), p2[1] + 14 * math.sin(ang - 0.4)),
        ]
        if kind == "inherit":
            d.polygon(pts, fill="white", outline=(60, 60, 60))
        else:
            d.line([pts[1], p2, pts[2]], fill=(60, 60, 60), width=2)
        if label:
            mx, my = (p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2
            tw = d.textlength(label, font=fi)
            d.rectangle((mx - tw / 2 - 4, my - 9, mx + tw / 2 + 4, my + 9), fill="white")
            d.text((mx - tw / 2, my - 8), label, fill=(140, 60, 0), font=fi)

    for c in CLASSES:
        name, st, x, y, w, fields, methods = c
        h = height(c)
        d.rectangle((x, y, x + w, y + h), fill=(255, 255, 255), outline=(40, 40, 40), width=2)
        d.rectangle((x, y, x + w, y + HEAD_H), fill=FILL.get(st, (218, 232, 252)), outline=(40, 40, 40), width=2)
        if st:
            t = f"<<{st}>>"
            d.text((x + (w - d.textlength(t, font=fi)) / 2, y + 4), t, fill=(45, 75, 45) if st != "abstract" else (90, 50, 20), font=fi)
        d.text((x + (w - d.textlength(name, font=fb)) / 2, y + (20 if st else 12)), name, fill="black", font=fb)
        yy = y + HEAD_H + 4
        for s in fields or [" "]:
            d.text((x + 8, yy), s, fill="black", font=f)
            yy += LINE_H
        yy += 4
        d.line((x, yy, x + w, yy), fill=(40, 40, 40), width=1)
        yy += 4
        for s in methods or [" "]:
            d.text((x + 8, yy), s, fill="black", font=f)
            yy += LINE_H

    # Legend at bottom
    d.rectangle((20, 1305, 36, 1321), fill=(255, 222, 186), outline=(40, 40, 40))
    d.text((44, 1306), "Abstract Base Class", fill=(40, 40, 40), font=fi)
    d.rectangle((195, 1305, 211, 1321), fill=(212, 237, 218), outline=(40, 40, 40))
    d.text((219, 1306), "Data Structure Class (Queue / Dictionary / Stack / HashSet)", fill=(40, 40, 40), font=fi)
    d.rectangle((610, 1305, 626, 1321), fill=(218, 232, 252), outline=(40, 40, 40))
    d.text((634, 1306), "Game / UI / Helper Class", fill=(40, 40, 40), font=fi)

    img.save(path)


if __name__ == "__main__":
    drawio(sys.argv[1])
    png(sys.argv[2])
    print("ok")
