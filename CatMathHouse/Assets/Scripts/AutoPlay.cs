using System.Collections;
using System.IO;
using UnityEngine;

// บอทเทสต์ ทำงานเฉพาะตอนเปิดเกมแบบ:  CatMathHouse.exe -autoplay <โฟลเดอร์เก็บภาพ>
// เล่นชนะ 1 รอบ, ตอบผิด 1 รอบ, เข้าผิดบ้าน 1 รอบ แล้วเขียน PASS/FAIL ลง log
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
        DontDestroyOnLoad(bot.gameObject); // ต้องอยู่ต่อตอนเปลี่ยนจากฉากเมนูไปฉากเกม
    }

    IEnumerator Start()
    {
        MainMenu menu = FindAnyObjectByType<MainMenu>();
        Check(menu != null, "game opens at menu");
        yield return new WaitForSeconds(1f); // รอจอดำจางหาย
        yield return Shot("0_menu");
        menu.OpenHowTo();
        yield return Shot("0_howto");
        menu.CloseHowTo();
        menu.Play();

        GameManager gm = null;
        while (gm == null)
        {
            yield return null;
            gm = FindAnyObjectByType<GameManager>();
        }
        yield return new WaitForSeconds(0.8f);

        for (int s = 0; s < 4; s++)
        {
            Check(gm.state == GameState.FindNpc, "npc appears");
            yield return new WaitForSeconds(0.5f);
            yield return Shot((s + 1) + "a_npc");
            yield return TalkToNpc(gm);
            Check(gm.state == GameState.Question, "question opens");
            yield return new WaitForSeconds(1.5f); // รอข้อความพิมพ์ครบ
            yield return Shot((s + 1) + "b_question");
            gm.ui.Choose(gm.question.correctIndex);
            yield return new WaitForSeconds(0.25f); // ดาวกำลังแตก
            yield return Shot((s + 1) + "c_correct");
            gm.ui.PressContinue();
            Check(gm.state == GameState.GoToHouse, "go to house");
            yield return EnterHouse(gm, gm.targetHouse);
        }
        Check(gm.state == GameState.Win, "win after main house");
        yield return new WaitForSeconds(0.8f);
        yield return Shot("5_confetti");
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("5_win");

        gm.ui.PressOverlayButton();
        yield return TalkToNpc(gm);
        gm.ui.Choose((gm.question.correctIndex + 1) % 4);
        yield return new WaitForSeconds(0.1f);
        yield return Shot("6_wrong");
        gm.ui.PressContinue();
        Check(gm.state == GameState.GameOver, "wrong answer = game over");
        yield return WaitOverlay(gm);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("7_gameover");

        gm.ui.PressOverlayButton();
        yield return TalkToNpc(gm);
        gm.ui.Choose(gm.question.correctIndex);
        gm.ui.PressContinue();
        House wrong = gm.normalHouses[0] == gm.targetHouse ? gm.normalHouses[1] : gm.normalHouses[0];
        yield return EnterHouse(gm, wrong);
        Check(gm.state == GameState.GameOver, "wrong house = game over");
        yield return WaitOverlay(gm);

        gm.ui.GoToMenu();
        float wait = 0;
        while (FindAnyObjectByType<MainMenu>() == null && wait < 5)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        Check(FindAnyObjectByType<MainMenu>() != null, "back to menu");

        PlayerPrefs.DeleteKey("bestTime"); // ไม่ให้สถิติของบอทค้างอยู่ในเครื่อง
        Debug.Log(failed ? "AUTOPLAY FAIL" : "AUTOPLAY PASS");
        Application.Quit(failed ? 1 : 0);
    }

    // หน้าแพ้/ชนะขึ้นช้ากว่าเดิม (รอเอฟเฟกต์) เลยต้องรอให้ขึ้นก่อน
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
        Vector3 side = gm.cat.transform.position - npcPos; // แมวอยู่ข้าง NPC อยู่แล้ว
        gm.cat.Teleport(npcPos + side, -side);
        yield return null;
        gm.cat.TryInteract();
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
