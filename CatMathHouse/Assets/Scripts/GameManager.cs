using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { Story, FindNpc, Question, MiniQuest, GoToHouse, GameOver, Win }
public enum QuestStep { TalkNpc, DoMiniQuest, EnterHouse }

public class GameManager : MonoBehaviour
{
    [Header("Objects in scene")]
    public Cat cat;
    public NPC npc;
    public QuestObject questObject;
    public UIManager ui;
    public Transform catStart;
    public House[] normalHouses;   // บ้าน 3 หลังที่สุ่มลำดับ
    public House mainHouse;        // บ้านหลัก อยู่ลำดับสุดท้ายเสมอ

    [Header("Sprites")]
    public Sprite keySprite;
    public Sprite fishSprite;
    public Sprite boxSprite;
    public Sprite pathDotSprite;

    [Header("Game Rules")]
    public int maxHp = 2;          // หัวใจ 2 ดวง ผิดลด 1 หมดค่อย Game Over
    public int maxCompass = 2;     // เข็มทิศนำทางบ้าน [P] ใช้ได้ 2 ครั้งต่อเกม (มินิเควสฟรี)

    public GameState state;
    public int stage = 0;          // 0 - 3
    public int hp = 2;
    public int compassLeft = 2;
    public House targetHouse;
    public MathQuestion question;
    public string currentClue = "";
    public float playTime = 0;

    // --- 4 โครงสร้างข้อมูลหลักที่ขับเคลื่อนเกม ---
    // 1. Queue<House>: ลำดับบ้าน 3 หลังสุ่ม + บ้านหลักท้ายคิว (FIFO ไม่ซ้ำเดิม)
    Queue<House> route = new Queue<House>();
    // 2. Queue<QuestStep>: คิวขั้นตอนในแต่ละด่าน (คุยคุณลุงฮูก -> มินิเควส -> เข้าบ้าน)
    Queue<QuestStep> questQueue = new Queue<QuestStep>();
    // 3. Dictionary<House, string[]>: คลังปริศนาคำใบ้ของแต่ละบ้าน (ค้นหา O(1) ไม่บอกสี/ทิศตรงๆ)
    Dictionary<House, string[]> clueBank = new Dictionary<House, string[]>();
    // 4. Stack<Vector2Int>: เส้นทางจาก Pathfinding ใน House (LIFO Pop ออกมาเดินทีละก้าว)
    Stack<Vector2Int> currentPath = new Stack<Vector2Int>();

    Queue<QuestKind> miniQuestPool = new Queue<QuestKind>();
    QuestKind pendingQuestKind;
    int currentClueIndex = 0;
    bool houseGuidedThisStage = false;
    List<GameObject> pathMarkers = new List<GameObject>();
    House lastFirstHouse = null;
    bool playedIntro = false;

    void Awake()
    {
        // สุ่ม seed ใหม่ทุกครั้งที่เปิดเกม (แก้ปัญหา WebGL/Windows สุ่มได้ลำดับเดิมซ้ำ)
        Random.InitState(System.Guid.NewGuid().GetHashCode() ^ System.Environment.TickCount);
    }

    void Start()
    {
        BuildClueBank();
        StartGame();
    }

    void Update()
    {
        if (state == GameState.FindNpc || state == GameState.Question
            || state == GameState.MiniQuest || state == GameState.GoToHouse)
        {
            playTime += Time.deltaTime;
            ui.SetTime(TimeText(playTime));
        }
    }

