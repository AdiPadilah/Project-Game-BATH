using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PickMeUp;

public static class PickMeUpSceneBuilder
{
    [MenuItem("Tools/Pick Me Up/Rebuild Townia (Hub_Island) Scene")]
    public static void RebuildTowniaScene()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Hub_Island.unity", OpenSceneMode.Single);
        var oldRoot = GameObject.Find("Townia_Root");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        var root = new GameObject("Townia_Root").transform;

        // 1. Hexagonal Master Void (luas menutupi kamera Overview 90x!)
        var hexParent = new GameObject("Townia_HexVoid").transform;
        hexParent.SetParent(root, false);
        Sprite hexSpr = Resources.Load<Sprite>("Hub/Env/townia_hex_void");
        if (hexSpr != null)
        {
            float tileW = hexSpr.bounds.size.x * 4.58f;
            float tileH = hexSpr.bounds.size.y * 4.58f;
            for (int gx = -3; gx <= 3; gx++)
                for (int gy = -2; gy <= 2; gy++)
                    SpawnSprite(hexParent, $"HexTile_{gx}_{gy}", "Hub/Env/townia_hex_void", new Vector3(gx * tileW, 8.0f + gy * tileH, 0f), 4.60f, -9500);
        }
        SpawnSpriteScaled(hexParent, "Void_CyanHalo", "Story/Childhood/Env/radial_glow_48", new Vector3(0f, 8.0f, 0f), new Vector3(260f, 260f, 1f), -9200, 0f, new Color(0.14f, 0.85f, 0.88f, 0.25f));

        // 2. Island Rock Core Foundation
        var baseParent = new GameObject("Townia_IslandBase").transform;
        baseParent.SetParent(root, false);
        SpawnSprite(baseParent, "Cliff_Island_Foundation", "Hub/Env/TowniaV3/townia_v3_cliff_base", Vector3.zero, 1.0f, -8500);

        // 3. Five Modular Compounds (separated Floor+BackWall & Foreground Parapets in 5 exclusive depth bands)
        var compParent = new GameObject("Townia_Compounds").transform;
        compParent.SetParent(root, false);

        var c5 = CreateChild(compParent, "Compound_5_NorthSummit", new Vector3(24.0f, 59.5f, 0f));
        SpawnSpriteScaled(c5, "Back_SummitFloorAndWalls", "Hub/Env/TowniaV3/townia_v3_arena_summit_tall_back", Vector3.zero, new Vector3(2.06f, 1.32f, 1f), -8200);
        SpawnSprite(c5, "Props_SummitTrees",        "Hub/Env/TowniaKit/kit_tree_solo",        new Vector3(  0.0f, 10.6f, 0f), 0.36f, -7965);
        SpawnSprite(c5, "Props_SummitManor_NNW",    "Hub/Env/TowniaKit/kit_summit_manor_nnw", new Vector3( -4.8f,  9.8f, 0f), 0.44f, -7955);
        SpawnSprite(c5, "Props_SummitManor_NNE",    "Hub/Env/TowniaKit/kit_summit_manor_nne", new Vector3(  5.2f,  9.8f, 0f), 0.44f, -7955);
        SpawnSprite(c5, "Props_SummitManor_NW",     "Hub/Env/TowniaKit/kit_summit_manor_nw",  new Vector3(-13.5f,  7.6f, 0f), 0.42f, -7930);
        SpawnSprite(c5, "Props_SummitManor_NE",     "Hub/Env/TowniaKit/kit_summit_manor_ne",  new Vector3( 14.2f,  7.6f, 0f), 0.42f, -7930);
        SpawnSprite(c5, "Props_SummitManor_W",      "Hub/Env/TowniaKit/kit_summit_manor_w",   new Vector3(-19.2f,  3.6f, 0f), 0.42f, -7890);
        SpawnSprite(c5, "Props_SummitHall_SE",      "Hub/Env/TowniaKit/kit_summit_hall_se",   new Vector3( 16.2f,  1.5f, 0f), 0.42f, -7870);
        SpawnSprite(c5, "Props_SummitHall_SW",      "Hub/Env/TowniaKit/kit_summit_hall_sw",   new Vector3(-13.5f,  0.0f, 0f), 0.42f, -7850);
        SpawnSpriteScaled(c5, "Front_Parapet",      "Hub/Env/TowniaV3/townia_v3_arena_summit_tall_front", Vector3.zero, new Vector3(2.06f, 1.32f, 1f), -7000);

