"""Class diagram & Core Game Loop for pawsprints 2.0 (HD-2D Twilight Edition) -> draw.io + PNG.

Usage: python make_diagram.py <out.drawio> <out.png>
"""
import io
import os
import sys
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

# Logical canvas (2x supersampled during PNG render -> 2320 x 1140 crisp output)
W, H = 2320, 1140
S = 2

# Palette
BG = (255, 255, 255)
INK = (32, 36, 48)
MUTED = (95, 104, 122)
LINE_DARK = (55, 65, 81)

ORANGE_HEAD = (255, 222, 186)
ORANGE_INK = (120, 62, 18)
GREEN_HEAD = (212, 237, 218)
GREEN_INK = (34, 84, 48)
BLUE_HEAD = (218, 232, 252)
BLUE_INK = (30, 64, 115)

CORAL = (217, 83, 56)       # Core game loop step flow
CORAL_BG = (255, 242, 238)
PURPLE = (124, 58, 237)     # Hazard / fail / HP-- flow
PURPLE_BG = (245, 240, 255)

LOOP_BAND_BG = (255, 251, 242)
LOOP_BAND_BORDER = (217, 164, 65)
SUP_BAND_BG = (244, 247, 251)
SUP_BAND_BORDER = (148, 163, 184)
REF_BG = (243, 250, 245)
REF_BORDER = (110, 175, 130)

HEX = {
    "orange_head": "#ffdeba",
    "green_head": "#d4edda",
    "blue_head": "#dae8fc",
    "coral": "#d95338",
    "purple": "#7c3aed",
    "loop_bg": "#fffbf2",
    "loop_border": "#d9a441",
    "sup_bg": "#f4f7fb",
    "sup_border": "#94a3b8",
    "ref_bg": "#f3faf5",
    "ref_border": "#6eaf82",
}

HEAD_H = 40
LINE_H = 18

# Band 1: Core Game Loop flowchart nodes (id, x, y, w, h, badge, title, subtitle1, subtitle2, theme)
LOOP_NODES = [
    ("L_MENU", 40, 104, 200, 64, "", "MainMenu", "Play() -> LoadScene", "Show Best Rank/Time", "blue"),
    ("L_START", 276, 104, 244, 64, "", "StartGame / NextStage", "Queue<House> route (3+1)", "Dict clueBank | HP = 3", "green"),
    ("L_NPC", 556, 104, 230, 64, "1", "FindNpc", "Cat [E] -> NPC.Interact()", "TalkToNpc() -> AskQuestion", "blue"),
    ("L_Q", 822, 104, 258, 64, "2", "Question", "MathQuestion (HashSet)", "OK: Dequeue + Clue (Dict)", "green"),
    ("L_MINI", 1116, 104, 264, 64, "3", "MiniQuest", "QuestObject: Key/Fish/Box", "[E] Complete -> Dequeue", "blue"),
    ("L_HOUSE", 1416, 104, 274, 64, "4", "GoToHouse", "[P] BFS+Stack -> [Space] Pop", "[E] EnterHouse(target)", "green"),
    ("L_WIN", 1726, 104, 254, 64, "5", "Win (Stage 4/4)", "isMainHouse -> Rank S-C", "Save Best -> Play Again", "green"),
    ("L_OVER", 2016, 104, 264, 64, "!", "GameOver", "When HP <= 0", "Restart -> StartGame()", "purple"),
]

# Band 2 & Band 3 UML Classes:
# (name, stereotype, badge, x, y, w, fields, methods)
CLASSES = [
    # Column 1: Entry & Player (x = 28..374, gap 116px to GameManager)
    ("Cat", "Stack Pop + Dash", "", 28, 292, 346,
     ["+ GameManager gm / float moveSpeed",
      "+ float dashCooldown / dashInvincible",
      "- Stack<Vector2Int> autoPath",
      "- float nextDashTime, invincibleUntil"],
     ["- Update(): WASD / Shift / E / Pop()",
      "+ TryDash(): 2-tile + i-frames",
      "+ FollowPath(Stack, face)",
      "+ TryInteract(): Identity.Interact()"]),

    ("MainMenu", "", "", 28, 556, 346,
     ["+ Button play, howTo, quit",
      "+ GameObject howToPanel, bestBadge",
      "+ AudioPanel audioPanel",
      "+ TMP_Text bestText (Rank/Score/Time)"],
     ["+ Play(): LoadScene(\"Game\")",
      "+ OpenHowTo() / CloseHowTo() / Quit()"]),

    # Column 2: Core Orchestrator & Question Generator (x = 490..972)
    ("GameManager", "Queue + Dictionary + Stack", "", 490, 292, 482,
     ["+ GameState state / int stage / hp (3)",
      "+ int score, combo / float questionTimeLeft",
      "+ Cat / NPC / QuestObject / UIManager",
      "+ House[3] normalHouses, mainHouse / hazards[3]",
      "- Queue<House> route  (3 random + main)",
      "- Queue<QuestStep> questQueue  (3 steps)",
      "- Queue<QuestKind> miniQuestPool",
      "- Dictionary<House, string[]> clueBank  O(1)",
      "- Stack<Vector2Int> currentPath  (LIFO)"],
     ["+ StartGame() / - NextStage() / MakeRoute()",
      "+ TalkToNpc() / + Answer(idx) / Timeout()",
      "+ CompleteMiniQuest(obj) (+Score / +Heal)",
      "+ RequestPathfinding() / + StartAutoWalk()",
      "+ EnterHouse(h) / + OnHitByHazard(h)",
      "+ CalculateRank() / - GameOver()"]),

    ("MathQuestion", "HashSet", "2", 490, 732, 482,
     ["+ string text / + int answer",
      "+ int[] choices[4] / + int correctIndex"],
     ["+ static Create(stage) (+,-,x,/,mix)",
      "- MakeChoices(): HashSet<int> (unique)"]),

    # Column 3: Interactive World Hierarchy (x = 1024..1846)
    ("Identity", "abstract", "", 1240, 292, 390,
     ["+ string displayName"],
     ["+ abstract Interact(GameManager gm)"]),

    ("NPC", "", "1", 1024, 464, 232,
     ["+ Sprite[] frames",
      "+ Transform body"],
     ["+ override Interact(gm)"]),

    ("QuestObject", "", "3", 1276, 464, 266,
     ["+ QuestKind kind (Key/Fish/Box)",
      "+ int fleeLeft (Fish = 3)",
      "+ Transform body"],
     ["+ Setup(kind, title, icon)",
      "- TryFleeFrom(myPos, catPos)",
      "+ override Interact(gm)"]),

    ("House", "BFS + Stack", "4", 1562, 464, 284,
     ["+ bool isMainHouse",
      "+ Transform door"],
     ["+ override Interact(gm)",
      "+ Bounce() / + DoorGrid()",
      "+ FindPathFrom(s): Stack<V2Int>",
      "+ static FindPath(s, g): Stack"]),

    # Column 4: Hazard & HUD
    ("PatrolHazard", "Circular Queue", "!", 1888, 292, 404,
     ["+ Vector2Int[] waypoints",
      "+ float speed / Sprite[] frames",
      "- Queue<Vector2Int> patrolQueue"],
     ["+ ResetPatrol(catPos)",
      "- NextWaypoint(): Dequeue+Enqueue",
      "- Update(): patrol & hit check"]),

    ("UIManager", "", "", 1888, 526, 404,
     ["+ TMP_Text stage/queue/clue/score/time",
      "+ Image[] heartIcons (3 HP)",
      "+ GameObject timerBarRoot / timerBarFill",
      "+ Button pathButton / choiceButtons[4]",
      "+ GameObject dialogPanel, overlayPanel"],
     ["+ SetHearts / SetScore / SetDashStatus",
      "+ SetQuestionTimer / SetHud / SetPathUi",
      "+ ShowQuestion / ShowMessage / ShowOverlay",
      "+ static FixThai(string s)"]),

    # Band 3: Support, Audio & Visual Helpers
    ("SoundManager", "Dictionary cache", "", 40, 982, 440,
     ["- AudioSource sfx, music",
      "- Dictionary<string, AudioClip> clips"],
     ["+ static Play(name, volume)",
      "+ static SetBgm / SetSfx / ToggleMute"]),

    ("AudioPanel", "", "", 538, 982, 320,
     ["+ Slider bgmSlider, sfxSlider",
      "+ Button toggleButton, muteButton"],
     ["+ TogglePanel() / ClosePanel() / Refresh()"]),

    ("Effects", "", "", 910, 982, 365,
     ["+ static Effects instance",
      "+ Sprite star, heart, dust, smoke, confetti"],
     ["+ Shake(power, time) / + Spawn(...)",
      "+ Burst / Dust / Puff / Confetti / PopScale"]),

    ("Particle", "", "", 1332, 982, 250,
     ["+ Vector3 velocity",
      "+ float gravity, spin, grow, life"],
     ["- Update(): move, fade, destroy"]),
]

