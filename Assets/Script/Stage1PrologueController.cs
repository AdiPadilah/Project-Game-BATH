using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Stage1PrologueController — Peta prolog pendek sebelum memasuki Stage 1 (GameScene):
/// - Aether memulai di jalur batu tersembunyi di tepi hutan ungu.
/// - Berjalan singkat melewati pilar kuno & pelataran melingkar menuju jembatan ke Portal Dimensi.
/// - Menyentuh Portal di ujung tebing memicu transisi mulus menuju GameScene (keluar dari A1_PortalArch_003).
/// </summary>
public class Stage1PrologueController : MonoBehaviour
{
    public const string EnteredFromProloguePrefKey = "EnteredFromProloguePortal";

    private GameSceneManager mgr;
    private Transform playerTr;
    private AudioSource portalAudio;

    private TMP_Text txtObjectivePill;
    private GameObject portalRoot;
    private Sprite radialGlowSprite;

    private readonly List<Transform> spinTransforms = new List<Transform>();
    private readonly List<float> spinSpeeds = new List<float>();
    private readonly List<SpriteRenderer> flameRenderers = new List<SpriteRenderer>();
    private readonly List<Transform> fireflyTransforms = new List<Transform>();
    private readonly List<Vector3> fireflyAnchors = new List<Vector3>();

    private readonly Vector2 portalArchPos = new Vector2(9.25f, -0.55f);
    private readonly Vector2 portalTriggerCenter = new Vector2(8.35f, -0.55f);
    private bool isEnteringPortal = false;
    private bool isStoryCutsceneRunning = false;
    private bool plazaMemoryTriggered = false;
    private bool bridgeMemoryTriggered = false;
    private float flamePhase = 0f;
    private float moteTimer = 0f;

    private void Start()
    {
        mgr = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
        var p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
        if (p != null) playerTr = p.transform;

        // Di awal prolog, semua jurus masih tersegel — tidak langsung OP!
        if (mgr != null)
            mgr.ApplyStoryProgressionLocks(false, false, false, false);

        // Sembunyikan minimap peta besar kuburan di scene prolog pendek agar HUD bersih & selaras
        var mm = GameObject.Find("TopRight_Minimap");
        if (mm != null) mm.SetActive(false);

        portalAudio = gameObject.AddComponent<AudioSource>();
        portalAudio.playOnAwake = false;

        BuildPrologueColliders();
        BuildProloguePropsAndPortal();
        BuildObjectiveBanner();

        if (mgr != null && playerTr != null)
            mgr.SetCutsceneFacing(Vector2.right);

        StartCoroutine(OpeningPrologueSequenceRoutine());
    }

    private void Update()
    {
        flamePhase += Time.deltaTime;

        // Putar pusaran portal & cincin lantai terus-menerus
        for (int i = 0; i < spinTransforms.Count; i++)
        {
            if (spinTransforms[i] != null)
                spinTransforms[i].Rotate(0f, 0f, spinSpeeds[i] * Time.deltaTime);
        }

        // Kedipan lembut api ungu brazier & lentera
        for (int i = 0; i < flameRenderers.Count; i++)
        {
            SpriteRenderer sr = flameRenderers[i];
            if (sr == null) continue;
            float flicker = 0.88f + 0.14f * Mathf.Sin(flamePhase * 9.5f + i * 1.3f);
            Color c = sr.color;
            c.a = Mathf.Clamp(0.68f + 0.22f * Mathf.Cos(flamePhase * 7.2f + i * 0.8f), 0.55f, 0.94f);
            sr.color = c;
            if (sr.gameObject.name == "Core")
                sr.transform.localScale = new Vector3(0.42f * flicker, 0.48f * flicker, 1f);
        }

        // Gerak lambat kunang-kunang ungu senja
        for (int i = 0; i < fireflyTransforms.Count; i++)
        {
            Transform ft = fireflyTransforms[i];
            if (ft == null) continue;
            Vector3 anchor = fireflyAnchors[i];
            ft.position = anchor + new Vector3(
                Mathf.Sin(flamePhase * 0.9f + i * 1.7f) * 0.45f,
                Mathf.Cos(flamePhase * 1.25f + i * 2.1f) * 0.28f,
                0f);
        }

        // Partikel energi terserap perlahan masuk ke mulut portal
        moteTimer += Time.deltaTime;
        if (moteTimer >= 0.14f)
        {
            moteTimer = 0f;
            SpawnPortalMote(new Vector3(portalArchPos.x, portalArchPos.y + 1.48f, 0f), 28);
        }

        if (isEnteringPortal || isStoryCutsceneRunning || playerTr == null) return;

        Vector2 pPos = playerTr.position;

        if (!plazaMemoryTriggered && pPos.x >= -2.5f)
        {
            plazaMemoryTriggered = true;
            StartCoroutine(PlazaMemoryAwakenBasicRoutine());
            return;
        }

        if (!bridgeMemoryTriggered && pPos.x >= 5.0f)
        {
            bridgeMemoryTriggered = true;
            StartCoroutine(BridgeResolveDialogueRoutine());
            return;
        }

        // Cek apakah Aether menyentuh pelataran portal di ujung jembatan batu
        bool onPortalPlatform = pPos.x >= 7.75f && Mathf.Abs(pPos.y - (-0.55f)) <= 1.55f;
        bool nearPortalPad = Vector2.Distance(pPos, portalTriggerCenter) <= 1.25f;
        if (onPortalPlatform || nearPortalPad)
        {
            isEnteringPortal = true;
            StartCoroutine(EnterPortalToGameSceneRoutine());
        }
    }