        var c3 = CreateChild(compParent, "Compound_3_WestUpper", new Vector3(-30.0f, 41.2f, 0f));
        SpawnSpriteScaled(c3, "Back_ArenaFloorAndWalls", "Hub/Env/TowniaV3/townia_v3_arena_east_back", Vector3.zero, new Vector3(1.92f, 1.34f, 1f), -7350);
        SpawnSprite(c3, "Props_UpperWestForest",   "Hub/Env/TowniaKit/kit_westup_forest",        new Vector3( -1.5f,  7.2f, 0f), 0.78f, -7320);
        SpawnSprite(c3, "Props_UpperWestCottages", "Hub/Env/TowniaKit/kit_westup_village_curve", new Vector3( 12.2f,  4.5f, 0f), 0.42f, -7280);
        SpawnSprite(c3, "Props_UpperWestHouse",    "Hub/Env/TowniaKit/kit_westup_stone_house",   new Vector3( 10.5f,  1.5f, 0f), 0.34f, -7250);
        SpawnSprite(c3, "Props_UpperWestBushA",    "Hub/Env/TowniaKit/kit_westup_bush_a",        new Vector3(  7.8f,  5.8f, 0f), 0.40f, -7260);
        SpawnSprite(c3, "Props_UpperWestRotunda",  "Hub/Env/TowniaKit/kit_westup_rotunda",       new Vector3(-13.5f,  1.5f, 0f), 0.48f, -7220);
        SpawnSpriteScaled(c3, "Front_Parapet",     "Hub/Env/TowniaV3/townia_v3_arena_east_front", Vector3.zero, new Vector3(1.92f, 1.34f, 1f), -7150);

        var c4 = CreateChild(compParent, "Compound_4_EastTerrace", new Vector3(27.5f, 23.0f, 0f));
        SpawnSprite(c4, "Back_ArenaFloorAndWalls", "Hub/Env/TowniaV3/townia_v3_courtyard_grand_back",  Vector3.zero, 1.00f, -6400);
        SpawnSprite(c4, "Props_EastNW_H1",         "Hub/Env/TowniaKit/kit_house_02",        new Vector3( -6.2f,   8.8f, 0f), 0.34f, -6160);
        SpawnSprite(c4, "Props_EastNW_H2",         "Hub/Env/TowniaKit/kit_house_05",        new Vector3( -3.4f,   9.6f, 0f), 0.34f, -6150);
        SpawnSprite(c4, "Props_EastNW_H3",         "Hub/Env/TowniaKit/kit_house_07",        new Vector3( -0.6f,  10.3f, 0f), 0.34f, -6140);
        SpawnSprite(c4, "Props_EastNW_H4",         "Hub/Env/TowniaKit/kit_house_03",        new Vector3(  2.0f,  10.6f, 0f), 0.34f, -6130);
        SpawnSprite(c4, "Props_EastNE_H1",         "Hub/Env/TowniaKit/kit_house_09",        new Vector3( 11.0f,   9.8f, 0f), 0.34f, -6120);
        SpawnSprite(c4, "Props_EastNE_H2",         "Hub/Env/TowniaKit/kit_house_06",        new Vector3( 14.2f,   8.4f, 0f), 0.34f, -6100);
        SpawnSprite(c4, "Props_EastNE_H3",         "Hub/Env/TowniaKit/kit_house_10",        new Vector3( 17.2f,   6.8f, 0f), 0.34f, -6080);
        SpawnSprite(c4, "Props_EastSquareKeep",    "Hub/Env/TowniaKit/kit_east_guardhouse", new Vector3( -5.5f,   2.2f, 0f), 0.42f, -5760);
        SpawnSprite(c4, "Front_Parapet",           "Hub/Env/TowniaV3/townia_v3_courtyard_grand_front", Vector3.zero, 1.00f, -5200);

