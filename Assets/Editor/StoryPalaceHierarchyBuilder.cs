using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// StoryPalaceHierarchyBuilder — Menu Tools untuk membangun dan mengedit tata letak
/// Istana Asteria (Area1_HalamanIstana & Area2_DalamIstana) langsung di Scene Hierarchy
/// pada skala kastil megah agar dapat dipindahkan/diubah ukurannya di Scene View.
/// </summary>
public static class StoryPalaceHierarchyBuilder
{
    [MenuItem("Tools/Story/Build Giant Palace In Hierarchy (StoryScene)")]
    public static void BuildGiantPalaceInHierarchy()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Sedang Play Mode", "Hentikan Play Mode terlebih dahulu sebelum membangun Hierarchy StoryScene.", "OK");
            return;
        }

        Scene active = SceneManager.GetActiveScene();
        if (active.name != "StoryScene")
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/Scenes/StoryScene.unity", OpenSceneMode.Single);
            else
                return;
        }

        CleanupOldGeneratedObjects();

        // Pastikan Main Camera siap
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 4.6f;
        cam.backgroundColor = new Color(0.54f, 0.76f, 0.94f, 1f);
        cam.transform.position = new Vector3(-21.0f, -1.5f, -10f);

        // Pastikan StoryController memiliki StoryScene & ChildhoodFlashbackController
        GameObject scGo = GameObject.Find("StoryController");
        if (scGo == null) scGo = new GameObject("StoryController");
        if (scGo.GetComponent<StoryScene>() == null) scGo.AddComponent<StoryScene>();
        ChildhoodFlashbackController ctrl = scGo.GetComponent<ChildhoodFlashbackController>();
        if (ctrl == null) ctrl = scGo.AddComponent<ChildhoodFlashbackController>();

        GameObject townRoot      = BuildArea0Town(out GameObject townBeacon);
        GameObject courtyardRoot = BuildArea1Courtyard(out GameObject keepBeacon);
        GameObject interiorRoot  = BuildArea2Interior(out GameObject riftRoot);
        GameObject aetherGo      = BuildYoungAether();
        GameObject eloraGo       = BuildYoungElora();
        GameObject waypointsRoot = BuildWaypointsAndTriggers();
        BuildAmbientMotes();

        // Mulai dengan Area 0 (Kota Asteria Siang) aktif di Edit Mode
        townRoot.SetActive(true);
        courtyardRoot.SetActive(false);
        interiorRoot.SetActive(false);

        // Sambungkan semua referensi SerializeField pada ChildhoodFlashbackController
        var so = new SerializedObject(ctrl);
        so.FindProperty("townRoot").objectReferenceValue              = townRoot;
        so.FindProperty("courtyardRoot").objectReferenceValue         = courtyardRoot;
        so.FindProperty("interiorRoot").objectReferenceValue          = interiorRoot;
        so.FindProperty("playerTr").objectReferenceValue              = aetherGo.transform;
        so.FindProperty("eloraTr").objectReferenceValue               = eloraGo.transform;
        so.FindProperty("townGateBeaconMarker").objectReferenceValue  = townBeacon;
        so.FindProperty("gateBeaconMarker").objectReferenceValue      = keepBeacon;
        so.FindProperty("riftVortexRoot").objectReferenceValue        = riftRoot;
        so.FindProperty("townSpawnTr").objectReferenceValue           = waypointsRoot.transform.Find("Spawn_TownStart");
        so.FindProperty("spotMarketTr").objectReferenceValue          = waypointsRoot.transform.Find("Spot_0_MarketPlay");
        so.FindProperty("spotNoblePlazaTr").objectReferenceValue      = waypointsRoot.transform.Find("Spot_0b_NoblePlaza");
        so.FindProperty("triggerTownExitTr").objectReferenceValue     = waypointsRoot.transform.Find("Trigger_EnterCourtyard");
        so.FindProperty("courtyardSpawnTr").objectReferenceValue      = waypointsRoot.transform.Find("Spawn_CourtyardStart");
        so.FindProperty("spotTrainingTr").objectReferenceValue        = waypointsRoot.transform.Find("Spot_1_TrainingYard");
        so.FindProperty("spotFountainTr").objectReferenceValue        = waypointsRoot.transform.Find("Spot_2_FountainPlaza");
        so.FindProperty("triggerKeepEnterTr").objectReferenceValue    = waypointsRoot.transform.Find("Trigger_EnterKeepGate");
        so.FindProperty("interiorSpawnTr").objectReferenceValue       = waypointsRoot.transform.Find("Spawn_InteriorArrival");
        so.FindProperty("triggerInteriorExitTr").objectReferenceValue = waypointsRoot.transform.Find("Trigger_ExitToCourtyard");
        so.FindProperty("spotThroneTr").objectReferenceValue          = waypointsRoot.transform.Find("Spot_3_ThroneRoom");
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[StoryPalaceHierarchyBuilder] Berhasil membangun Kota Asteria & Istana Raksasa langsung di Hierarchy StoryScene!");
    }

    [MenuItem("Tools/Story/Preview Area 0 - Kota Asteria (Siang-Sore)")]
    public static void PreviewArea0Town()
    {
        ToggleAreaPreview(0);
    }

    [MenuItem("Tools/Story/Preview Area 1 - Halaman Istana (Luar)")]
    public static void PreviewArea1Courtyard()
    {
        ToggleAreaPreview(1);
    }

    [MenuItem("Tools/Story/Preview Area 2 - Dalam Istana (Aula Tahta)")]
    public static void PreviewArea2Interior()
    {
        ToggleAreaPreview(2);
    }

    private static void ToggleAreaPreview(int zoneIndex)
    {
        var a0 = FindInActiveScene("Area0_KotaAsteria");
        var a1 = FindInActiveScene("Area1_HalamanIstana");
        var a2 = FindInActiveScene("Area2_DalamIstana");
        if (a0 != null) a0.SetActive(zoneIndex == 0);
        if (a1 != null) a1.SetActive(zoneIndex == 1);
        if (a2 != null) a2.SetActive(zoneIndex == 2);

        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 focus = zoneIndex == 0 ? new Vector3(-6f, 0f, 0f) : (zoneIndex == 1 ? new Vector3(0f, 2f, 0f) : new Vector3(0f, 1.5f, 0f));
            SceneView.lastActiveSceneView.LookAt(focus);
            SceneView.lastActiveSceneView.Repaint();
        }
    }

    private static GameObject FindInActiveScene(string goName)
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == goName) return root;
        }
        return GameObject.Find(goName);
    }

    private static void CleanupOldGeneratedObjects()
    {
        string[] names =
        {
            "Area0_KotaAsteria", "Area1_HalamanIstana", "Area2_DalamIstana", "YoungAether",
            "YoungElora", "Story_Waypoints_And_Triggers", "Palace_AmbientMotes"
        };
        foreach (string n in names)
        {
            GameObject existing;
            while ((existing = FindInActiveScene(n)) != null)
                Object.DestroyImmediate(existing);
        }
    }

    private static Sprite LoadEnv(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Story/Childhood/Env/" + fileName + ".png");
    }

    private static Sprite LoadTown(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Story/Childhood/Town/" + fileName + ".png");
    }

    private static Sprite LoadChar(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Story/Childhood/Chars/" + fileName + ".png");
    }

    private static GameObject BuildArea0Town(out GameObject townBeacon)
    {
        var rootGo = new GameObject("Area0_KotaAsteria");
        Transform root = rootGo.transform;

        CreateChildSprite(root, "TownSky", "solid_white_4x4", new Vector3(0f, 1.5f, 5f), new Vector3(92f, 46f, 1f), -500, new Color(0.56f, 0.78f, 0.96f, 1f));
        CreateChildSprite(root, "TownSunsetVeil", "solid_white_4x4", new Vector3(0f, 0f, -1f), new Vector3(92f, 46f, 1f), 175, new Color(1f, 0.46f, 0.12f, 0f));

        // 1. Lantai Kota (Pasar Barat Cobblestone & Plaza Bangsawan Timur Marble)
        var floorGroup = new GameObject("Town_Floor").transform;
        floorGroup.SetParent(root, false);
        Sprite cobble = LoadEnv("tile_cobble_path");
        Sprite cross  = LoadEnv("tile_crossroad");
        Sprite crest  = LoadEnv("tile_crest_gold");
        Sprite marble = LoadEnv("tile_marble_check");
        for (int ix = -9; ix <= 5; ix++)
        {
            float gx = ix * 3.15f;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * 2.75f - 0.65f;
                Sprite s = ix >= 1 && marble != null ? marble : cobble;
                if (ix == -4 && iy == 0 && cross != null) s = cross;
                else if (ix == 3 && iy == 0 && crest != null) s = crest;
                CreateTile(floorGroup, "TownFloor_" + ix + "_" + iy, s, new Vector2(gx, gy), 3.15f, -420);
            }
        }
        for (int ix = 6; ix <= 9; ix++)
        {
            for (int iy = -2; iy <= 1; iy++)
                CreateTile(floorGroup, "EastFloor_" + ix + "_" + iy, cobble, new Vector2(ix * 3.15f, iy * 2.75f - 0.65f), 3.15f, -420);
        }

        // 2. Kawasan Pasar & Toko Kota (Skala Seimbang vs Anak 1.10 unit!)
        var marketGroup = new GameObject("Market_Wing").transform;
        marketGroup.SetParent(root, false);
        SpawnTownProp(marketGroup, "Bldg_Bakery",        "bldg_bakery",         new Vector2(-14.6f,  5.2f), 2.25f, 0, true, -2.5f);
        SpawnTownProp(marketGroup, "Bldg_FlowerShop",    "bldg_flower_shop",    new Vector2( -5.2f,  5.3f), 2.15f, 0, true, -2.5f);
        SpawnTownProp(marketGroup, "Bldg_PotteryShop",   "bldg_pottery_shop",   new Vector2(-18.2f, -5.0f), 2.20f, 0, true, -2.1f);
        SpawnTownProp(marketGroup, "Bldg_ArmoryShop",    "bldg_armory_shop",    new Vector2( -4.2f, -5.0f), 2.25f, 0, true, -2.1f);

        SpawnTownProp(marketGroup, "Stall_Bakery",       "stall_bakery",        new Vector2(-14.2f,  0.9f), 1.85f, 0, true, -0.95f);
        SpawnTownProp(marketGroup, "Bakery_Oven",        "bakery_oven",         new Vector2(-17.4f,  1.3f), 1.65f, 0, true, -0.85f);
        SpawnTownProp(marketGroup, "Bakery_CounterPie",  "bakery_counter_pie",  new Vector2(-11.4f,  0.6f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Bakery_ShelfBread",  "bakery_shelf_bread",  new Vector2(-17.3f,  2.8f), 1.70f, 0, true, -0.75f);
        SpawnTownProp(marketGroup, "Bakery_DoughTable",  "bakery_dough_table",  new Vector2(-11.0f,  2.2f), 1.60f, 0, true, -0.60f);
        SpawnTownProp(marketGroup, "Bakery_Baskets",     "bakery_baskets",      new Vector2(-15.9f,  0.3f), 1.55f, 0, true, -0.45f);
        SpawnTownProp(marketGroup, "Sign_Bakery",        "sign_bakery",         new Vector2(-16.1f, -0.35f),1.65f, 0, true, -0.45f);

        SpawnTownProp(marketGroup, "Stall_Flower",       "stall_flower",        new Vector2( -4.6f,  1.0f), 1.85f, 0, true, -0.85f);
        SpawnTownProp(marketGroup, "Flower_Cart",        "flower_cart",         new Vector2( -1.8f,  0.7f), 1.70f, 0, true, -0.75f);
        SpawnTownProp(marketGroup, "Flower_Trellis",     "flower_trellis_arch", new Vector2( -8.0f,  1.2f), 1.95f, 0, true, -0.85f);
        SpawnTownProp(marketGroup, "Table_Tiara",        "table_tiara",         new Vector2( -6.6f,  1.8f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Table_Ribbons",      "table_ribbons",       new Vector2( -2.6f,  2.1f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Bench_PurpleTown",   "bench_purple_town",   new Vector2( -5.8f, -0.4f), 1.65f, 0, true, -0.45f);
        SpawnTownProp(marketGroup, "Sign_FlowerBoard",   "sign_flower_board",   new Vector2( -7.6f, -0.2f), 1.60f, 0, true, -0.45f);

        SpawnTownProp(marketGroup, "Stall_Pottery",      "stall_pottery",       new Vector2(-14.8f, -4.7f), 1.85f, 0, true, -0.75f);
        SpawnTownProp(marketGroup, "Pottery_Shelf",      "pottery_shelf",       new Vector2(-12.2f, -5.4f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Jewel_Case",         "jewel_case",          new Vector2(-10.0f, -5.4f), 1.65f, 0, true, -0.50f);
        SpawnTownProp(marketGroup, "Jewel_Table",        "jewel_table",         new Vector2( -7.8f, -5.4f), 1.65f, 0, true, -0.50f);
        SpawnTownProp(marketGroup, "Armory_Workbench",   "armory_workbench",    new Vector2( -0.9f, -5.6f), 1.65f, 0, true, -0.50f);
        SpawnTownProp(marketGroup, "Town_BarrelsStack",  "town_barrels_stack",  new Vector2(-21.2f, -5.6f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Town_CratesStack",   "town_crates_stack",   new Vector2(-23.2f, -5.6f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(marketGroup, "Town_CartHay",       "town_cart_hay",       new Vector2(-20.4f,  1.3f), 2.00f, 0, true, -0.70f);
        SpawnTownProp(marketGroup, "Town_CartBarrels",   "town_cart_barrels",   new Vector2(-23.5f,  1.3f), 2.00f, 0, true, -0.70f);

        // 3. Plaza Bangsawan & Rumah Megah Timur
        var plazaGroup = new GameObject("NoblePlaza_Wing").transform;
        plazaGroup.SetParent(root, false);
        SpawnTownProp(plazaGroup, "Bldg_ManorCity",      "bldg_manor_city",     new Vector2(  4.2f,  5.2f), 2.35f, 0, true, -2.4f);
        SpawnTownProp(plazaGroup, "Bldg_ManorTower",     "bldg_manor_tower",    new Vector2( 13.6f,  5.4f), 2.30f, 0, true, -2.6f);
        SpawnTownProp(plazaGroup, "Gate_NobleGriffin",   "gate_noble_griffin",  new Vector2(  8.8f,  3.3f), 2.45f, 0, true, -0.85f);
        SpawnTownProp(plazaGroup, "Fence_Noble_L",       "fence_noble",         new Vector2(  3.4f,  2.9f), 2.20f, 0, true, -0.60f);
        SpawnTownProp(plazaGroup, "Fence_Noble_R",       "fence_noble",         new Vector2( 14.2f,  2.9f), 2.20f, 0, true, -0.60f);
        SpawnTownProp(plazaGroup, "Fountain_Noble",      "fountain_noble",      new Vector2(  8.8f,  0.35f),2.45f, 0, true, -0.90f);
        SpawnTownProp(plazaGroup, "Topiary_Cypress_L",   "topiary_cypress",     new Vector2(  6.0f,  1.8f), 2.15f, 0, true, -0.80f);
        SpawnTownProp(plazaGroup, "Topiary_Cypress_R",   "topiary_cypress",     new Vector2( 11.6f,  1.8f), 2.15f, 0, true, -0.80f);
        SpawnTownProp(plazaGroup, "Topiary_Round_L",     "topiary_round_noble", new Vector2(  6.0f, -0.6f), 2.15f, 0, true, -0.75f);
        SpawnTownProp(plazaGroup, "Topiary_Round_R",     "topiary_round_noble", new Vector2( 11.6f, -0.6f), 2.15f, 0, true, -0.75f);
        SpawnTownProp(plazaGroup, "Statue_Noble_L",      "statue_noble",        new Vector2(  4.6f,  0.6f), 2.15f, 0, true, -0.75f);
        SpawnTownProp(plazaGroup, "Statue_Noble_R",      "statue_noble",        new Vector2( 13.0f,  0.6f), 2.15f, 0, true, -0.75f);
        SpawnTownProp(plazaGroup, "Bench_Noble_L",       "bench_noble",         new Vector2(  6.2f, -2.5f), 1.85f, 0, true, -0.45f);
        SpawnTownProp(plazaGroup, "Bench_Noble_R",       "bench_noble",         new Vector2( 11.4f, -2.5f), 1.85f, 0, true, -0.45f);
        SpawnTownProp(plazaGroup, "Town_WellRoof",       "town_well_roof",      new Vector2(  0.2f, -3.5f), 2.10f, 0, true, -0.75f);
        SpawnTownProp(plazaGroup, "Town_NoticeBoard",    "town_notice_board",   new Vector2(  2.2f,  1.5f), 2.00f, 0, true, -0.65f);
        SpawnTownProp(plazaGroup, "Town_CarriageSide",   "town_carriage_side",  new Vector2( 12.2f, -5.8f), 2.15f, 0, true, -0.80f);

        SpawnTownGlowProp(plazaGroup, "Town_Lamp_W",  "town_lamp_double", new Vector2(-18.5f,  1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnTownGlowProp(plazaGroup, "Town_Lamp_M",  "town_lamp_double", new Vector2( -9.5f, -3.5f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnTownGlowProp(plazaGroup, "Town_Lamp_PL", "lamp_noble",       new Vector2(  4.2f, -3.2f), 2.15f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.76f, 0.38f, 0.14f));
        SpawnTownGlowProp(plazaGroup, "Town_Lamp_PR", "lamp_noble",       new Vector2( 13.4f, -3.2f), 2.15f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.76f, 0.38f, 0.14f));
        SpawnTownGlowProp(plazaGroup, "Town_Lamp_E",  "town_lamp_double", new Vector2( 15.2f,  1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));

        // 4. Jembatan Batu & Gerbang Kota Timur -> Istana
        var gateGroup = new GameObject("Town_EastGate").transform;
        gateGroup.SetParent(root, false);
        SpawnProp(gateGroup, "Town_Moat_N",       "water_moat",         new Vector2(18.2f,  2.5f), 3.8f, -430, false);
        SpawnProp(gateGroup, "Town_Moat_M",       "water_moat",         new Vector2(18.2f, -1.3f), 3.8f, -430, false);
        SpawnProp(gateGroup, "Town_Moat_S",       "water_moat",         new Vector2(18.2f, -5.1f), 3.8f, -430, false);
        SpawnTownProp(gateGroup, "Town_Bridge_Main",  "town_bridge_large", new Vector2(18.2f, -1.2f), 2.55f, -350, false);
        SpawnTownProp(gateGroup, "Town_Bridge_South", "town_bridge_stone", new Vector2(18.2f, -5.2f), 2.45f, -350, false);
        SpawnTownProp(gateGroup, "Town_Drawbridge",   "town_drawbridge",   new Vector2(18.2f,  2.5f), 2.45f, -350, false);
        SpawnTownProp(gateGroup, "Town_Wall_N",       "town_wall_rampart", new Vector2(21.4f,  2.2f), 2.95f, -265, false);
        SpawnTownProp(gateGroup, "Town_Gatehouse",    "town_gatehouse",    new Vector2(24.6f,  2.1f), 3.15f, -260, false);
        SpawnTownProp(gateGroup, "Town_Tower_R",      "town_tower",        new Vector2(28.0f,  2.2f), 2.95f, -258, false);
        townBeacon = CreateWorldText(gateGroup, "TownGate_EnterMarker", ">> PULANG KE HALAMAN ISTANA <<", new Vector3(24.6f, 1.75f, 0f), 3.4f, 220);
        townBeacon.SetActive(false);

        // 5. Warga, Pedagang, & Prajurit Kota Asteria
        var npcGroup = new GameObject("Town_NPCs").transform;
        npcGroup.SetParent(root, false);
        SpawnTownProp(npcGroup, "NPC_Baker",              "npc_baker_down_0",        new Vector2(-15.0f,  0.25f), 2.25f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_BreadWoman",         "npc_bread_woman_down_0",  new Vector2(-10.8f, -0.35f), 2.18f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_Florist",            "npc_florist_down_0",      new Vector2( -4.8f,  0.35f), 2.85f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_TownBoy",            "npc_town_boy_down_0",     new Vector2( -1.0f, -4.45f), 1.34f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_TownWoman",          "npc_town_woman_down_0",   new Vector2(  5.4f,  0.15f), 1.60f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_TownMan",            "npc_town_man_down_0",     new Vector2( 12.0f, -4.35f), 1.65f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_Guard_Spear_Gate",   "npc_guard_spear_down_0",  new Vector2( 21.6f,  0.95f), 1.72f, 0, true, -0.55f);
        SpawnTownProp(npcGroup, "NPC_Guard_Shield_Gate",  "npc_guard_shield_down_0", new Vector2( 21.6f, -2.55f), 1.74f, 0, true, -0.55f);

        // 6. Colliders Area 0
        var colGroup = new GameObject("Town_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthTown",      new Vector2( -2.0f,  4.8f), new Vector2(46.0f, 2.0f));
        CreateBoxCol(colGroup, "Col_SouthTown",      new Vector2(  0.0f, -8.2f), new Vector2(58.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_WestTown",       new Vector2(-28.0f, -1.5f), new Vector2( 2.0f,18.0f));
        CreateBoxCol(colGroup, "Col_EastTown",       new Vector2( 28.0f, -1.5f), new Vector2( 2.0f,18.0f));
        CreateBoxCol(colGroup, "Col_NobleFountain",  new Vector2(  8.8f,  0.3f), new Vector2( 2.6f, 1.6f));
        CreateBoxCol(colGroup, "Col_CanalGap_N",     new Vector2( 18.2f,  0.8f), new Vector2( 2.2f, 1.1f));
        CreateBoxCol(colGroup, "Col_CanalGap_M",     new Vector2( 18.2f, -3.2f), new Vector2( 2.2f, 1.6f));
        CreateBoxCol(colGroup, "Col_PotteryShop",    new Vector2(-18.2f, -5.0f), new Vector2( 7.6f, 2.4f));
        CreateBoxCol(colGroup, "Col_ArmoryShop",     new Vector2( -4.2f, -5.0f), new Vector2( 7.2f, 2.4f));
        CreateBoxCol(colGroup, "Col_TownWell",       new Vector2(  0.2f, -3.5f), new Vector2( 1.5f, 1.1f));
        CreateBoxCol(colGroup, "Col_Carriage",       new Vector2( 12.2f, -5.8f), new Vector2( 4.1f, 1.4f));

        return rootGo;
    }

    private static GameObject BuildArea1Courtyard(out GameObject keepBeacon)
    {
        var rootGo = new GameObject("Area1_HalamanIstana");
        Transform root = rootGo.transform;

        var sky = CreateChildSprite(root, "ExteriorSky", "solid_white_4x4", new Vector3(-0.5f, 1.5f, 5f), new Vector3(78f, 42f, 1f), -500, new Color(0.08f, 0.05f, 0.16f, 1f));

        // 1. Lantai Halaman Istana
        var floorGroup = new GameObject("Floor_Courtyard").transform;
        floorGroup.SetParent(root, false);

        Sprite cobble = LoadEnv("tile_cobble_path");
        Sprite cross  = LoadEnv("tile_crossroad");
        Sprite crest  = LoadEnv("tile_crest_ornate");
        for (int ix = -8; ix <= 8; ix++)
        {
            float gx = ix * 3.15f;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * 2.75f - 0.65f;
                Sprite s = cobble;
                if (ix == 0 && iy == 0 && cross != null) s = cross;
                else if (ix == -3 && iy == 0 && cross != null) s = cross;
                else if (ix == 4 && iy == 0 && crest != null) s = crest;
                CreateTile(floorGroup, "Floor_" + ix + "_" + iy, s, new Vector2(gx, gy), 3.15f, -420);
            }
        }
        CreateTile(floorGroup, "FountainPlazaCrest", crest, new Vector2(12.0f, 0.2f), 4.6f, -385);

        Sprite runner = LoadEnv("carpet_runner_purple");
        Sprite carpet = LoadEnv("carpet_purple");
        for (int i = 0; i < 13; i++)
            CreateTile(floorGroup, "CourtyardPathRunner_" + i, runner, new Vector2(-23.0f + i * 3.25f, -2.5f), 3.35f, -360);
        for (int i = 0; i < 4; i++)
            CreateTile(floorGroup, "KeepGateEntryCarpet_" + i, carpet, new Vector2(0.0f, -2.2f + i * 1.95f), 3.20f, -355);

        // 2. Parit & Jembatan Gerbang Barat
        var moatGroup = new GameObject("Moat_And_Bridges").transform;
        moatGroup.SetParent(root, false);
        SpawnProp(moatGroup, "Moat_N", "water_moat", new Vector2(-27.8f, 1.5f), 3.8f, -430, false);
        SpawnProp(moatGroup, "Moat_M", "water_moat", new Vector2(-27.8f, -2.1f), 3.8f, -430, false);
        SpawnProp(moatGroup, "Moat_S", "water_moat", new Vector2(-27.8f, -5.7f), 3.8f, -430, false);
        SpawnProp(moatGroup, "West_Drawbridge", "drawbridge", new Vector2(-26.5f, -2.3f), 3.6f, -350, false);
        SpawnProp(moatGroup, "West_Bridge", "bridge_stone", new Vector2(-26.5f, 1.9f), 3.4f, -350, false);

        // 3. Fasad Luar Kastil Raksasa (Monumental Scale 5.4x - 6.5x!)
        var keepGroup = new GameObject("Walls_And_CastleKeep").transform;
        keepGroup.SetParent(root, false);

        SpawnProp(keepGroup, "UpperSanctum_L", "castle_gatehouse", new Vector2(-6.5f, 11.0f), 5.6f, -295, false);
        SpawnProp(keepGroup, "UpperSanctum_R", "castle_gatehouse", new Vector2( 6.5f, 11.0f), 5.6f, -295, false);
        SpawnProp(keepGroup, "Spire_HighL1", "spire_gothic_2", new Vector2(-3.8f, 12.6f), 6.0f, -285, false);
        SpawnProp(keepGroup, "Spire_HighR1", "spire_gothic_2", new Vector2( 3.8f, 12.6f), 6.0f, -285, false);
        SpawnProp(keepGroup, "Spire_OuterL", "spire_gothic_1", new Vector2(-14.5f, 10.6f), 5.8f, -285, false);
        SpawnProp(keepGroup, "Spire_OuterR", "spire_gothic_1", new Vector2( 14.5f, 10.6f), 5.8f, -285, false);

        SpawnProp(keepGroup, "Castle_MainKeepGate", "castle_keep_gate", new Vector2(0.0f, 6.2f), 6.5f, -250, false);
        SpawnProp(keepGroup, "Tower_KeepL", "tower_purple_2", new Vector2(-7.4f, 7.2f), 6.2f, -245, false);
        SpawnProp(keepGroup, "Tower_KeepR", "tower_purple_2", new Vector2( 7.4f, 7.2f), 6.2f, -245, false);
        SpawnProp(keepGroup, "Wall_Gargoyle_W", "fortress_wall_gargoyle", new Vector2(-13.8f, 6.0f), 5.6f, -260, false);
        SpawnProp(keepGroup, "Wall_Gargoyle_E", "fortress_wall_gargoyle", new Vector2( 13.8f, 6.0f), 5.6f, -260, false);
        SpawnProp(keepGroup, "Gatehouse_Wing_W", "castle_gatehouse", new Vector2(-22.2f, 5.8f), 5.4f, -260, false);
        SpawnProp(keepGroup, "Gatehouse_Wing_E", "castle_gatehouse", new Vector2( 22.2f, 5.8f), 5.4f, -260, false);
        SpawnProp(keepGroup, "Tower_Outer_W", "tower_purple_1", new Vector2(-26.2f, 7.0f), 6.0f, -245, false);
        SpawnProp(keepGroup, "Tower_Outer_E", "tower_purple_1", new Vector2( 26.2f, 7.0f), 6.0f, -245, false);

        SpawnProp(keepGroup, "Banner_Ext1", "banner_royal_crest", new Vector2(-10.5f, 5.2f), 3.0f, -230, false);
        SpawnProp(keepGroup, "Banner_Ext2", "banner_fleur_1", new Vector2(10.5f, 5.2f), 3.0f, -230, false);
        SpawnProp(keepGroup, "Flag_ExtW", "flag_royal_1", new Vector2(-23.0f, 6.0f), 3.4f, -230, false);
        SpawnProp(keepGroup, "Flag_ExtE", "flag_royal_2", new Vector2( 23.0f, 6.0f), 3.4f, -230, false);
        SpawnProp(keepGroup, "GateGuard_L", "armor_guard_1", new Vector2(-2.4f, 3.8f), 2.6f, 0, true, -0.75f);
        SpawnProp(keepGroup, "GateGuard_R", "armor_guard_2", new Vector2( 2.4f, 3.8f), 2.6f, 0, true, -0.75f);

        keepBeacon = CreateWorldText(keepGroup, "KeepGate_EnterMarker", ">> MASUK KE DALAM ISTANA <<", new Vector3(0.0f, 5.4f, 0f), 3.4f, 220);

        // 4. Taman & Lapangan Latihan (Sayap Kiri)
        var gardenGroup = new GameObject("Garden_And_TrainingWing").transform;
        gardenGroup.SetParent(root, false);
        SpawnProp(gardenGroup, "RoyalCarriage", "carriage_royal", new Vector2(-21.2f, 1.8f), 3.4f, 0, true, -0.85f);
        SpawnProp(gardenGroup, "Cart_Supply", "cart_wood", new Vector2(-21.5f, -5.5f), 2.8f, 0, true, -0.60f);
        SpawnProp(gardenGroup, "NoticeBoard", "notice_board", new Vector2(-22.5f, -0.8f), 2.8f, 0, true, -0.65f);

        SpawnProp(gardenGroup, "GardenGazebo", "gazebo_stone", new Vector2(-16.2f, 2.2f), 4.4f, 0, true, -1.6f);
        SpawnProp(gardenGroup, "Hedge_TL", "hedge_tl", new Vector2(-19.0f, -4.6f), 3.2f, 0, true, -0.7f);
        SpawnProp(gardenGroup, "Hedge_BR", "hedge_br", new Vector2(-15.5f, -5.8f), 3.2f, 0, true, -0.7f);
        SpawnProp(gardenGroup, "Topiary_Lion", "topiary_lion", new Vector2(-13.2f, 2.4f), 3.0f, 0, true, -0.75f);
        SpawnProp(gardenGroup, "Topiary_Trees", "topiary_trees", new Vector2(-19.5f, 3.6f), 3.0f, 0, true, -0.75f);
        SpawnProp(gardenGroup, "FlowerBed_W1", "flower_bed_long", new Vector2(-11.5f, 3.4f), 3.0f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "FlowerBed_W2", "flower_bed_sm_1", new Vector2(-17.2f, -4.0f), 2.9f, 0, true, -0.5f);

        SpawnProp(gardenGroup, "RoyalTent", "tent_royal", new Vector2(-9.5f, 2.0f), 4.0f, 0, true, -1.2f);
        SpawnProp(gardenGroup, "Dummy_1", "dummy_1", new Vector2(-12.8f, -0.5f), 2.5f, 0, true, -0.6f);
        SpawnProp(gardenGroup, "Dummy_2", "dummy_2", new Vector2(-11.2f, -0.3f), 2.5f, 0, true, -0.6f);
        SpawnProp(gardenGroup, "Dummy_3", "dummy_3", new Vector2(-13.8f, -2.8f), 2.5f, 0, true, -0.6f);
        SpawnProp(gardenGroup, "Target_1", "target_1", new Vector2(-6.5f, 1.6f), 2.5f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Target_2", "target_2", new Vector2(-5.2f, 1.6f), 2.5f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Rack_Swords", "rack_swords", new Vector2(-6.4f, -0.2f), 2.6f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Rack_Spears", "rack_spears", new Vector2(-4.8f, 0.2f), 2.6f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Barrels_W", "barrels", new Vector2(-14.0f, -5.8f), 2.5f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Crates_W", "crates", new Vector2(-6.2f, -5.8f), 2.5f, 0, true, -0.5f);
        SpawnGlowProp(gardenGroup, "Lamp_W1", "lamp_double", new Vector2(-13.8f, 0.6f), 3.1f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(gardenGroup, "Lamp_W2", "lamp_double", new Vector2(-5.0f, -3.8f), 3.1f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));

        // 5. Alun-Alun Air Mancur & Patung (Sayap Kanan)
        var plazaGroup = new GameObject("Fountain_Plaza").transform;
        plazaGroup.SetParent(root, false);
        SpawnProp(plazaGroup, "RoyalFountain", "fountain_purple", new Vector2(12.0f, 0.4f), 4.6f, 0, true, -1.6f);
        SpawnProp(plazaGroup, "Statue_King", "statue_king", new Vector2(7.6f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnProp(plazaGroup, "Statue_Knight", "statue_knight", new Vector2(16.4f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnProp(plazaGroup, "Statue_Griffin", "statue_griffin", new Vector2(7.6f, -4.6f), 3.2f, 0, true, -1.1f);
        SpawnProp(plazaGroup, "Statue_Lion", "statue_lion", new Vector2(16.4f, -4.6f), 3.2f, 0, true, -0.9f);
        SpawnProp(plazaGroup, "Statue_Horse", "statue_horse", new Vector2(21.2f, -1.0f), 3.2f, 0, true, -1.1f);
        SpawnProp(plazaGroup, "Bench_MidL", "bench_stone", new Vector2(10.0f, -5.2f), 2.8f, 0, true, -0.5f);
        SpawnProp(plazaGroup, "Bench_MidR", "bench_stone", new Vector2(14.0f, -5.2f), 2.8f, 0, true, -0.5f);
        SpawnProp(plazaGroup, "Well_Stone", "well_stone", new Vector2(21.2f, -4.8f), 2.9f, 0, true, -0.8f);
        SpawnProp(plazaGroup, "Sundial", "sundial", new Vector2(21.2f, 1.9f), 2.9f, 0, true, -0.7f);
        SpawnGlowProp(plazaGroup, "Lamp_PlazaL", "lamp_single", new Vector2(9.2f, 1.9f), 3.1f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Lamp_PlazaR", "lamp_single", new Vector2(14.8f, 1.9f), 3.1f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Brazier_PlazaL", "brazier_purple_1", new Vector2(5.2f, -0.2f), 2.8f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Brazier_PlazaR", "brazier_purple_1", new Vector2(18.8f, -0.2f), 2.8f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));

        // 6. Pagar Selatan Halaman Luar
        var southGroup = new GameObject("South_Perimeter").transform;
        southGroup.SetParent(root, false);
        SpawnProp(southGroup, "Gate_South_Main", "gate_ornate_lamps", new Vector2(0.0f, -8.0f), 3.6f, 180, false);
        SpawnProp(southGroup, "Gate_Palace_W", "gate_palace_gold", new Vector2(-12.0f, -8.0f), 3.5f, 180, false);
        SpawnProp(southGroup, "Gate_Palace_E", "gate_palace_gold", new Vector2( 12.0f, -8.0f), 3.5f, 180, false);
        SpawnProp(southGroup, "Fence_SW_Edge", "fence_iron", new Vector2(-21.5f, -8.1f), 3.4f, 180, false);
        SpawnProp(southGroup, "Fence_SE_Edge", "fence_iron", new Vector2( 21.5f, -8.1f), 3.4f, 180, false);
        SpawnProp(southGroup, "Balustrade_SL", "balustrade_fl_1", new Vector2(-5.4f, -8.1f), 3.3f, 180, false);
        SpawnProp(southGroup, "Balustrade_SR", "balustrade_fl_2", new Vector2( 5.4f, -8.1f), 3.3f, 180, false);

        // 7. Colliders Area 1 (Bisa langsung di-adjust di Scene View!)
        var colGroup = new GameObject("Courtyard_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthWall_L", new Vector2(-14.6f, 5.2f), new Vector2(25.0f, 2.4f));
        CreateBoxCol(colGroup, "Col_NorthWall_R", new Vector2( 14.6f, 5.2f), new Vector2(25.0f, 2.4f));
        CreateBoxCol(colGroup, "Col_KeepDoorStop", new Vector2(0.0f, 5.3f), new Vector2(4.4f, 1.0f));
        CreateBoxCol(colGroup, "Col_SouthWall", new Vector2(0.0f, -8.3f), new Vector2(56.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_WestWall", new Vector2(-26.8f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_EastWall", new Vector2( 26.0f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_RoyalFountain", new Vector2(12.0f, -0.55f), new Vector2(4.4f, 2.2f));
        CreateBoxCol(colGroup, "Col_GardenGazebo", new Vector2(-16.2f, 1.4f), new Vector2(3.2f, 1.8f));
        CreateBoxCol(colGroup, "Col_RoyalTent", new Vector2(-9.5f, 1.55f), new Vector2(3.1f, 1.6f));
        CreateBoxCol(colGroup, "Col_RoyalCarriage", new Vector2(-21.2f, 1.4f), new Vector2(4.3f, 1.4f));
        CreateBoxCol(colGroup, "Col_Statue_King", new Vector2(7.6f, 1.35f), new Vector2(1.6f, 1.1f));
        CreateBoxCol(colGroup, "Col_Statue_Knight", new Vector2(16.4f, 1.35f), new Vector2(1.6f, 1.1f));
        CreateBoxCol(colGroup, "Col_Statue_Griffin", new Vector2(7.6f, -5.25f), new Vector2(1.6f, 1.0f));
        CreateBoxCol(colGroup, "Col_Statue_Lion", new Vector2(16.4f, -5.25f), new Vector2(1.6f, 1.0f));

        return rootGo;
    }

    private static GameObject BuildArea2Interior(out GameObject riftRoot)
    {
        var rootGo = new GameObject("Area2_DalamIstana");
        Transform root = rootGo.transform;

        CreateChildSprite(root, "InteriorDarkBackdrop", "solid_white_4x4", new Vector3(0f, 1f, 5f), new Vector3(78f, 42f, 1f), -500, new Color(0.03f, 0.015f, 0.06f, 1f));

        // 1. Lantai Marmer & Karpet Dalam Istana
        var floorGroup = new GameObject("Floor_MarbleAndCarpets").transform;
        floorGroup.SetParent(root, false);

        Sprite marble = LoadEnv("tile_marble_check");
        Sprite border = LoadEnv("tile_carpet_border");
        Sprite crest  = LoadEnv("tile_crest_gold");
        for (int ix = -6; ix <= 6; ix++)
        {
            float gx = ix * 3.05f;
            for (int iy = -2; iy <= 2; iy++)
            {
                float gy = iy * 2.50f - 1.2f;
                Sprite s = marble;
                if (Mathf.Abs(ix) <= 1 && iy >= 0 && crest != null) s = crest;
                else if ((Mathf.Abs(ix) == 2 || iy == -2) && border != null) s = border;
                CreateTile(floorGroup, "InFloor_" + ix + "_" + iy, s, new Vector2(gx, gy), 3.20f, -420);
            }
        }

        Sprite cCrimson = LoadEnv("carpet_crimson");
        Sprite rCrimson = LoadEnv("carpet_runner_crimson");
        Sprite rPurple  = LoadEnv("carpet_runner_purple");
        for (int i = 0; i < 5; i++)
            CreateTile(floorGroup, "ThroneAxisCarpet_" + i, cCrimson, new Vector2(0.0f, -5.8f + i * 2.25f), 3.60f, -355);
        for (int i = 0; i < 4; i++)
        {
            CreateTile(floorGroup, "WestWingRunner_" + i, rPurple, new Vector2(-15.5f + i * 3.2f, -1.2f), 3.35f, -360);
            CreateTile(floorGroup, "EastWingRunner_" + i, rCrimson, new Vector2( 5.9f + i * 3.2f, -1.2f), 3.35f, -360);
        }

        // 2. Dinding Utara, Pilar Emas, Kaca Patri, Chandelier, & Tahta Agung
        var hallGroup = new GameObject("Walls_ThroneAndArches").transform;
        hallGroup.SetParent(root, false);

        for (int i = -4; i <= 4; i++)
        {
            if (i == 0) continue;
            SpawnProp(hallGroup, "IndoorWallArch_" + i, "double_arch_open", new Vector2(i * 4.25f, 6.2f), 4.6f, -310, false);
        }

        SpawnProp(hallGroup, "Throne_AlcoveDais", "alcove_dais", new Vector2(0.0f, 6.2f), 5.4f, -260, false);
        SpawnProp(hallGroup, "Royal_Throne", "throne_royal", new Vector2(0.0f, 5.0f), 4.6f, 0, true, -1.6f);

        SpawnGlowProp(hallGroup, "StainedGlass_L1", "stained_glass_1", new Vector2(-7.4f, 6.6f), 5.0f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "StainedGlass_L2", "stained_glass_2", new Vector2(-14.8f, 6.6f), 5.0f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "StainedGlass_R1", "stained_glass_1", new Vector2( 7.4f, 6.6f), 5.0f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "StainedGlass_R2", "stained_glass_2", new Vector2( 14.8f, 6.6f), 5.0f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));

        SpawnProp(hallGroup, "Curtain_L1", "curtain_crimson", new Vector2(-11.0f, 6.5f), 4.0f, -235, false);
        SpawnProp(hallGroup, "Curtain_R1", "curtain_purple", new Vector2( 11.0f, 6.5f), 4.0f, -235, false);
        SpawnProp(hallGroup, "Banner_ThroneL", "banner_royal_crest", new Vector2(-3.6f, 6.2f), 3.1f, -230, false);
        SpawnProp(hallGroup, "Banner_ThroneR", "banner_royal_crest", new Vector2( 3.6f, 6.2f), 3.1f, -230, false);
        SpawnProp(hallGroup, "WallShield_L", "wall_shield_purple", new Vector2(-18.5f, 6.4f), 3.1f, -230, false);
        SpawnProp(hallGroup, "WallShield_R", "wall_shield_purple", new Vector2( 18.5f, 6.4f), 3.1f, -230, false);

        SpawnProp(hallGroup, "Pillar_In_NL1", "pillar_gold_3", new Vector2(-4.5f, 5.0f), 5.2f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NR1", "pillar_gold_3", new Vector2( 4.5f, 5.0f), 5.2f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NL2", "pillar_gold_1", new Vector2(-10.2f, 5.0f), 5.2f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NR2", "pillar_gold_2", new Vector2( 10.2f, 5.0f), 5.2f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_SL", "pillar_gold_2", new Vector2(-4.5f, -3.5f), 4.8f, 0, true, -2.0f);
        SpawnProp(hallGroup, "Pillar_In_SR", "pillar_gold_1", new Vector2( 4.5f, -3.5f), 4.8f, 0, true, -2.0f);

        SpawnGlowProp(hallGroup, "Chandelier_WL", "chandelier_purple", new Vector2(-5.8f, 6.4f), 4.2f, new Vector3(0f, -0.2f, 0f), new Color(0.85f, 0.45f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "Chandelier_ER", "chandelier_purple", new Vector2( 5.8f, 6.4f), 4.2f, new Vector3(0f, -0.2f, 0f), new Color(0.85f, 0.45f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "Chandelier_W2", "chandelier_purple", new Vector2(-13.8f, 6.4f), 4.0f, new Vector3(0f, -0.2f, 0f), new Color(0.85f, 0.45f, 1f, 0.42f));
        SpawnGlowProp(hallGroup, "Chandelier_E2", "chandelier_purple", new Vector2( 13.8f, 6.4f), 4.0f, new Vector3(0f, -0.2f, 0f), new Color(0.85f, 0.45f, 1f, 0.42f));

        SpawnProp(hallGroup, "ThroneGriffin_L", "statue_griffin_l", new Vector2(-3.0f, 3.4f), 3.2f, 0, true, -1.0f);
        SpawnProp(hallGroup, "ThroneGriffin_R", "statue_griffin_r", new Vector2( 3.0f, 3.4f), 3.2f, 0, true, -1.0f);
        SpawnProp(hallGroup, "ThroneBrazier_L", "brazier_bowl_1", new Vector2(-2.6f, 0.8f), 2.8f, 0, true, -0.55f);
        SpawnProp(hallGroup, "ThroneBrazier_R", "brazier_bowl_1", new Vector2( 2.6f, 0.8f), 2.8f, 0, true, -0.55f);
        SpawnProp(hallGroup, "HallArmor_L1", "armor_guard_1", new Vector2(-3.2f, -1.2f), 2.8f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_R1", "armor_guard_2", new Vector2( 3.2f, -1.2f), 2.8f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_L2", "armor_guard_3", new Vector2(-3.2f, -4.6f), 2.8f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_R2", "armor_guard_1", new Vector2( 3.2f, -4.6f), 2.8f, 0, true, -0.8f);

        // 3. Sayap Barat Dalam Istana (Perjamuan & Perpustakaan)
        var westGroup = new GameObject("WestWing_BanquetAndLibrary").transform;
        westGroup.SetParent(root, false);
        SpawnProp(westGroup, "BanquetTable_N", "table_banquet_chairs", new Vector2(-12.2f, 1.5f), 3.6f, 0, true, -0.95f);
        SpawnProp(westGroup, "Table_Purple_S", "table_purple_cloth", new Vector2(-12.2f, -3.6f), 3.4f, 0, true, -0.75f);
        SpawnProp(westGroup, "BookPedestal_1", "book_pedestal_1", new Vector2(-16.8f, 1.8f), 2.9f, 0, true, -0.6f);
        SpawnProp(westGroup, "BookPedestal_2", "book_pedestal_2", new Vector2(-16.8f, -1.2f), 2.9f, 0, true, -0.6f);
        SpawnProp(westGroup, "RoyalChest_W", "chest_gold", new Vector2(-17.2f, -4.6f), 2.8f, 0, true, -0.5f);
        SpawnProp(westGroup, "Plant_W1", "plant_indoor_tall", new Vector2(-18.2f, 3.0f), 2.8f, 0, true, -0.8f);
        SpawnProp(westGroup, "Plant_W2", "plant_indoor_1", new Vector2(-7.5f, -4.6f), 2.7f, 0, true, -0.6f);
        SpawnGlowProp(westGroup, "Candelabra_W", "candelabra", new Vector2(-7.8f, 2.5f), 3.2f, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.72f, 0.92f, 0.40f));

        // 4. Sayap Timur Dalam Istana (Tangga Agung & Pusaka)
        var eastGroup = new GameObject("EastWing_GrandStair").transform;
        eastGroup.SetParent(root, false);
        SpawnProp(eastGroup, "GrandStair_Indoor", "grand_stair_purple", new Vector2(13.8f, 3.2f), 4.8f, 0, true, -1.8f);
        SpawnProp(eastGroup, "Table_East", "table_purple_cloth", new Vector2(12.2f, -3.6f), 3.4f, 0, true, -0.75f);
        SpawnProp(eastGroup, "BookPedestal_E", "book_pedestal_1", new Vector2(7.5f, -4.2f), 2.9f, 0, true, -0.6f);
        SpawnProp(eastGroup, "RoyalChest_E", "chest_gold", new Vector2(17.2f, -4.6f), 2.8f, 0, true, -0.5f);
        SpawnProp(eastGroup, "Plant_E1", "plant_indoor_2", new Vector2(18.0f, -1.8f), 2.7f, 0, true, -0.6f);
        SpawnGlowProp(eastGroup, "Candelabra_E", "candelabra", new Vector2(7.8f, 2.5f), 3.2f, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.72f, 0.92f, 0.40f));

        // 5. Dinding Selatan & Pintu Keluar ke Halaman
        var southGroup = new GameObject("South_Perimeter_Exit").transform;
        southGroup.SetParent(root, false);
        SpawnProp(southGroup, "SouthDoor_Arch", "arch_stone_open", new Vector2(0.0f, -7.2f), 4.5f, 190, false);
        SpawnProp(southGroup, "SouthRail_L1", "balustrade_long", new Vector2(-6.5f, -7.4f), 3.6f, 190, false);
        SpawnProp(southGroup, "SouthRail_L2", "balustrade_long", new Vector2(-14.0f, -7.4f), 3.6f, 190, false);
        SpawnProp(southGroup, "SouthRail_R1", "balustrade_long", new Vector2( 6.5f, -7.4f), 3.6f, 190, false);
        SpawnProp(southGroup, "SouthRail_R2", "balustrade_long", new Vector2( 14.0f, -7.4f), 3.6f, 190, false);

        // 6. Colliders Area 2
        var colGroup = new GameObject("Interior_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthWall", new Vector2(0.0f, 4.4f), new Vector2(44.0f, 2.2f));
        CreateBoxCol(colGroup, "Col_RoyalThroneDais", new Vector2(0.0f, 3.5f), new Vector2(4.4f, 1.6f));
        CreateBoxCol(colGroup, "Col_SouthWall_L", new Vector2(-11.4f, -7.7f), new Vector2(19.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_SouthWall_R", new Vector2( 11.4f, -7.7f), new Vector2(19.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_WestWall", new Vector2(-20.8f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_EastWall", new Vector2( 20.8f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_BanquetTable", new Vector2(-12.2f, 1.2f), new Vector2(5.4f, 1.8f));
        CreateBoxCol(colGroup, "Col_TableWest", new Vector2(-12.2f, -3.7f), new Vector2(4.8f, 1.5f));
        CreateBoxCol(colGroup, "Col_TableEast", new Vector2( 12.2f, -3.7f), new Vector2(4.8f, 1.5f));
        CreateBoxCol(colGroup, "Col_GrandStair", new Vector2(13.8f, 2.2f), new Vector2(7.2f, 2.6f));

        // 7. Rift Kehancuran
        riftRoot = new GameObject("Throne_CataclysmRift");
        riftRoot.transform.SetParent(root, false);
        riftRoot.transform.position = new Vector3(0.0f, 5.2f, 0f);
        Sprite runic  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Stage1/VFX/vfx_runic_circle.png");
        Sprite vortex = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Stage1/VFX/vfx_void_vortex.png");
        if (runic != null)
            CreateTile(riftRoot.transform, "RiftCircle", runic, Vector2.zero, 1.5f, 60, new Color(0.95f, 0.30f, 0.75f, 0.90f));
        if (vortex != null)
            CreateTile(riftRoot.transform, "RiftSwirl", vortex, Vector2.zero, 2.5f, 61, new Color(0.88f, 0.25f, 1f, 0.95f));
        riftRoot.SetActive(false);

        return rootGo;
    }

    private static GameObject BuildYoungAether()
    {
        var go = new GameObject("YoungAether");
        go.transform.position = new Vector3(-22.2f, -2.4f, 0f);
        go.transform.localScale = new Vector3(0.44f, 0.44f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadChar("aether_chibi_down_0");
        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.55f, 5, true);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.drag = 8f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.offset = new Vector2(0f, -0.82f);
        col.size = new Vector2(0.80f, 0.62f);

        CreateChildSprite(go.transform, "Shadow", "radial_glow_48", new Vector3(0f, -1.24f, 0f), new Vector3(1.20f, 0.38f, 1f), -290, new Color(0.05f, 0.02f, 0.12f, 0.65f));
        return go;
    }

    private static GameObject BuildYoungElora()
    {
        var go = new GameObject("YoungElora");
        go.transform.position = new Vector3(-12.6f, -1.6f, 0f);
        go.transform.localScale = new Vector3(0.43f, 0.43f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadChar("elora_chibi_down_0");
        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.54f, 4, true);

        CreateChildSprite(go.transform, "Shadow", "radial_glow_48", new Vector3(0f, -1.24f, 0f), new Vector3(1.20f, 0.38f, 1f), -290, new Color(0.05f, 0.02f, 0.12f, 0.62f));
        CreateWorldText(go.transform, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
        return go;
    }

    private static GameObject BuildWaypointsAndTriggers()
    {
        var root = new GameObject("Story_Waypoints_And_Triggers");
        CreatePoint(root.transform, "Spawn_TownStart", new Vector2(-22.2f, -2.4f));
        CreatePoint(root.transform, "Spot_0_MarketPlay", new Vector2(-12.6f, -1.6f));
        CreatePoint(root.transform, "Spot_0b_NoblePlaza", new Vector2(8.8f, -1.4f));
        CreatePoint(root.transform, "Trigger_EnterCourtyard", new Vector2(24.6f, 0.25f));
        CreatePoint(root.transform, "Bounds_Town_SW", new Vector2(-26.8f, -7.0f));
        CreatePoint(root.transform, "Bounds_Town_NE", new Vector2( 26.8f,  3.8f));

        CreatePoint(root.transform, "Spawn_CourtyardStart", new Vector2(-21.2f, -2.5f));
        CreatePoint(root.transform, "Spot_1_TrainingYard", new Vector2(-9.5f, -1.8f));
        CreatePoint(root.transform, "Spot_2_FountainPlaza", new Vector2(12.0f, -2.6f));
        CreatePoint(root.transform, "Trigger_EnterKeepGate", new Vector2(0.0f, 4.05f));
        CreatePoint(root.transform, "Spawn_InteriorArrival", new Vector2(0.0f, -4.8f));
        CreatePoint(root.transform, "Trigger_ExitToCourtyard", new Vector2(0.0f, -6.35f));
        CreatePoint(root.transform, "Spot_3_ThroneRoom", new Vector2(0.0f, 1.4f));
        CreatePoint(root.transform, "Bounds_Courtyard_SW", new Vector2(-25.2f, -7.0f));
        CreatePoint(root.transform, "Bounds_Courtyard_NE", new Vector2( 24.2f,  4.3f));
        CreatePoint(root.transform, "Bounds_Interior_SW", new Vector2(-19.2f, -6.6f));
        CreatePoint(root.transform, "Bounds_Interior_NE", new Vector2( 19.2f,  3.1f));
        return root;
    }

    private static void BuildAmbientMotes()
    {
        var motesRoot = new GameObject("Palace_AmbientMotes");
        Sprite glow = LoadEnv("radial_glow_48");
        for (int i = 0; i < 24; i++)
        {
            float rx = -21f + ((i * 73) % 42);
            float ry = -5.5f + ((i * 37) % 10);
            float sz = 0.20f + (i % 4) * 0.04f;
            var p = new GameObject("PalaceMote_" + i);
            p.transform.SetParent(motesRoot.transform, false);
            p.transform.position = new Vector3(rx, ry, 0f);
            p.transform.localScale = new Vector3(sz, sz, 1f);
            var sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = glow;
            sr.color = new Color(0.88f, 0.65f, 1f, 0.55f);
            sr.sortingOrder = 120;
        }
    }

    private static void CreatePoint(Transform parent, string name, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
    }

    private static void CreateBoxCol(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = size;
    }

    private static GameObject CreateChildSprite(Transform parent, string name, string envSprite, Vector3 pos, Vector3 scale, int sortingOrder, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadEnv(envSprite);
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private static void CreateTile(Transform parent, string name, Sprite sprite, Vector2 pos, float scale, int sortingOrder, Color? color = null)
    {
        if (sprite == null) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (color.HasValue) sr.color = color.Value;
        sr.sortingOrder = sortingOrder;
    }

    private static Transform SpawnProp(Transform parent, string name, string envSprite, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        return SpawnSpriteProp(parent, name, LoadEnv(envSprite), pos, scale, fixedOrder, useYSort, footOffset);
    }

    private static Transform SpawnTownProp(Transform parent, string name, string townSprite, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        return SpawnSpriteProp(parent, name, LoadTown(townSprite), pos, scale, fixedOrder, useYSort, footOffset);
    }

    private static Transform SpawnSpriteProp(Transform parent, string name, Sprite s, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        if (s == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (useYSort)
        {
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(footOffset, fixedOrder, false);
        }
        else
        {
            sr.sortingOrder = fixedOrder;
        }
        return go.transform;
    }

    private static void SpawnGlowProp(Transform parent, string name, string envSprite, Vector2 pos, float scale, Vector3 haloOffset, Color haloColor)
    {
        Transform tr = SpawnProp(parent, name, envSprite, pos, scale, 0, true, -0.95f);
        if (tr == null) return;
        CreateChildSprite(tr, "PropHalo", "radial_glow_48", haloOffset, new Vector3(1.55f, 1.55f, 1f), -220, haloColor);
    }

    private static void SpawnTownGlowProp(Transform parent, string name, string townSprite, Vector2 pos, float scale, Vector3 haloOffset, Color haloColor)
    {
        Transform tr = SpawnTownProp(parent, name, townSprite, pos, scale, 0, true, -0.95f);
        if (tr == null) return;
        CreateChildSprite(tr, "PropHalo", "radial_glow_48", haloOffset, new Vector3(1.55f, 1.55f, 1f), -220, haloColor);
    }

    private static GameObject CreateWorldText(Transform parent, string name, string label, Vector3 localPos, float fontSize, int sortingOrder)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tmp = go.GetComponent<TextMeshPro>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.88f, 0.42f, 1f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(18, 8, 36, 255);
        go.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
        return go;
    }
}