    // =========================================================================
    // COLLIDERS (Jaga player tetap di jalan hutan -> plaza -> jembatan -> portal)
    // =========================================================================
    private void BuildPrologueColliders()
    {
        var colRoot = new GameObject("Prologue_Bounds").transform;

        // Tepi kanan jurang (tidak bisa melewati belakang portal)
        CreateBoxBoundary(colRoot, "Bound_RightChasm",  new Vector2(10.65f, -0.55f), new Vector2(1.2f, 15.0f));
        // Tepi kiri arena prolog
        CreateBoxBoundary(colRoot, "Bound_LeftForest",  new Vector2(-13.2f, -0.55f), new Vector2(1.2f, 15.0f));
        // Pagar hutan atas & bawah jalan setapak
        CreateBoxBoundary(colRoot, "Bound_NorthForest", new Vector2(-1.5f,   4.10f), new Vector2(28.0f, 1.8f));
        CreateBoxBoundary(colRoot, "Bound_SouthForest", new Vector2(-1.5f,  -4.85f), new Vector2(28.0f, 1.8f));
        // Pagar pengaman jembatan besi menuju pulau portal
        CreateBoxBoundary(colRoot, "Bound_BridgeTop",   new Vector2(5.45f,   1.30f), new Vector2(4.2f, 1.4f));
        CreateBoxBoundary(colRoot, "Bound_BridgeBot",   new Vector2(5.45f,  -2.25f), new Vector2(4.2f, 1.4f));
        // Tepi jurang di kanan atas & bawah platform portal
        CreateBoxBoundary(colRoot, "Bound_LedgeTop",    new Vector2(9.10f,   1.55f), new Vector2(3.2f, 1.6f));
        CreateBoxBoundary(colRoot, "Bound_LedgeBot",    new Vector2(9.10f,  -2.45f), new Vector2(3.2f, 1.6f));
    }

    private void CreateBoxBoundary(Transform parent, string goName, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = size;
        bc.isTrigger = false;
    }