        var c2 = CreateChild(compParent, "Compound_2_WestLower", new Vector3(-30.5f, 21.0f, 0f));
        SpawnSpriteScaled(c2, "Back_CourtyardFloorAndWalls", "Hub/Env/TowniaV3/townia_v3_arena_summit_back",  Vector3.zero, new Vector3(1.86f, 1.54f, 1f), -4900);
        SpawnSprite(c2, "Props_WestLow_TallTower",  "Hub/Env/TowniaKit/kit_westlow_tall_tower",  new Vector3( -9.8f,  5.8f, 0f), 0.38f, -4750);
        SpawnSprite(c2, "Props_WestLow_SquareKeep", "Hub/Env/TowniaKit/kit_westlow_square_keep", new Vector3(-13.0f,  4.2f, 0f), 0.42f, -4680);
        SpawnSprite(c2, "Props_WestLow_Chapel",     "Hub/Env/TowniaKit/kit_westlow_chapel",      new Vector3( 10.2f,  5.2f, 0f), 0.42f, -4680);
        SpawnSprite(c2, "Props_WestLow_Cottage",    "Hub/Env/TowniaKit/kit_westlow_cottage",     new Vector3(-14.2f,  6.2f, 0f), 0.38f, -4755);
        SpawnSpriteScaled(c2, "Front_Parapet",               "Hub/Env/TowniaV3/townia_v3_arena_summit_front", Vector3.zero, new Vector3(1.86f, 1.54f, 1f), -3800);

