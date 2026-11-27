using System.Collections;
using System.IO;
using UnityEngine;

// บอทเทสต์ ทำงานเฉพาะตอนเปิดเกมแบบ:  CatMathHouse.exe -autoplay <โฟลเดอร์เก็บภาพ>
// ทดสอบครบทุกฟีเจอร์: เมนู, บทนำสตอรี่, คำใบ้ Dictionary, มินิเควส Queue, Pathfinding Stack + เดินตาม,
// ฉากจบสตอรี่, หัวใจ 2 ดวง, การสุ่มบ้านไม่ซ้ำรอบเดิม, แล้วเขียน PASS/FAIL ลง log
public class AutoPlay : MonoBehaviour
{
    string folder;
    bool failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-autoplay");
        if (i < 0) return;
        AutoPlay bot = new GameObject("AutoPlay").AddComponent<AutoPlay>();
        bot.folder = i + 1 < args.Length ? args[i + 1] : "autoplay";
        Directory.CreateDirectory(bot.folder);
        DontDestroyOnLoad(bot.gameObject);
    }

    IEnumerator Start()
    {
        MainMenu menu = FindAnyObjectByType<MainMenu>();
        Check(menu != null, "game opens at menu");
        yield return new WaitForSeconds(1f);
        yield return Shot("0_menu");
        menu.OpenHowTo();
        yield return new WaitForSeconds(0.4f);
        yield return Shot("0_howto");
        menu.CloseHowTo();
        menu.Play();

        GameManager gm = null;
        while (gm == null)
        {
            yield return null;
            gm = FindAnyObjectByType<GameManager>();
        }
        yield return new WaitForSeconds(1.8f);

        // ผ่านบทนำสตอรี่ 2 หน้า (น้องส้ม + คุณลุงฮูก)
        if (gm.state == GameState.Story && gm.ui.IsDialogOpen())
        {
            yield return Shot("0_intro_cat");
            gm.ui.PressContinue();
            yield return new WaitForSeconds(2.0f);
            yield return Shot("0_intro_owl");
            gm.ui.PressContinue();
        }
        yield return new WaitForSeconds(0.6f);

        // --- รอบที่ 1: เล่นผ่านทั้ง 4 ด่าน (คำใบ้ + มินิเควส + Pathfinding Stack + เดินตาม + สตอรี่) ---
        House firstHouseRound1 = gm.targetHouse;
        for (int s = 0; s < 4; s++)
        {
            Check(gm.state == GameState.FindNpc, "stage " + (s + 1) + " npc appears");
            Check(gm.QueueCount() == 3, "stage " + (s + 1) + " queue has 3 steps");
            yield return new WaitForSeconds(0.5f);
            yield return Shot((s + 1) + "a_npc");

            yield return TalkToNpc(gm);
            Check(gm.state == GameState.Question, "question opens");
            yield return new WaitForSeconds(1.6f);
            yield return Shot((s + 1) + "b_question");

            gm.ui.Choose(gm.question.correctIndex);
            yield return new WaitForSeconds(2.2f);
            yield return Shot((s + 1) + "c_clue");
            gm.ui.PressContinue();

            Check(gm.state == GameState.MiniQuest, "miniquest starts");
            Check(gm.QueueCount() == 2, "queue dequeued to 2 steps");

            gm.RequestPathfinding();
            Check(gm.PathCount() > 0, "miniquest path stack non-empty");
            yield return new WaitForSeconds(0.5f);
            yield return Shot((s + 1) + "d_miniquest_path");

            if (s == 0)
            {
                gm.StartAutoWalk();
                float t = 0;
                while ((gm.cat.IsAutoWalking() || gm.PathCount() > 0) && t < 8f)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
                yield return new WaitForSeconds(0.25f);
                gm.cat.TryInteract();
            }
            else
            {
                yield return InteractQuest(gm);
            }

            if (gm.ui.IsDialogOpen())
            {
                yield return new WaitForSeconds(1.8f);
                yield return Shot((s + 1) + "e_bonus_clue");
                gm.ui.PressContinue();
            }

            Check(gm.state == GameState.GoToHouse, "go to house after miniquest");
            Check(gm.QueueCount() == 1, "queue dequeued to 1 step");

            if (s == 0 || s == 3)
            {
                gm.RequestPathfinding();
                Check(gm.PathCount() > 0, "house path stack non-empty");
                yield return new WaitForSeconds(0.4f);
                yield return Shot((s + 1) + "f_house_path");
            }

            yield return EnterHouse(gm, gm.targetHouse);

            // ผ่านข้อความความทรงจำหลังเข้าบ้านถูก (หรือฉากจบด่าน 4)
            if (gm.ui.IsDialogOpen())
            {
                yield return new WaitForSeconds(1.8f);
                if (s == 3) yield return Shot("5_ending_story");
                gm.ui.PressContinue();
            }
        }

        Check(gm.state == GameState.Win, "win after main house");
        Check(gm.compassLeft == 0, "used 2 compass charges");
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("5_win");

        // --- รอบที่ 2: ทดสอบหัวใจ 2 ดวง + สุ่มบ้านไม่ซ้ำหลังเดิม ---
        gm.ui.PressOverlayButton();
        Check(gm.hp == 2, "hp resets to 2");
        Check(gm.targetHouse != firstHouseRound1, "replay randomizes different first house");
        yield return TalkToNpc(gm);
        gm.ui.Choose((gm.question.correctIndex + 1) % 4);
        Check(gm.hp == 1, "wrong #1 reduces hp to 1");
        yield return new WaitForSeconds(1.4f);
        yield return Shot("6_wrong_hp1");
        gm.ui.PressContinue();
        Check(gm.state == GameState.Question, "still in question with 1 hp left");

        gm.ui.Choose((gm.question.correctIndex + 1) % 4);
        Check(gm.hp == 0, "wrong #2 reduces hp to 0");
        yield return new WaitForSeconds(0.4f);
        gm.ui.PressContinue();
        Check(gm.state == GameState.GameOver, "2 wrong answers = game over");
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("7_gameover");

        // --- รอบที่ 3: ทดสอบเข้าผิดบ้าน 2 ครั้ง ---
        gm.ui.PressOverlayButton();
        yield return TalkToNpc(gm);
        gm.ui.Choose(gm.question.correctIndex);
        gm.ui.PressContinue();
        yield return InteractQuest(gm);
        if (gm.ui.IsDialogOpen()) gm.ui.PressContinue();

        House wrong = gm.normalHouses[0] == gm.targetHouse ? gm.normalHouses[1] : gm.normalHouses[0];
        yield return EnterHouse(gm, wrong);
        Check(gm.hp == 1 && gm.state == GameState.GoToHouse, "wrong house #1 keeps playing with 1 hp");
        yield return EnterHouse(gm, wrong);
        Check(gm.hp == 0 && gm.state == GameState.GameOver, "wrong house #2 = game over");
        yield return WaitOverlay(gm);

        gm.ui.GoToMenu();
        float wait = 0;
        while (FindAnyObjectByType<MainMenu>() == null && wait < 5)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        Check(FindAnyObjectByType<MainMenu>() != null, "back to menu");

        PlayerPrefs.DeleteKey("bestTime");
        PlayerPrefs.Save();
        Debug.Log(failed ? "AUTOPLAY FAIL" : "AUTOPLAY PASS");
        Application.Quit(failed ? 1 : 0);
    }

    IEnumerator WaitOverlay(GameManager gm)
    {
        float wait = 0;
        while (!gm.ui.overlayPanel.activeSelf && wait < 5)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        Check(gm.ui.overlayPanel.activeSelf, "overlay shows");
    }

    IEnumerator TalkToNpc(GameManager gm)
    {
        Vector3 npcPos = gm.npc.transform.position;
        Vector3 side = gm.cat.transform.position - npcPos;
        gm.cat.Teleport(npcPos + side, -side);
        yield return null;
        gm.cat.TryInteract();
    }

    IEnumerator InteractQuest(GameManager gm)
    {
        Vector3 qPos = gm.questObject.transform.position;
        Vector3[] dirs = { Vector3.down, Vector3.left, Vector3.right, Vector3.up };
        foreach (Vector3 d in dirs)
        {
            Vector3 stand = qPos + d;
            if (Physics2D.OverlapPoint(stand) == null)
            {
                gm.cat.Teleport(stand, -d);
                yield return null;
                gm.cat.TryInteract();
                yield break;
            }
        }
    }

    IEnumerator EnterHouse(GameManager gm, House house)
    {
        gm.cat.Teleport(house.door.position, Vector2.up);
        yield return null;
        gm.cat.TryInteract();
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        yield return null;
    }

    void Check(bool ok, string what)
    {
        if (!ok)
        {
            failed = true;
            Debug.LogError("AUTOPLAY expected: " + what);
        }
    }
}