HELPER_ITEMS = [
    ("UIPop", "float delay, duration  |  + Play()"),
    ("ButtonBounce", "float targetScale  |  + OnPointerEnter / Exit"),
    ("Bob", "float height, speed  |  - Update(): sin wave"),
    ("Butterfly", "Sprite[] frames  |  - NewTarget() (fireflies)"),
    ("Chimney", "float interval  |  - Update(): smoke puffs"),
    ("Fader", "float alpha / nextScene  |  + static LoadScene(name)"),
]

DS_SUMMARY = [
    ("1. Queue<House> & Queue<QuestStep>", "GameManager: FIFO 3 random houses + mainHouse; 3 steps/stage"),
    ("2. Circular Queue<Vector2Int>", "PatrolHazard: Dequeue + Enqueue cyclic patrol (1->2->3 spirits)"),
    ("3. HashSet<int>", "MathQuestion: guarantees 4 unique multiple-choice options"),
    ("4. Dictionary<House, string[]>", "GameManager clueBank (O(1) lookup) + SoundManager AudioClip cache"),
    ("5. BFS + Stack<Vector2Int>", "House.FindPath() -> LIFO Stack; Cat.Pop() auto-walks with [Space]"),
]


def class_height(c):
    _, _, _, _, _, _, fields, methods = c
    fh = max(1, len(fields)) * LINE_H + 8
    mh = max(1, len(methods)) * LINE_H + 8
    return HEAD_H + fh + mh


def box_map():
    return {c[0]: (c[3], c[4], c[5], class_height(c)) for c in CLASSES}


def header_theme(st):
    if st == "abstract":
        return ORANGE_HEAD, ORANGE_INK, "orange_head"
    if st:
        return GREEN_HEAD, GREEN_INK, "green_head"
    return BLUE_HEAD, BLUE_INK, "blue_head"


def attr_esc(s):
    return escape(s, {'"': "&quot;"})


