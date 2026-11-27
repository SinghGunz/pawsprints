# แมวเหมียวหาบ้าน (CatMathHouse)

เกม 2D Pixel Art มุมมอง Top-down วิชา **GI262 Data Structure** (Unity `6000.6.8f1`)

## โฟลเดอร์สำคัญ
| โฟลเดอร์ | รายละเอียด |
|---|---|
| `CatMathHouse/` | **โปรเจกต์ Unity หลัก** (`Menu.unity`, `Game.unity`, โค้ด C#, Sprites, เสียง, ฟอนต์ไทยฝังสำหรับ WebGL) |
| `Build/` & `Build_Windows.zip` | ตัวเกม Windows x64 (`CatMathHouse.exe`) |
| `Build_WebGL/` & `Build_WebGL.zip` | ตัวเกม WebGL สำหรับอัปโหลดเล่นบนเว็บ **itch.io** ทันที |
| `Docs/` | `ClassDiagram.drawio`, `ClassDiagram.png`, ภาพหน้าจอ (`itch_screens/`, `screens/`), คู่มือพรีเซนต์ 4 คน (`Presentation_Guide.md`), เทมเพลตหน้า itch.io (`ItchIO_Page.md`), สคริปต์คลิปเดโม (`Video_Demo_Script.md`) |
| `tools/` | สคริปต์ Python สร้างภาพ pixel art (`make_sprites.py`), เสียง (`make_sounds.py`), และ Class Diagram (`make_diagram.py`) |

## วิธีเล่น
เปิดเกมมาเจอ **หน้าเมนูหลัก**: เริ่มเล่น / วิธีเล่น / ออกจากเกม

- **WASD / ลูกศร** — เดินทีละช่อง
- **E** — คุยกับคุณนกฮูก / เก็บของมินิเควส / เข้าบ้าน (ยืนหน้าประตู)
- **1-4** หรือคลิก — เลือกคำตอบคณิตศาสตร์
- **P** หรือคลิกปุ่มนำทาง — เปิดระบบ **Pathfinding (`Stack`)** แสดงเส้นทางสีทอง
- **Space** — ให้แมวเดินอัตโนมัติตามเส้นทาง (`Pop` ออกจาก `Stack` ทีละก้าว)
- **Enter** — ไปต่อ / เริ่มใหม่
- **Esc** — กลับเมนูหลัก

### กติกาใหม่
- ทุกด่านเป็นคิวภารกิจ 3 ขั้น: **1. คุยคุณนกฮูกตอบโจทย์เลข (ได้คำใบ้ลักษณะบ้าน)** → **2. ทำมินิเควสสุ่มบนแมพ (เก็บกุญแจ / ปลาทู / เปิดกล่องคำใบ้เสริม)** → **3. เดินไปเข้าบ้านตามคำใบ้**
- บ้าน 3 หลังแรกสุ่มลำดับไม่ซ้ำเดิม และ **บ้านหลังที่ 4 ถูกล็อคเป็นบ้านหลักสีม่วงเสมอ**
- มี **หัวใจ 2 ดวง** ตอบผิดหรือเข้าผิดบ้านลด 1 ดวง หัวใจหมดค่อย Game Over เริ่มสุ่มใหม่
- ปุ่มนำทาง **`[P]`**: นำทางไปจุดมินิเควส **ฟรีทุกด่าน**, นำทางไปบ้านใช้เข็มทิศได้ **2 ครั้งต่อเกม**

## Data Structures ที่ขับเคลื่อนระบบจริง
1. **`Queue<House>` & `Queue<QuestStep>` (`GameManager.cs`)** — FIFO ลำดับบ้าน 3 หลังสุ่ม + บ้านสีม่วงท้ายคิว (ไม่ซ้ำเดิม) และคิวภารกิจ 3 ขั้นในแต่ละด่าน (แสดงสดบน HUD)
2. **`Dictionary<House, string[]>` (`GameManager.cs`)** — คลังคำใบ้ 3 ประโยคต่อบ้าน ค้นหา $O(1)$ เพื่อสุ่มคำใบ้แทนการบอกชื่อบ้านตรงๆ (และ `Dictionary<string, AudioClip>` cache เสียงใน `SoundManager.cs`)
3. **`Stack<Vector2Int>` + BFS Pathfinding (`House.cs`, `Cat.cs`)** — `House.FindPathFrom(start)` หาทางสั้นสุดหลบสิ่งกีดขวางแล้วไล่ย้อนปลายทาง→ต้นทาง `Push()` ลง `Stack` เพื่อให้ `Cat` เรียก `Pop()` เดินทีละก้าวได้อย่างถูกต้อง
4. **`HashSet<int>` (`MathQuestion.cs`)** — ป้องกันตัวเลือกคำตอบคณิตศาสตร์ 4 ข้อซ้ำกันในเวลา $O(1)$

## คลาสหลัก (`CatMathHouse/Assets/Scripts`)
| คลาส | หน้าที่ |
|---|---|
| `Identity` (abstract) | คลาสแม่ของวัตถุที่แมวกด `E` โต้ตอบได้ มี `Interact(GameManager)` |
| `House` : Identity | บ้าน 1 หลัง + ระบบ **Pathfinding (`FindPathFrom` / `FindPath` คืน `Stack<Vector2Int>`)** |
| `NPC` : Identity | คุณนกฮูก ถามโจทย์คณิตศาสตร์และให้คำใบ้บ้าน |
| `QuestObject` : Identity | วัตถุมินิเควสสุ่ม 3 แบบ (`Key`, `Fish`, `ClueBox`) |
| `Cat` | เดินทีละช่อง, กด `E` โต้ตอบ, และ `FollowPath(Stack)` เดินตามเส้นทางด้วยการ `Pop()` |
| `GameManager` | คุมเกมทั้งหมด, `Queue<House>`, `Queue<QuestStep>`, `Dictionary` คำใบ้, หัวใจ 2 ดวง, เข็มทิศนำทาง |
| `MathQuestion` | สุ่มโจทย์ 4 ระดับ + ตัวเลือก 4 ข้อไม่ซ้ำ (`HashSet<int>`) |
| `UIManager` | HUD (ด่าน, หัวใจ 2 ดวง, คิวภารกิจ, คำใบ้, ปุ่มนำทาง/Stack, เวลา), กล่องคุย, `FixThai()` |
| `MainMenu` | เมนูหลัก + วิธีเล่น + สถิติเวลาเร็วที่สุด (`PlayerPrefs`) |
| `Effects`, `Particle`, `SoundManager`, `Fader`, `UIPop`, `ButtonBounce`, `Bob`, `Butterfly`, `Chimney` | เอฟเฟกต์ เสียง เปลี่ยนฉาก และแอนิเมชันประกอบ |

## เปิดใน Unity & เมนูเครื่องมือ
- เปิด `CatMathHouse` ใน Unity `6000.6.8f1`
- สร้างฉากใหม่: **CatMath > Build Scene**
- ทดสอบโจทย์ 8,000 ข้อ: **CatMath > Test Math Questions**
- Build Windows: **CatMath > Build Windows**
- Build WebGL: **CatMath > Build WebGL**
- ทดสอบบอทครบทุกฟีเจอร์: `Build/CatMathHouse.exe -autoplay Docs/screens`
