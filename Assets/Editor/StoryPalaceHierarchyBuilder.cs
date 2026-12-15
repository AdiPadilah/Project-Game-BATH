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
        cam.transform.position = new Vector3(0.0f, -16.5f, -10f);

        // Pastikan StoryController memiliki StoryScene & ChildhoodFlashbackController
        GameObject scGo = GameObject.Find("StoryController");
        if (scGo == null) scGo = new GameObject("StoryController");
        if (scGo.GetComponent<StoryScene>() == null) scGo.AddComponent<StoryScene>();
        ChildhoodFlashbackController ctrl = scGo.GetComponent<ChildhoodFlashbackController>();
        if (ctrl == null) ctrl = scGo.AddComponent<ChildhoodFlashbackController>();

        GameObject townRoot       = BuildArea0Town(out GameObject townBeacon);
        GameObject courtyardRoot  = BuildArea1Courtyard(out GameObject keepBeacon);
        GameObject interiorRoot   = BuildArea2Interior(out GameObject riftRoot);
        GameObject upperFloorRoot = BuildArea3UpperFloor();
        GameObject shopsRoot      = BuildArea4ShopInteriors();
        GameObject diningRoomRoot = BuildArea5DiningRoom();
        GameObject aetherGo       = BuildYoungAether();
        GameObject eloraGo        = BuildYoungElora();
        GameObject waypointsRoot  = BuildWaypointsAndTriggers();
        BuildAmbientMotes();

        // Mulai dengan Area 0 (Kota Asteria Siang) aktif di Edit Mode
        townRoot.SetActive(true);
        courtyardRoot.SetActive(false);
        interiorRoot.SetActive(false);
        upperFloorRoot.SetActive(false);
        shopsRoot.SetActive(false);
        diningRoomRoot.SetActive(false);

        // Sambungkan semua referensi SerializeField pada ChildhoodFlashbackController
        var so = new SerializedObject(ctrl);
        so.FindProperty("townRoot").objectReferenceValue              = townRoot;
        so.FindProperty("courtyardRoot").objectReferenceValue         = courtyardRoot;
        so.FindProperty("interiorRoot").objectReferenceValue          = interiorRoot;
        so.FindProperty("upperFloorRoot").objectReferenceValue        = upperFloorRoot;
        so.FindProperty("shopsRoot").objectReferenceValue             = shopsRoot;
        so.FindProperty("diningRoomRoot").objectReferenceValue        = diningRoomRoot;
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

    [MenuItem("Tools/Story/Preview Area 3 - Lorong Mewah & Kamar Tidur")]
    public static void PreviewArea3UpperFloor()
    {
        ToggleAreaPreview(3);
    }

    [MenuItem("Tools/Story/Preview Area 4 - Dalam Toko Kota")]
    public static void PreviewArea4Shops()
    {
        ToggleAreaPreview(4);
    }

    [MenuItem("Tools/Story/Preview Area 5 - Ruang Makan Keluarga")]
    public static void PreviewArea5Dining()
    {
        ToggleAreaPreview(5);
    }

    private static void ToggleAreaPreview(int zoneIndex)
    {
        var a0 = FindInActiveScene("Area0_KotaAsteria");
        var a1 = FindInActiveScene("Area1_HalamanIstana");
        var a2 = FindInActiveScene("Area2_DalamIstana");
        var a3 = FindInActiveScene("Area3_LorongDanKamar");
        var a4 = FindInActiveScene("Area4_TokoKota");
        var a5 = FindInActiveScene("Area5_RuangMakan");
        if (a0 != null) a0.SetActive(zoneIndex == 0);
        if (a1 != null) a1.SetActive(zoneIndex == 1);
        if (a2 != null) a2.SetActive(zoneIndex == 2);
        if (a3 != null) a3.SetActive(zoneIndex == 3);
        if (a4 != null) a4.SetActive(zoneIndex == 4);
        if (a5 != null) a5.SetActive(zoneIndex == 5);

        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 focus = zoneIndex == 0 ? new Vector3(0f, 0f, 0f) : (zoneIndex == 1 ? new Vector3(0f, 2f, 0f) : (zoneIndex == 4 ? new Vector3(0f, 0f, 0f) : new Vector3(0f, 1.5f, 0f)));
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
            "Area0_KotaAsteria", "Area1_HalamanIstana", "Area2_DalamIstana", "Area3_LorongDanKamar", "Area4_TokoKota", "Area5_RuangMakan",
            "YoungAether", "YoungElora", "Story_Waypoints_And_Triggers", "Palace_AmbientMotes"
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

    private struct TownPlacement
    {
        public string name, spr;
        public float x, y, sc, fy;
        public TownPlacement(string n, string s, float x, float y, float sc, float fy)
        { name = n; spr = s; this.x = x; this.y = y; this.sc = sc; this.fy = fy; }
    }

    private static void SpawnTownBatch(Transform parent, TownPlacement[] items)
    {
        foreach (var it in items)
            SpawnTownProp(parent, it.name, it.spr, new Vector2(it.x, it.y), it.sc, 0, true, it.fy);
    }

    private static GameObject BuildArea0Town(out GameObject townBeacon)
    {
        var rootGo = new GameObject("Area0_KotaAsteria");
        Transform root = rootGo.transform;

        CreateChildSprite(root, "TownSky", "solid_white_4x4", new Vector3(0f, 0f, 5f), new Vector3(135f, 85f, 1f), -500, new Color(0.56f, 0.78f, 0.96f, 1f));
        CreateChildSprite(root, "TownSunsetVeil", "solid_white_4x4", new Vector3(0f, 0f, -1f), new Vector3(135f, 85f, 1f), -405, new Color(1f, 0.46f, 0.12f, 0f));

        // 1. Lantai Kota Modern: Jalan Kota Ber-Trotoar, Perempatan, Rumput Taman & Marmer (grid 3.00 x 3.00 dari sprite 42x42)
        var floorGroup = new GameObject("Town_Floor").transform;
        floorGroup.SetParent(root, false);
        Sprite crest  = LoadEnv("tile_crest_gold");
        Sprite marble = LoadEnv("tile_marble_check");
        const float tileStep = 3.00f;
        const float tileScale = 7.22f; // 0.42 * 7.22 = 3.0324 unit (tumpang ~2px bebas celah/seam!)

        int[] roadYs = { -6, 0, 5 };
        for (int ix = -13; ix <= 13; ix++)
        {
            float gx = ix * tileStep;
            bool outerSide = Mathf.Abs(ix) >= 12;
            int pxWrap = ((ix % 3) + 3) % 3;
            for (int iy = -9; iy <= 8; iy++)
            {
                float gy = iy * tileStep;
                int pyWrap = (2 - (((iy % 3) + 3) % 3)) % 3;

                if (outerSide || iy <= -8 || iy >= 7)
                {
                    int v = Mathf.Abs(ix * 5 + iy * 7) % 11;
                    string gName = (v == 0) ? "grass_flower_violet" : (v == 1 ? "grass_flower_blue" : (v == 2 ? "grass_flower_yellow" : ("grass_park_" + pyWrap + "_" + pxWrap)));
                    CreateTile(floorGroup, "OuterLawn_" + ix + "_" + iy, LoadTown(gName), new Vector2(gx, gy), tileScale, -435);
                    continue;
                }

                // Poros Kerajaan Tengah (X = -3..+3 Marmer + Krest Emas) & Alun-Alun Tengah
                if (Mathf.Abs(ix) <= 1 || (Mathf.Abs(ix) <= 2 && Mathf.Abs(iy) <= 1))
                {
                    if (ix == 0 && (iy == -5 || iy == -3 || iy == 3 || iy == 6) && crest != null)
                        CreateTileScaled(floorGroup, "TownFloor_" + ix + "_" + iy, crest, new Vector2(gx, gy), new Vector2(3.15f, 3.74f), -416);
                    else if (marble != null)
                        CreateTileScaled(floorGroup, "TownFloor_" + ix + "_" + iy, marble, new Vector2(gx, gy), new Vector2(3.12f, 3.74f), -416);
                    else
                        CreateTile(floorGroup, "TownFloor_" + ix + "_" + iy, LoadTown("road_sidewalk_flat"), new Vector2(gx, gy), tileScale, -420);
                    continue;
                }

                Sprite s = null;
                // A) Perempatan 3x3 di Persimpangan Avenue Vertikal (ix = ±6) dan Jalan Horizontal (iy in {-6, 0, 5})
                for (int rIdx = 0; rIdx < roadYs.Length && s == null; rIdx++)
                {
                    int ry = roadYs[rIdx];
                    int dy = iy - ry;
                    if (Mathf.Abs(dy) > 1) continue;
                    int dxL = ix - (-6);
                    int dxR = ix - 6;
                    int dx = Mathf.Abs(dxL) <= 1 ? dxL : (Mathf.Abs(dxR) <= 1 ? dxR : 99);
                    if (Mathf.Abs(dx) <= 1)
                    {
                        string[,] cMap = {
                            { "road_cross_sw", "road_cross_s", "road_cross_se" },
                            { "road_cross_w",  "road_cross_c", "road_cross_e"  },
                            { "road_cross_nw", "road_cross_n", "road_cross_ne" }
                        };
                        s = LoadTown(cMap[dy + 1, dx + 1]);
                    }
                }

                // B) Jalan Horizontal Utama & Trotoar Atas/Bawah
                if (s == null)
                {
                    bool onHoriz = (iy == -6 || iy == 0 || iy == 5);
                    bool topCurb = (iy == -5 || iy == 1 || iy == 6);
                    bool botCurb = (iy == -7 || iy == -1 || iy == 4);
                    if (onHoriz)
                        s = LoadTown((Mathf.Abs(ix) % 3 == 0) ? "road_street_mid_grate" : ("road_street_mid_" + (Mathf.Abs(ix) % 2)));
                    else if (topCurb)
                        s = LoadTown("road_sidewalk_top_" + (Mathf.Abs(ix) % 3));
                    else if (botCurb)
                        s = LoadTown((Mathf.Abs(ix) % 4 == 0) ? "road_sidewalk_bot_grate" : ("road_sidewalk_bot_" + (Mathf.Abs(ix) % 2)));
                }

                // C) Avenue Vertikal Ber-Trotoar Penuh (ix in {-7,-6,-5} & {5,6,7})
                if (s == null)
                {
                    int dxL = ix - (-6);
                    int dxR = ix - 6;
                    int dx = Mathf.Abs(dxL) <= 1 ? dxL : (Mathf.Abs(dxR) <= 1 ? dxR : 99);
                    if (dx == -1) s = LoadTown("road_vert_curb_l");
                    else if (dx == 0) s = LoadTown("road_street_mid_" + (Mathf.Abs(iy) % 2));
                    else if (dx == 1) s = LoadTown("road_vert_curb_r");
                }

                // D) Isi Petak Kota (Semua Satu Palet Sejuk / Rumput Taman Y-Up Mulus)
                if (s == null)
                {
                    // Plaza Pasar Besar Timur & Blok Bakery/Kerajinan Selatan -> Batu Trotoar Datar Seragam!
                    if (iy <= -2 && (ix >= 2 || (ix >= -4 && ix <= -2)))
                    {
                        s = LoadTown("road_sidewalk_flat");
                    }
                    else
                    {
                        int fl = Mathf.Abs(ix * 5 + iy * 11) % 9;
                        string gKey = fl == 0 ? "grass_flower_violet" : (fl == 1 ? "grass_flower_blue" : (fl == 2 ? "grass_flower_yellow" : ("grass_park_" + pyWrap + "_" + pxWrap)));
                        s = LoadTown(gKey);
                    }
                }

                CreateTile(floorGroup, "TownFloor_" + ix + "_" + iy, s, new Vector2(gx, gy), tileScale, -420);
            }
        }
        CreateTileScaled(floorGroup, "CentralPlaza_Crest", crest, new Vector2(  0.0f,  0.0f), new Vector2(4.9f, 5.2f), -385);
        CreateTile(floorGroup, "WestPlaza_Crest",    crest, new Vector2(-11.4f,  4.4f), 3.2f, -385);
        CreateTile(floorGroup, "EastPlaza_Crest",    crest, new Vector2( 11.4f,  4.4f), 3.2f, -385);
        CreateTile(floorGroup, "Market_Crest",       crest, new Vector2( 11.4f,-12.2f), 3.6f, -385);

        // 2. Tembok Keliling Kota Rapat Tanpa Celah, Parit Luar, Gerbang Selatan & Gerbang Istana Utara
        var wallsGroup = new GameObject("City_Walls_And_Moats").transform;
        wallsGroup.SetParent(root, false);
        for (int mx = -11; mx <= 11; mx++)
            SpawnProp(wallsGroup, "SouthMoat_" + mx, "water_moat", new Vector2(mx * 3.5f, -24.0f), 3.8f, -430, false);
        for (int my = -6; my <= 6; my++)
        {
            SpawnProp(wallsGroup, "WestMoat_" + my, "water_moat", new Vector2(-39.6f, my * 3.6f), 3.8f, -430, false);
            SpawnProp(wallsGroup, "EastMoat_" + my, "water_moat", new Vector2( 39.6f, my * 3.6f), 3.8f, -430, false);
        }

        SpawnTownProp(wallsGroup, "SouthGate_Bridge",     "town_bridge_large",   new Vector2(  0.0f, -23.0f), 2.85f, -350, false);
        SpawnTownProp(wallsGroup, "SouthGate_Gatehouse",  "fort_gatehouse_main", new Vector2(  0.0f, -20.2f), 3.20f, -240, false);
        SpawnTownProp(wallsGroup, "SouthGate_BannerL",    "fort_banner_1",       new Vector2( -2.6f, -19.2f), 1.95f, -235, false);
        SpawnTownProp(wallsGroup, "SouthGate_BannerR",    "fort_banner_2",       new Vector2(  2.6f, -19.2f), 1.95f, -235, false);
        SpawnTownGlowProp(wallsGroup, "SouthGate_BrazierL", "fort_brazier_1", new Vector2(-4.4f, -20.8f), 2.10f, new Vector3(0f, 0.15f, 0f), new Color(0.85f, 0.38f, 1f, 0.25f));
        SpawnTownGlowProp(wallsGroup, "SouthGate_BrazierR", "fort_brazier_2", new Vector2( 4.4f, -20.8f), 2.10f, new Vector3(0f, 0.15f, 0f), new Color(0.85f, 0.38f, 1f, 0.25f));
        SpawnTownProp(wallsGroup, "SouthWall_StairL", "fort_stair_l", new Vector2( -7.8f, -19.6f), 2.15f, 0, true, -0.75f);
        SpawnTownProp(wallsGroup, "SouthWall_StairR", "fort_stair_r", new Vector2(  7.8f, -19.6f), 2.15f, 0, true, -0.75f);

        for (int si = 1; si <= 11; si++)
        {
            float sx = 4.9f + (si - 1) * 2.98f; // sampai ±34.70 (sisi luar ±36.26) menyatu rapat ke menara sudut!
            string wSeg = (si % 3 == 0) ? "fort_wall_buttress" : ((si % 2 == 0) ? "fort_wall_straight_2" : "fort_wall_straight_3");
            SpawnTownProp(wallsGroup, "SouthWall_L" + si, wSeg, new Vector2(-sx, -20.5f), 2.95f, -245, false);
            SpawnTownProp(wallsGroup, "SouthWall_R" + si, wSeg, new Vector2( sx, -20.5f), 2.95f, -245, false);
        }
        SpawnTownProp(wallsGroup, "SouthTower_L1", "fort_tower_round",  new Vector2(-10.8f, -20.2f), 2.95f, -236, false);
        SpawnTownProp(wallsGroup, "SouthTower_L2", "fort_tower_round",  new Vector2(-24.2f, -20.2f), 2.95f, -236, false);
        SpawnTownProp(wallsGroup, "SouthTower_R1", "fort_tower_round",  new Vector2( 10.8f, -20.2f), 2.95f, -236, false);
        SpawnTownProp(wallsGroup, "SouthTower_R2", "fort_tower_round",  new Vector2( 24.2f, -20.2f), 2.95f, -236, false);
        SpawnTownProp(wallsGroup, "CornerTower_SW","fort_tower_roof_l", new Vector2(-36.4f, -20.0f), 3.05f, -232, false);
        SpawnTownProp(wallsGroup, "CornerTower_SE","fort_tower_roof_r", new Vector2( 36.4f, -20.0f), 3.05f, -232, false);

        for (int wy = -7; wy <= 7; wy++)
        {
            float vy = wy * 2.75f; // menjangkau -20.70..+20.70 sehingga menyatu penuh di keempat sudut!
            SpawnTownProp(wallsGroup, "WestWallSeg_" + wy, "fort_wall_side_w", new Vector2(-36.4f, vy), 2.95f, -246, false);
            SpawnTownProp(wallsGroup, "EastWallSeg_" + wy, "fort_wall_side_e", new Vector2( 36.4f, vy), 2.95f, -246, false);
        }
        int[] midTowerYs = { -10, 0, 10 };
        for (int mti = 0; mti < midTowerYs.Length; mti++)
        {
            SpawnTownProp(wallsGroup, "WestWallTower_" + mti, "fort_tower_square", new Vector2(-36.4f, midTowerYs[mti]), 2.95f, 0, true, -1.1f);
            SpawnTownProp(wallsGroup, "EastWallTower_" + mti, "fort_tower_square", new Vector2( 36.4f, midTowerYs[mti]), 2.95f, 0, true, -1.1f);
        }

        // Sisi Utara: Benteng Atas Rapat & Gerbang Menuju Halaman Istana (X = 0, Y = +19..+22)
        SpawnProp(wallsGroup, "NorthPalace_Stairs",       "stairs_stone_short", new Vector2(  0.0f,  17.8f), 3.30f, -350, false);
        SpawnProp(wallsGroup, "NorthPalace_CitadelGate",  "castle_gatehouse",   new Vector2(  0.0f,  21.4f), 4.60f, -265, false);
        SpawnTownProp(wallsGroup, "NorthTower_AxisL",     "fort_tower_roof_l",  new Vector2( -5.2f,  20.6f), 3.05f, -252, false);
        SpawnTownProp(wallsGroup, "NorthTower_AxisR",     "fort_tower_roof_r",  new Vector2(  5.2f,  20.6f), 3.05f, -252, false);
        SpawnTownProp(wallsGroup, "NorthGate_BannerL",    "fort_banner_3",      new Vector2( -4.2f,  20.2f), 1.90f, -248, false);
        SpawnTownProp(wallsGroup, "NorthGate_BannerR",    "fort_banner_3",      new Vector2(  4.2f,  20.2f), 1.90f, -248, false);
        for (int nx = 0; nx <= 9; nx++)
        {
            float px = 7.2f + nx * 3.04f; // ujung nx=9 di ±34.56 (sisi luar ±36.12) bertemu menara sudut!
            string nSeg = (nx % 3 == 0) ? "fort_wall_buttress" : ((nx % 2 == 0) ? "fort_wall_straight_2" : "fort_wall_straight_3");
            SpawnTownProp(wallsGroup, "NorthWall_L" + nx, nSeg, new Vector2(-px, 20.6f), 2.95f, -268, false);
            SpawnTownProp(wallsGroup, "NorthWall_R" + nx, nSeg, new Vector2( px, 20.6f), 2.95f, -268, false);
            if (nx == 3 || nx == 6)
            {
                SpawnTownProp(wallsGroup, "NorthTower_L" + nx, "fort_tower_round", new Vector2(-px, 20.9f), 2.95f, -258, false);
                SpawnTownProp(wallsGroup, "NorthTower_R" + nx, "fort_tower_round", new Vector2( px, 20.9f), 2.95f, -258, false);
            }
        }
        SpawnTownProp(wallsGroup, "CornerTower_NW", "fort_tower_roof_l", new Vector2(-36.4f, 20.8f), 3.05f, -252, false);
        SpawnTownProp(wallsGroup, "CornerTower_NE", "fort_tower_roof_r", new Vector2( 36.4f, 20.8f), 3.05f, -252, false);
        townBeacon = CreateWorldText(wallsGroup, "TownGate_EnterMarker", ">> NAIK KE HALAMAN ISTANA <<", new Vector3(0.0f, 19.2f, 0f), 3.4f, 220);
        townBeacon.SetActive(false);

        // 3. Poros Kerajaan Tengah (Air Mancur Pusat & Deretan Lentera Simetris Sepanjang X=0)
        var spineGroup = new GameObject("Central_Royal_Axis").transform;
        spineGroup.SetParent(root, false);
        SpawnTownBatch(spineGroup, new[] {
            new TownPlacement("Central_Fountain",   "fountain_noble",      0.0f,  0.2f, 2.75f, -0.95f),
            new TownPlacement("Plaza_Topiary_NW",   "topiary_round_noble",-4.8f,  2.8f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Topiary_NE",   "topiary_round_noble", 4.8f,  2.8f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Topiary_SW",   "topiary_round_noble",-4.8f, -2.6f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Topiary_SE",   "topiary_round_noble", 4.8f, -2.6f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Statue_W",     "statue_noble",       -4.8f,  0.2f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Statue_E",     "statue_noble",        4.8f,  0.2f, 2.15f, -0.75f),
            new TownPlacement("Plaza_Bench_NL",     "bench_noble",        -3.4f,  3.8f, 3.65f, -0.82f),
            new TownPlacement("Plaza_Bench_NR",     "bench_noble",         3.4f,  3.8f, 3.65f, -0.82f),
            new TownPlacement("Plaza_Bench_SL",     "bench_noble",        -3.4f, -3.5f, 3.65f, -0.82f),
            new TownPlacement("Plaza_Bench_SR",     "bench_noble",         3.4f, -3.5f, 3.65f, -0.82f),
            new TownPlacement("NorthApproach_L",    "topiary_cypress",    -4.0f, 15.8f, 2.15f, -0.80f),
            new TownPlacement("NorthApproach_R",    "topiary_cypress",     4.0f, 15.8f, 2.15f, -0.80f)
        });
        SpawnProp(spineGroup, "Plaza_FlowerBed_NW", "flower_bed_long", new Vector2(-4.4f,  4.9f), 1.80f, 0, true, -0.45f);
        SpawnProp(spineGroup, "Plaza_FlowerBed_NE", "flower_bed_long", new Vector2( 4.4f,  4.9f), 1.80f, 0, true, -0.45f);
        SpawnProp(spineGroup, "Plaza_FlowerBed_SW", "flower_bed_long", new Vector2(-4.4f, -4.8f), 1.80f, 0, true, -0.45f);
        SpawnProp(spineGroup, "Plaza_FlowerBed_SE", "flower_bed_long", new Vector2( 4.4f, -4.8f), 1.80f, 0, true, -0.45f);

        float[] spineLampYs = { -15.2f, -10.4f, -5.8f, 6.2f, 10.8f, 14.8f };
        for (int i = 0; i < spineLampYs.Length; i++)
        {
            SpawnTownGlowProp(spineGroup, "SpineLamp_L" + i, "lamp_noble", new Vector2(-4.4f, spineLampYs[i]), 2.15f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.76f, 0.38f, 0.14f));
            SpawnTownGlowProp(spineGroup, "SpineLamp_R" + i, "lamp_noble", new Vector2( 4.4f, spineLampYs[i]), 2.15f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.76f, 0.38f, 0.14f));
        }

        // 4. Kawasan Utara: Kediaman Bangsawan Barat Laut & Plaza Katedral/Pelatihan Timur Laut (Y: +3..+12)
        var northDistricts = new GameObject("North_Quarter_Blocks").transform;
        northDistricts.SetParent(root, false);
        SpawnTownBatch(northDistricts, new[] {
            // NW-Outer: Kediaman Konservatori Barat
            new TownPlacement("Bldg_ManorCity_NW",   "bldg_manor_city",     -26.5f,  8.8f, 2.05f, -2.4f),
            new TownPlacement("NW_Topiary_L",        "topiary_cypress",     -29.4f,  4.6f, 2.15f, -0.80f),
            new TownPlacement("NW_Topiary_R",        "topiary_cypress",     -23.6f,  4.6f, 2.15f, -0.80f),
            new TownPlacement("NW_Bench",            "bench_noble",         -25.5f,  4.2f, 3.65f, -0.82f),
            // NW-Inner: Kediaman Menara Teratai Barat
            new TownPlacement("Bldg_ManorTower_NW",  "bldg_manor_tower",    -11.4f,  9.0f, 2.15f, -2.6f),
            new TownPlacement("NW_Fence_L",          "fence_noble",         -14.6f,  5.5f, 2.05f, -0.60f),
            new TownPlacement("NW_Fence_R",          "fence_noble",          -8.2f,  5.5f, 2.05f, -0.60f),
            new TownPlacement("NW_Statue",           "statue_noble",        -10.4f,  4.3f, 2.15f, -0.75f),
            new TownPlacement("NW_Topiary_RL",       "topiary_round_noble", -14.2f,  3.8f, 2.15f, -0.75f),
            new TownPlacement("NW_Topiary_RR",       "topiary_round_noble",  -8.6f,  3.8f, 2.15f, -0.75f),
            new TownPlacement("NW_Carriage",         "town_carriage_side",  -11.4f, 15.0f, 2.00f, -0.80f),
            // NE-Inner: Katedral & Paviliun Bintang Timur
            new TownPlacement("Bldg_ManorTower_NE",  "bldg_manor_tower",     11.4f,  9.0f, 2.18f, -2.6f),
            new TownPlacement("NE_Statue_L",         "statue_noble",          8.4f,  4.8f, 2.15f, -0.75f),
            new TownPlacement("NE_Statue_R",         "statue_noble",         14.4f,  4.8f, 2.15f, -0.75f),
            new TownPlacement("NE_Topiary_L",        "topiary_cypress",       7.2f,  4.0f, 2.15f, -0.80f),
            new TownPlacement("NE_Topiary_R",        "topiary_cypress",      15.6f,  4.0f, 2.15f, -0.80f),
            new TownPlacement("NE_Bench_L",          "bench_noble",           9.2f,  3.4f, 3.65f, -0.82f),
            new TownPlacement("NE_Bench_R",          "bench_noble",          13.6f,  3.4f, 3.65f, -0.82f),
            new TownPlacement("NE_NoticeBoard",      "town_notice_board",    12.8f,  4.9f, 1.95f, -0.65f),
            // NE-Outer: Guild Ksatria & Lapangan Latihan Timur
            new TownPlacement("Bldg_Armory_NE",      "bldg_armory_shop",     26.5f,  8.8f, 2.10f, -2.1f),
            new TownPlacement("NE_ArmoryBench_L",    "armory_workbench",     23.3f,  5.4f, 1.65f, -0.50f),
            new TownPlacement("NE_ArmoryBench_R",    "armory_workbench",     28.8f,  5.4f, 1.65f, -0.50f)
        });
        SpawnProp(northDistricts, "NE_Dummy_1",    "dummy_1",     new Vector2(24.8f, 3.8f), 2.3f, 0, true, -0.6f);
        SpawnProp(northDistricts, "NE_Dummy_2",    "dummy_2",     new Vector2(26.5f, 3.8f), 2.3f, 0, true, -0.6f);
        SpawnProp(northDistricts, "NE_Dummy_3",    "dummy_3",     new Vector2(28.2f, 3.8f), 2.3f, 0, true, -0.6f);
        SpawnProp(northDistricts, "NE_SpearRack",  "rack_spears", new Vector2(29.8f, 4.4f), 2.3f, 0, true, -0.6f);

        // 5. Kawasan Selatan: Depot Kafilah & Bakery Barat Daya, Alun-Alun Pasar & Pengrajin Timur (Y: -14..-3)
        var southDistricts = new GameObject("South_Quarter_Blocks").transform;
        southDistricts.SetParent(root, false);
        SpawnTownBatch(southDistricts, new[] {
            // SW-Outer: Depot Dagang & Kafilah Barat
            new TownPlacement("Bldg_Bakery_SW",      "bldg_bakery",         -26.5f, -7.2f, 2.10f, -2.5f),
            new TownPlacement("SW_CartHay",          "town_cart_hay",       -29.5f,-12.0f, 2.00f, -0.70f),
            new TownPlacement("SW_CartBarrels",      "town_cart_barrels",   -25.6f,-12.0f, 2.00f, -0.70f),
            new TownPlacement("SW_Barrels",          "town_barrels_stack",  -23.5f,-11.8f, 1.65f, -0.55f),
            new TownPlacement("SW_Crates",           "town_crates_stack",   -23.5f,-13.2f, 1.65f, -0.55f),
            new TownPlacement("SW_Well",             "town_well_roof",      -29.2f,-13.1f, 2.05f, -0.75f),
            // SW-Inner: Blok Toko Roti Utama
            new TownPlacement("Bldg_Bakery_Main",    "bldg_bakery",         -11.4f, -7.0f, 2.15f, -2.5f),
            new TownPlacement("SW_StallBakery",      "stall_bakery",        -14.5f,-11.6f, 1.85f, -0.95f),
            new TownPlacement("SW_BakeryOven",       "bakery_oven",          -8.3f,-11.6f, 1.65f, -0.85f),
            new TownPlacement("SW_CounterPie",       "bakery_counter_pie",  -14.4f,-13.3f, 1.65f, -0.55f),
            new TownPlacement("SW_DoughTable",       "bakery_dough_table",  -10.9f,-13.3f, 1.60f, -0.60f),
            new TownPlacement("SW_ShelfBread",       "bakery_shelf_bread",   -8.3f,-13.3f, 1.70f, -0.75f),
            new TownPlacement("SW_SignBakery",       "sign_bakery",         -15.8f,-13.2f, 1.65f, -0.45f),
            // SE-Inner: Alun-Alun Pasar Besar Timur
            new TownPlacement("Bldg_FlowerShop_SE",  "bldg_flower_shop",     11.4f, -6.8f, 2.05f, -2.5f),
            new TownPlacement("SE_StallFlower",      "stall_flower",          7.5f,-11.5f, 1.85f, -0.85f),
            new TownPlacement("SE_FlowerCart",       "flower_cart",           9.4f,-11.7f, 1.70f, -0.75f),
            new TownPlacement("SE_StallPottery",     "stall_pottery",        14.6f,-11.2f, 1.85f, -0.75f),
            new TownPlacement("SE_TableTiara",       "table_tiara",           8.2f,-13.2f, 1.65f, -0.55f),
            new TownPlacement("SE_FlowerTrellis",    "flower_trellis_arch",  11.4f,-13.0f, 1.90f, -0.85f),
            new TownPlacement("SE_JewelCase",        "jewel_case",           14.6f,-13.2f, 1.65f, -0.50f),
            new TownPlacement("SE_BenchMarket",      "bench_purple_town",    11.4f,-14.95f, 2.60f, -0.70f),
            new TownPlacement("SE_SignFlower",       "sign_flower_board",     6.4f,-13.2f, 1.60f, -0.45f),
            // SE-Outer: Blok Tembikar & Kerajinan Timur (ditempatkan rapi di pelataran datar bebas trotoar)
            new TownPlacement("Bldg_PotteryShop_SE", "bldg_pottery_shop",    26.5f, -7.2f, 2.10f, -2.1f),
            new TownPlacement("SE_PotteryShelf",     "pottery_shelf",        24.0f,-10.6f, 1.65f, -0.55f),
            new TownPlacement("SE_JewelTable",       "jewel_table",          29.2f,-10.6f, 1.65f, -0.50f),
            new TownPlacement("SE_Carriage",         "town_carriage_side",   26.5f,-12.6f, 2.00f, -0.80f)
        });

        Vector2[] doorMats = {
            new Vector2(-12.40f, -10.05f),
            new Vector2(-27.47f, -10.15f),
            new Vector2( 11.20f, -10.08f),
            new Vector2( 26.95f,  -9.95f),
            new Vector2( 25.24f,   6.20f),
            new Vector2(-27.65f,   6.05f),
            new Vector2(-12.38f,   5.62f),
            new Vector2( 10.40f,   5.58f)
        };
        string[] doorLabels = {
            "TOKO ROTI",
            "DAPUR KUE",
            "BUTIK BUNGA",
            "GALERI PERMATA",
            "PANDAI BESI",
            "KEDIAMAN BARAT",
            "PAVILIUN MENARA",
            "KATEDRAL BINTANG"
        };
        for (int di = 0; di < doorMats.Length; di++)
        {
            Transform parentTr = di >= 4 ? northDistricts : southDistricts;
            CreateChildSprite(parentTr, "ShopDoorMat_" + di, "radial_glow_48",
                new Vector3(doorMats[di].x, doorMats[di].y - 0.15f, 0f), new Vector3(1.85f, 0.95f, 1f), -350,
                new Color(1f, 0.86f, 0.42f, 0.65f));
            CreateWorldText(parentTr, "BuildingDoorSign_" + di, doorLabels[di],
                new Vector3(doorMats[di].x, doorMats[di].y + 0.62f, 0f), 2.15f, 215);
        }

        // Lampu Jalan ditempatkan Rapi di Tepi Trotoar / Sudut Jalan (tidak menghalangi badan jalan!)
        var avenueLampPts = new[] {
            new Vector2(-15.5f,-14.3f), new Vector2( 15.5f,-14.3f),
            new Vector2(-20.6f,-14.3f), new Vector2( 20.6f,-14.3f),
            new Vector2(-15.5f, -3.5f), new Vector2( 15.5f, -3.5f),
            new Vector2(-20.6f,  3.2f), new Vector2( 20.6f,  3.2f),
            new Vector2(-15.5f, 11.6f), new Vector2( 15.5f, 11.6f),
            new Vector2(-31.8f,  2.8f), new Vector2( 31.8f,  2.8f),
            new Vector2(-31.8f, -3.2f), new Vector2( 31.8f, -3.2f)
        };
        for (int li = 0; li < avenueLampPts.Length; li++)
            SpawnTownGlowProp(northDistricts, "AvenueLamp_" + li, "town_lamp_double", avenueLampPts[li], 2.20f, new Vector3(0f, 0.32f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));

        // 5b. Pohon Rindang, Pohon Bunga Ungu, Pergola Wisteria, Semak & Kotak Bunga Kota (tanpa tunggul terpotong)
        var floraGroup = new GameObject("City_Trees_And_Parks").transform;
        floraGroup.SetParent(root, false);
        SpawnTownBatch(floraGroup, new[] {
            new TownPlacement("Wisteria_Plaza_NW",  "tree_wisteria_large", -5.8f,  4.4f, 2.85f, -1.65f),
            new TownPlacement("Wisteria_Plaza_NE",  "tree_wisteria_large",  5.8f,  4.4f, 2.85f, -1.65f),
            new TownPlacement("Wisteria_Plaza_SW",  "tree_wisteria_large", -5.8f, -4.4f, 2.85f, -1.65f),
            new TownPlacement("Wisteria_Plaza_SE",  "tree_wisteria_large",  5.8f, -4.4f, 2.85f, -1.65f),
            new TownPlacement("Wisteria_North_L",   "tree_wisteria_large", -5.6f, 12.6f, 2.75f, -1.65f),
            new TownPlacement("Wisteria_North_R",   "tree_wisteria_large",  5.6f, 12.6f, 2.75f, -1.65f),
            new TownPlacement("Oak_NW_OuterL",      "tree_oak_large",     -30.8f,  5.6f, 2.85f, -1.65f),
            new TownPlacement("Oak_NW_Inner",       "tree_oak_large",     -16.4f,  6.2f, 2.80f, -1.65f),
            new TownPlacement("Oak_NE_Plaza",       "tree_oak_large",      16.2f,  6.2f, 2.80f, -1.65f),
            new TownPlacement("Oak_NE_OuterR",      "tree_oak_large",      31.0f,  5.6f, 2.85f, -1.65f),
            new TownPlacement("Oak_NW_UpperL",      "tree_oak_large",     -30.5f, 11.6f, 2.75f, -1.65f),
            new TownPlacement("FlowerBox_NW_Corner","flower_wood_box",    -22.2f, 10.6f, 1.80f, -0.45f),
            new TownPlacement("Oak_SW_Depot",       "tree_oak_large",     -30.8f, -5.8f, 2.85f, -1.65f),
            new TownPlacement("Oak_SE_Craft",       "tree_oak_large",      31.0f, -5.8f, 2.85f, -1.65f),
            new TownPlacement("Oak_SouthGate_L",    "tree_oak_large",      -6.2f,-13.6f, 2.75f, -1.65f),
            new TownPlacement("Oak_SouthGate_R",    "tree_oak_large",       6.2f,-13.6f, 2.75f, -1.65f),
            new TownPlacement("OutWall_Oak_L1",     "tree_oak_large",     -10.0f,-27.2f, 2.95f, -1.65f),
            new TownPlacement("OutWall_Wist_L2",    "tree_wisteria_large",-20.0f,-27.2f, 2.90f, -1.65f),
            new TownPlacement("OutWall_Oak_L3",     "tree_oak_large",     -30.0f,-27.2f, 2.95f, -1.65f),
            new TownPlacement("OutWall_Oak_R1",     "tree_oak_large",      10.0f,-27.2f, 2.95f, -1.65f),
            new TownPlacement("OutWall_Wist_R2",    "tree_wisteria_large", 20.0f,-27.2f, 2.90f, -1.65f),
            new TownPlacement("OutWall_Oak_R3",     "tree_oak_large",      30.0f,-27.2f, 2.95f, -1.65f),
            new TownPlacement("Arch_Garden_NW",     "arch_wisteria",      -26.5f,  2.8f, 2.35f, -1.00f),
            new TownPlacement("Arch_Estate_NW",     "arch_wisteria",      -11.4f,  2.8f, 2.35f, -1.00f),
            new TownPlacement("Arch_Cathedral_NE",  "arch_wisteria",       11.4f,  2.8f, 2.35f, -1.00f),
            new TownPlacement("Arch_Market_SE",     "arch_wisteria",       11.4f, -3.2f, 2.35f, -1.00f),
            new TownPlacement("BenchPark_NW",       "bench_noble",        -15.4f,  3.2f, 3.65f, -0.82f),
            new TownPlacement("BenchPark_NE",       "bench_noble",         15.4f,  3.2f, 3.65f, -0.82f),
            new TownPlacement("FlowerPlanter_SW",   "flower_wood_box",    -21.8f,-14.0f, 1.80f, -0.45f),
            new TownPlacement("FlowerPlanter_SE",   "flower_wood_box",     21.8f,-14.0f, 1.80f, -0.45f),
            new TownPlacement("HedgeLPink_NW",      "hedge_L_pink",       -29.8f,  2.6f, 1.95f, -0.60f),
            new TownPlacement("HedgeLGreen_NE",     "hedge_L_green",       23.4f,  2.6f, 1.95f, -0.60f),
            new TownPlacement("BushRed_NW",         "bush_flowers_red",   -22.2f,  6.2f, 1.85f, -0.60f),
            new TownPlacement("BushWhite_NE",       "bush_flowers_white",  22.2f,  6.2f, 1.85f, -0.60f),
            new TownPlacement("FlowersMix_L",       "flower_patch_mix",    -7.4f, -11.4f,1.80f, -0.45f),
            new TownPlacement("FlowersLav_R",       "flower_patch_lavender",7.4f,-11.4f, 1.80f, -0.45f),
            new TownPlacement("WoodFlowerBox_L",    "flower_wood_box",    -15.4f, -11.2f,1.80f, -0.45f),
            new TownPlacement("WoodFlowerBox_R",    "flower_wood_box",     15.8f, -11.2f,1.80f, -0.45f),
            new TownPlacement("PottedTree_S1",      "tree_potted_1",       -4.4f,-14.8f, 1.85f, -0.55f),
            new TownPlacement("PottedTree_S2",      "tree_potted_box",      4.4f,-14.8f, 1.85f, -0.55f),
            new TownPlacement("PottedTree_N1",      "tree_potted_2",       -4.4f, 13.8f, 1.85f, -0.55f),
            new TownPlacement("PottedTree_N2",      "tree_potted_box",      4.4f, 13.8f, 1.85f, -0.55f)
        });

        // 6. 14 NPC Warga & Prajurit di Alun-Alun, Pasar, & Gerbang (masing-masing punya BoxCollider2D kaki!)
        var npcGroup = new GameObject("Town_NPCs").transform;
        npcGroup.SetParent(root, false);
        SpawnTownBatch(npcGroup, new[] {
            new TownPlacement("NPC_Guard_Spear_SouthL",  "npc_guard_spear_down_0",  -3.2f,-17.2f, 1.72f, -0.55f),
            new TownPlacement("NPC_Guard_Shield_SouthR", "npc_guard_shield_down_0",  3.2f,-17.2f, 1.74f, -0.55f),
            new TownPlacement("NPC_TownBoy",             "npc_town_boy_down_0",     -2.8f, -2.2f, 1.34f, -0.55f),
            new TownPlacement("NPC_TownWoman",           "npc_town_woman_down_0",   -5.2f,  1.8f, 1.60f, -0.55f),
            new TownPlacement("NPC_MarketShopper_W1",    "npc_town_woman_down_0",  -11.5f,-14.6f, 1.60f, -0.55f),
            new TownPlacement("NPC_MarketShopper_W2",    "npc_town_man_down_0",    -14.2f,-14.6f, 1.65f, -0.55f),
            new TownPlacement("NPC_TownMan_WestTrade",   "npc_town_man_down_0",    -24.8f,-14.8f, 1.65f, -0.55f),
            new TownPlacement("NPC_TownMan_NobleNW",     "npc_town_man_down_0",    -11.4f,  2.5f, 1.65f, -0.55f),
            new TownPlacement("NPC_MarketShopper_E1",    "npc_town_woman_down_0",    9.2f,-14.8f, 1.60f, -0.55f),
            new TownPlacement("NPC_TownMan_Pottery",     "npc_town_man_down_0",     14.5f,-14.8f, 1.65f, -0.55f),
            new TownPlacement("NPC_TownWoman_EastPlaza", "npc_town_woman_down_0",   11.4f,  2.5f, 1.60f, -0.55f),
            new TownPlacement("NPC_TownBoy_East",        "npc_town_boy_down_0",     25.2f,  2.2f, 1.34f, -0.55f),
            new TownPlacement("NPC_Guard_Spear_Gate",    "npc_guard_spear_down_0",  -3.2f, 16.5f, 1.72f, -0.55f),
            new TownPlacement("NPC_Guard_Shield_Gate",   "npc_guard_shield_down_0",  3.2f, 16.5f, 1.74f, -0.55f)
        });

        // 7. Colliders Batas Tembok Keliling (Seluruh Bangunan, Pohon, Prop, & NPC sudah memiliki BoxCollider2D langsung di objeknya!)
        var colGroup = new GameObject("Town_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthWall_L",       new Vector2(-21.0f, 19.6f), new Vector2(36.0f, 2.2f));
        CreateBoxCol(colGroup, "Col_NorthWall_R",       new Vector2( 21.0f, 19.6f), new Vector2(36.0f, 2.2f));
        CreateBoxCol(colGroup, "Col_NorthCitadelStop",  new Vector2(  0.0f, 19.8f), new Vector2( 6.0f, 1.0f));
        CreateBoxCol(colGroup, "Col_SouthWall_L",       new Vector2(-21.0f,-20.2f), new Vector2(36.0f, 2.2f));
        CreateBoxCol(colGroup, "Col_SouthWall_R",       new Vector2( 21.0f,-20.2f), new Vector2(36.0f, 2.2f));
        CreateBoxCol(colGroup, "Col_SouthGateStop",     new Vector2(  0.0f,-21.4f), new Vector2( 6.0f, 1.0f));
        CreateBoxCol(colGroup, "Col_WestWall",          new Vector2(-36.4f,  0.0f), new Vector2( 2.4f,42.0f));
        CreateBoxCol(colGroup, "Col_EastWall",          new Vector2( 36.4f,  0.0f), new Vector2( 2.4f,42.0f));

        return rootGo;
    }

    private static GameObject BuildArea1Courtyard(out GameObject keepBeacon)
    {
        var rootGo = new GameObject("Area1_HalamanIstana");
        Transform root = rootGo.transform;

        var sky = CreateChildSprite(root, "ExteriorSky", "solid_white_4x4", new Vector3(-0.5f, 1.5f, 5f), new Vector3(78f, 42f, 1f), -500, new Color(0.08f, 0.05f, 0.16f, 1f));

        // 1. Lantai Batu Halaman yang rapi tanpa garis sambungan patah-patah
        var floorGroup = new GameObject("Floor_Courtyard").transform;
        floorGroup.SetParent(root, false);

        Sprite cobble = LoadEnv("tile_cobble_dark") ?? LoadEnv("tile_cobble_path");
        Sprite crest  = LoadEnv("tile_crest_ornate");
        for (int ix = -9; ix <= 9; ix++)
        {
            float gx = ix * 2.98f;
            for (int iy = -3; iy <= 2; iy++)
            {
                float gy = iy * 2.46f - 0.65f;
                CreateTile(floorGroup, "Floor_" + ix + "_" + iy, cobble, new Vector2(gx, gy), 3.20f, -420);
            }
        }

        // Lantai plaza & poros gerbang utama berhias batu ukir kerajaan (tanpa karpet dalam ruangan di luar)
        if (crest != null)
        {
            float[] axisYs = { -5.4f, -2.5f, 0.4f, 3.1f };
            for (int i = 0; i < axisYs.Length; i++)
                CreateTile(floorGroup, "RoyalAxisTile_" + i, crest, new Vector2(0.0f, axisYs[i]), 2.80f, -395);

            CreateTile(floorGroup, "TrainingPlazaCrest", crest, new Vector2(-8.5f, -0.4f), 3.60f, -395);
            CreateTile(floorGroup, "FountainPlazaCrest", crest, new Vector2(12.0f, 0.2f), 4.50f, -395);
        }

        Sprite carpet = LoadEnv("carpet_purple");
        if (carpet != null)
        {
            CreateTile(floorGroup, "KeepGateEntryCarpet_0", carpet, new Vector2(0.0f, 1.85f), 3.10f, -355);
            CreateTile(floorGroup, "KeepGateEntryCarpet_1", carpet, new Vector2(0.0f, 3.70f), 3.10f, -355);
        }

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

        SpawnProp(keepGroup, "Banner_Ext1", "banner_royal_crest", new Vector2(-10.6f, 5.5f), 2.9f, -230, false);
        SpawnProp(keepGroup, "Banner_Ext2", "banner_fleur_1", new Vector2(10.6f, 5.5f), 2.9f, -230, false);
        SpawnProp(keepGroup, "Flag_ExtW", "flag_royal_1", new Vector2(-22.2f, 6.6f), 3.3f, -230, false);
        SpawnProp(keepGroup, "Flag_ExtE", "flag_royal_2", new Vector2( 22.2f, 6.6f), 3.3f, -230, false);
        SpawnProp(keepGroup, "GateGuard_L", "armor_guard_1", new Vector2(-2.2f, 3.6f), 2.6f, 0, true, -0.75f);
        SpawnProp(keepGroup, "GateGuard_R", "armor_guard_2", new Vector2( 2.2f, 3.6f), 2.6f, 0, true, -0.75f);
        SpawnGlowProp(keepGroup, "Brazier_KeepL", "brazier_purple_1", new Vector2(-3.0f, 1.9f), 2.7f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));
        SpawnGlowProp(keepGroup, "Brazier_KeepR", "brazier_purple_1", new Vector2( 3.0f, 1.9f), 2.7f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));
        SpawnGlowProp(keepGroup, "Lamp_KeepL", "lamp_single", new Vector2(-3.1f, -0.8f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.40f));
        SpawnGlowProp(keepGroup, "Lamp_KeepR", "lamp_single", new Vector2( 3.1f, -0.8f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.40f));

        keepBeacon = CreateWorldText(keepGroup, "KeepGate_EnterMarker", "Masuk ke Dalam Istana", new Vector3(0.0f, 5.4f, 0f), 3.6f, 220);

        // 4. Taman & Lapangan Latihan (Sayap Kiri - Tertata rapi dalam 3 sub-zona jelas)
        var gardenGroup = new GameObject("Garden_And_TrainingWing").transform;
        gardenGroup.SetParent(root, false);

        // 4a. Pelataran Kereta Kedatangan (X = -24..-19)
        SpawnProp(gardenGroup, "RoyalCarriage", "carriage_royal", new Vector2(-21.0f, 2.2f), 3.3f, 0, true, -0.85f);
        SpawnProp(gardenGroup, "NoticeBoard", "notice_board", new Vector2(-23.0f, -0.4f), 2.7f, 0, true, -0.65f);
        SpawnProp(gardenGroup, "Cart_Supply", "cart_wood", new Vector2(-22.2f, -5.6f), 2.7f, 0, true, -0.60f);
        SpawnProp(gardenGroup, "Barrels_W", "barrels", new Vector2(-19.8f, -5.8f), 2.4f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Crates_W", "crates", new Vector2(-18.2f, -5.8f), 2.4f, 0, true, -0.5f);

        // 4b. Taman Gazebo Kerajaan (X = -18..-13)
        SpawnProp(gardenGroup, "GardenGazebo", "gazebo_stone", new Vector2(-15.6f, 2.0f), 4.2f, 0, true, -1.6f);
        SpawnProp(gardenGroup, "Bush_GardenNW", "bush_round_3", new Vector2(-18.1f, -0.1f), 2.5f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Statue_LionGazebo", "statue_lion_front", new Vector2(-13.1f, 2.3f), 2.5f, 0, true, -0.75f);
        SpawnProp(gardenGroup, "FlowerBed_W1", "flower_bed_long", new Vector2(-15.6f, -5.6f), 2.9f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Bush_GardenL", "bush_round_1", new Vector2(-17.8f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Bush_GardenR", "bush_round_2", new Vector2(-13.4f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Bench_WestGarden", "bench_stone", new Vector2(-15.6f, -4.15f), 3.85f, 0, true, -0.72f);
        SpawnProp(gardenGroup, "FlowerBed_Wall", "flower_bed_long", new Vector2(-11.2f, 3.8f), 2.8f, 0, true, -0.55f);

        // 4c. Lapangan Latihan Ksatria (X = -11.5..-4.2, jalan tengah y=-2.5 bebas hambatan!)
        SpawnProp(gardenGroup, "RoyalTent", "tent_royal", new Vector2(-8.5f, 2.5f), 3.8f, 0, true, -1.2f);
        SpawnProp(gardenGroup, "Target_1", "target_1", new Vector2(-11.2f, 1.7f), 2.4f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Target_2", "target_2", new Vector2(-9.9f, 1.7f), 2.4f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Rack_Swords", "rack_swords", new Vector2(-5.9f, 1.7f), 2.5f, 0, true, -0.5f);
        SpawnProp(gardenGroup, "Rack_Spears", "rack_spears", new Vector2(-4.6f, 1.7f), 2.5f, 0, true, -0.55f);
        SpawnProp(gardenGroup, "Dummy_1", "dummy_1", new Vector2(-10.0f, -0.2f), 2.45f, 0, true, -0.6f);
        SpawnProp(gardenGroup, "Dummy_2", "dummy_2", new Vector2(-7.0f, -0.2f), 2.45f, 0, true, -0.6f);
        SpawnProp(gardenGroup, "Dummy_3", "dummy_3", new Vector2(-8.5f, -5.0f), 2.45f, 0, true, -0.6f);
        SpawnGlowProp(gardenGroup, "Lamp_W1", "lamp_double", new Vector2(-13.0f, -0.2f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(gardenGroup, "Lamp_W2", "lamp_double", new Vector2(-4.4f, -4.8f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));

        // 5. Alun-Alun Air Mancur & Patung (Sayap Kanan)
        var plazaGroup = new GameObject("Fountain_Plaza").transform;
        plazaGroup.SetParent(root, false);
        SpawnProp(plazaGroup, "RoyalFountain", "fountain_purple", new Vector2(12.0f, 0.2f), 4.5f, 0, true, -1.6f);
        SpawnProp(plazaGroup, "Statue_King", "statue_king", new Vector2(7.6f, 2.2f), 3.3f, 0, true, -1.3f);
        SpawnProp(plazaGroup, "Statue_Knight", "statue_knight", new Vector2(16.4f, 2.2f), 3.3f, 0, true, -1.3f);
        SpawnProp(plazaGroup, "Statue_Griffin", "statue_griffin", new Vector2(7.6f, -4.8f), 3.1f, 0, true, -1.1f);
        SpawnProp(plazaGroup, "Statue_Lion", "statue_lion", new Vector2(16.4f, -4.8f), 3.1f, 0, true, -0.9f);
        SpawnProp(plazaGroup, "Bench_MidL", "bench_stone", new Vector2(10.0f, -5.4f), 3.85f, 0, true, -0.72f);
        SpawnProp(plazaGroup, "Bench_MidR", "bench_stone", new Vector2(14.0f, -5.4f), 3.85f, 0, true, -0.72f);
        SpawnGlowProp(plazaGroup, "Lamp_PlazaL", "lamp_single", new Vector2(9.2f, 1.8f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Lamp_PlazaR", "lamp_single", new Vector2(14.8f, 1.8f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.38f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Brazier_PlazaL", "brazier_purple_1", new Vector2(4.8f, 0.2f), 2.7f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));
        SpawnGlowProp(plazaGroup, "Brazier_PlazaR", "brazier_purple_1", new Vector2(18.6f, 0.2f), 2.7f, new Vector3(0f, 0.25f, 0f), new Color(0.85f, 0.42f, 1f, 0.42f));

        // Sudut Timur Plaza
        SpawnProp(plazaGroup, "Sundial", "sundial", new Vector2(21.4f, 2.1f), 2.8f, 0, true, -0.7f);
        SpawnProp(plazaGroup, "Statue_Horse", "statue_horse", new Vector2(21.4f, -1.2f), 3.1f, 0, true, -1.1f);
        SpawnProp(plazaGroup, "Well_Stone", "well_stone", new Vector2(21.4f, -5.0f), 2.8f, 0, true, -0.8f);
        SpawnProp(plazaGroup, "Bush_EastN", "bush_round_3", new Vector2(23.6f, 2.9f), 2.5f, 0, true, -0.55f);
        SpawnProp(plazaGroup, "Bush_EastS", "bush_round_1", new Vector2(23.6f, -5.4f), 2.5f, 0, true, -0.55f);

        // 6. Pagar Selatan Halaman Luar yang Utuh & Simetris (1 Gerbang Tengah + Pagar Besi Bersambung Tanpa Celah)
        var southGroup = new GameObject("South_Perimeter").transform;
        southGroup.SetParent(root, false);
        SpawnProp(southGroup, "Gate_South_Main", "gate_ornate_lamps", new Vector2(0.0f, -7.8f), 3.6f, 180, false);
        SpawnProp(southGroup, "Balustrade_SL", "balustrade_fl_1", new Vector2(-3.95f, -7.9f), 3.7f, 180, false);
        SpawnProp(southGroup, "Balustrade_SR", "balustrade_fl_2", new Vector2( 3.95f, -7.9f), 3.7f, 180, false);
        for (int i = 0; i < 6; i++)
        {
            float fx = 7.00f + i * 3.45f;
            SpawnProp(southGroup, "Fence_SW_" + i, "fence_iron", new Vector2(-fx, -7.9f), 3.4f, 180, false);
            SpawnProp(southGroup, "Fence_SE_" + i, "fence_iron", new Vector2( fx, -7.9f), 3.4f, 180, false);
        }
        SpawnProp(southGroup, "SouthPot_L", "pot_flower_1", new Vector2(-2.95f, -7.0f), 2.3f, 0, true, -0.45f);
        SpawnProp(southGroup, "SouthPot_R", "pot_flower_2", new Vector2( 2.95f, -7.0f), 2.3f, 0, true, -0.45f);

        // 6b. NPC Hidup Halaman Istana (Prajurit Jaga Gerbang, Ksatria Latihan & Pekebun)
        var courtNpcs = new GameObject("Courtyard_NPCs").transform;
        courtNpcs.SetParent(root, false);
        SpawnTownBatch(courtNpcs, new[] {
            new TownPlacement("NPC_Court_GuardL",   "npc_guard_spear_down_0",  -2.2f,  1.2f, 1.72f, -0.55f),
            new TownPlacement("NPC_Court_GuardR",   "npc_guard_shield_down_0",  2.2f,  1.2f, 1.74f, -0.55f),
            new TownPlacement("NPC_Court_Trainee",  "npc_town_boy_down_0",     -7.8f, -1.2f, 1.38f, -0.55f),
            new TownPlacement("NPC_Court_Gardener", "npc_town_woman_down_0",   10.0f, -4.0f, 1.60f, -0.55f)
        });

        // 7. Colliders Batas Luar Area 1 (Seluruh fountain, gazebo, tent, kereta, patung, & pagar membawa BoxCollider2D sendiri!)
        var colGroup = new GameObject("Courtyard_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthWall_L", new Vector2(-14.6f, 5.2f), new Vector2(25.0f, 2.4f));
        CreateBoxCol(colGroup, "Col_NorthWall_R", new Vector2( 14.6f, 5.2f), new Vector2(25.0f, 2.4f));
        CreateBoxCol(colGroup, "Col_KeepDoorStop", new Vector2(0.0f, 5.3f), new Vector2(4.4f, 1.0f));
        CreateBoxCol(colGroup, "Col_SouthWall", new Vector2(0.0f, -8.3f), new Vector2(56.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_WestWall", new Vector2(-26.8f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_EastWall", new Vector2( 26.0f, -1.5f), new Vector2(2.0f, 18.0f));

        return rootGo;
    }

    private static GameObject BuildArea2Interior(out GameObject riftRoot)
    {
        var rootGo = new GameObject("Area2_DalamIstana");
        Transform root = rootGo.transform;

        CreateChildSprite(root, "InteriorDarkBackdrop", "solid_white_4x4", new Vector3(0f, 1f, 5f), new Vector3(78f, 42f, 1f), -500, new Color(0.03f, 0.015f, 0.06f, 1f));
        CreateChildSprite(root, "ThroneCollapseVeil", "solid_white_4x4", new Vector3(0f, -1f, -1f), new Vector3(78f, 48f, 1f), 175, new Color(0.10f, 0.02f, 0.18f, 0f));
        CreateChildSprite(root, "HallStoneFrame_Border", "solid_white_4x4", new Vector3(0f, -0.35f, 0f), new Vector3(40.2f, 14.8f, 1f), -450, new Color(0.14f, 0.12f, 0.18f, 1f));

        // 1. Lantai Marmer Bersih & Karpet Prosesi Tunggal
        var floorGroup = new GameObject("Floor_MarbleAndCarpets").transform;
        floorGroup.SetParent(root, false);

        Sprite marble = LoadEnv("tile_marble_check");
        Sprite crest  = LoadEnv("tile_crest_gold");
        for (int ix = -6; ix <= 6; ix++)
        {
            float gx = ix * 3.00f;
            for (int iy = -2; iy <= 2; iy++)
            {
                float gy = iy * 2.46f - 1.2f;
                CreateTile(floorGroup, "InFloor_" + ix + "_" + iy, marble, new Vector2(gx, gy), 3.20f, -420);
            }
        }
        if (crest != null)
        {
            CreateTile(floorGroup, "ThroneThresholdCrest", crest, new Vector2(0.0f, 3.72f), 3.20f, -410);
            CreateTile(floorGroup, "FoyerThresholdCrest", crest, new Vector2(0.0f, -6.55f), 3.10f, -380);
        }

        // Lorong Masuk Mewah Selatan (Y: -15.6 .. -7.8, X: -5.2 .. +5.2) menuju Ruang Tahta
        var foyerFrame = new GameObject("FoyerStoneFrame_Border");
        foyerFrame.transform.SetParent(root, false);
        foyerFrame.transform.position = new Vector3(0.0f, -11.55f, 0f);
        foyerFrame.transform.localScale = new Vector3(14.0f, 10.7f, 1f);
        var ffSr = foyerFrame.AddComponent<SpriteRenderer>();
        ffSr.sprite = LoadEnv("solid_white_4x4");
        ffSr.color = new Color(0.14f, 0.12f, 0.18f, 1f);
        ffSr.sortingOrder = -450;

        for (int ix = -2; ix <= 2; ix++)
        {
            float fx = ix * 2.60f;
            for (int iy = -6; iy <= -3; iy++)
            {
                float fy = iy * 2.60f;
                string fKey = (ix == 0) ? "lux_carpet_v" : "lux_floor_marble";
                int fOrd = (ix == 0) ? -360 : -415;
                CreateTile(floorGroup, "EntryFoyerTile_" + ix + "_" + iy, LoadEnv(fKey), new Vector2(fx, fy), 3.275f, fOrd);
            }
        }
        CreateTile(floorGroup, "WestWing_OrnateRug", LoadEnv("lux_rug_ornate"), new Vector2(-12.6f, -2.0f), 4.0f, -355);
        CreateTile(floorGroup, "EastWing_OrnateRug", LoadEnv("lux_rug_ornate"), new Vector2( 12.6f, -2.0f), 4.0f, -355);

        Sprite cCrimson = LoadEnv("carpet_crimson");
        for (int i = 0; i < 5; i++)
            CreateTile(floorGroup, "ThroneAxisCarpet_" + i, cCrimson, new Vector2(0.0f, -5.5f + i * 2.02f), 3.55f, -355);

        // 2. Dinding Utara Solid (double_arch_top tanpa lubang hitam), Pilar Simetris, & Tahta Agung
        var hallGroup = new GameObject("Walls_ThroneAndArches").transform;
        hallGroup.SetParent(root, false);

        float[] wallXs = { -17.2f, -12.6f, -8.0f, -3.4f, 3.4f, 8.0f, 12.6f, 17.2f };
        for (int i = 0; i < wallXs.Length; i++)
            SpawnProp(hallGroup, "IndoorWallArch_" + i, "double_arch_top", new Vector2(wallXs[i], 5.95f), 5.5f, -310, false);

        SpawnProp(hallGroup, "Throne_AlcoveDais", "alcove_dais", new Vector2(0.0f, 5.65f), 5.65f, -260, false);
        SpawnProp(hallGroup, "Royal_Throne", "throne_royal", new Vector2(-1.36f, 4.72f), 3.05f, 0, true, -1.30f);
        SpawnProp(hallGroup, "Royal_Throne_Queen", "throne_royal", new Vector2( 1.36f, 4.72f), 3.05f, 0, true, -1.30f);

        SpawnProp(hallGroup, "Banner_ThroneL", "banner_fleur_1", new Vector2(-3.25f, 6.00f), 2.8f, -230, false);
        SpawnProp(hallGroup, "Banner_ThroneR", "banner_fleur_1", new Vector2( 3.25f, 6.00f), 2.8f, -230, false);

        SpawnGlowProp(hallGroup, "StainedGlass_L1", "stained_glass_1", new Vector2(-7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "StainedGlass_R1", "stained_glass_1", new Vector2( 7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(hallGroup, "HallSconce_WL",   "lux_wall_sconce", new Vector2(-10.8f, 5.95f), 2.60f, Vector3.zero, new Color(1.0f, 0.72f, 0.35f, 0.40f), false, -225);
        SpawnGlowProp(hallGroup, "HallSconce_ER",   "lux_wall_sconce", new Vector2( 10.8f, 5.95f), 2.60f, Vector3.zero, new Color(1.0f, 0.72f, 0.35f, 0.40f), false, -225);

        SpawnProp(hallGroup, "WallShield_L", "wall_shield_purple", new Vector2(-17.4f, 6.05f), 2.5f, -230, false);
        SpawnProp(hallGroup, "WallShield_R", "wall_shield_purple", new Vector2(-10.4f, 6.10f), 2.5f, -230, false);

        SpawnProp(hallGroup, "Pillar_In_NL1", "pillar_gold_3", new Vector2( -4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NR1", "pillar_gold_3", new Vector2(  4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NL2", "pillar_gold_1", new Vector2(-10.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_NR2", "pillar_gold_2", new Vector2( 10.4f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_Corner_NW", "pillar_gold_2", new Vector2(-19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_Corner_NE", "pillar_gold_1", new Vector2( 19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnProp(hallGroup, "Pillar_In_SL", "pillar_gold_2", new Vector2( -4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnProp(hallGroup, "Pillar_In_SR", "pillar_gold_1", new Vector2(  4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnProp(hallGroup, "Pillar_Corner_SW", "pillar_gold_1", new Vector2(-19.0f, -5.00f), 4.5f, 0, true, -2.0f);
        SpawnProp(hallGroup, "Pillar_Corner_SE", "pillar_gold_2", new Vector2( 19.0f, -5.00f), 4.5f, 0, true, -2.0f);

        SpawnProp(hallGroup, "ThroneGriffin_L", "statue_griffin_l", new Vector2(-2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnProp(hallGroup, "ThroneGriffin_R", "statue_griffin_r", new Vector2( 2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnProp(hallGroup, "ThroneBrazier_L", "brazier_bowl_1", new Vector2(-2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnProp(hallGroup, "ThroneBrazier_R", "brazier_bowl_1", new Vector2( 2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnProp(hallGroup, "HallArmor_L1", "armor_guard_1", new Vector2(-3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_R1", "armor_guard_2", new Vector2( 3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_L2", "armor_guard_3", new Vector2(-3.5f, -4.6f), 2.6f, 0, true, -0.8f);
        SpawnProp(hallGroup, "HallArmor_R2", "armor_guard_1", new Vector2( 3.5f, -4.6f), 2.6f, 0, true, -0.8f);

        // 3. Sayap Barat Dalam Istana (Akses Pintu ke Ruang Makan Keluarga & Perpustakaan)
        var westGroup = new GameObject("WestWing_BanquetAndLibrary").transform;
        westGroup.SetParent(root, false);
        SpawnProp(westGroup, "WestWing_OrnateRug", "lux_rug_ornate", new Vector2(-12.6f, 0.35f), 3.9f, -355, false);
        CreateChildSprite(westGroup, "Dining_ArchDepth", "solid_white_4x4", new Vector3(-14.6f, 4.95f, 0f), new Vector3(2.3f, 2.5f, 1f), -220, new Color(0.05f, 0.025f, 0.10f, 1f));
        SpawnProp(westGroup, "Dining_ApproachCarpet", "lux_carpet_v", new Vector2(-14.6f, 3.65f), 2.75f, -355, false);
        SpawnProp(westGroup, "Dining_UpperArchDoor", "lux_wall_arch_door", new Vector2(-14.6f, 5.20f), 3.85f, -215, false);
        CreateWorldText(westGroup, "Dining_EnterMarker", "[ RUANG MAKAN KELUARGA ]", new Vector3(-14.6f, 6.10f, 0f), 3.0f, 220);
        SpawnProp(westGroup, "Table_Purple_S", "table_purple_cloth", new Vector2(-12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnProp(westGroup, "BookPedestal_1", "book_pedestal_1", new Vector2(-17.0f,  2.0f), 2.7f, 0, true, -0.6f);
        SpawnProp(westGroup, "BookPedestal_2", "book_pedestal_2", new Vector2(-17.0f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnProp(westGroup, "RoyalChest_W", "chest_gold", new Vector2(-17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnProp(westGroup, "Plant_W1", "plant_indoor_tall", new Vector2(-18.1f,  3.3f), 2.6f, 0, true, -0.8f);
        SpawnProp(westGroup, "Plant_W2", "plant_indoor_1",    new Vector2( -7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(westGroup, "Candelabra_W", "candelabra", new Vector2(-7.8f, 2.2f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.72f, 0.92f, 0.40f));

        // 4. Sayap Timur Dalam Istana (Tangga Agung Lurus ke Atas -> Lorong & Kamar + Galeri Pusaka)
        var eastGroup = new GameObject("EastWing_GrandStair").transform;
        eastGroup.SetParent(root, false);
        SpawnProp(eastGroup, "Stair_UpperArchDoor", "arch_stone_open", new Vector2(14.9f, 5.15f), 4.2f, -215, false);
        SpawnProp(eastGroup, "GrandStair_Indoor", "grand_stair_straight_up", new Vector2(14.9f, 2.25f), 3.55f, -220, false);
        var mkUp = CreateWorldText(eastGroup, "StairUp_EnterMarker", "[ NAIK KE LORONG & KAMAR ]", new Vector3(14.9f, 6.05f, 0f), 3.2f, 220);
        SpawnProp(eastGroup, "Table_East", "table_purple_cloth", new Vector2(12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnProp(eastGroup, "BookPedestal_E", "book_pedestal_1", new Vector2(7.8f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnProp(eastGroup, "RoyalChest_E", "chest_gold", new Vector2(17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnProp(eastGroup, "Plant_E1", "plant_indoor_2", new Vector2(17.8f, -2.0f), 2.6f, 0, true, -0.6f);
        SpawnProp(eastGroup, "Plant_E2", "plant_indoor_1", new Vector2( 7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(eastGroup, "Candelabra_E", "candelabra", new Vector2(7.8f, 2.2f), 3.0f, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.72f, 0.92f, 0.40f));

        // 5. Dinding Selatan Aula, Gerbang Lengkungan Mewah & Lorong Masuk Mewah (Y: -17.2 .. -6.5)
        var southGroup = new GameObject("South_Perimeter_Exit").transform;
        southGroup.SetParent(root, false);
        for (int i = 0; i < 4; i++)
        {
            float bx = 7.45f + i * 3.45f;
            SpawnProp(southGroup, "SouthRail_L" + (i + 1), "balustrade_long", new Vector2(-bx, -7.4f), 3.4f, 190, false);
            SpawnProp(southGroup, "SouthRail_R" + (i + 1), "balustrade_long", new Vector2( bx, -7.4f), 3.4f, 190, false);
        }

        var foyerGroup = new GameObject("Luxury_Entry_Foyer").transform;
        foyerGroup.SetParent(root, false);
        // Gerbang marmer emas pemisah Lorong Masuk & Ruang Tahta
        SpawnProp(foyerGroup, "EntryThreshold_Arch", "lux_arch_open", new Vector2(0.0f, -5.55f), 3.85f, 190, false);
        SpawnProp(foyerGroup, "FoyerThresholdRail_L", "lux_balustrade", new Vector2(-3.85f, -7.35f), 3.25f, 190, false);
        SpawnProp(foyerGroup, "FoyerThresholdRail_R", "lux_balustrade", new Vector2( 3.85f, -7.35f), 3.25f, 190, false);
        // Gerbang selatan (Pintu Masuk dari Halaman Istana)
        SpawnProp(foyerGroup, "SouthDoor_Arch", "lux_arch_open", new Vector2(0.0f, -15.65f), 3.85f, 195, false);
        SpawnProp(foyerGroup, "EntrySouthRail_L", "lux_balustrade", new Vector2(-3.85f, -16.95f), 3.25f, 195, false);
        SpawnProp(foyerGroup, "EntrySouthRail_R", "lux_balustrade", new Vector2( 3.85f, -16.95f), 3.25f, 195, false);
        CreateWorldText(foyerGroup, "EntrySouth_ExitMarker", "[ KELUAR KE HALAMAN ]", new Vector3(0.0f, -17.35f, 0f), 2.9f, 220);

        // Dinding partisi mewah sisi Barat & Timur Lorong
        for (int dy = 0; dy < 5; dy++)
        {
            float wy = -15.40f + dy * 1.80f;
            SpawnProp(foyerGroup, "FoyerSideWall_W" + dy, "lux_divider_wall_v", new Vector2(-6.65f, wy), 3.25f, -245, false);
            SpawnProp(foyerGroup, "FoyerSideWall_E" + dy, "lux_divider_wall_v", new Vector2( 6.65f, wy), 3.25f, -245, false);
        }
        // Pilar Korintus Marmer Emas di sepanjang lorong masuk
        float[] pilYs = { -6.15f, -10.45f, -14.75f };
        for (int i = 0; i < pilYs.Length; i++)
        {
            SpawnProp(foyerGroup, "FoyerPillar_W" + i, "lux_pillar_gold", new Vector2(-5.85f, pilYs[i]), 2.95f, 0, true, -1.1f);
            SpawnProp(foyerGroup, "FoyerPillar_E" + i, "lux_pillar_gold", new Vector2( 5.85f, pilYs[i]), 2.95f, 0, true, -1.1f);
        }
        // Ksatria Zirah Emas penjaga lorong masuk (bebas tumpang tindih dengan angklo/bangku)
        SpawnProp(foyerGroup, "FoyerKnight_NW", "lux_knight_gold", new Vector2(-3.35f, -9.65f), 2.35f, 0, true, -0.95f);
        SpawnProp(foyerGroup, "FoyerKnight_NE", "lux_knight_gold", new Vector2( 3.35f, -9.65f), 2.35f, 0, true, -0.95f);
        SpawnProp(foyerGroup, "FoyerKnight_SW", "lux_knight_gold", new Vector2(-3.35f, -13.15f), 2.35f, 0, true, -0.95f);
        SpawnProp(foyerGroup, "FoyerKnight_SE", "lux_knight_gold", new Vector2( 3.35f, -13.15f), 2.35f, 0, true, -0.95f);
        // Bangku Marmer Interaktif (bisa diduduki [E]), Jam Berdiri & Tanaman Hias
        SpawnProp(foyerGroup, "FoyerBench_W", "lux_bench_marble", new Vector2(-4.75f, -11.35f), 2.60f, 0, true, -0.45f);
        SpawnProp(foyerGroup, "FoyerBench_E", "lux_bench_marble", new Vector2( 4.75f, -11.35f), 2.60f, 0, true, -0.45f);
        SpawnProp(foyerGroup, "FoyerClock_W", "lux_clock", new Vector2(-5.05f, -12.80f), 2.45f, 0, true, -1.0f);
        SpawnProp(foyerGroup, "FoyerClock_E", "lux_clock", new Vector2( 5.05f, -12.80f), 2.45f, 0, true, -1.0f);
        SpawnProp(foyerGroup, "FoyerPlant_NW", "lux_plant_2", new Vector2(-4.85f, -8.45f), 2.35f, 0, true, -0.70f);
        SpawnProp(foyerGroup, "FoyerPlant_NE", "lux_plant_2", new Vector2( 4.85f, -8.45f), 2.35f, 0, true, -0.70f);
        SpawnProp(foyerGroup, "FoyerPlant_SW", "lux_plant_1", new Vector2(-4.85f, -14.95f), 2.35f, 0, true, -0.70f);
        SpawnProp(foyerGroup, "FoyerPlant_SE", "lux_plant_1", new Vector2( 4.85f, -14.95f), 2.35f, 0, true, -0.70f);
        // Angklo Api Ungu Mewah penerang sepanjang karpet
        SpawnGlowProp(foyerGroup, "FoyerBrazier_NW", "lux_brazier", new Vector2(-2.20f, -8.25f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));
        SpawnGlowProp(foyerGroup, "FoyerBrazier_NE", "lux_brazier", new Vector2( 2.20f, -8.25f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));
        SpawnGlowProp(foyerGroup, "FoyerBrazier_SW", "lux_brazier", new Vector2(-2.20f, -14.85f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));
        SpawnGlowProp(foyerGroup, "FoyerBrazier_SE", "lux_brazier", new Vector2( 2.20f, -14.85f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));

        // 5b. NPC Pengawal Foyer & Pelayan Dalam Istana
        var palaceNpcs = new GameObject("Palace_NPCs").transform;
        palaceNpcs.SetParent(root, false);
        SpawnTownBatch(palaceNpcs, new[] {
            new TownPlacement("NPC_Palace_GuardW",      "npc_guard_spear_down_0",  -2.5f, -11.4f, 1.72f, -0.55f),
            new TownPlacement("NPC_Palace_GuardE",      "npc_guard_shield_down_0",  2.5f, -11.4f, 1.74f, -0.55f),
            new TownPlacement("NPC_Palace_Chamberlain", "npc_town_man_down_0",      5.4f,  -3.5f, 1.65f, -0.55f)
        });

        // 6. Colliders Batas Luar Area 2 (termasuk celah pintu barat Ruang Makan & celah tangga timur)
        var colGroup = new GameObject("Interior_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_NorthWall_WestEdge", new Vector2(-19.2f, 4.4f), new Vector2(5.6f, 2.2f));
        CreateBoxCol(colGroup, "Col_NorthWall_Main", new Vector2(0.3f, 4.4f), new Vector2(26.6f, 2.2f));
        CreateBoxCol(colGroup, "Col_NorthWall_EastEdge", new Vector2(18.9f, 4.4f), new Vector2(5.6f, 2.2f));
        CreateBoxCol(colGroup, "Col_SouthWall_L", new Vector2(-13.6f, -7.7f), new Vector2(14.4f, 1.8f));
        CreateBoxCol(colGroup, "Col_SouthWall_R", new Vector2( 13.6f, -7.7f), new Vector2(14.4f, 1.8f));
        CreateBoxCol(colGroup, "Col_FoyerThreshold_L", new Vector2(-4.25f, -7.35f), new Vector2(5.4f, 1.2f));
        CreateBoxCol(colGroup, "Col_FoyerThreshold_R", new Vector2( 4.25f, -7.35f), new Vector2(5.4f, 1.2f));
        CreateBoxCol(colGroup, "Col_FoyerWestWall", new Vector2(-6.90f, -12.3f), new Vector2(1.4f, 11.2f));
        CreateBoxCol(colGroup, "Col_FoyerEastWall", new Vector2( 6.90f, -12.3f), new Vector2(1.4f, 11.2f));
        CreateBoxCol(colGroup, "Col_FoyerSouth_L", new Vector2(-4.25f, -17.25f), new Vector2(5.4f, 1.4f));
        CreateBoxCol(colGroup, "Col_FoyerSouth_R", new Vector2( 4.25f, -17.25f), new Vector2(5.4f, 1.4f));
        CreateBoxCol(colGroup, "Col_WestWall", new Vector2(-20.8f, -1.5f), new Vector2(2.0f, 18.0f));
        CreateBoxCol(colGroup, "Col_EastWall", new Vector2( 20.8f, -1.5f), new Vector2(2.0f, 18.0f));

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

    private static GameObject BuildArea3UpperFloor()
    {
        var rootGo = new GameObject("Area3_LorongDanKamar");
        Transform root = rootGo.transform;

        // 0. Latar belakang gelap mewah
        CreateTileScaled(root, "UpperDarkBackdrop", LoadEnv("solid_white_4x4"), new Vector2(0f, 3.5f), new Vector2(78f, 44f), -500);
        var bgSr = root.Find("UpperDarkBackdrop").GetComponent<SpriteRenderer>();
        if (bgSr != null) bgSr.color = new Color(0.04f, 0.02f, 0.07f, 1f);

        // 1. Lantai Lorong Marmer & Karpet Ungu-Emas (Pitch 2.60f agar presisi tanpa celah)
        var floorGroup = new GameObject("Floor_CorridorAndBedrooms").transform;
        floorGroup.SetParent(root, false);

        for (int ix = -7; ix <= 7; ix++)
        {
            float gx = ix * 2.60f;
            for (int iy = -2; iy <= 0; iy++)
            {
                float gy = iy * 2.60f;
                string tile = "lux_floor_marble";
                if (iy == -1 && ix >= -6 && ix <= 6)
                {
                    if (ix == 0) tile = "lux_carpet_t_south";
                    else if (ix == -4 || ix == 4) tile = "lux_carpet_t_north";
                    else if (ix == -6) tile = "lux_carpet_end_w";
                    else if (ix == 6) tile = "lux_carpet_end_e";
                    else tile = "lux_carpet_h";
                }
                else if (iy == 0 && (ix == -4 || ix == 4))
                {
                    tile = "lux_carpet_v";
                }
                else if (iy == -2 && ix == 0)
                {
                    tile = "lux_carpet_v";
                }
                CreateTile(floorGroup, "HallTile_" + ix + "_" + iy, LoadEnv(tile), new Vector2(gx, gy), 3.275f, -410);
            }
        }

        // Lantai Parket Kayu Kamar Aether (Barat: ix=-7..-1), Pemisah Tengah (ix=0) & Kamar Elora (Timur: ix=+1..+7)
        for (int ix = -7; ix <= 7; ix++)
        {
            float gx = ix * 2.60f;
            string pfx = ix < 0 ? "AetherParquet_" : (ix == 0 ? "CenterParquet_" : "EloraParquet_");
            for (int iy = 1; iy <= 3; iy++)
            {
                float gy = iy * 2.60f;
                string tile = ((ix == -4 || ix == 4) && iy == 1)
                    ? "lux_carpet_v"
                    : "lux_parquet";
                CreateTile(floorGroup, pfx + ix + "_" + iy, LoadEnv(tile), new Vector2(gx, gy), 3.275f, -410);
            }
        }

        // Permadani mewah di tengah masing-masing kamar
        CreateTile(floorGroup, "Rug_AetherRoom", LoadEnv("lux_rug_ornate"), new Vector2(-10.4f, 6.25f), 4.4f, -355);
        CreateTile(floorGroup, "Rug_EloraRoom",  LoadEnv("lux_rug_ornate"), new Vector2( 10.4f, 6.25f), 4.4f, -355);

        // 2. Dinding Pembatas Lorong & Pintu Gerbang Terpisah ke Kamar Aether (-10.4) dan Kamar Elora (+10.4)
        var corWalls = new GameObject("Corridor_Walls_And_Decor").transform;
        corWalls.SetParent(root, false);

        for (int ix = -7; ix <= 7; ix++)
        {
            float wx = ix * 2.60f;
            string wallKey;
            if (ix == -4 || ix == 4)       wallKey = "lux_wall_arch_door";
            else if (ix == 0)              wallKey = "lux_wall_banner";
            else if (ix == -2 || ix == 2)  wallKey = "lux_wall_torch";
            else if (ix == -6 || ix == 6)  wallKey = "lux_wall_win_curtain";
            else if (ix == -5 || ix == 5)  wallKey = "lux_wall_sconce";
            else                           wallKey = "lux_wall_niche";

            SpawnProp(corWalls, "HallNorthWall_" + ix, wallKey, new Vector2(wx, 2.45f), 3.30f, -260, false);
        }

        // Label Pintu Kamar pas di ambang atas masing-masing gerbang
        CreateWorldText(corWalls, "Sign_RoomAether", "KAMAR AETHER", new Vector3(-10.4f, 3.60f, 0f), 2.5f, 220);
        CreateWorldText(corWalls, "Sign_RoomElora",  "KAMAR ELORA",  new Vector3( 10.4f, 3.60f, 0f), 2.5f, 220);

        // Dekorasi Lorong Istana Mewah (Pilar, Ksatria Emas, Bangku Marmer, Jam, Lukisan, Lampu Gantung, Tangga Turun)
        SpawnProp(corWalls, "HallPortrait_Center", "lux_portrait",   new Vector2(  0.0f,  2.08f), 1.22f, -225, false);
        SpawnProp(corWalls, "HallClock_L",         "lux_clock",      new Vector2( -2.2f,  1.05f), 2.55f, 0, true, -1.0f);
        SpawnProp(corWalls, "HallClock_R",         "lux_clock",      new Vector2(  2.2f,  1.05f), 2.55f, 0, true, -1.0f);
        SpawnProp(corWalls, "HallBench_W",         "lux_bench_marble", new Vector2(-5.2f, 0.35f), 2.65f, 0, true, -0.45f);
        SpawnProp(corWalls, "HallBench_E",         "lux_bench_marble", new Vector2( 5.2f, 0.35f), 2.65f, 0, true, -0.45f);
        SpawnProp(corWalls, "HallKnight_L1",       "lux_knight_gold", new Vector2(-7.8f,  0.55f), 2.35f, 0, true, -0.95f);
        SpawnProp(corWalls, "HallKnight_R1",       "lux_knight_gold", new Vector2( 7.8f,  0.55f), 2.35f, 0, true, -0.95f);
        SpawnProp(corWalls, "HallKnight_L2",       "lux_knight_gold", new Vector2(-13.0f, 0.55f), 2.35f, 0, true, -0.95f);
        SpawnProp(corWalls, "HallKnight_R2",       "lux_knight_gold", new Vector2( 13.0f, 0.55f), 2.35f, 0, true, -0.95f);
        SpawnProp(corWalls, "HallPlant_NW",        "lux_plant_1",     new Vector2(-16.2f, 0.45f), 2.40f, 0, true, -0.70f);
        SpawnProp(corWalls, "HallPlant_NE",        "lux_plant_2",     new Vector2( 16.2f, 0.45f), 2.40f, 0, true, -0.70f);
        SpawnGlowProp(corWalls, "HallBrazier_L",   "lux_brazier",     new Vector2( -2.4f,-4.35f), 2.55f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));
        SpawnGlowProp(corWalls, "HallBrazier_R",   "lux_brazier",     new Vector2(  2.4f,-4.35f), 2.55f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1.0f, 0.42f));

        // Tangga Turun kembali ke Ruang Tahta di bagian bawah-tengah lorong
        SpawnProp(corWalls, "UpperStair_Down", "grand_stair_top_down", new Vector2(0.0f, -5.20f), 3.45f, -220, false);
        CreateWorldText(corWalls, "StairDown_ExitMarker", "[ TURUN KE RUANG TAHTA ]", new Vector3(0.0f, -6.55f, 0f), 3.1f, 220);
        for (int i = 0; i < 6; i++)
        {
            float rx = 3.2f + i * 2.75f;
            SpawnProp(corWalls, "CorSouthRail_L" + i, "lux_balustrade", new Vector2(-rx, -5.85f), 3.2f, 190, false);
            SpawnProp(corWalls, "CorSouthRail_R" + i, "lux_balustrade", new Vector2( rx, -5.85f), 3.2f, 190, false);
        }

        // 3. KAMAR AETHER (Sayap Barat, X: -18.5 .. -1.3, Y: +3.8 .. +9.2)
        var roomAe = new GameObject("Bedroom_Aether_West").transform;
        roomAe.SetParent(root, false);
        for (int ix = -7; ix <= -1; ix++)
        {
            string wk = (ix == -4) ? "lux_bed_wall_curtain" : "lux_bed_wall_plain";
            SpawnProp(roomAe, "AetherNorthWall_" + ix, wk, new Vector2(ix * 2.60f, 9.65f), 3.32f, -260, false);
        }
        SpawnGlowProp(roomAe, "Aether_Fireplace", "lux_fireplace",      new Vector2(-13.4f, 8.60f), 2.65f, new Vector3(0f,-0.25f, 0f), new Color(1.0f, 0.62f, 0.25f, 0.45f));
        SpawnProp(roomAe, "Aether_Wardrobe",    "lux_wardrobe",       new Vector2(-17.0f, 8.35f), 2.70f, 0, true, -1.1f);
        SpawnProp(roomAe, "Aether_Bed",         "lux_bed_single_a",   new Vector2( -6.2f, 8.25f), 2.75f, 0, true, -1.1f);
        SpawnProp(roomAe, "Aether_Nightstand",  "lux_nightstand_lamp",new Vector2( -4.4f, 8.20f), 2.45f, 0, true, -0.55f);
        SpawnProp(roomAe, "Aether_StudyDesk",   "lux_desk_study",     new Vector2(-15.5f, 6.10f), 2.75f, 0, true, -0.95f);
        SpawnProp(roomAe, "Aether_Chest",       "lux_chest_purple",   new Vector2( -4.4f, 5.15f), 2.50f, 0, true, -0.55f);
        SpawnProp(roomAe, "Aether_Plant",       "lux_plant_1",        new Vector2(-17.7f, 5.20f), 2.35f, 0, true, -0.65f);

        // 4. KAMAR ELORA (Sayap Timur, X: +1.3 .. +18.5, Y: +3.8 .. +9.2)
        var roomEl = new GameObject("Bedroom_Elora_East").transform;
        roomEl.SetParent(root, false);
        for (int ix = 1; ix <= 7; ix++)
        {
            string wk = (ix == 4) ? "lux_bed_wall_curtain" : "lux_bed_wall_plain";
            SpawnProp(roomEl, "EloraNorthWall_" + ix, wk, new Vector2(ix * 2.60f, 9.65f), 3.32f, -260, false);
        }
        SpawnProp(roomEl, "Elora_Washbasin",    "lux_washbasin",      new Vector2( 3.6f,  8.45f), 2.45f, 0, true, -0.8f);
        SpawnProp(roomEl, "Elora_Wardrobe",     "lux_wardrobe",       new Vector2( 6.6f,  8.35f), 2.70f, 0, true, -1.1f);
        SpawnProp(roomEl, "Elora_Vanity",       "lux_vanity",         new Vector2(10.4f,  8.45f), 2.75f, 0, true, -1.0f);
        SpawnProp(roomEl, "Elora_Bed",          "lux_bed_single_b",   new Vector2(14.6f,  8.25f), 2.75f, 0, true, -1.1f);
        SpawnProp(roomEl, "Elora_Nightstand",   "lux_nightstand_book",new Vector2(16.4f,  8.20f), 2.45f, 0, true, -0.55f);
        SpawnProp(roomEl, "Elora_SofaChaise",   "lux_sofa_chaise",    new Vector2( 5.2f,  5.95f), 2.70f, 0, true, -0.75f);
        SpawnProp(roomEl, "Elora_TeaSet",       "lux_tea_chairs",     new Vector2(14.0f,  5.60f), 2.65f, 0, true, -0.70f);
        SpawnProp(roomEl, "Elora_Screen",       "lux_screen",         new Vector2(17.5f,  5.45f), 2.50f, 0, true, -0.80f);

        // 5. Dinding Pemisah Tengah Antar Kamar (partisi vertikal ramping mulus + kap utara + 1 pilar marmer di pangkal selatan)
        var divWall = new GameObject("Room_Divider_Walls").transform;
        divWall.SetParent(root, false);
        SpawnProp(divWall, "CenterDividerNorthCap", "lux_bed_wall_plain", new Vector2(0.0f, 9.65f), 3.32f, -260, false);
        for (int dy = 0; dy < 3; dy++)
        {
            SpawnProp(divWall, "CenterDividerWall_" + dy, "lux_divider_wall_v", new Vector2(0.0f, 5.45f + dy * 1.60f), 3.25f, -245, false);
        }
        SpawnProp(divWall, "CenterDividerPillar_0", "lux_pillar_gold", new Vector2(0.0f, 5.38f), 1.85f, 0, true, -1.1f);

        var upperNpcs = new GameObject("Upper_NPCs").transform;
        upperNpcs.SetParent(root, false);
        SpawnTownBatch(upperNpcs, new[] {
            new TownPlacement("NPC_Upper_Steward", "npc_town_woman_down_0", 6.2f, -1.5f, 1.60f, -0.55f)
        });

        var colGroup = new GameObject("Upper_Colliders").transform;
        colGroup.SetParent(root, false);
        CreateBoxCol(colGroup, "Col_UpNorthWall",       new Vector2(  0.0f, 9.15f), new Vector2(41.0f, 1.8f));
        CreateBoxCol(colGroup, "Col_UpWestWall",        new Vector2(-19.5f, 2.00f), new Vector2( 2.0f,18.0f));
        CreateBoxCol(colGroup, "Col_UpEastWall",        new Vector2( 19.5f, 2.00f), new Vector2( 2.0f,18.0f));
        CreateBoxCol(colGroup, "Col_UpSouthWall_L",     new Vector2(-10.8f,-6.20f), new Vector2(18.6f, 1.4f));
        CreateBoxCol(colGroup, "Col_UpSouthWall_R",     new Vector2( 10.8f,-6.20f), new Vector2(18.6f, 1.4f));
        // Pemisah Kamar & Lorong (terbuka persis di gerbang x=-10.4 dan x=+10.4)
        CreateBoxCol(colGroup, "Col_HallBedDiv_W",      new Vector2(-15.8f, 2.25f), new Vector2( 8.2f, 1.4f));
        CreateBoxCol(colGroup, "Col_HallBedDiv_Mid",    new Vector2(  0.0f, 2.25f), new Vector2(17.8f, 1.4f));
        CreateBoxCol(colGroup, "Col_HallBedDiv_E",      new Vector2( 15.8f, 2.25f), new Vector2( 8.2f, 1.4f));
        // Dinding Pemisah Kamar Aether vs Kamar Elora
        CreateBoxCol(colGroup, "Col_BetweenBedrooms",   new Vector2(  0.0f, 6.20f), new Vector2( 1.8f, 7.6f));

        return rootGo;
    }

    private static GameObject BuildArea4ShopInteriors()
    {
        var rootGo = new GameObject("Area4_TokoKota");
        Transform root = rootGo.transform;

        CreateTileScaled(root, "ShopsDarkBackdrop", LoadEnv("solid_white_4x4"), new Vector2(84f, 0f), new Vector2(220f, 38f), -500);
        var bgSr = root.Find("ShopsDarkBackdrop").GetComponent<SpriteRenderer>();
        if (bgSr != null) bgSr.color = new Color(0.05f, 0.03f, 0.07f, 1f);

        string[] shopNames = {
            "TOKO ROTI UTAMA",
            "DAPUR KUE & KAFILAH",
            "BUTIK BUNGA & PITA",
            "GALERI TEMBIKAR & PERMATA",
            "PANDAI BESI & ZIRAH",
            "KEDIAMAN KELUARGA BARAT",
            "PAVILIUN MENARA BARAT",
            "KATEDRAL & PAVILIUN TIMUR"
        };

        var npcGroup = new GameObject("Shop_NPCs").transform;
        npcGroup.SetParent(root, false);

        for (int s = 0; s < shopNames.Length; s++)
        {
            float rx = s * 24.0f;
            var room = new GameObject("Shop_" + s + "_Room").transform;
            room.SetParent(root, false);

            bool isTownShop = (s <= 4);
            if (isTownShop)
            {
                string flKey = s == 0 ? "shop_floor_check_warm"
                             : s == 1 ? "shop_floor_wood_light"
                             : s == 2 ? "shop_floor_wood_parquet"
                             : s == 3 ? "shop_floor_sandstone"
                             :          "shop_floor_cobble_dark";
                for (int ix = -2; ix <= 2; ix++)
                {
                    for (int iy = -1; iy <= 1; iy++)
                    {
                        string tk = flKey;
                        if (s == 3 && ix == 0 && iy == 0) tk = "shop_floor_sandstone_center";
                        else if (s == 4 && ix == 0 && iy == 0) tk = "shop_floor_slate_center";
                        CreateTile(room, $"Shop{s}_Floor_{ix}_{iy}", LoadTown(tk), new Vector2(rx + ix * 2.60f, iy * 2.60f), 2.055f, -410);
                    }
                }

                string lgRug = (s == 2 || s == 3) ? "shop_rug_purple_lg" : "shop_rug_brown_lg";
                string smRug = (s == 2) ? "shop_rug_purple_sm" : "shop_rug_brown_sm";
                if (s != 4)
                    CreateTile(room, $"Shop{s}_RugMain", LoadTown(lgRug), new Vector2(rx, -0.45f), 1.44f, -355);
                CreateTile(room, $"Shop{s}_RugDoor", LoadTown(smRug), new Vector2(rx, -3.15f), 1.12f, -352);

                for (int ix = -2; ix <= 2; ix++)
                {
                    string wk;
                    if (s == 0)      wk = ix == 0 ? "shop_wall_plaster_beam" : (Mathf.Abs(ix) == 1 ? "shop_wall_plaster_shelf" : "shop_wall_plaster");
                    else if (s == 1) wk = "shop_wall_wood";
                    else if (s == 2) wk = (ix == 0) ? "shop_wall_plaster_beam" : (Mathf.Abs(ix) == 1 ? "shop_wall_plaster" : "shop_wall_plaster_shelf");
                    else if (s == 3) wk = (Mathf.Abs(ix) == 1) ? "shop_wall_plaster_beam" : "shop_wall_wood";
                    else             wk = (ix == 0) ? "shop_wall_stone_vent" : (Mathf.Abs(ix) == 1 ? "shop_wall_stone_hook" : "shop_wall_stone");
                    SpawnTownProp(room, $"Shop{s}_NorthWall_{ix}", wk, new Vector2(rx + ix * 2.60f, 4.02f), 2.087f, -260, false);
                }

                // Wall windows, staff doors, wreaths, and glowing lanterns
                if (s == 0)
                {
                    SpawnTownProp(room, "Shop0_WinL",      "shop_win_wood",    new Vector2(rx - 4.85f, 4.15f), 1.75f, -252, false);
                    SpawnTownProp(room, "Shop0_DoorStaff", "shop_door_wood",   new Vector2(rx + 1.55f, 3.88f), 1.78f, -252, false);
                    SpawnTownProp(room, "Shop0_WinR",      "shop_win_shutter", new Vector2(rx + 4.95f, 4.15f), 1.55f, -252, false);
                }
                else if (s == 1)
                {
                    SpawnTownProp(room, "Shop1_WinL",      "shop_win_shutter",      new Vector2(rx - 4.90f, 4.15f), 1.55f, -252, false);
                    SpawnTownProp(room, "Shop1_JamShelf",  "shop_bakery_jam_shelf", new Vector2(rx - 0.65f, 3.85f), 1.12f, -252, false);
                    SpawnTownProp(room, "Shop1_DoorBack",  "shop_door_wood",        new Vector2(rx + 4.85f, 3.88f), 1.78f, -252, false);
                }
                else if (s == 2)
                {
                    SpawnTownProp(room, "Shop2_WreathMid", "shop_wreath",   new Vector2(rx,         4.18f), 1.45f, -252, false);
                    SpawnTownProp(room, "Shop2_WinL",      "shop_win_wood", new Vector2(rx - 2.85f, 4.15f), 1.75f, -252, false);
                    SpawnTownProp(room, "Shop2_WinR",      "shop_win_wood", new Vector2(rx + 2.85f, 4.15f), 1.75f, -252, false);
                }
                else if (s == 3)
                {
                    SpawnTownProp(room, "Shop3_WinMid",    "shop_win_round", new Vector2(rx,         4.25f), 1.65f, -252, false);
                    SpawnTownProp(room, "Shop3_WinL",      "shop_win_wood",  new Vector2(rx - 4.95f, 4.15f), 1.75f, -252, false);
                    SpawnTownProp(room, "Shop3_WinR",      "shop_win_wood",  new Vector2(rx + 4.95f, 4.15f), 1.75f, -252, false);
                }
                else
                {
                    SpawnTownProp(room, "Shop4_WinRoundL", "shop_win_round",   new Vector2(rx - 4.15f, 4.25f), 1.55f, -252, false);
                    SpawnTownProp(room, "Shop4_WinShutR",  "shop_win_shutter", new Vector2(rx + 4.15f, 4.15f), 1.50f, -252, false);
                }

                float lx = (s == 2) ? 5.10f : (s == 4 ? 1.65f : 2.65f);
                string lKey = (s <= 2) ? "shop_lantern_wall_b" : "shop_lantern_wall_a";
                SpawnTownGlowProp(room, $"Shop{s}_LanternL", lKey, new Vector2(rx - lx, 4.25f), 1.75f, Vector3.zero, new Color(1f, 0.72f, 0.30f, 0.42f), -250, false);
                SpawnTownGlowProp(room, $"Shop{s}_LanternR", lKey, new Vector2(rx + lx, 4.25f), 1.75f, Vector3.zero, new Color(1f, 0.72f, 0.30f, 0.42f), -250, false);

                // Timber/stone frame walls + rustic railings + simple town doorway arch
                Color trimCol = (s == 4) ? new Color(0.14f, 0.14f, 0.17f, 1f) : new Color(0.24f, 0.15f, 0.09f, 1f);
                Sprite solidSpr = LoadEnv("solid_white_4x4");
                CreateTileScaled(room, $"Shop{s}_TrimW", solidSpr, new Vector2(rx - 6.62f, 0.45f), new Vector2(0.46f, 10.6f), 205);
                CreateTileScaled(room, $"Shop{s}_TrimE", solidSpr, new Vector2(rx + 6.62f, 0.45f), new Vector2(0.46f, 10.6f), 205);
                CreateTileScaled(room, $"Shop{s}_TrimSL", solidSpr, new Vector2(rx - 3.95f, -3.98f), new Vector2(5.6f, 0.36f), 205);
                CreateTileScaled(room, $"Shop{s}_TrimSR", solidSpr, new Vector2(rx + 3.95f, -3.98f), new Vector2(5.6f, 0.36f), 205);
                CreateTileScaled(room, $"Shop{s}_DoorVoid", solidSpr, new Vector2(rx, -3.50f), new Vector2(1.45f, 2.05f), 186);
                foreach (string tn in new[] { $"Shop{s}_TrimW", $"Shop{s}_TrimE", $"Shop{s}_TrimSL", $"Shop{s}_TrimSR" })
                {
                    var tSr = room.Find(tn)?.GetComponent<SpriteRenderer>();
                    if (tSr != null) tSr.color = trimCol;
                }
                var dvSr = room.Find($"Shop{s}_DoorVoid")?.GetComponent<SpriteRenderer>();
                if (dvSr != null) dvSr.color = new Color(0.05f, 0.03f, 0.07f, 1f);

                string archKey = (s == 4) ? "shop_arch_stone" : (s == 3 ? "shop_arch_timber" : "shop_arch_wood");
                float archSc = (s == 4) ? 2.05f : (s == 3 ? 2.10f : 2.15f);
                SpawnTownProp(room, $"Shop{s}_SouthArch", archKey, new Vector2(rx, -3.45f), archSc, 190, false);

                if (s != 4)
                {
                    SpawnTownProp(room, $"Shop{s}_Rail_L1", "fence_noble", new Vector2(rx - 4.75f, -3.85f), 1.85f, 190, false);
                    SpawnTownProp(room, $"Shop{s}_Rail_L2", "fence_noble", new Vector2(rx - 2.55f, -3.85f), 1.85f, 190, false);
                    SpawnTownProp(room, $"Shop{s}_Rail_R1", "fence_noble", new Vector2(rx + 2.55f, -3.85f), 1.85f, 190, false);
                    SpawnTownProp(room, $"Shop{s}_Rail_R2", "fence_noble", new Vector2(rx + 4.75f, -3.85f), 1.85f, 190, false);
                }
            }
            else
            {
                bool warmWood = (s == 5 || s == 6);
                Sprite floorSpr = LoadEnv(warmWood ? "lux_parquet" : "lux_floor_marble");
                for (int ix = -2; ix <= 2; ix++)
                {
                    for (int iy = -1; iy <= 1; iy++)
                    {
                        Sprite tSpr = (ix == 0 && iy == -1) ? LoadEnv("lux_carpet_v") : floorSpr;
                        CreateTile(room, $"Shop{s}_Floor_{ix}_{iy}", tSpr, new Vector2(rx + ix * 2.60f, iy * 2.60f), 3.275f, -410);
                    }
                }
                CreateTile(room, $"Shop{s}_Rug", LoadEnv("lux_rug_ornate"), new Vector2(rx, -0.35f), 3.65f, -355);

                float northWallY = warmWood ? 4.45f : 4.85f;
                float northWallSc = warmWood ? 3.32f : 3.30f;
                for (int ix = -2; ix <= 2; ix++)
                {
                    string wk = warmWood
                        ? ((ix == -1 || ix == 1) ? "lux_bed_wall_curtain" : "lux_bed_wall_plain")
                        : ((ix == 0) ? "lux_wall_win_blue" : ((ix == -1 || ix == 1) ? "lux_wall_win_curtain" : "lux_wall_sconce"));
                    SpawnProp(room, $"Shop{s}_NorthWall_{ix}", wk, new Vector2(rx + ix * 2.60f, northWallY), northWallSc, -260, false);
                }

                int sideSegs = warmWood ? 3 : 4;
                for (int sy = 0; sy < sideSegs; sy++)
                {
                    float wy = -1.6f + sy * 2.15f;
                    SpawnProp(room, $"Shop{s}_SideWallW_{sy}", "lux_divider_wall_v", new Vector2(rx - 6.65f, wy), 3.25f, -245, false);
                    SpawnProp(room, $"Shop{s}_SideWallE_{sy}", "lux_divider_wall_v", new Vector2(rx + 6.65f, wy), 3.25f, -245, false);
                }

                SpawnProp(room, $"Shop{s}_PillarNW", "lux_pillar_gold", new Vector2(rx - 6.50f,  3.55f), 1.95f, 0, true, -1.0f);
                SpawnProp(room, $"Shop{s}_PillarNE", "lux_pillar_gold", new Vector2(rx + 6.50f,  3.55f), 1.95f, 0, true, -1.0f);
                SpawnProp(room, $"Shop{s}_PillarSW", "lux_pillar_gold", new Vector2(rx - 6.50f, -3.55f), 1.95f, 195, false);
                SpawnProp(room, $"Shop{s}_PillarSE", "lux_pillar_gold", new Vector2(rx + 6.50f, -3.55f), 1.95f, 195, false);

                SpawnProp(room, $"Shop{s}_SouthArch",    "lux_arch_open",  new Vector2(rx, -3.65f), 3.10f, 190, false);
                SpawnProp(room, $"Shop{s}_SouthRail_L1", "lux_balustrade", new Vector2(rx - 4.85f, -3.85f), 2.55f, 190, false);
                SpawnProp(room, $"Shop{s}_SouthRail_L2", "lux_balustrade", new Vector2(rx - 2.50f, -3.85f), 2.55f, 190, false);
                SpawnProp(room, $"Shop{s}_SouthRail_R1", "lux_balustrade", new Vector2(rx + 2.50f, -3.85f), 2.55f, 190, false);
                SpawnProp(room, $"Shop{s}_SouthRail_R2", "lux_balustrade", new Vector2(rx + 4.85f, -3.85f), 2.55f, 190, false);
            }

            CreateWorldText(room, $"Shop{s}_TitleSign",  shopNames[s],          new Vector3(rx, isTownShop ? 5.15f : 4.10f, 0f), 2.5f, 220);
            CreateWorldText(room, $"Shop{s}_ExitMarker", "[ KELUAR KE KOTA ]",  new Vector3(rx, -4.85f, 0f), 2.8f, 220);

            CreateBoxCol(room, $"Col_Shop{s}_North",  new Vector2(rx,         3.55f), new Vector2(14.4f, 1.4f));
            CreateBoxCol(room, $"Col_Shop{s}_West",   new Vector2(rx - 6.55f, 0.00f), new Vector2( 1.3f, 9.5f));
            CreateBoxCol(room, $"Col_Shop{s}_East",   new Vector2(rx + 6.55f, 0.00f), new Vector2( 1.3f, 9.5f));
            CreateBoxCol(room, $"Col_Shop{s}_SouthL", new Vector2(rx - 4.10f,-4.25f), new Vector2( 5.4f, 1.2f));
            CreateBoxCol(room, $"Col_Shop{s}_SouthR", new Vector2(rx + 4.10f,-4.25f), new Vector2( 5.4f, 1.2f));

            if (s == 0)
            {
                SpawnTownProp    (room, "Shop0_Cabinet",    "shop_bakery_cabinet",     new Vector2(rx - 4.10f,  2.45f), 1.22f, 0, true, -0.80f);
                SpawnTownGlowProp(room, "Shop0_Oven",       "shop_bakery_oven_brick",  new Vector2(rx + 4.10f,  2.55f), 1.22f, new Vector3(0f, -0.15f, 0f), new Color(1f, 0.62f, 0.22f, 0.45f));
                SpawnTownProp    (room, "Shop0_Showcase",   "shop_bakery_showcase",    new Vector2(rx - 0.15f,  1.25f), 1.18f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop0_RackTrays",  "shop_bakery_rack_trays",  new Vector2(rx - 4.65f,  0.20f), 1.10f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop0_DoughTable", "shop_bakery_dough",       new Vector2(rx + 3.85f,  0.35f), 1.12f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop0_TableWood",  "shop_table_wood",         new Vector2(rx - 3.70f, -1.95f), 1.15f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop0_CakeStand",  "shop_bakery_cake_stand",  new Vector2(rx - 3.70f, -1.65f), 0.95f, 0, true, -0.75f);
                SpawnTownProp    (room, "Shop0_StoolL",     "shop_stool_wood",         new Vector2(rx - 4.90f, -1.95f), 1.10f, 0, true, -0.30f);
                SpawnTownProp    (room, "Shop0_StoolR",     "shop_stool_wood",         new Vector2(rx - 2.50f, -1.95f), 1.10f, 0, true, -0.30f);
                SpawnTownProp    (room, "Shop0_Chalkboard", "shop_bakery_chalkboard",  new Vector2(rx - 1.70f, -2.55f), 0.92f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop0_Sacks",      "shop_bakery_sacks",       new Vector2(rx + 4.60f, -2.25f), 0.95f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop0_FlourOpen",  "shop_bakery_flour_open",  new Vector2(rx + 3.25f, -2.40f), 0.90f, 0, true, -0.45f);
                SpawnTownProp    (npcGroup, "ShopNPC_0",    "npc_baker_down_0",        new Vector2(rx - 0.15f,  2.40f), 2.25f, 0, true, -0.55f);
            }
            else if (s == 1)
            {
                SpawnTownProp    (room, "Shop1_Cabinet",    "shop_bakery_cabinet",     new Vector2(rx - 4.15f,  2.45f), 1.20f, 0, true, -0.80f);
                SpawnTownGlowProp(room, "Shop1_Oven",       "shop_bakery_oven_brick",  new Vector2(rx + 2.15f,  2.55f), 1.22f, new Vector3(0f, -0.15f, 0f), new Color(1f, 0.60f, 0.22f, 0.45f));
                SpawnTownProp    (room, "Shop1_RackTrays",  "shop_bakery_rack_trays",  new Vector2(rx + 4.70f,  0.40f), 1.08f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop1_Showcase",   "shop_bakery_showcase",    new Vector2(rx - 0.65f,  1.25f), 1.18f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop1_DoughTable", "shop_bakery_dough",       new Vector2(rx - 3.95f,  0.15f), 1.12f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop1_Pretzel",    "shop_bakery_pretzel",     new Vector2(rx - 3.95f,  0.35f), 0.85f, 0, true, -0.75f);
                SpawnTownProp    (room, "Shop1_BasketBuns", "shop_bakery_basket_buns", new Vector2(rx + 4.70f, -1.15f), 0.92f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop1_BasketBag",  "shop_bakery_basket_baguette", new Vector2(rx + 3.25f, -2.35f), 0.92f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop1_Sacks",      "shop_bakery_sacks",       new Vector2(rx - 4.65f, -2.20f), 0.95f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop1_FlourOpen",  "shop_bakery_flour_open",  new Vector2(rx - 3.30f, -2.45f), 0.90f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop1_Jams",       "shop_bakery_jams",        new Vector2(rx + 4.75f, -2.35f), 0.92f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop1_Stool",      "shop_stool_wood",         new Vector2(rx + 1.85f, -2.40f), 1.15f, 0, true, -0.30f);
                SpawnTownProp    (npcGroup, "ShopNPC_1",    "npc_bread_woman_down_0",  new Vector2(rx - 0.65f,  2.40f), 2.18f, 0, true, -0.55f);
            }
            else if (s == 2)
            {
                SpawnTownProp    (room, "Shop2_FlowerTierA", "shop_flower_tier_a",     new Vector2(rx - 4.10f,  2.35f), 1.16f, 0, true, -0.75f);
                SpawnTownProp    (room, "Shop2_RibbonRackL", "shop_ribbon_rack_lg",    new Vector2(rx - 1.95f,  2.60f), 1.08f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop2_RibbonRackR", "shop_ribbon_rack_sm",    new Vector2(rx + 1.95f,  2.60f), 1.08f, 0, true, -0.55f);
                SpawnTownProp    (room, "Shop2_FlowerTierB", "shop_flower_tier_b",     new Vector2(rx + 4.10f,  2.35f), 1.16f, 0, true, -0.75f);
                SpawnTownProp    (room, "Shop2_RibbonDesk",  "shop_ribbon_desk",       new Vector2(rx,          1.20f), 1.18f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop2_CraftDesk",   "shop_craft_desk",        new Vector2(rx - 3.95f, -0.35f), 1.12f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop2_GiftPile",    "shop_gift_pile",         new Vector2(rx + 4.05f, -0.35f), 1.05f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop2_PotLav",      "shop_pot_lavender",      new Vector2(rx - 4.90f, -2.30f), 1.05f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop2_BasketDaisy", "shop_basket_daisies",    new Vector2(rx - 3.35f, -2.45f), 1.08f, 0, true, -0.40f);
                SpawnTownProp    (room, "Shop2_FlowerCrate", "shop_flower_crate",      new Vector2(rx + 3.25f, -2.45f), 1.05f, 0, true, -0.40f);
                SpawnTownProp    (room, "Shop2_PotRoses",    "shop_pot_roses",         new Vector2(rx + 4.90f, -2.30f), 1.05f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop2_WaterCan",    "shop_watering_can",      new Vector2(rx + 1.85f, -2.55f), 1.10f, 0, true, -0.35f);
                SpawnTownProp    (npcGroup, "ShopNPC_2",     "npc_florist_down_0",     new Vector2(rx,          2.38f), 2.75f, 0, true, -0.55f);
            }
            else if (s == 3)
            {
                SpawnTownProp    (room, "Shop3_CabPotsL",    "shop_cabinet_pots",      new Vector2(rx - 4.45f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnTownProp    (room, "Shop3_CabGemsL",    "shop_cabinet_gems",      new Vector2(rx - 2.35f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnTownProp    (room, "Shop3_CabGemsR",    "shop_cabinet_gems_b",    new Vector2(rx + 2.35f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnTownProp    (room, "Shop3_ShelfOpenR",  "shop_shelf_open",        new Vector2(rx + 4.45f,  2.45f), 1.32f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop3_MainTable",   "shop_table_wood",        new Vector2(rx,          1.25f), 1.35f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_TrayGemsB",   "shop_tray_gems_b",       new Vector2(rx,          1.40f), 1.20f, 0, true, -0.65f);
                SpawnTownProp    (room, "Shop3_SideTableL",  "shop_table_wood",        new Vector2(rx - 3.90f, -0.35f), 1.22f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_TrayGemsA",   "shop_tray_gems_a",       new Vector2(rx - 3.90f, -0.22f), 1.15f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop3_CrystalP",    "shop_crystal_purple",    new Vector2(rx + 4.35f,  0.25f), 1.45f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_CrystalB",    "shop_crystal_blue",      new Vector2(rx + 3.05f,  0.25f), 1.45f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_PotAmphora",  "shop_pot_amphora",       new Vector2(rx - 4.75f, -2.35f), 1.30f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_PotOlive",    "shop_pot_olive",         new Vector2(rx - 3.45f, -2.45f), 1.30f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_PotTeal",     "shop_pot_teal",          new Vector2(rx + 3.45f, -2.45f), 1.30f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_GemCrate",    "shop_gem_crate",         new Vector2(rx + 4.75f, -2.35f), 1.25f, 0, true, -0.35f);
                SpawnTownProp    (room, "Shop3_Stool",       "shop_stool_wood",        new Vector2(rx - 2.25f, -2.45f), 1.20f, 0, true, -0.30f);
                SpawnTownProp    (npcGroup, "ShopNPC_3",     "npc_collector_down_0",   new Vector2(rx,          2.38f), 1.65f, 0, true, -0.55f);
            }
            else if (s == 4)
            {
                SpawnTownGlowProp(room, "Shop4_Forge",       "shop_smith_forge",       new Vector2(rx + 4.10f,  2.50f), 0.68f, new Vector3(0f, -0.10f, 0f), new Color(1f, 0.56f, 0.16f, 0.52f));
                SpawnTownProp    (room, "Shop4_RackAxes",    "fort_rack_axes",         new Vector2(rx - 2.65f,  2.65f), 2.15f, 0, true, -0.55f);
                SpawnTownProp    (room, "Shop4_RackSpears",  "fort_rack_spears",       new Vector2(rx + 1.65f,  2.65f), 2.15f, 0, true, -0.55f);
                SpawnTownProp    (room, "Shop4_IngotsIron",  "shop_smith_ingots_iron", new Vector2(rx - 4.55f,  2.35f), 0.48f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop4_BenchMain",   "armory_workbench",       new Vector2(rx - 0.40f,  1.25f), 1.95f, 0, true, -0.50f);
                SpawnTownProp    (room, "Shop4_Hammer",      "shop_smith_hammer_lg",   new Vector2(rx - 0.40f,  1.48f), 0.34f, 0, true, -0.80f);
                SpawnTownProp    (room, "Shop4_IngotsSilver","shop_smith_ingots_silver",new Vector2(rx - 4.55f, 0.70f), 0.48f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop4_Anvil",       "shop_smith_anvil",       new Vector2(rx + 1.85f,  0.45f), 0.46f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop4_Bucket",      "shop_smith_bucket",      new Vector2(rx + 3.70f, -0.20f), 0.48f, 0, true, -0.45f);
                SpawnTownProp    (room, "Shop4_Tongs",       "shop_smith_tongs",       new Vector2(rx + 4.45f, -1.35f), 0.34f, 0, true, -0.30f);
                SpawnProp        (room, "Shop4_Dummy2",      "dummy_2",                new Vector2(rx - 4.65f, -1.95f), 2.20f, 0, true, -0.60f);
                SpawnProp        (room, "Shop4_SwordRack",   "rack_swords",            new Vector2(rx + 4.55f, -2.45f), 2.20f, 0, true, -0.60f);
                SpawnTownProp    (room, "Shop4_Stool",       "shop_stool_wood",        new Vector2(rx - 3.10f, -2.30f), 1.20f, 0, true, -0.30f);
                SpawnTownProp    (npcGroup, "ShopNPC_4",     "npc_blacksmith_down_0",  new Vector2(rx - 0.40f,  2.35f), 1.74f, 0, true, -0.55f);
            }
            else if (s == 5)
            {
                SpawnGlowProp(room, "House5_Fireplace", "lux_fireplace",       new Vector2(rx,          2.85f), 2.40f, new Vector3(0f,-0.22f,0f), new Color(1f, 0.62f, 0.24f, 0.45f));
                SpawnProp    (room, "House5_Wardrobe",  "lux_wardrobe",        new Vector2(rx - 4.75f,  2.65f), 2.45f, 0, true, -0.95f);
                SpawnProp    (room, "House5_Bed",       "lux_bed_single_a",    new Vector2(rx + 4.65f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnProp    (room, "House5_Banquet",   "table_banquet_chairs",new Vector2(rx - 3.30f, -0.80f), 3.35f, 0, true, -0.95f);
                SpawnProp    (room, "House5_Sofa",      "lux_sofa_chaise",     new Vector2(rx + 3.55f, -1.35f), 2.45f, 0, true, -0.75f);
                SpawnProp    (room, "House5_Plant",     "lux_plant_1",         new Vector2(rx - 5.15f, -2.45f), 2.15f, 0, true, -0.65f);
                SpawnProp    (room, "House5_Clock",     "lux_clock",           new Vector2(rx - 2.30f,  2.85f), 2.25f, 0, true, -0.95f);
                SpawnTownProp(npcGroup, "ShopNPC_5",    "npc_noble_man_down_0", new Vector2(rx + 1.85f,  1.25f), 1.65f, 0, true, -0.55f);
                SpawnTownProp(npcGroup, "ShopNPC_5b",   "npc_noble_woman_down_0", new Vector2(rx - 1.65f, 1.05f), 1.60f, 0, true, -0.55f);
            }
            else if (s == 6)
            {
                SpawnProp    (room, "House6_Bed",       "lux_bed_single_b",    new Vector2(rx - 4.60f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnProp    (room, "House6_Study",     "lux_desk_study",      new Vector2(rx + 4.15f,  2.45f), 2.45f, 0, true, -0.90f);
                SpawnProp    (room, "House6_Book1",     "book_pedestal_1",     new Vector2(rx - 1.95f,  2.75f), 2.25f, 0, true, -0.60f);
                SpawnProp    (room, "House6_Book2",     "book_pedestal_2",     new Vector2(rx + 1.95f,  2.75f), 2.25f, 0, true, -0.60f);
                SpawnProp    (room, "House6_TeaChairs", "lux_tea_chairs",      new Vector2(rx - 3.30f, -1.35f), 2.45f, 0, true, -0.70f);
                SpawnProp    (room, "House6_Chest",     "lux_chest_purple",    new Vector2(rx + 4.65f, -1.95f), 2.25f, 0, true, -0.55f);
                SpawnProp    (room, "House6_Clock",     "lux_clock",           new Vector2(rx,          2.90f), 2.25f, 0, true, -0.95f);
                SpawnTownProp(npcGroup, "ShopNPC_6",    "npc_scholar_down_0",  new Vector2(rx + 0.90f,  1.05f), 1.65f, 0, true, -0.55f);
            }
            else
            {
                SpawnProp    (room, "House7_Candel",    "candelabra",          new Vector2(rx,          2.85f), 2.65f, 0, true, -0.65f);
                SpawnProp    (room, "House7_Book1",     "book_pedestal_1",     new Vector2(rx - 1.95f,  2.55f), 2.25f, 0, true, -0.60f);
                SpawnProp    (room, "House7_Book2",     "book_pedestal_2",     new Vector2(rx + 1.95f,  2.55f), 2.25f, 0, true, -0.60f);
                SpawnProp    (room, "House7_Bed",       "lux_bed_single_b",    new Vector2(rx + 4.65f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnProp    (room, "House7_Vanity",    "lux_vanity",          new Vector2(rx - 4.45f,  2.65f), 2.35f, 0, true, -0.95f);
                SpawnProp    (room, "House7_BenchW",    "lux_bench_marble",    new Vector2(rx - 3.45f, -1.45f), 2.45f, 0, true, -0.45f);
                SpawnProp    (room, "House7_BenchE",    "lux_bench_marble",    new Vector2(rx + 3.45f, -1.45f), 2.45f, 0, true, -0.45f);
                SpawnProp    (room, "House7_PlantL",    "lux_plant_2",         new Vector2(rx - 5.15f,  0.40f), 2.15f, 0, true, -0.65f);
                SpawnProp    (room, "House7_PlantR",    "lux_plant_1",         new Vector2(rx + 5.15f,  0.40f), 2.15f, 0, true, -0.65f);
                SpawnTownProp(npcGroup, "ShopNPC_7",    "npc_cleric_down_0",   new Vector2(rx,        1.35f), 1.60f, 0, true, -0.55f);
            }
        }

        return rootGo;
    }

    private static GameObject BuildArea5DiningRoom()
    {
        var rootGo = new GameObject("Area5_RuangMakan");
        Transform root = rootGo.transform;

        CreateChildSprite(root, "DiningDarkBackdrop", "solid_white_4x4", new Vector3(0f, 0.5f, 5f), new Vector3(68f, 38f, 1f), -500, new Color(0.035f, 0.018f, 0.06f, 1f));
        CreateChildSprite(root, "DiningWallFrame", "solid_white_4x4", new Vector3(0f, 0.45f, 0f), new Vector3(19.6f, 10.8f, 1f), -450, new Color(0.14f, 0.10f, 0.16f, 1f));

        float[] dinFloorYs = { -3.65f, -1.25f, 1.15f, 3.55f };
        for (int ix = 0; ix < 8; ix++)
        {
            float fx = -8.35f + ix * 2.35f;
            for (int iy = 0; iy < dinFloorYs.Length; iy++)
                SpawnProp(root, $"DiningFloor_{ix}_{iy}", "lux_parquet", new Vector2(fx, dinFloorYs[iy]), 3.20f, -420, false);
        }

        SpawnProp(root, "Dining_OrnateRug", "lux_rug_ornate", new Vector2(0.0f, 0.05f), 6.80f, -355, false);
        float[] runnerXs = { 3.50f, 5.65f, 7.35f };
        for (int rx = 0; rx < runnerXs.Length; rx++)
            SpawnProp(root, "Dining_EastRunner_" + rx, "lux_carpet_h", new Vector2(runnerXs[rx], -0.25f), 3.15f, -365, false);

        for (int wx = -3; wx <= 3; wx++)
        {
            float px = wx * 2.65f;
            string wk = (wx == -1 || wx == 1) ? "lux_wall_win_curtain"
                      : ((wx == -3 || wx == 3) ? "lux_wall_sconce" : "lux_wall_plain");
            SpawnProp(root, "DiningWall_N_" + wx, wk, new Vector2(px, 4.95f), 3.30f, -310, false);
        }
        float[] sideWallYs = { -3.55f, -1.75f, 1.45f, 3.05f };
        for (int wi = 0; wi < sideWallYs.Length; wi++)
        {
            SpawnProp(root, "DiningSideWall_W_" + wi, "lux_divider_wall_v", new Vector2(-9.65f, sideWallYs[wi]), 3.25f, -245, false);
            SpawnProp(root, "DiningSideWall_E_" + wi, "lux_divider_wall_v", new Vector2( 9.45f, sideWallYs[wi]), 3.25f, -245, false);
        }
        SpawnProp(root, "DiningSideWall_W_Mid", "lux_divider_wall_v", new Vector2(-9.65f, -0.15f), 3.25f, -245, false);
        for (int sx = -3; sx <= 3; sx++)
            SpawnProp(root, "DiningSouthRail_" + sx, "lux_balustrade", new Vector2(sx * 2.75f, -4.75f), 3.15f, 190, false);

        SpawnGlowProp(root, "Dining_Fireplace", "lux_fireplace", new Vector2(-5.45f, 4.35f), 2.85f, new Vector3(0f, -0.25f, 0f), new Color(1.0f, 0.62f, 0.25f, 0.55f), false, -260);
        SpawnProp(root, "Dining_FamilyPortrait", "lux_portrait", new Vector2(0.0f, 5.15f), 1.18f, -245, false);
        SpawnProp(root, "Dining_Sideboard", "table_purple_cloth", new Vector2(5.15f, 3.05f), 3.10f, 0, true, -0.75f);
        SpawnProp(root, "Dining_Wardrobe", "lux_wardrobe", new Vector2(8.05f, 3.85f), 2.55f, 0, true, -1.05f);
        SpawnProp(root, "Dining_Bench_SW", "lux_bench_marble", new Vector2(-6.15f, -3.15f), 2.65f, 0, true, -0.45f);
        SpawnProp(root, "Dining_Plant_NW", "lux_plant_2", new Vector2(-8.25f, 3.15f), 2.40f, 0, true, -0.70f);
        SpawnProp(root, "Dining_Plant_SE", "lux_plant_1", new Vector2( 7.85f, -3.25f), 2.35f, 0, true, -0.70f);
        SpawnGlowProp(root, "Dining_Candelabra_W", "candelabra", new Vector2(-5.45f, 1.85f), 2.95f, new Vector3(0f, 0.30f, 0f), new Color(1.0f, 0.78f, 0.45f, 0.42f));
        SpawnGlowProp(root, "Dining_Candelabra_E", "candelabra", new Vector2( 6.85f, 1.95f), 2.95f, new Vector3(0f, 0.30f, 0f), new Color(1.0f, 0.78f, 0.45f, 0.42f));

        CreateChildSprite(root, "DiningExit_ArchDepth", "solid_white_4x4", new Vector3(8.54f, -0.20f, 0f), new Vector3(1.72f, 2.52f, 1f), -220, new Color(0.04f, 0.02f, 0.08f, 1f));
        SpawnProp(root, "DiningExit_Arch", "lux_arch_open", new Vector2(8.55f, -0.10f), 3.20f, -205, false);
        CreateWorldText(root, "DiningExit_Marker", "[ KE RUANG TAHTA ]", new Vector3(8.15f, 1.35f, 0f), 2.9f, 220);

        SpawnProp(root, "DiningTable_Royal", "table_dining_royal_bare", new Vector2(0.0f, 0.30f), 4.65f, 15, true, -0.95f);
        SpawnProp(root, "DiningChair_NW", "chair_royal_front", new Vector2(-1.00f, 1.46f), 3.55f, 2, true, -0.85f);
        SpawnProp(root, "DiningChair_NE", "chair_royal_front", new Vector2( 1.00f, 1.46f), 3.55f, 2, true, -0.85f);
        SpawnProp(root, "DiningChair_SW", "chair_royal_back",  new Vector2(-1.00f, -1.28f), 3.25f, 10, true, -0.92f);
        SpawnProp(root, "DiningChair_SE", "chair_royal_back",  new Vector2( 1.00f, -1.28f), 3.25f, 10, true, -0.92f);

        var dinNpcs = new GameObject("Dining_NPCs").transform;
        dinNpcs.SetParent(root, false);
        SpawnTownProp(dinNpcs, "NPC_Dining_Steward", "npc_town_woman_down_0", new Vector2(4.95f, 1.90f), 1.60f, 0, true, -0.55f);

        CreateBoxCol(root, "Col_DiningNorth",  new Vector2(  0.0f,  4.05f), new Vector2(21.5f, 1.8f));
        CreateBoxCol(root, "Col_DiningSouth",  new Vector2(  0.0f, -4.95f), new Vector2(21.5f, 1.6f));
        CreateBoxCol(root, "Col_DiningWest",   new Vector2(-9.95f,  0.0f),  new Vector2( 1.8f, 10.6f));
        CreateBoxCol(root, "Col_DiningEast_N", new Vector2( 9.75f,  2.75f), new Vector2( 1.8f,  4.0f));
        CreateBoxCol(root, "Col_DiningEast_S", new Vector2( 9.75f, -3.15f), new Vector2( 1.8f,  4.0f));
        return rootGo;
    }

    private static GameObject BuildYoungAether()
    {
        var go = new GameObject("YoungAether");
        go.transform.position = new Vector3(0.0f, -17.0f, 0f);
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
        go.transform.position = new Vector3(0.95f, -17.0f, 0f);
        go.transform.localScale = new Vector3(0.43f, 0.43f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadChar("elora_chibi_down_0");
        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.54f, 4, true);

        CreateChildSprite(go.transform, "Shadow", "radial_glow_48", new Vector3(0f, -1.24f, 0f), new Vector3(1.20f, 0.38f, 1f), -290, new Color(0.05f, 0.02f, 0.12f, 0.62f));
        var mk = CreateWorldText(go.transform, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
        mk.SetActive(false);
        return go;
    }

    private static GameObject BuildWaypointsAndTriggers()
    {
        var root = new GameObject("Story_Waypoints_And_Triggers");
        CreatePoint(root.transform, "Spawn_TownStart", new Vector2(0.0f, -17.0f));
        CreatePoint(root.transform, "Spot_0_MarketPlay", new Vector2(6.5f, -0.8f));
        CreatePoint(root.transform, "Spot_0b_NoblePlaza", new Vector2(0.0f, 13.2f));
        CreatePoint(root.transform, "Trigger_EnterCourtyard", new Vector2(0.0f, 17.8f));
        CreatePoint(root.transform, "Bounds_Town_SW", new Vector2(-34.2f, -20.5f));
        CreatePoint(root.transform, "Bounds_Town_NE", new Vector2( 34.2f,  18.8f));

        CreatePoint(root.transform, "Spawn_CourtyardStart", new Vector2(0.0f, -6.2f));
        CreatePoint(root.transform, "Spot_1_TrainingYard", new Vector2(-9.5f, -1.8f));
        CreatePoint(root.transform, "Spot_2_FountainPlaza", new Vector2(12.0f, -2.6f));
        CreatePoint(root.transform, "Trigger_EnterKeepGate", new Vector2(0.0f, 4.05f));
        CreatePoint(root.transform, "Spawn_InteriorArrival", new Vector2(0.0f, -12.6f));
        CreatePoint(root.transform, "Trigger_ExitToCourtyard", new Vector2(0.0f, -16.65f));
        CreatePoint(root.transform, "Spot_3_ThroneRoom", new Vector2(0.0f, 1.4f));
        CreatePoint(root.transform, "Bounds_Courtyard_SW", new Vector2(-25.2f, -7.0f));
        CreatePoint(root.transform, "Bounds_Courtyard_NE", new Vector2( 24.2f,  4.3f));
        CreatePoint(root.transform, "Bounds_Interior_SW", new Vector2(-19.2f, -16.6f));
        CreatePoint(root.transform, "Bounds_Interior_NE", new Vector2( 19.2f,  3.1f));

        CreatePoint(root.transform, "Trigger_StairUpToUpperFloor", new Vector2(14.9f, 4.55f));
        CreatePoint(root.transform, "Spawn_UpperCorridorStart",    new Vector2( 0.0f,-3.40f));
        CreatePoint(root.transform, "Trigger_StairDownToInterior", new Vector2( 0.0f,-5.50f));
        CreatePoint(root.transform, "Spawn_InteriorFromStairs",    new Vector2(14.9f, 0.35f));
        CreatePoint(root.transform, "Bounds_UpperFloor_SW",        new Vector2(-18.6f,-5.8f));
        CreatePoint(root.transform, "Bounds_UpperFloor_NE",        new Vector2( 18.6f, 8.9f));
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

    private static void CreateTileScaled(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 scale, int sortingOrder)
    {
        if (sprite == null) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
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
        Transform tr = SpawnSpriteProp(parent, name, LoadEnv(envSprite), pos, scale, fixedOrder, useYSort, footOffset);
        if (tr != null) AttachPropCollider(tr.gameObject, envSprite, scale);
        return tr;
    }

    private static Transform SpawnTownProp(Transform parent, string name, string townSprite, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        Transform tr = SpawnSpriteProp(parent, name, LoadTown(townSprite), pos, scale, fixedOrder, useYSort, footOffset);
        if (tr != null) AttachPropCollider(tr.gameObject, townSprite, scale);
        return tr;
    }

    private static void AttachPropCollider(GameObject go, string key, float scale)
    {
        if (go == null || string.IsNullOrEmpty(key)) return;
        // Skip hanya lantai, jembatan/tangga jalan, karpet, efek, dan hiasan dinding tinggi di luar jalur kaki
        if (key.StartsWith("tile_") || key.StartsWith("carpet_") || key.StartsWith("road_") || key.StartsWith("grass_") ||
            key.StartsWith("dirt_") || key.StartsWith("dec_") || key.StartsWith("solid_") || key.StartsWith("radial_") ||
            key.StartsWith("bridge") || key.StartsWith("drawbridge") || key.StartsWith("stairs") ||
            key.StartsWith("town_bridge") || key.StartsWith("town_drawbridge") ||
            key.StartsWith("banner_") || key.StartsWith("flag_") || key.StartsWith("spire_") ||
            key.StartsWith("curtain_") || key.StartsWith("stained_") || key.StartsWith("wall_shield") ||
            key.StartsWith("fort_banner") || key.StartsWith("chandelier") ||
            key.StartsWith("lux_floor_") || key.StartsWith("lux_carpet_") || key == "lux_parquet" ||
            key == "lux_rug_ornate" || key == "lux_chandelier" || key == "lux_portrait" ||
            key == "lux_wall_arch_door" || key == "lux_arch_open" || key == "lux_bed_wall_door" ||
            key.StartsWith("shop_floor_") || key.StartsWith("shop_wall_") || key.StartsWith("shop_rug_") ||
            key.StartsWith("shop_arch_") || key.StartsWith("shop_win_") || key.StartsWith("shop_door_") ||
            key.StartsWith("shop_lantern_wall_") || key == "shop_wreath" || key == "shop_bakery_jam_shelf" ||
            key.StartsWith("shop_tray_gems_") || key == "shop_bakery_pretzel" || key == "shop_bakery_cake_stand" ||
            key.StartsWith("shop_smith_hammer_") || key == "shop_smith_tongs")
            return;

        if (key == "grand_stair_straight_up" || key == "grand_stair_top_down")
        {
            var cL = go.AddComponent<BoxCollider2D>(); cL.offset = new Vector2(-0.34f, 0f); cL.size = new Vector2(0.14f, 1.10f);
            var cR = go.AddComponent<BoxCollider2D>(); cR.offset = new Vector2( 0.34f, 0f); cR.size = new Vector2(0.14f, 1.10f);
            return;
        }

        if (key == "arch_wisteria" || key == "flower_trellis_arch")
        {
            var cL = go.AddComponent<BoxCollider2D>();
            cL.offset = new Vector2(-0.39f, -0.26f);
            cL.size = new Vector2(0.16f, 0.30f);
            var cR = go.AddComponent<BoxCollider2D>();
            cR.offset = new Vector2(0.39f, -0.26f);
            cR.size = new Vector2(0.16f, 0.30f);
            return;
        }
        if (key == "castle_keep_gate" || key == "castle_gatehouse" || key == "fort_gatehouse_main" || key == "arch_stone_open")
        {
            float sx = key == "arch_stone_open" ? 0.18f : (key == "castle_keep_gate" ? 0.72f : 0.80f);
            float ox = key == "arch_stone_open" ? 0.34f : (key == "castle_keep_gate" ? 0.62f : 0.82f);
            float oy = key == "arch_stone_open" ? -0.08f : -0.25f;
            float sy = key == "arch_stone_open" ? 0.40f : 0.38f;
            var cL = go.AddComponent<BoxCollider2D>(); cL.offset = new Vector2(-ox, oy); cL.size = new Vector2(sx, sy);
            var cR = go.AddComponent<BoxCollider2D>(); cR.offset = new Vector2( ox, oy); cR.size = new Vector2(sx, sy);
            return;
        }

        Vector2 off = new Vector2(0f, -0.15f);
        Vector2 sz = Vector2.zero;

        if (key.StartsWith("npc_"))
        {
            float s = Mathf.Max(0.25f, scale);
            off = new Vector2(0f, -0.24f);
            sz = new Vector2(0.56f / s, 0.36f / s);
        }
        else if (key == "bldg_manor_city")    { off = new Vector2(0f, -0.60f); sz = new Vector2(3.85f, 1.25f); }
        else if (key == "bldg_manor_tower")   { off = new Vector2(0f, -0.78f); sz = new Vector2(4.10f, 1.38f); }
        else if (key == "bldg_bakery")        { off = new Vector2(0f, -0.68f); sz = new Vector2(3.20f, 1.32f); }
        else if (key == "bldg_armory_shop")   { off = new Vector2(0f, -0.58f); sz = new Vector2(3.15f, 1.20f); }
        else if (key == "bldg_flower_shop")   { off = new Vector2(0f, -0.82f); sz = new Vector2(4.35f, 1.40f); }
        else if (key == "bldg_pottery_shop")  { off = new Vector2(0f, -0.62f); sz = new Vector2(3.45f, 1.25f); }
        else if (key == "tree_oak_large" || key == "tree_wisteria_large") { off = new Vector2(0f, -0.50f); sz = new Vector2(0.34f, 0.24f); }
        else if (key == "fountain_noble")     { off = new Vector2(0f, -0.10f); sz = new Vector2(0.94f, 0.62f); }
        else if (key == "fountain_purple")    { off = new Vector2(0f, -0.16f); sz = new Vector2(0.98f, 0.48f); }
        else if (key == "gazebo_stone")       { off = new Vector2(0f, -0.19f); sz = new Vector2(0.74f, 0.41f); }
        else if (key == "tent_royal")         { off = new Vector2(0f, -0.13f); sz = new Vector2(0.79f, 0.39f); }
        else if (key == "carriage_royal")     { off = new Vector2(0f, -0.12f); sz = new Vector2(1.24f, 0.39f); }
        else if (key == "town_carriage_side") { off = new Vector2(0f, -0.18f); sz = new Vector2(1.76f, 0.42f); }
        else if (key == "throne_royal")       { off = new Vector2(0f, -0.28f); sz = new Vector2(0.76f, 0.36f); }
        else if (key == "alcove_dais")        { off = new Vector2(0f, -0.34f); sz = new Vector2(0.88f, 0.42f); }
        else if (key == "table_banquet_chairs") { off = new Vector2(0f, -0.14f); sz = new Vector2(0.84f, 0.34f); }
        else if (key == "table_dining_royal_bare") { off = new Vector2(0f, -0.05f); sz = new Vector2(0.84f, 0.34f); }
        else if (key == "chair_royal_front" || key == "chair_royal_back") { off = new Vector2(0f, -0.08f); sz = new Vector2(0.20f, 0.22f); }
        else if (key == "grand_stair_purple") { off = new Vector2(0f, -0.22f); sz = new Vector2(1.58f, 0.54f); }
        else if (key == "gate_ornate_lamps")  { off = new Vector2(0f, -0.10f); sz = new Vector2(1.34f, 0.38f); }
        else if (key.StartsWith("balustrade_fl_")) { off = new Vector2(0f, -0.06f); sz = new Vector2(0.64f, 0.28f); }
        else if (key == "balustrade_long")    { off = Vector2.zero; sz = new Vector2(1.06f, 0.22f); }
        else if (key == "fence_iron")         { off = new Vector2(0f, -0.08f); sz = new Vector2(1.06f, 0.30f); }
        else if (key.StartsWith("double_arch")) { off = new Vector2(0f, -0.14f); sz = new Vector2(0.95f, 0.28f); }
        else if (key == "water_moat")         { off = Vector2.zero; sz = new Vector2(1.18f, 1.02f); }
        else if (key == "fortress_wall_gargoyle") { off = new Vector2(0f, -0.24f); sz = new Vector2(2.35f, 0.48f); }
        else if (key.StartsWith("tower_purple_")) { off = new Vector2(0f, -0.34f); sz = new Vector2(0.44f, 0.40f); }
        else if (key == "town_wall_rampart")  { off = new Vector2(0f, -0.20f); sz = new Vector2(1.24f, 0.42f); }
        else if (key == "town_gatehouse")     { off = new Vector2(0f, -0.22f); sz = new Vector2(3.30f, 0.48f); }
        else if (key == "town_tower" || key.StartsWith("fort_tower_")) { off = new Vector2(0f, -0.28f); sz = new Vector2(0.52f, 0.42f); }
        else if (key == "fort_wall_side_w" || key == "fort_wall_side_e") { off = Vector2.zero; sz = new Vector2(0.80f, 0.92f); }
        else if (key.StartsWith("fort_wall_")) { off = new Vector2(0f, -0.18f); sz = new Vector2(0.98f, 0.42f); }
        else if (key.StartsWith("stall_"))    { off = new Vector2(0f, -0.26f); sz = new Vector2(1.08f, 0.48f); }
        else if (key == "bakery_oven")        { off = new Vector2(0f, -0.28f); sz = new Vector2(1.18f, 0.62f); }
        else if (key == "shop_bakery_cabinet" || key == "shop_bakery_showcase") { off = new Vector2(0f, -0.45f); sz = new Vector2(1.85f, 0.85f); }
        else if (key == "shop_bakery_oven_brick") { off = new Vector2(0f, -0.55f); sz = new Vector2(1.65f, 0.90f); }
        else if (key == "shop_bakery_dough" || key == "shop_ribbon_desk" || key == "shop_craft_desk" || key == "shop_flower_tier_a" || key == "shop_flower_tier_b")
        { off = new Vector2(0f, -0.35f); sz = new Vector2(1.65f, 0.75f); }
        else if (key == "shop_bakery_rack_trays" || key == "shop_ribbon_rack_lg" || key == "shop_ribbon_rack_sm" || key == "shop_gift_pile")
        { off = new Vector2(0f, -0.35f); sz = new Vector2(1.05f, 0.65f); }
        else if (key == "shop_smith_forge")   { off = new Vector2(0f, -0.95f); sz = new Vector2(2.35f, 1.35f); }
        else if (key == "shop_smith_anvil")   { off = new Vector2(0f, -0.70f); sz = new Vector2(2.10f, 1.20f); }
        else if (key == "shop_smith_bucket" || key.StartsWith("shop_smith_ingots_")) { off = new Vector2(0f, -0.45f); sz = new Vector2(1.50f, 0.90f); }
        else if (key == "shop_table_wood" || key == "shop_shelf_open" || key.StartsWith("shop_cabinet_")) { off = new Vector2(0f, -0.25f); sz = new Vector2(1.05f, 0.55f); }
        else if (key.StartsWith("shop_"))     { off = new Vector2(0f, -0.22f); sz = new Vector2(0.75f, 0.45f); }
        else if (key.StartsWith("bakery_") || key.StartsWith("armory_") || key.StartsWith("pottery_") ||
                 key.StartsWith("jewel_") || key.StartsWith("table_") || key == "flower_cart")
        { off = new Vector2(0f, -0.15f); sz = new Vector2(0.92f, 0.42f); }
        else if (key.StartsWith("town_cart_") || key == "cart_wood") { off = new Vector2(0f, -0.12f); sz = new Vector2(0.86f, 0.44f); }
        else if (key == "town_well_roof" || key == "well_stone" || key == "sundial") { off = new Vector2(0f, -0.20f); sz = new Vector2(0.56f, 0.36f); }
        else if (key.StartsWith("fort_stair_")) { off = new Vector2(0f, -0.20f); sz = new Vector2(0.84f, 0.50f); }
        else if (key.StartsWith("town_barrels") || key.StartsWith("town_crates") || key == "barrels" || key == "crates" || key == "chest_gold" || key == "fort_crates" || key == "fort_barrels")
        { off = new Vector2(0f, -0.14f); sz = new Vector2(0.66f, 0.40f); }
        else if (key == "town_notice_board" || key == "notice_board" || key.StartsWith("sign_")) { off = new Vector2(0f, -0.20f); sz = new Vector2(0.54f, 0.28f); }
        else if (key.StartsWith("bench_")) { off = new Vector2(0f, -0.10f); sz = new Vector2(key == "bench_purple_town" ? 0.86f : 0.48f, 0.22f); }
        else if (key == "fence_noble" || key.StartsWith("hedge_") || key.StartsWith("bush_") ||
                 key == "flower_wood_box" || key.StartsWith("flower_patch") || key == "flower_bed_long" || key == "flower_bed_sm_1")
        { off = new Vector2(0f, -0.12f); sz = new Vector2(key == "flower_bed_long" ? 1.28f : 0.72f, 0.32f); }
        else if (key == "statue_king" || key == "statue_knight") { off = new Vector2(0f, -0.26f); sz = new Vector2(0.48f, 0.33f); }
        else if (key == "statue_griffin" || key == "statue_lion") { off = new Vector2(0f, -0.21f); sz = new Vector2(0.52f, 0.32f); }
        else if (key.StartsWith("statue_") || key.StartsWith("topiary_") || key.StartsWith("armor_guard_") || key.StartsWith("pillar_"))
        { off = new Vector2(0f, -0.26f); sz = new Vector2(0.40f, 0.28f); }
        else if (key.Contains("lamp") || key.StartsWith("brazier_") || key.StartsWith("fort_brazier_") || key.StartsWith("fort_lantern_") || key == "candelabra" || key.StartsWith("tree_potted") || key.StartsWith("pot_flower_"))
        { off = new Vector2(0f, -0.24f); sz = new Vector2(0.24f, 0.22f); }
        else if (key.StartsWith("dummy_") || key.StartsWith("fort_dummy_") || key.StartsWith("target_") || key.StartsWith("rack_") || key.StartsWith("fort_rack_") || key.StartsWith("book_pedestal") || key.StartsWith("plant_"))
        { off = new Vector2(0f, -0.18f); sz = new Vector2(0.40f, 0.26f); }
        else if (key == "lux_balustrade") { off = Vector2.zero; sz = new Vector2(0.84f, 0.24f); }
        else if (key == "lux_bench_marble") { off = new Vector2(0f, -0.06f); sz = new Vector2(0.72f, 0.20f); }
        else if (key == "lux_sofa_chaise")  { off = new Vector2(0f, -0.10f); sz = new Vector2(0.80f, 0.34f); }
        else if (key == "lux_desk_study")   { off = new Vector2(0f, -0.16f); sz = new Vector2(0.92f, 0.44f); }
        else if (key == "lux_tea_chairs")   { off = new Vector2(0f, -0.12f); sz = new Vector2(1.10f, 0.40f); }
        else if (key.StartsWith("lux_bed_single") || key == "lux_bed_grand") { off = new Vector2(0f, -0.22f); sz = new Vector2(0.68f, 0.48f); }
        else if (key == "lux_fireplace" || key == "lux_vanity" || key == "lux_wardrobe" || key == "lux_washbasin") { off = new Vector2(0f, -0.24f); sz = new Vector2(0.64f, 0.38f); }
        else if (key == "lux_screen" || key == "lux_chest_purple" || key.StartsWith("lux_nightstand_")) { off = new Vector2(0f, -0.14f); sz = new Vector2(0.50f, 0.32f); }
        else if (key == "lux_knight_gold" || key == "lux_pillar_gold" || key == "lux_clock" || key == "lux_brazier" || key.StartsWith("lux_plant_")) { off = new Vector2(0f, -0.26f); sz = new Vector2(0.32f, 0.26f); }

        if (sz.x > 0f && sz.y > 0f)
        {
            var bc = go.AddComponent<BoxCollider2D>();
            bc.offset = off;
            bc.size = sz;
        }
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

    private static void SpawnGlowProp(Transform parent, string name, string envSprite, Vector2 pos, float scale, Vector3 haloOffset, Color haloColor, bool ySort = true, int order = 0)
    {
        Transform tr = SpawnProp(parent, name, envSprite, pos, scale, order, ySort, -0.95f);
        if (tr == null) return;
        CreateChildSprite(tr, "PropHalo", "radial_glow_48", haloOffset, new Vector3(1.55f, 1.55f, 1f), -220, haloColor);
    }

    private static void SpawnTownGlowProp(Transform parent, string name, string townSprite, Vector2 pos, float scale, Vector3 haloOffset, Color haloColor, int order = 0, bool ySort = true)
    {
        Transform tr = SpawnTownProp(parent, name, townSprite, pos, scale, order, ySort, -0.95f);
        if (tr == null) return;
        int haloOrd = !ySort ? (order - 1) : -220;
        CreateChildSprite(tr, "PropHalo", "radial_glow_48", haloOffset, new Vector3(1.55f, 1.55f, 1f), haloOrd, haloColor);
    }

    private static GameObject CreateWorldText(Transform parent, string name, string label, Vector3 localPos, float fontSize, int sortingOrder)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tmp = go.GetComponent<TextMeshPro>();
        TMP_FontAsset rpgFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                             ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (rpgFont != null) tmp.font = rpgFont;
        tmp.text = StoryDialogueUI.SanitizeRpgText(label);
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.86f, 0.56f, 1f);
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(20, 16, 14, 255);
        go.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
        return go;
    }
}
