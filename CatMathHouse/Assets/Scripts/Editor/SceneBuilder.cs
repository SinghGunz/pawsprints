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

// ตั้งค่า import ภาพใน Resources/Sprites (Point filter สำหรับ pixel art + 9-slice border สำหรับ UI RPG)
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

        bool smooth = assetPath.Contains("glow_") || assetPath.Contains("vignette");
        ti.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;

        // 9-slice borders สำหรับชุด Pixel-Art RPG UI
        if (assetPath.Contains("ui_panel_wood")) ti.spriteBorder = new Vector4(18, 18, 18, 18);
        else if (assetPath.Contains("ui_panel_dark")) ti.spriteBorder = new Vector4(16, 16, 16, 16);
        else if (assetPath.Contains("ui_panel_inset")) ti.spriteBorder = new Vector4(14, 14, 14, 14);
        else if (assetPath.Contains("ui_btn_")) ti.spriteBorder = new Vector4(14, 14, 14, 14);
        else if (assetPath.Contains("ui_bar_track")) ti.spriteBorder = new Vector4(8, 8, 8, 8);
        else if (assetPath.Contains("ui_bar_fill")) ti.spriteBorder = new Vector4(6, 6, 6, 6);
    }
}

// เครื่องมือสร้างฉาก pawsprints 2.0 (Handcrafted Pixel RPG UI + Live Pixel-Art Twilight Diorama Menu)
public static class SceneBuilder
{
    const string ProductName = "pawsprints";
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string MenuPath = "Assets/Scenes/Menu.unity";
    const string SpriteDir = "Assets/Resources/Sprites/";

