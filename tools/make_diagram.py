"""Class diagram for CatMathHouse 2.0 (HD-2D Twilight Edition) -> draw.io file + PNG.

Usage: python make_diagram.py <out.drawio> <out.png>
"""
import math
import sys
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

# name, stereotype, x, y, w, fields, methods
CLASSES = [
    ("Identity", "abstract", 480, 20, 340,
     ["+ string displayName"],
     ["+ abstract Interact(GameManager gm)"]),

    ("NPC", "", 20, 165, 275,
     ["+ Sprite[] frames", "+ Transform body"],
     ["+ override Interact(gm) : TalkToNpc"]),

    ("QuestObject", "", 315, 165, 345,
     ["+ QuestKind kind (Key/Fish/ClueBox)",
      "+ int fleeLeft (Runaway Fish = 3)",
      "+ Transform body"],
     ["+ Setup(kind, title, icon)",
      "- TryFleeFrom(myPos, catPos)",
      "+ override Interact(gm)"]),

    ("House", "Pathfinding: Stack + BFS", 680, 165, 365,
     ["+ bool isMainHouse", "+ Transform door"],
     ["+ override Interact(gm) : EnterHouse",
      "+ Bounce() / + DoorGrid()",
      "+ FindPathFrom(start) : Stack<Vector2Int>",
      "+ static FindPath(s, g) : Stack<Vector2Int>"]),

    ("PatrolHazard", "Circular Queue", 1065, 165, 275,
     ["+ Vector2Int[] waypoints",
      "+ float speed / Sprite[] frames",
      "- Queue<Vector2Int> patrolQueue"],
     ["+ ResetPatrol(catPos)",
      "- NextWaypoint() : Dequeue+Enqueue",
      "- Update() : patrol & hit check"]),

    ("Cat", "Stack Pop + Dash", 20, 395, 365,
     ["+ GameManager gm / float moveSpeed",
      "+ float dashCooldown / dashInvincible",
      "- Stack<Vector2Int> autoPath",
      "- float nextDashTime, invincibleUntil"],
     ["- Update() : WASD / Shift / E / Pop()",
      "+ TryDash() : 2-tile + i-frames",
      "+ TriggerHitInvincibility(sec)",
      "+ FollowPath(Stack, face) / TryInteract()"]),

    ("GameManager", "Queue + Dictionary + Stack", 405, 390, 480,
     ["+ Cat / NPC / QuestObject / UIManager",
      "+ House[] normalHouses / mainHouse",
      "+ PatrolHazard[] hazards (1->2->3)",
      "+ GameState state / int stage / hp (3)",
      "+ int score, combo / float questionTimeLeft",
      "- Queue<House> route  (FIFO 3 random + main)",
      "- Queue<QuestStep> questQueue  (FIFO 3 steps)",
      "- Dictionary<House, string[]> clueBank  (O(1))",
      "- Stack<Vector2Int> currentPath  (LIFO steps)"],
     ["+ StartGame() / - MakeRoute() / BuildClueBank()",
      "+ TalkToNpc() / + Answer(idx) / Timeout()",
      "+ OnHitByHazard(PatrolHazard h)",
      "+ CompleteMiniQuest(obj)  (+Heal / +Score)",
      "+ EnterHouse(House h) / + CalculateRank()",
      "+ RequestPathfinding() / + StartAutoWalk()"]),

    ("UIManager", "", 915, 420, 445,
     ["+ TMP_Text stageText, queueText, clueText",
      "+ TMP_Text scoreText, dashText, timeText",
      "+ Image[] heartIcons (3 HP)",
      "+ GameObject timerBarRoot / Image timerBarFill",
      "+ Button pathButton / Button[] choiceButtons",
      "+ GameObject dialogPanel, overlayPanel"],
     ["+ SetHearts(hp, maxHp) / + SetScore(s, c)",
      "+ SetDashStatus(ready, cd) / SetHud(...)",
      "+ SetQuestionTimer(left, max)",
      "+ ShowQuestion(...) / + ShowMessage(...)",
      "+ ShowOverlay(...) / + static FixThai(s)"]),

    ("MathQuestion", "HashSet", 20, 695, 365,
     ["+ string text / + int answer",
      "+ int[] choices / + int correctIndex"],
     ["+ static Create(level)",
      "- MakeChoices() : HashSet<int>"]),

    ("MainMenu", "", 915, 780, 445,
     ["+ Button play, howTo, quit",
      "+ GameObject howToPanel, bestBadge",
      "+ AudioPanel audioPanel",
      "+ TMP_Text bestText (Rank + Score + Time)"],
     ["+ Play() : LoadScene(\"Game\")",
      "+ OpenHowTo() / CloseHowTo() / Quit()"]),

    ("Effects", "", 20, 990, 315,
     ["+ static Effects instance",
      "+ Sprite star, heart, dust, smoke, confetti"],
     ["+ Shake(power, time) / + Spawn(...)",
      "+ Burst(...) / + Dust() / + Puff()",
      "+ Confetti() / + static PopScale(t)"]),

    ("Particle", "", 395, 990, 250,
     ["+ Vector3 velocity",
      "+ float gravity, spin, grow, life"],
     ["- Update() : move, fade, destroy"]),

    ("SoundManager", "Dictionary cache", 675, 990, 325,
     ["- AudioSource sfx, music",
      "- Dictionary<string, AudioClip> clips",
      "+ float bgmVolume, sfxVolume / muted"],
     ["+ static Play(name, volume)",
      "+ static SetBgm / SetSfx / ToggleMute"]),

    ("AudioPanel", "", 1065, 990, 295,
     ["+ Slider bgmSlider, sfxSlider",
      "+ Button toggleButton, muteButton"],
     ["+ TogglePanel() / ClosePanel() / Refresh()"]),

    ("UIPop", "", 20, 1195, 190,
     ["+ float delay, duration"],
     ["+ Play()"]),

    ("ButtonBounce", "", 230, 1195, 215,
     ["- float targetScale"],
     ["+ OnPointerEnter / Exit"]),

    ("Bob", "", 465, 1195, 190,
     ["+ float height, speed"],
     ["- Update() : sin wave"]),

    ("Butterfly", "", 675, 1195, 200,
     ["+ Sprite[] frames"],
     ["- NewTarget() (fireflies)"]),

    ("Chimney", "", 895, 1195, 185,
     ["+ float interval"],
     ["- Update() : smoke"]),

    ("Fader", "", 1100, 1195, 260,
     ["- float alpha / string nextScene"],
     ["+ static LoadScene(name)"]),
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
    ("GameManager", "PatrolHazard", "3 (Queue)", "assoc"),
    ("GameManager", "UIManager", "1", "assoc"),
    ("GameManager", "MathQuestion", "creates", "assoc"),
    ("MainMenu", "GameManager", "load scene", "assoc"),
    ("Effects", "Particle", "creates", "assoc"),
    ("GameManager", "Effects", "uses", "assoc"),
    ("GameManager", "SoundManager", "uses", "assoc"),
    ("AudioPanel", "SoundManager", "controls", "assoc"),
]

