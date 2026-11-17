"""Class diagram for CatMathHouse -> draw.io file + PNG (for slides).

Usage: python make_diagram.py <out.drawio> <out.png>
"""
import sys
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

# name, stereotype, x, y, w, fields, methods
CLASSES = [
    ("Identity", "abstract", 330, 20, 300,
     ["+ string displayName"],
     ["+ abstract Interact(GameManager gm)"]),
    ("House", "", 520, 180, 295,
     ["+ bool isMainHouse", "+ Transform door"],
     ["+ override Interact() : EnterHouse"]),
    ("NPC", "", 160, 180, 300,
     ["+ Sprite[] frames"],
     ["+ override Interact() : TalkToNpc"]),
    ("Cat", "", 10, 360, 280,
     ["+ GameManager gm", "+ float moveSpeed", "+ Sprite[] down, up, sideSprites"],
     ["- Update() : WASD / E", "+ TryInteract()", "+ Teleport(pos, face)"]),
    ("GameManager", "", 380, 360, 370,
     ["+ Cat cat", "+ NPC npc", "+ UIManager ui", "+ Transform catStart",
      "+ House[] normalHouses", "+ House mainHouse", "+ GameState state", "+ int stage",
      "+ House targetHouse", "+ MathQuestion question", "- Queue<House> route"],
     ["+ StartGame()", "- MakeRoute() : shuffle", "- NextStage()", "- SpawnNpcNearCat()",
      "+ TalkToNpc()", "+ Answer(int index)", "- GoToHouse()", "+ EnterHouse(House h)",
      "- GameOver(reason)", "+ CanMove() : bool"]),
    ("MathQuestion", "", 10, 640, 280,
     ["+ string text", "+ int answer", "+ int[] choices", "+ int correctIndex"],
     ["+ static Create(level)", "- MakeChoices() : HashSet"]),
    ("UIManager", "", 840, 360, 400,
     ["+ TMP_Text stageText, goalText", "+ GameObject dialogPanel, overlayPanel",
      "+ Button[] choiceButtons", "+ Button menuButton"],
     ["+ ShowQuestion(name, text, choices)", "+ ShowMessage(name, text, next)",
      "+ ShowOverlay(title, text, button)", "+ Choose(int index)", "+ GoToMenu()",
      "+ static FixThai(s)"]),
    ("MainMenu", "", 840, 670, 400,
     ["+ Button play, howTo, quit", "+ GameObject howToPanel"],
     ["+ Play() : LoadScene(\"Game\")", "+ OpenHowTo() / CloseHowTo()", "+ Quit()"]),
    ("Effects", "", 10, 880, 330,
     ["+ static Effects instance", "+ Sprite star, heart, dust, smoke"],
     ["+ Shake(power, time)", "+ Spawn(...) : Particle", "+ Burst(sprite, pos, count)",
      "+ Dust(pos) / Puff(pos)", "+ Confetti()", "+ static PopScale(t)"]),
    ("Particle", "", 420, 880, 240,
     ["+ Vector3 velocity", "+ float gravity, spin, grow", "+ float life"],
     ["- Update() : move, fade"]),
    ("SoundManager", "", 700, 880, 270,
     ["- AudioSource sfx, music"],
     ["+ static Play(name, volume)"]),
    ("Fader", "", 1010, 880, 240,
     ["- float alpha", "- string nextScene"],
     ["+ static LoadScene(name)"]),
    ("UIPop", "", 10, 1150, 230,
     ["+ float delay, duration"],
     ["+ Play()"]),
    ("ButtonBounce", "", 260, 1150, 230,
     ["- float targetScale"],
     ["+ OnPointerEnter / Exit"]),
    ("Bob", "", 510, 1150, 220,
     ["+ float height, speed"],
     ["- Update() : sin wave"]),
    ("Butterfly", "", 750, 1150, 250,
     ["+ Sprite[] frames"],
     ["- NewTarget()"]),
    ("Chimney", "", 1020, 1150, 220,
     ["+ float interval"],
     ["- Update() : spawn smoke"]),
]

# from, to, label, kind  (kind: inherit | assoc)
LINKS = [
    ("House", "Identity", "", "inherit"),
    ("NPC", "Identity", "", "inherit"),
    ("GameManager", "Cat", "1", "assoc"),
    ("GameManager", "NPC", "1", "assoc"),
    ("GameManager", "House", "4", "assoc"),
    ("GameManager", "UIManager", "1", "assoc"),
    ("GameManager", "MathQuestion", "creates", "assoc"),
    ("MainMenu", "GameManager", "load scene", "assoc"),
    ("Effects", "Particle", "creates", "assoc"),
    ("GameManager", "Effects", "uses", "assoc"),
    ("GameManager", "SoundManager", "uses", "assoc"),
]

