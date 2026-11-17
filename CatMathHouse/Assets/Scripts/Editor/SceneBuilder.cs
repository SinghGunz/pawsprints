using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// ตั้งค่า import ภาพ pixel art ใน Resources/Sprites ให้คมชัด (Point filter, 16 px ต่อช่อง)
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
        s.spriteMeshType = SpriteMeshType.FullRect; // ให้ปูภาพซ้ำ (Tiled) ในหน้าเมนูได้
        ti.SetTextureSettings(s);
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
    }
}

// เครื่องมือสร้างฉากเริ่มต้น ใช้ครั้งเดียวตอนตั้งโปรเจค หลังจากนั้นแก้ในฉากได้เลย
public static class SceneBuilder
{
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
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Tiles");
        Directory.CreateDirectory("Assets/Fonts");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Object.DestroyImmediate(GameObject.Find("Directional Light"));

        Camera cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 7.6f;
        cam.transform.position = new Vector3(8, 6.6f, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.13f, 0.27f, 0.15f);

        // ---------- Tilemap ----------
        GameObject grid = new GameObject("Grid", typeof(Grid));
        grid.transform.position = new Vector3(-0.5f, -0.5f, 0); // ให้กลางช่องตรงกับเลขจำนวนเต็ม
        Tilemap ground = MakeTilemap(grid, "Ground", 0);
        Tilemap decor = MakeTilemap(grid, "Decor", 1);
        Tilemap trees = MakeTilemap(grid, "Trees", 3);
        trees.gameObject.AddComponent<TilemapCollider2D>();

        Tile[] grass = { MakeTile("grass_0", false), MakeTile("grass_1", false), MakeTile("grass_2", false) };
        Tile path = MakeTile("path", false);
        Tile tree = MakeTile("tree", true);
        Tile[] flowers = { MakeTile("flower_red", false), MakeTile("flower_blue", false) };

        System.Random rnd = new System.Random(7);
        for (int x = 0; x < 17; x++)
            for (int y = 0; y < 13; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                ground.SetTile(cell, IsPath(x, y) ? path : grass[rnd.Next(3)]);
                if (x == 0 || y == 0 || x == 16 || y == 12) trees.SetTile(cell, tree);
            }

        // ---------- บ้าน ----------
        GameObject housesRoot = new GameObject("Houses");
        House red = MakeHouse(housesRoot, "บ้านหลังคาแดง", "house_red", 2, 8, 3, 3);
        House blue = MakeHouse(housesRoot, "บ้านหลังคาฟ้า", "house_blue", 12, 8, 3, 3);
        House hut = MakeHouse(housesRoot, "กระท่อมฟาง", "house_hut", 2, 2, 3, 3);
        House main = MakeHouse(housesRoot, "บ้านหลักสีม่วง", "house_main", 11, 2, 5, 4);
        main.isMainHouse = true;

        // ---------- ของตกแต่ง ----------
        GameObject rocks = new GameObject("Rocks");
        for (int i = 0; i < 18; i++)
        {
            int x = rnd.Next(1, 16), y = rnd.Next(1, 12);
            if (IsPath(x, y) || InHouse(x, y) || (Mathf.Abs(x - 8) <= 1 && Mathf.Abs(y - 6) <= 1)) continue;
            if (rnd.Next(3) == 0)
            {
                GameObject rock = MakeSprite("Rock", "rock", new Vector3(x, y, 0), 2, rocks.transform);
                rock.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
            }
            else decor.SetTile(new Vector3Int(x, y, 0), flowers[rnd.Next(2)]);
        }

        // ---------- ตัวละคร ----------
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
        npc.displayName = "คุณนกฮูก";
        npc.frames = new[] { Load("owl_0"), Load("owl_1") };
        npc.body = MakeSprite("Body", "owl_0", new Vector3(9, 6, 0), 4, npcGo.transform).transform;
        GameObject bubble = MakeSprite("Bubble", "bubble", new Vector3(9, 6.85f, 0), 6, npc.body);
        bubble.AddComponent<Bob>().height = 0.08f;

        // ปล่องไฟบ้านหลักมีควัน
        GameObject chimney = new GameObject("Chimney");
        chimney.transform.SetParent(main.transform);
        chimney.transform.localPosition = new Vector3(1.56f, 2.0f, 0);
        chimney.AddComponent<Chimney>();

        // ผีเสื้อบินเล่นในแมพ
        for (int i = 0; i < 4; i++)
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
        gm.ui = ui;
        gm.catStart = catStart.transform;
        gm.normalHouses = new[] { red, blue, hut };
        gm.mainHouse = main;
        cat.gm = gm;
        ui.gm = gm;