GREEN_ST = (212, 237, 218)
FILL = {
    "abstract": (255, 222, 186),
    "Queue + Dictionary + Stack": GREEN_ST,
    "Pathfinding: Stack + BFS": GREEN_ST,
    "Circular Queue": GREEN_ST,
    "Stack Pop + Dash": GREEN_ST,
    "HashSet": GREEN_ST,
    "Dictionary cache": GREEN_ST,
}
FILL_HEX = {
    "abstract": "#ffdeba",
    "Queue + Dictionary + Stack": "#d4edda",
    "Pathfinding: Stack + BFS": "#d4edda",
    "Circular Queue": "#d4edda",
    "Stack Pop + Dash": "#d4edda",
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
        '<mxfile host="app.diagrams.net"><diagram name="CatMathHouse_2_0"><mxGraphModel grid="1" gridSize="10"><root>'
        '<mxCell id="0"/><mxCell id="1" parent="0"/>' + "".join(cells) + '</root></mxGraphModel></diagram></mxfile>'
    )
    with open(path, "w", encoding="utf8") as fp:
        fp.write(xml)


def png(path):
    W, H = 1380, 1365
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

    d.rectangle((20, 1322, 36, 1338), fill=(255, 222, 186), outline=(40, 40, 40))
    d.text((44, 1323), "Abstract Base Class", fill=(40, 40, 40), font=fi)
    d.rectangle((195, 1322, 211, 1338), fill=GREEN_ST, outline=(40, 40, 40))
    d.text((219, 1323), "Data Structure Class (Queue / Circular Queue / Dictionary / Stack / HashSet)", fill=(40, 40, 40), font=fi)
    d.rectangle((700, 1322, 716, 1338), fill=(218, 232, 252), outline=(40, 40, 40))
    d.text((724, 1323), "Game / UI / Helper Class", fill=(40, 40, 40), font=fi)

    img.save(path)


if __name__ == "__main__":
    drawio(sys.argv[1])
    png(sys.argv[2])
    print("ok")