        var c1 = CreateChild(compParent, "Compound_1_MainPlaza", Vector3.zero);
        SpawnSprite(c1, "Back_PlazaFloorAndWalls", "Hub/Env/TowniaV3/townia_v3_main_plaza_back",   Vector3.zero, 1.0f, -4350);
        SpawnSprite(c1, "Forest_NorthWestGrove",   "Hub/Env/TowniaKit/kit_tree_diag",              new Vector3( -9.0f,  -2.5f, 0f), 0.56f, -4250);
        SpawnSprite(c1, "Forest_EastGarden",       "Hub/Env/TowniaKit/kit_tree_curve_r",           new Vector3( 26.5f, -16.2f, 0f), 0.85f, -4250);
        SpawnSprite(c1, "Prop_NW_OvalPavilion",    "Hub/Env/TowniaKit/kit_main_oval_pavilion",     new Vector3(-16.5f,  -8.8f, 0f), 0.64f, TowniaSort(-16.5f, -12.5f));
        SpawnSprite(c1, "Prop_East_Colonnade",     "Hub/Env/TowniaKit/kit_east_colonnade_arc",     new Vector3( 19.5f, -18.2f, 0f), 0.44f, TowniaSort( 19.5f, -21.5f));
        SpawnSprite(c1, "Prop_Hall_MainMid",       "Hub/Env/TowniaKit/kit_plaza_hall_west",        new Vector3(-31.2f, -23.6f, 0f), 0.58f, TowniaSort(-31.2f, -27.0f));
        SpawnSprite(c1, "Prop_Hall_MainSW",        "Hub/Env/TowniaKit/kit_plaza_hall_sw",          new Vector3(-25.8f, -40.2f, 0f), 0.60f, TowniaSort(-25.8f, -44.0f));
        SpawnSprite(c1, "Prop_Hall_MainSE",        "Hub/Env/TowniaKit/kit_plaza_hall_se",          new Vector3(  9.5f, -37.5f, 0f), 0.60f, TowniaSort(  9.5f, -41.5f));
        SpawnSprite(c1, "House_MainW_1",  "Hub/Env/TowniaKit/kit_house_06", new Vector3(-46.5f, -18.8f, 0f), 0.40f, TowniaSort(-46.5f, -21.0f));
        SpawnSprite(c1, "House_MainW_2",  "Hub/Env/TowniaKit/kit_house_09", new Vector3(-47.2f, -22.5f, 0f), 0.40f, TowniaSort(-47.2f, -24.8f));
        SpawnSprite(c1, "House_MainW_3",  "Hub/Env/TowniaKit/kit_house_02", new Vector3(-47.5f, -27.2f, 0f), 0.40f, TowniaSort(-47.5f, -29.5f));
        SpawnSprite(c1, "House_MainW_4",  "Hub/Env/TowniaKit/kit_house_07", new Vector3(-45.5f, -32.0f, 0f), 0.40f, TowniaSort(-45.5f, -34.2f));
        SpawnSprite(c1, "House_MainW_5",  "Hub/Env/TowniaKit/kit_house_11", new Vector3(-42.2f, -36.6f, 0f), 0.40f, TowniaSort(-42.2f, -38.8f));
        SpawnSprite(c1, "House_MainS_1",  "Hub/Env/TowniaKit/kit_house_01", new Vector3(-35.2f, -42.2f, 0f), 0.40f, TowniaSort(-35.2f, -44.2f));
        SpawnSprite(c1, "House_MainS_2",  "Hub/Env/TowniaKit/kit_house_03", new Vector3(-28.8f, -44.8f, 0f), 0.40f, TowniaSort(-28.8f, -46.8f));
        SpawnSprite(c1, "House_MainS_3",  "Hub/Env/TowniaKit/kit_house_08", new Vector3(-22.2f, -46.2f, 0f), 0.40f, TowniaSort(-22.2f, -48.2f));
        SpawnSprite(c1, "House_MainS_4",  "Hub/Env/TowniaKit/kit_house_10", new Vector3(-15.5f, -47.0f, 0f), 0.40f, TowniaSort(-15.5f, -49.0f));
        SpawnSprite(c1, "House_MainS_5",  "Hub/Env/TowniaKit/kit_house_04", new Vector3( -8.8f, -47.2f, 0f), 0.40f, TowniaSort( -8.8f, -49.2f));
        SpawnSprite(c1, "House_MainS_6",  "Hub/Env/TowniaKit/kit_house_12", new Vector3( -2.0f, -47.0f, 0f), 0.40f, TowniaSort( -2.0f, -49.0f));
        SpawnSprite(c1, "House_MainS_7",  "Hub/Env/TowniaKit/kit_house_02", new Vector3(  4.8f, -46.2f, 0f), 0.40f, TowniaSort(  4.8f, -48.2f));
        SpawnSprite(c1, "House_MainS_8",  "Hub/Env/TowniaKit/kit_house_07", new Vector3( 11.4f, -44.8f, 0f), 0.40f, TowniaSort( 11.4f, -46.8f));
        SpawnSprite(c1, "House_MainSE_1", "Hub/Env/TowniaKit/kit_house_05", new Vector3( 17.2f, -43.0f, 0f), 0.41f, TowniaSort( 17.2f, -45.0f));
        SpawnSprite(c1, "House_MainSE_2", "Hub/Env/TowniaKit/kit_house_03", new Vector3( 22.6f, -40.6f, 0f), 0.41f, TowniaSort( 22.6f, -42.6f));
        SpawnSprite(c1, "House_MainSE_3", "Hub/Env/TowniaKit/kit_house_09", new Vector3( 27.8f, -37.8f, 0f), 0.41f, TowniaSort( 27.8f, -39.8f));
        SpawnSprite(c1, "House_MainSE_4", "Hub/Env/TowniaKit/kit_house_06", new Vector3( 31.8f, -34.2f, 0f), 0.41f, TowniaSort( 31.8f, -36.2f));
        SpawnSprite(c1, "House_MainSE_5", "Hub/Env/TowniaKit/kit_house_11", new Vector3( 35.0f, -30.5f, 0f), 0.41f, TowniaSort( 35.0f, -32.5f));
        SpawnSprite(c1, "Front_Parapet",           "Hub/Env/TowniaV3/townia_v3_main_plaza_front", Vector3.zero, 1.0f, -200);