    public static string TimeText(float seconds)
    {
        int s = (int)seconds;
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    public bool CanMove()
    {
        if (ui.IsDialogOpen()) return false;
        return state == GameState.FindNpc || state == GameState.MiniQuest || state == GameState.GoToHouse;
    }

    public int QueueCount() { return questQueue.Count; }
    public int PathCount() { return currentPath.Count; }

    // จับคู่บ้านแต่ละหลังกับชุดปริศนาคำใบ้ 3 ประโยคไว้ใน Dictionary (ไม่บอกชื่อสีและไม่บอกทิศตรงๆ)
    void BuildClueBank()
    {
        clueBank.Clear();
        List<House> all = new List<House>(normalHouses);
        all.Add(mainHouse);

        foreach (House h in all)
        {
            if (h.displayName.Contains("แดง"))
            {
                clueBank[h] = new[]
                {
                    "หลังคาสีเหมือนผลแอปเปิ้ลสุกและหัวใจดวงน้อย",
                    "บ้านหลังเล็กที่ผนังขาวสะอาดราวกับก้อนเมฆ ไม่ใช่อิฐและไม่ใช่ไม้",
                    "หลังคาร้อนแรงดั่งเปลวไฟ แต่หน้าต่างสีใสเย็นตา"
                };
            }
            else if (h.displayName.Contains("ฟ้า"))
            {
                clueBank[h] = new[]
                {
                    "บ้านที่ผนังเรียงซ้อนกันเป็นก้อนดินเผาทีละชั้นอย่างแข็งแรง",
                    "หลังคาสีเดียวกับน้ำทะเลและท้องฟ้ายามบ่าย",
                    "บ้านหลังเดียวในหมู่บ้านที่ก่อผนังด้วยก้อนอิฐทั้งหลัง"
                };
            }
            else if (h.displayName.Contains("ฟาง"))
            {
                clueBank[h] = new[]
                {
                    "หลังคาสีเดียวกับรวงข้าวสุกและแสงแดดยามเช้า",
                    "กลิ่นไม้ธรรมชาติโชยมาจากแผ่นไม้เรียงตัวบนผนังบ้านหลังนี้",
                    "กระท่อมไม้แสนอบอุ่น มีถังไม้ใบเล็กตั้งอยู่ข้างผนัง"
                };
            }
            else
            {
                clueBank[h] = new[]
                {
                    "บ้านที่กำลังก่อไฟอุ่นๆ จนมีกลุ่มควันสีขาวลอยขึ้นฟ้า",
                    "บ้านที่แขวนป้ายรูปดาวสีทองไว้เหนือประตูต้อนรับเจ้าเหมียว",
                    "หลังคาสีเดียวกับดอกลาเวนเดอร์และพวงองุ่นสุก กว้างใหญ่กว่าทุกหลัง"
                };
            }
        }
    }

    public void StartGame()
    {
        StopAllCoroutines();
        MakeRoute();
        MakeMiniQuestPool();
        stage = 0;
        hp = maxHp;
        compassLeft = maxCompass;
        playTime = 0;
        ClearPath();
        HideQuestObject();
        cat.Teleport(catStart.position, Vector2.down);
        ui.SetHearts(hp, maxHp);
        ui.SetTime("00:00");

        if (!playedIntro)
        {
            playedIntro = true;
            PlayIntroStory();
        }
        else
        {
            NextStage();
        }
    }

    // บทนำเรื่องราวสั้นๆ ให้ผู้เล่นอินกับ "น้องส้ม" และ "หมู่บ้านเมเปิ้ล"
    void PlayIntroStory()
    {
        state = GameState.Story;
        npc.gameObject.SetActive(false);
        ui.SetHud("บทนำ", "คิวภารกิจ: เตรียมออกเดินทาง", "ความทรงจำ: 0/4");
        ui.ShowMessage("น้องส้ม",
            "เหมียว... ที่นี่ที่ไหนกันนะ?\nเมื่อคืนลมพายุพัดแรงจนหลงทาง แถมปลอกคอบอกทางก็หล่นหายไปด้วย...",
            () =>
            {
                SpawnNpcNearCat();
                ui.ShowMessage(npc.displayName,
                    "ไม่ต้องกลัวนะน้องส้ม! ลุงชื่อ <color=#FFE07A>คุณลุงฮูก</color> แห่งหมู่บ้านเมเปิ้ล\nช่วยลุงแก้ปริศนาและเก็บความทรงจำจากบ้านทั้ง 4 หลัง แล้วหนูจะจำทางกลับบ้านได้แน่นอน!",
                    NextStage);
            });
    }

    // สุ่มลำดับบ้าน 3 หลังแรก (Fisher-Yates) แล้ว Enqueue บ้านหลักปิดท้ายเสมอ
    void MakeRoute()
    {
        List<House> list = new List<House>(normalHouses);
        for (int tries = 0; tries < 5; tries++)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                House temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
            if (list.Count <= 1 || list[0] != lastFirstHouse) break;
        }
        if (list.Count > 0) lastFirstHouse = list[0];

        route.Clear();
        foreach (House h in list) route.Enqueue(h);
        route.Enqueue(mainHouse);
    }