def drawio(path):
    cells = []
    nid = 2
    ids = {}

    def next_id():
        nonlocal nid
        cur = f"c{nid}"
        nid += 1
        return cur

    # Band 1 Container
    b1 = next_id()
    cells.append(
        f'<mxCell id="{b1}" value="&lt;b&gt;CORE GAME LOOP&lt;/b&gt;  |  4 Stages (3 Random Normal Houses + 1 Main House)  |  3 HP  |  1-&amp;gt;2-&amp;gt;3 Storm Spirits" '
        f'style="rounded=1;whiteSpace=wrap;html=1;fillColor={HEX["loop_bg"]};strokeColor={HEX["loop_border"]};strokeWidth=2;verticalAlign=top;align=left;spacingLeft=14;spacingTop=6;fontSize=13;" '
        f'vertex="1" parent="1"><mxGeometry x="24" y="68" width="2272" height="176" as="geometry"/></mxCell>'
    )

    loop_ids = {}
    for lid, x, y, w, h, badge, title, s1, s2, theme in LOOP_NODES:
        cid = next_id()
        loop_ids[lid] = cid
        fill = "#f5f0ff" if theme == "purple" else ("#e8f7ec" if theme == "green" else "#edf4ff")
        stroke = HEX["purple"] if theme == "purple" else ("#4a9b62" if theme == "green" else "#4f7ec9")
        prefix = f"[{badge}] " if badge else ""
        val = attr_esc(f"<b>{escape(prefix + title)}</b><br>{escape(s1)}<br>{escape(s2)}")
        cells.append(
            f'<mxCell id="{cid}" value="{val}" style="rounded=1;whiteSpace=wrap;html=1;fillColor={fill};strokeColor={stroke};strokeWidth=2;fontSize=11;" '
            f'vertex="1" parent="1"><mxGeometry x="{x}" y="{y}" width="{w}" height="{h}" as="geometry"/></mxCell>'
        )

    # Loop sequential edges
    seq_pairs = [
        ("L_MENU", "L_START", ""),
        ("L_START", "L_NPC", ""),
        ("L_NPC", "L_Q", ""),
        ("L_Q", "L_MINI", ""),
        ("L_MINI", "L_HOUSE", ""),
        ("L_HOUSE", "L_WIN", "Stage 4"),
    ]
    for a, b, lbl in seq_pairs:
        eid = next_id()
        cells.append(
            f'<mxCell id="{eid}" value="{attr_esc(lbl)}" style="edgeStyle=orthogonalEdgeStyle;rounded=1;endArrow=classic;html=1;strokeColor={HEX["coral"]};strokeWidth=2;fontSize=10;" '
            f'edge="1" parent="1" source="{loop_ids[a]}" target="{loop_ids[b]}"><mxGeometry relative="1" as="geometry"/></mxCell>'
        )

    # Loop-back & fail edges in draw.io
    eid = next_id()
    cells.append(
        f'<mxCell id="{eid}" value="Stages 1-3 (Normal House): stage++, +350 -&amp;gt; NextStage() [route.Dequeue()]" '
        f'style="edgeStyle=orthogonalEdgeStyle;rounded=1;endArrow=classic;html=1;strokeColor={HEX["coral"]};strokeWidth=2;exitX=0.45;exitY=1;entryX=0.5;entryY=1;" '
        f'edge="1" parent="1" source="{loop_ids["L_HOUSE"]}" target="{loop_ids["L_START"]}">'
        f'<mxGeometry relative="1" as="geometry"><Array as="points"><mxPoint x="1539" y="192"/><mxPoint x="398" y="192"/></Array></mxGeometry></mxCell>'
    )
    for src, px in [("L_Q", 951), ("L_MINI", 1248), ("L_HOUSE", 1608)]:
        eid = next_id()
        lbl = "Wrong / Timeout / Hit -> HP--" if src == "L_MINI" else ""
        cells.append(
            f'<mxCell id="{eid}" value="{attr_esc(lbl)}" '
            f'style="edgeStyle=orthogonalEdgeStyle;rounded=1;dashed=1;endArrow=classic;html=1;strokeColor={HEX["purple"]};strokeWidth=2;exitX=0.55;exitY=1;entryX=0.5;entryY=1;" '
            f'edge="1" parent="1" source="{loop_ids[src]}" target="{loop_ids["L_OVER"]}">'
            f'<mxGeometry relative="1" as="geometry"><Array as="points"><mxPoint x="{px}" y="222"/><mxPoint x="2148" y="222"/></Array></mxGeometry></mxCell>'
        )

    # Band 3 Container
    b3 = next_id()
    cells.append(
        f'<mxCell id="{b3}" value="&lt;b&gt;SUPPORT, AUDIO &amp;amp; VISUAL HELPERS&lt;/b&gt;  (used by GameManager &amp;amp; MainMenu)" '
        f'style="rounded=1;whiteSpace=wrap;html=1;fillColor={HEX["sup_bg"]};strokeColor={HEX["sup_border"]};strokeWidth=2;verticalAlign=top;align=left;spacingLeft=14;spacingTop=6;fontSize=13;" '
        f'vertex="1" parent="1"><mxGeometry x="24" y="948" width="2272" height="176" as="geometry"/></mxCell>'
    )

    # UML Classes
    for c in CLASSES:
        name, st, badge, x, y, w, fields, methods = c
        pid = next_id()
        ids[name] = pid
        _, _, hkey = header_theme(st)
        prefix = f"[{badge}] " if badge else ""
        label = (f"&lt;&lt;{attr_esc(st)}&gt;&gt;&lt;br&gt;" if st else "") + f"&lt;b&gt;{attr_esc(prefix + name)}&lt;/b&gt;"
        style = f"swimlane;fontStyle=0;childLayout=stackLayout;horizontal=1;startSize={HEAD_H};fillColor={HEX[hkey]};html=1;"
        if st == "abstract":
            style += "fontStyle=2;"
        cells.append(
            f'<mxCell id="{pid}" value="{label}" style="{style}" vertex="1" parent="1">'
            f'<mxGeometry x="{x}" y="{y}" width="{w}" height="{class_height(c)}" as="geometry"/></mxCell>'
        )
        fy = HEAD_H
        for block in (fields, methods):
            cid = next_id()
            text = "&lt;br&gt;".join(attr_esc(escape(s)) for s in block) or " "
            bh = max(1, len(block)) * LINE_H + 8
            cells.append(
                f'<mxCell id="{cid}" value="{text}" style="text;align=left;verticalAlign=top;spacingLeft=6;html=1;fontFamily=Courier New;fontSize=11;" '
                f'vertex="1" parent="{pid}"><mxGeometry y="{fy}" width="{w}" height="{bh}" as="geometry"/></mxCell>'
            )
            fy += bh

    # 5 Data Structures Quick-Reference Card
    ref_id = next_id()
    ref_html = attr_esc("<b>5 DATA STRUCTURES IN THE GAME LOOP</b><br>" + "<br>".join(f"<b>{escape(k)}</b>: {escape(v)}" for k, v in DS_SUMMARY))
    cells.append(
        f'<mxCell id="{ref_id}" value="{ref_html}" style="rounded=1;whiteSpace=wrap;html=1;align=left;verticalAlign=top;spacingLeft=10;spacingTop=8;fillColor={HEX["ref_bg"]};strokeColor={HEX["ref_border"]};strokeWidth=2;fontSize=11;" '
        f'vertex="1" parent="1"><mxGeometry x="1024" y="744" width="822" height="148" as="geometry"/></mxCell>'
    )

    # Helper summary card in Band 3
    help_id = next_id()
    help_html = attr_esc("<b>Scene &amp; UI Visual Helpers (6 Scripts)</b><br>" + "<br>".join(f"<b>{escape(k)}</b>: {escape(v)}" for k, v in HELPER_ITEMS))
    cells.append(
        f'<mxCell id="{help_id}" value="{help_html}" style="rounded=1;whiteSpace=wrap;html=1;align=left;verticalAlign=top;spacingLeft=10;spacingTop=8;fillColor=#dae8fc;strokeColor=#4f7ec9;strokeWidth=1.5;fontSize=11;" '
        f'vertex="1" parent="1"><mxGeometry x="1628" y="982" width="652" height="128" as="geometry"/></mxCell>'
    )

    # Band 2 & Band 3 UML Connectors
    edges = [
        ("NPC", "Identity", "", "endArrow=block;endFill=0;strokeColor=#374151;strokeWidth=2;"),
        ("QuestObject", "Identity", "", "endArrow=block;endFill=0;strokeColor=#374151;strokeWidth=2;"),
        ("House", "Identity", "", "endArrow=block;endFill=0;strokeColor=#374151;strokeWidth=2;"),
        ("MainMenu", "GameManager", "LoadScene", "endArrow=open;strokeColor=#374151;strokeWidth=2;"),
        ("Cat", "GameManager", "FollowPath(Stack)", "endArrow=open;startArrow=open;strokeColor=#374151;strokeWidth=2;"),
        ("Cat", "Identity", "[E] TryInteract()", "endArrow=open;strokeColor=#374151;strokeWidth=2;"),
        ("GameManager", "PatrolHazard", "1->2->3 Circular Queue | hit", "endArrow=open;dashed=1;strokeColor=#7c3aed;strokeWidth=2;"),
        ("GameManager", "NPC", "[1] TalkToNpc", "endArrow=classic;strokeColor=#d95338;strokeWidth=2;"),
        ("GameManager", "MathQuestion", "[2] creates", "endArrow=classic;strokeColor=#d95338;strokeWidth=2;"),
        ("NPC", "QuestObject", "[3] Answer OK + Clue", "endArrow=classic;strokeColor=#d95338;strokeWidth=2;"),
        ("QuestObject", "House", "[4] MiniQuest Done -> BFS+Stack", "endArrow=classic;strokeColor=#d95338;strokeWidth=2;"),
        ("House", "GameManager", "Stage 1-3 -> NextStage()", "endArrow=classic;strokeColor=#d95338;strokeWidth=2;"),
        ("GameManager", "UIManager", "HUD / timer / dialogs", "endArrow=open;strokeColor=#374151;strokeWidth=2;"),
        ("AudioPanel", "SoundManager", "controls", "endArrow=open;strokeColor=#374151;strokeWidth=2;"),
        ("Effects", "Particle", "creates", "endArrow=open;strokeColor=#374151;strokeWidth=2;"),
    ]
    for a, b, lbl, st in edges:
        eid = next_id()
        cells.append(
            f'<mxCell id="{eid}" value="{attr_esc(lbl)}" style="edgeStyle=orthogonalEdgeStyle;rounded=1;html=1;{st}" '
            f'edge="1" parent="1" source="{ids[a]}" target="{ids[b]}"><mxGeometry relative="1" as="geometry"/></mxCell>'
        )

    xml = (
        '<mxfile host="app.diagrams.net"><diagram name="pawsprints 2.0">'
        '<mxGraphModel grid="1" gridSize="10" page="1" pageWidth="2320" pageHeight="1140"><root>'
        '<mxCell id="0"/><mxCell id="1" parent="0"/>' + "".join(cells) + '</root></mxGraphModel></diagram></mxfile>'
    )
    with open(path, "w", encoding="utf8") as fp:
        fp.write(xml)