    // =========================================================================
    // WORLD PROPS, PORTAL ARCH & SWIRLING VORTEX
    // =========================================================================
    private void BuildProloguePropsAndPortal()
    {
        var root = new GameObject("Prologue_WorldProps").transform;

        // 1. Pohon-pohon hutan senja di sisi utara & selatan
        SpawnProp(root, "Tree_NW1", "Stage1/NewEnv/tree_dark_purple", new Vector2(-12.2f,  4.1f), 1.0f,  false, 0.2f);
        SpawnProp(root, "Tree_NW2", "Stage1/NewEnv/tree_wisteria",    new Vector2( -8.6f,  4.4f), 0.95f, false, 0.2f);
        SpawnProp(root, "Tree_N3",  "Stage1/NewEnv/tree_dark_purple", new Vector2( -4.2f,  4.6f), 1.0f,  false, 0.2f);
        SpawnProp(root, "Tree_N4",  "Stage1/NewEnv/tree_dead",        new Vector2(  1.2f,  4.4f), 0.92f, false, 0.2f);
        SpawnProp(root, "Tree_NE1", "Stage1/NewEnv/tree_wisteria",    new Vector2(  6.2f,  4.6f), 0.96f, false, 0.2f);

        SpawnProp(root, "Tree_SW1", "Stage1/NewEnv/tree_wisteria",    new Vector2(-11.8f, -5.2f), 1.0f,  false, 0.2f);
        SpawnProp(root, "Tree_SW2", "Stage1/NewEnv/tree_dark_purple", new Vector2( -7.4f, -5.4f), 1.0f,  false, 0.2f);
        SpawnProp(root, "Tree_S3",  "Stage1/NewEnv/tree_dark_purple", new Vector2( -1.8f, -5.5f), 0.96f, false, 0.2f);
        SpawnProp(root, "Tree_SE1", "Stage1/NewEnv/tree_wisteria",    new Vector2(  4.8f, -5.2f), 0.94f, false, 0.2f);

        // 2. Dekorasi kamp awal & tepian jalan batu
        SpawnProp(root, "Crate_Start",  "Stage1/EnvProps/crate_sm",      new Vector2(-12.2f, -0.35f), 1.0f, true);
        SpawnProp(root, "Barrel_Start", "Stage1/EnvProps/barrel_sm",     new Vector2(-12.6f, -0.85f), 1.0f, true);
        SpawnProp(root, "Lantern_L1",   "Stage1/EnvProps/lantern_r",     new Vector2( -9.2f, -0.15f), 1.0f, false);
        SpawnProp(root, "Lantern_L2",   "Stage1/EnvProps/lantern_l",     new Vector2( -6.8f, -2.15f), 1.0f, false);

        // 3. Pilar rune di gerbang masuk pelataran bundar
        SpawnProp(root, "Pillar_EntryN",  "Stage1/NewEnv/pillar_rune_a",       new Vector2(-5.4f,  0.90f), 0.85f, true);
        SpawnProp(root, "Pillar_EntryS",  "Stage1/NewEnv/pillar_rune_a",       new Vector2(-5.4f, -2.55f), 0.85f, true);
        SpawnProp(root, "Pillar_PlazaNW", "Stage1/NewEnv/pillar_stone_broken", new Vector2(-2.9f,  2.45f), 0.92f, true);
        SpawnProp(root, "Pillar_PlazaNE", "Stage1/NewEnv/pillar_stone_broken", new Vector2( 0.8f,  2.45f), 0.92f, true);
        SpawnProp(root, "Pillar_PlazaSW", "Stage1/NewEnv/pillar_stump",        new Vector2(-2.9f, -3.55f), 0.95f, true);
        SpawnProp(root, "Pillar_PlazaSE", "Stage1/NewEnv/pillar_stump",        new Vector2( 0.8f, -3.55f), 0.95f, true);

        // Semak & tanaman bercahaya ungu
        SpawnProp(root, "Bush_Path1", "Stage1/NewEnv/bush_purple_glow", new Vector2(-10.4f,  1.2f), 0.90f, false);
        SpawnProp(root, "Bush_Path2", "Stage1/NewEnv/bush_violet",      new Vector2( -8.1f, -3.1f), 0.95f, false);
        SpawnProp(root, "Bush_Path3", "Stage1/NewEnv/bush_purple_glow", new Vector2( -4.2f,  2.9f), 0.85f, false);
        SpawnProp(root, "Crystal_N",  "Stage1/NewEnv/crystal_purple",   new Vector2( -5.9f,  1.6f), 0.90f, true);
        SpawnProp(root, "Crystal_S",  "Stage1/NewEnv/crystal_purple",   new Vector2(  2.6f, -3.3f), 0.95f, true);

        // 4. Sisi Pulau Portal di kanan (bayangan cerminan dari A1_PortalArch_003 di GameScene!)
        Transform wallN = SpawnProp(root, "Portal_WallWingN", "Stage1/NewEnv/wall_ruin_left",  new Vector2(7.45f, -0.15f), 1.0f, false);
        Transform wallS = SpawnProp(root, "Portal_WallWingS", "Stage1/NewEnv/wall_ruin_right", new Vector2(11.1f, -0.15f), 1.0f, false);
        if (wallN != null) { var sr = wallN.GetComponent<SpriteRenderer>(); if (sr != null) sr.sortingOrder = 2; }
        if (wallS != null) { var sr = wallS.GetComponent<SpriteRenderer>(); if (sr != null) sr.sortingOrder = 2; }

        Transform archTr = SpawnProp(root, "Prologue_PortalArch", "Stage1/EnvProps/entrance_arch_runes", portalArchPos, 1.05f, false);
        int archSort = 11;
        if (archTr != null)
        {
            var asr = archTr.GetComponent<SpriteRenderer>();
            if (asr != null) archSort = asr.sortingOrder;
        }

        // Semak & brazier menyala ungu mengapit pintu portal
        SpawnProp(root, "Portal_BushL", "Stage1/NewEnv/bush_purple_glow", new Vector2( 7.65f, -1.95f), 0.92f, false);
        SpawnProp(root, "Portal_BushR", "Stage1/NewEnv/bush_purple_glow", new Vector2(10.85f, -1.95f), 0.92f, false);

        Transform b1 = SpawnProp(root, "Portal_BrazierN", "Stage1/EnvProps/brazier_1", new Vector2(6.95f,  0.65f), 0.92f, true);
        Transform b2 = SpawnProp(root, "Portal_BrazierS", "Stage1/EnvProps/brazier_2", new Vector2(6.95f, -1.65f), 0.92f, true);
        AddPurpleFlameToBrazier(b1, new Vector3(0f, 1.56f, 0f));
        AddPurpleFlameToBrazier(b2, new Vector3(0f, 1.56f, 0f));

        // 5. Pusaran Portal Aktif & Cincin Lantai Ajaib yang mengajak pemain masuk
        portalRoot = new GameObject("Prologue_PortalVortexFX");
        portalRoot.transform.SetParent(root, false);
        Vector3 vortexCenter = new Vector3(portalArchPos.x, portalArchPos.y + 1.52f, 0f);

        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var floorSeal = new GameObject("Portal_TriggerSeal");
            floorSeal.transform.SetParent(portalRoot.transform, false);
            floorSeal.transform.position = new Vector3(portalTriggerCenter.x, portalTriggerCenter.y - 0.05f, 0f);
            floorSeal.transform.localScale = new Vector3(0.42f, 0.34f, 1f);
            var fsr = floorSeal.AddComponent<SpriteRenderer>();
            fsr.sprite = runicSpr;
            fsr.color = new Color(0.92f, 0.52f, 1f, 0.85f);
            fsr.sortingOrder = -200;
            spinTransforms.Add(floorSeal.transform);
            spinSpeeds.Add(55f);
        }

