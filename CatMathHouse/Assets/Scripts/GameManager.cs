using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { Title, FindNpc, Question, GoToHouse, GameOver, Win }

public class GameManager : MonoBehaviour
{
    [Header("Objects in scene")]
    public Cat cat;
    public NPC npc;
    public UIManager ui;
    public Transform catStart;
    public House[] normalHouses;   // บ้าน 3 หลังที่สุ่มลำดับ
    public House mainHouse;       // บ้านหลัก อยู่ลำดับสุดท้ายเสมอ

    public GameState state;
    public int stage = 0;          // 0 - 3
    public House targetHouse;
    public MathQuestion question;
    public float playTime = 0;     // เวลาที่ใช้เล่นรอบนี้ (วินาที)

    Queue<House> route = new Queue<House>();

    void Start()
    {
        // กดเริ่มเล่นมาจากหน้าเมนูแล้ว เข้าฉากนี้ก็เริ่มเกมได้เลย
        StartGame();
    }

    void Update()
    {
        // นับเวลาเฉพาะตอนกำลังเล่น
        if (state == GameState.FindNpc || state == GameState.Question || state == GameState.GoToHouse)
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
        return state == GameState.FindNpc || state == GameState.GoToHouse;
    }

    public void StartGame()
    {
        MakeRoute();
        stage = 0;
        playTime = 0;
        cat.Teleport(catStart.position, Vector2.down);
        NextStage();
    }

    // สุ่มลำดับบ้าน 3 หลังแรก แล้วต่อท้ายด้วยบ้านหลัก
    void MakeRoute()
    {
        List<House> list = new List<House>(normalHouses);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            House temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }

        route.Clear();
        foreach (House h in list) route.Enqueue(h);
        route.Enqueue(mainHouse);
    }

    void NextStage()
    {
        targetHouse = route.Dequeue();
        state = GameState.FindNpc;
        SpawnNpcNearCat();
        ui.SetHud("บ้านหลังที่ " + (stage + 1) + "/4", "เดินไปคุยกับคุณนกฮูก (กด E)");
        ui.Toast("คุณนกฮูกมาแล้ว! เข้าไปคุยเลย");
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
        npc.gameObject.SetActive(false); // ปิดแล้วเปิดใหม่ ให้ท่าเด้งโผล่เล่นทุกครั้ง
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
    }

    public void TalkToNpc()
    {
        if (state != GameState.FindNpc) return;
        state = GameState.Question;
        question = MathQuestion.Create(stage);
        SoundManager.Play("talk");

        string hello = "เก่งมาก มาต่อกันเลย! โจทย์ยากขึ้นนะ";
        if (stage == 0) hello = "สวัสดีเจ้าแมวเหมียว! ตอบโจทย์นี้ให้ถูกแล้วฉันจะบอกทางให้";
        ui.ShowQuestion(npc.displayName, hello + "\n<size=40><color=#FFD27A>" + question.text + "</color></size>", question.choices);
    }

    public void Answer(int index)
    {
        if (state != GameState.Question) return;

        if (index != question.correctIndex)
        {
            SoundManager.Play("wrong");
            Effects.instance.Shake(0.25f, 0.4f);
            ui.Flash(new Color(1, 0.2f, 0.2f));
            string correct = question.text.Replace("?", question.answer.ToString());
            ui.ShowMessage(npc.displayName, "ผิดจ้า! " + correct, () => GameOver("ตอบผิด!", 0));
            return;
        }

        SoundManager.Play("correct");
        Effects.instance.Burst(Effects.instance.star, npc.transform.position + Vector3.up * 0.5f, 10, 3f, Color.white);
        string msg = "ถูกต้อง! บ้านที่ต้องไปคือ <color=#FFD27A>" + targetHouse.displayName + "</color>";
        if (targetHouse.isMainHouse) msg = "ถูกต้อง! ไปที่ <color=#FFD27A>" + targetHouse.displayName + "</color> บ้านของเจ้าได้แล้ว!";
        ui.ShowMessage(npc.displayName, msg + "\nไปยืนหน้าประตูแล้วกด E นะ", GoToHouse);
    }

    void GoToHouse()
    {
        state = GameState.GoToHouse;
        HideNpc();
        ui.SetHud("บ้านหลังที่ " + (stage + 1) + "/4", "ไปบ้านที่คุณนกฮูกบอก แล้วกด E");
    }

    public void EnterHouse(House house)
    {
        if (state == GameState.FindNpc)
        {
            ui.Toast("ต้องคุยกับคุณนกฮูกก่อนนะ");
            return;
        }
        if (state != GameState.GoToHouse) return;

        if (Vector2.Distance(cat.transform.position, house.door.position) > 0.1f)
        {
            ui.Toast("ไปยืนหน้าประตูก่อนนะ");
            return;
        }

        if (house != targetHouse)
        {
            SoundManager.Play("wrong");
            Effects.instance.Shake(0.3f, 0.5f);
            ui.Flash(new Color(1, 0.2f, 0.2f));
            GameOver("เข้าผิดบ้าน! นี่คือ" + house.displayName, 0.8f);
            return;
        }

        stage++;
        house.Bounce();
        SoundManager.Play("door");
        Effects.instance.Burst(Effects.instance.heart, house.door.position + Vector3.up * 0.8f, 8, 2.5f, Color.white);

        if (house.isMainHouse)
        {
            Win();
            return;
        }

        ui.Toast("ถูกบ้าน! ผ่านหลังที่ " + stage + " แล้ว");
        NextStage();
    }

    void Win()
    {
        state = GameState.Win;
        SoundManager.Play("win");
        Effects.instance.Confetti();

        // เก็บสถิติเวลาเร็วที่สุดไว้ในเครื่อง (PlayerPrefs)
        float best = PlayerPrefs.GetFloat("bestTime", 0);
        string record = "เวลา " + TimeText(playTime);
        if (best == 0 || playTime < best)
        {
            PlayerPrefs.SetFloat("bestTime", playTime);
            record += "  <color=#FFD27A>สถิติใหม่!</color>";
        }
        else
        {
            record += "  (สถิติ " + TimeText(best) + ")";
        }
        StartCoroutine(ShowOverlayLater(1.5f, "ถึงบ้านแล้ว!", "เจ้าแมวเหมียวผ่านครบทั้ง 4 หลัง เก่งที่สุดเลย\n" + record, "เล่นอีกครั้ง"));
    }

    void GameOver(string reason, float delay)
    {
        state = GameState.GameOver;
        HideNpc();
        StartCoroutine(ShowOverlayLater(delay, "เกมจบ", reason + "\nเริ่มใหม่ ลำดับบ้านจะถูกสุ่มใหม่", "เริ่มใหม่"));
    }

    // รอให้เอฟเฟกต์เล่นจบก่อน แล้วค่อยขึ้นหน้าจอแพ้/ชนะ
    IEnumerator ShowOverlayLater(float delay, string title, string text, string button)
    {
        yield return new WaitForSeconds(delay);
        ui.ShowOverlay(title, text, button, StartGame);
    }
}
