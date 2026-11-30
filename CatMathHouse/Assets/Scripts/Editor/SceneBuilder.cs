using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// ตั้งค่า import ภาพ pixel art ใน Resources/Sprites ให้คมชัด (Point filter, 64 px ต่อช่อง)
public class PixelSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Sprites")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        TextureImporterSettings s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
        ti.spritePixelsPerUnit = 64;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
    }
}

// เครื่องมือสร้างฉากเริ่มต้น: หมู่บ้านเมเปิ้ล + เมนูหลักภาพเต็มจอ + แผงปรับเสียง + Build Windows / WebGL
public static class SceneBuilder
{
    const string ProductName = "pawsprints";
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string MenuPath = "Assets/Scenes/Menu.unity";
    const string SpriteDir = "Assets/Resources/Sprites/";

    [MenuItem("CatMath/Import TMP Resources")]
    public static void ImportTMP()
    {
        if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
        AssetDatabase.Refresh();
    }

    [MenuItem("CatMath/Build Scene")]
    public static void BuildScene()
    {
        AssetDatabase.ImportAsset("Assets/Resources/Sprites", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        AssetDatabase.ImportAsset("Assets/Fonts", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Tiles");
        Directory.CreateDirectory("Assets/Fonts");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Object.DestroyImmediate(GameObject.Find("Directional Light"));

        Camera cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 8.1f;
        cam.transform.position = new Vector3(8, 6.85f, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.13f, 0.34f, 0.25f);

        // ---------- Tilemap หมู่บ้านเมเปิ้ล ----------
        GameObject grid = new GameObject("Grid", typeof(Grid));
        grid.transform.position = new Vector3(-0.5f, -0.5f, 0);
        Tilemap ground = MakeTilemap(grid, "Ground", 0);
        Tilemap decor = MakeTilemap(grid, "Decor", 1);
        Tilemap trees = MakeTilemap(grid, "Trees", 3);
        trees.gameObject.AddComponent<TilemapCollider2D>();

        Tile[] grass = { MakeTile("grass_0", false), MakeTile("grass_1", false), MakeTile("grass_2", false) };
        Tile path = MakeTile("path", false);
        Tile tree = MakeTile("tree", true);
        Tile treeApple = MakeTile("tree_apple", true);
        Tile treeSakura = MakeTile("tree_sakura", true);
        Tile water = MakeTile("water", true);
        Tile waterLily = MakeTile("water_lily", true);
        Tile flowerWhite = MakeTile("flower_red", false);
        Tile flowerColor = MakeTile("flower_blue", false);
        Tile mushroom = MakeTile("mushroom", false);

        System.Random rnd = new System.Random(19);
        for (int x = 0; x < 17; x++)
        {
            for (int y = 0; y < 13; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                ground.SetTile(cell, IsPath(x, y) ? path : grass[rnd.Next(3)]);

                if (x == 0 || y == 0 || x == 16 || y == 12)
                {
                    bool pondCorner = (x == 0 && y <= 3) || (y == 0 && x <= 2);
                    if (pondCorner)
                    {
                        bool hasLily = (x == 0 && y == 2) || (x == 2 && y == 0);
                        trees.SetTile(cell, hasLily ? waterLily : water);
                    }
                    else
                    {
                        int pick = rnd.Next(10);
                        Tile t = pick < 2 ? treeSakura : (pick < 5 ? treeApple : tree);
                        trees.SetTile(cell, t);
                    }
                }
            }
        }

        // ---------- บ้าน 4 หลัง ----------
        GameObject housesRoot = new GameObject("Houses");
        House red = MakeHouse(housesRoot, "บ้านหลังคาแดง", "house_red", 2, 8, 3, 3);
        House blue = MakeHouse(housesRoot, "บ้านหลังคาฟ้า", "house_blue", 12, 8, 3, 3);
        House hut = MakeHouse(housesRoot, "กระท่อมฟาง", "house_hut", 2, 2, 3, 3);
        House main = MakeHouse(housesRoot, "บ้านหลักสีม่วง", "house_main", 11, 2, 4, 4);
        main.isMainHouse = true;

        // ---------- พร็อพตกแต่งหมู่บ้านให้มีชีวิตชีวาไม่โล่ง (จัดวางไม่ขวางทางเดิน/ประตู) ----------
        GameObject propsRoot = new GameObject("VillageProps");

        // พร็อพที่มี collider (Pathfinding จะเดินอ้อมให้อย่างสวยงาม)
        PlaceSolidProp(propsRoot, "Sakura_North", "tree_sakura", 6, 10, 3);
        PlaceSolidProp(propsRoot, "Bush_North", "bush", 7, 10, 2);
        PlaceSolidProp(propsRoot, "Garden_North", "prop_garden", 8, 10, 2);
        PlaceSolidProp(propsRoot, "Lamp_North", "prop_lamp", 9, 10, 3);
        PlaceSolidProp(propsRoot, "Apple_North", "tree_apple", 10, 10, 3);

        PlaceSolidProp(propsRoot, "Lamp_RedHouse", "prop_lamp", 1, 9, 3);
        PlaceSolidProp(propsRoot, "Sign_Crossroad", "prop_sign", 5, 8, 3);
        PlaceSolidProp(propsRoot, "Garden_BlueHouse", "prop_garden", 11, 8, 2);
        PlaceSolidProp(propsRoot, "Sakura_East", "tree_sakura", 15, 9, 3);
        PlaceSolidProp(propsRoot, "Lamp_MainHouse", "prop_lamp", 15, 4, 3);
        PlaceSolidProp(propsRoot, "Bush_MainHouse", "bush", 15, 2, 2);
        PlaceSolidProp(propsRoot, "Rock_Pond", "rock", 1, 4, 2);
        PlaceSolidProp(propsRoot, "Garden_Hut", "prop_garden", 6, 2, 2);
        PlaceSolidProp(propsRoot, "Rock_South", "rock", 9, 2, 2);

        // ผ้าปูปิกนิกกลางลานหญ้า (ไม่มี collider แมวเดินผ่านได้)
        MakeSprite("PicnicBlanket", "prop_picnic", new Vector3(7.5f, 3.8f, 0), 1, propsRoot.transform);

        // ดอกไม้สีขาว, ดอกไม้สีพาสเทล และเห็ดจุดแดงกระจายทั่วหมู่บ้าน (ไม่มี collider)
        Vector2Int[] whiteFlowers = {
            new Vector2Int(5, 11), new Vector2Int(11, 11), new Vector2Int(1, 7), new Vector2Int(6, 7),
            new Vector2Int(10, 7), new Vector2Int(15, 7), new Vector2Int(5, 4), new Vector2Int(9, 4),
            new Vector2Int(10, 3), new Vector2Int(15, 1)
        };
        foreach (Vector2Int p in whiteFlowers) decor.SetTile(new Vector3Int(p.x, p.y, 0), flowerWhite);

        Vector2Int[] colorFlowers = {
            new Vector2Int(1, 11), new Vector2Int(7, 11), new Vector2Int(9, 11), new Vector2Int(15, 11),
            new Vector2Int(7, 8), new Vector2Int(9, 8), new Vector2Int(6, 5), new Vector2Int(10, 5),
            new Vector2Int(5, 2), new Vector2Int(7, 2)
        };
        foreach (Vector2Int p in colorFlowers) decor.SetTile(new Vector3Int(p.x, p.y, 0), flowerColor);

        Vector2Int[] mushrooms = {
            new Vector2Int(1, 5), new Vector2Int(1, 1), new Vector2Int(15, 10),
            new Vector2Int(8, 2), new Vector2Int(6, 9), new Vector2Int(15, 6)
        };
        foreach (Vector2Int p in mushrooms) decor.SetTile(new Vector3Int(p.x, p.y, 0), mushroom);

        // ---------- ตัวละคร & วัตถุมินิเควส ----------
        GameObject catStart = new GameObject("CatStart");
        catStart.transform.position = new Vector3(8, 6, 0);

        GameObject catGo = new GameObject("Cat");
        catGo.transform.position = new Vector3(8, 6, 0);
        Cat cat = catGo.AddComponent<Cat>();
        cat.body = MakeSprite("Body", "cat_down_0", new Vector3(8, 6, 0), 5, catGo.transform).transform;
        cat.downSprites = new[] { Load("cat_down_0"), Load("cat_down_1") };
        cat.upSprites = new[] { Load("cat_up_0"), Load("cat_up_1") };
        cat.sideSprites = new[] { Load("cat_side_0"), Load("cat_side_1") };

        GameObject npcGo = new GameObject("NPC_Owl");
        npcGo.transform.position = new Vector3(9, 6, 0);
        npcGo.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
        NPC npc = npcGo.AddComponent<NPC>();
        npc.displayName = "คุณลุงฮูก";
        npc.frames = new[] { Load("owl_0"), Load("owl_1") };
        npc.body = MakeSprite("Body", "owl_0", new Vector3(9, 6, 0), 4, npcGo.transform).transform;
        GameObject bubble = MakeSprite("Bubble", "bubble", new Vector3(9, 6.85f, 0), 6, npc.body);
        bubble.AddComponent<Bob>().height = 0.08f;

        GameObject questGo = new GameObject("QuestObject");
        questGo.transform.position = new Vector3(5, 6, 0);
        questGo.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
        QuestObject questObj = questGo.AddComponent<QuestObject>();
        questObj.displayName = "มินิเควส";
        questObj.body = MakeSprite("Body", "quest_key", new Vector3(5, 6, 0), 4, questGo.transform).transform;
        GameObject qBubble = MakeSprite("Bubble", "bubble", new Vector3(5, 6.85f, 0), 6, questObj.body);
        qBubble.AddComponent<Bob>().height = 0.08f;
        questGo.SetActive(false);

        // ปล่องไฟบ้านหลักมีควันลอยขึ้นฟ้า
        GameObject chimney = new GameObject("Chimney");
        chimney.transform.SetParent(main.transform);
        chimney.transform.localPosition = new Vector3(1.12f, 1.65f, 0);
        chimney.AddComponent<Chimney>();

        // ผีเสื้อบินเล่นในหมู่บ้าน (6 ตัว)
        for (int i = 0; i < 6; i++)
        {
            GameObject bf = MakeSprite("Butterfly", "butterfly_0", new Vector3(rnd.Next(2, 15), rnd.Next(2, 11), 0), 8, null);
            bf.AddComponent<Butterfly>().frames = new[] { Load("butterfly_0"), Load("butterfly_1") };
        }

        // เอฟเฟกต์ + เสียง
        Effects fx = new GameObject("Effects").AddComponent<Effects>();
        fx.cam = cam;
        fx.star = Load("fx_star");
        fx.heart = Load("fx_heart");
        fx.dust = Load("fx_dust");
        fx.smoke = Load("fx_smoke");
        fx.confetti = Load("fx_confetti");
        new GameObject("SoundManager").AddComponent<SoundManager>();

        // ---------- UI ----------
        TMP_FontAsset font = MakeThaiFont();
        UIManager ui = MakeUI(font);

        // ---------- GameManager ----------
        GameManager gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.cat = cat;
        gm.npc = npc;
        gm.questObject = questObj;
        gm.ui = ui;
        gm.catStart = catStart.transform;
        gm.normalHouses = new[] { red, blue, hut };
        gm.mainHouse = main;
        gm.keySprite = Load("quest_key");
        gm.fishSprite = Load("quest_fish");
        gm.boxSprite = Load("quest_box");
        gm.pathDotSprite = Load("path_dot");
        cat.gm = gm;
        ui.gm = gm;

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildMenu(font);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = ProductName;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
        Debug.Log("Scene saved: " + ScenePath);
    }

    static void PlaceSolidProp(GameObject parent, string name, string sprite, int x, int y, int order)
    {
        GameObject go = MakeSprite(name, sprite, new Vector3(x, y, 0), order, parent.transform);
        go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
    }

    // ---------- หน้าเมนูหลัก (Commercial Fullscreen Illustration + ปรับเสียง) ----------
    static void BuildMenu(TMP_FontAsset font)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Object.DestroyImmediate(GameObject.Find("Directional Light"));
        Camera cam = Camera.main;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.13f, 0.34f, 0.25f);

        uiFont = font;
        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        MainMenu menu = canvasGo.AddComponent<MainMenu>();

        // ภาพพื้นหลังเมนูหลักเต็มจอ (Cozy Pastel Pixel Art 1280x720)
        Image bg = Panel(root, "MenuBackdrop", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720)).GetComponent<Image>();
        bg.sprite = Load("menu_bg");
        bg.preserveAspect = false;