        Sprite gateSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_gate");
        if (gateSpr != null)
        {
            var beam = new GameObject("Portal_GateShimmer");
            beam.transform.SetParent(portalRoot.transform, false);
            beam.transform.position = new Vector3(portalArchPos.x, portalArchPos.y + 0.35f, 0f);
            beam.transform.localScale = new Vector3(0.92f, 0.95f, 1f);
            var bsr = beam.AddComponent<SpriteRenderer>();
            bsr.sprite = gateSpr;
            bsr.color = new Color(0.90f, 0.50f, 1f, 0.42f);
            bsr.sortingOrder = archSort + 1;
        }

        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        if (vortexSpr != null)
        {
            var outerV = new GameObject("Portal_SwirlOuter");
            outerV.transform.SetParent(portalRoot.transform, false);
            outerV.transform.position = vortexCenter;
            outerV.transform.localScale = new Vector3(0.96f, 1.24f, 1f);
            var ovsr = outerV.AddComponent<SpriteRenderer>();
            ovsr.sprite = vortexSpr;
            ovsr.color = new Color(0.94f, 0.56f, 1f, 0.62f);
            ovsr.sortingOrder = archSort + 2;
            spinTransforms.Add(outerV.transform);
            spinSpeeds.Add(-220f);

            var innerV = new GameObject("Portal_SwirlInner");
            innerV.transform.SetParent(portalRoot.transform, false);
            innerV.transform.position = vortexCenter;
            innerV.transform.localScale = new Vector3(0.56f, 0.72f, 1f);
            var ivsr = innerV.AddComponent<SpriteRenderer>();
            ivsr.sprite = vortexSpr;
            ivsr.color = new Color(1f, 0.84f, 1f, 0.72f);
            ivsr.sortingOrder = archSort + 3;
            spinTransforms.Add(innerV.transform);
            spinSpeeds.Add(175f);
        }

