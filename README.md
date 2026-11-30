# pawsprints 2.0 (HD-2D Twilight Edition)

เกม 2D HD-2D Twilight Pixel Art มุมมอง Top-down วิชา **GI262 Data Structure** (Unity `6000.6.8f1`)

## เริ่มทำงานต่อ

- [คู่มือส่งต่องานให้ทีม](Docs/TEAM_HANDOFF.md) รวมวิธีเปิดโปรเจกต์ ไฟล์ส่งงาน และรายการที่ทีมต้องเติม
- [เล่นบน itch.io](https://singhgunz.itch.io/pawsprints) หรือ [ดาวน์โหลดตัวเกม Windows](Build_Windows.zip)
- [สไลด์พร้อมโน้ตพูดและภาพแคปจาก Notepad++](Docs/pawsprints_Code_Presentation.pptx) และ [ZIP ภาพโค้ดกับภาพเกม](Docs/pawsprints_Code_Crops.zip)

## โฟลเดอร์สำคัญ
| โฟลเดอร์ | รายละเอียด |
|---|---|
| `CatMathHouse/` | **โปรเจกต์ Unity หลัก** (`Menu.unity`, `Game.unity`, โค้ด C#, HD-2D Twilight Sprites, เสียง, ฟอนต์ไทยฝังสำหรับ WebGL) |
| `Build/` & `Build_Windows.zip` | ตัวเกม Windows x64 (`pawsprints.exe`) |
| `Build_WebGL/` & `Build_WebGL.zip` | ตัวเกม WebGL 16:9 สำหรับอัปโหลดเล่นบนเว็บ **itch.io** ทันที |
| `Docs/` | `ClassDiagram.drawio`, `ClassDiagram.png`, ภาพหน้าจอ (`itch_screens/`), คู่มือพรีเซนต์ 4 คน (`Presentation_Guide.md`), เทมเพลตหน้า itch.io (`ItchIO_Page.md`), สคริปต์คลิปเดโม (`Video_Demo_Script.md`) |
| `tools/` | สคริปต์ Python แยกภาพ pixel art (`process_art.py`), สร้างเสียง (`make_sounds.py`), แพตช์ WebGL (`patch_webgl.py`), และ Class Diagram (`make_diagram.py`) |

### รุ่นสำหรับเทียบหรืออัดคลิป

- [รุ่นแรกสุดที่บันทึกใน Git](https://github.com/SinghGunz/CatMathHouse/archive/186b6396933b7a169e48ba9be3a7664806826452.zip) มีสถิติเวลาที่ดีที่สุดและแพ้ทันทีเมื่อตอบผิดหรือเข้าผิดบ้าน
- [pawsprints v1 Cozy Maple Village](https://github.com/SinghGunz/CatMathHouse/archive/d563052fbf14609587b8dcc12261bf79ab8cf4fb.zip) มีหัวใจ 2 ดวงและไฟล์ `Build/pawsprints.exe` สำหรับอัดคลิป

## วิธีเล่น
เปิดเกมมาเจอ **หน้าเมนูหลัก HD-2D Twilight**: เริ่มออกเดินทาง / วิธีเล่น / ตั้งค่าเสียง / ออกจากเกม (พร้อมป้ายแสดงแรงก์และคะแนนสูงสุด)

- **WASD / ลูกศร** — เดินทีละช่อง
- **Shift** — **พุ่งตัว (Dash)** เร็ว 2 ช่อง + อมตะชั่วคราว (`0.38s`) หลบวิญญาณพายุ & พุ่งจับปลาทู!
- **E** — คุยกับคุณลุงฮูก / เก็บของมินิเควส / เข้าบ้าน (ยืนหน้าประตู)
- **1-4** หรือคลิก — เลือกคำตอบคณิตศาสตร์ให้ทันเวลา
- **P** หรือคลิกปุ่มนำทาง — เปิดระบบ **Pathfinding (`Stack`)** แสดงเส้นทางสีทองอ้อมเขาวงกต
- **Space** — ให้แมวเดินอัตโนมัติตามเส้นทาง (`Pop` ออกจาก `Stack` ทีละก้าว)
- **M** หรือปุ่มเสียง — ปิดเสียง / เปิดแผงปรับระดับเสียง BGM & SFX
- **Enter** — ไปต่อ / เริ่มใหม่
- **Esc** — ปิดหน้าต่าง / กลับเมนูหลัก

### กติกาและระบบความท้าทาย 2.0
- ทุกด่านเป็นคิวภารกิจ 3 ขั้น: **1. คุยคุณลุงฮูกตอบโจทย์เลขจับเวลา (`15 → 12 → 10 วิ`)** → **2. ทำมินิเควสสุ่ม (กุญแจในเขตพายุ / ปลาทูจอมซนเด้งหนีได้ 3 ครั้ง / กล่องปริศนาฟื้นหัวใจ +1 หรือ +300 คะแนน)** → **3. เดินไปเข้าบ้านตามปริศนาคำใบ้**
- บ้าน 3 หลังแรกสุ่มลำดับไม่ซ้ำเดิม และ **บ้านหลังที่ 4 ถูกล็อคเป็นบ้านหลักสีม่วงเสมอ**
- **วิญญาณพายุลาดตระเวน (`Circular Queue`)** เพิ่มความท้าทายตามด่าน (`1 → 2 → 3 ตัว`) และหยุดรอให้อัตโนมัติตอนอ่านบทสนทนาหรือตอบโจทย์
- มี **หัวใจ 3 ดวง** ตอบผิด หมดเวลา เข้าผิดบ้าน หรือโดนวิญญาณพายุชน ลด 1 ดวง หัวใจหมดค่อย Game Over เริ่มสุ่มใหม่
- จบครบ 4 หลังสรุป **คะแนน, คอมโบ และแรงก์ `S / A / B / C`** บันทึกลง `PlayerPrefs`

## Data Structures ที่ขับเคลื่อนระบบจริง
1. **`Queue<House>`, `Queue<QuestStep>` & Circular `Queue<Vector2Int>` (`GameManager.cs`, `PatrolHazard.cs`)** — FIFO ลำดับบ้าน 3 หลังสุ่ม + บ้านสีม่วงท้ายคิว, คิวภารกิจ 3 ขั้นบน HUD, และคิววงกลมคุมเส้นทางลาดตระเวนของวิญญาณพายุ
2. **`Dictionary<House, string[]>` (`GameManager.cs`)** — คลังปริศนาคำใบ้ 3 ประโยคต่อบ้าน ค้นหา $O(1)$ (และ `Dictionary<string, AudioClip>` cache เสียงใน `SoundManager.cs`)
3. **`Stack<Vector2Int>` + BFS Pathfinding (`House.cs`, `Cat.cs`)** — `House.FindPathFrom(start)` หาทางสั้นสุดหลบพุ่มไม้ รั้ว ต้นไม้ และตัวบ้าน แล้วไล่ย้อน `Push()` ลง `Stack` เพื่อให้ `Cat` เรียก `Pop()` เดินทีละก้าวได้อย่างแม่นยำ
4. **`HashSet<int>` (`MathQuestion.cs`)** — ป้องกันตัวเลือกคำตอบคณิตศาสตร์ 4 ข้อซ้ำกันในเวลา $O(1)$

## คลาสหลัก (`CatMathHouse/Assets/Scripts`)
| คลาส | หน้าที่ |
|---|---|
| `Identity` (abstract) | คลาสแม่ของวัตถุที่แมวกด `E` โต้ตอบได้ มี `Interact(GameManager)` |
| `House` : Identity | บ้าน 1 หลัง + ระบบ **Pathfinding (`FindPathFrom` / `FindPath` คืน `Stack<Vector2Int>`)** |
| `NPC` : Identity | คุณลุงฮูก ถามโจทย์คณิตศาสตร์จับเวลาและให้ปริศนาคำใบ้บ้าน |
| `QuestObject` : Identity | วัตถุมินิเควสสุ่ม 3 แบบ (`Key`, `Fish` เด้งหนีได้ 3 ครั้ง, `ClueBox` ฟื้นพลัง) |
| `PatrolHazard` | วิญญาณพายุลาดตระเวนด้วย **Circular `Queue<Vector2Int>`** |
| `Cat` | เดินทีละช่อง, สกิล **Dash `[Shift]`** + i-frames, กด `E` โต้ตอบ, และ `FollowPath(Stack)` |
| `GameManager` | คุมเกมทั้งหมด, `Queue`, `Dictionary`, `Stack`, จับเวลา, คะแนน/คอมโบ/แรงก์ `S-C`, หัวใจ 3 ดวง |
| `MathQuestion` | สุ่มโจทย์ 4 ระดับ + ตัวเลือก 4 ข้อไม่ซ้ำ (`HashSet<int>`) |
| `UIManager` & `AudioPanel` | HUD สนธยา (หัวใจ 3 ดวง, คิว, คำใบ้, คะแนน, Dash, Stack), แถบจับเวลาตอบโจทย์, แผงปรับเสียง, `FixThai()` |
| `MainMenu` | เมนูหลัก + วิธีเล่น + ป้ายสถิติแรงก์ & คะแนนสูงสุด (`PlayerPrefs`) |
| `Effects`, `Particle`, `SoundManager`, `Fader`, `UIPop`, `ButtonBounce`, `Bob`, `Butterfly`, `Chimney` | เอฟเฟกต์ เสียง เปลี่ยนฉาก หิ่งห้อยแสงทอง และแอนิเมชันประกอบ |

## เปิดใน Unity & เมนูเครื่องมือ
- เปิด `CatMathHouse` ใน Unity `6000.6.8f1`
- สร้างฉากใหม่: **CatMath > Build Scene**
- ทดสอบโจทย์ 8,000 ข้อ: **CatMath > Test Math Questions**
- Build Windows: **CatMath > Build Windows**
- Build WebGL: **CatMath > Build WebGL**
- ทดสอบบอทครบทุกฟีเจอร์: `Build/pawsprints.exe -autoplay Docs/screens`
