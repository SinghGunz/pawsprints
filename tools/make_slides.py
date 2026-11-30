"""Generate CatMathHouse 2.0 Final Presentation Slide Deck (.pptx) — GI262 Data Structure.

Design:
- Widescreen 16:9 (13.333 x 7.5 in) matching HD-2D Twilight Pixel RPG art direction
- Deep twilight plum background (#161228), slate-plum cards (#231C3E), carved gold borders (#E5B454)
- Thai-native crisp typography (Leelawadee UI), generous padding, zero clutter
- Embeds real CatMathHouse 2.0 screenshots (Docs/itch_screens/) & Docs/ClassDiagram.png
- Includes plain-Thai speaker notes for all 4 non-coder teammates in every slide's Notes pane!

Usage: python tools/make_slides.py <project_root> <out.pptx>
"""
import os
import sys
from PIL import Image
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.util import Inches, Pt

# Twilight Pixel RPG Palette
BG_DARK = RGBColor(22, 18, 40)       # #161228
CARD_BG = RGBColor(35, 28, 62)       # #231C3E
CARD_ALT = RGBColor(46, 35, 74)      # #2E234A
CODE_BG = RGBColor(16, 13, 30)       # #100D1E
BORDER_GOLD = RGBColor(229, 180, 84) # #E5B454
BORDER_PLUM = RGBColor(102, 84, 146) # #665492
GOLD = RGBColor(255, 222, 114)       # #FFDE72
CREAM = RGBColor(246, 240, 232)      # #F6F0E8
MUTED = RGBColor(190, 182, 214)      # #BEB6D6
MINT = RGBColor(136, 244, 194)       # #88F4C2
SKY = RGBColor(138, 226, 255)        # #8AE2FF
CORAL = RGBColor(255, 148, 138)      # #FF948A
LILAC = RGBColor(206, 158, 255)      # #CE9EFF
INK = RGBColor(26, 16, 14)

FONT = "Leelawadee UI"
FONT_MONO = "Consolas"


def set_bg(slide, color=BG_DARK):
    bg = slide.background
    fill = bg.fill
    fill.solid()
    fill.fore_color.rgb = color


def add_rect(slide, x, y, w, h, fill_rgb, border_rgb=None, border_pt=1.5, rounded=True):
    shape_type = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(shape_type, Inches(x), Inches(y), Inches(w), Inches(h))
    if rounded:
        try:
            sh.adjustments[0] = 0.06
        except Exception:
            pass
    sh.fill.solid()
    sh.fill.fore_color.rgb = fill_rgb
    if border_rgb is not None:
        sh.line.color.rgb = border_rgb
        sh.line.width = Pt(border_pt)
    else:
        sh.line.fill.background()
    sh.shadow.inherit = False
    return sh


def add_text(slide, x, y, w, h, text, size=18, color=CREAM, bold=False, align=PP_ALIGN.LEFT, font_name=FONT, valign=MSO_ANCHOR.TOP):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = Inches(0.05)
    tf.margin_right = Inches(0.05)
    tf.margin_top = Inches(0.03)
    tf.margin_bottom = Inches(0.03)

    lines = text.split("\n")
    for idx, line in enumerate(lines):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.alignment = align
        p.space_after = Pt(4)
        r = p.add_run()
        r.text = line
        r.font.name = font_name
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.color.rgb = color
    return tb


def add_bullets(slide, x, y, w, h, items, size=16, space_after=8):
    """items: list of (lead_bold, lead_color, rest_text)"""
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = Inches(0.04)
    tf.margin_right = Inches(0.04)
    tf.margin_top = Inches(0.02)
    tf.margin_bottom = Inches(0.02)
    for idx, (lead, lcol, rest) in enumerate(items):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.space_after = Pt(space_after)
        p.line_spacing = 1.18
        if lead:
            r1 = p.add_run()
            r1.text = lead
            r1.font.name = FONT
            r1.font.size = Pt(size)
            r1.font.bold = True
            r1.font.color.rgb = lcol
        if rest:
            r2 = p.add_run()
            r2.text = rest
            r2.font.name = FONT
            r2.font.size = Pt(size)
            r2.font.bold = False
            r2.font.color.rgb = CREAM
    return tb


def add_picture_fit(slide, img_path, x, y, max_w, max_h, frame_color=BORDER_GOLD, pad=0.06, frame_bg=CARD_BG):
    """Place image preserving exact aspect ratio inside (max_w, max_h) with optional gold RPG frame."""
    with Image.open(img_path) as im:
        iw, ih = im.size
    ratio = iw / float(ih)
    inner_w = max_w - pad * 2
    inner_h = max_h - pad * 2
    if inner_w / inner_h > ratio:
        h = inner_h
        w = h * ratio
    else:
        w = inner_w
        h = w / ratio
    ox = x + (max_w - w) / 2.0
    oy = y + (max_h - h) / 2.0
    if frame_color is not None:
        add_rect(slide, ox - pad, oy - pad, w + pad * 2, h + pad * 2, frame_bg, frame_color, border_pt=2.0, rounded=False)
    slide.shapes.add_picture(img_path, Inches(ox), Inches(oy), Inches(w), Inches(h))


