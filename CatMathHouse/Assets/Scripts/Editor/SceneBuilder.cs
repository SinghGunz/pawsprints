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

// ตั้งค่า import ภาพ pixel art ใน Resources/Sprites ให้คมชัด (Point filter, 32 px ต่อช่อง)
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
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
    }
}

// เครื่องมือสร้างฉากเริ่มต้น ใช้สร้างฉาก Game + Menu, ทดสอบโจทย์, และ Build Windows / WebGL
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
        Tile treeApple = MakeTile("tree_apple", true);
        Tile water = MakeTile("water", true);
        Tile[] flowers = { MakeTile("flower_red", false), MakeTile("flower_blue", false), MakeTile("bush", false) };

        System.Random rnd = new System.Random(7);
        for (int x = 0; x < 17; x++)
            for (int y = 0; y < 13; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                ground.SetTile(cell, IsPath(x, y) ? path : grass[rnd.Next(3)]);
                if (x == 0 || y == 0 || x == 16 || y == 12)
                {
                    // มุมซ้ายล่างตกแต่งเป็นบ่อน้ำสีฟ้าใสสไตล์ cozy (เดินผ่านไม่ได้เหมือนขอบต้นไม้)
                    bool pondCorner = (x == 0 && y <= 3) || (y == 0 && x <= 2);
                    if (pondCorner) trees.SetTile(cell, water);
                    else trees.SetTile(cell, rnd.Next(4) == 0 ? treeApple : tree);
                }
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
        for (int i = 0; i < 26; i++)
        {
            int x = rnd.Next(1, 16), y = rnd.Next(1, 12);
            if (IsPath(x, y) || InHouse(x, y) || (Mathf.Abs(x - 8) <= 1 && Mathf.Abs(y - 6) <= 1)) continue;
            if (rnd.Next(5) == 0)
            {
                GameObject rock = MakeSprite("Rock", "rock", new Vector3(x, y, 0), 2, rocks.transform);
                rock.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
            }
            else decor.SetTile(new Vector3Int(x, y, 0), flowers[rnd.Next(flowers.Length)]);
        }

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
        npc.displayName = "คุณนกฮูก";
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

        // ปล่องไฟบ้านหลักมีควัน
        GameObject chimney = new GameObject("Chimney");
        chimney.transform.SetParent(main.transform);
        chimney.transform.localPosition = new Vector3(1.62f, 1.95f, 0);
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

        // พื้นหญ้าเต็มจอ (เอาภาพหญ้าพาสเทลมาปูซ้ำ)
        Image bg = Panel(root, "Background", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 900)).GetComponent<Image>();
        bg.sprite = Load("grass_0");
        bg.type = Image.Type.Tiled;
        bg.pixelsPerUnitMultiplier = 0.5f; // หญ้า 1 ช่องกว้าง 64 px
        Panel(root, "Shade", new Color(0.06f, 0.16f, 0.12f, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 900));

        // รูปตกแต่งสไตล์หมู่บ้าน cozy (ไม่เฉลยบ้านหลังสุดท้าย)
        Picture(root, "HouseImage", "house_red", new Vector2(-410, -45), new Vector2(260, 260));
        menu.owlImage = Picture(root, "OwlImage", "owl_0", new Vector2(515, -45), new Vector2(130, 130)).GetComponent<Image>();
        menu.owlFrames = new[] { Load("owl_0"), Load("owl_1") };
        menu.catImage = Picture(root, "CatImage", "cat_down_0", new Vector2(360, -90), new Vector2(150, 150));
        Picture(root, "TreeLeft", "tree_apple", new Vector2(-570, 240), new Vector2(128, 128));
        Picture(root, "TreeRight", "tree_apple", new Vector2(570, 240), new Vector2(128, 128));
        Picture(root, "BushLeft", "bush", new Vector2(-530, -190), new Vector2(90, 90));
        Picture(root, "BushRight", "bush", new Vector2(540, -195), new Vector2(90, 90));

        TMP_Text title = Label(root, "TitleText", 96, TextAlignmentOptions.Center, new Vector2(0, 230), new Vector2(1100, 130), new Color(1f, 0.85f, 0.45f), new Vector2(0.5f, 0.5f));
        title.text = UIManager.FixThai("แมวเหมียวหาบ้าน");
        title.outlineWidth = 0.25f;
        title.outlineColor = Color.black;
        title.gameObject.AddComponent<Bob>().height = 8;
        TMP_Text sub = Label(root, "SubText", 30, TextAlignmentOptions.Center, new Vector2(0, 140), new Vector2(1100, 50), Color.white, new Vector2(0.5f, 0.5f));
        sub.text = UIManager.FixThai("ตอบโจทย์ ทำมินิเควส ตีความคำใบ้ พาเจ้าเหมียวกลับบ้าน");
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
        foot.text = "GI262 Data Structure Final Project";

        // กล่องวิธีเล่น (ซ่อนไว้ กดปุ่มวิธีเล่นถึงจะขึ้น — ไม่เฉลยบ้านหลังสุดท้าย)
        RectTransform how = Panel(root, "HowToPanel", new Color(0.11f, 0.17f, 0.16f, 0.98f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 580));
        Outline howOut = how.gameObject.AddComponent<Outline>();
        howOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        howOut.effectDistance = new Vector2(3, -3);
        menu.howToPanel = how.gameObject;
        TMP_Text howTitle = Label(how, "HowTitle", 46, TextAlignmentOptions.Center, new Vector2(0, -18), new Vector2(900, 64), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 1));
        howTitle.text = UIManager.FixThai("วิธีเล่น");
        TMP_Text howText = Label(how, "HowText", 25, TextAlignmentOptions.TopLeft, new Vector2(46, -92), new Vector2(868, 360), Color.white, new Vector2(0, 1));
        howText.text = UIManager.FixThai(
            "1. เดินไปคุยกับคุณนกฮูก (กด E) แล้วตอบโจทย์คณิตศาสตร์\n" +
            "2. ตอบถูกจะได้รับ \"ปริศนาคำใบ้\" ให้สังเกตลักษณะบ้านเป้าหมายด้วยตัวเอง\n" +
            "3. ทำมินิเควสสุ่มบนแมพ (เก็บกุญแจ / ปลาทู / เปิดกล่องรับคำใบ้เสริม)\n" +
            "4. เดินไปยืนหน้าประตูบ้านตามคำใบ้แล้วกด E ให้ครบทั้ง 4 หลัง เพื่อกลับบ้านอย่างปลอดภัย\n" +
            "<color=#8FE8FF>นำทาง (Pathfinding):</color> กด P โชว์เส้นทาง Stack (มินิเควสฟรี, บ้านได้ 2 ครั้ง) แล้วกด Space เดินตามได้!\n" +
            "<color=#FF9088>หัวใจ 2 ดวง:</color> ตอบผิดหรือเข้าผิดบ้านลด 1 ดวง หัวใจหมด = เริ่มสุ่มใหม่\n\n" +
            "<color=#FFE07A>ปุ่ม:</color>  WASD เดิน   E คุย/เก็บ/เข้า   1-4 ตอบ   P นำทาง   Space เดินตาม   Esc เมนู");
        menu.closeHowToButton = MakeButton(how, "CloseButton", new Vector2(0, 26), new Vector2(260, 68), new Vector2(0.5f, 0), out t);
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
        var report = BuildPipeline.BuildPlayer(new[] { MenuPath, ScenePath }, "../Build/CatMathHouse.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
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
        // ใช้ไฟล์ฟอนต์ไทยที่ฝังอยู่ใน Assets/Fonts/ThaiFont.ttf (รองรับทั้ง Windows และ WebGL 100%)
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

        // Pre-bake ตัวอักษรภาษาไทย + อังกฤษ + สัญลักษณ์คณิตศาสตร์ลง Atlas ไว้ล่วงหน้าให้พร้อมเล่นบน WebGL ทันที
        StringBuilder sb = new StringBuilder();
        for (int c = 32; c <= 126; c++) sb.Append((char)c);
        for (int c = 0x0E01; c <= 0x0E5B; c++) sb.Append((char)c);
        sb.Append("×÷→←↑↓•–—\"\"''");
        font.TryAddCharacters(sb.ToString());
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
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
        ui.heartFull = Load("heart_full");
        ui.heartEmpty = Load("heart_empty");

        // แผงด้านซ้ายบน: ด่าน + หัวใจ 2 ดวง + คิวภารกิจ (Queue) + คำใบ้บ้าน (Dictionary) — สไตล์ Cozy Forest Teal
        RectTransform hud = Panel(root, "HUD", new Color(0.1f, 0.17f, 0.16f, 0.88f), new Vector2(0, 1), new Vector2(16, -6), new Vector2(688, 102));
        Outline hudOut = hud.gameObject.AddComponent<Outline>();
        hudOut.effectColor = new Color(0.52f, 0.84f, 0.48f, 0.85f);
        hudOut.effectDistance = new Vector2(2, -2);
        ui.stageText = Label(hud, "StageText", 23, TextAlignmentOptions.TopLeft, new Vector2(14, -7), new Vector2(180, 32), new Color(1f, 0.88f, 0.45f), new Vector2(0, 1));
        ui.heartIcons = new Image[2];
        for (int i = 0; i < 2; i++)
        {
            Image hImg = new GameObject("Heart" + (i + 1), typeof(Image)).GetComponent<Image>();
            hImg.transform.SetParent(hud, false);
            hImg.sprite = ui.heartFull;
            hImg.preserveAspect = true;
            Place(hImg.rectTransform, new Vector2(0, 1), new Vector2(198 + i * 36, -7), new Vector2(30, 28));
            ui.heartIcons[i] = hImg;
        }
        ui.queueText = Label(hud, "QueueText", 19, TextAlignmentOptions.TopLeft, new Vector2(280, -9), new Vector2(396, 30), new Color(0.66f, 0.94f, 0.98f), new Vector2(0, 1));
        ui.clueText = Label(hud, "ClueText", 18, TextAlignmentOptions.TopLeft, new Vector2(14, -41), new Vector2(660, 56), new Color(1f, 0.92f, 0.62f), new Vector2(0, 1));

        // แผงด้านขวาบน: ปุ่มควบคุม + ปุ่มเข็มทิศ Pathfinding (Stack) + เวลา
        RectTransform rightHud = Panel(root, "RightHUD", new Color(0.1f, 0.17f, 0.16f, 0.88f), new Vector2(1, 1), new Vector2(-16, -6), new Vector2(544, 102));
        Outline rOut = rightHud.gameObject.AddComponent<Outline>();
        rOut.effectColor = new Color(0.52f, 0.84f, 0.48f, 0.85f);
        rOut.effectDistance = new Vector2(2, -2);
        TMP_Text helpLbl = Label(rightHud, "HelpText", 17, TextAlignmentOptions.TopLeft, new Vector2(14, -8), new Vector2(516, 28), new Color(0.94f, 0.98f, 0.94f, 0.92f), new Vector2(0, 1));
        helpLbl.text = UIManager.FixThai("WASD เดิน  E คุย/เก็บ/เข้า  P นำทาง  Space เดินตาม  Esc เมนู");

        TMP_Text pt;
        ui.pathButton = MakeButton(rightHud, "PathButton", new Vector2(14, -42), new Vector2(246, 44), new Vector2(0, 1), out pt);
        pt.fontSize = 20;
        ui.pathButtonText = pt;

        ui.pathStatusText = Label(rightHud, "PathStatus", 17, TextAlignmentOptions.MidlineLeft, new Vector2(272, -40), new Vector2(168, 48), new Color(1f, 0.88f, 0.48f), new Vector2(0, 1));
        ui.timeText = Label(rightHud, "TimeText", 24, TextAlignmentOptions.MidlineRight, new Vector2(-14, -42), new Vector2(96, 44), new Color(1f, 0.88f, 0.45f), new Vector2(1, 1));

        ui.toastText = Label(root, "ToastText", 28, TextAlignmentOptions.Center, new Vector2(0, -114), new Vector2(1100, 56), Color.white, new Vector2(0.5f, 1));
        ui.toastText.outlineWidth = 0.25f;
        ui.toastText.outlineColor = Color.black;
        ui.toastText.text = "";
        ui.toastText.gameObject.AddComponent<UIPop>().duration = 0.2f;

        // กล่องบทสนทนาสไตล์ภาพที่ 3 (พื้นเข้มอมเขียว + ขอบเขียวอ่อนคมชัด + แท็กชื่อด้านบน)
        RectTransform dlg = Panel(root, "DialogPanel", new Color(0.11f, 0.17f, 0.16f, 0.96f), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1180, 255));
        Outline dlgOut = dlg.gameObject.AddComponent<Outline>();
        dlgOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        dlgOut.effectDistance = new Vector2(3, -3);
        ui.dialogPanel = dlg.gameObject;
        Image portrait = new GameObject("Portrait", typeof(Image)).GetComponent<Image>();
        portrait.transform.SetParent(dlg, false);
        portrait.sprite = Load("owl_0");
        portrait.preserveAspect = true;
        Place(portrait.rectTransform, new Vector2(0, 1), new Vector2(22, -18), new Vector2(164, 164));
        ui.portraitImage = portrait;
        ui.owlPortrait = Load("owl_0");
        ui.boxPortrait = Load("quest_box");

        // ป้ายชื่อตัวละคร (Name Tag Pill แบบภาพที่ 3)
        RectTransform nameTag = Panel(dlg, "NameTag", new Color(0.07f, 0.1f, 0.12f, 1f), new Vector2(0, 1), new Vector2(196, 18), new Vector2(230, 40));
        Outline ntOut = nameTag.gameObject.AddComponent<Outline>();
        ntOut.effectColor = new Color(0.58f, 0.88f, 0.48f);
        ntOut.effectDistance = new Vector2(2, -2);
        ui.nameText = Label(nameTag, "NameText", 24, TextAlignmentOptions.Center, Vector2.zero, new Vector2(220, 36), new Color(1f, 0.88f, 0.48f), new Vector2(0.5f, 0.5f));

        ui.bodyText = Label(dlg, "BodyText", 28, TextAlignmentOptions.TopLeft, new Vector2(196, -34), new Vector2(950, 138), Color.white, new Vector2(0, 1));
        ui.hintText = Label(dlg, "HintText", 20, TextAlignmentOptions.BottomRight, new Vector2(-20, 10), new Vector2(500, 30), new Color(0.8f, 0.95f, 0.82f, 0.78f), new Vector2(1, 0));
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

        // หน้าจอแพ้ / ชนะ
        RectTransform ov = Panel(root, "OverlayPanel", new Color(0.05f, 0.04f, 0.1f, 0.86f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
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
        RectTransform img = Panel(parent, name, new Color(0.98f, 0.68f, 0.32f), anchor, pos, size);
        Outline bOut = img.gameObject.AddComponent<Outline>();
        bOut.effectColor = new Color(0.11f, 0.12f, 0.17f);
        bOut.effectDistance = new Vector2(2, -2);
        Button b = img.gameObject.AddComponent<Button>();
        img.gameObject.AddComponent<ButtonBounce>();
        ColorBlock colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.87f, 0.58f);
        b.colors = colors;
        label = Label(img, "Text", 30, TextAlignmentOptions.Center, Vector2.zero, size, new Color(0.16f, 0.1f, 0.06f), new Vector2(0.5f, 0.5f));
        return b;
    }
}