        // 6. Kunang-kunang ungu lembut sepanjang jalur
        Sprite fireflySpr = Resources.Load<Sprite>("Stage1/EnvProps/firefly_orb");
        if (fireflySpr == null) fireflySpr = GetRadialGlowSprite();
        Vector2[] ffPositions = new Vector2[]
        {
            new Vector2(-9.5f,  1.2f), new Vector2(-6.2f, -1.8f), new Vector2(-3.0f,  1.8f),
            new Vector2(-0.5f, -2.1f), new Vector2( 2.8f,  1.4f), new Vector2( 5.8f,  0.5f),
            new Vector2( 8.2f,  1.6f)
        };
        foreach (Vector2 fp in ffPositions)
        {
            var ffGo = new GameObject("Prologue_Firefly");
            ffGo.transform.SetParent(root, false);
            Vector3 p3 = new Vector3(fp.x, fp.y, 0f);
            ffGo.transform.position = p3;
            ffGo.transform.localScale = Vector3.one * 0.35f;
            var ffsr = ffGo.AddComponent<SpriteRenderer>();
            ffsr.sprite = fireflySpr;
            ffsr.color = new Color(0.86f, 0.52f, 1f, 0.78f);
            ffsr.sortingOrder = 150;
            fireflyTransforms.Add(ffGo.transform);
            fireflyAnchors.Add(p3);
        }
    }

    private Transform SpawnProp(Transform parent, string name, string resourcePath, Vector2 pos, float scale, bool addCollider, float colliderHeight = 0.55f)
    {
        Sprite spr = Resources.Load<Sprite>(resourcePath);
        if (spr == null) return null;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(0f, 0, false);

        if (addCollider)
        {
            var bc = go.AddComponent<BoxCollider2D>();
            bc.offset = new Vector2(0f, colliderHeight * 0.5f);
            bc.size = new Vector2(0.85f, colliderHeight);
        }

        return go.transform;
    }

    private void AddPurpleFlameToBrazier(Transform prop, Vector3 localOffset)
    {
        if (prop == null) return;
        Sprite haloSpr = GetRadialGlowSprite();
        var propSr = prop.GetComponent<SpriteRenderer>();
        int baseOrder = propSr != null ? propSr.sortingOrder : 0;

        var flameGo = new GameObject("PrologueBrazierFire");
        flameGo.transform.SetParent(prop, false);
        flameGo.transform.localPosition = localOffset;
        flameGo.transform.localScale = Vector3.one * 0.88f;
        var fsr = flameGo.AddComponent<SpriteRenderer>();
        fsr.sprite = haloSpr;
        fsr.color = new Color(0.76f, 0.26f, 1f, 0.80f);
        fsr.sortingOrder = baseOrder + 6;

        var coreGo = new GameObject("Core");
        coreGo.transform.SetParent(flameGo.transform, false);
        coreGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        coreGo.transform.localScale = Vector3.one * 0.42f;
        var csr = coreGo.AddComponent<SpriteRenderer>();
        csr.sprite = haloSpr;
        csr.color = new Color(0.98f, 0.72f, 1f, 0.92f);
        csr.sortingOrder = fsr.sortingOrder + 1;

        flameRenderers.Add(fsr);
        flameRenderers.Add(csr);
    }

    private void SpawnPortalMote(Vector3 center, int sortOrder)
    {
        var mote = new GameObject("ProloguePortalMote");
        var sr = mote.AddComponent<SpriteRenderer>();
        sr.sprite = GetRadialGlowSprite();
        sr.color = new Color(0.92f, 0.65f, 1f, 0.88f);
        sr.sortingOrder = sortOrder;
        StartCoroutine(SwirlMoteInward(mote.transform, sr, center, Random.Range(0f, Mathf.PI * 2f)));
    }

    private IEnumerator SwirlMoteInward(Transform tr, SpriteRenderer sr, Vector3 center, float startAng)
    {
        float dur = 0.70f;
        float t = 0f;
        while (t < dur && tr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float r = Mathf.Lerp(1.55f, 0.06f, p);
            float ang = startAng + p * 4.8f;
            tr.position = center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 1.15f, 0f);
            float s = Mathf.Lerp(0.18f, 0.04f, p);
            tr.localScale = new Vector3(s, s, 1f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = (1f - p) * 0.88f;
                sr.color = c;
            }
            yield return null;
        }
        if (tr != null) Destroy(tr.gameObject);
    }

    // =========================================================================
    // UI OBJECTIVE PILL & TRANSISI PORTAL -> GAMESCENE
    // =========================================================================
    private void BuildObjectiveBanner()
    {
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null) return;

        TMP_FontAsset rpgFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                             ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite hudStripSpr = Resources.Load<Sprite>("UI/rpg_hud_strip");

        var objGo = new GameObject("Panel_PrologueObjective", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(canvasGo.transform, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -14f);
        ort.sizeDelta = new Vector2(600f, 38f);

        var bg = objGo.GetComponent<Image>();
        if (hudStripSpr != null) { bg.sprite = hudStripSpr; bg.type = Image.Type.Sliced; bg.color = Color.white; }
        else bg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        bg.raycastTarget = false;

        var txtGo = new GameObject("Txt_Objective", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(objGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 2f);
        trt.offsetMax = new Vector2(-18f, -2f);

        txtObjectivePill = txtGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtObjectivePill.font = rpgFont;
        txtObjectivePill.alignment = TextAlignmentOptions.Center;
        txtObjectivePill.fontSize = 21f;
        txtObjectivePill.fontStyle = FontStyles.Normal;
        txtObjectivePill.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        txtObjectivePill.text = "Melangkah ke Pelataran Pilar Rune di depan";
    }

    private IEnumerator OpeningPrologueSequenceRoutine()
    {
        isStoryCutsceneRunning = true;
        if (mgr != null) mgr.BeginEndingCutscene();

        yield return FadeInFromDarknessRoutine();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Sepuluh tahun. Halaman istana putih yang dulu kupeluk dengan tawa kini tinggal batu sunyi dan hutan ungu yang membisu.",
                "Stage1/aether_pixel_portrait",
                "Batas Wilayah Terkutuk",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Pedang di pinggangku terasa dingin... seluruh jurusku ikut membeku bersama malam kehancuran itu. Baiklah, aku akan membangunkannya satu per satu.",
                "Stage1/aether_pixel_portrait",
                "Batas Wilayah Terkutuk",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        });

        if (mgr != null) mgr.EndCutsceneControl();
        isStoryCutsceneRunning = false;
    }

    private IEnumerator PlazaMemoryAwakenBasicRoutine()
    {
        isStoryCutsceneRunning = true;
        if (mgr != null) mgr.BeginEndingCutscene();

        PlaySound("Audio/star_1", 0.78f);
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "\"Kalau malam terasa terlalu gelap, jangan tutup matamu, Kak. Justru di gelap itulah bintang berani kelihatan.\"",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Kilas Balik - Istana Asteria",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.24f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Kau salah, Elora... di tempat ini, bahkan bintang pun takut membuka mata. Yang berani tinggal cuma aku dan bayanganku sendiri.",
                "Stage1/aether_pixel_portrait",
                "Pelataran Pilar Rune",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Pedang ini baru saja bergetar. Satu tebasan... bukan untuk memotong daging, melainkan memotong jarak antara ingatanku dan kenyataan.",
                "Stage1/aether_pixel_portrait",
                "Kebangkitan Pertama",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.92f)
        });

        if (mgr != null)
        {
            mgr.EndCutsceneControl();
            mgr.UnlockSkillSlot(0, "KEKUATAN TERBUKA: VOID SLASH [Spasi / J / Klik Kiri]");
        }
        if (txtObjectivePill != null)
            txtObjectivePill.text = "Coba tebasan [Spasi / J], lalu lintasi jembatan menuju Portal";

        isStoryCutsceneRunning = false;
    }

    private IEnumerator BridgeResolveDialogueRoutine()
    {
        isStoryCutsceneRunning = true;
        if (mgr != null) mgr.BeginEndingCutscene();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Gerbang menuju Wilayah Terkutuk. Kekuatanku masih tersegel, baru seperempat yang kembali. Tapi aku tidak butuh sempurna untuk mulai melangkah.",
                "Stage1/aether_pixel_portrait",
                "Di Ujung Jembatan",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Mereka bilang tak ada yang bisa hidup setelah akhir. Biar kutunjukkan... aku baru dimulai.",
                "Stage1/aether_pixel_portrait",
                "Menuju Portal Dimensi",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.92f)
        });

        if (mgr != null) mgr.EndCutsceneControl();
        if (txtObjectivePill != null)
            txtObjectivePill.text = "Masuki Portal Dimensi di kanan untuk memasuki Chapter 1";

        isStoryCutsceneRunning = false;
    }

    private IEnumerator FadeInFromDarknessRoutine()
    {
        Image fadeImg = CreateScreenFadeOverlay(new Color(0.04f, 0.03f, 0.04f, 1f));
        if (fadeImg == null) yield break;

        float dur = 0.55f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            fadeImg.color = new Color(0.04f, 0.03f, 0.04f, 1f - Mathf.Clamp01(t / dur));
            yield return null;
        }
        Destroy(fadeImg.gameObject);
    }

    private IEnumerator EnterPortalToGameSceneRoutine()
    {
        if (mgr == null || playerTr == null)
        {
            PlayerPrefs.SetInt(EnteredFromProloguePrefKey, 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene("GameScene");
            yield break;
        }

        if (txtObjectivePill != null)
            txtObjectivePill.text = "Memasuki Portal Dimensi menuju Wilayah Terkutuk...";

        mgr.BeginEndingCutscene();
        mgr.SetCutsceneCamera(new Vector2(portalArchPos.x - 0.4f, portalArchPos.y + 0.35f), 4.75f);

        PlaySound("Audio/star_2", 0.90f);

        // Jalankan Aether pelan masuk menghadap ke dalam portal
        Vector2 mouth = new Vector2(portalArchPos.x, portalArchPos.y + 0.18f);
        float walkTime = 0f;
        while (walkTime < 1.8f && playerTr != null)
        {
            Vector2 pos = playerTr.position;
            Vector2 toMouth = mouth - pos;
            if (toMouth.magnitude <= 0.15f) break;
            mgr.SetCutsceneMove(toMouth.normalized, 0.38f, true);
            walkTime += Time.deltaTime;
            yield return null;
        }

        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);
        PlaySound("Audio/star_all", 0.90f);

        // Larut halus ke dalam portal & layar meredup ungu-gelap sebelum berpindah ke GameScene
        mgr.SuspendProceduralVisualsForCutscene(true);
        SpriteRenderer psr = mgr.playerSpriteRenderer ?? playerTr.GetComponent<SpriteRenderer>();
        Color baseColor = psr != null ? psr.color : Color.white;
        Image fadeImg = CreateScreenFadeOverlay(new Color(0.05f, 0.02f, 0.10f, 0f));

        Vector3 startP = playerTr.position;
        Vector3 portalCore = new Vector3(portalArchPos.x, portalArchPos.y + 1.15f, 0f);
        float absorbDur = 0.62f;
        float t = 0f;
        while (t < absorbDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / absorbDur);
            float ease = Mathf.SmoothStep(0f, 1f, p);

            if (playerTr != null)
            {
                playerTr.position = Vector3.Lerp(startP, portalCore, ease);
                float sc = Mathf.Lerp(1f, 0.25f, ease * ease);
                playerTr.localScale = new Vector3(sc, sc, 1f);
            }
            if (psr != null)
            {
                Color c = Color.Lerp(baseColor, new Color(0.95f, 0.75f, 1f, 1f), Mathf.Min(1f, p * 1.4f));
                c.a = 1f - ease;
                psr.color = c;
            }
            if (fadeImg != null)
                fadeImg.color = new Color(0.05f, 0.02f, 0.10f, ease);

            yield return null;
        }

        PlayerPrefs.SetInt(EnteredFromProloguePrefKey, 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene("GameScene");
    }

    private Image CreateScreenFadeOverlay(Color initialColor)
    {
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null) return null;

        var fadeGo = new GameObject("Prologue_ScreenFade", typeof(RectTransform), typeof(Image));
        fadeGo.transform.SetParent(canvasGo.transform, false);
        fadeGo.transform.SetAsLastSibling();
        var rt = fadeGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = fadeGo.GetComponent<Image>();
        img.color = initialColor;
        img.raycastTarget = false;
        return img;
    }

    private void PlaySound(string resourcePath, float volume)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip != null && portalAudio != null)
            portalAudio.PlayOneShot(clip, volume);
    }

    private Sprite GetRadialGlowSprite()
    {
        if (radialGlowSprite != null) return radialGlowSprite;
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = (x - 31.5f) / 31.5f;
            float dy = (y - 31.5f) / 31.5f;
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
        }
        tex.Apply();
        radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
        return radialGlowSprite;
    }
}