        // ป้ายชื่อเกมสไตล์ Cozy Plaque (คอนทราสต์คมชัดอ่านง่ายบนท้องฟ้าพาสเทล)
        RectTransform titleBox = Panel(root, "TitlePlaque", new Color(0.1f, 0.17f, 0.16f, 0.88f), new Vector2(0.5f, 0.5f), new Vector2(0, 212), new Vector2(720, 152));
        Outline tbOut = titleBox.gameObject.AddComponent<Outline>();
        tbOut.effectColor = new Color(1f, 0.86f, 0.45f);
        tbOut.effectDistance = new Vector2(3, -3);
        titleBox.gameObject.AddComponent<Bob>().height = 6;

        TMP_Text title = Label(titleBox, "TitleText", 76, TextAlignmentOptions.Center, new Vector2(0, 22), new Vector2(690, 96), new Color(1f, 0.9f, 0.46f), new Vector2(0.5f, 0.5f));
        title.text = ProductName;

        TMP_Text sub = Label(titleBox, "SubText", 25, TextAlignmentOptions.Center, new Vector2(0, -44), new Vector2(680, 42), new Color(0.92f, 0.99f, 0.92f), new Vector2(0.5f, 0.5f));
        sub.text = UIManager.FixThai("การผจญภัยของน้องส้มในหมู่บ้านเมเปิ้ล");

