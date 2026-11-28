using System.Collections;
using System.IO;
using UnityEngine;

// บอทเทสต์ CatMathHouse 2.0 ทำงานเมื่อเปิดเกมแบบ:  CatMathHouse.exe -autoplay <โฟลเดอร์เก็บภาพ>
// ทดสอบครบทุกฟีเจอร์: เมนู HD-2D Twilight, บทนำ, โจทย์จับเวลา + คอมโบ, วิญญาณพายุ Queue (1->2->3 ตัว),
// สกิล Dash [Shift] + i-frames, ปลาทูหนี/กล่องฟื้นพลัง, Pathfinding Stack อ้อมเขาวงกต, แรงก์ S-C, และหัวใจ 3 ดวง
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

        // --- รอบที่ 1: เล่นผ่านทั้ง 4 ด่าน (วิญญาณพายุ 1->2->3, จับเวลา, Dash, มินิเควส, Pathfinding เขาวงกต, แรงก์) ---
        House firstHouseRound1 = gm.targetHouse;
        Check(gm.hp == 3, "starts with 3 hearts");

        for (int s = 0; s < 4; s++)
        {
            int expectedHazards = s == 0 ? 1 : (s == 1 ? 2 : 3);
            Check(gm.state == GameState.FindNpc, "stage " + (s + 1) + " npc appears");
            Check(gm.QueueCount() == 3, "stage " + (s + 1) + " queue has 3 steps");
            Check(gm.ActiveHazardCount() == expectedHazards, "stage " + (s + 1) + " has " + expectedHazards + " storm spirits");
            yield return new WaitForSeconds(0.5f);
            yield return Shot((s + 1) + "a_npc");

            // ทดสอบสกิล Dash [Shift] ในด่าน 1 (พุ่งลง 2 ช่องสู่ทางโล่งกลางหมู่บ้าน)
            if (s == 0)
            {
                gm.cat.Teleport(new Vector3(8, 6, 0), Vector2.down);
                yield return null;
                bool dashed = gm.cat.TryDash();
                Check(dashed, "cat dash skill triggers");
                Check(gm.cat.IsInvincible(), "cat dash grants i-frames");
                yield return new WaitForSeconds(0.12f);
                yield return Shot("1a_dash");
                yield return new WaitForSeconds(0.35f);
            }

            yield return TalkToNpc(gm);
            Check(gm.state == GameState.Question, "question opens");
            Check(gm.ui.timerBarRoot != null && gm.ui.timerBarRoot.activeSelf, "question countdown bar visible");
            yield return new WaitForSeconds(1.4f);
            yield return Shot((s + 1) + "b_question");

            gm.ui.Choose(gm.question.correctIndex);
            Check(gm.score > 0 && gm.combo == s + 1, "score & combo increase on correct answer");
            yield return new WaitForSeconds(2.2f);
            yield return Shot((s + 1) + "c_clue");
            gm.ui.PressContinue();

            Check(gm.state == GameState.MiniQuest, "miniquest starts");
            Check(gm.QueueCount() == 2, "queue dequeued to 2 steps");

            gm.RequestPathfinding();
            Check(gm.PathCount() > 0, "miniquest path stack non-empty");
            yield return new WaitForSeconds(0.45f);
            yield return Shot((s + 1) + "d_miniquest_path");

            if (s == 0 && gm.questObject.kind != QuestKind.Fish)
            {
                // ให้แมวเดินตาม Stack อัตโนมัติ (อมตะชั่วคราวระหว่างเทสต์เดินอัตโนมัติกันวิญญาณชนกลางทาง)
                gm.cat.TriggerHitInvincibility(6f);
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

            if (gm.state == GameState.MiniQuest)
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
                gm.cat.Teleport(new Vector3(8, 6, 0), Vector2.down);
                yield return null;
                gm.RequestPathfinding();
                Check(gm.PathCount() > 0, "house path stack non-empty");
                yield return new WaitForSeconds(0.45f);
                yield return Shot((s + 1) + "f_house_path");
            }

            yield return EnterHouse(gm, gm.targetHouse);

            if (gm.ui.IsDialogOpen())
            {
                yield return new WaitForSeconds(1.8f);
                if (s == 3) yield return Shot("5_ending_story");
                gm.ui.PressContinue();
            }
        }

        Check(gm.state == GameState.Win, "win after main house");
        Check(gm.compassLeft == 0, "used 2 compass charges");
        string rank = gm.CalculateRank();
        Check(rank == "S" || rank == "A" || rank == "B" || rank == "C", "valid final rank: " + rank);
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("5_win");

        // --- รอบที่ 2: ทดสอบหัวใจ 3 ดวง + วิญญาณพายุชนลด 1 ดวง + ตอบผิดจน GameOver + สุ่มบ้านไม่ซ้ำ ---
        gm.ui.PressOverlayButton();
        Check(gm.hp == 3, "hp resets to 3");
        Check(gm.targetHouse != firstHouseRound1, "replay randomizes different first house");

        // ทดสอบโดนวิญญาณพายุชน 1 ครั้ง -> เหลือ 2 หัวใจ + อมตะกันชนซ้ำ
        gm.cat.ResetSkills();
        gm.OnHitByHazard(gm.hazards[0]);
        Check(gm.hp == 2, "hazard hit reduces hp to 2");
        gm.OnHitByHazard(gm.hazards[0]);
        Check(gm.hp == 2, "hit i-frames block immediate double-hit");

        yield return TalkToNpc(gm);
        gm.ui.Choose((gm.question.correctIndex + 1) % 4);
        Check(gm.hp == 1, "wrong answer reduces hp to 1");
        yield return new WaitForSeconds(1.3f);
        yield return Shot("6_wrong_hp1");
        gm.ui.PressContinue();
        Check(gm.state == GameState.Question, "still in question with 1 hp left");

        gm.ui.Choose((gm.question.correctIndex + 1) % 4);
        Check(gm.hp == 0, "last wrong reduces hp to 0");
        yield return new WaitForSeconds(0.4f);
        gm.ui.PressContinue();
        Check(gm.state == GameState.GameOver, "0 hp = game over");
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("7_gameover");

        // กลับเมนูหลักและตรวจสอบว่าป้ายสถิติทำงานแล้วล้าง PlayerPrefs เพื่อความสะอาด
        gm.ui.GoToMenu();
        float wait = 0;
        while (FindAnyObjectByType<MainMenu>() == null && wait < 5)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        Check(FindAnyObjectByType<MainMenu>() != null, "back to menu");
        yield return new WaitForSeconds(0.5f);
        yield return Shot("8_menu_with_rank");

        PlayerPrefs.DeleteKey("bestTime");
        PlayerPrefs.DeleteKey("bestScore");
        PlayerPrefs.DeleteKey("bestRank");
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
        gm.cat.TriggerHitInvincibility(2f);
        Vector3 npcPos = gm.npc.transform.position;
        Vector3[] dirs = { Vector3.left, Vector3.right, Vector3.down, Vector3.up };
        foreach (Vector3 d in dirs)
        {
            Vector3 stand = npcPos + d;
            if (Physics2D.OverlapPoint(stand) == null)
            {
                gm.cat.Teleport(stand, -d);
                yield return null;
                gm.cat.TryInteract();
                yield break;
            }
        }
    }

    IEnumerator InteractQuest(GameManager gm)
    {
        gm.cat.TriggerHitInvincibility(4f);
        for (int attempt = 0; attempt < 6 && gm.state == GameState.MiniQuest; attempt++)
        {
            gm.questObject.fleeLeft = 0; // ป้องกันบอทไล่ไม่จบในโหมดเทเลพอร์ต
            Vector3 qPos = gm.questObject.transform.position;
            Vector3[] dirs = { Vector3.down, Vector3.left, Vector3.right, Vector3.up };
            foreach (Vector3 d in dirs)
            {
                Vector3 stand = qPos + d;
                if (stand.x >= 1 && stand.x <= 15 && stand.y >= 1 && stand.y <= 11 && Physics2D.OverlapPoint(stand) == null)
                {
                    gm.cat.Teleport(stand, -d);
                    yield return null;
                    gm.cat.TryInteract();
                    break;
                }
            }
            yield return new WaitForSeconds(0.25f);
        }
    }

    IEnumerator EnterHouse(GameManager gm, House house)
    {
        gm.cat.TriggerHitInvincibility(2f);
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