        EditorSceneManager.SaveScene(scene, ScenePath);
        BuildMenu(font);
        // ฉาก 0 = เมนู (เปิดเกมมาเจอก่อน), ฉาก 1 = เกม
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "CatMathHouse";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
        Debug.Log("Scene saved: " + ScenePath);
    }

    // ---------- หน้าเมนูหลัก ----------
    static void BuildMenu(TMP_FontAsset font)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Object.DestroyImmediate(GameObject.Find("Directional Light"));
        Camera cam = Camera.main;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.13f, 0.27f, 0.15f);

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

        // พื้นหญ้าเต็มจอ (เอาภาพหญ้ามาปูซ้ำ)
        Image bg = Panel(root, "Background", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 900)).GetComponent<Image>();
        bg.sprite = Load("grass_0");
        bg.type = Image.Type.Tiled;
        bg.pixelsPerUnitMultiplier = 1.5f; // หญ้า 1 ช่องกว้างประมาณ 64 px
        Panel(root, "Shade", new Color(0, 0, 0, 0.35f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 900));

        // รูปตกแต่ง
        Picture(root, "HouseImage", "house_main", new Vector2(-400, -40), new Vector2(300, 240));
        menu.owlImage = Picture(root, "OwlImage", "owl_0", new Vector2(510, -40), new Vector2(120, 120)).GetComponent<Image>();
        menu.owlFrames = new[] { Load("owl_0"), Load("owl_1") };
        menu.catImage = Picture(root, "CatImage", "cat_down_0", new Vector2(360, -90), new Vector2(150, 150));
        Picture(root, "TreeLeft", "tree", new Vector2(-580, 250), new Vector2(110, 110));
        Picture(root, "TreeRight", "tree", new Vector2(580, 250), new Vector2(110, 110));

        TMP_Text title = Label(root, "TitleText", 96, TextAlignmentOptions.Center, new Vector2(0, 230), new Vector2(1100, 130), new Color(1f, 0.85f, 0.45f), new Vector2(0.5f, 0.5f));
        title.text = UIManager.FixThai("แมวเหมียวหาบ้าน");
        title.outlineWidth = 0.25f;
        title.outlineColor = Color.black;
        title.gameObject.AddComponent<Bob>().height = 8;
        TMP_Text sub = Label(root, "SubText", 30, TextAlignmentOptions.Center, new Vector2(0, 140), new Vector2(1100, 50), Color.white, new Vector2(0.5f, 0.5f));
        sub.text = UIManager.FixThai("ตอบโจทย์เลขให้ถูก พาเจ้าแมวเหมียวกลับบ้าน");
        sub.outlineWidth = 0.2f;
        sub.outlineColor = Color.black;

        TMP_Text t;
        menu.playButton = MakeButton(root, "PlayButton", new Vector2(0, 30), new Vector2(340, 80), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("เริ่มเล่น");
        menu.howToButton = MakeButton(root, "HowToButton", new Vector2(0, -70), new Vector2(340, 80), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("วิธีเล่น");
        menu.quitButton = MakeButton(root, "QuitButton", new Vector2(0, -170), new Vector2(340, 80), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("ออกจากเกม");

        menu.bestText = Label(root, "BestText", 26, TextAlignmentOptions.Center, new Vector2(0, -250), new Vector2(600, 40), new Color(1f, 0.85f, 0.45f), new Vector2(0.5f, 0.5f));
        menu.bestText.outlineWidth = 0.2f;
        menu.bestText.outlineColor = Color.black;

        TMP_Text foot = Label(root, "FooterText", 20, TextAlignmentOptions.Center, new Vector2(0, -320), new Vector2(1000, 30), new Color(1, 1, 1, 0.7f), new Vector2(0.5f, 0.5f));
        foot.text = "GI262 Final Project";

        // กล่องวิธีเล่น (ซ่อนไว้ กดปุ่มวิธีเล่นถึงจะขึ้น)
        RectTransform how = Panel(root, "HowToPanel", new Color(0.12f, 0.09f, 0.16f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 560));
        how.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.85f, 0.45f);
        menu.howToPanel = how.gameObject;
        TMP_Text howTitle = Label(how, "HowTitle", 48, TextAlignmentOptions.Center, new Vector2(0, -20), new Vector2(860, 70), new Color(1f, 0.85f, 0.45f), new Vector2(0.5f, 1));
        howTitle.text = UIManager.FixThai("วิธีเล่น");
        TMP_Text howText = Label(how, "HowText", 28, TextAlignmentOptions.TopLeft, new Vector2(50, -100), new Vector2(800, 330), Color.white, new Vector2(0, 1));
        howText.text = UIManager.FixThai(
            "1. เดินไปคุยกับคุณนกฮูก แล้วตอบโจทย์เลข\n" +
            "2. ตอบถูก คุณนกฮูกจะบอกว่าต้องไปบ้านไหน\n" +
            "3. ไปยืนหน้าประตูบ้านหลังนั้นแล้วกด E\n" +
            "4. ผ่านให้ครบ 4 หลัง หลังสุดท้ายคือบ้านหลักสีม่วง\n" +
            "<color=#FF8A7A>ตอบผิด หรือเข้าผิดบ้าน = แพ้ ต้องเริ่มใหม่</color>\n\n" +
            "<color=#FFD27A>ปุ่ม:</color>  WASD เดิน   E คุย/เข้าบ้าน   1-4 ตอบ   Esc เมนู");
        menu.closeHowToButton = MakeButton(how, "CloseButton", new Vector2(0, 30), new Vector2(260, 70), new Vector2(0.5f, 0), out t);
        t.text = UIManager.FixThai("ปิด  [Esc]");
        how.gameObject.AddComponent<UIPop>();

        Panel(root, "Fader", Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000)).gameObject.AddComponent<Fader>();
        new GameObject("SoundManager").AddComponent<SoundManager>();

        EditorSceneManager.SaveScene(scene, MenuPath);
        Debug.Log("Scene saved: " + MenuPath);
    }

    static RectTransform Picture(Transform parent, string name, string sprite, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = Load(sprite);
        img.preserveAspect = true;
        Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        return img.rectTransform;
    }

    [MenuItem("CatMath/Build Windows")]
    public static void BuildWindows()
    {
        var report = BuildPipeline.BuildPlayer(new[] { MenuPath, ScenePath },"../Build/CatMathHouse.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("Build result: " + report.summary.result);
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

    static bool InHouse(int x, int y)
    {
        return (x >= 1 && x <= 5 && y >= 7 && y <= 11) || (x >= 11 && x <= 15 && y >= 7 && y <= 11)
            || (x >= 1 && x <= 5 && y >= 1 && y <= 5) || (x >= 10 && y <= 6);
    }

    static Sprite Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
    }

    static Tile MakeTile(string sprite, bool solid)
    {
        Tile t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = Load(sprite);
        t.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(t, "Assets/Tiles/" + sprite + ".asset");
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
        // ใช้ฟอนต์ Leelawadee UI ของ Windows (โหมด DynamicOS ไม่ต้อง copy ไฟล์ฟอนต์มาใส่โปรเจค)
        // TextMeshPro วางวรรณยุกต์ซ้อนสระ (ที่, เริ่ม) ได้ถูกต้อง ต่างจาก Text แบบเก่า
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset("Leelawadee UI", "Regular");
        if (font == null) font = TMP_FontAsset.CreateFontAsset("Tahoma", "Regular");
        font.name = "Thai SDF";
        AssetDatabase.CreateAsset(font, "Assets/Fonts/Thai SDF.asset");
        font.atlasTextures[0].name = "Thai SDF Atlas";
        font.material.name = "Thai SDF Material";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        AssetDatabase.AddObjectToAsset(font.material, font);
        return font;
    }

    // ---------- UI ----------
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

        RectTransform hud = Panel(root, "HUD", new Color(0, 0, 0, 0.55f), new Vector2(0, 1), new Vector2(20, -20), new Vector2(430, 86));
        ui.stageText = Label(hud, "StageText", 28, TextAlignmentOptions.TopLeft, new Vector2(16, -8), new Vector2(400, 40), Color.yellow, new Vector2(0, 1));
        ui.goalText = Label(hud, "GoalText", 22, TextAlignmentOptions.TopLeft, new Vector2(16, -48), new Vector2(400, 36), Color.white, new Vector2(0, 1));

        RectTransform help = Panel(root, "Help", new Color(0, 0, 0, 0.55f), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(420, 50));
        Label(help, "HelpText", 22, TextAlignmentOptions.Center, Vector2.zero, new Vector2(420, 50), Color.white, new Vector2(0.5f, 0.5f)).text = "WASD เดิน   E คุย/เข้าบ้าน   Esc เมนู";

        ui.toastText = Label(root, "ToastText", 30, TextAlignmentOptions.Center, new Vector2(0, -130), new Vector2(900, 60), Color.white, new Vector2(0.5f, 1));
        ui.toastText.outlineWidth = 0.25f;
        ui.toastText.outlineColor = Color.black;
        ui.toastText.text = "";
        ui.toastText.gameObject.AddComponent<UIPop>().duration = 0.2f;

        RectTransform timePanel = Panel(root, "TimePanel", new Color(0, 0, 0, 0.55f), new Vector2(1, 1), new Vector2(-20, -80), new Vector2(200, 46));
        ui.timeText = Label(timePanel, "TimeText", 26, TextAlignmentOptions.Center, Vector2.zero, new Vector2(200, 46), Color.yellow, new Vector2(0.5f, 0.5f));

        // กล่องบทสนทนา
        RectTransform dlg = Panel(root, "DialogPanel", new Color(0.12f, 0.09f, 0.16f, 0.94f), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1180, 250));
        dlg.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.85f, 0.45f);
        ui.dialogPanel = dlg.gameObject;
        Image portrait = new GameObject("Portrait", typeof(Image)).GetComponent<Image>();
        portrait.transform.SetParent(dlg, false);
        portrait.sprite = Load("owl_0");
        Place(portrait.rectTransform, new Vector2(0, 1), new Vector2(24, -24), new Vector2(150, 150));
        ui.nameText = Label(dlg, "NameText", 26, TextAlignmentOptions.TopLeft, new Vector2(196, -16), new Vector2(400, 36), new Color(1f, 0.85f, 0.45f), new Vector2(0, 1));
        ui.bodyText = Label(dlg, "BodyText", 30, TextAlignmentOptions.TopLeft, new Vector2(196, -56), new Vector2(950, 110), Color.white, new Vector2(0, 1));
        ui.hintText = Label(dlg, "HintText", 20, TextAlignmentOptions.BottomRight, new Vector2(-20, 12), new Vector2(500, 30), new Color(1, 1, 1, 0.6f), new Vector2(1, 0));
        ui.choiceButtons = new Button[4];
        ui.choiceTexts = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            TMP_Text t;
            ui.choiceButtons[i] = MakeButton(dlg, "Choice" + (i + 1), new Vector2(196 + i * 230, 30), new Vector2(210, 60), new Vector2(0, 0), out t);
            ui.choiceButtons[i].gameObject.AddComponent<UIPop>().delay = 0.15f + i * 0.07f; // ปุ่มเด้งขึ้นทีละอัน
            ui.choiceTexts[i] = t;
        }
        dlg.gameObject.AddComponent<UIPop>().duration = 0.2f;
        dlg.gameObject.SetActive(false);

        // หน้าจอเริ่ม / แพ้ / ชนะ
        RectTransform ov = Panel(root, "OverlayPanel", new Color(0.05f, 0.04f, 0.1f, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
        ui.overlayPanel = ov.gameObject;
        ui.overlayTitle = Label(ov, "TitleText", 72, TextAlignmentOptions.Center, new Vector2(0, 120), new Vector2(1200, 120), new Color(1f, 0.85f, 0.45f), new Vector2(0.5f, 0.5f));
        ui.overlayTitle.outlineWidth = 0.2f;
        ui.overlayTitle.outlineColor = Color.black;
        ui.overlayTitle.gameObject.AddComponent<UIPop>().duration = 0.35f;
        ui.overlayText = Label(ov, "InfoText", 30, TextAlignmentOptions.Center, new Vector2(0, -10), new Vector2(1100, 140), Color.white, new Vector2(0.5f, 0.5f));
        TMP_Text bt;
        ui.overlayButton = MakeButton(ov, "StartButton", new Vector2(0, -150), new Vector2(320, 76), new Vector2(0.5f, 0.5f), out bt);
        ui.overlayButtonText = bt;
        ui.menuButton = MakeButton(ov, "MenuButton", new Vector2(0, -245), new Vector2(320, 76), new Vector2(0.5f, 0.5f), out bt);
        bt.text = UIManager.FixThai("กลับเมนูหลัก  [Esc]");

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
        RectTransform img = Panel(parent, name, new Color(0.95f, 0.62f, 0.3f), anchor, pos, size);
        Button b = img.gameObject.AddComponent<Button>();
        img.gameObject.AddComponent<ButtonBounce>();
        ColorBlock colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
        b.colors = colors;
        label = Label(img, "Text", 30, TextAlignmentOptions.Center, Vector2.zero, size, new Color(0.2f, 0.1f, 0.05f), new Vector2(0.5f, 0.5f));
        return b;
    }
}