def load_fonts():
    def tf(name, size):
        return ImageFont.truetype(f"C:/Windows/Fonts/{name}", size * S)

    return {
        "title": tf("arialbd.ttf", 22),
        "sub": tf("arial.ttf", 12),
        "band": tf("arialbd.ttf", 12),
        "band_sub": tf("arial.ttf", 11),
        "card_b": tf("arialbd.ttf", 13),
        "card_s": tf("arial.ttf", 11),
        "uml_head": tf("arialbd.ttf", 15),
        "uml_st": tf("ariali.ttf", 11),
        "code": tf("consola.ttf", 12),
        "code_b": tf("consolab.ttf", 12),
        "lbl": tf("arialbd.ttf", 11),
        "lbl_i": tf("ariali.ttf", 11),
        "badge": tf("arialbd.ttf", 11),
    }


def sc(v):
    return int(round(v * S))


def srect(coords):
    return tuple(sc(v) for v in coords)


def arrow_head(d, tip, direction, color, size=8):
    tx, ty = sc(tip[0]), sc(tip[1])
    sz = sc(size)
    half = sc(size * 0.55)
    if direction == "R":
        pts = [(tx, ty), (tx - sz, ty - half), (tx - sz, ty + half)]
    elif direction == "L":
        pts = [(tx, ty), (tx + sz, ty - half), (tx + sz, ty + half)]
    elif direction == "D":
        pts = [(tx, ty), (tx - half, ty - sz), (tx + half, ty - sz)]
    else:  # U
        pts = [(tx, ty), (tx - half, ty + sz), (tx + half, ty + sz)]
    d.polygon(pts, fill=color)


def open_arrow(d, tip, direction, color, size=8, width=2):
    tx, ty = sc(tip[0]), sc(tip[1])
    sz = sc(size)
    half = sc(size * 0.55)
    if direction == "R":
        p1, p2 = (tx - sz, ty - half), (tx - sz, ty + half)
    elif direction == "L":
        p1, p2 = (tx + sz, ty - half), (tx + sz, ty + half)
    elif direction == "D":
        p1, p2 = (tx - half, ty - sz), (tx + half, ty - sz)
    else:
        p1, p2 = (tx - half, ty + sz), (tx + half, ty + sz)
    d.line([p1, (tx, ty), p2], fill=color, width=sc(width))


def inherit_triangle(d, tip, color=LINE_DARK, size=10):
    tx, ty = sc(tip[0]), sc(tip[1])
    sz = sc(size)
    half = sc(size * 0.65)
    pts = [(tx, ty), (tx - half, ty + sz), (tx + half, ty + sz)]
    d.polygon(pts, fill="white", outline=color, width=sc(2))


def draw_poly(d, pts, color, width=2, dashed=False, halo_bg=None):
    w_px = sc(width)
    if halo_bg is not None:
        hw = sc(width + 4)
        for i in range(len(pts) - 1):
            d.line([(sc(pts[i][0]), sc(pts[i][1])), (sc(pts[i + 1][0]), sc(pts[i + 1][1]))], fill=halo_bg, width=hw)

    if not dashed:
        spts = [(sc(px), sc(py)) for px, py in pts]
        d.line(spts, fill=color, width=w_px, joint="curve")
        return

    dash, gap = 8 * S, 5 * S
    for i in range(len(pts) - 1):
        x1, y1 = sc(pts[i][0]), sc(pts[i][1])
        x2, y2 = sc(pts[i + 1][0]), sc(pts[i + 1][1])
        dx, dy = x2 - x1, y2 - y1
        dist = max(1, (dx * dx + dy * dy) ** 0.5)
        ux, uy = dx / dist, dy / dist
        pos = 0.0
        while pos < dist:
            end = min(dist, pos + dash)
            d.line([(x1 + ux * pos, y1 + uy * pos), (x1 + ux * end, y1 + uy * end)], fill=color, width=w_px)
            pos += dash + gap


