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
    public House[] normalHouses;     // บ้าน 3 หลังที่สุ่มลำดับ
    public House mainHouse;          // บ้านหลัก อยู่ลำดับสุดท้ายเสมอ
    public PatrolHazard[] hazards;   // วิญญาณพายุลาดตระเวน (Queue วงกลม)

    [Header("Sprites")]
    public Sprite keySprite;
    public Sprite fishSprite;
    public Sprite boxSprite;
    public Sprite pathDotSprite;

    [Header("Game Rules")]
    public int maxHp = 3;            // หัวใจ 3 ดวง สมดุลกับศัตรูลาดตระเวน + จับเวลาตอบโจทย์
    public int maxCompass = 2;       // เข็มทิศนำทางบ้าน [P] ใช้ได้ 2 ครั้งต่อเกม (มินิเควสฟรี)

    public GameState state;
    public int stage = 0;            // 0 - 3
    public int hp = 3;
    public int score = 0;
    public int combo = 0;
    public int compassLeft = 2;
    public House targetHouse;
    public MathQuestion question;
    public string currentClue = "";
    public float playTime = 0;
    public float questionTimeLeft = 0;
    public float questionTimeMax = 15f;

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
    int lastTickSec = -1;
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
            if (!ui.IsAudioOpen())
            {
                playTime += Time.deltaTime;
                ui.SetTime(TimeText(playTime));
            }
        }

        // อัปเดตสถานะ Dash บน HUD
        if (cat != null && ui != null)
        {
            ui.SetDashStatus(cat.IsDashReady(), cat.DashCooldownLeft());
        }

        // นับถอยหลังตอนตอบโจทย์คณิตศาสตร์
        if (state == GameState.Question && ui.IsQuestionActive() && !ui.IsAudioOpen())
        {
            questionTimeLeft -= Time.deltaTime;
            ui.SetQuestionTimer(questionTimeLeft, questionTimeMax);

            int sec = Mathf.CeilToInt(questionTimeLeft);
            if (sec <= 4 && sec >= 1 && sec != lastTickSec)
            {
                lastTickSec = sec;
                SoundManager.Play("tick", 0.72f);
            }

            if (questionTimeLeft <= 0f)
            {
                OnQuestionTimeout();
            }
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

    public int ActiveHazardCount()
    {
        if (hazards == null) return 0;
        int n = 0;
        foreach (PatrolHazard h in hazards)
            if (h != null && h.gameObject.activeSelf) n++;
        return n;
    }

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
                    "บ้านหลังเล็กที่ผนังครีมสะอาดตา มีบานหน้าต่างไม้เปิดคู่และกระถางดอกไม้หน้าประตู",
                    "หลังคาสีร้อนแรงดั่งเปลวไฟ แต่หน้าต่างสีใสเย็นตา"
                };
            }
            else if (h.displayName.Contains("ฟ้า"))
            {
                clueBank[h] = new[]
                {
                    "บ้านที่ผนังเรียงซ้อนกันเป็นก้อนอิฐดินเผาทีละชั้นอย่างแข็งแรง",
                    "หลังคาสีเดียวกับน้ำทะเลและท้องฟ้ายามใกล้ค่ำ มีเถาวัลย์เขียวเลื้อยบนผนัง",
                    "บ้านหลังเดียวในหมู่บ้านที่ก่อผนังด้วยก้อนอิฐทั้งหลัง"
                };
            }
            else if (h.displayName.Contains("ฟาง"))
            {
                clueBank[h] = new[]
                {
                    "หลังคาสีเดียวกับรวงข้าวสุกและแสงอาทิตย์ยามเย็น",
                    "กลิ่นไม้ธรรมชาติโชยมาจากท่อนซุงที่เรียงซ้อนกันเป็นผนังบ้านหลังนี้",
                    "กระท่อมไม้แสนอบอุ่น มีถังไม้ใบเล็กตั้งอยู่ข้างประตู"
                };
            }
            else
            {
                clueBank[h] = new[]
                {
                    "บ้านที่กำลังก่อไฟอุ่นๆ จนมีกลุ่มควันสีขาวลอยขึ้นสู่ท้องฟ้ายามเย็น",
                    "บ้านที่แขวนป้ายรูปดาวสีทองไว้เหนือประตูสีแดงต้อนรับเจ้าเหมียว",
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
        score = 0;
        combo = 0;
        compassLeft = maxCompass;
        playTime = 0;
        ClearPath();
        HideQuestObject();
        SetHazardsCount(0);
        cat.ResetSkills();
        cat.Teleport(catStart.position, Vector2.down);
        ui.SetHearts(hp, maxHp);
        ui.SetScore(score, combo);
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

    // บทนำเรื่องราวสั้นๆ ให้ผู้เล่นอินกับ "น้องส้ม" และ "หมู่บ้านเมเปิ้ลยามสนธยา"
    void PlayIntroStory()
    {
        state = GameState.Story;
        npc.gameObject.SetActive(false);
        ui.SetHud("บทนำ", "คิวภารกิจ: เตรียมออกเดินทาง", "ความทรงจำ: 0/4");
        ui.ShowMessage("น้องส้ม",
            "เหมียว... ท้องฟ้าเริ่มเปลี่ยนเป็นสีสนธยาแล้ว ที่นี่ที่ไหนกันนะ?\nเมื่อกี้ลมพายุพัดแรงจนหลงทาง แถมยังมี <color=#C996FF>วิญญาณพายุ</color> ลอยป้วนเปี้ยนอยู่ด้วย!",
            () =>
            {
                SpawnNpcNearCat();
                ui.ShowMessage(npc.displayName,
                    "ไม่ต้องกลัวนะน้องส้ม! ลุงชื่อ <color=#FFE07A>คุณลุงฮูก</color> แห่งหมู่บ้านเมเปิ้ล\nช่วยลุงแก้ปริศนาเก็บความทรงจำจากบ้านทั้ง 4 หลัง ก่อนฟ้าจะมืดสนิท แล้วกด <color=#8FE8FF>Shift</color> พุ่งหลบวิญญาณพายุได้นะ!",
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

    // สุ่มคิวมินิเควสทั้ง 3 แบบ (กุญแจ, ปลาทูซน, กล่องปริศนา) ให้ได้เล่นครบใน 1 รอบ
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

    void SetHazardsCount(int count)
    {
        if (hazards == null) return;
        for (int i = 0; i < hazards.Length; i++)
        {
            if (hazards[i] == null) continue;
            bool active = i < count;
            hazards[i].gameObject.SetActive(active);
            if (active)
            {
                hazards[i].ResetPatrol(cat.transform.position);
            }
        }
    }

    void NextStage()
    {
        targetHouse = route.Dequeue();
        houseGuidedThisStage = false;
        ClearPath();
        HideQuestObject();

        // ความท้าทายเพิ่มขึ้นตามด่าน: ด่าน 1 = 1 ตัว, ด่าน 2 = 2 ตัว, ด่าน 3-4 = 3 ตัว
        int hazardCount = stage == 0 ? 1 : (stage == 1 ? 2 : 3);
        SetHazardsCount(hazardCount);

        // สร้างคิวภารกิจ 3 ขั้นประจำด่านนี้
        questQueue.Clear();
        questQueue.Enqueue(QuestStep.TalkNpc);
        questQueue.Enqueue(QuestStep.DoMiniQuest);
        questQueue.Enqueue(QuestStep.EnterHouse);

        currentClue = "คุยกับคุณลุงฮูก (กด E) เพื่อรับปริศนาคำใบ้บ้าน";
        state = GameState.FindNpc;
        SpawnNpcNearCat();
        RefreshHud();
        ui.Toast("ด่าน " + (stage + 1) + "/4 — ระวังวิญญาณพายุ " + hazardCount + " ตัว! เดินไปกด E คุยคุณลุงฮูก");
    }

    void SpawnNpcNearCat()
    {
        npc.gameObject.SetActive(false);
        Physics2D.SyncTransforms();

        Vector3[] around = { Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        Vector3 pos = cat.transform.position + Vector3.right;
        foreach (Vector3 d in around)
        {
            Vector3 c = cat.transform.position + d;
            if (c.x >= 1 && c.x <= 15 && c.y >= 1 && c.y <= 11 && Physics2D.OverlapPoint(c) == null)
            {
                pos = c;
                break;
            }
        }
        npc.transform.position = pos;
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
        questionTimeMax = stage == 0 ? 15f : (stage <= 2 ? 12f : 10f);
        questionTimeLeft = questionTimeMax;
        lastTickSec = -1;
        SoundManager.Play("talk");

        string hello;
        if (!firstTry) hello = "ไม่เป็นไรนะน้องส้ม! ตั้งสติแล้วแก้ข้อใหม่ให้ทันเวลานะ";
        else if (stage == 0) hello = "มาเก็บความทรงจำชิ้นแรกกัน! ตอบให้ไวจะได้โบนัสคอมโบด้วยนะ";
        else if (stage == 1) hello = "วิญญาณพายุเพิ่มขึ้นแล้ว! รีบแก้โจทย์นี้ก่อนฟ้าจะมืดกว่าเดิม";
        else if (stage == 2) hello = "น้องส้มได้กลิ่นนมอุ่นๆ ลอยมาไกลๆ ไหม? ผ่านด่านนี้ก็จะใกล้บ้านแล้ว!";
        else hello = "ปริศนาสุดท้ายแล้วน้องส้ม! มีเวลาเพียง 10 วินาที ลุยเลย!";

        ui.ShowQuestion(npc.displayName, hello + "\n<size=38><color=#FFE07A>" + question.text + "</color></size>", question.choices, questionTimeMax);
    }

    void OnQuestionTimeout()
    {
        if (state != GameState.Question) return;
        ui.CancelQuestion();
        hp--;
        combo = 0;
        ui.SetHearts(hp, maxHp);
        ui.SetScore(score, combo);
        SoundManager.Play("wrong");
        Effects.instance.Shake(0.25f, 0.4f);
        ui.Flash(new Color(1, 0.25f, 0.25f));
        string correct = question.text.Replace("?", question.answer.ToString());

        if (hp <= 0)
        {
            ui.ShowMessage(npc.displayName, "หมดเวลาแล้ว! คำตอบคือ " + correct + "\n<color=#FF8A7A>หัวใจหมดแล้ว ลองเริ่มออกเดินทางใหม่อีกครั้งนะ</color>",
                () => GameOver("หมดเวลาตอบโจทย์! หัวใจหมดครบ " + maxHp + " ดวง", 0));
        }
        else
        {
            ui.ShowMessage(npc.displayName, "หมดเวลาแล้ว! คำตอบคือ " + correct + "\n<color=#FF8A7A>เหลือหัวใจ " + hp + " ดวง</color> มาลองข้อใหม่กัน!",
                () => AskQuestion(false));
        }
    }

    public void Answer(int index)
    {
        if (state != GameState.Question) return;

        if (index != question.correctIndex)
        {
            hp--;
            combo = 0;
            ui.SetHearts(hp, maxHp);
            ui.SetScore(score, combo);
            SoundManager.Play("wrong");
            Effects.instance.Shake(0.25f, 0.4f);
            ui.Flash(new Color(1, 0.25f, 0.25f));
            string correct = question.text.Replace("?", question.answer.ToString());

            if (hp <= 0)
            {
                ui.ShowMessage(npc.displayName, "ผิดจ้า! " + correct + "\n<color=#FF8A7A>หัวใจหมดแล้ว ลองเริ่มออกเดินทางใหม่อีกครั้งนะ</color>",
                    () => GameOver("หัวใจหมด! พลาดครบ " + maxHp + " ดวง", 0));
            }
            else
            {
                ui.ShowMessage(npc.displayName, "ผิดจ้า! " + correct + "\n<color=#FF8A7A>เหลือหัวใจ " + hp + " ดวง</color> ลองแก้ข้อใหม่นะน้องส้ม",
                    () => AskQuestion(false));
            }
            return;
        }

        // ตอบถูก: คำนวณโบนัสความเร็ว + คอมโบ, Dequeue ขั้นคุยออก และสุ่มปริศนาคำใบ้จาก Dictionary
        combo++;
        int speedBonus = Mathf.Max(0, Mathf.RoundToInt(questionTimeLeft * 25f));
        int gain = 200 + speedBonus + (combo - 1) * 100;
        score += gain;
        ui.SetScore(score, combo);

        SoundManager.Play("correct");
        Effects.instance.Burst(Effects.instance.star, npc.transform.position + Vector3.up * 0.5f, 10, 3f, Color.white);
        if (questQueue.Count > 0) questQueue.Dequeue();

        string[] clues = clueBank[targetHouse];
        currentClueIndex = Random.Range(0, clues.Length);
        currentClue = clues[currentClueIndex];

        pendingQuestKind = miniQuestPool.Count > 0 ? miniQuestPool.Dequeue() : (QuestKind)Random.Range(0, 3);
        string msg = "เก่งมากน้องส้ม! <color=#9EFFA4>+" + gain + " คะแนน (คอมโบ x" + combo + ")</color>\nปริศนาคำใบ้: <color=#FFE07A>\"" + currentClue + "\"</color>"
            + "\nก่อนเข้าบ้าน ช่วยทำมินิเควส: <color=#8FE8FF>" + MiniQuestTitle(pendingQuestKind) + "</color> ก่อนนะ!";
        ui.ShowMessage(npc.displayName, msg, StartMiniQuest);
    }

    // โดนวิญญาณพายุชนระหว่างเดินบนแมพ
    public void OnHitByHazard(PatrolHazard hazard)
    {
        if (!CanMove() || cat.IsInvincible()) return;

        hp--;
        combo = 0;
        ui.SetHearts(hp, maxHp);
        ui.SetScore(score, combo);
        SoundManager.Play("hit", 0.9f);
        Effects.instance.Shake(0.28f, 0.45f);
        ui.Flash(new Color(0.68f, 0.2f, 1f));
        cat.TriggerHitInvincibility(1.5f);
        ClearPath();

        if (hp <= 0)
        {
            GameOver("หัวใจหมด! โดนวิญญาณพายุชนกลางหมู่บ้าน", 0.6f);
        }
        else
        {
            ui.Toast("โอ๊ย! โดนวิญญาณพายุชน (เหลือหัวใจ " + hp + " ดวง) กด Shift พุ่งหลบได้นะ!");
        }
    }

    void StartMiniQuest()
    {
        state = GameState.MiniQuest;
        HideNpc();
        SpawnQuestObject(pendingQuestKind);
        RefreshHud();
        if (pendingQuestKind == QuestKind.Fish)
            ui.Toast("มินิเควส: ไล่จับปลาทูจอมซน! (กด Shift พุ่งจับหรือไล่ต้อนให้จนมุม)");
        else if (pendingQuestKind == QuestKind.Key)
            ui.Toast("มินิเควส: เก็บกุญแจในเขตวิญญาณพายุ! (กด Shift พุ่งหลบ + กด P นำทางฟรี)");
        else
            ui.Toast("มินิเควส: เปิดกล่องปริศนาเพื่อรับคำใบ้เสริม + ฟื้นฟูหัวใจ/โบนัส!");
    }

    // สุ่มช่องว่างบนแมพที่เดินไปถึงได้จริง (เช็คด้วย Pathfinding) เพื่อวางวัตถุมินิเควส
    void SpawnQuestObject(QuestKind kind)
    {
        Vector2Int catPos = cat.GridPos();
        List<Vector2Int> preferredTiles = new List<Vector2Int>();
        List<Vector2Int> farTiles = new List<Vector2Int>();
        List<Vector2Int> anyTiles = new List<Vector2Int>();

        for (int x = 1; x <= 15; x++)
        {
            for (int y = 1; y <= 11; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (cell == catPos || IsDoorTile(cell)) continue;
                if (Physics2D.OverlapPoint(new Vector2(x, y)) != null) continue;

                // ใช้ Pathfinding เช็คว่าเดินไปข้างๆ ช่องนี้ได้จริง กันบั๊กติดพุ่มไม้/รั้ว/ต้นไม้
                if (House.FindPath(catPos, cell, true).Count == 0) continue;

                int dist = Mathf.Abs(x - catPos.x) + Mathf.Abs(y - catPos.y);
                if (dist >= 4)
                {
                    farTiles.Add(cell);
                    if (kind == QuestKind.Key && IsNearActiveHazardRoute(cell))
                        preferredTiles.Add(cell);
                }
                anyTiles.Add(cell);
            }
        }

        List<Vector2Int> pool = preferredTiles.Count > 0 ? preferredTiles : (farTiles.Count > 0 ? farTiles : anyTiles);
        Vector2Int chosen = pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : new Vector2Int(8, 6);

        questObject.transform.position = new Vector3(chosen.x, chosen.y, 0);
        questObject.Setup(kind, MiniQuestTitle(kind), MiniQuestSprite(kind));
        questObject.gameObject.SetActive(false);
        questObject.gameObject.SetActive(true);
        Physics2D.SyncTransforms();
        Effects.instance.Puff(questObject.transform.position);
        SoundManager.Play("pop");
    }

    bool IsNearActiveHazardRoute(Vector2Int cell)
    {
        if (hazards == null) return false;
        foreach (PatrolHazard h in hazards)
        {
            if (h == null || !h.gameObject.activeSelf || h.waypoints == null) continue;
            foreach (Vector2Int wp in h.waypoints)
            {
                if (Mathf.Abs(cell.x - wp.x) + Mathf.Abs(cell.y - wp.y) <= 2) return true;
            }
        }
        return false;
    }

    public bool IsDoorTile(Vector2Int cell)
    {
        foreach (House h in normalHouses)
            if (h.DoorGrid() == cell) return true;
        return mainHouse.DoorGrid() == cell;
    }

    public void OnQuestObjectMoved()
    {
        if (currentPath.Count > 0) ClearPath();
        ui.Toast("ปลาทูเด้งหนี! กด Shift พุ่งจับหรือไล่ต้อนเลย (เหลือหนีอีก " + questObject.fleeLeft + " ครั้ง)");
    }

    string MiniQuestTitle(QuestKind kind)
    {
        if (kind == QuestKind.Key) return "เก็บกุญแจผูกโบว์ในเขตพายุ";
        if (kind == QuestKind.Fish) return "ไล่จับปลาทูจอมซน";
        return "เปิดกล่องปริศนา (คำใบ้เสริม + ฟื้นพลัง)";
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
        score += 250;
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

            string rewardLine;
            if (hp < maxHp)
            {
                hp++;
                ui.SetHearts(hp, maxHp);
                Effects.instance.Burst(Effects.instance.heart, cat.transform.position + Vector3.up * 0.5f, 8, 2.4f, Color.white);
                rewardLine = "<color=#9EFFA4>ฟื้นฟูหัวใจ +1 ดวง!</color>";
            }
            else
            {
                score += 300;
                rewardLine = "<color=#9EFFA4>หัวใจเต็มอยู่แล้ว รับโบนัส +300 คะแนน!</color>";
            }
            ui.SetScore(score, combo);
            RefreshHud();
            ui.ShowMessage("กล่องปริศนา", "เปิดกล่องสำเร็จ! " + rewardLine + "\nได้คำใบ้เสริมเพิ่ม: <color=#FFE07A>\"" + bonus + "\"</color>\nสังเกตบ้านในหมู่บ้านแล้วไปกด E หน้าประตูเลย!", null);
            return;
        }

        ui.SetScore(score, combo);
        RefreshHud();
        if (obj.kind == QuestKind.Key)
            ui.Toast("เก็บกุญแจผูกโบว์แล้ว (+250)! ไปยืนหน้าประตูบ้านตามคำใบ้แล้วกด E");
        else
            ui.Toast("จับปลาทูจอมซนได้แล้ว (+250)! น้องส้มมีแรงเดินหาบ้านตามคำใบ้แล้ว");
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
            combo = 0;
            ui.SetHearts(hp, maxHp);
            ui.SetScore(score, combo);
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
        score += 350;
        ui.SetScore(score, combo);
        stage++;
        house.Bounce();
        SoundManager.Play("door");
        Effects.instance.Burst(Effects.instance.heart, house.door.position + Vector3.up * 0.8f, 10, 2.6f, Color.white);

        if (house.isMainHouse)
        {
            score += hp * 300;
            ui.SetScore(score, combo);
            SetHazardsCount(0);
            PlayEndingStory();
            return;
        }

        string[] memories =
        {
            "ได้ความทรงจำ 1/4! เพื่อนบ้านบอกว่าเห็นน้องส้มวิ่งผ่านสวนดอกไม้ยามเย็น",
            "ได้ความทรงจำ 2/4! เพื่อนบ้านจำเสียงกระดิ่งปลอกคอของหนูได้แล้ว",
            "ได้ความทรงจำ 3/4! กลิ่นนมอุ่นๆ กับควันเตาผิงลอยใกล้เข้ามามากแล้ว เหลืออีกหลังเดียว!"
        };
        string memMsg = stage - 1 < memories.Length ? memories[stage - 1] : "ถูกบ้านแล้ว!";
        state = GameState.Story;
        ui.ShowMessage("น้องส้ม", "เหมียว~! เข้าถูกบ้านแล้ว (" + house.displayName + ") <color=#9EFFA4>+350 คะแนน</color>\n<color=#FFE07A>" + memMsg + "</color>", NextStage);
    }

    // ฉากจบสุดอบอุ่นตอนน้องส้มกลับถึงบ้านแท้จริง
    void PlayEndingStory()
    {
        state = GameState.Win;
        SoundManager.Play("win");
        Effects.instance.Confetti();

        ui.ShowMessage("น้องส้ม",
            "เหมียว~! กลิ่นนมอุ่นๆ กับแสงไฟเตาผิงอันคุ้นเคย... นี่แหละบ้านของน้องส้ม!\nผ่านพ้นพายุยามสนธยาแล้ว ขอบคุณคุณลุงฮูกกับเพื่อนบ้านหมู่บ้านเมเปิ้ลทุกคนเลยนะ!",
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
                : "เข็มทิศ [P] (" + compassLeft + "/" + maxCompass + ")";
            activeStyle = houseGuidedThisStage || compassLeft > 0;
        }
        else
        {
            btnLabel = "นำทาง [P] (" + compassLeft + "/" + maxCompass + ")";
            activeStyle = false;
        }

        string pathStatus = currentPath.Count > 0
            ? "Stack: " + currentPath.Count + " ก้าว [Space]"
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

    public string CalculateRank()
    {
        if (score >= 4200 || (score >= 3800 && hp == maxHp)) return "S";
        if (score >= 3000) return "A";
        if (score >= 2200) return "B";
        return "C";
    }

    void ShowWinOverlay()
    {
        string rank = CalculateRank();
        string rankColor = rank == "S" ? "#FFE066" : (rank == "A" ? "#8FE8FF" : (rank == "B" ? "#9EFFA4" : "#FFB88C"));

        int bestScore = PlayerPrefs.GetInt("bestScore", 0);
        bool newHighScore = score > bestScore;
        if (newHighScore)
        {
            PlayerPrefs.SetInt("bestScore", score);
            PlayerPrefs.SetString("bestRank", rank);
        }

        float bestTime = PlayerPrefs.GetFloat("bestTime", 0);
        if (bestTime == 0 || playTime < bestTime)
        {
            PlayerPrefs.SetFloat("bestTime", playTime);
        }
        PlayerPrefs.Save();

        string summary = "แรงก์ <size=42><color=" + rankColor + ">" + rank + "</color></size>   |   คะแนน <color=#FFE07A>" + score + "</color>"
            + (newHighScore ? "  <color=#9EFFA4>(สถิติใหม่!)</color>" : "  (สูงสุด " + bestScore + ")")
            + "\nเวลา " + TimeText(playTime) + "   |   โบนัสหัวใจเหลือ " + hp + "/" + maxHp + " (+" + (hp * 300) + ")";
        ui.ShowOverlay("ยินดีต้อนรับกลับบ้าน!", summary, "เล่นอีกครั้ง", StartGame);
    }

    void GameOver(string reason, float delay)
    {
        state = GameState.GameOver;
        ClearPath();
        HideNpc();
        HideQuestObject();
        SetHazardsCount(0);
        StartCoroutine(ShowOverlayLater(delay, "เกมจบ", reason + "\nคะแนนสะสม: " + score + "  —  เริ่มใหม่ลำดับบ้านและมินิเควสจะถูกสุ่มใหม่", "เริ่มใหม่"));
    }

    IEnumerator ShowOverlayLater(float delay, string title, string text, string button)
    {
        yield return new WaitForSeconds(delay);
        ui.ShowOverlay(title, text, button, StartGame);
    }
}