    static readonly Color BgTwilight = new Color(0.11f, 0.09f, 0.16f);
    static readonly Color AccentGold = new Color(1f, 0.87f, 0.44f);
    static readonly Color AccentCream = new Color(0.97f, 0.94f, 0.88f);
    static readonly Color AccentMint = new Color(0.62f, 0.96f, 0.86f);
    static readonly Color InkDark = new Color(0.15f, 0.08f, 0.06f);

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
        cam.orthographicSize = 8.0f;
        cam.transform.position = new Vector3(8, 6.65f, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgTwilight;

        // ---------- Tilemap หมู่บ้านเมเปิ้ลยามสนธยา ----------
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

        System.Random rnd = new System.Random(29);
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
                        Tile t = pick < 3 ? treeSakura : (pick < 6 ? treeApple : tree);
                        trees.SetTile(cell, t);
                    }
                }
            }
        }

        // ---------- บ้าน 4 หลัง + แสงหน้าบ้าน ----------
        GameObject housesRoot = new GameObject("Houses");
        House red = MakeHouse(housesRoot, "บ้านหลังคาแดง", "house_red", 2, 8, 3, 3);
        House blue = MakeHouse(housesRoot, "บ้านหลังคาฟ้า", "house_blue", 12, 8, 3, 3);
        House hut = MakeHouse(housesRoot, "กระท่อมฟาง", "house_hut", 2, 2, 3, 3);
        House main = MakeHouse(housesRoot, "บ้านหลักสีม่วง", "house_main", 11, 2, 4, 4);
        main.isMainHouse = true;

        // ---------- หมู่บ้านกึ่งเขาวงกต (Mini-Maze) ----------
        GameObject propsRoot = new GameObject("VillageProps");

        PlaceSolidProp(propsRoot, "MapleCrimson_N1", "tree_sakura", 6, 10, 3);
        PlaceSolidProp(propsRoot, "Hedge_N1", "hedge", 7, 10, 2);
        PlaceSolidProp(propsRoot, "Hedge_N2", "hedge", 9, 10, 2);
        PlaceSolidProp(propsRoot, "MapleGold_N2", "tree_apple", 10, 10, 3);
        PlaceSolidProp(propsRoot, "Garden_N", "prop_garden", 7, 9, 2);
        PlaceLampProp(propsRoot, "Lamp_North", 9, 9);

        PlaceSolidProp(propsRoot, "Sign_Crossroad", "prop_sign", 6, 6, 3);

        PlaceSolidProp(propsRoot, "Hedge_West", "hedge", 2, 5, 2);
        PlaceSolidProp(propsRoot, "Fence_West", "fence", 4, 5, 2);
        PlaceLampProp(propsRoot, "Lamp_RedHouse", 1, 9);
        PlaceLampProp(propsRoot, "Lamp_WestLane", 1, 6);
        PlaceSolidProp(propsRoot, "Rock_Pond", "rock", 1, 4, 2);

        PlaceSolidProp(propsRoot, "Fence_East", "fence", 12, 6, 2);
        PlaceSolidProp(propsRoot, "Hedge_East", "hedge", 14, 6, 2);
        PlaceSolidProp(propsRoot, "MapleCrimson_E", "tree_sakura", 15, 9, 3);
        PlaceLampProp(propsRoot, "Lamp_EastLane", 15, 7);
        PlaceLampProp(propsRoot, "Lamp_MainHouse", 15, 3);
        PlaceSolidProp(propsRoot, "Bush_MainHouse", "bush", 15, 2, 2);

        PlaceSolidProp(propsRoot, "Hedge_S1", "hedge", 6, 3, 2);
        PlaceSolidProp(propsRoot, "Fence_S1", "fence", 7, 3, 2);
        PlaceSolidProp(propsRoot, "Hedge_S2", "hedge", 9, 3, 2);
        PlaceSolidProp(propsRoot, "Garden_S", "prop_garden", 7, 2, 2);
        PlaceLampProp(propsRoot, "Lamp_SouthGarden", 8, 2);
        PlaceSolidProp(propsRoot, "Rock_South", "rock", 9, 2, 2);

        Vector2Int[] whiteFlowers = {
            new Vector2Int(1, 11), new Vector2Int(6, 11), new Vector2Int(10, 11), new Vector2Int(15, 11),
            new Vector2Int(1, 7), new Vector2Int(4, 7), new Vector2Int(11, 7), new Vector2Int(15, 5),
            new Vector2Int(6, 4), new Vector2Int(9, 4)
        };
        foreach (Vector2Int p in whiteFlowers) decor.SetTile(new Vector3Int(p.x, p.y, 0), flowerWhite);

        Vector2Int[] colorFlowers = {
            new Vector2Int(5, 11), new Vector2Int(8, 11), new Vector2Int(11, 11),
            new Vector2Int(1, 8), new Vector2Int(8, 9), new Vector2Int(15, 8),
            new Vector2Int(4, 1), new Vector2Int(6, 2), new Vector2Int(15, 1)
        };
        foreach (Vector2Int p in colorFlowers) decor.SetTile(new Vector3Int(p.x, p.y, 0), flowerColor);

        Vector2Int[] mushrooms = {
            new Vector2Int(1, 5), new Vector2Int(1, 1), new Vector2Int(15, 10),
            new Vector2Int(15, 6), new Vector2Int(6, 9), new Vector2Int(8, 3)
        };
        foreach (Vector2Int p in mushrooms) decor.SetTile(new Vector3Int(p.x, p.y, 0), mushroom);

        // ---------- ตัวละคร, NPC, มินิเควส ----------
        GameObject catStart = new GameObject("CatStart");
        catStart.transform.position = new Vector3(8, 6, 0);

        GameObject catGo = new GameObject("Cat");
        catGo.transform.position = new Vector3(8, 6, 0);
        Cat cat = catGo.AddComponent<Cat>();
        cat.body = MakeSprite("Body", "cat_down_0", new Vector3(8, 6, 0), 5, catGo.transform).transform;
        cat.downSprites = new[] { Load("cat_down_0"), Load("cat_down_1") };
        cat.upSprites = new[] { Load("cat_up_0"), Load("cat_up_1") };
        cat.sideSprites = new[] { Load("cat_side_0"), Load("cat_side_1") };
        AddGlow(catGo.transform, "glow_amber", 4, 1.4f, new Color(1f, 0.88f, 0.6f, 0.34f));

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
        AddGlow(questGo.transform, "glow_amber", 3, 1.15f, new Color(1f, 0.92f, 0.55f, 0.42f));
        questGo.SetActive(false);

        // ---------- วิญญาณพายุลาดตระเวน 3 ตัว (Circular Queue) ----------
        GameObject hazardsRoot = new GameObject("StormSpirits");
        PatrolHazard h1 = MakeHazard(hazardsRoot, "StormSpirit_Central", 2.15f, new[]
        {
            new Vector2Int(5, 7), new Vector2Int(10, 7), new Vector2Int(10, 5), new Vector2Int(5, 5)
        });
        PatrolHazard h2 = MakeHazard(hazardsRoot, "StormSpirit_South", 2.35f, new[]
        {
            new Vector2Int(5, 1), new Vector2Int(10, 1), new Vector2Int(10, 4), new Vector2Int(5, 4)
        });
        PatrolHazard h3 = MakeHazard(hazardsRoot, "StormSpirit_North", 2.5f, new[]
        {
            new Vector2Int(5, 8), new Vector2Int(11, 8), new Vector2Int(11, 11), new Vector2Int(5, 11)
        });

        GameObject chimney = new GameObject("Chimney");
        chimney.transform.SetParent(main.transform);
        chimney.transform.localPosition = new Vector3(1.12f, 1.65f, 0);
        chimney.AddComponent<Chimney>();

        for (int i = 0; i < 8; i++)
        {
            GameObject ff = MakeSprite("Firefly_" + i, "butterfly_0", new Vector3(rnd.Next(2, 15), rnd.Next(2, 11), 0), 8, null);
            Butterfly b = ff.AddComponent<Butterfly>();
            b.frames = new[] { Load("butterfly_0"), Load("butterfly_1") };
            b.speed = 0.85f + (i % 3) * 0.25f;
        }

        Effects fx = new GameObject("Effects").AddComponent<Effects>();
        fx.cam = cam;
        fx.star = Load("fx_star");
        fx.heart = Load("fx_heart");
        fx.dust = Load("fx_dust");
        fx.smoke = Load("fx_smoke");
        fx.confetti = Load("fx_confetti");
        new GameObject("SoundManager").AddComponent<SoundManager>();

        // ---------- UI (Handcrafted 9-Slice Pixel RPG UI) ----------
        TMP_FontAsset font = MakeThaiFont();
        UIManager ui = MakeUI(font);

        GameManager gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.cat = cat;
        gm.npc = npc;
        gm.questObject = questObj;
        gm.ui = ui;
        gm.catStart = catStart.transform;
        gm.normalHouses = new[] { red, blue, hut };
        gm.mainHouse = main;
        gm.hazards = new[] { h1, h2, h3 };
        gm.keySprite = Load("quest_key");
        gm.fishSprite = Load("quest_fish");
        gm.boxSprite = Load("quest_box");
        gm.pathDotSprite = Load("path_dot");

        cat.gm = gm;
        questObj.gm = gm;
        ui.gm = gm;
        h1.gm = gm;
        h2.gm = gm;
        h3.gm = gm;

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

    static PatrolHazard MakeHazard(GameObject parent, string name, float speed, Vector2Int[] waypoints)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = new Vector3(waypoints[0].x, waypoints[0].y, 0);
        PatrolHazard ph = go.AddComponent<PatrolHazard>();
        ph.speed = speed;
        ph.waypoints = waypoints;
        ph.frames = new[] { Load("enemy_0"), Load("enemy_1") };
        ph.body = MakeSprite("Body", "enemy_0", go.transform.position, 5, go.transform).transform;
        AddGlow(go.transform, "glow_purple", 4, 1.35f, new Color(0.72f, 0.36f, 1f, 0.55f));
        go.SetActive(false);
        return ph;
    }

    static void PlaceSolidProp(GameObject parent, string name, string sprite, int x, int y, int order)
    {
        GameObject go = MakeSprite(name, sprite, new Vector3(x, y, 0), order, parent.transform);
        go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
    }

    static void PlaceLampProp(GameObject parent, string name, int x, int y)
    {
        GameObject go = MakeSprite(name, "prop_lamp", new Vector3(x, y, 0), 3, parent.transform);
        go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
        AddGlow(go.transform, "glow_amber", 7, 1.85f, new Color(1f, 0.84f, 0.48f, 0.52f), new Vector3(0, 0.15f, 0));
    }

    static void AddGlow(Transform parent, string spriteName, int order, float scale, Color tint, Vector3 offset = default)
    {
        GameObject glow = new GameObject("Glow_" + spriteName);
        glow.transform.SetParent(parent, false);
        glow.transform.localPosition = offset;
        glow.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
        sr.sprite = Load(spriteName);
        sr.color = tint;
        sr.sortingOrder = order;
    }

    // ---------- หน้าเมนูหลักแบบ Live Pixel-Art Diorama (100% Real In-Game Pixel Art — Zero AI Gloss!) ----------
    static void BuildMenu(TMP_FontAsset font)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Object.DestroyImmediate(GameObject.Find("Directional Light"));

        // กล้อง 20 x 11.25 หน่วยโลก = 1280 x 720 ที่ 64 PPU พอดีเป๊ะ!
        Camera cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 5.625f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgTwilight;

        // เอฟเฟกต์ (รองรับควันปล่องไฟบ้านหลักในฉากปกด้วย!)
        Effects fx = new GameObject("Effects").AddComponent<Effects>();
        fx.cam = cam;
        fx.smoke = Load("fx_smoke");
        fx.dust = Load("fx_dust");
        fx.star = Load("fx_star");
        fx.heart = Load("fx_heart");
        fx.confetti = Load("fx_confetti");

        // ฉากไดโอรามาหมู่บ้านพิกเซลจริงเคลื่อนไหวได้
        GameObject diorama = new GameObject("MenuDiorama");
        MakeSprite("SkyVista", "menu_bg", Vector3.zero, 0, diorama.transform);

        // ฝั่งซ้าย: บ้านหลังคาแดง + ต้นเมเปิ้ล + รั้ว + โคมไฟแสงอุ่น
        GameObject leftHouse = MakeSprite("MenuHouseRed", "house_red", new Vector3(-6.2f, -1.6f, 0), 3, diorama.transform);
        leftHouse.transform.localScale = Vector3.one * 1.32f;
        AddGlow(leftHouse.transform, "glow_amber", 2, 2.2f, new Color(1f, 0.78f, 0.42f, 0.34f), new Vector3(0, -0.55f, 0));

        GameObject lt1 = MakeSprite("MenuMapleL1", "tree_sakura", new Vector3(-8.85f, -1.55f, 0), 4, diorama.transform);
        lt1.transform.localScale = Vector3.one * 1.45f;
        GameObject lt2 = MakeSprite("MenuMapleL2", "tree_apple", new Vector3(-3.95f, -1.75f, 0), 2, diorama.transform);
        lt2.transform.localScale = Vector3.one * 1.2f;
        GameObject lt3 = MakeSprite("MenuPineL3", "tree", new Vector3(-9.25f, -3.2f, 0), 5, diorama.transform);
        lt3.transform.localScale = Vector3.one * 1.3f;

        MakeSprite("MenuFenceL1", "fence", new Vector3(-8.1f, -3.55f, 0), 4, diorama.transform).transform.localScale = Vector3.one * 1.15f;
        MakeSprite("MenuFenceL2", "fence", new Vector3(-7.0f, -3.55f, 0), 4, diorama.transform).transform.localScale = Vector3.one * 1.15f;
        MakeSprite("MenuGardenL", "prop_garden", new Vector3(-4.5f, -3.15f, 0), 4, diorama.transform).transform.localScale = Vector3.one * 1.15f;

        GameObject lampL = MakeSprite("MenuLampL", "prop_lamp", new Vector3(-4.65f, -3.65f, 0), 5, diorama.transform);
        lampL.transform.localScale = Vector3.one * 1.25f;
        AddGlow(lampL.transform, "glow_amber", 6, 2.1f, new Color(1f, 0.84f, 0.46f, 0.56f), new Vector3(0, 0.16f, 0));

        // ฝั่งขวา: บ้านหลักสีม่วง + ควันปล่องไฟลอยจริง + ต้นเมเปิ้ล + พุ่มไม้ + โคมไฟ
        GameObject rightHouse = MakeSprite("MenuHouseMain", "house_main", new Vector3(6.2f, -1.35f, 0), 3, diorama.transform);
        rightHouse.transform.localScale = Vector3.one * 1.18f;
        AddGlow(rightHouse.transform, "glow_amber", 2, 2.5f, new Color(1f, 0.78f, 0.42f, 0.36f), new Vector3(0, -0.75f, 0));
        GameObject menuChimney = new GameObject("MenuChimney");
        menuChimney.transform.SetParent(rightHouse.transform, false);
        menuChimney.transform.localPosition = new Vector3(1.1f, 1.6f, 0);
        menuChimney.AddComponent<Chimney>().interval = 0.65f;

        GameObject rt1 = MakeSprite("MenuMapleR1", "tree_apple", new Vector3(8.95f, -1.55f, 0), 4, diorama.transform);
        rt1.transform.localScale = Vector3.one * 1.45f;
        GameObject rt2 = MakeSprite("MenuPineR2", "tree", new Vector3(3.45f, -1.85f, 0), 2, diorama.transform);
        rt2.transform.localScale = Vector3.one * 1.2f;
        MakeSprite("MenuHedgeR", "hedge", new Vector3(8.55f, -3.55f, 0), 4, diorama.transform).transform.localScale = Vector3.one * 1.18f;
        MakeSprite("MenuSignR", "prop_sign", new Vector3(4.25f, -3.2f, 0), 4, diorama.transform).transform.localScale = Vector3.one * 1.2f;

        GameObject lampR = MakeSprite("MenuLampR", "prop_lamp", new Vector3(7.45f, -3.75f, 0), 5, diorama.transform);
        lampR.transform.localScale = Vector3.one * 1.25f;
        AddGlow(lampR.transform, "glow_amber", 6, 2.1f, new Color(1f, 0.84f, 0.46f, 0.56f), new Vector3(0, 0.16f, 0));

        // ตัวละครจริงบนถนนหินหน้าหมู่บ้าน: น้องส้ม, คุณลุงฮูก และวิญญาณพายุแอบลอยอยู่ไกลๆ
        GameObject worldCatGo = MakeSprite("MenuCat", "cat_side_0", new Vector3(4.55f, -4.15f, 0), 6, diorama.transform);
        worldCatGo.transform.localScale = Vector3.one * 1.38f;
        SpriteRenderer worldCatSr = worldCatGo.GetComponent<SpriteRenderer>();
        worldCatSr.flipX = true; // หันหน้าเข้าหาถนนกลางหมู่บ้านอย่างน่ารัก!
        AddGlow(worldCatGo.transform, "glow_amber", 5, 1.4f, new Color(1f, 0.88f, 0.58f, 0.32f));

        GameObject worldOwlGo = MakeSprite("MenuOwl", "owl_0", new Vector3(5.95f, -4.05f, 0), 6, diorama.transform);
        worldOwlGo.transform.localScale = Vector3.one * 1.35f;
        SpriteRenderer worldOwlSr = worldOwlGo.GetComponent<SpriteRenderer>();

        GameObject worldSpiritGo = MakeSprite("MenuSpirit", "enemy_0", new Vector3(-3.35f, -3.35f, 0), 5, diorama.transform);
        worldSpiritGo.transform.localScale = Vector3.one * 1.15f;
        SpriteRenderer worldSpiritSr = worldSpiritGo.GetComponent<SpriteRenderer>();
        AddGlow(worldSpiritGo.transform, "glow_purple", 4, 1.35f, new Color(0.72f, 0.36f, 1f, 0.52f));

        // หิ่งห้อยแสงทองลอยจริงทั่วท้องฟ้าและหมู่บ้าน (9 ตัว)
        System.Random mrnd = new System.Random(77);
        for (int i = 0; i < 9; i++)
        {
            float fxPos = (float)(mrnd.NextDouble() * 18.0 - 9.0);
            float fyPos = (float)(mrnd.NextDouble() * 8.5 - 4.2);
            GameObject ff = MakeSprite("MenuFirefly_" + i, "butterfly_0", new Vector3(fxPos, fyPos, 0), 8, diorama.transform);
            Butterfly b = ff.AddComponent<Butterfly>();
            b.frames = new[] { Load("butterfly_0"), Load("butterfly_1") };
            b.areaMin = new Vector2(-9.2f, -4.6f);
            b.areaMax = new Vector2(9.2f, 4.4f);
            b.speed = 0.7f + (i % 3) * 0.25f;
        }

        // ---------- UI Overlay ของหน้าเมนู (9-Slice Pixel RPG Style) ----------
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
        menu.worldCat = worldCatSr;
        menu.catFrames = new[] { Load("cat_side_0"), Load("cat_side_1") };
        menu.worldOwl = worldOwlSr;
        menu.owlFrames = new[] { Load("owl_0"), Load("owl_1") };
        menu.worldSpirit = worldSpiritSr;
        menu.spiritFrames = new[] { Load("enemy_0"), Load("enemy_1") };

        // ขอบเงาบางๆ ให้ภาพมีมิติแบบ HD-2D
        Image mvig = Panel(root, "MenuVignette", new Color(1f, 1f, 1f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720)).GetComponent<Image>();
        mvig.sprite = Load("vignette");
        mvig.raycastTarget = false;
        mvig.rectTransform.anchorMin = Vector2.zero;
        mvig.rectTransform.anchorMax = Vector2.one;
        mvig.rectTransform.sizeDelta = Vector2.zero;

        // ป้ายชื่อเกมไม้สลักขอบทอง + ตราสัญลักษณ์หูแมวดาวทอง (ไม่เป็นกล่องสี่เหลี่ยมทึบ!)
        RectTransform titleBox = SlicedPanel(root, "TitlePlaque", "ui_panel_wood", new Vector2(0.5f, 0.5f), new Vector2(0, 198), new Vector2(610, 132));
        titleBox.gameObject.AddComponent<Bob>().height = 5;

        Image emblem = new GameObject("TitleEmblem", typeof(Image)).GetComponent<Image>();
        emblem.transform.SetParent(titleBox, false);
        emblem.sprite = Load("ui_title_emblem");
        emblem.preserveAspect = true;
        Place(emblem.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 22), new Vector2(132, 54));

        TMP_Text title = Label(titleBox, "TitleText", 64, TextAlignmentOptions.Center, new Vector2(0, 14), new Vector2(580, 82), AccentGold, new Vector2(0.5f, 0.5f));
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color(0.1f, 0.05f, 0.14f);
        title.text = ProductName;

        TMP_Text sub = Label(titleBox, "SubText", 22, TextAlignmentOptions.Center, new Vector2(0, -38), new Vector2(560, 34), AccentCream, new Vector2(0.5f, 0.5f));
        sub.text = UIManager.FixThai("การผจญภัยของน้องส้มในหมู่บ้านเมเปิ้ลยามสนธยา");

        // ปุ่มเมนูหลัก 3 ปุ่ม แบบมีลำดับความสำคัญชัดเจน (ปุ่มเริ่มสีทอง 3D เด่น ปุ่มรองสีพลัมเข้มสบายตา)
        TMP_Text t;
        menu.playButton = MakePixelButton(root, "PlayButton", "ui_btn_amber", InkDark, 29, new Vector2(0, 26), new Vector2(288, 64), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("เริ่มออกเดินทาง");

        menu.howToButton = MakePixelButton(root, "HowToButton", "ui_btn_plum", AccentCream, 24, new Vector2(0, -48), new Vector2(246, 52), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("วิธีเล่น");

        menu.quitButton = MakePixelButton(root, "QuitButton", "ui_btn_plum", AccentCream, 24, new Vector2(0, -112), new Vector2(246, 52), new Vector2(0.5f, 0.5f), out t);
        t.text = UIManager.FixThai("ออกจากเกม");

        // ป้ายสถิติสูงสุด (ซ่อนเมื่อยังไม่เคยเล่นจบ)
        RectTransform bestBadge = SlicedPanel(root, "BestBadge", "ui_panel_inset", new Vector2(0.5f, 0.5f), new Vector2(0, -182), new Vector2(560, 44));
        menu.bestBadge = bestBadge.gameObject;
        menu.bestText = Label(bestBadge, "BestText", 20, TextAlignmentOptions.Center, Vector2.zero, new Vector2(536, 36), AccentGold, new Vector2(0.5f, 0.5f));

        TMP_Text foot = Label(root, "FooterText", 16, TextAlignmentOptions.Center, new Vector2(0, 12), new Vector2(460, 26), new Color(0.95f, 0.91f, 0.85f, 0.88f), new Vector2(0.5f, 0));
        foot.outlineWidth = 0.25f;
        foot.outlineColor = new Color(0.08f, 0.05f, 0.14f);
        foot.text = "GI262 Data Structure Final Project";

        // ปุ่มปรับเสียงมุมขวาบนพร้อมไอคอนลำโพงพิกเซล
        TMP_Text audioBtnLbl;
        Button audioBtn = MakeIconButton(root, "AudioButton", "ui_btn_plum", "ui_icon_sound", AccentCream, 19, new Vector2(-20, -18), new Vector2(126, 44), new Vector2(1, 1), out audioBtnLbl);
        audioBtnLbl.text = UIManager.FixThai("เสียง");
        menu.audioPanel = MakeAudioPanel(root, audioBtn, audioBtnLbl);

        // กล่องวิธีเล่นแบบ Carved RPG Frame พร้อมฉากหลังสลัวกันข้อความด้านหลังทะลุ
        RectTransform howScrim = Panel(root, "HowToPanel", new Color(0.05f, 0.04f, 0.1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
        menu.howToPanel = howScrim.gameObject;
        RectTransform how = SlicedPanel(howScrim, "HowToCard", "ui_panel_wood", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 580));
        TMP_Text howTitle = Label(how, "HowTitle", 40, TextAlignmentOptions.Center, new Vector2(0, -24), new Vector2(880, 54), AccentGold, new Vector2(0.5f, 1));
        howTitle.outlineWidth = 0.18f;
        howTitle.outlineColor = new Color(0.1f, 0.05f, 0.14f);
        howTitle.text = UIManager.FixThai("วิธีเล่น");

        TMP_Text howText = Label(how, "HowText", 21, TextAlignmentOptions.TopLeft, new Vector2(48, -88), new Vector2(864, 382), AccentCream, new Vector2(0, 1));
        howText.text = UIManager.FixThai(
            "1. เดินไปคุยกับคุณลุงฮูก (กด E) แล้วตอบโจทย์คณิตศาสตร์<color=#FFE07A>ให้ทันเวลา</color> (ตอบไวรับโบนัส + คอมโบ!)\n" +
            "2. ตอบถูกจะได้รับ \"ปริศนาคำใบ้\" ให้สังเกตลักษณะบ้านเป้าหมายด้วยตัวเอง\n" +
            "3. ทำมินิเควสในหมู่บ้านเขาวงกต: เก็บกุญแจในเขตพายุ / ไล่จับปลาทูจอมซน / เปิดกล่องปริศนา (+1 หัวใจหรือโบนัส)\n" +
            "4. เดินไปยืนหน้าประตูบ้านตามคำใบ้แล้วกด E เก็บความทรงจำครบ 4 ชิ้น เพื่อรับแรงก์ S / A / B / C!\n" +
            "<color=#C996FF>วิญญาณพายุ (Queue):</color> ลาดตระเวนเป็นวงกลมและเพิ่มขึ้นตามด่าน — กด <color=#9EFFA4>Shift พุ่งตัว 2 ช่อง</color> ทะลุผ่านได้!\n" +
            "<color=#8FE8FF>เข็มทิศนำทาง (Stack):</color> กด P โชว์เส้นทางอ้อมเขาวงกต (มินิเควสฟรี, บ้าน 2 ครั้ง) แล้วกด Space เดินตาม\n" +
            "<color=#FF9088>หัวใจ 3 ดวง:</color> ตอบผิด หมดเวลา เข้าผิดบ้าน หรือโดนวิญญาณพายุชนลด 1 ดวง (หมด = สุ่มรอบใหม่)\n\n" +
            "<color=#FFE07A>ปุ่ม:</color> WASD เดิน  Shift พุ่งหลบ  E คุย/เก็บ  1-4 ตอบ  P นำทาง  Space เดินตาม  M เสียง  Esc เมนู");
        menu.closeHowToButton = MakePixelButton(how, "CloseButton", "ui_btn_amber", InkDark, 24, new Vector2(0, 28), new Vector2(240, 56), new Vector2(0.5f, 0), out t);
        t.text = UIManager.FixThai("ปิด  [Esc]");
        how.gameObject.AddComponent<UIPop>();

        Panel(root, "Fader", Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000)).gameObject.AddComponent<Fader>();
        new GameObject("SoundManager").AddComponent<SoundManager>();

        EditorSceneManager.SaveScene(scene, MenuPath);
        Debug.Log("Scene saved: " + MenuPath);
    }

    // ---------- แผงตั้งค่าเสียงแบบ Pixel RPG Frame ----------
    static AudioPanel MakeAudioPanel(Transform root, Button toggleBtn, TMP_Text toggleLbl)
    {
        AudioPanel ap = root.gameObject.AddComponent<AudioPanel>();
        ap.toggleButton = toggleBtn;
        ap.toggleButtonText = toggleLbl;

        RectTransform scrim = Panel(root, "AudioSettingsPanel", new Color(0.05f, 0.04f, 0.1f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
        ap.panel = scrim.gameObject;
        RectTransform p = SlicedPanel(scrim, "AudioCard", "ui_panel_wood", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 340));

        TMP_Text title = Label(p, "AudioTitle", 34, TextAlignmentOptions.Center, new Vector2(0, -24), new Vector2(500, 46), AccentGold, new Vector2(0.5f, 1));
        title.text = UIManager.FixThai("ตั้งค่าเสียง");

        TMP_Text bgmLbl = Label(p, "BgmLabel", 22, TextAlignmentOptions.MidlineLeft, new Vector2(40, -96), new Vector2(180, 34), AccentCream, new Vector2(0, 1));
        bgmLbl.text = UIManager.FixThai("เพลงพื้นหลัง");
        ap.bgmSlider = MakeSlider(p, "BgmSlider", new Vector2(212, -100), new Vector2(236, 26), new Vector2(0, 1));
        ap.bgmValueText = Label(p, "BgmVal", 21, TextAlignmentOptions.MidlineRight, new Vector2(-38, -96), new Vector2(72, 34), AccentGold, new Vector2(1, 1));

        TMP_Text sfxLbl = Label(p, "SfxLabel", 22, TextAlignmentOptions.MidlineLeft, new Vector2(40, -162), new Vector2(180, 34), AccentCream, new Vector2(0, 1));
        sfxLbl.text = UIManager.FixThai("เสียงเอฟเฟกต์");
        ap.sfxSlider = MakeSlider(p, "SfxSlider", new Vector2(212, -166), new Vector2(236, 26), new Vector2(0, 1));
        ap.sfxValueText = Label(p, "SfxVal", 21, TextAlignmentOptions.MidlineRight, new Vector2(-38, -162), new Vector2(72, 34), AccentGold, new Vector2(1, 1));

        TMP_Text mt, ct;
        ap.muteButton = MakePixelButton(p, "MuteButton", "ui_btn_plum", AccentCream, 20, new Vector2(-115, 32), new Vector2(226, 52), new Vector2(0.5f, 0), out mt);
        ap.muteButtonText = mt;

        ap.closeButton = MakePixelButton(p, "CloseAudioButton", "ui_btn_amber", InkDark, 21, new Vector2(134, 32), new Vector2(184, 52), new Vector2(0.5f, 0), out ct);
        ct.text = UIManager.FixThai("ปิด  [Esc]");

        p.gameObject.AddComponent<UIPop>().duration = 0.2f;
        scrim.gameObject.SetActive(false);
        return ap;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 anchor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        Place(rt, anchor, pos, size);

        SlicedPanel(go.transform, "Background", "ui_bar_track", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 18));

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.5f);
        faRt.anchorMax = new Vector2(1, 0.5f);
        faRt.sizeDelta = new Vector2(-12, 10);
        faRt.anchoredPosition = Vector2.zero;

        Image fillImg = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
        fillImg.transform.SetParent(fillArea.transform, false);
        fillImg.sprite = Load("ui_bar_fill");
        fillImg.type = Image.Type.Sliced;
        fillImg.color = new Color(0.98f, 0.72f, 0.32f);
        RectTransform fRt = fillImg.rectTransform;
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.sizeDelta = new Vector2(-16, 0);
        haRt.anchoredPosition = Vector2.zero;

        Image handleImg = new GameObject("Handle", typeof(Image)).GetComponent<Image>();
        handleImg.transform.SetParent(handleArea.transform, false);
        handleImg.sprite = Load("ui_slider_knob");
        handleImg.preserveAspect = true;
        handleImg.rectTransform.sizeDelta = new Vector2(22, 26);

        Slider slider = go.GetComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fRt;
        slider.handleRect = handleImg.rectTransform;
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
        if (y == 6 && x >= 3 && x <= 13) return true;
        if (y == 1 && x >= 3 && x <= 13) return true;
        if (y == 8 && x >= 5 && x <= 11) return true;
        if (x == 3 && y >= 1 && y <= 7) return true;
        if (x == 5 && y >= 1 && y <= 11) return true;
        if (x == 10 && y >= 1 && y <= 8) return true;
        if (x == 8 && y >= 6 && y <= 10) return true;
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

        AddGlow(door.transform, "glow_amber", 1, 2.0f, new Color(1f, 0.78f, 0.42f, 0.28f), new Vector3(0, 0.35f, 0));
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

    // ---------- UI ในฉากเกม (Handcrafted Floating 9-Slice Pixel RPG HUD — Clean & Breathable!) ----------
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

        // ขอบเงาสนธยาบางๆ ไม่บังเนื้อหา
        Image vig = Panel(root, "TwilightVignette", new Color(1f, 1f, 1f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720)).GetComponent<Image>();
        vig.sprite = Load("vignette");
        vig.preserveAspect = false;
        vig.raycastTarget = false;
        vig.rectTransform.anchorMin = Vector2.zero;
        vig.rectTransform.anchorMax = Vector2.one;
        vig.rectTransform.sizeDelta = Vector2.zero;

        UIManager ui = canvasGo.AddComponent<UIManager>();
        ui.heartFull = Load("heart_full");
        ui.heartEmpty = Load("heart_empty");
        ui.pathActiveSprite = Load("ui_btn_teal");
        ui.pathDisabledSprite = Load("ui_btn_disabled");

        // === 1. มุมซ้ายบน: การ์ดสถานะกะทัดรัด (ความทรงจำ + หัวใจ 3 ดวง + คะแนน + คิวภารกิจ) ===
        RectTransform leftHud = SlicedPanel(root, "StatusHUD", "ui_panel_dark", new Vector2(0, 1), new Vector2(14, -8), new Vector2(376, 86));
        ui.stageText = Label(leftHud, "StageText", 19, TextAlignmentOptions.MidlineLeft, new Vector2(16, -12), new Vector2(138, 28), AccentGold, new Vector2(0, 1));
        ui.heartIcons = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image hImg = MakeIcon(leftHud, "Heart" + (i + 1), "heart_full", new Vector2(0, 1), new Vector2(152 + i * 28, -14), new Vector2(24, 22));
            ui.heartIcons[i] = hImg;
        }
        MakeIcon(leftHud, "ScoreIcon", "ui_icon_star", new Vector2(1, 1), new Vector2(-106, -15), new Vector2(22, 22));
        ui.scoreText = Label(leftHud, "ScoreText", 18, TextAlignmentOptions.MidlineRight, new Vector2(-14, -12), new Vector2(96, 28), AccentGold, new Vector2(1, 1));
        ui.queueText = Label(leftHud, "QueueText", 15, TextAlignmentOptions.MidlineLeft, new Vector2(16, -48), new Vector2(344, 24), AccentMint, new Vector2(0, 1));
        ui.queueText.enableAutoSizing = true;
        ui.queueText.fontSizeMin = 12;
        ui.queueText.fontSizeMax = 15;

        // === 2. กลางบน: แผ่นไม้สลักปริศนาคำใบ้ (Clue Scroll — โฟกัสอ่านง่ายไม่อึดอัด) ===
        RectTransform clueHud = SlicedPanel(root, "ClueScroll", "ui_panel_wood", new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(484, 86));
        TMP_Text clueHdr = Label(clueHud, "ClueHeader", 14, TextAlignmentOptions.TopLeft, new Vector2(18, -10), new Vector2(200, 19), AccentGold, new Vector2(0, 1));
        clueHdr.text = UIManager.FixThai("ปริศนาคำใบ้");
        ui.clueText = Label(clueHud, "ClueText", 16, TextAlignmentOptions.TopLeft, new Vector2(18, -30), new Vector2(448, 46), AccentCream, new Vector2(0, 1));
        ui.clueText.enableAutoSizing = true;
        ui.clueText.fontSizeMin = 12;
        ui.clueText.fontSizeMax = 16;

        // === 3. มุมขวาบน: การ์ดสกิล & นำทาง (Pathfinding Stack + เสียง + เวลา + Dash) ===
        RectTransform rightHud = SlicedPanel(root, "ActionHUD", "ui_panel_dark", new Vector2(1, 1), new Vector2(-14, -8), new Vector2(376, 86));
        TMP_Text pt;
        ui.pathButton = MakePixelButton(rightHud, "PathButton", "ui_btn_teal", AccentCream, 16, new Vector2(14, -12), new Vector2(174, 36), new Vector2(0, 1), out pt);
        ui.pathButtonText = pt;

        TMP_Text audioLbl;
        Button audioBtn = MakeIconButton(rightHud, "AudioButton", "ui_btn_plum", "ui_icon_sound", AccentCream, 15, new Vector2(194, -12), new Vector2(86, 36), new Vector2(0, 1), out audioLbl);
        audioLbl.text = UIManager.FixThai("เสียง");

        MakeIcon(rightHud, "ClockIcon", "ui_icon_clock", new Vector2(1, 1), new Vector2(-68, -19), new Vector2(20, 20));
        ui.timeText = Label(rightHud, "TimeText", 18, TextAlignmentOptions.MidlineRight, new Vector2(-14, -12), new Vector2(58, 36), AccentGold, new Vector2(1, 1));

        MakeIcon(rightHud, "DashIcon", "ui_icon_dash", new Vector2(0, 1), new Vector2(14, -52), new Vector2(20, 20));
        ui.dashText = Label(rightHud, "DashText", 15, TextAlignmentOptions.MidlineLeft, new Vector2(38, -50), new Vector2(168, 24), new Color(0.62f, 1f, 0.72f), new Vector2(0, 1));
        ui.pathStatusText = Label(rightHud, "PathStatus", 15, TextAlignmentOptions.MidlineRight, new Vector2(-14, -50), new Vector2(168, 24), AccentGold, new Vector2(1, 1));

        // === แถบปุ่มลัดด้านล่างแบบบางเบา (ซ่อนอัตโนมัติเวลาเปิดบทสนทนา!) ===
        RectTransform strip = SlicedPanel(root, "ControlsStrip", "ui_panel_inset", new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(760, 28));
        ui.controlsStrip = strip.gameObject;
        TMP_Text stripTxt = Label(strip, "StripText", 14, TextAlignmentOptions.Center, Vector2.zero, new Vector2(740, 24), new Color(0.88f, 0.85f, 0.94f, 0.92f), new Vector2(0.5f, 0.5f));
        stripTxt.text = UIManager.FixThai("WASD เดิน   •   Shift พุ่งหลบ   •   E คุย/เก็บ/เข้า   •   P นำทาง   •   Space เดินตาม   •   M เสียง   •   Esc เมนู");

        // === แถบแจ้งเตือน Toast แบบป้ายไม้ขอบทอง (ไม่บังแถวต้นไม้บน!) ===
        RectTransform toastBox = SlicedPanel(root, "ToastPanel", "ui_panel_wood", new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(760, 42));
        toastBox.gameObject.AddComponent<UIPop>().duration = 0.18f;
        ui.toastPanel = toastBox.gameObject;
        ui.toastText = Label(toastBox, "ToastText", 20, TextAlignmentOptions.Center, Vector2.zero, new Vector2(732, 34), AccentCream, new Vector2(0.5f, 0.5f));
        ui.toastText.text = "";
        toastBox.gameObject.SetActive(false);

        // === กล่องบทสนทนา RPG 9-Slice + กรอบ Portrait + แถบจับเวลาพิกเซล ===
        RectTransform dlg = SlicedPanel(root, "DialogPanel", "ui_panel_dark", new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1140, 256));
        ui.dialogPanel = dlg.gameObject;

        // กรอบ Portrait แบบเว้าลึก (Medallion Frame)
        RectTransform pFrame = SlicedPanel(dlg, "PortraitFrame", "ui_panel_inset", new Vector2(0, 0.5f), new Vector2(22, 2), new Vector2(184, 184));
        Image portrait = new GameObject("Portrait", typeof(Image)).GetComponent<Image>();
        portrait.transform.SetParent(pFrame, false);
        portrait.sprite = Load("portrait_owl");
        portrait.preserveAspect = true;
        Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(162, 162));
        ui.portraitImage = portrait;
        ui.catPortrait = Load("portrait_cat");
        ui.owlPortrait = Load("portrait_owl");
        ui.boxPortrait = Load("portrait_box");

        // ป้ายชื่อตัวละครแบบแผ่นไม้สลัก
        RectTransform nameTag = SlicedPanel(dlg, "NameTag", "ui_panel_wood", new Vector2(0, 1), new Vector2(220, 18), new Vector2(226, 40));
        ui.nameText = Label(nameTag, "NameText", 22, TextAlignmentOptions.Center, Vector2.zero, new Vector2(210, 34), AccentGold, new Vector2(0.5f, 0.5f));

        // แถบจับเวลาถอยหลังแบบ Pixel RPG Meter (ข้อความเวลาสีทองอยู่ซ้าย อ่านคมชัด 100%)
        GameObject timerRoot = new GameObject("TimerBarRoot", typeof(RectTransform));
        timerRoot.transform.SetParent(dlg, false);
        Place(timerRoot.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-28, -14), new Vector2(420, 30));
        ui.timerBarRoot = timerRoot;

        ui.timerBarText = Label(timerRoot.transform, "TimerText", 19, TextAlignmentOptions.MidlineRight, Vector2.zero, new Vector2(114, 30), AccentGold, new Vector2(0, 0.5f));

        RectTransform timerTrack = SlicedPanel(timerRoot.transform, "TimerTrack", "ui_bar_track", new Vector2(1, 0.5f), Vector2.zero, new Vector2(294, 24));
        Image fillImg = new GameObject("TimerFill", typeof(Image)).GetComponent<Image>();
        fillImg.transform.SetParent(timerTrack, false);
        fillImg.sprite = Load("ui_bar_fill");
        fillImg.type = Image.Type.Sliced;
        fillImg.color = new Color(0.98f, 0.78f, 0.32f);
        RectTransform tfRt = fillImg.rectTransform;
        tfRt.anchorMin = Vector2.zero;
        tfRt.anchorMax = Vector2.one;
        tfRt.offsetMin = new Vector2(4, 4);
        tfRt.offsetMax = new Vector2(-4, -4);
        ui.timerBarFill = fillImg;
        timerRoot.SetActive(false);

        ui.bodyText = Label(dlg, "BodyText", 25, TextAlignmentOptions.TopLeft, new Vector2(224, -44), new Vector2(886, 126), AccentCream, new Vector2(0, 1));
        ui.hintText = Label(dlg, "HintText", 18, TextAlignmentOptions.BottomRight, new Vector2(-24, 12), new Vector2(480, 26), new Color(0.86f, 0.8f, 0.94f, 0.86f), new Vector2(1, 0));
        ui.choiceButtons = new Button[4];
        ui.choiceTexts = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            TMP_Text t;
            ui.choiceButtons[i] = MakePixelButton(dlg, "Choice" + (i + 1), "ui_btn_amber", InkDark, 25, new Vector2(224 + i * 222, 34), new Vector2(204, 56), new Vector2(0, 0), out t);
            ui.choiceButtons[i].gameObject.AddComponent<UIPop>().delay = 0.1f + i * 0.05f;
            ui.choiceTexts[i] = t;
        }
        dlg.gameObject.AddComponent<UIPop>().duration = 0.2f;
        dlg.gameObject.SetActive(false);

        // === หน้าจอแพ้ / ชนะ แบบการ์ด RPG ไม้สลักกลางจอ ===
        RectTransform ov = Panel(root, "OverlayPanel", new Color(0.05f, 0.04f, 0.1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
        ui.overlayPanel = ov.gameObject;

        RectTransform card = SlicedPanel(ov, "ResultCard", "ui_panel_wood", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 450));
        card.gameObject.AddComponent<UIPop>().duration = 0.28f;

        Image ovEmblem = new GameObject("ResultEmblem", typeof(Image)).GetComponent<Image>();
        ovEmblem.transform.SetParent(card, false);
        ovEmblem.sprite = Load("ui_title_emblem");
        ovEmblem.preserveAspect = true;
        Place(ovEmblem.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 22), new Vector2(132, 54));

        ui.overlayTitle = Label(card, "TitleText", 54, TextAlignmentOptions.Center, new Vector2(0, -34), new Vector2(700, 74), AccentGold, new Vector2(0.5f, 1));
        ui.overlayTitle.outlineWidth = 0.2f;
        ui.overlayTitle.outlineColor = new Color(0.1f, 0.05f, 0.14f);

        ui.overlayText = Label(card, "InfoText", 25, TextAlignmentOptions.Center, new Vector2(0, 12), new Vector2(680, 140), AccentCream, new Vector2(0.5f, 0.5f));

        TMP_Text bt;
        ui.overlayButton = MakePixelButton(card, "StartButton", "ui_btn_amber", InkDark, 25, new Vector2(0, 108), new Vector2(300, 60), new Vector2(0.5f, 0), out bt);
        ui.overlayButtonText = bt;
        ui.menuButton = MakePixelButton(card, "MenuButton", "ui_btn_plum", AccentCream, 22, new Vector2(0, 36), new Vector2(268, 52), new Vector2(0.5f, 0), out bt);
        bt.text = UIManager.FixThai("กลับเมนูหลัก  [Esc]");

        // แผงปรับเสียงอยู่เหนือ Dialog/Overlay
        ui.audioPanel = MakeAudioPanel(root, audioBtn, audioLbl);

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

    static RectTransform SlicedPanel(Transform parent, string name, string spriteName, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = Load(spriteName);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.color = Color.white;
        Place(img.rectTransform, anchor, pos, size);
        return img.rectTransform;
    }

    static Image MakeIcon(Transform parent, string name, string spriteName, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = Load(spriteName);
        img.preserveAspect = true;
        img.raycastTarget = false;
        Place(img.rectTransform, anchor, pos, size);
        return img;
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

    static Button MakePixelButton(Transform parent, string name, string spriteName, Color textColor, int fontSize, Vector2 pos, Vector2 size, Vector2 anchor, out TMP_Text label)
    {
        RectTransform rt = SlicedPanel(parent, name, spriteName, anchor, pos, size);
        Button b = rt.gameObject.AddComponent<Button>();
        rt.gameObject.AddComponent<ButtonBounce>();
        ColorBlock colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.05f, 1f);
        colors.pressedColor = new Color(0.86f, 0.84f, 0.82f);
        b.colors = colors;
        label = Label(rt, "Text", fontSize, TextAlignmentOptions.Center, new Vector2(0, 2), size, textColor, new Vector2(0.5f, 0.5f));
        return b;
    }

    static Button MakeIconButton(Transform parent, string name, string btnSprite, string iconSprite, Color textColor, int fontSize, Vector2 pos, Vector2 size, Vector2 anchor, out TMP_Text label)
    {
        RectTransform rt = SlicedPanel(parent, name, btnSprite, anchor, pos, size);
        Button b = rt.gameObject.AddComponent<Button>();
        rt.gameObject.AddComponent<ButtonBounce>();
        ColorBlock colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.1f, 1.06f, 1f);
        colors.pressedColor = new Color(0.86f, 0.84f, 0.82f);
        b.colors = colors;

        MakeIcon(rt, "Icon", iconSprite, new Vector2(0, 0.5f), new Vector2(10, 2), new Vector2(20, 20));
        label = Label(rt, "Text", fontSize, TextAlignmentOptions.MidlineLeft, new Vector2(34, 2), new Vector2(size.x - 40, size.y), textColor, new Vector2(0, 0.5f));
        return b;
    }
}
