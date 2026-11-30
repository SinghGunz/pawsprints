# ส่งต่องาน pawsprints 2.0

เปิดหน้านี้จาก GitHub หรือเปิดจากโฟลเดอร์ `Docs` หลังแตก ZIP ของโปรเจกต์

## เปิดเกมและแก้โปรเจกต์

- **เล่นบน Windows** แตก [Build_Windows.zip](../Build_Windows.zip) แล้วเปิด `pawsprints.exe` หรือเปิด `Build/pawsprints.exe` ในโฟลเดอร์โปรเจกต์หลังแตก ZIP
- **เล่นบนเว็บ** กด **Run game** บนหน้า [pawsprints บน itch.io](https://singhgunz.itch.io/pawsprints) ไฟล์ที่ใช้ลงเว็บคือ [Build_WebGL.zip](../Build_WebGL.zip)
- **แก้เกม** เปิด Unity Hub เลือก **Add project from disk** แล้วเลือกโฟลเดอร์ `CatMathHouse` ด้วย Unity **6000.6.8f1** เปิดฉาก `Assets/Scenes/Menu.unity` แล้วกด Play โค้ดเกมอยู่ใน `Assets/Scripts` ภายในโปรเจกต์ Unity
- **สร้างตัวเกมจากโค้ดที่แก้** ใช้ **CatMath > Build Windows** หรือ **CatMath > Build WebGL** ไฟล์ใหม่ออกที่โฟลเดอร์ `Build` หรือ `Build_WebGL` ตามลำดับ ก่อนส่งให้ทีมให้เปิดเกมจากผล build และจัด ZIP จากโฟลเดอร์ที่สร้างใหม่ สำหรับ WebGL ให้ `index.html` อยู่ระดับแรกใน ZIP
- **ส่งโค้ดกลับมารวม** ถ้ามีสิทธิ์เขียนใน repo ให้สร้าง branch จาก `main` แล้วเปิด Pull Request ถ้ายังไม่มีสิทธิ์ ให้ Fork แล้วเปิด Pull Request กลับมายังโปรเจกต์ [GitHub](https://github.com/SinghGunz/CatMathHouse)

## ไฟล์สำหรับพรีเซนต์และส่งงาน

| ไฟล์ | ใช้ทำอะไร |
| --- | --- |
| [สไลด์ PowerPoint 10 หน้า](pawsprints_Code_Presentation.pptx) | ฉบับล่าสุดสำหรับเปิดแก้หรือพรีเซนต์ มีโน้ตพูดภาษาไทยและภาพแคปโค้ดจริงจาก Notepad++ |
| [ZIP ภาพโค้ดและภาพจากเกม](pawsprints_Code_Crops.zip) | ภาพตัดแล้วสำหรับนำไปใช้ในสไลด์ คลิป หรือเอกสารของทีม |
| [Class Diagram (.drawio)](ClassDiagram.drawio) และ [ภาพ Class Diagram](ClassDiagram.png) | ใช้แก้แผนภาพหรือแนบในงานส่ง |
| [ภาพหน้าจอเกม](itch_screens/) | ภาพเต็ม 5 ภาพสำหรับหน้าเกมหรือสไลด์ |
| [คู่มือพูด](Presentation_Guide.md) และ [สคริปต์คลิปเดโม](Video_Demo_Script.md) | แบ่งส่วนพูดและเตรียมอัดคลิปเดโม 1–3 นาที |
| [เทมเพลตหน้า itch.io](ItchIO_Page.md) | ใช้เติมรายละเอียดงานส่งและตรวจรายการก่อนส่ง |

## รายการที่ทีมต้องเติมบน itch.io

หน้าเกมมี WebGL, ZIP สำหรับ Windows, Class Diagram, ภาพเกม 5 ภาพ, คำอธิบาย Data Structure และลิงก์ GitHub แล้ว

- เติมชื่อ–นามสกุล รหัสนักศึกษา และ Section ของสมาชิกทุกคนตามเกณฑ์วิชา โดยให้สมาชิกยืนยันข้อมูลก่อนลงบนหน้าสาธารณะ
- อัดคลิปเดโม **1–3 นาที** ให้เห็นเกมจริงและจังหวะที่ Data Structure ทำงาน ลง YouTube แล้วใส่ลิงก์บนหน้าเกม
- ให้เจ้าของบัญชี itch.io หรือสมาชิกที่มีสิทธิ์แก้หน้าเกมตรวจสองรายการนี้ก่อนส่งตามช่องทางของวิชา

## เกมรุ่นเก่า

- [รุ่นแรกสุดใน Git](https://github.com/SinghGunz/CatMathHouse/archive/186b6396933b7a169e48ba9be3a7664806826452.zip) เปิด `Build/CatMathHouse.exe` มีสถิติเวลาเล่นจบเร็วที่สุด ใช้ Queue เก็บลำดับบ้านและ HashSet กันคำตอบซ้ำ รุ่นนี้ตอบผิดหรือเข้าผิดบ้านแล้วเริ่มใหม่
- [pawsprints v1 Cozy Maple Village](https://github.com/SinghGunz/CatMathHouse/archive/d563052fbf14609587b8dcc12261bf79ab8cf4fb.zip) เปิด `Build/pawsprints.exe` มีหัวใจ 2 ดวง มินิเควส คำใบ้ และ BFS + Stack