def add_header(slide, title, subtitle, speaker_tag=None, page_num=None):
    # Subtle top accent bar
    add_rect(slide, 0, 0, 13.333, 0.08, BORDER_GOLD, None, rounded=False)
    add_text(slide, 0.55, 0.25, 9.6, 0.58, title, size=29, color=GOLD, bold=True)
    if subtitle:
        add_text(slide, 0.55, 0.80, 10.0, 0.34, subtitle, size=14.5, color=MUTED)
    if speaker_tag:
        add_rect(slide, 10.65, 0.32, 2.15, 0.42, CARD_ALT, BORDER_GOLD, border_pt=1.2)
        add_text(slide, 10.65, 0.32, 2.15, 0.42, speaker_tag, size=14, color=GOLD, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    # Thin horizontal rule
    add_rect(slide, 0.55, 1.18, 12.23, 0.025, BORDER_PLUM, None, rounded=False)
    if page_num is not None:
        add_text(slide, 0.55, 7.08, 6.0, 0.3, "CatMathHouse 2.0  •  GI262 Data Structure Final Project", size=11, color=MUTED)
        add_text(slide, 11.7, 7.08, 1.08, 0.3, f"{page_num} / 8", size=11.5, color=GOLD, bold=True, align=PP_ALIGN.RIGHT)


def set_notes(slide, notes_text):
    slide.notes_slide.notes_text_frame.text = notes_text


def build_deck(root_dir, out_pptx):
    prs = Presentation()
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank = prs.slide_layouts[6]

    screens = os.path.join(root_dir, "Docs", "itch_screens")
    s_menu = os.path.join(screens, "1_menu_twilight.png")
    s_question = os.path.join(screens, "2_question_timer.png")
    s_miniquest = os.path.join(screens, "3_miniquest_stack.png")
    s_maze = os.path.join(screens, "4_maze_spirits_stack.png")
    s_win = os.path.join(screens, "5_win_rank.png")
    s_diagram = os.path.join(root_dir, "Docs", "ClassDiagram.png")

    # =========================================================================
    # SLIDE 1 — COVER
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_rect(sl, 0, 0, 13.333, 0.1, BORDER_GOLD, None, rounded=False)
    add_rect(sl, 0, 7.4, 13.333, 0.1, BORDER_GOLD, None, rounded=False)

    # Course badge
    add_rect(sl, 0.6, 0.55, 4.75, 0.42, CARD_ALT, BORDER_GOLD, border_pt=1.5)
    add_text(sl, 0.6, 0.55, 4.75, 0.42, "GI262 DATA STRUCTURE  •  FINAL PROJECT", size=13, color=GOLD, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    add_text(sl, 0.6, 1.18, 5.7, 1.05, "แมวเหมียวหาบ้าน 2.0", size=44, color=GOLD, bold=True)
    add_text(sl, 0.6, 2.15, 5.6, 0.72, "CatMathHouse — หมู่บ้านเมเปิ้ลยามสนธยา\nเกม 2D Pixel RPG ที่ขับเคลื่อนด้วยโครงสร้างข้อมูลจริง", size=17, color=CREAM)

    # 4 Data Structure highlight pills
    pills = [("Queue", MINT), ("Dictionary", GOLD), ("Stack", SKY), ("HashSet", LILAC)]
    for i, (label, col) in enumerate(pills):
        px = 0.6 + i * 1.38
        add_rect(sl, px, 3.05, 1.28, 0.40, CARD_BG, col, border_pt=1.4)
        add_text(sl, px, 3.05, 1.28, 0.40, label, size=13.5, color=col, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # Team member editable box
    add_rect(sl, 0.6, 3.72, 5.55, 3.15, CARD_BG, BORDER_PLUM, border_pt=1.5)
    add_text(sl, 0.8, 3.85, 5.15, 0.36, "สมาชิกผู้จัดทำ (Section: [ใส่ Section])", size=15, color=GOLD, bold=True)
    add_bullets(sl, 0.8, 4.28, 5.15, 2.45, [
        ("1. ", GOLD, "[ชื่อ-นามสกุล คนที่ 1]  —  รหัส [XXXXXXXXXX]"),
        ("2. ", GOLD, "[ชื่อ-นามสกุล คนที่ 2]  —  รหัส [XXXXXXXXXX]"),
        ("3. ", GOLD, "[ชื่อ-นามสกุล คนที่ 3]  —  รหัส [XXXXXXXXXX]"),
        ("4. ", GOLD, "[ชื่อ-นามสกุล คนที่ 4]  —  รหัส [XXXXXXXXXX]"),
    ], size=14.5, space_after=10)

    # Right hero cover screenshot
    add_picture_fit(sl, s_menu, 6.4, 0.95, 6.45, 5.4, frame_color=BORDER_GOLD, pad=0.08)
    add_text(sl, 6.4, 6.45, 6.45, 0.36, "Unity 6 (6000.6.8f1)  •  รองรับทั้ง WebGL (itch.io) และ Windows (.exe)", size=13, color=MUTED, align=PP_ALIGN.CENTER)

    set_notes(sl,
        "【ผู้พูด: คนที่ 1 — ~20 วินาที】\n"
        "สวัสดีครับ/ค่ะ อาจารย์และเพื่อนๆ กลุ่มของพวกเราทำเกม 'แมวเหมียวหาบ้าน 2.0 (CatMathHouse)' "
        "เป็นเกม 2D Pixel RPG พัฒนาด้วย Unity 6 รองรับทั้งบนเว็บ (WebGL) และ Windows ครับ\n"
        "เป้าหมายของเกมคือใช้โครงสร้างข้อมูล 4 ชนิด ได้แก่ Queue, Dictionary, Stack และ HashSet มาขับเคลื่อนระบบการเล่นจริงทั้งหมดครับ"
    )

    # =========================================================================
    # SLIDE 2 — GAMEPLAY OVERVIEW
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "ภาพรวมเกม & ระบบความท้าทาย 2.0", "พาน้องส้มเก็บความทรงจำจากบ้าน 4 หลังก่อนฟ้ามืดสนิท — สุ่มบ้าน 3 หลังแรกและปิดท้ายด้วยบ้านหลักสีม่วงเสมอ", "คนที่ 1  (0:35)", 2)

    steps_data = [
        ("1. ตอบโจทย์คณิตจับเวลา", GOLD, "คุยกับคุณลุงฮูก [E] ตอบเลขให้ทัน 15 → 12 → 10 วิ ยิ่งตอบไวยิ่งได้คอมโบ"),
        ("2. ตีความปริศนาคำใบ้", SKY, "ตอบถูกจะได้คำใบ้ลักษณะบ้าน (ไม่บอกสี/ทิศตรงๆ) ให้สังเกตจากหมู่บ้านเอง"),
        ("3. ฝ่าวิญญาณพายุทำมินิเควส", LILAC, "สุ่ม 3 แบบ: เก็บกุญแจในเขตพายุ / ไล่จับปลาทูจอมซน / เปิดกล่องฟื้นหัวใจ"),
        ("4. เข้าบ้านครบ 4 หลัง รับแรงก์", MINT, "เดินอ้อมเขาวงกตด้วย Pathfinding [P]/[Space] จบเกมสรุปแรงก์ S / A / B / C"),
    ]
    for i, (t, col, desc) in enumerate(steps_data):
        cy = 1.42 + i * 1.14
        add_rect(sl, 0.55, cy, 5.75, 1.0, CARD_BG, BORDER_PLUM, border_pt=1.3)
        add_rect(sl, 0.55, cy, 0.1, 1.0, col, None, rounded=False)
        add_text(sl, 0.78, cy + 0.08, 5.35, 0.34, t, size=16.5, color=col, bold=True)
        add_text(sl, 0.78, cy + 0.43, 5.35, 0.52, desc, size=13.5, color=CREAM)

    # Bottom feature badges on left
    feats = [("หัวใจ 3 ดวง", CORAL), ("สกิล Dash [Shift]", MINT), ("ปรับเสียง BGM/SFX", GOLD)]
    for i, (fl, fc) in enumerate(feats):
        fx = 0.55 + i * 1.96
        add_rect(sl, fx, 6.12, 1.83, 0.56, CARD_ALT, fc, border_pt=1.4)
        add_text(sl, fx, 6.12, 1.83, 0.56, fl, size=13.5, color=fc, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # Right gameplay screenshot
    add_picture_fit(sl, s_question, 6.55, 1.42, 6.22, 4.85, frame_color=BORDER_GOLD, pad=0.07)
    add_text(sl, 6.55, 6.32, 6.22, 0.42, "ภาพหน้าจอจริง: HUD 3 การ์ดลอย + หัวใจ 3 ดวง + แถบจับเวลาตอบโจทย์ + ปรับเสียง", size=12.5, color=MUTED, align=PP_ALIGN.CENTER)

    set_notes(sl,
        "【ผู้พูด: คนที่ 1 — ~35 วินาที】\n"
        "รูปแบบการเล่นในแต่ละด่านมี 4 ขั้นครับ:\n"
        "1. เดินไปกด E คุยคุณลุงฮูก ตอบโจทย์คณิตแบบจับเวลา (15→12→10 วินาที) ยิ่งตอบไวจะได้โบนัสคอมโบ\n"
        "2. ตอบถูกจะได้ปริศนาคำใบ้ลักษณะบ้านโดยไม่เฉลยชื่อสีหรือทิศตรงๆ\n"
        "3. ทำมินิเควสสุ่ม 3 แบบ พร้อมหลบวิญญาณพายุด้วยสกิล Dash [Shift]\n"
        "4. เดินไปเข้าประตูบ้านให้ถูกหลัง ครบ 4 หลังรับแรงก์ S ถึง C โดยผู้เล่นมีหัวใจ 3 ดวงครับ"
    )

    # =========================================================================
    # SLIDE 3 — CLASS DIAGRAM
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "Class Diagram — สถาปัตยกรรมระบบทั้งหมด", "โครงสร้างคลาส C# ใน Unity (ไฮไลต์สีเขียวคือคลาสที่มี Data Structure ทำงานจริง)", "ภาพรวมระบบ  (0:25)", 3)

    add_picture_fit(sl, s_diagram, 0.55, 1.32, 12.23, 5.10, frame_color=BORDER_GOLD, pad=0.06, frame_bg=RGBColor(255, 255, 255))

    # Legend strip
    legends = [
        (RGBColor(255, 222, 186), INK, "สีส้ม: Abstract Base Class (Identity)"),
        (RGBColor(212, 237, 218), INK, "สีเขียว: Data Structure Classes (Queue / Circular Queue / Dictionary / Stack / HashSet)"),
        (RGBColor(218, 232, 252), INK, "สีฟ้า: Game / UI / Audio / Effects"),
    ]
    xs = [0.55, 3.85, 9.75]
    ws = [3.15, 5.75, 3.03]
    for (bgc, txc, txt), lx, lw in zip(legends, xs, ws):
        add_rect(sl, lx, 6.52, lw, 0.42, bgc, BORDER_GOLD, border_pt=1.0)
        add_text(sl, lx, 6.52, lw, 0.42, txt, size=12.5, color=txc, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    set_notes(sl,
        "【ผู้พูด: คนที่ 1 — ~25 วินาที】\n"
        "นี่คือ Class Diagram ของระบบทั้งหมดครับ เราออกแบบให้โค้ดอ่านง่ายและแยกหน้าที่ชัดเจน:\n"
        "- สีส้มด้านบนคือคลาสแม่ Identity (Abstract) ที่ NPC, QuestObject และ House สืบทอดร่วมกัน\n"
        "- สีเขียวคือคลาสที่มีโครงสร้างข้อมูลขับเคลื่อนจริง ได้แก่ GameManager, PatrolHazard, House, Cat, MathQuestion และ SoundManager\n"
        "- ต่อไปเพื่อนๆ แต่ละคนจะเจาะลึกทีละโครงสร้างข้อมูลให้ฟังครับ"
    )

    # =========================================================================
    # SLIDE 4 — DATA STRUCTURE #1: QUEUE & CIRCULAR QUEUE (SPEAKER 1)
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "Data Structure #1: Queue & Circular Queue (FIFO)", "ใช้ Queue ขับเคลื่อนลำดับบ้าน, ลำดับภารกิจ, และเส้นทางลาดตระเวนของวิญญาณพายุ", "คนที่ 1  (0:45)", 4)

    # Analogy bar
    add_rect(sl, 0.55, 1.36, 12.23, 0.56, CARD_ALT, MINT, border_pt=1.5)
    add_text(sl, 0.72, 1.36, 11.9, 0.56, "เปรียบเทียบง่ายๆ:  Queue = \"ต่อแถวซื้อข้าว\" (เข้าก่อน ออกก่อน = FIFO)   |   Circular Queue = \"รถวิ่งวนวงเวียน\"", size=15.5, color=MINT, bold=True, valign=MSO_ANCHOR.MIDDLE)

    cards = [
        ("1. Queue<House> route", "GameManager.cs", GOLD, [
            ("สุ่มไม่ซ้ำ: ", GOLD, "สลับบ้านธรรมดา 3 หลังด้วย Fisher-Yates แล้ว Enqueue()"),
            ("ล็อคหลังสุดท้าย: ", GOLD, "Enqueue(mainHouse) ปิดท้ายคิวเสมอ"),
            ("ผลลัพธ์: ", MINT, "ทุกรอบเปลี่ยนลำดับบ้านใหม่ ไม่ซ้ำเดิม และจบที่บ้านสีม่วงแน่นอน"),
        ]),
        ("2. Queue<QuestStep>", "GameManager.cs", SKY, [
            ("คิว 3 ขั้นต่อด่าน: ", SKY, "คุยคุณลุงฮูก → มินิเควส → เข้าบ้าน"),
            ("โชว์สดบน HUD: ", SKY, "ผู้เล่นเห็นลำดับคิวบนมุมซ้ายบนตลอดเวลา"),
            ("Dequeue() ทีละขั้น: ", MINT, "ทำขั้นหน้าเสร็จจึงดึงออก เพื่อปลดล็อกขั้นถัดไป"),
        ]),
        ("3. Circular Queue<Vector2Int>", "PatrolHazard.cs", LILAC, [
            ("คุมวิญญาณพายุ: ", LILAC, "เก็บจุดลาดตระเวนรอบเขาวงกตเป็นคิว"),
            ("วนรอบต่อเนื่อง: ", LILAC, "Dequeue() จุดถัดไป แล้ว Enqueue() กลับท้ายคิวทันที"),
            ("เพิ่มความท้าทาย: ", MINT, "ด่าน 1 (1 ตัว) → ด่าน 2 (2 ตัว) → ด่าน 3–4 (3 ตัว)"),
        ]),
    ]
    for i, (ctitle, cfile, ccol, citems) in enumerate(cards):
        cx = 0.55 + i * 4.14
        add_rect(sl, cx, 2.12, 3.95, 3.22, CARD_BG, ccol, border_pt=1.5)
        add_text(sl, cx + 0.16, 2.22, 3.65, 0.38, ctitle, size=16.5, color=ccol, bold=True)
        add_text(sl, cx + 0.16, 2.58, 3.65, 0.28, cfile, size=12, color=MUTED, font_name=FONT_MONO)
        add_rect(sl, cx + 0.16, 2.90, 3.63, 0.02, BORDER_PLUM, None, rounded=False)
        add_bullets(sl, cx + 0.16, 3.00, 3.63, 2.25, citems, size=13.5, space_after=8)

    # Compact real code highlight
    add_rect(sl, 0.55, 5.54, 12.23, 1.32, CODE_BG, BORDER_GOLD, border_pt=1.3)
    add_text(sl, 0.75, 5.62, 11.8, 0.3, "ตัวอย่างโค้ดจริงใน PatrolHazard.cs (Circular Queue) และ GameManager.cs (Route Queue):", size=12.5, color=GOLD, bold=True)
    add_text(sl, 0.75, 5.92, 11.8, 0.88,
        "Vector2Int next = patrolQueue.Dequeue();   // ดึงจุดหมายหน้าแถวออกมาเดิน\n"
        "patrolQueue.Enqueue(next);                 // นำกลับไปต่อท้ายคิว เพื่อให้เดินวนเป็นวงกลมต่อเนื่อง!",
        size=13.5, color=MINT, font_name=FONT_MONO)

    set_notes(sl,
        "【ผู้พูด: คนที่ 1 — ~45 วินาที】\n"
        "ส่วนแรกคือ Queue ครับ ทำงานแบบเข้าก่อนออกก่อน (FIFO) เหมือนต่อแถวซื้อข้าว เราใช้ในเกมถึง 3 จุด:\n"
        "1. Queue<House> ใน GameManager: สลับบ้าน 3 หลังแรกแล้ว Enqueue ลงคิว ก่อนปิดท้ายด้วยบ้านหลักสีม่วง ทำให้ไม่สุ่มซ้ำเดิม\n"
        "2. Queue<QuestStep>: เก็บขั้นตอนในแต่ละด่าน คุยฮูก→มินิเควส→เข้าบ้าน โชว์สดบนจอ และ Dequeue ออกทีละขั้น\n"
        "3. Circular Queue ใน PatrolHazard: คุมวิญญาณพายุเดินวนรอบหมู่บ้าน พอถึงจุดหมายจะ Dequeue จุดถัดไปแล้ว Enqueue กลับท้ายคิว ทำให้เดินลาดตระเวนวนได้เรื่อยๆ ครับ"
    )

    # =========================================================================
    # SLIDE 5 — DATA STRUCTURE #2: DICTIONARY + OOP IDENTITY (SPEAKER 2)
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "Data Structure #2: Dictionary O(1) + มินิเควส & OOP Identity", "สุ่มปริศนาคำใบ้แทนการบอกชื่อบ้านตรงๆ พร้อมมินิเควสแอ็กชัน 3 แบบที่สืบทอดจากคลาสแม่เดียวกัน", "คนที่ 2  (1:00)", 5)

    add_rect(sl, 0.55, 1.36, 12.23, 0.54, CARD_ALT, GOLD, border_pt=1.5)
    add_text(sl, 0.72, 1.36, 11.9, 0.54, "เปรียบเทียบง่ายๆ:  Dictionary = \"สมุดพจนานุกรม\" — เปิด Key (ตัวบ้าน) เจอ Value (ชุดปริศนาคำใบ้) ทันทีใน O(1)", size=15.5, color=GOLD, bold=True, valign=MSO_ANCHOR.MIDDLE)

    # Left content cards
    add_rect(sl, 0.55, 2.08, 6.05, 2.38, CARD_BG, BORDER_GOLD, border_pt=1.4)
    add_text(sl, 0.75, 2.18, 5.65, 0.36, "Dictionary<House, string[]> clueBank", size=17, color=GOLD, bold=True)
    add_bullets(sl, 0.75, 2.58, 5.65, 1.80, [
        ("Key → Value: ", GOLD, "จับคู่บ้านแต่ละหลังกับปริศนาคำใบ้ 3 ประโยค (ไม่บอกสี/ทิศตรงๆ)"),
        ("ค้นหาทันที O(1): ", MINT, "ตอบถูกปุ๊บ ดึง clueBank[targetHouse] สุ่มคำใบ้โชว์บนแถบไม้"),
        ("แคชเสียงใน SoundManager: ", SKY, "ใช้ Dictionary<string, AudioClip> โหลดเสียงซ้ำได้ทันที"),
    ], size=14, space_after=7)

    add_rect(sl, 0.55, 4.62, 6.05, 2.24, CARD_BG, LILAC, border_pt=1.4)
    add_text(sl, 0.75, 4.72, 5.65, 0.36, "OOP Abstract Class: Identity + มินิเควสแอ็กชัน", size=17, color=LILAC, bold=True)
    add_bullets(sl, 0.75, 5.12, 5.65, 1.65, [
        ("Polymorphism: ", LILAC, "NPC, House, QuestObject สืบทอดจาก Identity → กด E เรียก Interact() ตัวเดียวจบ"),
        ("3 มินิเควสสุ่ม: ", GOLD, "กุญแจในเขตพายุ • ปลาทูจอมซน (เด้งหนีได้ 3 ครั้ง!) • กล่องปริศนา (+คำใบ้เสริม & ฟื้น +1 หัวใจ)"),
    ], size=14, space_after=8)

    # Right screenshot
    add_picture_fit(sl, s_miniquest, 6.82, 2.08, 5.96, 4.35, frame_color=BORDER_GOLD, pad=0.07)
    add_text(sl, 6.82, 6.48, 5.96, 0.38, "แผ่นไม้ปริศนาคำใบ้จาก Dictionary + กล่องปริศนาบนแมพ + ปุ่มนำทางฟรี", size=12.5, color=MUTED, align=PP_ALIGN.CENTER)

    set_notes(sl,
        "【ผู้พูด: คนที่ 2 — ~1 นาที】\n"
        "ต่อมาเป็นส่วนระบบปริศนาคำใบ้และมินิเควสครับ/ค่ะ\n"
        "เราใช้ Dictionary<House, string[]> ซึ่งทำงานเหมือนสมุดพจนานุกรม เอาตัวบ้านเป็น Key และเก็บคำใบ้ 3 ประโยคเป็น Value "
        "เวลาตอบโจทย์ถูก เกมจะดึงคำใบ้ของบ้านเป้าหมายได้ทันทีใน O(1) โดยไม่บอกสีหรือทิศตรงๆ เช่น 'กระท่อมไม้แสนอบอุ่น มีถังไม้ใบเล็กตั้งอยู่ข้างประตู' "
        "นอกจากนี้เรายังใช้ Dictionary เก็บแคชไฟล์เสียงใน SoundManager ด้วยครับ\n"
        "ส่วนระบบ Interaction เราให้ NPC, House และ QuestObject สืบทอดจากคลาสแม่ Identity เหมือนกัน ทำให้เวลากด E แมวเรียก Interact() ตัวเดียวทำงานได้ครบทุกอย่าง "
        "และมีมินิเควสสุ่ม 3 แบบ คือ เก็บกุญแจในเขตพายุ, ไล่จับปลาทูจอมซนที่กระโดดหนีได้ 3 ครั้ง, และกล่องปริศนาที่ให้ทั้งคำใบ้เสริมและฟื้นหัวใจ +1 ดวงครับ"
    )

    # =========================================================================
    # SLIDE 6 — DATA STRUCTURE #3: PATHFINDING IN HOUSE (STACK + BFS) (SPEAKER 3)
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "Data Structure #3: Pathfinding ใน House (BFS + Stack)", "หาเส้นทางสั้นที่สุดอ้อมเขาวงกต (พุ่มไม้/รั้ว/ต้นไม้) แล้วเก็บลง Stack เพื่อ Pop เดินทีละก้าว", "คนที่ 3  (1:00)", 6)

    add_rect(sl, 0.55, 1.36, 12.23, 0.54, CARD_ALT, SKY, border_pt=1.5)
    add_text(sl, 0.72, 1.36, 11.9, 0.54, "เปรียบเทียบง่ายๆ:  Stack = \"ตั้งจานซ้อนกัน\" (LIFO) — ย้อนรอยจากประตูกลับมาหาแมว ก้าวแรกจึงอยู่บนสุดพอดี!", size=15.5, color=SKY, bold=True, valign=MSO_ANCHOR.MIDDLE)

    # 3 steps on left
    psteps = [
        ("ขั้นที่ 1: BFS สำรวจเส้นทางอ้อมเขาวงกต", SKY, "House.FindPathFrom(start) ใช้ Queue + Dictionary กระจายหาช่องว่างหลบพุ่มไม้ รั้ว ต้นไม้ และตัวบ้าน"),
        ("ขั้นที่ 2: ย้อนรอยแล้ว Push() ลง Stack", GOLD, "ไล่ย้อนจาก 'ประตูบ้าน → ย้อนกลับมาหาแมว' วางลง Stack<Vector2Int> ก้าวที่ใกล้แมวสุดจึงอยู่บนสุด"),
        ("ขั้นที่ 3: Pop() เดินตาม + สกิล Dash [Shift]", MINT, "กด P โชว์จุดสีทอง (มินิเควสฟรี, บ้าน 2 ครั้ง) กด Space แมว Pop() เดินทีละก้าว • กด Shift พุ่ง 2 ช่องอมตะหลบวิญญาณ!"),
    ]
    for i, (pt, pc, pd) in enumerate(psteps):
        py = 2.08 + i * 1.18
        add_rect(sl, 0.55, py, 6.05, 1.06, CARD_BG, pc, border_pt=1.4)
        add_text(sl, 0.74, py + 0.08, 5.68, 0.34, pt, size=15.5, color=pc, bold=True)
        add_text(sl, 0.74, py + 0.43, 5.68, 0.58, pd, size=13.5, color=CREAM)

    # Mini code strip bottom-left
    add_rect(sl, 0.55, 5.66, 6.05, 1.18, CODE_BG, BORDER_PLUM, border_pt=1.3)
    add_text(sl, 0.72, 5.74, 5.72, 1.04,
        "// House.cs — ย้อนรอยเก็บลง Stack\n"
        "while (step != start) { path.Push(step); step = cameFrom[step]; }\n"
        "// Cat.cs — หยิบก้าวบนสุดออกมาเดิน\n"
        "Vector2Int nextCell = autoPath.Pop();",
        size=11.5, color=SKY, font_name=FONT_MONO)

    # Right maze screenshot
    add_picture_fit(sl, s_maze, 6.82, 2.08, 5.96, 4.35, frame_color=BORDER_GOLD, pad=0.07)
    add_text(sl, 6.82, 6.48, 5.96, 0.38, "ภาพจริงด่าน 4: จุดสีทอง (Stack 10 ก้าว) ซิกแซกอ้อมเขาวงกตท่ามกลางวิญญาณพายุ 3 ตัว", size=12.5, color=MUTED, align=PP_ALIGN.CENTER)

    set_notes(sl,
        "【ผู้พูด: คนที่ 3 — ~1 นาที】\n"
        "ส่วนของผม/หนูคือระบบ Pathfinding ในคลาส House ตามคำแนะนำของอาจารย์ครับ\n"
        "เราจัดหมู่บ้านเป็นกึ่งเขาวงกตมีพุ่มไม้และรั้ว เพื่อให้เห็นการหาทางอ้อมสิ่งกีดขวางชัดเจนครับ การทำงานมี 3 ขั้น:\n"
        "1. เมธอด House.FindPathFrom() ใช้ BFS สำรวจช่องที่เดินได้จนถึงหน้าประตูบ้าน\n"
        "2. พอเจอปลายทาง เราไล่ย้อนจากประตูบ้านกลับมาหาแมวแล้ว Push() พิกัดลงใน Stack<Vector2Int> เหมือนตั้งจานซ้อนกันครับ\n"
        "3. ข้อดีของ Stack (LIFO) คือก้าวแรกที่ใกล้แมวที่สุดจะอยู่บนสุดพอดี ดังนั้นพอกด P โชว์เส้นทางสีทอง แล้วกด Space แมวแค่ Pop() ช่องบนสุดออกมาเดินทีละก้าวได้เลยครับ "
        "และเรายังเพิ่มสกิล Dash [Shift] ใน Cat.cs ให้พุ่ง 2 ช่องพร้อมอมตะชั่วคราวไว้หลบวิญญาณพายุและพุ่งจับปลาทูด้วยครับ"
    )

    # =========================================================================
    # SLIDE 7 — HASHSET + PROBLEMS & SOLUTIONS (SPEAKER 4)
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_header(sl, "Data Structure #4: HashSet + ปัญหาที่เจอ & วิธีแก้ไข", "ป้องกันตัวเลือกโจทย์เลขซ้ำใน O(1) พร้อมสรุปปัญหาเชิงเทคนิคสำคัญที่พบและแนวทางแก้ไขจริง", "คนที่ 4  (1:00)", 7)

    # Top HashSet + Timer banner
    add_rect(sl, 0.55, 1.36, 12.23, 0.96, CARD_ALT, LILAC, border_pt=1.5)
    add_text(sl, 0.78, 1.44, 11.8, 0.34, "HashSet<int> ใน MathQuestion.cs  =  \"กล่องห้ามของซ้ำ\"  (ตรวจสอบซ้ำ O(1))", size=16.5, color=LILAC, bold=True)
    add_text(sl, 0.78, 1.82, 11.8, 0.42, "สุ่มโจทย์ 4 ระดับ (บวก/ลบ → คูณ → หาร → ผสม) ใช้ HashSet การันตีว่าตัวเลือก 4 ข้อไม่ซ้ำกัน • จับเวลา 15→12→10 วิ + คอมโบ + แรงก์ S–C", size=14, color=CREAM)

    # 3 Problem -> Solution cards
    probs = [
        ("ปัญหา 1: ภาษาไทย & WebGL", CORAL, MINT,
         "• วรรณยุกต์ไทยหายใน TextMeshPro (เช่น 'ที่' → 'ที')\n• ฟอนต์ Windows (DynamicOS) ไม่แสดงผลบนเบราว์เซอร์ WebGL",
         "• เขียน FixThai() ยกวรรณยุกต์ด้วย <voffset>\n• ฝัง ThaiFont.ttf และ Pre-bake อักษรไทยลง Atlas ล่วงหน้า + แพตช์จอ WebGL 16:9"),
        ("ปัญหา 2: สุ่มบ้านซ้ำ & ความยุติธรรม", CORAL, MINT,
         "• ตอนเปิดเกมใหม่ WebGL สุ่มได้ลำดับบ้านเดิมซ้ำ\n• ศัตรูอาจชนผู้เล่นตอนกำลังอ่านโจทย์ / มินิเควสอาจเกิดติดหิน",
         "• สุ่ม seed ด้วย Guid + กันบ้านแรกซ้ำรอบก่อน\n• หยุดวิญญาณพายุทันทีเมื่อเปิด Dialog และรัน FindPath() เช็คก่อนสปอว์นทุกครั้ง"),
        ("ปัญหา 3: คุมคุณภาพโค้ด & งานภาพ", CORAL, MINT,
         "• ต้องมั่นใจว่าโจทย์เลขไม่ติดลบ และทุกระบบไม่พังตอนส่งงาน\n• ปกเกมเดิมและ UI กล่องเรียบดูเป็นภาพ AI มากเกินไป",
         "• ทำบอท TestMath (8,000 ข้อ PASS) + AutoPlay (เล่นจบ PASS) + ตรวจ WebGL 0 errors\n• สร้าง Live Pixel Diorama + ชุด 9-Slice RPG UI ด้วยมือใหม่ทั้งหมด"),
    ]
    for i, (ptitle, pcol, scol, ptext, stext) in enumerate(probs):
        px = 0.55 + i * 4.14
        add_rect(sl, px, 2.52, 3.95, 4.35, CARD_BG, BORDER_PLUM, border_pt=1.4)
        add_text(sl, px + 0.16, 2.62, 3.63, 0.36, ptitle, size=15.5, color=GOLD, bold=True)
        add_rect(sl, px + 0.16, 3.02, 3.63, 0.02, BORDER_PLUM, None, rounded=False)

        add_text(sl, px + 0.16, 3.10, 3.63, 0.28, "ปัญหาที่พบ:", size=13, color=pcol, bold=True)
        add_text(sl, px + 0.16, 3.38, 3.63, 1.38, ptext, size=13, color=CREAM)

        add_rect(sl, px + 0.16, 4.82, 3.63, 0.02, BORDER_PLUM, None, rounded=False)
        add_text(sl, px + 0.16, 4.90, 3.63, 0.28, "วิธีแก้ไข:", size=13, color=scol, bold=True)
        add_text(sl, px + 0.16, 5.18, 3.63, 1.55, stext, size=13, color=CREAM)

    set_notes(sl,
        "【ผู้พูด: คนที่ 4 — ~1 นาที】\n"
        "สุดท้ายคือส่วนโจทย์คณิตและปัญหาที่เราเจอระหว่างพัฒนาครับ/ค่ะ\n"
        "ใน MathQuestion เราใช้ HashSet<int> ซึ่งเหมือนกล่องห้ามของซ้ำ มาเช็คตัวเลือกทั้ง 4 ข้อไม่ให้สุ่มได้เลขซ้ำกัน พร้อมเพิ่มจับเวลาถอยหลังและระบบแรงก์ S ถึง C\n"
        "ส่วนปัญหาหลักที่เจอและแก้ไขมี 3 เรื่องครับ:\n"
        "1. วรรณยุกต์ไทยหายและภาษาไทยไม่ขึ้นบน WebGL → เราเขียน FixThai() ยกวรรณยุกต์ และฝังไฟล์ฟอนต์ .ttf Pre-bake ลงโปรเจกต์แทนฟอนต์ Windows\n"
        "2. การสุ่มบ้านซ้ำและศัตรูชนตอนอ่านโจทย์ → เราสุ่ม seed จาก Guid, ให้วิญญาณพายุหยุดรออัตโนมัติตอนเปิดกล่องคุย และใช้ Pathfinding เช็คก่อนวางของมินิเควสทุกครั้ง\n"
        "3. การเช็คบั๊กและงานภาพ → เราทำบอท TestMath เช็คโจทย์ 8,000 ข้อ และ AutoPlay เล่นจบจริง พร้อมสร้างปกและ UI พิกเซล 9-slice ใหม่ให้กลมกลืนทั้งเกมครับ"
    )

    # =========================================================================
    # SLIDE 8 — CLOSING & LIVE DEMO
    # =========================================================================
    sl = prs.slides.add_slide(blank)
    set_bg(sl)
    add_rect(sl, 0, 0, 13.333, 0.1, BORDER_GOLD, None, rounded=False)
    add_rect(sl, 0, 7.4, 13.333, 0.1, BORDER_GOLD, None, rounded=False)

    add_picture_fit(sl, s_win, 0.6, 1.05, 6.25, 5.15, frame_color=BORDER_GOLD, pad=0.08)
    add_text(sl, 0.6, 6.32, 6.25, 0.36, "ฉากชนะพร้อมสรุปแรงก์ S / คะแนน / โบนัสหัวใจ และบันทึกสถิติในเครื่อง", size=12.5, color=MUTED, align=PP_ALIGN.CENTER)

    add_text(sl, 7.15, 0.95, 5.6, 0.85, "ขอบคุณครับ / ค่ะ", size=42, color=GOLD, bold=True)
    add_text(sl, 7.15, 1.82, 5.6, 0.45, "พร้อมเปิด Demo เล่นสด & ตอบคำถามครับ!", size=20, color=MINT, bold=True)

    add_rect(sl, 7.15, 2.52, 5.6, 2.55, CARD_BG, BORDER_GOLD, border_pt=1.5)
    add_text(sl, 7.38, 2.66, 5.15, 0.36, "สรุปผลงานที่ส่งมอบครบตามเกณฑ์ GI262", size=15.5, color=GOLD, bold=True)
    add_bullets(sl, 7.38, 3.08, 5.15, 1.9, [
        ("✓ 4 Data Structures: ", MINT, "Queue (+Circular), Dictionary, Stack (+BFS), HashSet"),
        ("✓ Build ครบ 2 แพลตฟอร์ม: ", SKY, "WebGL 16:9 (itch.io) & Windows (.exe)"),
        ("✓ QA 100%: ", GOLD, "TestMath 8,000 ข้อ PASS • AutoPlay PASS • WebGL 0 errors"),
        ("✓ Class Diagram & Docs: ", LILAC, "อัปเดตตรงโค้ดจริงพร้อมคู่มือและคลิปเดโม"),
    ], size=13.5, space_after=7)

    add_rect(sl, 7.15, 5.26, 5.6, 1.38, CODE_BG, BORDER_PLUM, border_pt=1.3)
    add_bullets(sl, 7.35, 5.38, 5.2, 1.18, [
        ("GitHub: ", GOLD, "https://github.com/SinghGunz/CatMathHouse"),
        ("itch.io: ", SKY, "[วางลิงก์หน้าเกม itch.io ที่นี่]"),
        ("YouTube: ", CORAL, "[วางลิงก์คลิปเดโม 1–3 นาที ที่นี่]"),
    ], size=13, space_after=6)

    add_text(sl, 11.7, 7.04, 1.08, 0.3, "8 / 8", size=11.5, color=GOLD, bold=True, align=PP_ALIGN.RIGHT)

    set_notes(sl,
        "【ทั้งกลุ่ม — ~20 วินาที】\n"
        "ทั้งหมดนี้คือโครงสร้างและผลงานของเกม 'แมวเหมียวหาบ้าน 2.0' ครับ/ค่ะ "
        "ตอนนี้พวกเราพร้อมเปิด Demo ตัวเกมจริงบน WebGL ให้อาจารย์และเพื่อนๆ ชม และยินดีตอบทุกคำถามครับ ขอบคุณครับ/ค่ะ!"
    )

    os.makedirs(os.path.dirname(out_pptx), exist_ok=True)
    prs.save(out_pptx)
    print(f"Saved 8-slide presentation -> {out_pptx}")


if __name__ == "__main__":
    build_deck(sys.argv[1], sys.argv[2])