def draw_pill(d, cx, cy, text, font, text_color, bg_color=(255, 255, 255), border_color=None, pad_x=7, pad_y=3):
    tw = d.textlength(text, font=font)
    bbox = d.textbbox((0, 0), text, font=font)
    th = bbox[3] - bbox[1]
    rx, ry = sc(cx) - tw / 2 - sc(pad_x), sc(cy) - th / 2 - sc(pad_y)
    rw, rh = tw + sc(pad_x * 2), th + sc(pad_y * 2)
    d.rounded_rectangle((rx, ry, rx + rw, ry + rh), radius=sc(6), fill=bg_color, outline=border_color, width=sc(1) if border_color else 0)
    d.text((sc(cx) - tw / 2, sc(cy) - th / 2 - bbox[1]), text, fill=text_color, font=font)


def draw_badge(d, cx, cy, num, font, bg=CORAL, r=10):
    x0, y0, x1, y1 = sc(cx - r), sc(cy - r), sc(cx + r), sc(cy + r)
    d.ellipse((x0, y0, x1, y1), fill=bg, outline=(255, 255, 255), width=sc(1.5))
    tw = d.textlength(num, font=font)
    bbox = d.textbbox((0, 0), num, font=font)
    th = bbox[3] - bbox[1]
    d.text((sc(cx) - tw / 2, sc(cy) - th / 2 - bbox[1]), num, fill=(255, 255, 255), font=font)


def check_overflow(d, fonts):
    errors = []
    # Check Band 1 loop cards
    for lid, x, y, w, h, badge, title, s1, s2, _ in LOOP_NODES:
        title_str = f"    {title}" if badge else title
        if d.textlength(title_str, font=fonts["card_b"]) > sc(w - 16):
            errors.append(f"Loop title overflow in {lid}: {title}")
        for line in (s1, s2):
            if d.textlength(line, font=fonts["card_s"]) > sc(w - 14):
                errors.append(f"Loop sub overflow in {lid}: {line}")

    # Check UML classes
    for c in CLASSES:
        name, st, badge, x, y, w, fields, methods = c
        if d.textlength(name, font=fonts["uml_head"]) > sc(w - 40):
            errors.append(f"UML title overflow in {name}")
        if st and d.textlength(f"<<{st}>>", font=fonts["uml_st"]) > sc(w - 16):
            errors.append(f"UML stereotype overflow in {name}: {st}")
        for line in fields + methods:
            if d.textlength(line, font=fonts["code"]) > sc(w - 14):
                errors.append(f"UML member overflow in {name}: {line} ({d.textlength(line, font=fonts['code'])/S:.1f} > {w-14})")

    # Check DS summary
    for k, v in DS_SUMMARY:
        line_w = d.textlength(k + ": ", font=fonts["code_b"]) + d.textlength(v, font=fonts["code"])
        if line_w > sc(822 - 24):
            errors.append(f"DS_SUMMARY overflow: {k}: {v}")

    # Check gap labels
    if d.textlength("FollowPath(Stack)", font=fonts["lbl_i"]) > sc(116 - 10):
        errors.append("FollowPath(Stack) too wide for Cat-GameManager gap")

    # Check helper card
    for k, v in HELPER_ITEMS:
        line_w = d.textlength(k + "  ", font=fonts["code_b"]) + d.textlength(v, font=fonts["code"])
        if line_w > sc(652 - 24):
            errors.append(f"HELPER_ITEMS overflow: {k}: {v}")

    if errors:
        raise ValueError("Text overflow detected:\n  " + "\n  ".join(errors))