FILL = {"abstract": (255, 222, 186)}
FILL_HEX = {"abstract": "#ffdeba"}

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
        style = "swimlane;fontStyle=0;childLayout=stackLayout;horizontal=1;startSize=%d;fillColor=%s;html=1;" % (HEAD_H, FILL_HEX.get(st, "#dae8fc"))
        if st == "abstract":
            style += "fontStyle=2;"
        cells.append(f'<mxCell id="c{nid}" value="{label}" style="{style}" vertex="1" parent="1"><mxGeometry x="{x}" y="{y}" width="{w}" height="{height(c)}" as="geometry"/></mxCell>')
        pid, nid = nid, nid + 1
        fy = HEAD_H
        for block in (fields, methods):
            text = "&lt;br&gt;".join(escape(escape(s)) for s in block) or " "
            h = max(1, len(block)) * LINE_H + 8
            cells.append(f'<mxCell id="c{nid}" value="{text}" style="text;align=left;verticalAlign=top;spacingLeft=6;html=1;" vertex="1" parent="c{pid}"><mxGeometry y="{fy}" width="{w}" height="{h}" as="geometry"/></mxCell>')
            nid += 1
            fy += h
    for a, b, label, kind in LINKS:
        style = "endArrow=block;endFill=0;html=1;" if kind == "inherit" else "endArrow=open;html=1;"
        cells.append(f'<mxCell id="c{nid}" value="{escape(label)}" style="{style}" edge="1" parent="1" source="{ids[a]}" target="{ids[b]}"><mxGeometry relative="1" as="geometry"/></mxCell>')
        nid += 1
    xml = ('<mxfile host="app.diagrams.net"><diagram name="CatMathHouse"><mxGraphModel grid="1" gridSize="10"><root>'
           '<mxCell id="0"/><mxCell id="1" parent="0"/>' + "".join(cells) + '</root></mxGraphModel></diagram></mxfile>')
    open(path, "w", encoding="utf8").write(xml)


def png(path):
    W, H = 1260, 1260
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype("C:/Windows/Fonts/consola.ttf", 14)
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

    def edge_point(n, tx, ty):  # where the line from box center to (tx,ty) leaves the box
        x, y, w, h = boxes[n]
        cx, cy = x + w / 2, y + h / 2
        dx, dy = tx - cx, ty - cy
        s = min((w / 2) / abs(dx) if dx else 1e9, (h / 2) / abs(dy) if dy else 1e9)
        return cx + dx * s, cy + dy * s

    for a, b, label, kind in LINKS:
        (ax, ay), (bx, by) = center(a), center(b)
        p1, p2 = edge_point(a, bx, by), edge_point(b, ax, ay)
        d.line([p1, p2], fill=(60, 60, 60), width=2)
        import math
        ang = math.atan2(p1[1] - p2[1], p1[0] - p2[0])
        pts = [p2, (p2[0] + 14 * math.cos(ang + 0.4), p2[1] + 14 * math.sin(ang + 0.4)),
               (p2[0] + 14 * math.cos(ang - 0.4), p2[1] + 14 * math.sin(ang - 0.4))]
        if kind == "inherit":
            d.polygon(pts, fill="white", outline=(60, 60, 60))
        else:
            d.line([pts[1], p2, pts[2]], fill=(60, 60, 60), width=2)
        if label:
            mx, my = (p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2
            tw = d.textlength(label, font=fi)
            d.rectangle((mx - tw / 2 - 3, my - 9, mx + tw / 2 + 3, my + 9), fill="white")
            d.text((mx - tw / 2, my - 8), label, fill=(120, 60, 0), font=fi)

    for c in CLASSES:
        name, st, x, y, w, fields, methods = c
        h = height(c)
        d.rectangle((x, y, x + w, y + h), fill=(255, 255, 255), outline=(40, 40, 40), width=2)
        d.rectangle((x, y, x + w, y + HEAD_H), fill=FILL.get(st, (218, 232, 252)), outline=(40, 40, 40), width=2)
        if st:
            t = f"<<{st}>>"
            d.text((x + (w - d.textlength(t, font=fi)) / 2, y + 4), t, fill=(70, 70, 70), font=fi)
        d.text((x + (w - d.textlength(name, font=fb)) / 2, y + (20 if st else 12)), name, fill="black", font=fb)
        yy = y + HEAD_H + 4
        for s in fields or [" "]:
            d.text((x + 8, yy), s, fill="black", font=f); yy += LINE_H
        yy += 4
        d.line((x, yy, x + w, yy), fill=(40, 40, 40), width=1)
        yy += 4
        for s in methods or [" "]:
            d.text((x + 8, yy), s, fill="black", font=f); yy += LINE_H
    img.save(path)


if __name__ == "__main__":
    drawio(sys.argv[1])
    png(sys.argv[2])
    print("ok")