    // สุ่มคิวมินิเควสทั้ง 3 แบบ (กุญแจ, ปลาทู, กล่องคำใบ้) ให้ได้เล่นครบใน 1 รอบ
    void MakeMiniQuestPool()
    {
        List<QuestKind> list = new List<QuestKind> { QuestKind.Key, QuestKind.Fish, QuestKind.ClueBox };
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            QuestKind temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
        list.Add((QuestKind)Random.Range(0, 3));

        miniQuestPool.Clear();
        foreach (QuestKind k in list) miniQuestPool.Enqueue(k);
    }

    void NextStage()
    {
        targetHouse = route.Dequeue();
        houseGuidedThisStage = false;
        ClearPath();
        HideQuestObject();

        // สร้างคิวภารกิจ 3 ขั้นประจำด่านนี้
        questQueue.Clear();
        questQueue.Enqueue(QuestStep.TalkNpc);
        questQueue.Enqueue(QuestStep.DoMiniQuest);
        questQueue.Enqueue(QuestStep.EnterHouse);

        currentClue = "คุยกับคุณลุงฮูก (กด E) เพื่อรับปริศนาคำใบ้บ้าน";
        state = GameState.FindNpc;
        SpawnNpcNearCat();
        RefreshHud();
        ui.Toast("ความทรงจำชิ้นที่ " + (stage + 1) + "/4 — เดินไปกด E คุยกับคุณลุงฮูกเลย!");
    }