        // ปุ่มเมนูหลักตรงลานหญ้ากลางจอ
        TMP_Text t;
        menu.playButton = MakeButton(root, "PlayButton", new Vector2(0, 32), new Vector2(310, 70), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("เริ่มออกเดินทาง");
        menu.howToButton = MakeButton(root, "HowToButton", new Vector2(0, -52), new Vector2(310, 70), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("วิธีเล่น");
        menu.quitButton = MakeButton(root, "QuitButton", new Vector2(0, -136), new Vector2(310, 70), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("ออกจากเกม");

        menu.bestText = Label(root, "BestText", 24, TextAlignmentOptions.Center, new Vector2(0, -206), new Vector2(500, 38), new Color(0.11f, 0.17f, 0.16f), new Vector2(0.5f, 0.5f));

        RectTransform footBox = Panel(root, "FooterPlaque", new Color(0.1f, 0.17f, 0.16f, 0.82f), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(390, 34));
        TMP_Text foot = Label(footBox, "FooterText", 18, TextAlignmentOptions.Center, Vector2.zero, new Vector2(380, 30), new Color(0.92f, 0.98f, 0.92f), new Vector2(0.5f, 0.5f));
        foot.text = "GI262 Data Structure Final Project";

        // ปุ่มปรับเสียงมุมขวาบนหน้าเมนู
        TMP_Text audioBtnLbl;
        Button audioBtn = MakeButton(root, "AudioButton", new Vector2(-24, -22), new Vector2(142, 48), new Vector2(1, 1), out audioBtnLbl);
        audioBtnLbl.fontSize = 21;
        audioBtnLbl.text = UIManager.FixThai("เสียง");
        menu.audioPanel = MakeAudioPanel(root, audioBtn, audioBtnLbl);

        // กล่องวิธีเล่น (ไม่เฉลยบ้านหลังสุดท้าย)
        RectTransform how = Panel(root, "HowToPanel", new Color(0.11f, 0.17f, 0.16f, 0.97f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 580));
        Outline howOut = how.gameObject.AddComponent<Outline>();
        howOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        howOut.effectDistance = new Vector2(3, -3);
        menu.howToPanel = how.gameObject;
        TMP_Text howTitle = Label(how, "HowTitle", 46, TextAlignmentOptions.Center, new Vector2(0, -18), new Vector2(900, 64), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 1));
        howTitle.text = UIManager.FixThai("วิธีเล่น");
        TMP_Text howText = Label(how, "HowText", 24, TextAlignmentOptions.TopLeft, new Vector2(46, -92), new Vector2(868, 360), Color.white, new Vector2(0, 1));
        howText.text = UIManager.FixThai(
            "1. เดินไปคุยกับคุณลุงฮูก (กด E) แล้วตอบโจทย์คณิตศาสตร์\n" +
            "2. ตอบถูกจะได้รับ \"ปริศนาคำใบ้\" ให้สังเกตลักษณะบ้านเป้าหมายด้วยตัวเอง\n" +
            "3. ทำมินิเควสสุ่มในหมู่บ้าน (เก็บกุญแจผูกโบว์ / ปลาทูสด / เปิดกล่องคำใบ้เสริม)\n" +
            "4. เดินไปยืนหน้าประตูบ้านตามคำใบ้แล้วกด E สะสมความทรงจำครบ 4 ชิ้นเพื่อกลับบ้าน!\n" +
            "<color=#8FE8FF>นำทาง (Pathfinding):</color> กด P โชว์เส้นทาง Stack (มินิเควสฟรี, บ้านได้ 2 ครั้ง) แล้วกด Space เดินตามได้\n" +
            "<color=#FF9088>หัวใจ 2 ดวง:</color> ตอบผิดหรือเข้าผิดบ้านลด 1 ดวง หัวใจหมด = เริ่มสุ่มใหม่\n\n" +
            "<color=#FFE07A>ปุ่ม:</color>  WASD เดิน   E คุย/เก็บ/เข้า   1-4 ตอบ   P นำทาง   Space เดินตาม   M เสียง   Esc เมนู");
        menu.closeHowToButton = MakeButton(how, "CloseButton", new Vector2(0, 26), new Vector2(260, 68), new Vector2(0.5f, 0), out t);
        t.text = UIManager.FixThai("ปิด  [Esc]");
        how.gameObject.AddComponent<UIPop>();

        Panel(root, "Fader", Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000)).gameObject.AddComponent<Fader>();
        new GameObject("SoundManager").AddComponent<SoundManager>();

        EditorSceneManager.SaveScene(scene, MenuPath);
        Debug.Log("Scene saved: " + MenuPath);
    }