        // 4. Inter-District Bridges & Stone Staircases
        var bridgeParent = new GameObject("Townia_Bridges").transform;
        bridgeParent.SetParent(root, false);
        SpawnSpriteScaled(bridgeParent, "Stair_MainToWest",    "Hub/Env/TowniaV3/townia_v3_staircase_stone", new Vector3(-42.0f,  4.2f, 0f), new Vector3(0.70f, 0.80f, 1f), -4020);
        SpawnSpriteScaled(bridgeParent, "Stair_MainToEast",    "Hub/Env/TowniaV3/townia_v3_staircase_stone", new Vector3( 11.8f,  2.8f, 0f), new Vector3(0.72f, 0.78f, 1f), -4020);
        SpawnSpriteScaled(bridgeParent, "Bridge_WestToSummit", "Hub/Env/TowniaV3/townia_v3_bridge_viaduct",  new Vector3(  0.6f, 43.2f, 0f), new Vector3(1.02f, 1.16f, 1f), -7100);

        // 5. Modular Facility & Build Slots (10 Interactive Nodes)
        var slotsParent = new GameObject("Townia_Slots").transform;
        slotsParent.SetParent(root, false);

        var defState = PickMeUpSaveManager.CreateDefaultState();
        Sprite glowSpr = Resources.Load<Sprite>("Story/Childhood/Env/radial_glow_48");
        foreach (var sd in defState.slots)
        {
            string sName = $"Slot_{sd.slotId}_{sd.building}";
            var sg = new GameObject(sName);
            sg.transform.SetParent(slotsParent, false);
            sg.transform.position = new Vector3(sd.posX, sd.posY, 0f);

            string sprPath = PickMeUpCatalog.GetBuildingSpritePath(sd.building, sd.level, sd.plotLevel);
            Sprite spr = Resources.Load<Sprite>(sprPath);
            float sc = GetScaleForBuilding(sd.building);
            float halfH = spr != null ? spr.bounds.extents.y * sc : 0.4f;
            int sortO = TowniaSort(sd.posX, sd.posY);
            SpawnSprite(sg.transform, "BuildingSprite", sprPath, new Vector3(0f, halfH, 0f), sc, sortO);
            var col = sg.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            if (spr != null)
            {
                Vector2 sz = spr.bounds.size * sc;
                col.size = new Vector2(Mathf.Max(3.2f, sz.x * 0.76f), Mathf.Max(2.4f, sz.y * 0.72f));
                col.offset = new Vector2(0f, halfH * 0.85f);
            }
            else
            {
                col.size = new Vector2(4.5f, 3.2f);
                col.offset = new Vector2(0f, 1.2f);
            }

            var hl = new GameObject("SlotHighlightRing");
            hl.transform.SetParent(sg.transform, false);
            hl.transform.localPosition = new Vector3(0f, Mathf.Min(2.4f, halfH * 0.45f), 0f);
            hl.transform.localScale = new Vector3(8.5f, 4.4f, 1f);
            var hsr = hl.AddComponent<SpriteRenderer>();
            hsr.sprite = glowSpr;
            hsr.color = new Color(1f, 0.85f, 0.35f, 0f);
            hsr.sortingOrder = sortO - 12;
        }

        // 6. Larger Readable Heroes for Diorama Visibility
        var heroesParent = new GameObject("Townia_Heroes").transform;
        heroesParent.SetParent(root, false);
        SpawnSprite(heroesParent, "Hero_Aether", "Hub/Heroes/hero_aether_down_0", new Vector3(-6.0f, -20.5f, 0f), 1.00f, TowniaSort(-6.0f, -20.5f) + 5);
        SpawnSprite(heroesParent, "TowniaHero_Garin", "Story/Childhood/Town/npc_guard_spear_down_0", new Vector3(4.5f, -19.5f, 0f), 2.25f, TowniaSort(4.5f, -19.5f) + 5);