    void SpawnNpcNearCat()
    {
        Vector3[] around = { Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        Vector3 pos = cat.transform.position + Vector3.right;
        foreach (Vector3 d in around)
        {
            if (Physics2D.OverlapPoint(cat.transform.position + d) == null)
            {
                pos = cat.transform.position + d;
                break;
            }
        }
        npc.transform.position = pos;
        npc.gameObject.SetActive(false);
        npc.gameObject.SetActive(true);
        Physics2D.SyncTransforms();
        Effects.instance.Puff(pos);
        SoundManager.Play("pop");
    }

    void HideNpc()
    {
        if (!npc.gameObject.activeSelf) return;
        Effects.instance.Puff(npc.transform.position);
        npc.gameObject.SetActive(false);
        Physics2D.SyncTransforms();
    }

    void HideQuestObject()
    {
        if (questObject == null || !questObject.gameObject.activeSelf) return;
        Effects.instance.Puff(questObject.transform.position);
        questObject.gameObject.SetActive(false);
        Physics2D.SyncTransforms();
    }

    public void TalkToNpc()
    {
        if (state != GameState.FindNpc) return;
        AskQuestion(true);
    }

    void AskQuestion(bool firstTry)
    {
        state = GameState.Question;
        question = MathQuestion.Create(stage);
        SoundManager.Play("talk");

        string hello;
        if (!firstTry) hello = "ไม่เป็นไรนะน้องส้ม! ลองตั้งสมาธิแก้ข้อใหม่นี้ดู";
        else if (stage == 0) hello = "มาเก็บความทรงจำชิ้นแรกกัน! ตอบโจทย์อุ่นเครื่องนี้ให้ถูกนะ";
        else if (stage == 1) hello = "เพื่อนบ้านเริ่มจำเสียงกระดิ่งของหนูได้แล้ว! ข้อนี้ยากขึ้นอีกนิดนะ";
        else if (stage == 2) hello = "น้องส้มได้กลิ่นนมอุ่นๆ ลอยมาไกลๆ ไหม? ผ่านด่านนี้ก็จะใกล้บ้านแล้ว!";
        else hello = "ปริศนาสุดท้ายแล้วน้องส้ม! บ้านที่มีคนจุดเตาผิงรอหนูกำลังเรียกหาอยู่!";

        ui.ShowQuestion(npc.displayName, hello + "\n<size=40><color=#FFE07A>" + question.text + "</color></size>", question.choices);
    }

    public void Answer(int index)
    {
        if (state != GameState.Question) return;

        if (index != question.correctIndex)
        {
            hp--;
            ui.SetHearts(hp, maxHp);
            SoundManager.Play("wrong");
            Effects.instance.Shake(0.25f, 0.4f);
            ui.Flash(new Color(1, 0.25f, 0.25f));
            string correct = question.text.Replace("?", question.answer.ToString());

            if (hp <= 0)
            {
                ui.ShowMessage(npc.displayName, "ผิดจ้า! " + correct + "\n<color=#FF8A7A>หัวใจหมดแล้ว ลองเริ่มออกเดินทางใหม่อีกครั้งนะ</color>",
                    () => GameOver("หัวใจหมด! ตอบโจทย์ผิดครบ " + maxHp + " ครั้ง", 0));
            }
            else
            {
                ui.ShowMessage(npc.displayName, "ผิดจ้า! " + correct + "\n<color=#FF8A7A>เหลือหัวใจ " + hp + " ดวง</color> ลองแก้ข้อใหม่นะน้องส้ม",
                    () => AskQuestion(false));
            }
            return;
        }

        // ตอบถูก: Dequeue ขั้นคุยออก และสุ่มปริศนาคำใบ้จาก Dictionary
        SoundManager.Play("correct");
        Effects.instance.Burst(Effects.instance.star, npc.transform.position + Vector3.up * 0.5f, 10, 3f, Color.white);
        if (questQueue.Count > 0) questQueue.Dequeue();

        string[] clues = clueBank[targetHouse];
        currentClueIndex = Random.Range(0, clues.Length);
        currentClue = clues[currentClueIndex];

        pendingQuestKind = miniQuestPool.Count > 0 ? miniQuestPool.Dequeue() : (QuestKind)Random.Range(0, 3);
        string msg = "เก่งมากน้องส้ม! ปริศนาคำใบ้ของบ้านหลังนี้คือ:\n<color=#FFE07A>\"" + currentClue + "\"</color>"
            + "\nแต่ก่อนเข้าบ้าน ช่วยทำมินิเควส: <color=#8FE8FF>" + MiniQuestTitle(pendingQuestKind) + "</color> ก่อนนะ!";
        ui.ShowMessage(npc.displayName, msg, StartMiniQuest);
    }

    void StartMiniQuest()
    {
        state = GameState.MiniQuest;
        HideNpc();
        SpawnQuestObject(pendingQuestKind);
        RefreshHud();
        ui.Toast("มินิเควส: " + MiniQuestTitle(pendingQuestKind) + " (กด P นำทางฟรี!)");
    }

    // สุ่มช่องว่างบนแมพที่เดินไปถึงได้จริง (เช็คด้วย Pathfinding) เพื่อวางวัตถุมินิเควส
    void SpawnQuestObject(QuestKind kind)
    {
        Vector2Int catPos = cat.GridPos();
        List<Vector2Int> farTiles = new List<Vector2Int>();
        List<Vector2Int> anyTiles = new List<Vector2Int>();

        for (int x = 1; x <= 15; x++)
        {
            for (int y = 1; y <= 11; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (cell == catPos || IsDoorTile(cell)) continue;
                if (Physics2D.OverlapPoint(new Vector2(x, y)) != null) continue;

                // ใช้ Pathfinding เช็คว่าเดินไปข้างๆ ช่องนี้ได้จริง กันบั๊กติดหิน/ต้นไม้
                if (House.FindPath(catPos, cell, true).Count == 0) continue;

                int dist = Mathf.Abs(x - catPos.x) + Mathf.Abs(y - catPos.y);
                if (dist >= 4) farTiles.Add(cell);
                anyTiles.Add(cell);
            }
        }

        List<Vector2Int> pool = farTiles.Count > 0 ? farTiles : anyTiles;
        Vector2Int chosen = pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : new Vector2Int(8, 6);

        questObject.transform.position = new Vector3(chosen.x, chosen.y, 0);
        questObject.Setup(kind, MiniQuestTitle(kind), MiniQuestSprite(kind));
        questObject.gameObject.SetActive(false);
        questObject.gameObject.SetActive(true);
        Physics2D.SyncTransforms();
        Effects.instance.Puff(questObject.transform.position);
        SoundManager.Play("pop");
    }

    bool IsDoorTile(Vector2Int cell)
    {
        foreach (House h in normalHouses)
            if (h.DoorGrid() == cell) return true;
        return mainHouse.DoorGrid() == cell;
    }

    string MiniQuestTitle(QuestKind kind)
    {
        if (kind == QuestKind.Key) return "เก็บกุญแจผูกโบว์ที่หล่นอยู่";
        if (kind == QuestKind.Fish) return "เก็บปลาทูสดเติมพลังให้น้องส้ม";
        return "เปิดกล่องปริศนารับคำใบ้เสริม";
    }

    Sprite MiniQuestSprite(QuestKind kind)
    {
        if (kind == QuestKind.Key) return keySprite;
        if (kind == QuestKind.Fish) return fishSprite;
        return boxSprite;
    }

    // ถูกเรียกจาก QuestObject.Interact() เมื่อแมวเดินไปกด E โต้ตอบกับมินิเควส
    public void CompleteMiniQuest(QuestObject obj)
    {
        if (state != GameState.MiniQuest) return;

        ClearPath();
        SoundManager.Play("quest");
        Sprite fx = obj.kind == QuestKind.Fish ? Effects.instance.heart : Effects.instance.star;
        Effects.instance.Burst(fx, obj.transform.position + Vector3.up * 0.4f, 8, 2.5f, Color.white);
        HideQuestObject();

        // Dequeue ขั้นมินิเควสออก เหลือขั้นเข้าบ้านเป็นคิวสุดท้าย
        if (questQueue.Count > 0) questQueue.Dequeue();
        state = GameState.GoToHouse;

        if (obj.kind == QuestKind.ClueBox)
        {
            string[] clues = clueBank[targetHouse];
            string bonus = clues[(currentClueIndex + 1) % clues.Length];
            currentClue = currentClue + " / " + bonus;
            RefreshHud();
            ui.ShowMessage("กล่องปริศนา", "เปิดกล่องสำเร็จ! ได้คำใบ้เสริมเพิ่มอีก 1 ข้อ:\n<color=#FFE07A>\"" + bonus + "\"</color>\nสังเกตบ้านในหมู่บ้านแล้วไปกด E หน้าประตูเลย!", null);
            return;
        }

        RefreshHud();
        if (obj.kind == QuestKind.Key)
            ui.Toast("เก็บกุญแจผูกโบว์แล้ว! ไปยืนหน้าประตูบ้านตามคำใบ้แล้วกด E");
        else
            ui.Toast("งั่มๆ ปลาทูอร่อยจัง! น้องส้มมีแรงเดินหาบ้านตามคำใบ้แล้ว");
    }

    public void EnterHouse(House house)
    {
        if (state == GameState.FindNpc)
        {
            ui.Toast("ต้องคุยกับคุณลุงฮูกก่อนนะ");
            return;
        }
        if (state == GameState.MiniQuest)
        {
            ui.Toast("ต้องทำมินิเควส (" + questObject.displayName + ") ก่อนนะ!");
            return;
        }
        if (state != GameState.GoToHouse) return;

        if (Vector2.Distance(cat.transform.position, house.door.position) > 0.15f)
        {
            ui.Toast("ไปยืนหน้าประตูก่อนนะ");
            return;
        }

        if (house != targetHouse)
        {
            hp--;
            ui.SetHearts(hp, maxHp);
            SoundManager.Play("wrong");
            Effects.instance.Shake(0.3f, 0.5f);
            ui.Flash(new Color(1, 0.25f, 0.25f));

            if (hp <= 0)
            {
                GameOver("หัวใจหมด! นี่คือ" + house.displayName + " (ไม่ใช่บ้านตามคำใบ้)", 0.8f);
            }
            else
            {
                ui.Toast("เข้าผิดบ้าน! นี่คือ" + house.displayName + " (เหลือหัวใจ " + hp + " ดวง)");
            }
            return;
        }

        ClearPath();
        if (questQueue.Count > 0) questQueue.Dequeue();
        stage++;
        house.Bounce();
        SoundManager.Play("door");
        Effects.instance.Burst(Effects.instance.heart, house.door.position + Vector3.up * 0.8f, 10, 2.6f, Color.white);

        if (house.isMainHouse)
        {
            PlayEndingStory();
            return;
        }

        string[] memories =
        {
            "ได้ความทรงจำ 1/4! เพื่อนบ้านบอกว่าเห็นน้องส้มวิ่งเล่นแถวทุ่งดอกไม้",
            "ได้ความทรงจำ 2/4! เพื่อนบ้านจำเสียงกระดิ่งปลอกคอของหนูได้แล้ว",
            "ได้ความทรงจำ 3/4! กลิ่นนมอุ่นๆ ใกล้เข้ามามากแล้ว เหลืออีกหลังเดียว!"
        };
        string memMsg = stage - 1 < memories.Length ? memories[stage - 1] : "ถูกบ้านแล้ว!";
        state = GameState.Story;
        ui.ShowMessage("น้องส้ม", "เหมียว~! เข้าถูกบ้านแล้ว (" + house.displayName + ")\n<color=#FFE07A>" + memMsg + "</color>", NextStage);
    }

    // ฉากจบสุดอบอุ่นตอนน้องส้มกลับถึงบ้านแท้จริง
    void PlayEndingStory()
    {
        state = GameState.Win;
        SoundManager.Play("win");
        Effects.instance.Confetti();

        ui.ShowMessage("น้องส้ม",
            "เหมียว~! กลิ่นนมอุ่นๆ กับเตาผิงอันคุ้นเคย... นี่แหละบ้านของน้องส้ม!\nขอบคุณคุณลุงฮูกกับเพื่อนบ้านหมู่บ้านเมเปิ้ลทุกคนมากๆ เลยนะ!",
            ShowWinOverlay);
    }

    // ---------- ระบบ Pathfinding ด้วย Stack (กด P นำทาง / กด Space เดินตาม) ----------
    public void RequestPathfinding()
    {
        if (!CanMove()) return;

        if (state == GameState.FindNpc)
        {
            ui.Toast("คุณลุงฮูกอยู่ข้างๆ นี่เอง! กด E คุยได้เลย");
            return;
        }

        cat.StopAutoWalk();
        Vector2Int start = cat.GridPos();

        if (state == GameState.MiniQuest)
        {
            Vector2Int goal = Vector2Int.RoundToInt(questObject.transform.position);
            Stack<Vector2Int> path = House.FindPath(start, goal, true);
            ShowPath(path);
            if (path.Count == 0) ui.Toast("ยืนข้างเป้าหมายมินิเควสแล้ว กด E ได้เลย!");
            else ui.Toast("นำทางไปมินิเควส " + path.Count + " ก้าว (กด Space เดินตาม)");
            return;
        }

        if (state == GameState.GoToHouse)
        {
            if (!houseGuidedThisStage && compassLeft <= 0)
            {
                ui.Toast("เข็มทิศนำทางหมดแล้ว! อ่านคำใบ้แล้วเดินหาเองนะ");
                return;
            }
            if (!houseGuidedThisStage)
            {
                compassLeft--;
                houseGuidedThisStage = true;
            }

            // เรียก Pathfinding จากคลาส House โดยตรง คืนค่าเป็น Stack<Vector2Int>
            Stack<Vector2Int> path = targetHouse.FindPathFrom(start);
            ShowPath(path);
            if (path.Count == 0) ui.Toast("ยืนหน้าประตูบ้านเป้าหมายแล้ว กด E ได้เลย!");
            else ui.Toast("เข็มทิศนำทาง " + path.Count + " ก้าว (กด Space เดินตาม)");
        }
    }

    public void StartAutoWalk()
    {
        if (!CanMove() || currentPath == null || currentPath.Count == 0) return;

        Vector2 endFace = Vector2.up;
        if (state == GameState.MiniQuest && questObject.gameObject.activeSelf)
        {
            Vector2Int lastCell = cat.GridPos();
            foreach (Vector2Int c in currentPath) lastCell = c;
            Vector2 diff = (Vector2)questObject.transform.position - (Vector2)lastCell;
            endFace = new Vector2(Mathf.Clamp(Mathf.Round(diff.x), -1, 1), Mathf.Clamp(Mathf.Round(diff.y), -1, 1));
        }
        cat.FollowPath(currentPath, endFace);
    }

    void ShowPath(Stack<Vector2Int> path)
    {
        ClearPath();
        currentPath = path;
        SoundManager.Play("compass");

        // foreach บน Stack จะไล่จากบนสุด (ก้าวแรก) ลงไปล่างสุด (เป้าหมาย)
        foreach (Vector2Int cell in currentPath)
        {
            GameObject dot = new GameObject("PathDot");
            dot.transform.position = new Vector3(cell.x, cell.y, 0);
            dot.transform.localScale = Vector3.one * 0.72f;
            SpriteRenderer sr = dot.AddComponent<SpriteRenderer>();
            sr.sprite = pathDotSprite;
            sr.sortingOrder = 2;
            pathMarkers.Add(dot);
        }
        RefreshHud();
    }

    public void OnPathStepPopped()
    {
        if (pathMarkers.Count > 0)
        {
            Destroy(pathMarkers[0]);
            pathMarkers.RemoveAt(0);
        }
        RefreshHud();
    }

    public void OnAutoWalkFinished()
    {
        ClearPath();
        ui.Toast("ถึงหน้าเป้าหมายแล้ว กด E ได้เลย!");
    }

    public void OnCatManualStep(Vector2Int newPos)
    {
        if (currentPath.Count == 0) return;
        if (currentPath.Peek() == newPos)
        {
            currentPath.Pop();
            OnPathStepPopped();
        }
        else
        {
            ClearPath();
        }
    }

    void ClearPath()
    {
        cat.StopAutoWalk();
        currentPath.Clear();
        foreach (GameObject m in pathMarkers)
            if (m != null) Destroy(m);
        pathMarkers.Clear();
        if (ui != null) RefreshHud();
    }

    void RefreshHud()
    {
        if (ui == null) return;
        string stageLine = "ความทรงจำ " + Mathf.Min(stage + 1, 4) + "/4";
        string queueLine = "คิวภารกิจ: " + QueueSummary();
        string clueLine = "คำใบ้: " + currentClue;
        ui.SetHud(stageLine, queueLine, clueLine);

        string btnLabel;
        bool activeStyle = true;
        if (state == GameState.MiniQuest)
        {
            btnLabel = "นำทางเควส [P] (ฟรี)";
        }
        else if (state == GameState.GoToHouse)
        {
            btnLabel = houseGuidedThisStage
                ? "อัปเดตเส้นทาง [P]"
                : "เข็มทิศนำทาง [P] (" + compassLeft + "/" + maxCompass + ")";
            activeStyle = houseGuidedThisStage || compassLeft > 0;
        }
        else
        {
            btnLabel = "นำทาง [P] (" + compassLeft + "/" + maxCompass + ")";
            activeStyle = false;
        }

        string pathStatus = currentPath.Count > 0
            ? "Stack: " + currentPath.Count + " ก้าว\n[Space เดินตาม]"
            : "";
        ui.SetPathUi(btnLabel, activeStyle, pathStatus);
    }

    string QueueSummary()
    {
        if (questQueue.Count == 0) return "ครบแล้ว!";
        List<string> items = new List<string>();
        foreach (QuestStep step in questQueue)
        {
            if (step == QuestStep.TalkNpc) items.Add("คุยคุณลุงฮูก");
            else if (step == QuestStep.DoMiniQuest) items.Add("มินิเควส");
            else items.Add("เข้าบ้าน");
        }
        return string.Join(" → ", items);
    }

    void ShowWinOverlay()
    {
        // เก็บสถิติเวลาเร็วที่สุดไว้ในเครื่อง (PlayerPrefs)
        float best = PlayerPrefs.GetFloat("bestTime", 0);
        string record = "เวลา " + TimeText(playTime);
        if (best == 0 || playTime < best)
        {
            PlayerPrefs.SetFloat("bestTime", playTime);
            PlayerPrefs.Save();
            record += "  <color=#FFE07A>สถิติใหม่!</color>";
        }
        else
        {
            record += "  (สถิติ " + TimeText(best) + ")";
        }
        ui.ShowOverlay("ยินดีต้อนรับกลับบ้าน!", "น้องส้มรวบรวมความทรงจำครบ 4 ชิ้น กลับสู่อ้อมกอดอันอบอุ่นแล้ว\n" + record, "เล่นอีกครั้ง", StartGame);
    }

    void GameOver(string reason, float delay)
    {
        state = GameState.GameOver;
        ClearPath();
        HideNpc();
        HideQuestObject();
        StartCoroutine(ShowOverlayLater(delay, "เกมจบ", reason + "\nเริ่มออกเดินทางใหม่ ลำดับบ้านและมินิเควสจะถูกสุ่มใหม่", "เริ่มใหม่"));
    }

    IEnumerator ShowOverlayLater(float delay, string title, string text, string button)
    {
        yield return new WaitForSeconds(delay);
        ui.ShowOverlay(title, text, button, StartGame);
    }
}