    // ---------- แผงตั้งค่าเสียง (ใช้ร่วมกันทั้งหน้าเมนูและในเกม) ----------
    static AudioPanel MakeAudioPanel(Transform root, Button toggleBtn, TMP_Text toggleLbl)
    {
        AudioPanel ap = root.gameObject.AddComponent<AudioPanel>();
        ap.toggleButton = toggleBtn;
        ap.toggleButtonText = toggleLbl;

        RectTransform p = Panel(root, "AudioSettingsPanel", new Color(0.11f, 0.17f, 0.16f, 0.97f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 340));
        Outline pOut = p.gameObject.AddComponent<Outline>();
        pOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        pOut.effectDistance = new Vector2(3, -3);
        ap.panel = p.gameObject;

        TMP_Text title = Label(p, "AudioTitle", 38, TextAlignmentOptions.Center, new Vector2(0, -16), new Vector2(520, 50), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 1));
        title.text = UIManager.FixThai("ตั้งค่าเสียง");

        // แถบปรับเสียง BGM
        TMP_Text bgmLbl = Label(p, "BgmLabel", 23, TextAlignmentOptions.MidlineLeft, new Vector2(34, -92), new Vector2(200, 36), Color.white, new Vector2(0, 1));
        bgmLbl.text = UIManager.FixThai("เพลงพื้นหลัง");
        ap.bgmSlider = MakeSlider(p, "BgmSlider", new Vector2(210, -96), new Vector2(240, 28), new Vector2(0, 1));
        ap.bgmValueText = Label(p, "BgmVal", 22, TextAlignmentOptions.MidlineRight, new Vector2(-34, -92), new Vector2(72, 36), new Color(1f, 0.88f, 0.48f), new Vector2(1, 1));