        // 7. Physical Scene Colliders for Editor Inspection & Runtime Raycasting
        BuildSceneColliderObjects(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[PickMeUpSceneBuilder] Hub_Island.unity rebuilt with Townia V3 grand tiered fortress.");
    }

    private static Transform CreateChild(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    private static void SpawnSprite(Transform parent, string name, string resPath, Vector3 localPos, float scale, int sortOrder)
    {
        SpawnSpriteScaled(parent, name, resPath, localPos, new Vector3(scale, scale, 1f), sortOrder);
    }

    private static void SpawnSpriteScaled(Transform parent, string name, string resPath, Vector3 localPos, Vector3 scale, int sortOrder, float zAngle = 0f, Color? tint = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (Mathf.Abs(zAngle) > 0.01f) go.transform.localEulerAngles = new Vector3(0f, 0f, zAngle);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>(resPath);
        if (tint.HasValue) sr.color = tint.Value;
        sr.sortingOrder = sortOrder;
    }

    private static int TowniaSort(float x, float y)
    {
        if (y < -4.2f || (y < 0.8f && x >= -16f && x <= 14f))
            return -2500 + Mathf.RoundToInt((-10f - y) * 15f);
        if (x < -36f && y >= -4.2f && y < 10.5f) return -3950; // Stair_MainToWest (over stairs -4020, behind WestLower front -3800)
        if (x >= 6f && x <= 18f && y >= -0.5f && y < 9.5f) return -3950; // Stair_MainToEast
        if (x >= -10f && x < 5.0f && y >= 25.0f && y < 35.5f) return -7080; // Bridge_JunctionConnector
        if (x >= -2f && y >= 5.0f && y < 46.0f && y < (0.85f * x + 46.5f))
            return -5700 + Mathf.RoundToInt((23f - y) * 10f); // EastCourtyard
        if (x < -2f && y >= 6.0f && y < 34.5f)
            return -4650 + Mathf.RoundToInt((22f - y) * 10f); // WestLower
        if (x >= -10f && x < 12.5f && y >= 33.5f && y < 52.8f && y < (1.10f * x + 46.5f))
            return -7050; // Bridge_WestToSummit (in front of bridge -7100, behind SummitFront -7000)
        if (x < -3f && y >= 33.5f && y < 56.5f)
            return -7260 + Mathf.RoundToInt((41f - y) * 5f); // WestUpper
        return -7600 + Mathf.RoundToInt((58f - y) * 10f); // NorthSummit
    }

    private static float GetScaleForBuilding(BuildingType b)
    {
        switch (b)
        {
            case BuildingType.TowerGate:      return 0.52f;
            case BuildingType.SummonShrine:   return 0.68f;
            case BuildingType.Barracks:       return 0.62f;
            case BuildingType.Forge:          return 0.46f;
            case BuildingType.TrainingGround: return 0.52f;
            case BuildingType.Tavern:         return 0.48f;
            default:                          return 0.72f;
        }
    }

    private static void BuildSceneColliderObjects(Transform root)
    {
        var colRoot = new GameObject("Townia_Colliders").transform;
        colRoot.SetParent(root, false);
        SpawnBoxCol(colRoot, "Col_MainPodiumWall",         new Vector2(  3.8f,  -7.8f), new Vector2(12.2f, 4.4f));
        SpawnBoxCol(colRoot, "Col_MainRing_TopRim",        new Vector2(-14.2f, -20.8f), new Vector2(12.8f, 1.8f));
        SpawnBoxCol(colRoot, "Col_MainRing_RightRim",      new Vector2(  2.6f, -29.8f), new Vector2( 2.8f, 11.5f));
        SpawnBoxCol(colRoot, "Col_MainRing_BottomRim",     new Vector2(-11.5f, -40.0f), new Vector2(22.0f, 2.0f));
        SpawnBoxCol(colRoot, "Col_MainRing_LeftUpperRim",  new Vector2(-24.5f, -23.0f), new Vector2( 3.0f, 4.2f));
        SpawnBoxCol(colRoot, "Col_MainRing_LeftLowerRim",  new Vector2(-25.2f, -34.0f), new Vector2( 3.4f, 7.0f));
        SpawnBoxCol(colRoot, "Col_Main_HallMid",           new Vector2(-31.2f, -20.8f), new Vector2(11.2f, 6.0f));
        SpawnBoxCol(colRoot, "Col_Main_HallSW",            new Vector2(-27.2f, -39.2f), new Vector2(14.4f, 6.0f));
        SpawnBoxCol(colRoot, "Col_Main_HallSE",            new Vector2(  9.5f, -34.5f), new Vector2(11.5f, 6.2f));
        SpawnBoxCol(colRoot, "Col_Main_OvalPavilionNW",    new Vector2(-16.5f,  -6.2f), new Vector2(10.5f, 5.4f));
        SpawnBoxCol(colRoot, "Col_Main_EastColonnade",     new Vector2( 19.5f, -16.0f), new Vector2( 9.5f, 4.5f));
        SpawnBoxCol(colRoot, "Col_Main_ForestNW",          new Vector2( -9.0f,  -2.5f), new Vector2( 8.0f, 4.5f));
        SpawnBoxCol(colRoot, "Col_Main_ForestEast",        new Vector2( 26.5f, -15.5f), new Vector2(15.0f, 7.2f));
        SpawnBoxCol(colRoot, "Col_East_BalustradeNW",      new Vector2( 19.2f,  25.5f), new Vector2(13.2f, 1.4f),  31f);
        SpawnBoxCol(colRoot, "Col_East_BalustradeNE",      new Vector2( 36.2f,  25.4f), new Vector2( 6.8f, 1.4f), -17f);
        SpawnBoxCol(colRoot, "Col_East_BalustradeSE",      new Vector2( 31.8f,  18.0f), new Vector2( 4.8f, 1.4f),  40f);
        SpawnBoxCol(colRoot, "Col_East_BalustradeSW_L",    new Vector2( 17.0f,  20.8f), new Vector2( 7.6f, 1.4f), -18f);
        SpawnBoxCol(colRoot, "Col_East_BalustradeSW_R",    new Vector2( 27.2f,  17.4f), new Vector2( 5.8f, 1.4f), -18f);
        SpawnBoxCol(colRoot, "Col_East_SquareKeep",        new Vector2( 22.0f,  25.8f), new Vector2( 4.0f, 2.8f));
        SpawnBoxCol(colRoot, "Col_East_WestGateClose",     new Vector2(  2.0f,  27.5f), new Vector2( 3.2f, 3.6f));
        SpawnBoxCol(colRoot, "Col_East_BackCottagesNW",    new Vector2( 22.4f,  32.4f), new Vector2(11.5f, 2.6f));
        SpawnBoxCol(colRoot, "Col_East_BackCottagesNE",    new Vector2( 43.0f,  30.2f), new Vector2(10.5f, 2.8f));
        SpawnBoxCol(colRoot, "Col_WestLower_Keeps",        new Vector2(-43.5f,  21.5f), new Vector2( 5.5f, 6.0f));
        SpawnBoxCol(colRoot, "Col_WestUpper_Forest",       new Vector2(-32.0f,  47.0f), new Vector2(18.0f, 4.8f));
        SpawnBoxCol(colRoot, "Col_WestUpper_Rotunda",      new Vector2(-43.5f,  42.8f), new Vector2( 4.0f, 2.6f));
        SpawnBoxCol(colRoot, "Col_Summit_ManorsNorth",     new Vector2( 24.0f,  69.2f), new Vector2(28.0f, 4.5f));
    }

    private static void SpawnBoxCol(Transform parent, string name, Vector2 pos, Vector2 size, float rotZ = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        if (Mathf.Abs(rotZ) > 0.01f) go.transform.localEulerAngles = new Vector3(0f, 0f, rotZ);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = size;
    }
}