def png(path):
    img = Image.new("RGB", (W * S, H * S), BG)
    d = ImageDraw.Draw(img)
    fonts = load_fonts()

    # Check overflow early
    check_overflow(d, fonts)

    # ---------------- HEADER ----------------
    d.text((sc(24), sc(10)), "pawsprints 2.0 — Class Diagram & Core Game Loop", fill=INK, font=fonts["title"])
    d.text((sc(24), sc(39)), "GI262 Data Structure  |  Unity 6000.6.8f1 (C#)  |  Left-to-Right Architecture Following the 4-Stage Loop", fill=MUTED, font=fonts["sub"])

    # Compact Legend (top-right)
    lx = 1140
    legend_items = [
        ("swatch", ORANGE_HEAD, "Abstract Base"),
        ("swatch", GREEN_HEAD, "Data Structure Class"),
        ("swatch", BLUE_HEAD, "Game / UI / Helper"),
        ("line_coral", CORAL, "Game Loop (1-5)"),
        ("line_purple", PURPLE, "Hazard / Fail (HP--)"),
        ("inherit", LINE_DARK, "Inheritance"),
    ]
    for kind, col, label in legend_items:
        if kind == "swatch":
            d.rounded_rectangle(srect((lx, 24, lx + 16, 40)), radius=sc(3), fill=col, outline=LINE_DARK, width=sc(1.5))
            lx += 22
        elif kind == "line_coral":
            d.line([(sc(lx), sc(32)), (sc(lx + 22), sc(32))], fill=col, width=sc(3))
            arrow_head(d, (lx + 24, 32), "R", col, size=6)
            lx += 30
        elif kind == "line_purple":
            draw_poly(d, [(lx, 32), (lx + 22, 32)], col, width=2.5, dashed=True)
            arrow_head(d, (lx + 24, 32), "R", col, size=6)
            lx += 30
        elif kind == "inherit":
            d.line([(sc(lx), sc(32)), (sc(lx + 14), sc(32))], fill=col, width=sc(2))
            pts = [(sc(lx + 22), sc(32)), (sc(lx + 13), sc(26)), (sc(lx + 13), sc(38))]
            d.polygon(pts, fill="white", outline=col, width=sc(1.5))
            lx += 28
        d.text((sc(lx), sc(25)), label, fill=INK, font=fonts["band_sub"])
        lx += int(d.textlength(label, font=fonts["band_sub"]) / S) + 18

    # ---------------- BAND 1: CORE GAME LOOP ----------------
    d.rounded_rectangle(srect((24, 68, 2296, 244)), radius=sc(12), fill=LOOP_BAND_BG, outline=LOOP_BAND_BORDER, width=sc(2))
    d.rounded_rectangle(srect((36, 76, 176, 98)), radius=sc(5), fill=LOOP_BAND_BORDER)
    d.text((sc(46), sc(79)), "CORE GAME LOOP", fill=(255, 255, 255), font=fonts["band"])
    d.text((sc(188), sc(80)), "State Machine: 4 Stages (3 Random Normal Houses + 1 Main House)  |  3 HP  |  1 -> 2 -> 3 PatrolHazards", fill=MUTED, font=fonts["band_sub"])

    # Loop-back & Fail tracks (drawn BEFORE cards so endpoints join cleanly)
    # Coral loop-back: GoToHouse bottom -> StartGame/NextStage bottom
    draw_poly(d, [(1535, 168), (1535, 192), (398, 192), (398, 170)], CORAL, width=2.5)
    arrow_head(d, (398, 168), "U", CORAL, size=8)
    draw_pill(d, 700, 192, "Stages 1-3 (Normal House): stage++, +350  ->  LOOP NextStage() [route.Dequeue()]", fonts["lbl"], CORAL, bg_color=LOOP_BAND_BG, border_color=CORAL)

    # Purple fail track: Question / MiniQuest / GoToHouse -> GameOver
    for px in (951, 1248, 1608):
        # white halo around crossing with y=192 if px is in loop span
        if 398 <= px <= 1535:
            d.line([(sc(px), sc(184)), (sc(px), sc(200))], fill=LOOP_BAND_BG, width=sc(8))
        draw_poly(d, [(px, 168), (px, 222)], PURPLE, width=2.2, dashed=True)
    draw_poly(d, [(951, 222), (2148, 222), (2148, 170)], PURPLE, width=2.2, dashed=True)
    arrow_head(d, (2148, 168), "U", PURPLE, size=8)
    draw_pill(d, 1810, 222, "Wrong Answer / Timeout / Wrong House / PatrolHazard Hit (no Dash) -> HP-- (retry if HP > 0, else GameOver)", fonts["lbl"], PURPLE, bg_color=LOOP_BAND_BG, border_color=PURPLE)

    # Stage cards
    loop_lookup = {}
    for lid, x, y, w, h, badge, title, s1, s2, theme in LOOP_NODES:
        loop_lookup[lid] = (x, y, w, h)
        if theme == "green":
            fill, border = (232, 247, 236), (74, 155, 98)
        elif theme == "purple":
            fill, border = PURPLE_BG, PURPLE
        else:
            fill, border = (237, 244, 255), (79, 126, 201)

        d.rounded_rectangle(srect((x, y, x + w, y + h)), radius=sc(9), fill=fill, outline=border, width=sc(2))
        if badge:
            bcol = PURPLE if badge == "!" else CORAL
            draw_badge(d, x + 16, y + 15, badge, fonts["badge"], bg=bcol, r=9)
            d.text((sc(x + 30), sc(y + 7)), title, fill=INK, font=fonts["card_b"])
        else:
            d.text((sc(x + 10), sc(y + 7)), title, fill=INK, font=fonts["card_b"])
        d.text((sc(x + 10), sc(y + 29)), s1, fill=MUTED, font=fonts["card_s"])
        d.text((sc(x + 10), sc(y + 45)), s2, fill=MUTED, font=fonts["card_s"])

    # Sequential horizontal arrows between Band 1 cards
    for a, b, lbl in [
        ("L_MENU", "L_START", ""),
        ("L_START", "L_NPC", ""),
        ("L_NPC", "L_Q", ""),
        ("L_Q", "L_MINI", ""),
        ("L_MINI", "L_HOUSE", ""),
        ("L_HOUSE", "L_WIN", "4/4"),
    ]:
        ax, ay, aw, ah = loop_lookup[a]
        bx, by, bw, bh = loop_lookup[b]
        cy = ay + ah / 2
        draw_poly(d, [(ax + aw, cy), (bx - 2, cy)], CORAL, width=2.5)
        arrow_head(d, (bx, cy), "R", CORAL, size=8)
        if lbl:
            draw_pill(d, (ax + aw + bx) / 2, cy - 14, lbl, fonts["badge"], CORAL, bg_color=LOOP_BAND_BG, pad_x=4, pad_y=1)

    # ---------------- BAND 2: UML ORTHOGONAL CONNECTORS ----------------
    boxes = box_map()

    def mid_top(n):
        x, y, w, _ = boxes[n]
        return x + w / 2, y

    def mid_bot(n):
        x, y, w, h = boxes[n]
        return x + w / 2, y + h

    # 1. UML Inheritance: NPC, QuestObject, House -> Identity
    id_x, id_y, id_w, id_h = boxes["Identity"]
    id_cx, id_bot = id_x + id_w / 2, id_y + id_h
    bus_y = 426
    for child in ("NPC", "QuestObject", "House"):
        cx, cy = mid_top(child)
        draw_poly(d, [(cx, cy), (cx, bus_y)], LINE_DARK, width=2)
    npc_cx, _ = mid_top("NPC")
    house_cx, _ = mid_top("House")
    draw_poly(d, [(npc_cx, bus_y), (house_cx, bus_y)], LINE_DARK, width=2)
    draw_poly(d, [(id_cx, bus_y), (id_cx, id_bot + 10)], LINE_DARK, width=2)
    inherit_triangle(d, (id_cx, id_bot), LINE_DARK, size=10)

    # 2. Top corridor A: GameManager <-> PatrolHazard (y = 258, purple dashed)
    gm_x, gm_y, gm_w, gm_h = boxes["GameManager"]
    ph_x, ph_y, ph_w, ph_h = boxes["PatrolHazard"]
    gm_cx = gm_x + gm_w / 2
    draw_poly(d, [(gm_cx, gm_y), (gm_cx, 258), (2090, 258), (2090, ph_y - 2)], PURPLE, width=2.2, dashed=True)
    arrow_head(d, (2090, ph_y), "D", PURPLE, size=7)
    arrow_head(d, (gm_cx, gm_y), "D", PURPLE, size=7)
    draw_pill(d, 1590, 258, "1->2->3 PatrolHazards (Circular Queue)  |  collision -> OnHitByHazard()", fonts["lbl"], PURPLE, bg_color=BG, border_color=PURPLE)

    # 3. Top corridor B: Cat -> Identity (y = 276, orthogonal into Identity left edge)
    cat_x, cat_y, cat_w, cat_h = boxes["Cat"]
    cat_cx = cat_x + cat_w / 2
    d.line([(sc(gm_cx - 8), sc(276)), (sc(gm_cx + 8), sc(276))], fill=BG, width=sc(8))
    draw_poly(d, [(cat_cx, cat_y), (cat_cx, 276), (1200, 276), (1200, 338), (id_x - 2, 338)], LINE_DARK, width=2)
    open_arrow(d, (id_x, 338), "R", LINE_DARK, size=7)
    draw_pill(d, 440, 276, "[E] TryInteract() -> Identity.Interact(gm)", fonts["lbl_i"], LINE_DARK, bg_color=BG)

    # 4. Cat <-> GameManager (horizontal at y = 392)
    draw_poly(d, [(cat_x + cat_w + 2, 392), (gm_x - 2, 392)], LINE_DARK, width=2)
    open_arrow(d, (cat_x + cat_w, 392), "L", LINE_DARK, size=7)
    open_arrow(d, (gm_x, 392), "R", LINE_DARK, size=7)
    draw_pill(d, (cat_x + cat_w + gm_x) / 2, 374, "FollowPath(Stack)", fonts["lbl_i"], LINE_DARK, bg_color=BG, pad_x=4)

    # 5. MainMenu -> GameManager (horizontal at y = 592)
    mm_x, mm_y, mm_w, mm_h = boxes["MainMenu"]
    draw_poly(d, [(mm_x + mm_w, 592), (gm_x - 2, 592)], LINE_DARK, width=2)
    open_arrow(d, (gm_x, 592), "R", LINE_DARK, size=7)
    draw_pill(d, (mm_x + mm_w + gm_x) / 2, 574, "LoadScene", fonts["lbl_i"], LINE_DARK, bg_color=BG, pad_x=4)

    # 6. GameManager -> NPC (Step 1 coral horizontal at y = 516)
    npc_x, npc_y, npc_w, npc_h = boxes["NPC"]
    draw_poly(d, [(gm_x + gm_w, 516), (npc_x - 2, 516)], CORAL, width=2.4)
    arrow_head(d, (npc_x, 516), "R", CORAL, size=7)
    draw_badge(d, (gm_x + gm_w + npc_x) / 2, 494, "1", fonts["badge"], bg=CORAL, r=9)

    # 7. GameManager -> MathQuestion (Step 2 coral vertical at gm_cx)
    mq_x, mq_y, mq_w, mq_h = boxes["MathQuestion"]
    draw_poly(d, [(gm_cx, gm_y + gm_h), (gm_cx, mq_y - 2)], CORAL, width=2.4)
    arrow_head(d, (gm_cx, mq_y), "D", CORAL, size=8)
    draw_badge(d, gm_cx, 650, "2", fonts["badge"], bg=CORAL, r=9)
    draw_pill(d, gm_cx, 686, "creates (stage 0..3)", fonts["lbl"], CORAL, bg_color=BG, border_color=CORAL)

    # 8. NPC -> QuestObject (Step 3 coral rail at y = 668)
    qo_x, qo_y, qo_w, qo_h = boxes["QuestObject"]
    draw_poly(d, [(npc_x + npc_w / 2, npc_y + npc_h), (npc_x + npc_w / 2, 668), (qo_x + 92, 668), (qo_x + 92, qo_y + qo_h + 2)], CORAL, width=2.4)
    arrow_head(d, (qo_x + 92, qo_y + qo_h), "U", CORAL, size=7)
    draw_badge(d, 1188, 668, "3", fonts["badge"], bg=CORAL, r=9)
    draw_pill(d, 1280, 668, "Answer OK + Clue", fonts["lbl"], CORAL, bg_color=BG, border_color=CORAL)

    # 9. QuestObject -> House (Step 4 coral rail at y = 668)
    hs_x, hs_y, hs_w, hs_h = boxes["House"]
    draw_poly(d, [(qo_x + 174, qo_y + qo_h), (qo_x + 174, 668), (hs_x + 98, 668), (hs_x + 98, hs_y + hs_h + 2)], CORAL, width=2.4)
    arrow_head(d, (hs_x + 98, hs_y + hs_h), "U", CORAL, size=7)
    draw_badge(d, 1502, 668, "4", fonts["badge"], bg=CORAL, r=9)
    draw_pill(d, 1586, 668, "BFS + Stack", fonts["lbl"], CORAL, bg_color=BG, border_color=CORAL)

    # 10. House -> GameManager loop return (coral rail at y = 708 -> x = 1002 -> y = 556)
    draw_poly(d, [(hs_x + 178, hs_y + hs_h), (hs_x + 178, 708), (1002, 708), (1002, 556), (gm_x + gm_w + 2, 556)], CORAL, width=2.4)
    arrow_head(d, (gm_x + gm_w, 556), "L", CORAL, size=7)
    draw_pill(d, 1370, 708, "Stage 1-3: EnterHouse(h) -> NextStage() [route.Dequeue()]", fonts["lbl"], CORAL, bg_color=BG, border_color=CORAL)

    # 11. GameManager -> UIManager (bottom rail y = 914 via x = 988 -> UIManager bottom)
    ui_x, ui_y, ui_w, ui_h = boxes["UIManager"]
    draw_poly(d, [(gm_x + gm_w, 594), (988, 594), (988, 914), (2090, 914), (2090, ui_y + ui_h + 2)], LINE_DARK, width=2)
    open_arrow(d, (2090, ui_y + ui_h), "U", LINE_DARK, size=7)
    draw_pill(d, 1530, 914, "updates HUD / question timer / dialogs / rank overlay", fonts["lbl_i"], LINE_DARK, bg_color=BG)

    # ---------------- BAND 3 CONTAINER & CONNECTORS ----------------
    d.rounded_rectangle(srect((24, 948, 2296, 1124)), radius=sc(12), fill=SUP_BAND_BG, outline=SUP_BAND_BORDER, width=sc(2))
    d.rounded_rectangle(srect((36, 954, 308, 976)), radius=sc(5), fill=(100, 116, 139))
    d.text((sc(46), sc(957)), "SUPPORT, AUDIO & VISUAL HELPERS", fill=(255, 255, 255), font=fonts["band"])
    d.text((sc(320), sc(958)), "Called by GameManager & MainMenu for SFX/BGM caching, particle bursts, and scene transitions", fill=MUTED, font=fonts["band_sub"])

    # AudioPanel -> SoundManager
    sm_x, sm_y, sm_w, sm_h = boxes["SoundManager"]
    ap_x, ap_y, ap_w, ap_h = boxes["AudioPanel"]
    draw_poly(d, [(ap_x, 1036), (sm_x + sm_w + 2, 1036)], LINE_DARK, width=2)
    open_arrow(d, (sm_x + sm_w, 1036), "L", LINE_DARK, size=7)
    draw_pill(d, (sm_x + sm_w + ap_x) / 2, 1020, "controls", fonts["lbl_i"], LINE_DARK, bg_color=SUP_BAND_BG, pad_x=4)

    # Effects -> Particle
    ef_x, ef_y, ef_w, ef_h = boxes["Effects"]
    pt_x, pt_y, pt_w, pt_h = boxes["Particle"]
    draw_poly(d, [(ef_x + ef_w, 1036), (pt_x - 2, 1036)], LINE_DARK, width=2)
    open_arrow(d, (pt_x, 1036), "R", LINE_DARK, size=7)
    draw_pill(d, (ef_x + ef_w + pt_x) / 2, 1020, "creates", fonts["lbl_i"], LINE_DARK, bg_color=SUP_BAND_BG, pad_x=4)

    # ---------------- DRAW ALL UML BOXES ----------------
    for c in CLASSES:
        name, st, badge, x, y, w, fields, methods = c
        h = class_height(c)
        fill, head_ink, _ = header_theme(st)
        d.rounded_rectangle(srect((x, y, x + w, y + h)), radius=sc(6), fill=(255, 255, 255), outline=LINE_DARK, width=sc(2))
        d.rounded_rectangle(srect((x, y, x + w, y + HEAD_H)), radius=sc(6), fill=fill, outline=LINE_DARK, width=sc(2))
        # Square off bottom corners of header bar
        d.rectangle(srect((x + 1, y + HEAD_H - 6, x + w - 1, y + HEAD_H)), fill=fill)
        d.line([(sc(x), sc(y + HEAD_H)), (sc(x + w), sc(y + HEAD_H))], fill=LINE_DARK, width=sc(2))

        if st:
            st_txt = f"<<{st}>>"
            stw = d.textlength(st_txt, font=fonts["uml_st"])
            d.text((sc(x) + (sc(w) - stw) / 2, sc(y + 4)), st_txt, fill=head_ink, font=fonts["uml_st"])
            ny = y + 18
        else:
            ny = y + 11
        nw = d.textlength(name, font=fonts["uml_head"])
        d.text((sc(x) + (sc(w) - nw) / 2, sc(ny)), name, fill=INK, font=fonts["uml_head"])

        if badge:
            bcol = PURPLE if badge == "!" else CORAL
            draw_badge(d, x + 16, y + 19, badge, fonts["badge"], bg=bcol, r=10)

        yy = y + HEAD_H + 4
        for s in fields or [" "]:
            d.text((sc(x + 8), sc(yy)), s, fill=INK, font=fonts["code"])
            yy += LINE_H
        yy += 4
        d.line([(sc(x), sc(yy)), (sc(x + w), sc(yy))], fill=(180, 188, 200), width=sc(1))
        yy += 4
        for s in methods or [" "]:
            d.text((sc(x + 8), sc(yy)), s, fill=INK, font=fonts["code"])
            yy += LINE_H

    # ---------------- 5 DATA STRUCTURES QUICK-REFERENCE CARD ----------------
    rx, ry, rw, rh = 1024, 744, 822, 148
    d.rounded_rectangle(srect((rx, ry, rx + rw, ry + rh)), radius=sc(8), fill=REF_BG, outline=REF_BORDER, width=sc(2))
    d.text((sc(rx + 12), sc(ry + 9)), "5 DATA STRUCTURES DRIVING THE GAME LOOP", fill=GREEN_INK, font=fonts["band"])
    ry_cur = ry + 32
    for key, desc in DS_SUMMARY:
        d.text((sc(rx + 12), sc(ry_cur)), key + ": ", fill=INK, font=fonts["code_b"])
        kw = d.textlength(key + ": ", font=fonts["code_b"])
        d.text((sc(rx + 12) + kw, sc(ry_cur)), desc, fill=MUTED, font=fonts["code"])
        ry_cur += 22

    # ---------------- BAND 3 HELPER GROUP CARD ----------------
    hx, hy, hw, hh = 1628, 982, 652, 128
    d.rounded_rectangle(srect((hx, hy, hx + hw, hy + hh)), radius=sc(6), fill=(255, 255, 255), outline=LINE_DARK, width=sc(2))
    d.rounded_rectangle(srect((hx, hy, hx + hw, hy + 26)), radius=sc(6), fill=BLUE_HEAD, outline=LINE_DARK, width=sc(2))
    d.rectangle(srect((hx + 1, hy + 20, hx + hw - 1, hy + 26)), fill=BLUE_HEAD)
    d.line([(sc(hx), sc(hy + 26)), (sc(hx + hw), sc(hy + 26))], fill=LINE_DARK, width=sc(2))
    htitle = "Scene & UI Visual Helpers (6 MonoBehaviour Scripts)"
    htw = d.textlength(htitle, font=fonts["band"])
    d.text((sc(hx) + (sc(hw) - htw) / 2, sc(hy + 6)), htitle, fill=BLUE_INK, font=fonts["band"])
    hy_cur = hy + 30
    for k, v in HELPER_ITEMS:
        d.text((sc(hx + 10), sc(hy_cur)), f"{k:13s} ", fill=INK, font=fonts["code_b"])
        kw = d.textlength(f"{k:13s} ", font=fonts["code_b"])
        d.text((sc(hx + 10) + kw, sc(hy_cur)), v, fill=MUTED, font=fonts["code"])
        hy_cur += 16

    out = img.resize((W, H), Image.Resampling.LANCZOS)
    buf = io.BytesIO()
    out.save(buf, format="PNG")
    data = buf.getvalue()
    try:
        with open(path, "wb") as fp:
            fp.write(data)
    except OSError:
        with open(path, "r+b") as fp:
            fp.seek(0)
            fp.write(data)
            fp.truncate()


if __name__ == "__main__":
    os.makedirs(os.path.dirname(os.path.abspath(sys.argv[1])), exist_ok=True)
    os.makedirs(os.path.dirname(os.path.abspath(sys.argv[2])), exist_ok=True)
    drawio(sys.argv[1])
    png(sys.argv[2])
    print("ok")