        // แถบปรับเสียง SFX
        TMP_Text sfxLbl = Label(p, "SfxLabel", 23, TextAlignmentOptions.MidlineLeft, new Vector2(34, -158), new Vector2(200, 36), Color.white, new Vector2(0, 1));
        sfxLbl.text = UIManager.FixThai("เสียงเอฟเฟกต์");
        ap.sfxSlider = MakeSlider(p, "SfxSlider", new Vector2(210, -162), new Vector2(240, 28), new Vector2(0, 1));
        ap.sfxValueText = Label(p, "SfxVal", 22, TextAlignmentOptions.MidlineRight, new Vector2(-34, -158), new Vector2(72, 36), new Color(1f, 0.88f, 0.48f), new Vector2(1, 1));

        TMP_Text mt, ct;
        ap.muteButton = MakeButton(p, "MuteButton", new Vector2(-120, 28), new Vector2(236, 58), new Vector2(0.5f, 0), out mt);
        mt.fontSize = 21;
        ap.muteButtonText = mt;

        ap.closeButton = MakeButton(p, "CloseAudioButton", new Vector2(138, 28), new Vector2(190, 58), new Vector2(0.5f, 0), out ct);
        ct.fontSize = 22;
        ct.text = UIManager.FixThai("ปิด  [Esc]");

        p.gameObject.AddComponent<UIPop>().duration = 0.2f;
        p.gameObject.SetActive(false);
        return ap;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        Place(rt, anchor, pos, size);

        // Track background
        RectTransform bg = Panel(go.transform, "Background", new Color(0.22f, 0.32f, 0.3f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 10));

        // Fill area
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.5f);
        faRt.anchorMax = new Vector2(1, 0.5f);
        faRt.sizeDelta = new Vector2(-16, 10);
        faRt.anchoredPosition = Vector2.zero;

        Image fillImg = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
        fillImg.transform.SetParent(fillArea.transform, false);
        fillImg.color = new Color(0.98f, 0.72f, 0.32f);
        RectTransform fRt = fillImg.rectTransform;
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;

        // Handle area
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.sizeDelta = new Vector2(-16, 0);
        haRt.anchoredPosition = Vector2.zero;

        Image handleImg = new GameObject("Handle", typeof(Image)).GetComponent<Image>();
        handleImg.transform.SetParent(handleArea.transform, false);
        handleImg.color = new Color(1f, 0.96f, 0.88f);
        Outline hOut = handleImg.gameObject.AddComponent<Outline>();
        hOut.effectColor = new Color(0.11f, 0.12f, 0.17f);
        hOut.effectDistance = new Vector2(2, -2);
        RectTransform hRt = handleImg.rectTransform;
        hRt.sizeDelta = new Vector2(22, 26);

        Slider slider = go.GetComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handleImg;
        return slider;
    }

    [MenuItem("CatMath/Build Windows")]
    public static void BuildWindows()
    {
        var report = BuildPipeline.BuildPlayer(new[] { MenuPath, ScenePath }, $"../Build/{ProductName}.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("Windows build result: " + report.summary.result);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    [MenuItem("CatMath/Build WebGL")]
    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        var report = BuildPipeline.BuildPlayer(new[] { MenuPath, ScenePath }, "../Build_WebGL", BuildTarget.WebGL, BuildOptions.None);
        Debug.Log("WebGL build result: " + report.summary.result);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    [MenuItem("CatMath/Test Math Questions")]
    public static void TestMath()
    {
        for (int level = 0; level < 4; level++)
            for (int i = 0; i < 2000; i++)
            {
                MathQuestion q = MathQuestion.Create(level);
                bool ok = q.choices[q.correctIndex] == q.answer && q.answer >= 0
                    && new System.Collections.Generic.HashSet<int>(q.choices).Count == 4;
                if (!ok)
                {
                    Debug.LogError("MATH TEST FAIL: " + q.text);
                    if (Application.isBatchMode) EditorApplication.Exit(1);
                    return;
                }
            }
        Debug.Log("MATH TEST PASS");
    }

    // ---------- helpers ----------
    static bool IsPath(int x, int y)
    {
        if ((y == 6 || y == 1) && x >= 3 && x <= 13) return true;
        if (x == 3 && y >= 1 && y <= 7) return true;
        return x == 13 && y == 7;
    }

    static Sprite Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
    }

    static Tile MakeTile(string sprite, bool solid)
    {
        string assetPath = "Assets/Tiles/" + sprite + ".asset";
        AssetDatabase.DeleteAsset(assetPath);
        Tile t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = Load(sprite);
        t.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(t, assetPath);
        return t;
    }

    static Tilemap MakeTilemap(GameObject grid, string name, int order)
    {
        GameObject go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    static GameObject MakeSprite(string name, string sprite, Vector3 pos, int order, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent);
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(sprite);
        sr.sortingOrder = order;
        return go;
    }

    static House MakeHouse(GameObject root, string name, string sprite, int x, int y, int w, int h)
    {
        Vector3 center = new Vector3(x + (w - 1) / 2f, y + (h - 1) / 2f, 0);
        GameObject go = MakeSprite(name, sprite, center, 2, root.transform);
        go.AddComponent<BoxCollider2D>().size = new Vector2(w, h);
        House house = go.AddComponent<House>();
        house.displayName = name;

        GameObject door = new GameObject("Door");
        door.transform.SetParent(go.transform);
        door.transform.position = new Vector3(x + w / 2, y - 1, 0);
        house.door = door.transform;
        return house;
    }

    static TMP_FontAsset MakeThaiFont()
    {
        string fontPath = "Assets/Fonts/Thai SDF.asset";
        AssetDatabase.DeleteAsset(fontPath);

        Font ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/ThaiFont.ttf");
        TMP_FontAsset font;
        if (ttf != null)
        {
            font = TMP_FontAsset.CreateFontAsset(ttf, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        }
        else
        {
            font = TMP_FontAsset.CreateFontAsset("Leelawadee UI", "Regular");
        }

        font.name = "Thai SDF";
        AssetDatabase.CreateAsset(font, fontPath);
        font.atlasTextures[0].name = "Thai SDF Atlas";
        font.material.name = "Thai SDF Material";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        AssetDatabase.AddObjectToAsset(font.material, font);

        StringBuilder sb = new StringBuilder();
        for (int c = 32; c <= 126; c++) sb.Append((char)c);
        for (int c = 0x0E01; c <= 0x0E5B; c++) sb.Append((char)c);
        sb.Append("×÷→←↑↓•–—\"\"''~");
        font.TryAddCharacters(sb.ToString());
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    // ---------- UI ในฉากเกม ----------
    static TMP_FontAsset uiFont;

    static UIManager MakeUI(TMP_FontAsset font)
    {
        uiFont = font;
        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        UIManager ui = canvasGo.AddComponent<UIManager>();
        ui.heartFull = Load("heart_full");
        ui.heartEmpty = Load("heart_empty");

        // แผงด้านซ้ายบน: ความทรงจำ + หัวใจ 2 ดวง + คิวภารกิจ (Queue) + ปริศนาคำใบ้ (Dictionary)
        RectTransform hud = Panel(root, "HUD", new Color(0.1f, 0.17f, 0.16f, 0.9f), new Vector2(0, 1), new Vector2(16, -6), new Vector2(688, 102));
        Outline hudOut = hud.gameObject.AddComponent<Outline>();
        hudOut.effectColor = new Color(0.52f, 0.84f, 0.48f, 0.88f);
        hudOut.effectDistance = new Vector2(2, -2);
        ui.stageText = Label(hud, "StageText", 22, TextAlignmentOptions.TopLeft, new Vector2(14, -7), new Vector2(190, 32), new Color(1f, 0.88f, 0.45f), new Vector2(0, 1));
        ui.heartIcons = new Image[2];
        for (int i = 0; i < 2; i++)
        {
            Image hImg = new GameObject("Heart" + (i + 1), typeof(Image)).GetComponent<Image>();
            hImg.transform.SetParent(hud, false);
            hImg.sprite = ui.heartFull;
            hImg.preserveAspect = true;
            Place(hImg.rectTransform, new Vector2(0, 1), new Vector2(204 + i * 36, -7), new Vector2(30, 28));
            ui.heartIcons[i] = hImg;
        }
        ui.queueText = Label(hud, "QueueText", 18, TextAlignmentOptions.TopLeft, new Vector2(284, -9), new Vector2(392, 30), new Color(0.66f, 0.94f, 0.98f), new Vector2(0, 1));
        ui.clueText = Label(hud, "ClueText", 18, TextAlignmentOptions.TopLeft, new Vector2(14, -41), new Vector2(660, 56), new Color(1f, 0.92f, 0.62f), new Vector2(0, 1));

        // แผงด้านขวาบน: ปุ่มควบคุม + ปุ่มเข็มทิศ Pathfinding (Stack) + ปุ่มปรับเสียง + เวลา
        RectTransform rightHud = Panel(root, "RightHUD", new Color(0.1f, 0.17f, 0.16f, 0.9f), new Vector2(1, 1), new Vector2(-16, -6), new Vector2(544, 102));
        Outline rOut = rightHud.gameObject.AddComponent<Outline>();
        rOut.effectColor = new Color(0.52f, 0.84f, 0.48f, 0.88f);
        rOut.effectDistance = new Vector2(2, -2);
        TMP_Text helpLbl = Label(rightHud, "HelpText", 16, TextAlignmentOptions.TopLeft, new Vector2(12, -8), new Vector2(520, 26), new Color(0.94f, 0.98f, 0.94f, 0.92f), new Vector2(0, 1));
        helpLbl.text = UIManager.FixThai("WASD เดิน  E คุย/เก็บ/เข้า  P นำทาง  Space เดินตาม  M เสียง  Esc เมนู");

        TMP_Text pt;
        ui.pathButton = MakeButton(rightHud, "PathButton", new Vector2(12, -42), new Vector2(214, 44), new Vector2(0, 1), out pt);
        pt.fontSize = 18;
        ui.pathButtonText = pt;

        ui.pathStatusText = Label(rightHud, "PathStatus", 16, TextAlignmentOptions.MidlineLeft, new Vector2(232, -40), new Vector2(132, 48), new Color(1f, 0.88f, 0.48f), new Vector2(0, 1));

        TMP_Text audioLbl;
        Button audioBtn = MakeButton(rightHud, "AudioButton", new Vector2(368, -42), new Vector2(84, 44), new Vector2(0, 1), out audioLbl);
        audioLbl.fontSize = 18;
        audioLbl.text = UIManager.FixThai("เสียง");

        ui.timeText = Label(rightHud, "TimeText", 22, TextAlignmentOptions.MidlineRight, new Vector2(-12, -42), new Vector2(78, 44), new Color(1f, 0.88f, 0.45f), new Vector2(1, 1));

        // แถบ Toast มีพื้นหลังเข้มคมชัด อ่านง่ายเหนือยอดไม้
        RectTransform toastBox = Panel(root, "ToastPanel", new Color(0.1f, 0.17f, 0.16f, 0.92f), new Vector2(0.5f, 1), new Vector2(0, -114), new Vector2(780, 44));
        Outline toastOut = toastBox.gameObject.AddComponent<Outline>();
        toastOut.effectColor = new Color(1f, 0.88f, 0.48f, 0.9f);
        toastOut.effectDistance = new Vector2(2, -2);
        toastBox.gameObject.AddComponent<UIPop>().duration = 0.18f;
        ui.toastPanel = toastBox.gameObject;
        ui.toastText = Label(toastBox, "ToastText", 22, TextAlignmentOptions.Center, Vector2.zero, new Vector2(760, 40), Color.white, new Vector2(0.5f, 0.5f));
        ui.toastText.text = "";
        toastBox.gameObject.SetActive(false);

        // กล่องบทสนทนาสไตล์ภาพที่ 3 + Portrait ใหญ่ 3 ตัวละคร (น้องส้ม / คุณลุงฮูก / กล่องปริศนา)
        RectTransform dlg = Panel(root, "DialogPanel", new Color(0.11f, 0.17f, 0.16f, 0.96f), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1180, 255));
        Outline dlgOut = dlg.gameObject.AddComponent<Outline>();
        dlgOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        dlgOut.effectDistance = new Vector2(3, -3);
        ui.dialogPanel = dlg.gameObject;

        Image portrait = new GameObject("Portrait", typeof(Image)).GetComponent<Image>();
        portrait.transform.SetParent(dlg, false);
        portrait.sprite = Load("portrait_owl");
        portrait.preserveAspect = true;
        Place(portrait.rectTransform, new Vector2(0, 1), new Vector2(18, -14), new Vector2(174, 174));
        ui.portraitImage = portrait;
        ui.catPortrait = Load("portrait_cat");
        ui.owlPortrait = Load("portrait_owl");
        ui.boxPortrait = Load("portrait_box");

        RectTransform nameTag = Panel(dlg, "NameTag", new Color(0.07f, 0.11f, 0.12f, 1f), new Vector2(0, 1), new Vector2(204, 18), new Vector2(240, 40));
        Outline ntOut = nameTag.gameObject.AddComponent<Outline>();
        ntOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        ntOut.effectDistance = new Vector2(2, -2);
        ui.nameText = Label(nameTag, "NameText", 24, TextAlignmentOptions.Center, Vector2.zero, new Vector2(230, 36), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 0.5f));

        ui.bodyText = Label(dlg, "BodyText", 27, TextAlignmentOptions.TopLeft, new Vector2(204, -34), new Vector2(944, 138), Color.white, new Vector2(0, 1));
        ui.hintText = Label(dlg, "HintText", 20, TextAlignmentOptions.BottomRight, new Vector2(-20, 10), new Vector2(500, 30), new Color(0.8f, 0.95f, 0.82f, 0.78f), new Vector2(1, 0));
        ui.choiceButtons = new Button[4];
        ui.choiceTexts = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            TMP_Text t;
            ui.choiceButtons[i] = MakeButton(dlg, "Choice" + (i + 1), new Vector2(204 + i * 228, 28), new Vector2(210, 60), new Vector2(0, 0), out t);
            ui.choiceButtons[i].gameObject.AddComponent<UIPop>().delay = 0.15f + i * 0.07f;
            ui.choiceTexts[i] = t;
        }
        dlg.gameObject.AddComponent<UIPop>().duration = 0.2f;
        dlg.gameObject.SetActive(false);

        // หน้าจอแพ้ / ชนะ
        RectTransform ov = Panel(root, "OverlayPanel", new Color(0.06f, 0.1f, 0.1f, 0.88f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
        ui.overlayPanel = ov.gameObject;
        ui.overlayTitle = Label(ov, "TitleText", 68, TextAlignmentOptions.Center, new Vector2(0, 120), new Vector2(1200, 120), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 0.5f));
        ui.overlayTitle.outlineWidth = 0.25f;
        ui.overlayTitle.outlineColor = Color.black;
        ui.overlayTitle.gameObject.AddComponent<UIPop>().duration = 0.35f;
        ui.overlayText = Label(ov, "InfoText", 29, TextAlignmentOptions.Center, new Vector2(0, -10), new Vector2(1100, 140), Color.white, new Vector2(0.5f, 0.5f));
        TMP_Text bt;
        ui.overlayButton = MakeButton(ov, "StartButton", new Vector2(0, -150), new Vector2(320, 76), new Vector2(0.5f, 0.5f), out bt);
        ui.overlayButtonText = bt;
        ui.menuButton = MakeButton(ov, "MenuButton", new Vector2(0, -245), new Vector2(320, 76), new Vector2(0.5f, 0.5f), out bt);
        bt.text = UIManager.FixThai("กลับเมนูหลัก  [Esc]");

        // แผงปรับเสียงอยู่เหนือ Dialog/Overlay เพื่อปรับได้ทุกเมื่อ
        ui.audioPanel = MakeAudioPanel(root, audioBtn, audioLbl);

        // จอแดงแว้บตอนผิด กับจอดำตอนเปลี่ยนฉาก (อยู่บนสุด)
        ui.flashImage = Panel(root, "Flash", new Color(1, 0.2f, 0.2f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000)).GetComponent<Image>();
        ui.flashImage.raycastTarget = false;
        Panel(root, "Fader", Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000)).gameObject.AddComponent<Fader>();
        return ui;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static RectTransform Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.color = color;
        Place(img.rectTransform, anchor, pos, size);
        return img.rectTransform;
    }

    static TMP_Text Label(Transform parent, string name, int size, TextAlignmentOptions align, Vector2 pos, Vector2 box, Color color, Vector2 anchor)
    {
        TextMeshProUGUI t = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        t.font = uiFont;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        Place(t.rectTransform, anchor, pos, box);
        return t;
    }

    static Button MakeButton(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 anchor, out TMP_Text label)
    {
        RectTransform img = Panel(parent, name, new Color(0.98f, 0.68f, 0.32f), anchor, pos, size);
        Outline bOut = img.gameObject.AddComponent<Outline>();
        bOut.effectColor = new Color(0.11f, 0.12f, 0.17f);
        bOut.effectDistance = new Vector2(2, -2);
        Button b = img.gameObject.AddComponent<Button>();
        img.gameObject.AddComponent<ButtonBounce>();
        ColorBlock colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.87f, 0.58f);
        b.colors = colors;
        label = Label(img, "Text", 28, TextAlignmentOptions.Center, Vector2.zero, size, new Color(0.16f, 0.1f, 0.06f), new Vector2(0.5f, 0.5f));
        return b;
    }
}
