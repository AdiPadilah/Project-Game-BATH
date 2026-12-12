using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ChildhoodFlashbackController — Prolog Aether Kecil di Kerajaan Asteria (Hierarchy-First):
/// Membaca tata letak Area1_HalamanIstana, Area2_DalamIstana, YoungAether, YoungElora,
/// Collider, Waypoint, & Trigger langsung dari Scene Hierarchy StoryScene.unity (agar bisa
/// digeser, diperbesar, dan diedit manual di Hierarchy/Scene View), dengan fallback otomatis.
/// </summary>
public class ChildhoodFlashbackController : MonoBehaviour
{
    [Header("Hierarchy Roots (Auto-Bound if Empty)")]
    [SerializeField] private GameObject townRoot;
    [SerializeField] private GameObject courtyardRoot;
    [SerializeField] private GameObject interiorRoot;
    [SerializeField] private GameObject upperFloorRoot;
    [SerializeField] private GameObject shopsRoot;
    [SerializeField] private Transform playerTr;
    [SerializeField] private Transform eloraTr;
    [SerializeField] private GameObject townGateBeaconMarker;
    [SerializeField] private GameObject gateBeaconMarker;
    [SerializeField] private GameObject riftVortexRoot;

    [Header("Hierarchy Waypoints & Triggers (Auto-Bound)")]
    [SerializeField] private Transform townSpawnTr;
    [SerializeField] private Transform spotMarketTr;
    [SerializeField] private Transform spotNoblePlazaTr;
    [SerializeField] private Transform triggerTownExitTr;
    [SerializeField] private Transform courtyardSpawnTr;
    [SerializeField] private Transform spotTrainingTr;
    [SerializeField] private Transform spotFountainTr;
    [SerializeField] private Transform triggerKeepEnterTr;
    [SerializeField] private Transform interiorSpawnTr;
    [SerializeField] private Transform triggerInteriorExitTr;
    [SerializeField] private Transform spotThroneTr;

    private class TownNpcEntry
    {
        public string id;
        public string displayName;
        public string portraitResource;
        public Color badgeColor;
        public Transform tr;
        public SpriteRenderer sr;
        public Vector3 baseScale;
        public string spritePrefix;
        public bool hasSideOnly;
        public bool isGuard;
        public int zone;
        public float interactRadius;
        public float animOffset;
        public string[] dayLines;
        public string[] sunsetLines;
        public Sprite[][] dirFrames; // 0=Down, 1=Left, 2=Right, 3=Up
        public Sprite saluteSprite;
        public Sprite[] workFrames;
        public float saluteTimer;
        // Kegiatan otonom NPC di kota (patroli, berkeliling, melayani kios)
        public Vector2[] route;
        public float moveSpeed;
        public float pauseDuration;
        public int pauseDir;
        public int wpIndex;
        public float waitTimer;
        public int facingDir;
        public float walkPhase;
        public Vector2 logicalPos;
    }

    private Camera mainCam;
    private SpriteRenderer playerSr;
    private Rigidbody2D playerRb;
    private SpriteRenderer eloraSr;
    private GameObject eloraPromptMarker;
    private GameObject npcTalkPrompt;
    private SpriteRenderer townSkyTintSr;
    private SpriteRenderer townSunsetVeilSr;
    private SpriteRenderer exteriorSkyTintSr;
    private SpriteRenderer interiorBackdropSr;
    private GameObject motesRoot;

    private Sprite sprAetherFront, sprEloraFront;
    private Sprite[][] aetherDirs; // 0=Down, 1=Left, 2=Right, 3=Up (masing-masing 4 frame)
    private Sprite[][] eloraDirs;
    private Sprite[] aetherSitFrames;
    private Sprite[] eloraSitFrames;
    private Sprite[][] kusirWalkDirs;
    private Sprite[][] kusirDriveDirs;
    private Sprite kusirSaluteSpr, kusirWaveSpr, kusirWaitSpr;
    private Sprite[] royalCarriageSide, royalCarriageDown, royalCarriageUp;
    private Sprite[] townCarriageSide, townCarriageDown, townCarriageUp;
    private Sprite royalWheelFrontSpr, royalWheelRearSpr;
    private Sprite townWheelFrontSpr, townWheelRearSpr;
    private Sprite[] rajaSitFrames, ratuSitFrames;
    private Sprite rajaSitIdleSpr, ratuSitIdleSpr;
    private Sprite rajaActionStandSpr, rajaActionWaveSpr, ratuActionSceptSpr, ratuActionWaveSpr;
    private Transform kingNpcTr, queenNpcTr;
    private SpriteRenderer kingNpcSr, queenNpcSr;
    private YSortSprite kingNpcYs, queenNpcYs;
    private readonly Vector3 kingThroneSitPos  = new Vector3(-1.36f, 4.46f, 0f);
    private readonly Vector3 queenThroneSitPos = new Vector3( 1.36f, 4.46f, 0f);
    private readonly Vector3 kingQueenScale    = new Vector3(1.65f, 1.65f, 1f);
    private static readonly Color ColAether    = new Color(0.76f, 0.86f, 0.96f, 1f);
    private static readonly Color ColElora     = new Color(0.95f, 0.76f, 0.74f, 1f);
    private bool kingQueenStanding = false;
    private bool kingQueenDefending = false;
    private bool isRoyalTalking    = false;
    private Sprite radialGlowSprite;
    private Collider2D playerCol;
    private YSortSprite playerYs;
    private YSortSprite eloraYs;

    private sealed class InteractiveSeat
    {
        public Transform root;
        public int zone;
        public Vector2 aetherOffset;
        public Vector2 eloraOffset;
        public float interactRadius;
        public int orderDelta;
        public bool singleSeat;
        public string prompt;
        public string seatKind;
    }

    private sealed class RideableCarriage
    {
        public Transform tr;
        public SpriteRenderer sr;
        public YSortSprite ys;
        public Rigidbody2D rb;
        public Collider2D col;
        public BoxCollider2D boxCol;
        public int zone;
        public int dir; // 0=Down, 1=Left, 2=Right, 3=Up
        public bool isTownVariant;
        public bool baseFacesRight;
        public bool facingRight;
        public Vector3 baseScale;
        public Vector2 baseColSize;
        public Vector2 baseColOffset;
        public Vector2 windowCenterLocal;
        public Vector2 driverSeatLocal;
        public Vector2 wheelFrontBaseLocal;
        public Vector2 wheelRearBaseLocal;
        public GameObject cabinRiders;
        public SpriteRenderer riderAetherSr;
        public SpriteRenderer riderEloraSr;
        public Transform wheelFrontTr, wheelRearTr;
        public SpriteRenderer wheelFrontSr, wheelRearSr;
        public Transform kusirDriverTr;
        public SpriteRenderer kusirDriverSr;
        public Transform kusirStandTr;
        public SpriteRenderer kusirStandSr;
        public Vector3 kusirStandBaseScale;
        public float kusirStandPhase;
        public float gaitPhase;
        public float wheelAngle;
        public float dustTimer;
        public float hoofAudioTimer;
    }

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioClip bgmPalace;
    private AudioClip bgmDarkCollapse;
    private AudioClip sfxStep1, sfxStep2, sfxStep3;
    private AudioClip sfxDoor, sfxChime, sfxHop, sfxLand, sfxSpar, sfxHit;
    private float nextFootstepTime = 0f;
    private int footstepIndex = 0;

    private Canvas hudCanvas;
    private TMP_Text txtZoneBadge;
    private TMP_Text txtObjective;
    private TMP_Text txtHint;
    private Image fadeOverlay;
    private GameObject titleCardRoot;
    private TMP_Text txtTitleMain;
    private TMP_Text txtTitleSub;

    private sealed class InspectableProp
    {
        public Transform root;
        public int zone;
        public float interactRadius = 2.0f;
        public string prompt;
        public string inspectKind;
    }

    private enum AmbientAnimKind { FlagWind, FlameFlicker, FountainWater }
    private sealed class AmbientPropAnim
    {
        public Transform tr;
        public SpriteRenderer sr;
        public int zone;
        public AmbientAnimKind kind;
        public Sprite[] frames;
        public SpriteRenderer vfxOverlaySr;
        public Sprite[] vfxFrames;
        public float phase;
        public float nextSplashTime;
    }

    private readonly List<Transform> riftSpins = new List<Transform>();
    private readonly List<Transform> moteTransforms = new List<Transform>();
    private readonly List<Vector3> moteBasePos = new List<Vector3>();
    private readonly List<SpriteRenderer> pulseGlows = new List<SpriteRenderer>();
    private readonly List<AmbientPropAnim> ambientProps = new List<AmbientPropAnim>();
    private readonly List<TownNpcEntry> townNpcs = new List<TownNpcEntry>();
    private TownNpcEntry nearestTownNpc;
    private TownNpcEntry activeTalkingNpc;
    private readonly List<InteractiveSeat> interactiveSeats = new List<InteractiveSeat>();
    private readonly List<InspectableProp> inspectableProps = new List<InspectableProp>();
    private readonly List<RideableCarriage> rideableCarriages = new List<RideableCarriage>();
    private InteractiveSeat activeSeat;
    private InteractiveSeat nearestSeat;
    private InspectableProp nearestInspectable;
    private RideableCarriage activeCarriage;
    private RideableCarriage nearestCarriage;
    private bool isActionHop = false;
    private float actionLockUntil = 0f;
    private Vector3 seatReturnPos;
    private GameObject actionPromptMarker;
    private TMP_Text actionPromptTmp;
    private GameObject kusirPromptMarker;
    private int carriageHoofIdx = 0;
    private bool hasGiftBread = false;
    private bool hasGiftRibbon = false;
    private bool hadBreadPicnic = false;
    private bool hadBanquetMoment = false;
    private Sprite sprDuoHeadpat, sprDuoSparring, sprDuoSitting;
    private Sprite[] duoSparringFrames, duoHeadpatFrames, duoSleepBedFrames, duoEatBreadFrames, duoShieldEloraFrames;
    private Sprite[] eloraVortexFrames, aetherReachFrames, rajaDefendFrames, ratuDefendFrames;
    private Sprite sprEloraOverHappy, sprEloraOverPoint, sprEloraOverSad, sprEloraOverSky;
    private Sprite sprAetherOverSmile, sprAetherOverPoint, sprAetherOverComfort, sprAetherOverSword;
    private bool aetherEmoteActive = false;
    private bool eloraEmoteActive = false;
    private Sprite[] ambFlagRoyalFrames, ambFortBrazierFrames, vfxFireOrangeFrames, vfxFirePurpleFrames, vfxWaterSplashFrames;
    private Vector3? cutsceneCamFocus;
    private bool isCutsceneChoreoMoving = false;

    // Story & Zone State
    // activeZone: 0 = Area0_KotaAsteria, 1 = Area1_HalamanIstana, 2 = Area2_DalamIstana
    // storyStep:  0 = Pasar Kota (Siang), 1 = Plaza Bangsawan (Transisi Sore),
    //             2 = Gerbang Timur Kota (Pulang), 3 = Taman Latihan (Halaman Istana),
    //             4 = Alun-Alun Air Mancur (Halaman), 5 = Masuk Istana,
    //             6 = Kediaman: Temui Raja & Ratu (Portal belum terbuka),
    //             7 = Kediaman: Santai & Jelajah Istana (Portal belum terbuka), 8 = Puncak Portal & Selesai
    private int activeZone = 0;
    private int storyStep = 0;
    private bool townIsSunset = false;
    private float townSunsetRatio = 0f;
    private bool isCutscene = false;
    private Vector2 moveInput = Vector2.zero;
    private Vector2 lastFacing = Vector2.down;
    private int playerDir = 0;
    private int eloraDir = 0;
    private bool isPlayerMoving = false;
    private bool eloraIsMoving = false;
    private bool eloraFollowingPlayer = true;
    private float walkAnimPhase = 0f;
    private float eloraWalkPhase = 0f;
    private float idleAnimPhase = 0f;
    private Vector2 eloraFlankOffset = new Vector2(0.95f, 0.0f);
    private Vector3 playerBaseScale = new Vector3(0.44f, 0.44f, 1f);
    private Vector3 eloraBaseScale = new Vector3(0.43f, 0.43f, 1f);
    private const float MoveSpeed = 2.85f;
    private const float EloraWalkSpeed = 2.35f;

    // Grand Walled Capital City Bounds & Landmarks (Area0_KotaAsteria)
    private float townMinX = -34.2f;
    private float townMaxX =  34.2f;
    private float townMinY = -20.5f;
    private float townMaxY =  18.8f;
    private Vector2 townSpawnPos        = new Vector2(  0.0f, -17.0f);
    private Vector2 spotMarketPlay      = new Vector2(  6.5f,  -0.8f);
    private Vector2 spotNoblePlaza      = new Vector2(  0.0f,  13.2f);
    private Vector2 townEastGateDoorPos = new Vector2(  0.0f,  17.8f);

    // Monumental Exterior Courtyard Bounds & Landmarks (Area1_HalamanIstana)
    private float outMinX = -25.2f;
    private float outMaxX =  24.2f;
    private float outMinY =  -7.0f;
    private float outMaxY =   4.3f;
    private Vector2 courtyardSpawnPos   = new Vector2(  0.0f, -6.2f);
    private Vector2 courtyardReturnPos  = new Vector2(  0.0f,  2.2f);
    private Vector2 castleKeepDoorPos   = new Vector2(  0.0f,  4.05f);

    // Monumental Interior Palace Bounds & Landmarks (Area2_DalamIstana)
    private float inMinX = -19.2f;
    private float inMaxX =  19.2f;
    private float inMinY = -16.6f;
    private float inMaxY =   3.1f;
    private Vector2 interiorSpawnPos     = new Vector2(0.0f, -12.6f);
    private Vector2 interiorSouthDoorPos = new Vector2(0.0f, -16.65f);
    private Vector2 stairUpPos           = new Vector2(14.9f, 4.55f);
    private Vector2 interiorFromStairPos = new Vector2(14.9f, 0.35f);

    // Upper Palace Corridor & Separated Bedrooms Bounds (Area3_LorongDanKamar)
    private float upMinX = -18.6f;
    private float upMaxX =  18.6f;
    private float upMinY =  -5.8f;
    private float upMaxY =   8.9f;
    private Vector2 upperCorridorSpawnPos = new Vector2(0.0f, -3.40f);
    private Vector2 stairDownPos          = new Vector2(0.0f, -5.50f);
    private GameObject stairUpMarker;
    private GameObject stairDownMarker;

    private struct ShopPortal
    {
        public int shopIndex;
        public string title;
        public string promptText;
        public Vector2 outsideDoorPos;
        public Vector2 outsideReturnPos;
        public float roomX;
    }

    private int activeShopIndex = 0;
    private float activeShopRoomX = 0f;
    private ShopPortal nearestShopPortal;
    private bool hasNearestShopPortal;

    private static readonly ShopPortal[] TownShopPortals = new[]
    {
        new ShopPortal { shopIndex = 0, title = "Toko Roti Utama",            promptText = "[E] Masuk Toko Roti",       outsideDoorPos = new Vector2(-12.40f,-10.05f), outsideReturnPos = new Vector2(-12.40f,-10.40f), roomX =   0.0f },
        new ShopPortal { shopIndex = 1, title = "Dapur Kue & Kafilah Barat",  promptText = "[E] Masuk Dapur Kue",       outsideDoorPos = new Vector2(-27.47f,-10.15f), outsideReturnPos = new Vector2(-27.47f,-10.50f), roomX =  24.0f },
        new ShopPortal { shopIndex = 2, title = "Butik Bunga & Pita Elora",   promptText = "[E] Masuk Butik Bunga",     outsideDoorPos = new Vector2( 11.20f,-10.08f), outsideReturnPos = new Vector2( 11.20f,-10.45f), roomX =  48.0f },
        new ShopPortal { shopIndex = 3, title = "Galeri Tembikar & Permata",  promptText = "[E] Masuk Galeri Permata",  outsideDoorPos = new Vector2( 26.95f, -9.95f), outsideReturnPos = new Vector2( 26.95f,-10.35f), roomX =  72.0f },
        new ShopPortal { shopIndex = 4, title = "Pandai Besi & Zirah Istana", promptText = "[E] Masuk Pandai Besi",     outsideDoorPos = new Vector2( 25.24f,  6.20f), outsideReturnPos = new Vector2( 25.24f,  5.80f), roomX =  96.0f },
        new ShopPortal { shopIndex = 5, title = "Kediaman Keluarga Barat",    promptText = "[E] Masuk Kediaman Barat",  outsideDoorPos = new Vector2(-27.65f,  6.05f), outsideReturnPos = new Vector2(-27.65f,  5.65f), roomX = 120.0f },
        new ShopPortal { shopIndex = 6, title = "Paviliun Menara Barat",      promptText = "[E] Masuk Paviliun Menara", outsideDoorPos = new Vector2(-12.38f,  5.62f), outsideReturnPos = new Vector2(-12.38f,  5.22f), roomX = 144.0f },
        new ShopPortal { shopIndex = 7, title = "Katedral & Paviliun Timur",  promptText = "[E] Masuk Katedral Bintang",outsideDoorPos = new Vector2( 10.40f,  5.58f), outsideReturnPos = new Vector2( 10.40f,  5.18f), roomX = 168.0f }
    };

    private string GetActiveShopTitle()
    {
        return TownShopPortals[Mathf.Clamp(activeShopIndex, 0, TownShopPortals.Length - 1)].title;
    }

    private Vector2 spotGardenTraining = new Vector2(-9.5f, -1.8f);
    private Vector2 spotFountainPlaza  = new Vector2(12.0f, -2.6f);
    private Vector2 spotThroneRoom     = new Vector2( 0.0f,  1.4f);

    private void Start()
    {
        string sel = PlayerPrefs.GetString("SelectedCharacterName", "Aether");
        string tgt = PlayerPrefs.GetString("TargetSceneName", "");
        if (sel == "Valeria" && tgt != "Stage1_Prologue")
        {
            HidePreplacedPalaceIfAny();
            enabled = false;
            return;
        }

        Time.timeScale = 1f;
        SetupCamera();
        LoadCharacterSprites();

        if (!TryBindSceneHierarchy())
        {
            BuildTownArea();
            BuildExteriorCourtyard();
            BuildInteriorPalace();
            BuildUpperFloorArea();
            BuildShopInteriorsArea();
            BuildYoungAether();
            BuildYoungElora();
        }

        SyncWaypointsAndBoundsFromHierarchy();
        BindTownNpcCatalogue();
        BindInteractiveEnvironment();
        BuildHUD();
        SetupAudio();

        storyStep = 0;
        townIsSunset = false;
        townSunsetRatio = 0f;

        if (playerTr != null)
            playerTr.position = new Vector3(townSpawnPos.x, townSpawnPos.y, 0f);
        if (eloraTr != null)
            eloraTr.position = new Vector3(townSpawnPos.x + 0.95f, townSpawnPos.y, 0f);
        eloraFollowingPlayer = true;
        eloraFlankOffset = new Vector2(0.95f, 0.0f);
        if (eloraPromptMarker != null)
            eloraPromptMarker.SetActive(false);
        if (townGateBeaconMarker != null)
            townGateBeaconMarker.SetActive(false);
        if (gateBeaconMarker != null)
            gateBeaconMarker.SetActive(false);
        if (riftVortexRoot != null)
            riftVortexRoot.SetActive(false);

        SetZoneActive(0, instant: true);
        if (mainCam != null && playerTr != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 0);

        StartCoroutine(OpeningSequenceRoutine());
    }

    private void HidePreplacedPalaceIfAny()
    {
        var a0 = townRoot       != null ? townRoot       : GameObject.Find("Area0_KotaAsteria");
        var a1 = courtyardRoot  != null ? courtyardRoot  : GameObject.Find("Area1_HalamanIstana");
        var a2 = interiorRoot   != null ? interiorRoot   : GameObject.Find("Area2_DalamIstana");
        var a3 = upperFloorRoot != null ? upperFloorRoot : GameObject.Find("Area3_LorongDanKamar");
        var a4 = shopsRoot      != null ? shopsRoot      : GameObject.Find("Area4_TokoKota");
        var p  = playerTr      != null ? playerTr.gameObject : GameObject.Find("YoungAether");
        var e  = eloraTr       != null ? eloraTr.gameObject  : GameObject.Find("YoungElora");
        var m  = GameObject.Find("Palace_AmbientMotes");
        if (a0 != null) a0.SetActive(false);
        if (a1 != null) a1.SetActive(false);
        if (a2 != null) a2.SetActive(false);
        if (a3 != null) a3.SetActive(false);
        if (a4 != null) a4.SetActive(false);
        if (p != null) p.SetActive(false);
        if (e != null) e.SetActive(false);
        if (m != null) m.SetActive(false);
    }

    private void SetupCamera()
    {
        mainCam = Camera.main;
        if (mainCam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            mainCam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        if (mainCam.orthographicSize < 3.5f || mainCam.orthographicSize > 5.2f)
            mainCam.orthographicSize = 4.6f;
        mainCam.backgroundColor = new Color(0.08f, 0.05f, 0.16f, 1f);
    }

    private void LoadCharacterSprites()
    {
        aetherDirs = Load4DirFrames("aether_chibi", "Story/Childhood/Chars/aether_kid_chibi");
        eloraDirs  = Load4DirFrames("elora_chibi",  "Story/Childhood/Chars/elora_kid_chibi");

        sprAetherFront = aetherDirs[0][0];
        sprEloraFront  = eloraDirs[0][0];
        sprDuoHeadpat  = Resources.Load<Sprite>("Story/Childhood/Chars/duo_headpat");
        sprDuoSparring = Resources.Load<Sprite>("Story/Childhood/Chars/duo_sparring");
        sprDuoSitting  = Resources.Load<Sprite>("Story/Childhood/Chars/duo_sitting");

        duoSparringFrames    = LoadSpriteSeries("Chars", "duo_sparring",      3, sprDuoSparring);
        duoHeadpatFrames     = LoadSpriteSeries("Chars", "duo_headpat",       2, sprDuoHeadpat);
        duoSleepBedFrames    = LoadSpriteSeries("Chars", "duo_sleep_bed",     2, sprDuoSitting);
        duoEatBreadFrames    = LoadSpriteSeries("Chars", "duo_eat_bread",     2, sprDuoSitting);
        duoShieldEloraFrames = LoadSpriteSeries("Chars", "duo_shield_elora",  2, null);
        eloraVortexFrames    = LoadSpriteSeries("Chars", "elora_vortex_pull", 3, sprEloraFront);
        aetherReachFrames    = LoadSpriteSeries("Chars", "aether_reach",      2, sprAetherFront);

        sprEloraOverHappy    = Resources.Load<Sprite>("Story/Childhood/Chars/elora_over_happy");
        sprEloraOverPoint    = Resources.Load<Sprite>("Story/Childhood/Chars/elora_over_point");
        sprEloraOverSad      = Resources.Load<Sprite>("Story/Childhood/Chars/elora_over_sad");
        sprEloraOverSky      = Resources.Load<Sprite>("Story/Childhood/Chars/elora_over_sky");
        sprAetherOverSmile   = Resources.Load<Sprite>("Story/Childhood/Chars/aether_over_smile");
        sprAetherOverPoint   = Resources.Load<Sprite>("Story/Childhood/Chars/aether_over_point");
        sprAetherOverComfort = Resources.Load<Sprite>("Story/Childhood/Chars/aether_over_comfort");
        sprAetherOverSword   = Resources.Load<Sprite>("Story/Childhood/Chars/aether_over_sword");

        aetherSitFrames = new Sprite[]
        {
            Resources.Load<Sprite>("Story/Childhood/Chars/aether_chibi_sit_down_0") ?? sprAetherFront,
            Resources.Load<Sprite>("Story/Childhood/Chars/aether_chibi_sit_down_1") ?? sprAetherFront
        };
        eloraSitFrames = new Sprite[]
        {
            Resources.Load<Sprite>("Story/Childhood/Chars/elora_chibi_sit_down_0") ?? sprEloraFront,
            Resources.Load<Sprite>("Story/Childhood/Chars/elora_chibi_sit_down_1") ?? sprEloraFront
        };

        kusirWalkDirs  = Load4DirFrames("kusir_walk",  "Story/Childhood/Chars/kusir_wait");
        kusirDriveDirs = Load4DirFrames("kusir_drive", "Story/Childhood/Chars/kusir_wait");
        kusirSaluteSpr = Resources.Load<Sprite>("Story/Childhood/Chars/kusir_salute") ?? kusirWalkDirs[0][0];
        kusirWaveSpr   = Resources.Load<Sprite>("Story/Childhood/Chars/kusir_wave")   ?? kusirSaluteSpr;
        kusirWaitSpr   = Resources.Load<Sprite>("Story/Childhood/Chars/kusir_wait")   ?? kusirWalkDirs[0][0];

        Sprite baseRoyal = Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal");
        Sprite baseTown  = Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_side");
        royalCarriageSide = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_side_0") ?? baseRoyal, Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_side_1") ?? baseRoyal };
        royalCarriageDown = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_down_0") ?? baseRoyal, Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_down_1") ?? baseRoyal };
        royalCarriageUp   = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_up_0")   ?? baseRoyal, Resources.Load<Sprite>("Story/Childhood/Env/carriage_royal_up_1")   ?? baseRoyal };
        townCarriageSide  = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_side_0") ?? baseTown,  Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_side_1") ?? baseTown };
        townCarriageDown  = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_down_0") ?? baseTown,  Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_down_1") ?? baseTown };
        townCarriageUp    = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_up_0")   ?? baseTown,  Resources.Load<Sprite>("Story/Childhood/Town/town_carriage_up_1")   ?? baseTown };
        royalWheelFrontSpr = Resources.Load<Sprite>("Story/Childhood/Env/wheel_royal_front");
        royalWheelRearSpr  = Resources.Load<Sprite>("Story/Childhood/Env/wheel_royal_rear");
        townWheelFrontSpr  = Resources.Load<Sprite>("Story/Childhood/Town/wheel_town_front");
        townWheelRearSpr   = Resources.Load<Sprite>("Story/Childhood/Town/wheel_town_rear");

        Sprite rDef = Resources.Load<Sprite>("Story/Childhood/Chars/raja_down_0");
        Sprite qDef = Resources.Load<Sprite>("Story/Childhood/Chars/ratu_down_0");
        rajaSitIdleSpr = Resources.Load<Sprite>("Story/Childhood/Chars/raja_sit_idle") ?? rDef;
        ratuSitIdleSpr = Resources.Load<Sprite>("Story/Childhood/Chars/ratu_sit_idle") ?? qDef;
        rajaSitFrames = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Chars/raja_sit_down_0") ?? rDef, Resources.Load<Sprite>("Story/Childhood/Chars/raja_sit_down_1") ?? rDef };
        ratuSitFrames = new Sprite[] { Resources.Load<Sprite>("Story/Childhood/Chars/ratu_sit_down_0") ?? qDef, Resources.Load<Sprite>("Story/Childhood/Chars/ratu_sit_down_1") ?? qDef };
        rajaActionStandSpr = Resources.Load<Sprite>("Story/Childhood/Chars/raja_action_0") ?? rDef;
        rajaActionWaveSpr  = Resources.Load<Sprite>("Story/Childhood/Chars/raja_action_1") ?? rDef;
        ratuActionSceptSpr = Resources.Load<Sprite>("Story/Childhood/Chars/ratu_action_0") ?? qDef;
        ratuActionWaveSpr  = Resources.Load<Sprite>("Story/Childhood/Chars/ratu_action_1") ?? qDef;
        rajaDefendFrames   = LoadSpriteSeries("Chars", "raja_defend", 2, rajaActionStandSpr);
        ratuDefendFrames   = LoadSpriteSeries("Chars", "ratu_defend", 2, ratuActionSceptSpr);
    }

    private Sprite[] LoadSpriteSeries(string subFolder, string baseName, int count, Sprite fallback)
    {
        var list = new List<Sprite>(count);
        for (int i = 0; i < count; i++)
        {
            Sprite s = Resources.Load<Sprite>("Story/Childhood/" + subFolder + "/" + baseName + "_" + i);
            if (s != null) list.Add(s);
        }
        if (list.Count == 0 && fallback != null) list.Add(fallback);
        return list.ToArray();
    }

    private Sprite[][] Load4DirFrames(string prefix, string fallbackResource)
    {
        string[] dirKeys = { "down", "left", "right", "up" };
        Sprite fallback = Resources.Load<Sprite>(fallbackResource);
        var table = new Sprite[4][];
        for (int d = 0; d < 4; d++)
        {
            table[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                Sprite s = Resources.Load<Sprite>($"Story/Childhood/Chars/{prefix}_{dirKeys[d]}_{f}");
                table[d][f] = s != null ? s : (f > 0 && table[d][0] != null ? table[d][0] : fallback);
            }
        }
        return table;
    }

    // =========================================================================
    // HIERARCHY-FIRST BINDING (Menggunakan objek asli di Scene Hierarchy)
    // =========================================================================
    private bool TryBindSceneHierarchy()
    {
        if (townRoot == null)       townRoot       = GameObject.Find("Area0_KotaAsteria");
        if (courtyardRoot == null)  courtyardRoot  = GameObject.Find("Area1_HalamanIstana");
        if (interiorRoot == null)   interiorRoot   = GameObject.Find("Area2_DalamIstana");
        if (upperFloorRoot == null) upperFloorRoot = GameObject.Find("Area3_LorongDanKamar");
        if (shopsRoot == null)      shopsRoot      = GameObject.Find("Area4_TokoKota");
        if (courtyardRoot == null || interiorRoot == null) return false;
        if (townRoot == null) BuildTownArea();
        if (upperFloorRoot == null) BuildUpperFloorArea();
        if (shopsRoot == null) BuildShopInteriorsArea();

        Transform tSky = townRoot.transform.Find("TownSky");
        if (tSky != null) townSkyTintSr = tSky.GetComponent<SpriteRenderer>();
        Transform tVeil = townRoot.transform.Find("TownSunsetVeil");
        if (tVeil != null) townSunsetVeilSr = tVeil.GetComponent<SpriteRenderer>();

        Transform extSky = courtyardRoot.transform.Find("ExteriorSky");
        if (extSky != null) exteriorSkyTintSr = extSky.GetComponent<SpriteRenderer>();

        Transform intBg = interiorRoot.transform.Find("InteriorDarkBackdrop");
        if (intBg != null) interiorBackdropSr = intBg.GetComponent<SpriteRenderer>();

        if (playerTr == null)
        {
            var pGo = GameObject.Find("YoungAether");
            if (pGo != null) playerTr = pGo.transform;
        }
        if (playerTr == null) BuildYoungAether();
        else
        {
            playerBaseScale = playerTr.localScale;
            playerSr = playerTr.GetComponent<SpriteRenderer>();
            if (playerSr != null && playerSr.sprite == null) playerSr.sprite = sprAetherFront;

            playerRb = playerTr.GetComponent<Rigidbody2D>();
            if (playerRb == null) playerRb = playerTr.gameObject.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.gravityScale = 0f;
            playerRb.drag = 8f;
            playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = playerTr.GetComponent<Collider2D>();
            if (col == null)
            {
                var c = playerTr.gameObject.AddComponent<CircleCollider2D>();
                c.offset = new Vector2(0f, -0.78f);
                c.radius = 0.34f;
                col = c;
            }
            playerCol = col;
            playerYs = playerTr.GetComponent<YSortSprite>();
        }

        if (eloraTr == null)
        {
            var eGo = GameObject.Find("YoungElora");
            if (eGo != null) eloraTr = eGo.transform;
        }
        if (eloraTr == null) BuildYoungElora();
        else
        {
            eloraBaseScale = eloraTr.localScale;
            eloraSr = eloraTr.GetComponent<SpriteRenderer>();
            if (eloraSr != null && eloraSr.sprite == null) eloraSr.sprite = sprEloraFront;
            eloraYs = eloraTr.GetComponent<YSortSprite>();
            Transform mk = eloraTr.Find("Marker_Talk");
            eloraPromptMarker = mk != null
                ? EnsureWorldMarkerText(mk.gameObject, "[ ! BICARA ]", 3.0f, 200)
                : CreateWorldMarker(eloraTr, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
        }

        if (townGateBeaconMarker == null && townRoot != null)
        {
            Transform tb = townRoot.transform.Find("Town_EastGate/TownGate_EnterMarker")
                        ?? townRoot.transform.Find("TownGate_EnterMarker");
            if (tb != null) townGateBeaconMarker = tb.gameObject;
        }
        if (townGateBeaconMarker != null)
            townGateBeaconMarker = EnsureWorldMarkerText(townGateBeaconMarker, "Menuju Halaman Istana", 3.6f, 220);
        else if (townRoot != null)
            townGateBeaconMarker = CreateWorldMarker(townRoot.transform, "TownGate_EnterMarker", "Menuju Halaman Istana", new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.5f, 0f), 3.6f, 220);

        if (gateBeaconMarker == null)
        {
            Transform gb = courtyardRoot.transform.Find("Walls_And_CastleKeep/KeepGate_EnterMarker")
                        ?? courtyardRoot.transform.Find("KeepGate_EnterMarker");
            if (gb != null) gateBeaconMarker = gb.gameObject;
        }
        if (gateBeaconMarker != null)
            gateBeaconMarker = EnsureWorldMarkerText(gateBeaconMarker, "Masuk ke Dalam Istana", 3.6f, 220);
        else
            gateBeaconMarker = CreateWorldMarker(courtyardRoot.transform, "KeepGate_EnterMarker", "Masuk ke Dalam Istana", new Vector3(0f, 5.4f, 0f), 3.6f, 220);

        if (riftVortexRoot == null)
        {
            Transform rv = interiorRoot.transform.Find("Throne_CataclysmRift");
            if (rv != null) riftVortexRoot = rv.gameObject;
        }
        if (riftVortexRoot != null)
        {
            foreach (Transform ch in riftVortexRoot.transform)
                riftSpins.Add(ch);
        }

        pulseGlows.Clear();
        CollectPulseGlows(townRoot.transform);
        CollectPulseGlows(courtyardRoot.transform);
        CollectPulseGlows(interiorRoot.transform);
        if (upperFloorRoot != null) CollectPulseGlows(upperFloorRoot.transform);
        if (shopsRoot != null)      CollectPulseGlows(shopsRoot.transform);

        Transform sUpMk = interiorRoot.transform.Find("EastWing_GrandStair/StairUp_EnterMarker");
        stairUpMarker = sUpMk != null
            ? EnsureWorldMarkerText(sUpMk.gameObject, "[ NAIK KE LORONG & KAMAR ]", 3.1f, 220)
            : CreateWorldMarker(interiorRoot.transform, "StairUp_EnterMarker", "[ NAIK KE LORONG & KAMAR ]", new Vector3(14.9f, 6.05f, 0f), 3.1f, 220);

        Transform sFoyMk = interiorRoot.transform.Find("Luxury_Entry_Foyer/EntrySouth_ExitMarker");
        if (sFoyMk != null) EnsureWorldMarkerText(sFoyMk.gameObject, "[ KELUAR KE HALAMAN ]", 2.9f, 220);

        if (upperFloorRoot != null)
        {
            Transform sDnMk = upperFloorRoot.transform.Find("Corridor_Walls_And_Decor/StairDown_ExitMarker");
            stairDownMarker = sDnMk != null
                ? EnsureWorldMarkerText(sDnMk.gameObject, "[ TURUN KE RUANG TAHTA ]", 3.1f, 220)
                : CreateWorldMarker(upperFloorRoot.transform, "StairDown_ExitMarker", "[ TURUN KE RUANG TAHTA ]", new Vector3(0.0f, -6.55f, 0f), 3.1f, 220);

            Transform sgAe = upperFloorRoot.transform.Find("Corridor_Walls_And_Decor/Sign_RoomAether");
            if (sgAe != null) EnsureWorldMarkerText(sgAe.gameObject, "KAMAR AETHER", 2.5f, 220);
            Transform sgEl = upperFloorRoot.transform.Find("Corridor_Walls_And_Decor/Sign_RoomElora");
            if (sgEl != null) EnsureWorldMarkerText(sgEl.gameObject, "KAMAR ELORA", 2.5f, 220);
        }

        if (shopsRoot != null)
        {
            for (int si = 0; si < TownShopPortals.Length; si++)
            {
                Transform rmTr = shopsRoot.transform.Find($"Shop_{si}_Room");
                if (rmTr == null) continue;
                Transform tSign = rmTr.Find($"Shop{si}_TitleSign");
                if (tSign != null) EnsureWorldMarkerText(tSign.gameObject, TownShopPortals[si].title.ToUpperInvariant(), 2.5f, 220);
                Transform eSign = rmTr.Find($"Shop{si}_ExitMarker");
                if (eSign != null) EnsureWorldMarkerText(eSign.gameObject, "[ KELUAR KE KOTA ]", 2.8f, 220);
            }
        }

        if (townRoot != null)
        {
            string[] doorShortNames = {
                "TOKO ROTI", "DAPUR KUE", "BUTIK BUNGA", "GALERI PERMATA",
                "PANDAI BESI", "KEDIAMAN BARAT", "PAVILIUN MENARA", "KATEDRAL BINTANG"
            };
            Transform sq = townRoot.transform.Find("South_Quarter_Blocks");
            Transform nq = townRoot.transform.Find("North_Quarter_Blocks");
            for (int di = 0; di < doorShortNames.Length; di++)
            {
                Transform parentTr = di >= 4 ? nq : sq;
                Transform signTr = parentTr != null ? parentTr.Find($"BuildingDoorSign_{di}") : null;
                if (signTr != null) EnsureWorldMarkerText(signTr.gameObject, doorShortNames[di], 2.15f, 215);
            }
        }

        motesRoot = GameObject.Find("Palace_AmbientMotes");
        if (motesRoot != null)
        {
            foreach (Transform mt in motesRoot.transform)
            {
                moteTransforms.Add(mt);
                moteBasePos.Add(mt.position);
            }
        }
        else
        {
            CreateAmbientMotes();
        }

        return true;
    }

    private void CollectPulseGlows(Transform root)
    {
        if (root == null) return;
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr != null && sr.gameObject.name.Contains("PropHalo"))
                pulseGlows.Add(sr);
        }
    }

    private void SyncWaypointsAndBoundsFromHierarchy()
    {
        var wpRoot = GameObject.Find("Story_Waypoints_And_Triggers");
        if (wpRoot == null) return;

        Transform t = wpRoot.transform;
        if (townSpawnTr == null)           townSpawnTr           = t.Find("Spawn_TownStart");
        if (spotMarketTr == null)          spotMarketTr          = t.Find("Spot_0_MarketPlay");
        if (spotNoblePlazaTr == null)      spotNoblePlazaTr      = t.Find("Spot_0b_NoblePlaza");
        if (triggerTownExitTr == null)     triggerTownExitTr     = t.Find("Trigger_EnterCourtyard");

        if (courtyardSpawnTr == null)      courtyardSpawnTr      = t.Find("Spawn_CourtyardStart");
        if (spotTrainingTr == null)        spotTrainingTr        = t.Find("Spot_1_TrainingYard");
        if (spotFountainTr == null)        spotFountainTr        = t.Find("Spot_2_FountainPlaza");
        if (triggerKeepEnterTr == null)    triggerKeepEnterTr    = t.Find("Trigger_EnterKeepGate");
        if (interiorSpawnTr == null)       interiorSpawnTr       = t.Find("Spawn_InteriorArrival");
        if (triggerInteriorExitTr == null) triggerInteriorExitTr = t.Find("Trigger_ExitToCourtyard");
        if (spotThroneTr == null)          spotThroneTr          = t.Find("Spot_3_ThroneRoom");

        if (townSpawnTr != null)           townSpawnPos          = townSpawnTr.position;
        if (spotMarketTr != null)          spotMarketPlay        = spotMarketTr.position;
        if (spotNoblePlazaTr != null)      spotNoblePlaza        = spotNoblePlazaTr.position;
        if (triggerTownExitTr != null)     townEastGateDoorPos   = triggerTownExitTr.position;

        if (courtyardSpawnTr != null)      courtyardSpawnPos     = courtyardSpawnTr.position;
        if (spotTrainingTr != null)        spotGardenTraining    = spotTrainingTr.position;
        if (spotFountainTr != null)        spotFountainPlaza     = spotFountainTr.position;
        if (triggerKeepEnterTr != null)    castleKeepDoorPos     = triggerKeepEnterTr.position;
        if (interiorSpawnTr != null)       interiorSpawnPos      = interiorSpawnTr.position;
        if (triggerInteriorExitTr != null) interiorSouthDoorPos  = triggerInteriorExitTr.position;
        if (spotThroneTr != null)          spotThroneRoom        = spotThroneTr.position;

        courtyardReturnPos = new Vector2(castleKeepDoorPos.x, castleKeepDoorPos.y - 1.6f);

        Transform tSw = t.Find("Bounds_Town_SW");
        Transform tNe = t.Find("Bounds_Town_NE");
        if (tSw != null && tNe != null)
        {
            townMinX = Mathf.Min(tSw.position.x, tNe.position.x);
            townMaxX = Mathf.Max(tSw.position.x, tNe.position.x);
            townMinY = Mathf.Min(tSw.position.y, tNe.position.y);
            townMaxY = Mathf.Max(tSw.position.y, tNe.position.y);
        }

        Transform outSw = t.Find("Bounds_Courtyard_SW");
        Transform outNe = t.Find("Bounds_Courtyard_NE");
        if (outSw != null && outNe != null)
        {
            outMinX = Mathf.Min(outSw.position.x, outNe.position.x);
            outMaxX = Mathf.Max(outSw.position.x, outNe.position.x);
            outMinY = Mathf.Min(outSw.position.y, outNe.position.y);
            outMaxY = Mathf.Max(outSw.position.y, outNe.position.y);
        }

        Transform inSw = t.Find("Bounds_Interior_SW");
        Transform inNe = t.Find("Bounds_Interior_NE");
        if (inSw != null && inNe != null)
        {
            inMinX = Mathf.Min(inSw.position.x, inNe.position.x);
            inMaxX = Mathf.Max(inSw.position.x, inNe.position.x);
            inMinY = Mathf.Min(inSw.position.y, inNe.position.y);
            inMaxY = Mathf.Max(inSw.position.y, inNe.position.y);
        }

        Transform trStUp  = t.Find("Trigger_StairUpToUpperFloor");
        Transform spUpCor = t.Find("Spawn_UpperCorridorStart");
        Transform trStDn  = t.Find("Trigger_StairDownToInterior");
        Transform spFromS = t.Find("Spawn_InteriorFromStairs");
        if (trStUp  != null) stairUpPos             = trStUp.position;
        if (spUpCor != null) upperCorridorSpawnPos  = spUpCor.position;
        if (trStDn  != null) stairDownPos           = trStDn.position;
        if (spFromS != null) interiorFromStairPos   = spFromS.position;

        Transform upSw = t.Find("Bounds_UpperFloor_SW");
        Transform upNe = t.Find("Bounds_UpperFloor_NE");
        if (upSw != null && upNe != null)
        {
            upMinX = Mathf.Min(upSw.position.x, upNe.position.x);
            upMaxX = Mathf.Max(upSw.position.x, upNe.position.x);
            upMinY = Mathf.Min(upSw.position.y, upNe.position.y);
            upMaxY = Mathf.Max(upSw.position.y, upNe.position.y);
        }
    }

    private void SetupAudio()
    {
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.volume = 0.42f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        bgmPalace = Resources.Load<AudioClip>("Audio/bgm_childhood_palace");
        bgmDarkCollapse = Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");
        sfxStep1 = Resources.Load<AudioClip>("PlayerAudio/walk_step_1");
        sfxStep2 = Resources.Load<AudioClip>("PlayerAudio/walk_step_2");
        sfxStep3 = Resources.Load<AudioClip>("PlayerAudio/walk_step_3");
        sfxDoor  = Resources.Load<AudioClip>("Audio/ui_click");
        sfxChime = Resources.Load<AudioClip>("Audio/star_2");
        sfxHop   = Resources.Load<AudioClip>("PlayerAudio/jump");
        sfxLand  = Resources.Load<AudioClip>("PlayerAudio/land");
        sfxSpar  = Resources.Load<AudioClip>("PlayerAudio/attack_1");
        sfxHit   = Resources.Load<AudioClip>("PlayerAudio/attack_hit");

        if (bgmPalace != null)
        {
            bgmSource.clip = bgmPalace;
            bgmSource.Play();
        }
    }

    private void PlayOneShotClip(AudioClip clip, float vol, float pitch = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, vol);
    }

    // =========================================================================
    // FALLBACK BUILDERS & TOWN NPC CATALOGUE
    // =========================================================================
    private struct TownNpcSpec
    {
        public string objName, displayName, portrait, prefix;
        public bool hasSideOnly, isGuard;
        public int zone;
        public float interactRadius;
        public Vector2 pos;
        public float scale;
        public Color badge;
        public string[] dayLines, sunsetLines;
        public Vector2[] route;
        public float moveSpeed, pauseDuration;
        public int pauseDir;
    }

    private void BindTownNpcCatalogue()
    {
        townNpcs.Clear();
        if (townRoot == null) return;

        Transform npcParent = townRoot.transform.Find("Town_NPCs");
        if (npcParent == null)
        {
            var np = new GameObject("Town_NPCs");
            np.transform.SetParent(townRoot.transform, false);
            npcParent = np.transform;
        }

        if (npcTalkPrompt == null)
            npcTalkPrompt = CreateWorldMarker(transform, "Npc_InteractPrompt", "[E] Bicara", Vector3.zero, 3.2f, 215);
        npcTalkPrompt.SetActive(false);

        Color cBaker   = new Color(0.92f, 0.78f, 0.48f, 1f);
        Color cFlorist = new Color(0.92f, 0.72f, 0.74f, 1f);
        Color cCitizen = new Color(0.78f, 0.86f, 0.92f, 1f);
        Color cGuard   = new Color(0.78f, 0.80f, 0.88f, 1f);

        var specs = new TownNpcSpec[]
        {
            new TownNpcSpec {
                objName="NPC_Guard_Spear_SouthL", displayName="Prajurit Tombak Gerbang Selatan", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, pos=new Vector2(-3.2f, -17.2f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-4.6f, -17.2f), new Vector2(-2.2f, -17.2f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Selamat datang kembali ke dalam Tembok Kota Asteria, Pangeran Aether!", "Jalan utama ini lurus menuju Alun-Alun Air Mancur di pusat kota dan Gerbang Istana di utara." },
                sunsetLines=new[]{ "Gerbang Selatan mulai ditutup untuk senja sore. Silakan naik lurus ke Gerbang Istana di utara, Pangeran!" }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Shield_SouthR", displayName="Prajurit Perisai Gerbang Selatan", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, pos=new Vector2(3.2f, -17.2f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(4.6f, -17.2f), new Vector2(2.2f, -17.2f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Di sisi kiri kota terdapat Kawasan Bangsawan dan Kafilah Barat; di sisi kanan adalah Alun-Alun Pasar dan Pengrajin." },
                sunsetLines=new[]{ "Sudah sore hari, Tuan Muda. Semoga berjalan-jalan di kota hari ini menyenangkan!" }
            },
            new TownNpcSpec {
                objName="NPC_TownBoy", displayName="Anak Alun-Alun Tengah", portrait="Story/Childhood/Town/portrait_town_boy",
                prefix="npc_town_boy", hasSideOnly=false, isGuard=false, pos=new Vector2(-2.8f, -2.2f), scale=1.34f, badge=cCitizen,
                route=new[]{ new Vector2(-3.2f, -2.0f), new Vector2(-3.2f, -6.2f), new Vector2(3.2f, -6.2f), new Vector2(3.2f, -2.0f) }, moveSpeed=1.75f, pauseDuration=1.2f, pauseDir=0,
                dayLines=new[]{ "Pangeran Aether! Air mancur di pusat kota ini membagi seluruh empat penjuru jalan Asteria dengan rapi!", "Aku paling suka melihat pasar timur yang penuh tenda bunga dan roti manis!" },
                sunsetLines=new[]{ "Sebentar lagi sore gelap nih! Ibuku nyuruh aku cepat pulang dari alun-alun." }
            },
            new TownNpcSpec {
                objName="NPC_TownWoman", displayName="Nyonya Alun-Alun Pusat", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(-5.2f, 1.8f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(-5.2f, 1.8f), new Vector2(-2.6f, 1.8f), new Vector2(-2.6f, -1.0f), new Vector2(-2.6f, 1.8f) }, moveSpeed=1.15f, pauseDuration=2.4f, pauseDir=2,
                dayLines=new[]{ "Betapa indahnya tata kota Kerajaan Asteria saat dilihat dari Alun-Alun Tengah... rapi, sejuk, dan damai." },
                sunsetLines=new[]{ "Ketika senja jatuh, lentera marmer di sepanjang poros utara-selatan menyala bagai bintang jatuh ke bumi." }
            },
            new TownNpcSpec {
                objName="NPC_MarketShopper_W1", displayName="Nyonya Pembeli Roti", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(-11.5f, -14.6f), scale=1.60f, badge=cBaker,
                route=new[]{ new Vector2(-11.8f, -14.8f), new Vector2(-8.6f, -14.8f), new Vector2(-8.6f, -16.2f), new Vector2(-11.8f, -16.2f) }, moveSpeed=1.15f, pauseDuration=2.2f, pauseDir=3,
                dayLines=new[]{ "Harum roti madu Pak Bram dari dalam Toko Roti Utama terasa sampai jalan raya selatan!", "Kudengar di dalam toko juga bisa mencicipi roti segar hangat lho, Pangeran!" },
                sunsetLines=new[]{ "Waktunya bawa pulang sebungkus roti untuk makan malam keluarga sebelum gerbang ditutup!" }
            },
            new TownNpcSpec {
                objName="NPC_MarketShopper_W2", displayName="Warga Pasar Barat", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(-14.2f, -14.6f), scale=1.65f, badge=cBaker,
                route=new[]{ new Vector2(-15.0f, -14.6f), new Vector2(-13.2f, -14.6f) }, moveSpeed=1.10f, pauseDuration=2.5f, pauseDir=3,
                dayLines=new[]{ "Silakan masuk ke Toko Roti Utama atau Dapur Kue Barat di ujung blok sana, Tuan Muda!" },
                sunsetLines=new[]{ "Hari mulai sore, jangan lupa membawa pulang Putri Elora sebelum malam turun." }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_WestTrade", displayName="Kepala Kafilah Barat", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(-24.8f, -14.8f), scale=1.65f, badge=cCitizen,
                route=new[]{ new Vector2(-24.2f, -14.8f), new Vector2(-28.4f, -14.8f) }, moveSpeed=1.20f, pauseDuration=2.6f, pauseDir=3,
                dayLines=new[]{ "Kereta barang kami baru tiba dari gerbang luar, siap menyuplai bahan pangan ke seluruh distrik!" },
                sunsetLines=new[]{ "Semua gerobak kuda telah dirapikan sebelum petang. Selamat kembali ke istana, Pangeran!" }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_NobleNW", displayName="Penjaga Taman Bangsawan", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(-11.4f, 2.0f), scale=1.65f, badge=cFlorist,
                route=new[]{ new Vector2(-14.6f, 2.0f), new Vector2(-8.2f, 2.0f), new Vector2(-8.2f, 0.2f), new Vector2(-14.6f, 0.2f) }, moveSpeed=1.18f, pauseDuration=2.2f, pauseDir=3,
                dayLines=new[]{ "Kediaman Menara Teratai dan Kediaman Barat terbuka untuk keluarga istana jika Pangeran & Putri ingin singgah!" },
                sunsetLines=new[]{ "Dari taman atas ini, menara istana di utara tampak berkilau keemasan saat senja." }
            },
            new TownNpcSpec {
                objName="NPC_MarketShopper_E1", displayName="Nona Pengunjung Pasar", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(9.2f, -14.8f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(7.6f, -14.8f), new Vector2(10.8f, -14.8f), new Vector2(10.8f, -16.4f), new Vector2(7.6f, -16.4f) }, moveSpeed=1.18f, pauseDuration=2.2f, pauseDir=3,
                dayLines=new[]{ "Butik Bunga & Pita milik Nona Lily di depan sana lagi memajang pita sutra ungu kesukaan Putri Elora!" },
                sunsetLines=new[]{ "Sore telah tiba, bunga-bunga di halaman luar dirapikan sebelum malam menyapa." }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_Pottery", displayName="Pedagang Permata & Keramik", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(14.5f, -14.8f), scale=1.65f, badge=cBaker,
                route=new[]{ new Vector2(13.2f, -14.8f), new Vector2(14.8f, -14.8f) }, moveSpeed=1.10f, pauseDuration=2.6f, pauseDir=3,
                dayLines=new[]{ "Kotak perhiasan dan guci biru di sisi timur pasar ini dikirim langsung ke ruang perjamuan istana." },
                sunsetLines=new[]{ "Saat langit sore berubah oranye, permata di etalase ini berkilau indah sekali." }
            },
            new TownNpcSpec {
                objName="NPC_TownWoman_EastPlaza", displayName="Warga Plaza Katedral Timur", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(11.4f, 2.0f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(9.2f, 2.0f), new Vector2(13.6f, 2.0f) }, moveSpeed=1.15f, pauseDuration=2.5f, pauseDir=3,
                dayLines=new[]{ "Alun-Alun Katedral dan Rumah Agung di sisi timur laut ini menjadi tempat warga berdoa untuk kedamaian Asteria." },
                sunsetLines=new[]{ "Semoga doa di malam hari ini selalu melindungi keluarga kerajaan." }
            },
            new TownNpcSpec {
                objName="NPC_TownBoy_East", displayName="Anak Latihan Timur", portrait="Story/Childhood/Town/portrait_town_boy",
                prefix="npc_town_boy", hasSideOnly=false, isGuard=false, pos=new Vector2(25.2f, 1.8f), scale=1.34f, badge=cCitizen,
                route=new[]{ new Vector2(24.6f, 1.8f), new Vector2(29.2f, 1.8f) }, moveSpeed=1.75f, pauseDuration=1.5f, pauseDir=3,
                dayLines=new[]{ "Lihat lapangan tempa & zirah di distrik timur laut ini! Rapi banget berjejer di sebelah bengkel senjata!" },
                sunsetLines=new[]{ "Latihan sore udah selesai, aku mau pulang dulu ke blok timur!" }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Spear_Gate", displayName="Komandan Jaga Gerbang Istana", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, pos=new Vector2(-3.2f, 16.6f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-3.6f, 16.6f), new Vector2(-2.0f, 16.6f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Siap hormat, Pangeran Aether! Teras Utara langsung menghadap gerbang Halaman Istana Asteria.", "Silakan berkeliling menikmati kota dulu bersama Putri Elora sampai puas!" },
                sunsetLines=new[]{ "Sudah sore, Pangeran! Gerbang menuju Halaman Istana di puncak tangga utara siap menyambut kepulangan Yang Mulia berdua." }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Shield_Gate", displayName="Prajurit Perisai Teras Istana", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, pos=new Vector2(3.2f, 16.6f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(3.6f, 16.6f), new Vector2(2.0f, 16.6f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Selama perisai kami berdiri di Teras Utara ini, seluruh kota di bawah benteng terjaga penuh." },
                sunsetLines=new[]{ "Senja telah tiba, Tuan Muda. Silakan naik menuju Halaman Istana di sebelah utara." }
            }
        };

        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            RegisterTownNpc(npcParent, s);
        }

        if (shopsRoot != null)
        {
            Transform shopNpcParent = shopsRoot.transform.Find("Shop_NPCs");
            if (shopNpcParent == null)
            {
                var snp = new GameObject("Shop_NPCs");
                snp.transform.SetParent(shopsRoot.transform, false);
                shopNpcParent = snp.transform;
            }

            var shopSpecs = new TownNpcSpec[]
            {
                new TownNpcSpec {
                    objName="ShopNPC_0", displayName="Pak Bram - Pemilik Toko Roti", portrait="Story/Childhood/Town/portrait_town_man",
                    prefix="npc_baker", hasSideOnly=true, isGuard=false, zone=4, interactRadius=3.05f, pos=new Vector2(-0.15f, 2.40f), scale=2.25f, badge=cBaker,
                    route=new[]{ new Vector2(-0.15f, 2.40f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Selamat datang di Toko Roti Utama, Pangeran Aether dan Putri Elora! Roti brioche madu dan pai apel baru saja keluar dari tungku!",
                        "Putri Elora sering tersenyum hanya karena aroma roti hangat... ingatlah rasa hangat hari ini, karena waktu berjalan jauh lebih cepat dari yang kita kira."
                    },
                    sunsetLines=new[]{
                        "Sore telah tiba dan tungku sudah kami kecilkan. Bawalah sebungkus roti hangat ini untuk dimakan di ruang keluarga istana!"
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_1", displayName="Bibi Clara - Ahli Kue Manis", portrait="Story/Childhood/Town/portrait_town_woman",
                    prefix="npc_bread_woman", hasSideOnly=true, isGuard=false, zone=4, interactRadius=3.05f, pos=new Vector2(23.35f, 2.40f), scale=2.18f, badge=cBaker,
                    route=new[]{ new Vector2(23.35f, 2.40f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Silakan duduk santai di bangku sudut, Yang Mulia! Gandum kiriman kafilah barat pagi ini harum sekali.",
                        "Adik perempuanmu tumbuh begitu ceria di sisimu, Aether. Jangan pernah lepaskan genggaman tangannya saat badai datang nanti."
                    },
                    sunsetLines=new[]{
                        "Senja mewarnai distrik barat dengan emas. Hati-hati di jalan menuju bukit istana ya, Pangeran dan Putri."
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_2", displayName="Nona Lily - Pemilik Butik Bunga", portrait="Story/Childhood/Town/portrait_town_woman",
                    prefix="npc_florist", hasSideOnly=false, isGuard=false, zone=4, interactRadius=3.05f, pos=new Vector2(48.0f, 2.38f), scale=2.75f, badge=cFlorist,
                    route=new[]{ new Vector2(48.0f, 2.38f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Selamat datang di Butik Bunga & Pita! Lihat pita sutra ungu di meja pajangan ini, warnanya cocok sekali dengan rambut Putri Elora!",
                        "Bunga terindah sekalipun mekar bukan untuk selamanya, tapi keindahannya tinggal selamanya dalam ingatan yang kita jaga."
                    },
                    sunsetLines=new[]{
                        "Kelopak lavender mulai menutup saat petang. Jangan lupa mampir lagi besok ya, Putri Elora!"
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_3", displayName="Tuan Dorian - Kolektor Permata", portrait="Story/Childhood/Town/portrait_town_man",
                    prefix="npc_town_man", hasSideOnly=false, isGuard=false, zone=4, interactRadius=3.05f, pos=new Vector2(72.0f, 2.38f), scale=1.65f, badge=cBaker,
                    route=new[]{ new Vector2(72.0f, 2.38f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Hormat saya, Pangeran Aether! Galeri ini menyimpan keramik biru istana dan permata safir bintang dari tambang utara.",
                        "Batu permata hanya terbentuk lewat tekanan berat bertahun-tahun... persis seperti jiwa seorang raja sejati yang ditempa takdir."
                    },
                    sunsetLines=new[]{
                        "Etalase kaca segera kami kunci untuk malam hari. Cahaya permata ini tak sebanding dengan damainya Asteria petang ini."
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_4", displayName="Garrick - Pandai Besi Istana", portrait="Story/Childhood/Town/portrait_guard_shield",
                    prefix="npc_blacksmith", hasSideOnly=false, isGuard=false, zone=4, interactRadius=3.05f, pos=new Vector2(95.60f, 2.35f), scale=1.74f, badge=cGuard,
                    route=new[]{ new Vector2(95.60f, 2.35f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Haha! Lihat Pangeran Kecil kita memeriksa bilah besi dan perisai zirah kerajaan! Suatu hari nanti tanganmu akan memegang pedang pelindung Asteria.",
                        "Ingat pesan orang tua ini, Aether: pedang terkuat bukan ditempa untuk melukai siapa pun, melainkan agar yang kau sayangi bisa tersenyum tanpa takut."
                    },
                    sunsetLines=new[]{
                        "Bara tungku menempa baja sampai merah menyala di senja hari. Kembali ke istana sebelum gelap, Pangeran!"
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_5", displayName="Lord Valen - Tuan Rumah Barat", portrait="Story/Childhood/Town/portrait_town_man",
                    prefix="npc_town_man", hasSideOnly=false, isGuard=false, zone=4, interactRadius=2.65f, pos=new Vector2(121.85f, 1.25f), scale=1.65f, badge=cCitizen,
                    route=new[]{ new Vector2(121.85f, 1.25f), new Vector2(121.85f, -0.35f) }, moveSpeed=0.95f, pauseDuration=2.8f, pauseDir=0,
                    dayLines=new[]{
                        "Selamat datang di Kediaman Keluarga Barat, Pangeran Aether dan Putri Elora! Rumah kami selalu hangat terbuka untuk keluarga kerajaan.",
                        "Rumah bukan cuma empat dinding batu, Tuan Muda - rumah adalah siapa yang menunggumu pulang di balik pintu."
                    },
                    sunsetLines=new[]{
                        "Perapian kami nyalakan menyambut petang. Jangan terlalu lama di jalan nanti kemalaman ya, Yang Mulia."
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_5b", displayName="Nyonya Mira", portrait="Story/Childhood/Town/portrait_town_woman",
                    prefix="npc_town_woman", hasSideOnly=false, isGuard=false, zone=4, interactRadius=2.65f, pos=new Vector2(118.35f, 1.05f), scale=1.60f, badge=cFlorist,
                    route=new[]{ new Vector2(118.35f, 1.05f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Meja makan baru saja kami rapikan! Putri Elora terlihat makin tinggi dan anggun hari ini."
                    },
                    sunsetLines=new[]{
                        "Sampaikan salam hormat kami kepada Ayahanda Raja dan Ibunda Ratu di istana!"
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_6", displayName="Cendekiawan Cedric", portrait="Story/Childhood/Town/portrait_town_man",
                    prefix="npc_town_man", hasSideOnly=false, isGuard=false, zone=4, interactRadius=2.65f, pos=new Vector2(144.90f, 1.05f), scale=1.65f, badge=cCitizen,
                    route=new[]{ new Vector2(143.6f, 1.05f), new Vector2(145.6f, 1.05f) }, moveSpeed=0.95f, pauseDuration=2.5f, pauseDir=3,
                    dayLines=new[]{
                        "Di Paviliun Menara Barat ini aku mencatat sejarah kuno Asteria. Banyak kitab menyebut langit utara pernah retak ratusan tahun silam...",
                        "Ah, jangan pikirkan ramalan tua di hari yang indah ini, Pangeran. Nikmati masa mudamu bersama Putri Elora!"
                    },
                    sunsetLines=new[]{
                        "Lampu meja belajar segera kututup untuk sore hari. Cahaya terbaik buku selalu butuh waktu istirahat."
                    }
                },
                new TownNpcSpec {
                    objName="ShopNPC_7", displayName="Bibi Helena - Penjaga Katedral", portrait="Story/Childhood/Town/portrait_town_woman",
                    prefix="npc_town_woman", hasSideOnly=false, isGuard=false, zone=4, interactRadius=2.65f, pos=new Vector2(168.0f, 1.35f), scale=1.60f, badge=cFlorist,
                    route=new[]{ new Vector2(168.0f, 1.35f) }, moveSpeed=0.8f, pauseDuration=3.0f, pauseDir=0,
                    dayLines=new[]{
                        "Damai menyertai langkah kalian berdua di Paviliun Timur. Setiap lilin di sini dinyalakan untuk keselamatan seluruh warga Asteria."
                    },
                    sunsetLines=new[]{
                        "Senja hari terasa begitu syahdu dari balik jendela kaca biru. Semoga malam ini berjalan damai untuk istana."
                    }
                }
            };

            for (int i = 0; i < shopSpecs.Length; i++)
                RegisterTownNpc(shopNpcParent, shopSpecs[i]);
        }

        BindZoneNpcGroup(courtyardRoot, "Courtyard_NPCs", new[] {
            new TownNpcSpec {
                objName="NPC_Court_GuardL", displayName="Prajurit Gerbang Halaman Barat", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, zone=1, interactRadius=2.45f, pos=new Vector2(-2.2f, 1.2f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-2.4f, 1.2f), new Vector2(-1.6f, 1.2f) }, moveSpeed=0.95f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Hormat penuh, Pangeran Aether dan Putri Elora! Lapangan latihan di sayap kiri serta air mancur timur baru saja dibersihkan." },
                sunsetLines=new[]{ "Gerbang Aula Tahta siap dibuka sebentar lagi, Yang Mulia. Raja & Ratu sudah menanti di dalam." }
            },
            new TownNpcSpec {
                objName="NPC_Court_GuardR", displayName="Komandan Perisai Halaman", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, zone=1, interactRadius=2.45f, pos=new Vector2(2.2f, 1.2f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(2.4f, 1.2f), new Vector2(1.6f, 1.2f) }, moveSpeed=0.95f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Selama perisai kami berdiri di depan gerbang kastil ini, tiada ancaman boleh mendekat." },
                sunsetLines=new[]{ "Selamat berlatih dan berjalan-jalan di halaman, Tuan Muda!" }
            },
            new TownNpcSpec {
                objName="NPC_Court_Trainee", displayName="Pengawal Muda Ksatria", portrait="Story/Childhood/Town/portrait_town_boy",
                prefix="npc_town_boy", hasSideOnly=false, isGuard=false, zone=1, interactRadius=2.25f, pos=new Vector2(-7.8f, -1.2f), scale=1.38f, badge=cCitizen,
                route=new[]{ new Vector2(-8.6f, -1.4f), new Vector2(-6.2f, -1.4f) }, moveSpeed=1.35f, pauseDuration=2.0f, pauseDir=3,
                dayLines=new[]{ "Pangeran Aether! Boneka latihan sebelah sini empuk banget buat latihan pedang kayu bareng Putri Elora!" },
                sunsetLines=new[]{ "Wah sudah petang! Aku harus membereskan rak tombak sebelum jaga malam." }
            },
            new TownNpcSpec {
                objName="NPC_Court_Gardener", displayName="Pengurus Taman Istana", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, zone=1, interactRadius=2.25f, pos=new Vector2(10.0f, -4.0f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(8.8f, -4.0f), new Vector2(15.2f, -4.0f) }, moveSpeed=1.10f, pauseDuration=2.4f, pauseDir=3,
                dayLines=new[]{ "Air Mancur Cahaya ini selalu bersinar paling lembut tepat menjelang petang untuk Putri Elora." },
                sunsetLines=new[]{ "Semua lentera taman baru saja kunyalakan." }
            }
        });

        BindZoneNpcGroup(interiorRoot, "Palace_NPCs", new[] {
            new TownNpcSpec {
                objName="NPC_Palace_GuardW", displayName="Pengawal Foyer Barat", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, zone=2, interactRadius=2.45f, pos=new Vector2(-2.5f, -11.4f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-2.5f, -11.4f) }, moveSpeed=0.9f, pauseDuration=3.0f, pauseDir=2,
                dayLines=new[]{ "Selamat datang pulang ke Aula Istana, Pangeran! Lurus terus melewati gerbang marmer menuju Ruang Tahta." },
                sunsetLines=new[]{ "Selamat datang pulang, Pangeran! Orang tua Yang Mulia telah menunggu di singgasana." }
            },
            new TownNpcSpec {
                objName="NPC_Palace_GuardE", displayName="Pengawal Foyer Timur", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, zone=2, interactRadius=2.45f, pos=new Vector2(2.5f, -11.4f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(2.5f, -11.4f) }, moveSpeed=0.9f, pauseDuration=3.0f, pauseDir=1,
                dayLines=new[]{ "Di lantai dua lewat tangga sayap timur terdapat kamar pribadi Pangeran dan Putri Elora." },
                sunsetLines=new[]{ "Jangan lupa mengunjungi kamar tidur di lantai atas kapan pun Tuan Muda mau!" }
            },
            new TownNpcSpec {
                objName="NPC_Palace_Chamberlain", displayName="Kepala Pengurus Istana", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, zone=2, interactRadius=2.35f, pos=new Vector2(5.4f, -3.5f), scale=1.65f, badge=cBaker,
                route=new[]{ new Vector2(5.4f, -3.5f), new Vector2(10.8f, -3.5f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Tangga menuju Lorong & Kamar Lantai Dua ada di sayap timur laut, Pangeran. Sedangkan Ruang Perjamuan di sayap kiri selalu siap!" },
                sunsetLines=new[]{ "Seluruh kamar di lantai atas sudah rapi wangi untuk peristirahatan malam ini." }
            },
            new TownNpcSpec {
                objName="NPC_Palace_Maid", displayName="Pelayan Ruang Perjamuan", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, zone=2, interactRadius=2.35f, pos=new Vector2(-9.4f, -2.0f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(-11.2f, -2.0f), new Vector2(-8.0f, -2.0f) }, moveSpeed=1.05f, pauseDuration=2.4f, pauseDir=3,
                dayLines=new[]{ "Jamuan sore akan segera disajikan di meja panjang sebelah sini! Pangeran & Putri boleh duduk kapan saja." },
                sunsetLines=new[]{ "Roti hangat dan teh lavender telah disiapkan di ruang perjamuan!" }
            }
        });

        BindZoneNpcGroup(upperFloorRoot, "Upper_NPCs", new[] {
            new TownNpcSpec {
                objName="NPC_Upper_Steward", displayName="Kepala Pelayan Kamar Atas", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, zone=3, interactRadius=2.45f, pos=new Vector2(6.2f, -1.5f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(3.6f, -1.5f), new Vector2(8.8f, -1.5f) }, moveSpeed=1.05f, pauseDuration=2.5f, pauseDir=3,
                dayLines=new[]{ "Kamar Pangeran Aether di sayap kiri dan Kamar Putri Elora di sayap kanan sudah dirapikan! Cobalah istirahat di ranjang atau baca buku di meja belajar." },
                sunsetLines=new[]{ "Perapian hangat di kamar Tuan Muda sudah dinyalakan. Nikmati waktu beristirahat sebelum turun ke Ruang Tahta." }
            }
        });
    }

    private void BindZoneNpcGroup(GameObject rootGo, string groupName, TownNpcSpec[] specs)
    {
        if (rootGo == null || specs == null) return;
        Transform parent = rootGo.transform.Find(groupName);
        if (parent == null)
        {
            var g = new GameObject(groupName);
            g.transform.SetParent(rootGo.transform, false);
            parent = g.transform;
        }
        for (int i = 0; i < specs.Length; i++)
            RegisterTownNpc(parent, specs[i]);
    }

    private void RegisterTownNpc(Transform npcParent, TownNpcSpec spec)
    {
        Transform tr = npcParent.Find(spec.objName);
        SpriteRenderer sr;
        Vector3 baseScale;
        if (tr == null)
        {
            var go = new GameObject(spec.objName);
            tr = go.transform;
            tr.SetParent(npcParent, false);
            tr.position = new Vector3(spec.pos.x, spec.pos.y, 0f);
            baseScale = new Vector3(spec.scale, spec.scale, 1f);
            tr.localScale = baseScale;
            sr = go.AddComponent<SpriteRenderer>();
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(-0.55f, 3, true);
        }
        else
        {
            sr = tr.GetComponent<SpriteRenderer>();
            if (sr == null) sr = tr.gameObject.AddComponent<SpriteRenderer>();
            baseScale = tr.localScale;
        }

        if (tr.GetComponent<Collider2D>() == null)
        {
            var npcCol = tr.gameObject.AddComponent<BoxCollider2D>();
            float sx = Mathf.Max(0.25f, Mathf.Abs(baseScale.x));
            float sy = Mathf.Max(0.25f, Mathf.Abs(baseScale.y));
            npcCol.offset = new Vector2(0f, -0.24f);
            npcCol.size = new Vector2(0.56f / sx, 0.36f / sy);
        }

        Sprite[][] dirs = new Sprite[4][];
        string[] dirKeys = spec.hasSideOnly
            ? new[] { "down", "side", "side", "up" }
            : new[] { "down", "left", "right", "up" };

        Sprite fallback = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_down_0");
        for (int d = 0; d < 4; d++)
        {
            dirs[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                Sprite loaded = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_{dirKeys[d]}_{f}");
                dirs[d][f] = loaded != null ? loaded : (f > 0 && dirs[d][0] != null ? dirs[d][0] : fallback);
            }
        }
        if (sr.sprite == null && fallback != null) sr.sprite = fallback;

        Sprite saluteSpr = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_salute");
        if (saluteSpr == null)
            saluteSpr = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_action_2");
        Sprite work0 = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_work_0");
        Sprite work1 = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_work_1");
        Sprite[] workArr = (work0 != null && work1 != null) ? new[] { work0, work1 } : null;

        townNpcs.Add(new TownNpcEntry
        {
            id = spec.objName,
            displayName = spec.displayName,
            portraitResource = spec.portrait,
            badgeColor = spec.badge,
            tr = tr,
            sr = sr,
            baseScale = baseScale,
            spritePrefix = spec.prefix,
            hasSideOnly = spec.hasSideOnly,
            isGuard = spec.isGuard,
            zone = spec.zone,
            interactRadius = spec.interactRadius > 0f ? spec.interactRadius : 2.15f,
            animOffset = townNpcs.Count * 0.65f,
            dayLines = spec.dayLines,
            sunsetLines = spec.sunsetLines,
            dirFrames = dirs,
            saluteSprite = saluteSpr,
            workFrames = workArr,
            saluteTimer = 0f,
            route = spec.route,
            moveSpeed = spec.moveSpeed > 0f ? spec.moveSpeed : 1.1f,
            pauseDuration = spec.pauseDuration > 0f ? spec.pauseDuration : 2.2f,
            pauseDir = spec.pauseDir,
            wpIndex = townNpcs.Count % (spec.route != null && spec.route.Length > 0 ? spec.route.Length : 1),
            waitTimer = (townNpcs.Count % 4) * 0.55f,
            facingDir = spec.pauseDir,
            walkPhase = townNpcs.Count * 0.9f,
            logicalPos = new Vector2(tr.position.x, tr.position.y)
        });
    }

    private void BuildTownArea()
    {
        townRoot = new GameObject("Area0_KotaAsteria");
        Transform root = townRoot.transform;

        var skyGo = new GameObject("TownSky");
        skyGo.transform.SetParent(root, false);
        skyGo.transform.position = new Vector3(0f, 0f, 5f);
        skyGo.transform.localScale = new Vector3(130f, 68f, 1f);
        townSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        townSkyTintSr.sprite = CreateSolidSprite();
        townSkyTintSr.color = new Color(0.56f, 0.78f, 0.96f, 1f);
        townSkyTintSr.sortingOrder = -500;

        var veilGo = new GameObject("TownSunsetVeil");
        veilGo.transform.SetParent(root, false);
        veilGo.transform.position = new Vector3(0f, 0f, -1f);
        veilGo.transform.localScale = new Vector3(130f, 68f, 1f);
        townSunsetVeilSr = veilGo.AddComponent<SpriteRenderer>();
        townSunsetVeilSr.sprite = CreateSolidSprite();
        townSunsetVeilSr.color = new Color(1f, 0.46f, 0.12f, 0f);
        townSunsetVeilSr.sortingOrder = 175;

        Sprite tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileCross  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crossroad");
        Sprite tileCrest  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");
        Sprite tileMarble = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        for (int ix = -9; ix <= 5; ix++)
        {
            float gx = ix * 3.15f;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * 2.75f - 0.65f;
                Sprite spr = ix >= 1 && tileMarble != null ? tileMarble : tileCobble;
                if (ix == -4 && iy == 0 && tileCross != null) spr = tileCross;
                else if (ix == 3 && iy == 0 && tileCrest != null) spr = tileCrest;
                if (spr == null) continue;
                var tg = new GameObject("TownFloorTile");
                tg.transform.SetParent(root, false);
                tg.transform.position = new Vector3(gx, gy, 0f);
                tg.transform.localScale = new Vector3(3.15f, 3.15f, 1f);
                var tsr = tg.AddComponent<SpriteRenderer>();
                tsr.sprite = spr;
                tsr.sortingOrder = -420;
            }
        }

        // Pasar Barat & Bangunan (skala seimbang terhadap anak tinggi ~1.1 unit)
        SpawnEnvProp(root, "Bldg_Bakery",      "Story/Childhood/Town/bldg_bakery",       new Vector2(-14.6f,  4.8f), 2.25f, 0, true, -2.5f);
        SpawnEnvProp(root, "Bldg_FlowerShop",  "Story/Childhood/Town/bldg_flower_shop",  new Vector2( -5.2f,  4.9f), 2.15f, 0, true, -2.5f);
        SpawnEnvProp(root, "Bldg_PotteryShop", "Story/Childhood/Town/bldg_pottery_shop", new Vector2(-17.8f, -4.4f), 2.20f, 0, true, -2.1f);
        SpawnEnvProp(root, "Bldg_ArmoryShop",  "Story/Childhood/Town/bldg_armory_shop",  new Vector2( -7.4f, -4.6f), 2.25f, 0, true, -2.1f);
        SpawnEnvProp(root, "Bldg_ManorCity",   "Story/Childhood/Town/bldg_manor_city",   new Vector2(  4.5f,  4.8f), 2.35f, 0, true, -2.4f);
        SpawnEnvProp(root, "Bldg_ManorTower",  "Story/Childhood/Town/bldg_manor_tower",  new Vector2( 13.8f,  5.0f), 2.30f, 0, true, -2.6f);

        SpawnEnvProp(root, "Stall_Bakery",       "Story/Childhood/Town/stall_bakery",       new Vector2(-13.8f,  0.9f), 1.85f, 0, true, -0.95f);
        SpawnEnvProp(root, "Bakery_CounterPie",  "Story/Childhood/Town/bakery_counter_pie", new Vector2(-11.4f,  0.5f), 1.65f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bakery_Oven",        "Story/Childhood/Town/bakery_oven",        new Vector2(-17.2f,  1.2f), 1.65f, 0, true, -0.85f);
        SpawnEnvProp(root, "Sign_Bakery",        "Story/Childhood/Town/sign_bakery",        new Vector2(-16.1f,  0.2f), 1.65f, 0, true, -0.45f);
        SpawnEnvProp(root, "Stall_Flower",       "Story/Childhood/Town/stall_flower",       new Vector2( -4.6f,  1.0f), 1.85f, 0, true, -0.85f);
        SpawnEnvProp(root, "Flower_Cart",        "Story/Childhood/Town/flower_cart",        new Vector2( -1.8f,  0.6f), 1.70f, 0, true, -0.75f);
        SpawnEnvProp(root, "Flower_Trellis",     "Story/Childhood/Town/flower_trellis_arch",new Vector2( -7.8f,  1.2f), 1.95f, 0, true, -0.85f);
        SpawnEnvProp(root, "Fountain_Noble",     "Story/Childhood/Town/fountain_noble",     new Vector2(  8.8f,  0.4f), 2.45f, 0, true, -0.90f);
        SpawnEnvProp(root, "Gate_NobleGriffin",  "Story/Childhood/Town/gate_noble_griffin", new Vector2(  8.8f,  3.2f), 2.45f, 0, true, -0.85f);
        SpawnEnvProp(root, "Town_CarriageSide",  "Story/Childhood/Town/town_carriage_side", new Vector2( 11.8f, -5.8f), 2.15f, 0, true, -0.80f);
        SpawnEnvProp(root, "Town_WellRoof",      "Story/Childhood/Town/town_well_roof",     new Vector2( -1.2f, -3.2f), 2.10f, 0, true, -0.75f);
        SpawnEnvProp(root, "Town_NoticeBoard",   "Story/Childhood/Town/town_notice_board",  new Vector2(  2.6f,  1.5f), 2.00f, 0, true, -0.65f);

        SpawnGlowProp(root, "Town_Lamp_W", "Story/Childhood/Town/town_lamp_double", new Vector2(-18.5f, 1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnGlowProp(root, "Town_Lamp_C", "Story/Childhood/Town/town_lamp_double", new Vector2(  2.8f, -3.5f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnGlowProp(root, "Town_Lamp_E", "Story/Childhood/Town/town_lamp_double", new Vector2( 15.2f, 1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));

        // Kanal Sungai & Jembatan Batu Timur + Gerbang Kota -> Istana
        SpawnEnvProp(root, "Town_Moat_N",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f,  2.5f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Moat_M",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f, -1.3f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Moat_S",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f, -5.1f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Bridge_Main",  "Story/Childhood/Town/town_bridge_large", new Vector2(18.2f, -1.2f), 2.55f, -350, false);
        SpawnEnvProp(root, "Town_Bridge_South", "Story/Childhood/Town/town_bridge_stone", new Vector2(18.2f, -5.2f), 2.45f, -350, false);

        for (int ix = 6; ix <= 9; ix++)
        {
            for (int iy = -2; iy <= 1; iy++)
            {
                if (tileCobble == null) break;
                var tg = new GameObject("EastGateFloor");
                tg.transform.SetParent(root, false);
                tg.transform.position = new Vector3(ix * 3.15f, iy * 2.75f - 0.65f, 0f);
                tg.transform.localScale = new Vector3(3.15f, 3.15f, 1f);
                var tsr = tg.AddComponent<SpriteRenderer>();
                tsr.sprite = tileCobble;
                tsr.sortingOrder = -420;
            }
        }

        SpawnEnvProp(root, "Town_Wall_N",       "Story/Childhood/Town/town_wall_rampart", new Vector2(21.4f,  2.2f), 2.95f, -265, false);
        SpawnEnvProp(root, "Town_Gatehouse",    "Story/Childhood/Town/town_gatehouse",    new Vector2(24.6f,  2.0f), 3.15f, -260, false);
        SpawnEnvProp(root, "Town_Tower_R",      "Story/Childhood/Town/town_tower",        new Vector2(28.0f,  2.2f), 2.95f, -258, false);
        townGateBeaconMarker = CreateWorldMarker(root, "TownGate_EnterMarker", ">> PULANG KE HALAMAN ISTANA <<", new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.5f, 0f), 3.4f, 220);
        townGateBeaconMarker.SetActive(false);
    }

    private void BuildExteriorCourtyard()
    {
        courtyardRoot = new GameObject("Area1_HalamanIstana");
        Transform root = courtyardRoot.transform;

        var skyGo = new GameObject("ExteriorSky");
        skyGo.transform.SetParent(root, false);
        skyGo.transform.position = new Vector3(-0.5f, 1.5f, 5f);
        skyGo.transform.localScale = new Vector3(78f, 42f, 1f);
        exteriorSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        exteriorSkyTintSr.sprite = CreateSolidSprite();
        exteriorSkyTintSr.color = new Color(0.08f, 0.05f, 0.16f, 1f);
        exteriorSkyTintSr.sortingOrder = -500;

        Sprite tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_dark");
        if (tileCobble == null) tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileCrest  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_ornate");

        const float stepX = 2.98f;
        const float stepY = 2.46f;
        for (int ix = -9; ix <= 9; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -3; iy <= 2; iy++)
            {
                float gy = iy * stepY - 0.65f;
                if (tileCobble != null)
                {
                    var tGo = new GameObject("ExtFloorTile");
                    tGo.transform.SetParent(root, false);
                    tGo.transform.position = new Vector3(gx, gy, 0f);
                    tGo.transform.localScale = new Vector3(3.20f, 3.20f, 1f);
                    var tsr = tGo.AddComponent<SpriteRenderer>();
                    tsr.sprite = tileCobble;
                    tsr.sortingOrder = -420;
                }

                bool isCrest = (ix == 0 && (iy == -2 || iy == -1 || iy == 0 || iy == 1))
                            || (ix == 4 && iy == 0);
                if (isCrest && tileCrest != null)
                {
                    var mGo = new GameObject("ExtCrestTile");
                    mGo.transform.SetParent(root, false);
                    mGo.transform.position = new Vector3(gx, gy, 0f);
                    mGo.transform.localScale = new Vector3(2.80f, 2.80f, 1f);
                    var msr = mGo.AddComponent<SpriteRenderer>();
                    msr.sprite = tileCrest;
                    msr.sortingOrder = -410;
                }
            }
        }

        Sprite carpetBlock = Resources.Load<Sprite>("Story/Childhood/Env/carpet_purple");
        if (carpetBlock != null)
        {
            float[] keepCarpetYs = { 1.85f, 3.70f };
            for (int i = 0; i < keepCarpetYs.Length; i++)
            {
                var cGo = new GameObject("KeepGateEntryCarpet_" + i);
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, keepCarpetYs[i], 0f);
                cGo.transform.localScale = new Vector3(3.2f, 2.9f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetBlock;
                csr.sortingOrder = -355;
            }
        }

        // Parit & Jembatan
        SpawnEnvProp(root, "Moat_N", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, 1.5f), 3.8f, -430, false);
        SpawnEnvProp(root, "Moat_M", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, -2.1f), 3.8f, -430, false);
        SpawnEnvProp(root, "Moat_S", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, -5.7f), 3.8f, -430, false);
        SpawnEnvProp(root, "West_Drawbridge", "Story/Childhood/Env/drawbridge", new Vector2(-26.5f, -2.3f), 3.6f, -350, false);
        SpawnEnvProp(root, "West_Bridge", "Story/Childhood/Env/bridge_stone", new Vector2(-26.5f, 1.9f), 3.4f, -350, false);

        // Fasad Luar Istana Raksasa (Monumental Scale!)
        SpawnEnvProp(root, "UpperSanctum_L", "Story/Childhood/Env/castle_gatehouse", new Vector2(-6.5f, 11.0f), 5.6f, -295, false);
        SpawnEnvProp(root, "UpperSanctum_R", "Story/Childhood/Env/castle_gatehouse", new Vector2( 6.5f, 11.0f), 5.6f, -295, false);
        SpawnEnvProp(root, "Spire_HighL1", "Story/Childhood/Env/spire_gothic_2", new Vector2(-3.8f, 12.6f), 6.0f, -285, false);
        SpawnEnvProp(root, "Spire_HighR1", "Story/Childhood/Env/spire_gothic_2", new Vector2( 3.8f, 12.6f), 6.0f, -285, false);
        SpawnEnvProp(root, "Spire_OuterL", "Story/Childhood/Env/spire_gothic_1", new Vector2(-14.5f, 10.6f), 5.8f, -285, false);
        SpawnEnvProp(root, "Spire_OuterR", "Story/Childhood/Env/spire_gothic_1", new Vector2( 14.5f, 10.6f), 5.8f, -285, false);

        SpawnEnvProp(root, "Castle_MainKeepGate", "Story/Childhood/Env/castle_keep_gate", new Vector2(0.0f, 6.2f), 6.5f, -250, false);
        SpawnEnvProp(root, "Tower_KeepL", "Story/Childhood/Env/tower_purple_2", new Vector2(-7.4f, 7.2f), 6.2f, -245, false);
        SpawnEnvProp(root, "Tower_KeepR", "Story/Childhood/Env/tower_purple_2", new Vector2( 7.4f, 7.2f), 6.2f, -245, false);
        SpawnEnvProp(root, "Wall_Gargoyle_W", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2(-13.8f, 6.0f), 5.6f, -260, false);
        SpawnEnvProp(root, "Wall_Gargoyle_E", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2( 13.8f, 6.0f), 5.6f, -260, false);
        SpawnEnvProp(root, "Gatehouse_Wing_W", "Story/Childhood/Env/castle_gatehouse", new Vector2(-22.2f, 5.8f), 5.4f, -260, false);
        SpawnEnvProp(root, "Gatehouse_Wing_E", "Story/Childhood/Env/castle_gatehouse", new Vector2( 22.2f, 5.8f), 5.4f, -260, false);
        SpawnEnvProp(root, "Tower_Outer_W", "Story/Childhood/Env/tower_purple_1", new Vector2(-26.2f, 7.0f), 6.0f, -245, false);
        SpawnEnvProp(root, "Tower_Outer_E", "Story/Childhood/Env/tower_purple_1", new Vector2( 26.2f, 7.0f), 6.0f, -245, false);

        SpawnEnvProp(root, "GateGuard_L", "Story/Childhood/Env/armor_guard_1", new Vector2(-2.4f, 3.8f), 2.6f, 0, true, -0.75f);
        SpawnEnvProp(root, "GateGuard_R", "Story/Childhood/Env/armor_guard_2", new Vector2( 2.4f, 3.8f), 2.6f, 0, true, -0.75f);
        SpawnGlowProp(root, "Brazier_KeepL", "Story/Childhood/Env/brazier_purple_1", new Vector2(-3.6f, 3.6f), 2.8f, Vector3.zero, new Color(0.85f, 0.42f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Brazier_KeepR", "Story/Childhood/Env/brazier_purple_1", new Vector2( 3.6f, 3.6f), 2.8f, Vector3.zero, new Color(0.85f, 0.42f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Lamp_KeepL", "Story/Childhood/Env/lamp_single", new Vector2(-3.1f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.40f));
        SpawnGlowProp(root, "Lamp_KeepR", "Story/Childhood/Env/lamp_single", new Vector2( 3.1f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.40f));
        gateBeaconMarker = CreateWorldMarker(root, "KeepGate_EnterMarker", ">> MASUK KE DALAM ISTANA <<", new Vector3(0.0f, 5.4f, 0f), 3.4f, 220);
        gateBeaconMarker.SetActive(false);

        // Sayap Kiri - Zona Kedatangan Kereta, Taman Istana, & Lapangan Latih (jalur y=-2.5 lapang)
        SpawnEnvProp(root, "RoyalCarriage", "Story/Childhood/Env/carriage_royal", new Vector2(-21.0f, 2.2f), 3.3f, 0, true, -0.85f);
        SpawnEnvProp(root, "NoticeBoard", "Story/Childhood/Env/notice_board", new Vector2(-23.0f, -0.4f), 2.7f, 0, true, -0.65f);
        SpawnEnvProp(root, "Cart_Supply", "Story/Childhood/Env/cart_wood", new Vector2(-22.2f, -5.6f), 2.7f, 0, true, -0.60f);
        SpawnEnvProp(root, "Barrels_W", "Story/Childhood/Env/barrels", new Vector2(-19.8f, -5.8f), 2.4f, 0, true, -0.5f);

        SpawnEnvProp(root, "GardenGazebo", "Story/Childhood/Env/gazebo_stone", new Vector2(-15.6f, 2.0f), 4.2f, 0, true, -1.6f);
        SpawnEnvProp(root, "Bush_GardenNW", "Story/Childhood/Env/bush_round_3", new Vector2(-18.1f, -0.1f), 2.5f, 0, true, -0.55f);
        SpawnEnvProp(root, "Statue_LionGazebo", "Story/Childhood/Env/statue_lion_front", new Vector2(-13.1f, 2.3f), 2.5f, 0, true, -0.75f);
        SpawnEnvProp(root, "Bush_WG1", "Story/Childhood/Env/bush_round_1", new Vector2(-17.8f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bush_WG2", "Story/Childhood/Env/bush_round_2", new Vector2(-13.4f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bench_WestGarden", "Story/Childhood/Env/bench_stone", new Vector2(-15.6f, -4.15f), 3.85f, 0, true, -0.72f);
        SpawnEnvProp(root, "FlowerBed_W1", "Story/Childhood/Env/flower_bed_long", new Vector2(-15.6f, -5.6f), 2.9f, 0, true, -0.55f);
        SpawnEnvProp(root, "FlowerBed_W2", "Story/Childhood/Env/flower_bed_sm_1", new Vector2(-11.8f, -5.4f), 2.7f, 0, true, -0.5f);

        SpawnEnvProp(root, "RoyalTent", "Story/Childhood/Env/tent_royal", new Vector2(-9.5f, 2.3f), 3.8f, 0, true, -1.2f);
        SpawnEnvProp(root, "Dummy_1", "Story/Childhood/Env/dummy_1", new Vector2(-10.8f, -0.2f), 2.5f, 0, true, -0.6f);
        SpawnEnvProp(root, "Dummy_2", "Story/Childhood/Env/dummy_2", new Vector2(-8.4f, -0.2f), 2.5f, 0, true, -0.6f);
        SpawnEnvProp(root, "Target_1", "Story/Childhood/Env/target_1", new Vector2(-5.8f, 2.2f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Target_2", "Story/Childhood/Env/target_2", new Vector2(-4.6f, 2.2f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Rack_Swords", "Story/Childhood/Env/rack_swords", new Vector2(-5.8f, -0.1f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Rack_Spears", "Story/Childhood/Env/rack_spears", new Vector2(-4.5f, -0.1f), 2.5f, 0, true, -0.55f);
        SpawnEnvProp(root, "Crates_W", "Story/Childhood/Env/crates", new Vector2(-7.2f, -5.8f), 2.5f, 0, true, -0.5f);
        SpawnGlowProp(root, "Lamp_W1", "Story/Childhood/Env/lamp_double", new Vector2(-12.6f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Lamp_W2", "Story/Childhood/Env/lamp_double", new Vector2(-4.8f, -4.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.42f));

        // Sayap Kanan - Plaza Air Mancur Kerajaan
        SpawnEnvProp(root, "RoyalFountain", "Story/Childhood/Env/fountain_purple", new Vector2(12.0f, 0.4f), 4.6f, 0, true, -1.6f);
        SpawnEnvProp(root, "Statue_King", "Story/Childhood/Env/statue_king", new Vector2(7.6f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnEnvProp(root, "Statue_Knight", "Story/Childhood/Env/statue_knight", new Vector2(16.4f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnEnvProp(root, "Statue_Griffin", "Story/Childhood/Env/statue_griffin", new Vector2(7.6f, -4.6f), 3.2f, 0, true, -1.1f);
        SpawnEnvProp(root, "Statue_Lion", "Story/Childhood/Env/statue_lion", new Vector2(16.4f, -4.6f), 3.2f, 0, true, -0.9f);
        SpawnEnvProp(root, "Bush_EG1", "Story/Childhood/Env/bush_round_1", new Vector2(5.4f, 2.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Bush_EG2", "Story/Childhood/Env/bush_round_2", new Vector2(18.6f, 2.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Bush_EG3", "Story/Childhood/Env/bush_round_3", new Vector2(18.6f, -5.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Gate_South_Main", "Story/Childhood/Env/gate_ornate_lamps", new Vector2(0.0f, -7.8f), 3.6f, 180, false);
        SpawnEnvProp(root, "Balustrade_SL", "Story/Childhood/Env/balustrade_fl_1", new Vector2(-3.95f, -7.9f), 3.7f, 180, false);
        SpawnEnvProp(root, "Balustrade_SR", "Story/Childhood/Env/balustrade_fl_2", new Vector2( 3.95f, -7.9f), 3.7f, 180, false);
        SpawnEnvProp(root, "SouthPot_L", "Story/Childhood/Env/pot_flower_1", new Vector2(-2.95f, -7.0f), 2.3f, 0, true, -0.45f);
        SpawnEnvProp(root, "SouthPot_R", "Story/Childhood/Env/pot_flower_2", new Vector2( 2.95f, -7.0f), 2.3f, 0, true, -0.45f);
        for (int i = 0; i < 6; i++)
        {
            float fx = 7.00f + i * 3.45f;
            SpawnEnvProp(root, "Fence_SW_" + i, "Story/Childhood/Env/fence_iron", new Vector2(-fx, -7.9f), 3.4f, 180, false);
            SpawnEnvProp(root, "Fence_SE_" + i, "Story/Childhood/Env/fence_iron", new Vector2( fx, -7.9f), 3.4f, 180, false);
        }
    }

    private void BuildInteriorPalace()
    {
        interiorRoot = new GameObject("Area2_DalamIstana");
        Transform root = interiorRoot.transform;

        var bgGo = new GameObject("InteriorDarkBackdrop");
        bgGo.transform.SetParent(root, false);
        bgGo.transform.position = new Vector3(0f, 1f, 5f);
        bgGo.transform.localScale = new Vector3(78f, 42f, 1f);
        interiorBackdropSr = bgGo.AddComponent<SpriteRenderer>();
        interiorBackdropSr.sprite = CreateSolidSprite();
        interiorBackdropSr.color = new Color(0.03f, 0.015f, 0.06f, 1f);
        interiorBackdropSr.sortingOrder = -500;

        Sprite frameSpr = CreateSolidSprite();
        var frameGo = new GameObject("HallStoneFrame_Border");
        frameGo.transform.SetParent(root, false);
        frameGo.transform.position = new Vector3(0f, -0.35f, 0f);
        frameGo.transform.localScale = new Vector3(40.2f, 14.8f, 1f);
        var frameSr = frameGo.AddComponent<SpriteRenderer>();
        frameSr.sprite = frameSpr;
        frameSr.color = new Color(0.14f, 0.12f, 0.18f, 1f);
        frameSr.sortingOrder = -450;

        Sprite tileMarble = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        Sprite tileCrestAu = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");

        const float stepX = 3.00f;
        const float stepY = 2.46f;
        for (int ix = -6; ix <= 6; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -2; iy <= 2; iy++)
            {
                float gy = iy * stepY - 1.2f;
                if (tileMarble == null) continue;
                var tGo = new GameObject("IndoorFloorTile");
                tGo.transform.SetParent(root, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = tileMarble;
                tsr.sortingOrder = -420;
            }
        }
        if (tileCrestAu != null)
        {
            var cCrest = new GameObject("ThroneThresholdCrest");
            cCrest.transform.SetParent(root, false);
            cCrest.transform.position = new Vector3(0.0f, 3.72f, 0f);
            cCrest.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            var csr = cCrest.AddComponent<SpriteRenderer>();
            csr.sprite = tileCrestAu;
            csr.sortingOrder = -410;

            var fCrest = new GameObject("FoyerThresholdCrest");
            fCrest.transform.SetParent(root, false);
            fCrest.transform.position = new Vector3(0.0f, -6.55f, 0f);
            fCrest.transform.localScale = new Vector3(3.1f, 3.1f, 1f);
            var fsr = fCrest.AddComponent<SpriteRenderer>();
            fsr.sprite = tileCrestAu;
            fsr.sortingOrder = -380;
        }

        for (int ix = -2; ix <= 2; ix++)
        {
            float fx = ix * 2.60f;
            for (int iy = -6; iy <= -3; iy++)
            {
                string fKey = (ix == 0) ? "Story/Childhood/Env/lux_carpet_v" : "Story/Childhood/Env/lux_floor_marble";
                SpawnEnvProp(root, $"EntryFoyerTile_{ix}_{iy}", fKey, new Vector2(fx, iy * 2.60f), 3.255f, ix == 0 ? -360 : -415, false);
            }
        }

        Sprite carpetCrimson = Resources.Load<Sprite>("Story/Childhood/Env/carpet_crimson");
        if (carpetCrimson != null)
        {
            for (int i = 0; i < 5; i++)
            {
                var cGo = new GameObject("ThroneAxisCarpet_" + i);
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, -5.5f + i * 2.02f, 0f);
                cGo.transform.localScale = new Vector3(3.55f, 3.55f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetCrimson;
                csr.sortingOrder = -355;
            }
        }

        float[] wallXs = { -17.2f, -12.6f, -8.0f, -3.4f, 3.4f, 8.0f, 12.6f, 17.2f };
        for (int i = 0; i < wallXs.Length; i++)
            SpawnEnvProp(root, "IndoorWallArch_" + i, "Story/Childhood/Env/double_arch_top", new Vector2(wallXs[i], 5.95f), 5.5f, -310, false);

        SpawnEnvProp(root, "Throne_AlcoveDais", "Story/Childhood/Env/alcove_dais", new Vector2(0.0f, 5.65f), 5.65f, -260, false);
        SpawnEnvProp(root, "Royal_Throne", "Story/Childhood/Env/throne_royal", new Vector2(-1.36f, 4.72f), 3.05f, 0, true, -1.30f);
        SpawnEnvProp(root, "Royal_Throne_Queen", "Story/Childhood/Env/throne_royal", new Vector2( 1.36f, 4.72f), 3.05f, 0, true, -1.30f);
        SpawnEnvProp(root, "Banner_ThroneL", "Story/Childhood/Env/banner_fleur_1", new Vector2(-3.25f, 6.00f), 2.8f, -230, false);
        SpawnEnvProp(root, "Banner_ThroneR", "Story/Childhood/Env/banner_fleur_1", new Vector2( 3.25f, 6.00f), 2.8f, -230, false);
        SpawnGlowProp(root, "StainedGlass_L1", "Story/Childhood/Env/stained_glass_1", new Vector2(-7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(root, "StainedGlass_R1", "Story/Childhood/Env/stained_glass_1", new Vector2( 7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnEnvProp(root, "Curtain_L1", "Story/Childhood/Env/curtain_crimson", new Vector2(-14.6f, 6.20f), 3.5f, -225, false);
        SpawnEnvProp(root, "Banner_WestCenter", "Story/Childhood/Env/banner_royal_crest", new Vector2(-14.6f, 5.80f), 2.4f, -230, false);
        SpawnEnvProp(root, "WallShield_L", "Story/Childhood/Env/wall_shield_purple", new Vector2(-17.4f, 6.05f), 2.5f, -230, false);
        SpawnEnvProp(root, "WallShield_R", "Story/Childhood/Env/wall_shield_purple", new Vector2(-10.4f, 6.10f), 2.5f, -230, false);
        SpawnEnvProp(root, "Pillar_In_NL1", "Story/Childhood/Env/pillar_gold_3", new Vector2( -4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NR1", "Story/Childhood/Env/pillar_gold_3", new Vector2(  4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NL2", "Story/Childhood/Env/pillar_gold_1", new Vector2(-10.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NR2", "Story/Childhood/Env/pillar_gold_2", new Vector2( 10.4f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_Corner_NW", "Story/Childhood/Env/pillar_gold_2", new Vector2(-19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_Corner_NE", "Story/Childhood/Env/pillar_gold_1", new Vector2( 19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_SL", "Story/Childhood/Env/pillar_gold_2", new Vector2( -4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_In_SR", "Story/Childhood/Env/pillar_gold_1", new Vector2(  4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_Corner_SW", "Story/Childhood/Env/pillar_gold_1", new Vector2(-19.0f, -5.00f), 4.5f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_Corner_SE", "Story/Childhood/Env/pillar_gold_2", new Vector2( 19.0f, -5.00f), 4.5f, 0, true, -2.0f);
        SpawnEnvProp(root, "ThroneGriffin_L", "Story/Childhood/Env/statue_griffin_l", new Vector2(-2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnEnvProp(root, "ThroneGriffin_R", "Story/Childhood/Env/statue_griffin_r", new Vector2( 2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnEnvProp(root, "ThroneBrazier_L", "Story/Childhood/Env/brazier_bowl_1", new Vector2(-2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnEnvProp(root, "ThroneBrazier_R", "Story/Childhood/Env/brazier_bowl_1", new Vector2( 2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnEnvProp(root, "HallArmor_L1", "Story/Childhood/Env/armor_guard_1", new Vector2(-3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_R1", "Story/Childhood/Env/armor_guard_2", new Vector2( 3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_L2", "Story/Childhood/Env/armor_guard_3", new Vector2(-3.5f, -4.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_R2", "Story/Childhood/Env/armor_guard_1", new Vector2( 3.5f, -4.6f), 2.6f, 0, true, -0.8f);

        SpawnEnvProp(root, "BanquetTable_N", "Story/Childhood/Env/table_banquet_chairs", new Vector2(-12.6f, 1.05f), 4.45f, 0, true, -1.15f);
        SpawnEnvProp(root, "Table_Purple_S", "Story/Childhood/Env/table_purple_cloth", new Vector2(-12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnEnvProp(root, "BookPedestal_1", "Story/Childhood/Env/book_pedestal_1", new Vector2(-17.0f,  2.0f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "BookPedestal_2", "Story/Childhood/Env/book_pedestal_2", new Vector2(-17.0f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "RoyalChest_W", "Story/Childhood/Env/chest_gold", new Vector2(-17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnEnvProp(root, "Plant_W1", "Story/Childhood/Env/plant_indoor_tall", new Vector2(-18.1f,  3.3f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "Plant_W2", "Story/Childhood/Env/plant_indoor_1",    new Vector2( -7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(root, "Candelabra_W", "Story/Childhood/Env/candelabra", new Vector2(-7.8f, 2.2f), 3.0f, Vector3.zero, new Color(1f, 0.72f, 0.92f, 0.40f));

        SpawnEnvProp(root, "Stair_UpperArchDoor", "Story/Childhood/Env/arch_stone_open", new Vector2(14.9f, 5.15f), 4.2f, -215, false);
        SpawnEnvProp(root, "GrandStair_Indoor", "Story/Childhood/Env/grand_stair_straight_up", new Vector2(14.9f, 2.25f), 3.55f, -220, false);
        stairUpMarker = CreateWorldMarker(root, "StairUp_EnterMarker", "[ NAIK KE LORONG & KAMAR ]", new Vector3(14.9f, 6.05f, 0f), 3.1f, 220);
        SpawnEnvProp(root, "Table_East", "Story/Childhood/Env/table_purple_cloth", new Vector2(12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnEnvProp(root, "BookPedestal_E", "Story/Childhood/Env/book_pedestal_1", new Vector2(7.8f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "RoyalChest_E", "Story/Childhood/Env/chest_gold", new Vector2(17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnEnvProp(root, "Plant_E1", "Story/Childhood/Env/plant_indoor_2", new Vector2(17.8f, -2.0f), 2.6f, 0, true, -0.6f);
        SpawnEnvProp(root, "Plant_E2", "Story/Childhood/Env/plant_indoor_1", new Vector2( 7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(root, "Candelabra_E", "Story/Childhood/Env/candelabra", new Vector2(7.8f, 2.2f), 3.0f, Vector3.zero, new Color(1f, 0.72f, 0.92f, 0.40f));

        for (int i = 0; i < 4; i++)
        {
            float bx = 7.45f + i * 3.45f;
            SpawnEnvProp(root, "SouthRail_L" + (i + 1), "Story/Childhood/Env/balustrade_long", new Vector2(-bx, -7.4f), 3.4f, 190, false);
            SpawnEnvProp(root, "SouthRail_R" + (i + 1), "Story/Childhood/Env/balustrade_long", new Vector2( bx, -7.4f), 3.4f, 190, false);
        }
        SpawnEnvProp(root, "EntryThreshold_Arch",  "Story/Childhood/Env/lux_arch_open",  new Vector2(0.0f, -5.55f), 3.85f, 190, false);
        SpawnEnvProp(root, "FoyerThresholdRail_L", "Story/Childhood/Env/lux_balustrade", new Vector2(-3.85f, -7.35f), 3.25f, 190, false);
        SpawnEnvProp(root, "FoyerThresholdRail_R", "Story/Childhood/Env/lux_balustrade", new Vector2( 3.85f, -7.35f), 3.25f, 190, false);
        SpawnEnvProp(root, "SouthDoor_Arch",       "Story/Childhood/Env/lux_arch_open",  new Vector2(0.0f, -15.65f), 3.85f, 195, false);
        SpawnEnvProp(root, "EntrySouthRail_L",     "Story/Childhood/Env/lux_balustrade", new Vector2(-3.85f, -16.95f), 3.25f, 195, false);
        SpawnEnvProp(root, "EntrySouthRail_R",     "Story/Childhood/Env/lux_balustrade", new Vector2( 3.85f, -16.95f), 3.25f, 195, false);
        CreateWorldMarker(root, "EntrySouth_ExitMarker", "[ KELUAR KE HALAMAN ]", new Vector3(0.0f, -17.35f, 0f), 2.9f, 220);
        for (int dy = 0; dy < 5; dy++)
        {
            float wy = -15.40f + dy * 1.80f;
            SpawnEnvProp(root, "FoyerSideWall_W" + dy, "Story/Childhood/Env/lux_divider_wall_v", new Vector2(-6.65f, wy), 3.25f, -245, false);
            SpawnEnvProp(root, "FoyerSideWall_E" + dy, "Story/Childhood/Env/lux_divider_wall_v", new Vector2( 6.65f, wy), 3.25f, -245, false);
        }
        foreach (float py in new float[] { -6.15f, -10.45f, -14.75f })
        {
            SpawnEnvProp(root, "FoyerPillar_W_" + py, "Story/Childhood/Env/lux_pillar_gold", new Vector2(-5.85f, py), 2.95f, 0, true, -1.1f);
            SpawnEnvProp(root, "FoyerPillar_E_" + py, "Story/Childhood/Env/lux_pillar_gold", new Vector2( 5.85f, py), 2.95f, 0, true, -1.1f);
        }
        SpawnEnvProp(root, "FoyerKnight_NW", "Story/Childhood/Env/lux_knight_gold", new Vector2(-3.35f, -9.65f), 2.35f, 0, true, -0.95f);
        SpawnEnvProp(root, "FoyerKnight_NE", "Story/Childhood/Env/lux_knight_gold", new Vector2( 3.35f, -9.65f), 2.35f, 0, true, -0.95f);
        SpawnEnvProp(root, "FoyerKnight_SW", "Story/Childhood/Env/lux_knight_gold", new Vector2(-3.35f, -13.15f), 2.35f, 0, true, -0.95f);
        SpawnEnvProp(root, "FoyerKnight_SE", "Story/Childhood/Env/lux_knight_gold", new Vector2( 3.35f, -13.15f), 2.35f, 0, true, -0.95f);
        SpawnEnvProp(root, "FoyerBench_W",   "Story/Childhood/Env/lux_bench_marble", new Vector2(-4.75f, -11.35f), 2.60f, 0, true, -0.45f);
        SpawnEnvProp(root, "FoyerBench_E",   "Story/Childhood/Env/lux_bench_marble", new Vector2( 4.75f, -11.35f), 2.60f, 0, true, -0.45f);
        SpawnEnvProp(root, "FoyerClock_W",   "Story/Childhood/Env/lux_clock",        new Vector2(-5.05f, -12.80f), 2.45f, 0, true, -1.0f);
        SpawnEnvProp(root, "FoyerClock_E",   "Story/Childhood/Env/lux_clock",        new Vector2( 5.05f, -12.80f), 2.45f, 0, true, -1.0f);
        SpawnEnvProp(root, "FoyerPlant_NW",  "Story/Childhood/Env/lux_plant_2",      new Vector2(-4.85f, -8.45f), 2.35f, 0, true, -0.70f);
        SpawnEnvProp(root, "FoyerPlant_NE",  "Story/Childhood/Env/lux_plant_2",      new Vector2( 4.85f, -8.45f), 2.35f, 0, true, -0.70f);
        SpawnEnvProp(root, "FoyerPlant_SW",  "Story/Childhood/Env/lux_plant_1",      new Vector2(-4.85f, -14.95f), 2.35f, 0, true, -0.70f);
        SpawnEnvProp(root, "FoyerPlant_SE",  "Story/Childhood/Env/lux_plant_1",      new Vector2( 4.85f, -14.95f), 2.35f, 0, true, -0.70f);
        SpawnGlowProp(root, "FoyerBrazier_NW", "Story/Childhood/Env/lux_brazier", new Vector2(-2.20f, -8.25f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1f, 0.42f));
        SpawnGlowProp(root, "FoyerBrazier_NE", "Story/Childhood/Env/lux_brazier", new Vector2( 2.20f, -8.25f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1f, 0.42f));
        SpawnGlowProp(root, "FoyerBrazier_SW", "Story/Childhood/Env/lux_brazier", new Vector2(-2.20f, -14.85f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1f, 0.42f));
        SpawnGlowProp(root, "FoyerBrazier_SE", "Story/Childhood/Env/lux_brazier", new Vector2( 2.20f, -14.85f), 2.45f, new Vector3(0f, 0.35f, 0f), new Color(0.88f, 0.50f, 1f, 0.42f));

        System.Action<string, Vector2, Vector2> addFoyCol = (cn, cp, cs) => {
            var cg = new GameObject(cn); cg.transform.SetParent(root, false); cg.transform.position = cp;
            var b = cg.AddComponent<BoxCollider2D>(); b.size = cs;
        };
        addFoyCol("Col_SouthWall_L",      new Vector2(-13.60f,  -7.70f), new Vector2(14.4f, 1.8f));
        addFoyCol("Col_SouthWall_R",      new Vector2( 13.60f,  -7.70f), new Vector2(14.4f, 1.8f));
        addFoyCol("Col_FoyerThreshold_L", new Vector2( -4.25f,  -7.35f), new Vector2( 5.4f, 1.2f));
        addFoyCol("Col_FoyerThreshold_R", new Vector2(  4.25f,  -7.35f), new Vector2( 5.4f, 1.2f));
        addFoyCol("Col_FoyerWestWall",    new Vector2( -6.90f, -12.30f), new Vector2( 1.4f, 11.2f));
        addFoyCol("Col_FoyerEastWall",    new Vector2(  6.90f, -12.30f), new Vector2( 1.4f, 11.2f));
        addFoyCol("Col_FoyerSouth_L",     new Vector2( -4.25f, -17.25f), new Vector2( 5.4f, 1.4f));
        addFoyCol("Col_FoyerSouth_R",     new Vector2(  4.25f, -17.25f), new Vector2( 5.4f, 1.4f));

        riftVortexRoot = new GameObject("Throne_CataclysmRift");
        riftVortexRoot.transform.SetParent(root, false);
        riftVortexRoot.transform.position = new Vector3(0.0f, 5.2f, 0f);
        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var rGo = new GameObject("RiftCircle");
            rGo.transform.SetParent(riftVortexRoot.transform, false);
            rGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var sr = rGo.AddComponent<SpriteRenderer>();
            sr.sprite = runicSpr;
            sr.color = new Color(0.95f, 0.30f, 0.75f, 0.90f);
            sr.sortingOrder = 60;
            riftSpins.Add(rGo.transform);
        }
        if (vortexSpr != null)
        {
            var vGo = new GameObject("RiftSwirl");
            vGo.transform.SetParent(riftVortexRoot.transform, false);
            vGo.transform.localScale = new Vector3(2.4f, 2.7f, 1f);
            var sr = vGo.AddComponent<SpriteRenderer>();
            sr.sprite = vortexSpr;
            sr.color = new Color(0.88f, 0.25f, 1f, 0.95f);
            sr.sortingOrder = 61;
            riftSpins.Add(vGo.transform);
        }
        riftVortexRoot.SetActive(false);

        CreateAmbientMotes();
    }

    private void BuildUpperFloorArea()
    {
        upperFloorRoot = new GameObject("Area3_LorongDanKamar");
        Transform root = upperFloorRoot.transform;

        var bgGo = new GameObject("UpperDarkBackdrop");
        bgGo.transform.SetParent(root, false);
        bgGo.transform.position = new Vector3(0f, 3.5f, 5f);
        bgGo.transform.localScale = new Vector3(78f, 44f, 1f);
        var bsr = bgGo.AddComponent<SpriteRenderer>();
        bsr.sprite = CreateSolidSprite();
        bsr.color = new Color(0.04f, 0.02f, 0.07f, 1f);
        bsr.sortingOrder = -500;

        for (int ix = -7; ix <= 7; ix++)
        {
            float gx = ix * 2.60f;
            for (int iy = -2; iy <= 0; iy++)
            {
                string tile = "Story/Childhood/Env/lux_floor_marble";
                if (iy == -1 && ix >= -6 && ix <= 6)
                    tile = ix == 0 ? "Story/Childhood/Env/lux_carpet_t_south" : ((ix == -4 || ix == 4) ? "Story/Childhood/Env/lux_carpet_t_north" : (ix == -6 ? "Story/Childhood/Env/lux_carpet_end_w" : (ix == 6 ? "Story/Childhood/Env/lux_carpet_end_e" : "Story/Childhood/Env/lux_carpet_h")));
                else if ((iy == 0 && (ix == -4 || ix == 4)) || (iy == -2 && ix == 0))
                    tile = "Story/Childhood/Env/lux_carpet_v";
                SpawnEnvProp(root, $"HallTile_{ix}_{iy}", tile, new Vector2(gx, iy * 2.60f), 3.255f, -410, false);
            }
            string wk = (ix == -4 || ix == 4) ? "lux_wall_arch_door" : (ix == 0 ? "lux_wall_banner" : ((ix == -2 || ix == 2) ? "lux_wall_torch" : "lux_wall_sconce"));
            SpawnEnvProp(root, $"HallNorthWall_{ix}", "Story/Childhood/Env/" + wk, new Vector2(gx, 2.45f), 3.30f, -260, false);
        }
        for (int rm = 0; rm < 2; rm++)
        {
            int xs = rm == 0 ? -7 : 1, xe = rm == 0 ? -1 : 7, doorX = rm == 0 ? -4 : 4;
            for (int ix = xs; ix <= xe; ix++)
            {
                for (int iy = 1; iy <= 3; iy++)
                {
                    string tile = (ix == doorX && iy == 1) ? "Story/Childhood/Env/lux_carpet_v" : "Story/Childhood/Env/lux_parquet";
                    SpawnEnvProp(root, $"BedTile_{rm}_{ix}_{iy}", tile, new Vector2(ix * 2.60f, iy * 2.60f), 3.255f, -410, false);
                }
                string wk = Mathf.Abs(ix) == 4 ? "lux_bed_wall_curtain" : "lux_bed_wall_plain";
                SpawnEnvProp(root, $"BedWall_{rm}_{ix}", "Story/Childhood/Env/" + wk, new Vector2(ix * 2.60f, 9.65f), 3.32f, -260, false);
            }
        }
        for (int iy = 1; iy <= 3; iy++)
            SpawnEnvProp(root, $"BedTile_Div_0_{iy}", "Story/Childhood/Env/lux_parquet", new Vector2(0f, iy * 2.60f), 3.255f, -410, false);
        SpawnEnvProp(root, "Rug_AetherRoom", "Story/Childhood/Env/lux_rug_ornate", new Vector2(-10.4f, 6.25f), 4.4f, -355, false);
        SpawnEnvProp(root, "Rug_EloraRoom",  "Story/Childhood/Env/lux_rug_ornate", new Vector2( 10.4f, 6.25f), 4.4f, -355, false);
        SpawnEnvProp(root, "UpperStair_Down","Story/Childhood/Env/grand_stair_top_down", new Vector2(0.0f, -5.20f), 3.45f, -220, false);
        stairDownMarker = CreateWorldMarker(root, "StairDown_ExitMarker", "[ TURUN KE RUANG TAHTA ]", new Vector3(0.0f, -6.55f, 0f), 3.1f, 220);
        SpawnEnvProp(root, "HallBench_W", "Story/Childhood/Env/lux_bench_marble", new Vector2(-5.2f, 0.35f), 2.65f, 0, true, -0.45f);
        SpawnEnvProp(root, "HallBench_E", "Story/Childhood/Env/lux_bench_marble", new Vector2( 5.2f, 0.35f), 2.65f, 0, true, -0.45f);
        SpawnEnvProp(root, "Aether_Bed", "Story/Childhood/Env/lux_bed_single_a", new Vector2(-6.2f, 8.25f), 2.75f, 0, true, -1.1f);
        SpawnEnvProp(root, "Aether_StudyDesk", "Story/Childhood/Env/lux_desk_study", new Vector2(-15.5f, 6.10f), 2.75f, 0, true, -0.95f);
        SpawnEnvProp(root, "Elora_Bed", "Story/Childhood/Env/lux_bed_single_b", new Vector2(14.6f, 8.25f), 2.75f, 0, true, -1.1f);
        SpawnEnvProp(root, "Elora_SofaChaise", "Story/Childhood/Env/lux_sofa_chaise", new Vector2(5.2f, 5.95f), 2.70f, 0, true, -0.75f);
        SpawnEnvProp(root, "Elora_TeaSet", "Story/Childhood/Env/lux_tea_chairs", new Vector2(14.0f, 5.60f), 2.65f, 0, true, -0.70f);
        SpawnEnvProp(root, "DivNorthCap", "Story/Childhood/Env/lux_bed_wall_plain", new Vector2(0f, 9.65f), 3.32f, -260, false);
        for (int dy = 0; dy < 3; dy++)
        {
            SpawnEnvProp(root, "DivWall_" + dy, "Story/Childhood/Env/lux_divider_wall_v", new Vector2(0f, 5.20f + dy * 1.60f), 3.25f, -245, false);
        }
        SpawnEnvProp(root, "DivPil_0", "Story/Childhood/Env/lux_pillar_gold", new Vector2(0f, 5.05f), 2.00f, 0, true, -1.1f);
        System.Action<string, Vector2, Vector2> addCol = (cname, cp, csz) => {
            var cg = new GameObject(cname); cg.transform.SetParent(root, false); cg.transform.position = cp;
            var b = cg.AddComponent<BoxCollider2D>(); b.size = csz;
        };
        addCol("Col_UpNorthWall", new Vector2(0f, 9.15f), new Vector2(41f, 1.8f));
        addCol("Col_UpWestWall",  new Vector2(-19.5f, 2f), new Vector2(2f, 18f));
        addCol("Col_UpEastWall",  new Vector2( 19.5f, 2f), new Vector2(2f, 18f));
        addCol("Col_HallBedDiv_W",  new Vector2(-15.8f, 2.25f), new Vector2(8.2f, 1.4f));
        addCol("Col_HallBedDiv_M",  new Vector2(  0.0f, 2.25f), new Vector2(17.8f, 1.4f));
        addCol("Col_HallBedDiv_E",  new Vector2( 15.8f, 2.25f), new Vector2(8.2f, 1.4f));
        addCol("Col_BetweenBeds",   new Vector2(  0.0f, 6.20f), new Vector2(1.8f, 7.6f));
    }

    private void BuildShopInteriorsArea()
    {
        shopsRoot = new GameObject("Area4_TokoKota");
        Transform root = shopsRoot.transform;

        var bgGo = new GameObject("ShopsDarkBackdrop");
        bgGo.transform.SetParent(root, false);
        bgGo.transform.position = new Vector3(84f, 0f, 5f);
        bgGo.transform.localScale = new Vector3(220f, 38f, 1f);
        var bsr = bgGo.AddComponent<SpriteRenderer>();
        bsr.sprite = CreateSolidSprite();
        bsr.color = new Color(0.05f, 0.03f, 0.07f, 1f);
        bsr.sortingOrder = -500;

        var npcGroup = new GameObject("Shop_NPCs").transform;
        npcGroup.SetParent(root, false);

        System.Action<Transform, string, Vector2, Vector2> addCol = (parent, cn, cp, cs) => {
            var cg = new GameObject(cn); cg.transform.SetParent(parent, false); cg.transform.position = cp;
            var b = cg.AddComponent<BoxCollider2D>(); b.size = cs;
        };

        for (int s = 0; s < TownShopPortals.Length; s++)
        {
            float rx = s * 24.0f;
            var rm = new GameObject($"Shop_{s}_Room").transform;
            rm.SetParent(root, false);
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
                        SpawnEnvProp(rm, $"Shop{s}_Floor_{ix}_{iy}", "Story/Childhood/Town/" + tk, new Vector2(rx + ix * 2.60f, iy * 2.60f), 2.055f, -410, false);
                    }
                }
                string lgRug = (s == 2 || s == 3) ? "shop_rug_purple_lg" : "shop_rug_brown_lg";
                string smRug = (s == 2) ? "shop_rug_purple_sm" : "shop_rug_brown_sm";
                if (s != 4)
                    SpawnEnvProp(rm, $"Shop{s}_RugMain", "Story/Childhood/Town/" + lgRug, new Vector2(rx, -0.45f), 1.44f, -355, false);
                SpawnEnvProp(rm, $"Shop{s}_RugDoor", "Story/Childhood/Town/" + smRug, new Vector2(rx, -3.15f), 1.12f, -352, false);

                for (int ix = -2; ix <= 2; ix++)
                {
                    string wk = s == 0 ? (ix == 0 ? "shop_wall_plaster_beam" : (Mathf.Abs(ix) == 1 ? "shop_wall_plaster_shelf" : "shop_wall_plaster"))
                              : s == 1 ? "shop_wall_wood"
                              : s == 2 ? (ix == 0 ? "shop_wall_plaster_beam" : (Mathf.Abs(ix) == 1 ? "shop_wall_plaster" : "shop_wall_plaster_shelf"))
                              : s == 3 ? (Mathf.Abs(ix) == 1 ? "shop_wall_plaster_beam" : "shop_wall_wood")
                              :          (ix == 0 ? "shop_wall_stone_vent" : (Mathf.Abs(ix) == 1 ? "shop_wall_stone_hook" : "shop_wall_stone"));
                    SpawnEnvProp(rm, $"Shop{s}_NorthWall_{ix}", "Story/Childhood/Town/" + wk, new Vector2(rx + ix * 2.60f, 4.02f), 2.087f, -260, false);
                }

                if (s == 0)
                {
                    SpawnEnvProp(rm, "Shop0_WinL",      "Story/Childhood/Town/shop_win_wood",    new Vector2(rx - 4.85f, 4.15f), 1.75f, -252, false);
                    SpawnEnvProp(rm, "Shop0_DoorStaff", "Story/Childhood/Town/shop_door_wood",   new Vector2(rx + 1.55f, 3.88f), 1.78f, -252, false);
                    SpawnEnvProp(rm, "Shop0_WinR",      "Story/Childhood/Town/shop_win_shutter", new Vector2(rx + 4.95f, 4.15f), 1.55f, -252, false);
                }
                else if (s == 1)
                {
                    SpawnEnvProp(rm, "Shop1_WinL",      "Story/Childhood/Town/shop_win_shutter",      new Vector2(rx - 4.90f, 4.15f), 1.55f, -252, false);
                    SpawnEnvProp(rm, "Shop1_JamShelf",  "Story/Childhood/Town/shop_bakery_jam_shelf", new Vector2(rx - 0.65f, 3.85f), 1.12f, -252, false);
                    SpawnEnvProp(rm, "Shop1_DoorBack",  "Story/Childhood/Town/shop_door_wood",        new Vector2(rx + 4.85f, 3.88f), 1.78f, -252, false);
                }
                else if (s == 2)
                {
                    SpawnEnvProp(rm, "Shop2_WreathMid", "Story/Childhood/Town/shop_wreath",   new Vector2(rx,         4.18f), 1.45f, -252, false);
                    SpawnEnvProp(rm, "Shop2_WinL",      "Story/Childhood/Town/shop_win_wood", new Vector2(rx - 2.85f, 4.15f), 1.75f, -252, false);
                    SpawnEnvProp(rm, "Shop2_WinR",      "Story/Childhood/Town/shop_win_wood", new Vector2(rx + 2.85f, 4.15f), 1.75f, -252, false);
                }
                else if (s == 3)
                {
                    SpawnEnvProp(rm, "Shop3_WinMid",    "Story/Childhood/Town/shop_win_round", new Vector2(rx,         4.25f), 1.65f, -252, false);
                    SpawnEnvProp(rm, "Shop3_WinL",      "Story/Childhood/Town/shop_win_wood",  new Vector2(rx - 4.95f, 4.15f), 1.75f, -252, false);
                    SpawnEnvProp(rm, "Shop3_WinR",      "Story/Childhood/Town/shop_win_wood",  new Vector2(rx + 4.95f, 4.15f), 1.75f, -252, false);
                }
                else
                {
                    SpawnEnvProp(rm, "Shop4_WinRoundL", "Story/Childhood/Town/shop_win_round",   new Vector2(rx - 4.15f, 4.25f), 1.55f, -252, false);
                    SpawnEnvProp(rm, "Shop4_WinShutR",  "Story/Childhood/Town/shop_win_shutter", new Vector2(rx + 4.15f, 4.15f), 1.50f, -252, false);
                }

                float lx = (s == 2) ? 5.10f : (s == 4 ? 1.65f : 2.65f);
                string lKey = (s <= 2) ? "shop_lantern_wall_b" : "shop_lantern_wall_a";
                SpawnGlowProp(rm, $"Shop{s}_LanternL", "Story/Childhood/Town/" + lKey, new Vector2(rx - lx, 4.25f), 1.75f, Vector3.zero, new Color(1f, 0.72f, 0.30f, 0.42f), false, -250);
                SpawnGlowProp(rm, $"Shop{s}_LanternR", "Story/Childhood/Town/" + lKey, new Vector2(rx + lx, 4.25f), 1.75f, Vector3.zero, new Color(1f, 0.72f, 0.30f, 0.42f), false, -250);

                Color trimCol = (s == 4) ? new Color(0.14f, 0.14f, 0.17f, 1f) : new Color(0.24f, 0.15f, 0.09f, 1f);
                Sprite solidSpr = CreateSolidSprite();
                System.Action<string, Vector2, Vector2, int, Color> addBox = (bn, bp, bs, bord, bcol) => {
                    var g = new GameObject(bn); g.transform.SetParent(rm, false); g.transform.position = new Vector3(bp.x, bp.y, 0f); g.transform.localScale = new Vector3(bs.x, bs.y, 1f);
                    var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = solidSpr; sr.color = bcol; sr.sortingOrder = bord;
                };
                addBox($"Shop{s}_TrimW",    new Vector2(rx - 6.62f,  0.45f), new Vector2(0.46f, 10.6f), 205, trimCol);
                addBox($"Shop{s}_TrimE",    new Vector2(rx + 6.62f,  0.45f), new Vector2(0.46f, 10.6f), 205, trimCol);
                addBox($"Shop{s}_TrimSL",   new Vector2(rx - 3.95f, -3.98f), new Vector2(5.60f, 0.36f), 205, trimCol);
                addBox($"Shop{s}_TrimSR",   new Vector2(rx + 3.95f, -3.98f), new Vector2(5.60f, 0.36f), 205, trimCol);
                addBox($"Shop{s}_DoorVoid", new Vector2(rx,         -3.50f), new Vector2(1.45f, 2.05f), 186, new Color(0.05f, 0.03f, 0.07f, 1f));

                string archKey = (s == 4) ? "shop_arch_stone" : (s == 3 ? "shop_arch_timber" : "shop_arch_wood");
                float archSc = (s == 4) ? 2.05f : (s == 3 ? 2.10f : 2.15f);
                SpawnEnvProp(rm, $"Shop{s}_SouthArch", "Story/Childhood/Town/" + archKey, new Vector2(rx, -3.45f), archSc, 190, false);

                if (s != 4)
                {
                    SpawnEnvProp(rm, $"Shop{s}_Rail_L1", "Story/Childhood/Town/fence_noble", new Vector2(rx - 4.75f, -3.85f), 1.85f, 190, false);
                    SpawnEnvProp(rm, $"Shop{s}_Rail_L2", "Story/Childhood/Town/fence_noble", new Vector2(rx - 2.55f, -3.85f), 1.85f, 190, false);
                    SpawnEnvProp(rm, $"Shop{s}_Rail_R1", "Story/Childhood/Town/fence_noble", new Vector2(rx + 2.55f, -3.85f), 1.85f, 190, false);
                    SpawnEnvProp(rm, $"Shop{s}_Rail_R2", "Story/Childhood/Town/fence_noble", new Vector2(rx + 4.75f, -3.85f), 1.85f, 190, false);
                }
            }
            else
            {
                bool warmWood = (s == 5 || s == 6);
                string floorPath = warmWood ? "Story/Childhood/Env/lux_parquet" : "Story/Childhood/Env/lux_floor_marble";
                for (int ix = -2; ix <= 2; ix++)
                {
                    for (int iy = -1; iy <= 1; iy++)
                    {
                        string tp = (ix == 0 && iy == -1) ? "Story/Childhood/Env/lux_carpet_v" : floorPath;
                        SpawnEnvProp(rm, $"Shop{s}_Floor_{ix}_{iy}", tp, new Vector2(rx + ix * 2.60f, iy * 2.60f), 3.275f, -410, false);
                    }
                }
                SpawnEnvProp(rm, $"Shop{s}_Rug", "Story/Childhood/Env/lux_rug_ornate", new Vector2(rx, -0.35f), 3.65f, -355, false);

                float nwY = warmWood ? 4.45f : 4.85f;
                float nwSc = warmWood ? 3.32f : 3.30f;
                for (int ix = -2; ix <= 2; ix++)
                {
                    string wk = warmWood
                        ? ((ix == -1 || ix == 1) ? "lux_bed_wall_curtain" : "lux_bed_wall_plain")
                        : (ix == 0 ? "lux_wall_win_blue" : ((ix == -1 || ix == 1) ? "lux_wall_win_curtain" : "lux_wall_sconce"));
                    SpawnEnvProp(rm, $"Shop{s}_NorthWall_{ix}", "Story/Childhood/Env/" + wk, new Vector2(rx + ix * 2.60f, nwY), nwSc, -260, false);
                }

                int sideSegs = warmWood ? 3 : 4;
                for (int sy = 0; sy < sideSegs; sy++)
                {
                    float wy = -1.6f + sy * 2.15f;
                    SpawnEnvProp(rm, $"Shop{s}_SideWallW_{sy}", "Story/Childhood/Env/lux_divider_wall_v", new Vector2(rx - 6.65f, wy), 3.25f, -245, false);
                    SpawnEnvProp(rm, $"Shop{s}_SideWallE_{sy}", "Story/Childhood/Env/lux_divider_wall_v", new Vector2(rx + 6.65f, wy), 3.25f, -245, false);
                }

                SpawnEnvProp(rm, $"Shop{s}_PillarNW",     "Story/Childhood/Env/lux_pillar_gold", new Vector2(rx - 6.50f,  3.55f), 1.95f, 0, true, -1.0f);
                SpawnEnvProp(rm, $"Shop{s}_PillarNE",     "Story/Childhood/Env/lux_pillar_gold", new Vector2(rx + 6.50f,  3.55f), 1.95f, 0, true, -1.0f);
                SpawnEnvProp(rm, $"Shop{s}_PillarSW",     "Story/Childhood/Env/lux_pillar_gold", new Vector2(rx - 6.50f, -3.55f), 1.95f, 195, false);
                SpawnEnvProp(rm, $"Shop{s}_PillarSE",     "Story/Childhood/Env/lux_pillar_gold", new Vector2(rx + 6.50f, -3.55f), 1.95f, 195, false);
                SpawnEnvProp(rm, $"Shop{s}_SouthArch",    "Story/Childhood/Env/lux_arch_open",   new Vector2(rx,         -3.65f), 3.10f, 190, false);
                SpawnEnvProp(rm, $"Shop{s}_SouthRail_L1", "Story/Childhood/Env/lux_balustrade",  new Vector2(rx - 4.85f, -3.85f), 2.55f, 190, false);
                SpawnEnvProp(rm, $"Shop{s}_SouthRail_L2", "Story/Childhood/Env/lux_balustrade",  new Vector2(rx - 2.50f, -3.85f), 2.55f, 190, false);
                SpawnEnvProp(rm, $"Shop{s}_SouthRail_R1", "Story/Childhood/Env/lux_balustrade",  new Vector2(rx + 2.50f, -3.85f), 2.55f, 190, false);
                SpawnEnvProp(rm, $"Shop{s}_SouthRail_R2", "Story/Childhood/Env/lux_balustrade",  new Vector2(rx + 4.85f, -3.85f), 2.55f, 190, false);
            }

            CreateWorldMarker(rm, $"Shop{s}_TitleSign",  TownShopPortals[s].title.ToUpperInvariant(), new Vector3(rx, isTownShop ? 5.15f : 4.10f, 0f), 2.5f, 220);
            CreateWorldMarker(rm, $"Shop{s}_ExitMarker", "[ KELUAR KE KOTA ]",                         new Vector3(rx,-4.85f, 0f), 2.8f, 220);

            addCol(rm, $"Col_Shop{s}_North",  new Vector2(rx,         3.55f), new Vector2(14.4f, 1.4f));
            addCol(rm, $"Col_Shop{s}_West",   new Vector2(rx - 6.55f, 0.00f), new Vector2( 1.3f, 9.5f));
            addCol(rm, $"Col_Shop{s}_East",   new Vector2(rx + 6.55f, 0.00f), new Vector2( 1.3f, 9.5f));
            addCol(rm, $"Col_Shop{s}_SouthL", new Vector2(rx - 4.10f,-4.25f), new Vector2( 5.4f, 1.2f));
            addCol(rm, $"Col_Shop{s}_SouthR", new Vector2(rx + 4.10f,-4.25f), new Vector2( 5.4f, 1.2f));

            if (s == 0)
            {
                SpawnEnvProp (rm, "Shop0_Cabinet",    "Story/Childhood/Town/shop_bakery_cabinet",     new Vector2(rx - 4.10f,  2.45f), 1.22f, 0, true, -0.80f);
                SpawnGlowProp(rm, "Shop0_Oven",       "Story/Childhood/Town/shop_bakery_oven_brick",  new Vector2(rx + 4.10f,  2.55f), 1.22f, new Vector3(0f,-0.15f,0f), new Color(1f, 0.62f, 0.22f, 0.45f));
                SpawnEnvProp (rm, "Shop0_Showcase",   "Story/Childhood/Town/shop_bakery_showcase",    new Vector2(rx - 0.15f,  1.25f), 1.18f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop0_RackTrays",  "Story/Childhood/Town/shop_bakery_rack_trays",  new Vector2(rx - 4.65f,  0.20f), 1.10f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop0_DoughTable", "Story/Childhood/Town/shop_bakery_dough",       new Vector2(rx + 3.85f,  0.35f), 1.12f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop0_TableWood",  "Story/Childhood/Town/shop_table_wood",         new Vector2(rx - 3.70f, -1.95f), 1.15f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop0_CakeStand",  "Story/Childhood/Town/shop_bakery_cake_stand",  new Vector2(rx - 3.70f, -1.65f), 0.95f, 0, true, -0.75f);
                SpawnEnvProp (rm, "Shop0_StoolL",     "Story/Childhood/Town/shop_stool_wood",         new Vector2(rx - 4.90f, -1.95f), 1.10f, 0, true, -0.30f);
                SpawnEnvProp (rm, "Shop0_StoolR",     "Story/Childhood/Town/shop_stool_wood",         new Vector2(rx - 2.50f, -1.95f), 1.10f, 0, true, -0.30f);
                SpawnEnvProp (rm, "Shop0_Chalkboard", "Story/Childhood/Town/shop_bakery_chalkboard",  new Vector2(rx - 1.70f, -2.55f), 0.92f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop0_Sacks",      "Story/Childhood/Town/shop_bakery_sacks",       new Vector2(rx + 4.60f, -2.25f), 0.95f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop0_FlourOpen",  "Story/Childhood/Town/shop_bakery_flour_open",  new Vector2(rx + 3.25f, -2.40f), 0.90f, 0, true, -0.45f);
            }
            else if (s == 1)
            {
                SpawnEnvProp (rm, "Shop1_Cabinet",    "Story/Childhood/Town/shop_bakery_cabinet",     new Vector2(rx - 4.15f,  2.45f), 1.20f, 0, true, -0.80f);
                SpawnGlowProp(rm, "Shop1_Oven",       "Story/Childhood/Town/shop_bakery_oven_brick",  new Vector2(rx + 2.15f,  2.55f), 1.22f, new Vector3(0f,-0.15f,0f), new Color(1f, 0.60f, 0.22f, 0.45f));
                SpawnEnvProp (rm, "Shop1_RackTrays",  "Story/Childhood/Town/shop_bakery_rack_trays",  new Vector2(rx + 4.70f,  0.40f), 1.08f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop1_Showcase",   "Story/Childhood/Town/shop_bakery_showcase",    new Vector2(rx - 0.65f,  1.25f), 1.18f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop1_DoughTable", "Story/Childhood/Town/shop_bakery_dough",       new Vector2(rx - 3.95f,  0.15f), 1.12f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop1_Pretzel",    "Story/Childhood/Town/shop_bakery_pretzel",     new Vector2(rx - 3.95f,  0.35f), 0.85f, 0, true, -0.75f);
                SpawnEnvProp (rm, "Shop1_BasketBuns", "Story/Childhood/Town/shop_bakery_basket_buns", new Vector2(rx + 4.70f, -1.15f), 0.92f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop1_BasketBag",  "Story/Childhood/Town/shop_bakery_basket_baguette", new Vector2(rx + 3.25f, -2.35f), 0.92f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop1_Sacks",      "Story/Childhood/Town/shop_bakery_sacks",       new Vector2(rx - 4.65f, -2.20f), 0.95f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop1_FlourOpen",  "Story/Childhood/Town/shop_bakery_flour_open",  new Vector2(rx - 3.30f, -2.45f), 0.90f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop1_Jams",       "Story/Childhood/Town/shop_bakery_jams",        new Vector2(rx + 4.75f, -2.35f), 0.92f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop1_Stool",      "Story/Childhood/Town/shop_stool_wood",         new Vector2(rx + 1.85f, -2.40f), 1.15f, 0, true, -0.30f);
            }
            else if (s == 2)
            {
                SpawnEnvProp (rm, "Shop2_FlowerTierA","Story/Childhood/Town/shop_flower_tier_a",      new Vector2(rx - 4.10f,  2.35f), 1.16f, 0, true, -0.75f);
                SpawnEnvProp (rm, "Shop2_RibbonRackL","Story/Childhood/Town/shop_ribbon_rack_lg",     new Vector2(rx - 1.95f,  2.60f), 1.08f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop2_RibbonRackR","Story/Childhood/Town/shop_ribbon_rack_sm",     new Vector2(rx + 1.95f,  2.60f), 1.08f, 0, true, -0.55f);
                SpawnEnvProp (rm, "Shop2_FlowerTierB","Story/Childhood/Town/shop_flower_tier_b",      new Vector2(rx + 4.10f,  2.35f), 1.16f, 0, true, -0.75f);
                SpawnEnvProp (rm, "Shop2_RibbonDesk", "Story/Childhood/Town/shop_ribbon_desk",        new Vector2(rx,          1.20f), 1.18f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop2_CraftDesk",  "Story/Childhood/Town/shop_craft_desk",         new Vector2(rx - 3.95f, -0.35f), 1.12f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop2_GiftPile",   "Story/Childhood/Town/shop_gift_pile",          new Vector2(rx + 4.05f, -0.35f), 1.05f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop2_PotLav",     "Story/Childhood/Town/shop_pot_lavender",       new Vector2(rx - 4.90f, -2.30f), 1.05f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop2_BasketDaisy","Story/Childhood/Town/shop_basket_daisies",     new Vector2(rx - 3.35f, -2.45f), 1.08f, 0, true, -0.40f);
                SpawnEnvProp (rm, "Shop2_FlowerCrate","Story/Childhood/Town/shop_flower_crate",       new Vector2(rx + 3.25f, -2.45f), 1.05f, 0, true, -0.40f);
                SpawnEnvProp (rm, "Shop2_PotRoses",   "Story/Childhood/Town/shop_pot_roses",          new Vector2(rx + 4.90f, -2.30f), 1.05f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop2_WaterCan",   "Story/Childhood/Town/shop_watering_can",       new Vector2(rx + 1.85f, -2.55f), 1.10f, 0, true, -0.35f);
            }
            else if (s == 3)
            {
                SpawnEnvProp (rm, "Shop3_CabPotsL",   "Story/Childhood/Town/shop_cabinet_pots",       new Vector2(rx - 4.45f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnEnvProp (rm, "Shop3_CabGemsL",   "Story/Childhood/Town/shop_cabinet_gems",       new Vector2(rx - 2.35f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnEnvProp (rm, "Shop3_CabGemsR",   "Story/Childhood/Town/shop_cabinet_gems_b",     new Vector2(rx + 2.35f,  2.45f), 1.35f, 0, true, -0.65f);
                SpawnEnvProp (rm, "Shop3_ShelfOpenR", "Story/Childhood/Town/shop_shelf_open",         new Vector2(rx + 4.45f,  2.45f), 1.32f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop3_MainTable",  "Story/Childhood/Town/shop_table_wood",         new Vector2(rx,          1.25f), 1.35f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_TrayGemsB",  "Story/Childhood/Town/shop_tray_gems_b",        new Vector2(rx,          1.40f), 1.20f, 0, true, -0.65f);
                SpawnEnvProp (rm, "Shop3_SideTableL", "Story/Childhood/Town/shop_table_wood",         new Vector2(rx - 3.90f, -0.35f), 1.22f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_TrayGemsA",  "Story/Childhood/Town/shop_tray_gems_a",        new Vector2(rx - 3.90f, -0.22f), 1.15f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop3_CrystalP",   "Story/Childhood/Town/shop_crystal_purple",     new Vector2(rx + 4.35f,  0.25f), 1.45f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_CrystalB",   "Story/Childhood/Town/shop_crystal_blue",       new Vector2(rx + 3.05f,  0.25f), 1.45f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_PotAmphora", "Story/Childhood/Town/shop_pot_amphora",        new Vector2(rx - 4.75f, -2.35f), 1.30f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_PotOlive",   "Story/Childhood/Town/shop_pot_olive",          new Vector2(rx - 3.45f, -2.45f), 1.30f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_PotTeal",    "Story/Childhood/Town/shop_pot_teal",           new Vector2(rx + 3.45f, -2.45f), 1.30f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_GemCrate",   "Story/Childhood/Town/shop_gem_crate",          new Vector2(rx + 4.75f, -2.35f), 1.25f, 0, true, -0.35f);
                SpawnEnvProp (rm, "Shop3_Stool",      "Story/Childhood/Town/shop_stool_wood",         new Vector2(rx - 2.25f, -2.45f), 1.20f, 0, true, -0.30f);
            }
            else if (s == 4)
            {
                SpawnGlowProp(rm, "Shop4_Forge",      "Story/Childhood/Town/shop_smith_forge",        new Vector2(rx + 4.10f,  2.50f), 0.68f, new Vector3(0f,-0.10f,0f), new Color(1f, 0.56f, 0.16f, 0.52f));
                SpawnEnvProp (rm, "Shop4_RackAxes",   "Story/Childhood/Town/fort_rack_axes",          new Vector2(rx - 2.65f,  2.65f), 2.15f, 0, true, -0.55f);
                SpawnEnvProp (rm, "Shop4_RackSpears", "Story/Childhood/Town/fort_rack_spears",        new Vector2(rx + 1.65f,  2.65f), 2.15f, 0, true, -0.55f);
                SpawnEnvProp (rm, "Shop4_IngotsIron", "Story/Childhood/Town/shop_smith_ingots_iron",  new Vector2(rx - 4.55f,  2.35f), 0.48f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop4_BenchMain",  "Story/Childhood/Town/armory_workbench",        new Vector2(rx - 0.40f,  1.25f), 1.95f, 0, true, -0.50f);
                SpawnEnvProp (rm, "Shop4_Hammer",     "Story/Childhood/Town/shop_smith_hammer_lg",    new Vector2(rx - 0.40f,  1.48f), 0.34f, 0, true, -0.80f);
                SpawnEnvProp (rm, "Shop4_IngotsSilv", "Story/Childhood/Town/shop_smith_ingots_silver",new Vector2(rx - 4.55f,  0.70f), 0.48f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop4_Anvil",      "Story/Childhood/Town/shop_smith_anvil",        new Vector2(rx + 1.85f,  0.45f), 0.46f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop4_Bucket",     "Story/Childhood/Town/shop_smith_bucket",       new Vector2(rx + 3.70f, -0.20f), 0.48f, 0, true, -0.45f);
                SpawnEnvProp (rm, "Shop4_Tongs",      "Story/Childhood/Town/shop_smith_tongs",        new Vector2(rx + 4.45f, -1.35f), 0.34f, 0, true, -0.30f);
                SpawnEnvProp (rm, "Shop4_Dummy2",     "Story/Childhood/Env/dummy_2",                  new Vector2(rx - 4.65f, -1.95f), 2.20f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop4_SwordRack",  "Story/Childhood/Env/rack_swords",              new Vector2(rx + 4.55f, -2.45f), 2.20f, 0, true, -0.60f);
                SpawnEnvProp (rm, "Shop4_Stool",      "Story/Childhood/Town/shop_stool_wood",         new Vector2(rx - 3.10f, -2.30f), 1.20f, 0, true, -0.30f);
            }
            else if (s == 5)
            {
                SpawnGlowProp(rm, "House5_Fireplace", "Story/Childhood/Env/lux_fireplace",        new Vector2(rx,          2.85f), 2.40f, new Vector3(0f,-0.22f,0f), new Color(1f, 0.62f, 0.24f, 0.45f));
                SpawnEnvProp (rm, "House5_Wardrobe",  "Story/Childhood/Env/lux_wardrobe",         new Vector2(rx - 4.75f,  2.65f), 2.45f, 0, true, -0.95f);
                SpawnEnvProp (rm, "House5_Bed",       "Story/Childhood/Env/lux_bed_single_a",     new Vector2(rx + 4.65f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnEnvProp (rm, "House5_Banquet",   "Story/Childhood/Env/table_banquet_chairs", new Vector2(rx - 3.30f, -0.80f), 3.35f, 0, true, -0.95f);
                SpawnEnvProp (rm, "House5_Sofa",      "Story/Childhood/Env/lux_sofa_chaise",      new Vector2(rx + 3.55f, -1.35f), 2.45f, 0, true, -0.75f);
                SpawnEnvProp (rm, "House5_Plant",     "Story/Childhood/Env/lux_plant_1",          new Vector2(rx - 5.15f, -2.45f), 2.15f, 0, true, -0.65f);
                SpawnEnvProp (rm, "House5_Clock",     "Story/Childhood/Env/lux_clock",            new Vector2(rx - 2.30f,  2.85f), 2.25f, 0, true, -0.95f);
            }
            else if (s == 6)
            {
                SpawnEnvProp (rm, "House6_Bed",       "Story/Childhood/Env/lux_bed_single_b",     new Vector2(rx - 4.60f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnEnvProp (rm, "House6_Study",     "Story/Childhood/Env/lux_desk_study",       new Vector2(rx + 4.15f,  2.45f), 2.45f, 0, true, -0.90f);
                SpawnEnvProp (rm, "House6_Book1",     "Story/Childhood/Env/book_pedestal_1",      new Vector2(rx - 1.95f,  2.75f), 2.25f, 0, true, -0.60f);
                SpawnEnvProp (rm, "House6_Book2",     "Story/Childhood/Env/book_pedestal_2",      new Vector2(rx + 1.95f,  2.75f), 2.25f, 0, true, -0.60f);
                SpawnEnvProp (rm, "House6_TeaChairs", "Story/Childhood/Env/lux_tea_chairs",       new Vector2(rx - 3.30f, -1.35f), 2.45f, 0, true, -0.70f);
                SpawnEnvProp (rm, "House6_Chest",     "Story/Childhood/Env/lux_chest_purple",     new Vector2(rx + 4.65f, -1.95f), 2.25f, 0, true, -0.55f);
                SpawnEnvProp (rm, "House6_Clock",     "Story/Childhood/Env/lux_clock",            new Vector2(rx,          2.90f), 2.25f, 0, true, -0.95f);
            }
            else
            {
                SpawnEnvProp (rm, "House7_Candel",    "Story/Childhood/Env/candelabra",           new Vector2(rx,          2.85f), 2.65f, 0, true, -0.65f);
                SpawnEnvProp (rm, "House7_Book1",     "Story/Childhood/Env/book_pedestal_1",      new Vector2(rx - 1.95f,  2.55f), 2.25f, 0, true, -0.60f);
                SpawnEnvProp (rm, "House7_Book2",     "Story/Childhood/Env/book_pedestal_2",      new Vector2(rx + 1.95f,  2.55f), 2.25f, 0, true, -0.60f);
                SpawnEnvProp (rm, "House7_Bed",       "Story/Childhood/Env/lux_bed_single_b",     new Vector2(rx + 4.65f,  2.55f), 2.50f, 0, true, -1.0f);
                SpawnEnvProp (rm, "House7_Vanity",    "Story/Childhood/Env/lux_vanity",           new Vector2(rx - 4.45f,  2.65f), 2.35f, 0, true, -0.95f);
                SpawnEnvProp (rm, "House7_BenchW",    "Story/Childhood/Env/lux_bench_marble",     new Vector2(rx - 3.45f, -1.45f), 2.45f, 0, true, -0.45f);
                SpawnEnvProp (rm, "House7_BenchE",    "Story/Childhood/Env/lux_bench_marble",     new Vector2(rx + 3.45f, -1.45f), 2.45f, 0, true, -0.45f);
                SpawnEnvProp (rm, "House7_PlantL",    "Story/Childhood/Env/lux_plant_2",          new Vector2(rx - 5.15f,  0.40f), 2.15f, 0, true, -0.65f);
                SpawnEnvProp (rm, "House7_PlantR",    "Story/Childhood/Env/lux_plant_1",          new Vector2(rx + 5.15f,  0.40f), 2.15f, 0, true, -0.65f);
            }
        }
    }

    private void CreateAmbientMotes()
    {
        motesRoot = new GameObject("Palace_AmbientMotes");
        Sprite glowSpr = GetRadialGlowSprite();
        for (int i = 0; i < 24; i++)
        {
            var pGo = new GameObject("PalaceMote_" + i);
            pGo.transform.SetParent(motesRoot.transform, false);
            Vector3 pPos = new Vector3(Random.Range(-22f, 22f), Random.Range(-5.5f, 4.5f), 0f);
            pGo.transform.position = pPos;
            float sz = Random.Range(0.18f, 0.34f);
            pGo.transform.localScale = new Vector3(sz, sz, 1f);
            var psr = pGo.AddComponent<SpriteRenderer>();
            psr.sprite = glowSpr;
            psr.color = new Color(0.88f, 0.65f, 1f, Random.Range(0.40f, 0.80f));
            psr.sortingOrder = 120;
            moteTransforms.Add(pGo.transform);
            moteBasePos.Add(pPos);
        }
    }

    private void SpawnGlowProp(Transform parent, string name, string path, Vector2 pos, float scale, Vector3 haloLocalOffset, Color haloColor, bool useYSort = true, int fixedOrder = 0)
    {
        Transform tr = SpawnEnvProp(parent, name, path, pos, scale, fixedOrder, useYSort, -0.95f);
        if (tr == null) return;

        var halo = new GameObject("PropHalo");
        halo.transform.SetParent(tr, false);
        halo.transform.localPosition = haloLocalOffset;
        halo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
        var hsr = halo.AddComponent<SpriteRenderer>();
        hsr.sprite = GetRadialGlowSprite();
        hsr.color = haloColor;
        hsr.sortingOrder = useYSort ? -220 : (fixedOrder - 1);
        pulseGlows.Add(hsr);
    }

    private Transform SpawnEnvProp(Transform parent, string name, string path, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        Sprite spr = Resources.Load<Sprite>(path);
        if (spr == null) return null;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;

        if (useYSort)
        {
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(footOffset, fixedOrder, false);
        }
        else
        {
            sr.sortingOrder = fixedOrder;
        }
        string key = Path.GetFileNameWithoutExtension(path);
        AttachRuntimeCollider(go, key, scale);
        return go.transform;
    }

    private void BuildYoungAether()
    {
        var go = new GameObject("YoungAether");
        playerTr = go.transform;
        playerTr.position = new Vector3(courtyardSpawnPos.x, courtyardSpawnPos.y, 0f);
        playerBaseScale = new Vector3(0.44f, 0.44f, 1f);
        playerTr.localScale = playerBaseScale;

        playerSr = go.AddComponent<SpriteRenderer>();
        playerSr.sprite = sprAetherFront;

        playerYs = go.AddComponent<YSortSprite>();
        playerYs.Configure(-0.55f, 5, true);

        playerRb = go.AddComponent<Rigidbody2D>();
        playerRb.bodyType = RigidbodyType2D.Dynamic;
        playerRb.gravityScale = 0f;
        playerRb.drag = 8f;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.offset = new Vector2(0f, -0.82f);
        col.size = new Vector2(0.80f, 0.62f);
        playerCol = col;

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(playerTr, false);
        sh.transform.localPosition = new Vector3(0f, -1.24f, 0f);
        sh.transform.localScale = new Vector3(1.20f, 0.38f, 1f);
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.65f);
        shSr.sortingOrder = -290;
    }

    private void BuildYoungElora()
    {
        var go = new GameObject("YoungElora");
        eloraTr = go.transform;
        eloraTr.position = new Vector3(spotGardenTraining.x, spotGardenTraining.y, 0f);
        eloraBaseScale = new Vector3(0.43f, 0.43f, 1f);
        eloraTr.localScale = eloraBaseScale;

        eloraSr = go.AddComponent<SpriteRenderer>();
        eloraSr.sprite = sprEloraFront;

        eloraYs = go.AddComponent<YSortSprite>();
        eloraYs.Configure(-0.54f, 4, true);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(eloraTr, false);
        sh.transform.localPosition = new Vector3(0f, -1.24f, 0f);
        sh.transform.localScale = new Vector3(1.20f, 0.38f, 1f);
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.62f);
        shSr.sortingOrder = -290;

        eloraPromptMarker = CreateWorldMarker(eloraTr, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
    }

    private void SetObjectiveText(string text)
    {
        if (txtObjective != null)
            txtObjective.text = StoryDialogueUI.SanitizeRpgText(text);
    }

    private GameObject EnsureWorldMarkerText(GameObject go, string label, float fontSize, int sortingOrder)
    {
        if (go == null) return null;
        Transform origParent = go.transform.parent;
        Vector3 origLocalPos = go.transform.localPosition;
        Quaternion origLocalRot = go.transform.localRotation;
        Vector3 origLocalScale = go.transform.localScale;
        bool wasActiveSelf = go.activeSelf;

        bool detachedForInit = !go.activeInHierarchy;
        if (detachedForInit)
        {
            go.transform.SetParent(null, false);
            if (!wasActiveSelf) go.SetActive(true);
        }

        var tmp = go.GetComponent<TextMeshPro>();
        if (tmp == null) tmp = go.AddComponent<TextMeshPro>();
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                          ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null)
        {
            if (tmp.font != font) tmp.font = font;
            if (tmp.fontSharedMaterial == null && font.material != null)
                tmp.fontSharedMaterial = font.material;
        }
        tmp.text = StoryDialogueUI.SanitizeRpgText(label);
        tmp.fontSize = Mathf.Max(fontSize, 3.3f);
        tmp.fontStyle = FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.86f, 0.56f, 1f);
        if (tmp.fontSharedMaterial != null)
        {
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(20, 16, 14, 255);
        }
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = sortingOrder;

        if (detachedForInit)
        {
            if (!wasActiveSelf) go.SetActive(false);
            go.transform.SetParent(origParent, false);
            go.transform.localPosition = origLocalPos;
            go.transform.localRotation = origLocalRot;
            go.transform.localScale = origLocalScale;
        }
        return go;
    }

    private GameObject CreateWorldMarker(Transform parent, string name, string label, Vector3 localPos, float fontSize, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return EnsureWorldMarkerText(go, label, fontSize, sortingOrder);
    }

    // =========================================================================
    // HUD
    // =========================================================================
    private void BuildHUD()
    {
        var cgo = new GameObject("Canvas_FlashbackHUD");
        hudCanvas = cgo.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 110;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        TMP_FontAsset rpgFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                             ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite hudStripSpr = Resources.Load<Sprite>("UI/rpg_hud_strip")
                          ?? Resources.Load<Sprite>("UI/btn_fantasy_normal");

        var objGo = new GameObject("ObjBanner", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(hudCanvas.transform, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -16f);
        ort.sizeDelta = new Vector2(780f, 48f);
        var oImg = objGo.GetComponent<Image>();
        if (hudStripSpr != null) { oImg.sprite = hudStripSpr; oImg.type = Image.Type.Sliced; oImg.color = Color.white; }
        else oImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        oImg.raycastTarget = false;

        var tGo = new GameObject("TxtObj", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(objGo.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 2f);
        trt.offsetMax = new Vector2(-18f, -2f);
        txtObjective = tGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtObjective.font = rpgFont;
        txtObjective.fontSize = 25f;
        txtObjective.fontStyle = FontStyles.Normal;
        txtObjective.alignment = TextAlignmentOptions.Center;
        txtObjective.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        txtObjective.raycastTarget = false;

        var badgeGo = new GameObject("ZoneBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(hudCanvas.transform, false);
        var brt = badgeGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(20f, -16f);
        brt.sizeDelta = new Vector2(285f, 48f);
        var bImg = badgeGo.GetComponent<Image>();
        if (hudStripSpr != null) { bImg.sprite = hudStripSpr; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
        else bImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        bImg.raycastTarget = false;

        var btGo = new GameObject("TxtZone", typeof(RectTransform), typeof(TextMeshProUGUI));
        btGo.transform.SetParent(badgeGo.transform, false);
        var btrt = btGo.GetComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.offsetMin = new Vector2(14f, 2f);
        btrt.offsetMax = new Vector2(-14f, -2f);
        txtZoneBadge = btGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtZoneBadge.font = rpgFont;
        txtZoneBadge.fontSize = 24f;
        txtZoneBadge.fontStyle = FontStyles.Normal;
        txtZoneBadge.alignment = TextAlignmentOptions.Center;
        txtZoneBadge.color = new Color(0.93f, 0.82f, 0.52f, 1f);
        txtZoneBadge.text = "Kota Asteria";
        txtZoneBadge.raycastTarget = false;

        var hintGo = new GameObject("HintBox", typeof(RectTransform), typeof(Image));
        hintGo.transform.SetParent(hudCanvas.transform, false);
        var hrt = hintGo.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0f, 1f);
        hrt.anchoredPosition = new Vector2(20f, -70f);
        hrt.sizeDelta = new Vector2(365f, 36f);
        var hImg = hintGo.GetComponent<Image>();
        if (hudStripSpr != null) { hImg.sprite = hudStripSpr; hImg.type = Image.Type.Sliced; hImg.color = new Color(1f, 1f, 1f, 0.84f); }
        else hImg.color = new Color(0.09f, 0.08f, 0.09f, 0.78f);
        hImg.raycastTarget = false;

        var htGo = new GameObject("TxtHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        htGo.transform.SetParent(hintGo.transform, false);
        var htrt = htGo.GetComponent<RectTransform>();
        htrt.anchorMin = Vector2.zero;
        htrt.anchorMax = Vector2.one;
        htrt.offsetMin = new Vector2(12f, 2f);
        htrt.offsetMax = new Vector2(-12f, -2f);
        txtHint = htGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtHint.font = rpgFont;
        txtHint.fontSize = 21f;
        txtHint.fontStyle = FontStyles.Normal;
        txtHint.alignment = TextAlignmentOptions.Center;
        txtHint.color = new Color(0.82f, 0.78f, 0.71f, 1f);
        txtHint.text = "Gerak: WASD/Panah   Aksi: [E]   Elora/Kusir: [F]";
        txtHint.raycastTarget = false;

        var skipGo = new GameObject("BtnSkipPrologue", typeof(RectTransform), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(hudCanvas.transform, false);
        var srt = skipGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(1f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(1f, 1f);
        srt.anchoredPosition = new Vector2(-20f, -16f);
        srt.sizeDelta = new Vector2(178f, 46f);
        var sImg = skipGo.GetComponent<Image>();
        if (hudStripSpr != null) { sImg.sprite = hudStripSpr; sImg.type = Image.Type.Sliced; sImg.color = Color.white; }
        else sImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        skipGo.GetComponent<Button>().onClick.AddListener(SkipToStage1Prologue);

        var stGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
        stGo.transform.SetParent(skipGo.transform, false);
        var stRT = stGo.GetComponent<RectTransform>();
        stRT.anchorMin = Vector2.zero;
        stRT.anchorMax = Vector2.one;
        stRT.offsetMin = Vector2.zero;
        stRT.offsetMax = Vector2.zero;
        var stTmp = stGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) stTmp.font = rpgFont;
        stTmp.fontSize = 22f;
        stTmp.fontStyle = FontStyles.Normal;
        stTmp.alignment = TextAlignmentOptions.Center;
        stTmp.color = new Color(0.90f, 0.84f, 0.70f, 1f);
        stTmp.text = "Lewati [Esc]";

        var fGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
        fGo.transform.SetParent(hudCanvas.transform, false);
        var frt = fGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fadeOverlay = fGo.GetComponent<Image>();
        fadeOverlay.color = new Color(0.04f, 0.03f, 0.04f, 1f);
        fadeOverlay.raycastTarget = false;

        titleCardRoot = new GameObject("TitleCard", typeof(RectTransform));
        titleCardRoot.transform.SetParent(hudCanvas.transform, false);
        var tcrt = titleCardRoot.GetComponent<RectTransform>();
        tcrt.anchorMin = Vector2.zero;
        tcrt.anchorMax = Vector2.one;
        tcrt.offsetMin = Vector2.zero;
        tcrt.offsetMax = Vector2.zero;

        var tmGo = new GameObject("MainTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tmGo.transform.SetParent(titleCardRoot.transform, false);
        var tmRT = tmGo.GetComponent<RectTransform>();
        tmRT.anchorMin = new Vector2(0.5f, 0.5f);
        tmRT.anchorMax = new Vector2(0.5f, 0.5f);
        tmRT.sizeDelta = new Vector2(1100f, 96f);
        tmRT.anchoredPosition = new Vector2(0f, 26f);
        txtTitleMain = tmGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtTitleMain.font = rpgFont;
        txtTitleMain.fontSize = 66f;
        txtTitleMain.fontStyle = FontStyles.Normal;
        txtTitleMain.alignment = TextAlignmentOptions.Center;
        txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, 0f);
        txtTitleMain.characterSpacing = 5f;
        txtTitleMain.text = "BORN AFTER THE END";

        var tsGo = new GameObject("SubTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tsGo.transform.SetParent(titleCardRoot.transform, false);
        var tsRT = tsGo.GetComponent<RectTransform>();
        tsRT.anchorMin = new Vector2(0.5f, 0.5f);
        tsRT.anchorMax = new Vector2(0.5f, 0.5f);
        tsRT.sizeDelta = new Vector2(1000f, 48f);
        tsRT.anchoredPosition = new Vector2(0f, -34f);
        txtTitleSub = tsGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtTitleSub.font = rpgFont;
        txtTitleSub.fontSize = 28f;
        txtTitleSub.fontStyle = FontStyles.Normal;
        txtTitleSub.alignment = TextAlignmentOptions.Center;
        txtTitleSub.color = new Color(0.88f, 0.76f, 0.48f, 0f);
        txtTitleSub.text = "Sepuluh Tahun Kemudian";
        titleCardRoot.SetActive(false);
    }

    // =========================================================================
    // ZONE TRANSITIONS (KOTA ASTERIA <-> HALAMAN ISTANA <-> DALAM ISTANA)
    // =========================================================================
    private void SetZoneActive(int zone, bool instant)
    {
        activeZone = zone;
        if (!instant)
        {
            cutsceneCamFocus = null;
            isCutsceneChoreoMoving = false;
            aetherEmoteActive = false;
            eloraEmoteActive = false;
            kingQueenDefending = false;
        }
        if (townRoot != null)       townRoot.SetActive(zone == 0);
        if (courtyardRoot != null)  courtyardRoot.SetActive(zone == 1);
        if (interiorRoot != null)   interiorRoot.SetActive(zone == 2);
        if (upperFloorRoot != null) upperFloorRoot.SetActive(zone == 3);
        if (shopsRoot != null)      shopsRoot.SetActive(zone == 4);

        if (npcTalkPrompt != null)
            npcTalkPrompt.SetActive(false);
        if (kusirPromptMarker != null)
            kusirPromptMarker.SetActive(false);

        if (mainCam != null)
        {
            if (zone == 0)
            {
                Color dayBg    = new Color(0.54f, 0.76f, 0.94f, 1f);
                Color sunsetBg = new Color(0.32f, 0.16f, 0.25f, 1f);
                mainCam.backgroundColor = Color.Lerp(dayBg, sunsetBg, townSunsetRatio);
            }
            else if (zone == 1)
            {
                mainCam.backgroundColor = new Color(0.08f, 0.05f, 0.16f, 1f);
            }
            else if (zone == 2)
            {
                mainCam.backgroundColor = new Color(0.03f, 0.015f, 0.06f, 1f);
            }
            else if (zone == 4)
            {
                mainCam.backgroundColor = new Color(0.05f, 0.03f, 0.07f, 1f);
            }
            else
            {
                mainCam.backgroundColor = new Color(0.04f, 0.02f, 0.07f, 1f);
            }
        }

        if (txtZoneBadge != null)
        {
            if (zone == 0)
                txtZoneBadge.text = townIsSunset
                    ? "Kota Asteria - Senja"
                    : "Kota Asteria";
            else if (zone == 1)
                txtZoneBadge.text = "Halaman Istana";
            else if (zone == 2)
                txtZoneBadge.text = "Dalam Istana";
            else if (zone == 4)
                txtZoneBadge.text = GetActiveShopTitle();
            else
                txtZoneBadge.text = "Lorong Istana Mewah";
        }
    }

    private IEnumerator TransitionTownToSunsetRoutine(float duration)
    {
        townIsSunset = true;
        Color dayBg       = new Color(0.54f, 0.76f, 0.94f, 1f);
        Color sunsetBg    = new Color(0.34f, 0.15f, 0.22f, 1f);
        Color daySky      = new Color(0.56f, 0.78f, 0.96f, 1f);
        Color sunsetSky   = new Color(0.72f, 0.34f, 0.28f, 1f);
        Color veilStart   = new Color(1.00f, 0.46f, 0.12f, 0.00f);
        Color veilTarget  = new Color(1.00f, 0.44f, 0.10f, 0.23f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            townSunsetRatio = u;
            if (mainCam != null && activeZone == 0)
                mainCam.backgroundColor = Color.Lerp(dayBg, sunsetBg, u);
            if (townSkyTintSr != null)
                townSkyTintSr.color = Color.Lerp(daySky, sunsetSky, u);
            if (townSunsetVeilSr != null)
                townSunsetVeilSr.color = Color.Lerp(veilStart, veilTarget, u);
            yield return null;
        }
        townSunsetRatio = 1f;
        SetZoneActive(0, instant: true);
    }

    private IEnumerator WalkThroughDoorStepRoutine(Vector2 stepDelta, float duration)
    {
        if (playerTr == null) yield break;
        bool prevCol = playerCol != null && playerCol.enabled;
        if (playerCol != null) playerCol.enabled = false;
        Vector2 endFace = stepDelta.sqrMagnitude > 0.001f ? stepDelta.normalized : Vector2.up;
        Vector2 aeTgt = (Vector2)playerTr.position + stepDelta;
        Vector2 elTgt = (eloraTr != null && eloraTr.gameObject.activeInHierarchy)
            ? (Vector2)eloraTr.position + stepDelta * 0.90f
            : aeTgt;
        float speed = Mathf.Max(1.6f, stepDelta.magnitude / Mathf.Max(0.15f, duration));
        yield return MoveDuoTogetherRoutine(aeTgt, elTgt, speed, endFace);
        if (playerCol != null) playerCol.enabled = prevCol;
    }

    private IEnumerator TransitionTownToCourtyardRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.75f);

        yield return WalkThroughDoorStepRoutine(new Vector2(0f, 0.70f), 0.24f);
        yield return FadeScreenRoutine(0f, 1f, 0.45f);

        SetZoneActive(1, instant: false);
        playerTr.position = new Vector3(courtyardSpawnPos.x, courtyardSpawnPos.y, 0f);
        lastFacing = Vector2.up;
        playerDir = 3;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(courtyardSpawnPos.x + 0.90f, courtyardSpawnPos.y, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.90f, 0.0f);
            eloraDir = 3;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[3][0]; eloraSr.flipX = false; }
            if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 1);

        yield return FadeScreenRoutine(1f, 0f, 0.48f);

        SetObjectiveText("Jelajahi Halaman Istana menuju Lapangan Latihan");
        isCutscene = false;
    }

    private IEnumerator TransitionToInteriorPalaceRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.75f);

        yield return WalkThroughDoorStepRoutine(new Vector2(0f, 0.65f), 0.22f);
        yield return FadeScreenRoutine(0f, 1f, 0.42f);

        SetZoneActive(2, instant: false);
        if (riftVortexRoot != null) riftVortexRoot.SetActive(false);
        kingQueenStanding = false;
        EnsureRoyalThroneMonarchs();
        AnimateKingAndQueen();
        playerTr.position = new Vector3(interiorSpawnPos.x, interiorSpawnPos.y, 0f);
        lastFacing = Vector2.up;
        playerDir = 3;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(interiorSpawnPos.x + 0.95f, interiorSpawnPos.y, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.95f, 0.0f);
            eloraDir = 3;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[3][0]; eloraSr.flipX = false; }
            if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 2);

        yield return FadeScreenRoutine(1f, 0f, 0.45f);

        SetObjectiveText("Susuri lorong istana & temui Ayahanda Raja & Ibunda Ratu");
        isCutscene = false;
    }

    private IEnumerator TransitionBackToCourtyardRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        yield return WalkThroughDoorStepRoutine(new Vector2(0f, -0.55f), 0.20f);
        yield return FadeScreenRoutine(0f, 1f, 0.35f);

        SetZoneActive(1, instant: false);
        playerTr.position = new Vector3(courtyardReturnPos.x, courtyardReturnPos.y, 0f);
        lastFacing = Vector2.down;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(courtyardReturnPos.x + 0.95f, courtyardReturnPos.y, 0f);
            eloraFollowingPlayer = true;
            eloraDir = 0;
        }
        if (gateBeaconMarker != null) gateBeaconMarker.SetActive(true);
        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 1);

        yield return FadeScreenRoutine(1f, 0f, 0.35f);
        SetObjectiveText("Masuk kembali lewat Gerbang Istana di Utara");
        isCutscene = false;
    }

    private IEnumerator TransitionInteriorToUpperFloorRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.65f);

        yield return WalkThroughDoorStepRoutine(new Vector2(0f, 0.72f), 0.24f);
        yield return FadeScreenRoutine(0f, 1f, 0.38f);

        SetZoneActive(3, instant: false);
        playerTr.position = new Vector3(upperCorridorSpawnPos.x, upperCorridorSpawnPos.y, 0f);
        lastFacing = Vector2.up;
        playerDir = 3;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(upperCorridorSpawnPos.x, upperCorridorSpawnPos.y - 0.92f, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.0f, -0.92f);
            eloraDir = 3;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[3][0]; eloraSr.flipX = false; }
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 3);

        yield return FadeScreenRoutine(1f, 0f, 0.38f);
        SetObjectiveText("Jelajahi Lorong Istana, Kamar Aether (Kiri) & Kamar Elora (Kanan)");
        isCutscene = false;
    }

    private IEnumerator TransitionUpperFloorToInteriorRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        yield return WalkThroughDoorStepRoutine(new Vector2(0f, -0.58f), 0.22f);
        yield return FadeScreenRoutine(0f, 1f, 0.38f);

        SetZoneActive(2, instant: false);
        if (riftVortexRoot != null) riftVortexRoot.SetActive(false);
        kingQueenStanding = false;
        EnsureRoyalThroneMonarchs();
        AnimateKingAndQueen();

        playerTr.position = new Vector3(interiorFromStairPos.x, interiorFromStairPos.y, 0f);
        lastFacing = Vector2.down;
        playerDir = 0;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(interiorFromStairPos.x, interiorFromStairPos.y + 0.92f, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.0f, 0.92f);
            eloraDir = 0;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[0][0]; eloraSr.flipX = false; }
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 2);

        yield return FadeScreenRoutine(1f, 0f, 0.38f);
        SetObjectiveText(storyStep >= 7 ? "Nikmati istana & ruang perjamuan, atau tekan [E] di Tahta" : "Temui Ayahanda Raja & Ibunda Ratu di Singgasana");
        isCutscene = false;
    }

    private IEnumerator TransitionEnterShopRoutine(ShopPortal portal)
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        PlayOneShotClip(sfxDoor, 0.55f, 1.02f);
        yield return WalkThroughDoorStepRoutine(new Vector2(0f, 0.52f), 0.20f);
        yield return FadeScreenRoutine(0f, 1f, 0.26f);

        activeShopIndex = portal.shopIndex;
        activeShopRoomX = portal.roomX;
        SetZoneActive(4, instant: false);

        playerTr.position = new Vector3(portal.roomX, -2.50f, 0f);
        lastFacing = Vector2.up;
        playerDir = 3;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(portal.roomX + 0.85f, -2.85f, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.85f, -0.35f);
            eloraDir = 3;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[3][0]; eloraSr.flipX = false; }
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 4);

        yield return FadeScreenRoutine(1f, 0f, 0.26f);
        SetObjectiveText($"Selamat datang di {portal.title} - Bicara penjual atau keluar lewat pintu selatan");
        isCutscene = false;
    }

    private IEnumerator TransitionExitShopRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        PlayOneShotClip(sfxDoor, 0.55f, 0.94f);
        yield return WalkThroughDoorStepRoutine(new Vector2(0f, -0.52f), 0.20f);
        yield return FadeScreenRoutine(0f, 1f, 0.26f);

        ShopPortal portal = TownShopPortals[Mathf.Clamp(activeShopIndex, 0, TownShopPortals.Length - 1)];
        SetZoneActive(0, instant: false);

        playerTr.position = new Vector3(portal.outsideReturnPos.x, portal.outsideReturnPos.y, 0f);
        lastFacing = Vector2.down;
        playerDir = 0;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(portal.outsideReturnPos.x + 0.88f, portal.outsideReturnPos.y - 0.10f, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.88f, -0.10f);
            eloraDir = 0;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[0][0]; eloraSr.flipX = false; }
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 0);

        yield return FadeScreenRoutine(1f, 0f, 0.26f);
        if (storyStep >= 2)
            SetObjectiveText("Menuju Gerbang Utara untuk pulang ke Istana");
        else if (storyStep == 1)
            SetObjectiveText("Jelajahi toko & pasar kota atau berjalan ke Taman Bangsawan di Utara");
        else
            SetObjectiveText("Jalan-jalan bersama Elora menuju Alun-Alun Tengah");
        isCutscene = false;
    }

    // =========================================================================
    // STORY & GAMEPLAY LOOP
    // =========================================================================
    private IEnumerator OpeningSequenceRoutine()
    {
        isCutscene = true;
        eloraFollowingPlayer = false;

        Coroutine enterWalk = StartCoroutine(MoveDuoTogetherRoutine(
            townSpawnPos + new Vector2(-0.35f, 1.25f),
            townSpawnPos + new Vector2(0.55f, 1.25f),
            2.0f,
            Vector2.up));
        yield return FadeScreenRoutine(1f, 0f, 0.68f);
        yield return enterWalk;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Putri Elora",
                "Akhirnya kita boleh keluar istana seharian, Kak Aether! Udara kota siang ini segar sekali, dan bau rotinya sudah tercium sampai sini!",
                null,
                "Kota Asteria",
                ColElora,
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Pangeran Aether",
                "Jangan lari terlalu jauh ya, Elora. Hari ini Kota Asteria jadi taman bermain kita — yuk lihat alun-alun dan toko-tokonya!",
                null,
                "Kota Asteria",
                ColAether,
                isFlashbackTint: false,
                voicePitch: 1.15f)
        }, onLineStarted: idx =>
        {
            if (idx == 0 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverHappy);
                SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.32f, 0f), "+", new Color(1.0f, 0.88f, 0.56f, 1f), 3.4f, 0.70f, 0.42f, null);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.20f, 0.25f));
            }
            else if (idx == 1)
            {
                ShowActorEmote(false, sprAetherOverSmile);
            }
        });

        ClearActorEmotes();
        eloraFollowingPlayer = true;
        eloraFlankOffset = new Vector2(0.90f, 0.0f);
        SetObjectiveText("Jalan-jalan bersama Elora menuju Alun-Alun Tengah");
        isCutscene = false;
    }

    private void Update()
    {
        float t = Time.time;

        for (int i = 0; i < moteTransforms.Count; i++)
        {
            var pt = moteTransforms[i];
            if (pt == null) continue;
            Vector3 b = moteBasePos[i];
            pt.position = b + new Vector3(
                Mathf.Sin(t * 0.7f + i * 0.8f) * 0.65f,
                Mathf.Cos(t * 0.55f + i * 1.1f) * 0.40f,
                0f);
        }

        for (int i = 0; i < pulseGlows.Count; i++)
        {
            var g = pulseGlows[i];
            if (g == null || !g.gameObject.activeInHierarchy) continue;
            Color c = g.color;
            bool inTownDay = activeZone == 0 && !townIsSunset;
            c.a = inTownDay
                ? 0.08f + 0.04f * Mathf.Sin(t * 2.5f + i)
                : 0.28f + 0.14f * Mathf.Sin(t * 3.1f + i * 1.4f);
            g.color = c;
        }

        for (int i = 0; i < riftSpins.Count; i++)
        {
            if (riftSpins[i] != null)
                riftSpins[i].Rotate(0f, 0f, (i % 2 == 0 ? 95f : -160f) * Time.deltaTime);
        }

        if (eloraPromptMarker != null && eloraPromptMarker.activeInHierarchy)
            eloraPromptMarker.transform.localPosition = new Vector3(0f, 1.56f + Mathf.Sin(t * 3.8f) * 0.08f, 0f);

        if (townGateBeaconMarker != null && townGateBeaconMarker.activeInHierarchy)
        {
            Vector3 p = townGateBeaconMarker.transform.position;
            townGateBeaconMarker.transform.position = new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.45f + Mathf.Sin(t * 3.5f) * 0.10f, p.z);
        }

        if (gateBeaconMarker != null && gateBeaconMarker.activeInHierarchy)
        {
            Vector3 p = gateBeaconMarker.transform.position;
            gateBeaconMarker.transform.position = new Vector3(castleKeepDoorPos.x, castleKeepDoorPos.y + 1.35f + Mathf.Sin(t * 3.5f) * 0.10f, p.z);
        }

        if (stairUpMarker != null && activeZone == 2)
        {
            Vector3 p = stairUpMarker.transform.position;
            stairUpMarker.transform.position = new Vector3(stairUpPos.x, stairUpPos.y + 1.50f + Mathf.Sin(t * 3.2f) * 0.08f, p.z);
        }

        if (stairDownMarker != null && activeZone == 3)
        {
            Vector3 p = stairDownMarker.transform.position;
            stairDownMarker.transform.position = new Vector3(stairDownPos.x, stairDownPos.y - 1.05f + Mathf.Sin(t * 3.2f) * 0.08f, p.z);
        }

        if (activeZone == 3 && txtZoneBadge != null && playerTr != null)
        {
            float px = playerTr.position.x, py = playerTr.position.y;
            if (py > 2.4f && px < -0.5f)      txtZoneBadge.text = "Kamar Pangeran Aether";
            else if (py > 2.4f && px > 0.5f)  txtZoneBadge.text = "Kamar Putri Elora";
            else                              txtZoneBadge.text = "Lorong Istana Mewah";
        }

        idleAnimPhase += Time.deltaTime;
        UpdateEloraCompanionFollow();
        AnimateEloraIdle();
        AnimateTownNpcs();
        AnimateEnvironmentAmbience();
        AnimateParkedCarriagesAndKusirs(Time.deltaTime);
        if (activeZone == 2) AnimateKingAndQueen();
        UpdateCarriageDustEffects(Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Escape) && !isCutscene)
        {
            ForceEndSeatAndCarriageForCutscene();
            SkipToStage1Prologue();
            return;
        }

        UpdateCameraFollow();

        if (isCutscene || playerTr == null)
        {
            moveInput = Vector2.zero;
            isPlayerMoving = false;
            if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
            if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            AnimateAetherIdle();
            return;
        }

        if (isActionHop)
        {
            moveInput = Vector2.zero;
            isPlayerMoving = false;
            if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
            if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            return;
        }

        if (activeSeat != null)
        {
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            UpdateSeatedState();
            return;
        }

        if (activeCarriage != null)
        {
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            UpdateCarriageDriving();
            CheckZoneTransitionsAndStory();
            return;
        }

        ReadMovementInputAndVisuals();
        UpdateWorldInteractions();
        CheckZoneTransitionsAndStory();
    }

    private void AnimateTownNpcs()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < townNpcs.Count; i++)
        {
            var n = townNpcs[i];
            if (n.zone != activeZone || n.tr == null || n.sr == null || n.dirFrames == null) continue;

            float phase = idleAnimPhase + n.animOffset;
            if (n.saluteTimer > 0f) n.saluteTimer = Mathf.Max(0f, n.saluteTimer - dt);

            bool isTalking = (activeTalkingNpc == n);
            bool isSaluting = n.saluteTimer > 0f;
            float distToPlayer = playerTr != null ? Vector2.Distance((Vector2)playerTr.position, n.logicalPos) : 99f;
            bool playerNear = distToPlayer < (n.isGuard ? 3.25f : 2.35f);
            bool isMoving = false;
            Vector2 toPlayer = playerTr != null ? ((Vector2)playerTr.position - n.logicalPos) : Vector2.down;

            if (isTalking || isSaluting || playerNear)
            {
                n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y, 0f);
                if (n.isGuard && playerTr != null)
                {
                    bool playerBehind = !isSaluting && toPlayer.y > 0.65f && Mathf.Abs(toPlayer.y) >= Mathf.Abs(toPlayer.x) * 0.72f;
                    n.facingDir = playerBehind ? 3 : 0;
                }
                else if (playerTr != null)
                {
                    n.facingDir = (isTalking || isSaluting) ? 0 : VectorToDirIndex(toPlayer);
                }
            }
            else if (n.route != null && n.route.Length > 1)
            {
                if (n.waitTimer > 0f)
                {
                    n.waitTimer -= dt;
                    n.facingDir = n.isGuard ? 0 : n.pauseDir;
                    n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y, 0f);
                }
                else
                {
                    Vector2 target = n.route[n.wpIndex];
                    Vector2 toTarget = target - n.logicalPos;
                    if (toTarget.sqrMagnitude < 0.0025f)
                    {
                        n.logicalPos = target;
                        n.tr.position = new Vector3(target.x, target.y, 0f);
                        n.wpIndex = (n.wpIndex + 1) % n.route.Length;
                        n.waitTimer = n.pauseDuration;
                        n.facingDir = n.isGuard ? 0 : n.pauseDir;
                    }
                    else
                    {
                        // Kecepatan berdenyut halus sesuai irama dorongan kaki + pelan lembut saat tiba di titik berhenti
                        float preArc = Mathf.Abs(Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f));
                        float edgeEase = Mathf.Clamp01(toTarget.magnitude * 1.6f);
                        float curSpeed = n.moveSpeed * (0.76f + 0.44f * preArc) * Mathf.Max(0.45f, edgeEase);
                        n.logicalPos = Vector2.MoveTowards(n.logicalPos, target, curSpeed * dt);
                        n.facingDir = VectorToDirIndex(toTarget);
                        n.walkPhase += dt * (5.8f + n.moveSpeed * 1.8f);
                        float stepY = Mathf.Abs(Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f)) * (n.isGuard ? 0.045f : 0.065f);
                        n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y + stepY, 0f);
                        isMoving = true;
                    }
                }
            }
            else if (n.route != null && n.route.Length == 1)
            {
                n.facingDir = n.pauseDir;
                n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y, 0f);
            }

            int dir = Mathf.Clamp(n.facingDir, 0, 3);
            if ((isSaluting || isTalking) && n.saluteSprite != null)
            {
                n.sr.sprite = n.saluteSprite;
                n.sr.flipX = n.isGuard && (toPlayer.x > 0.45f) && !isSaluting;
            }
            else if (!isMoving && !playerNear && n.workFrames != null && n.workFrames.Length >= 2)
            {
                int wf = Mathf.FloorToInt(Mathf.Max(0f, phase) * 2.1f) & 1;
                n.sr.sprite = n.workFrames[wf];
                n.sr.flipX = false;
            }
            else
            {
                int frame = isMoving ? (Mathf.FloorToInt(n.walkPhase) % 4) : 0;
                Sprite spr = n.dirFrames[dir][frame];
                if (spr != null) n.sr.sprite = spr;

                if (n.isGuard && (playerNear || isTalking) && dir == 0)
                    n.sr.flipX = toPlayer.x > 0.35f;
                else
                    n.sr.flipX = n.hasSideOnly && dir == 2;
            }

            if (isSaluting)
            {
                float bowPhase = Mathf.Clamp01(1f - (n.saluteTimer / 0.78f));
                float bow = Mathf.Sin(bowPhase * Mathf.PI);
                float dipY = n.isGuard ? 0.09f : 0.14f;
                float widenX = n.isGuard ? 0.045f : 0.07f;
                float tilt = n.isGuard ? 0f : ((toPlayer.x >= 0f ? -1f : 1f) * bow * 4.5f);
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f + bow * widenX),
                    n.baseScale.y * (1f - bow * dipY),
                    1f);
                n.tr.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else if (isMoving)
            {
                float strideSin = Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f);
                float liftArc = Mathf.Abs(strideSin);
                // Sedikit memantul padat saat kaki menapak tanah (1-liftArc), tidak ditarik melar ke bawah
                float contactSquash = (1f - liftArc) * 0.022f;
                float tilt = strideSin * 2.0f;
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f + contactSquash * 0.5f),
                    n.baseScale.y * (1f - contactSquash),
                    1f);
                n.tr.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else
            {
                float breath = Mathf.Sin(phase * 2.2f);
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f - breath * 0.015f),
                    n.baseScale.y * (1f + breath * 0.025f),
                    1f);
                n.tr.localRotation = Quaternion.identity;
            }
        }
    }

    private void UpdateWorldInteractions()
    {
        RideableCarriage nearKusirCar = (!isCutscene && !isActionHop && playerTr != null)
            ? FindNearestKusirCarriage(2.85f)
            : null;
        if (kusirPromptMarker != null)
        {
            if (nearKusirCar != null && nearKusirCar.kusirStandTr != null)
            {
                kusirPromptMarker.SetActive(true);
                kusirPromptMarker.transform.position = nearKusirCar.kusirStandTr.position + new Vector3(0f, 1.38f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
            }
            else
            {
                kusirPromptMarker.SetActive(false);
            }
        }

        if (!isCutscene && !isActionHop && playerTr != null && Input.GetKeyDown(KeyCode.F) && Time.time >= actionLockUntil)
        {
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            if (nearKusirCar != null)
                StartCoroutine(TalkToKusirRoutine(nearKusirCar));
            else if (eloraTr != null && eloraTr.gameObject.activeInHierarchy)
                StartCoroutine(TalkToEloraRoutine());
            return;
        }

        nearestCarriage = null;
        nearestSeat = null;
        nearestInspectable = null;
        hasNearestShopPortal = false;
        nearestTownNpc = null;
        if (playerTr == null || isActionHop)
        {
            if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
            if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
            return;
        }

        Vector2 pPos = playerTr.position;
        float bestDist = 999f;
        float npcBestDist = 999f;
        TownNpcEntry candNpc = FindNearestTownNpc(pPos, out npcBestDist);

        if (activeZone == 0 && activeCarriage == null)
        {
            for (int i = 0; i < TownShopPortals.Length; i++)
            {
                float d = Vector2.Distance(pPos, TownShopPortals[i].outsideDoorPos);
                if (d <= 1.85f && d < bestDist)
                {
                    bestDist = d;
                    nearestShopPortal = TownShopPortals[i];
                    hasNearestShopPortal = true;
                }
            }
        }

        for (int i = 0; i < rideableCarriages.Count; i++)
        {
            var c = rideableCarriages[i];
            if (c.zone != activeZone || c.tr == null || !c.tr.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pPos, c.tr.position);
            if (d <= 2.85f && d < bestDist)
            {
                bestDist = d;
                hasNearestShopPortal = false;
                nearestCarriage = c;
            }
        }

        for (int i = 0; i < interactiveSeats.Count; i++)
        {
            var s = interactiveSeats[i];
            if (s.zone != activeZone || s.root == null || !s.root.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pPos, s.root.position);
            if (d <= s.interactRadius && d < bestDist)
            {
                bestDist = d;
                hasNearestShopPortal = false;
                nearestCarriage = null;
                nearestSeat = s;
            }
        }

        for (int i = 0; i < inspectableProps.Count; i++)
        {
            var p = inspectableProps[i];
            if (p.zone != activeZone || p.root == null || !p.root.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pPos, p.root.position);
            if (d <= p.interactRadius && d < bestDist)
            {
                bestDist = d;
                hasNearestShopPortal = false;
                nearestCarriage = null;
                nearestSeat = null;
                nearestInspectable = p;
            }
        }

        bool canAudience = (activeZone == 2 && storyStep == 7 && Vector2.Distance(pPos, new Vector2(0f, 4.45f)) <= 3.75f && nearestSeat == null);
        if (canAudience) bestDist = Mathf.Min(bestDist, Vector2.Distance(pPos, new Vector2(0f, 4.45f)));

        bool canExitShop = (activeZone == 4 && !hasNearestShopPortal && nearestSeat == null && Mathf.Abs(pPos.x - activeShopRoomX) <= 1.65f && pPos.y <= -2.85f);
        if (canExitShop) bestDist = Mathf.Min(bestDist, Vector2.Distance(pPos, new Vector2(activeShopRoomX, -3.50f)));

        bool npcWins = (candNpc != null) && (bestDist >= 900f || ((hasNearestShopPortal || canExitShop) ? (npcBestDist + 0.25f < bestDist) : (npcBestDist <= bestDist)));
        if (npcWins)
        {
            nearestTownNpc = candNpc;
            hasNearestShopPortal = false;
            nearestCarriage = null;
            nearestSeat = null;
            nearestInspectable = null;
            if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
            if (npcTalkPrompt != null)
            {
                npcTalkPrompt.SetActive(true);
                npcTalkPrompt.transform.position = nearestTownNpc.tr.position + new Vector3(0f, 1.38f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
            }
            if ((Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) && Time.time >= actionLockUntil)
            {
                if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
                StartCoroutine(TalkToTownNpcRoutine(nearestTownNpc));
            }
            return;
        }

        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        if (actionPromptMarker != null)
        {
            if (hasNearestShopPortal)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = new Vector3(
                    nearestShopPortal.outsideDoorPos.x,
                    nearestShopPortal.outsideDoorPos.y + 1.38f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = nearestShopPortal.promptText;
            }
            else if (nearestCarriage != null)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = nearestCarriage.tr.position + new Vector3(0f, 1.55f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = "[E] Naik Kereta Kuda";
            }
            else if (nearestSeat != null)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = nearestSeat.root.position + new Vector3(0f, 1.28f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = nearestSeat.prompt;
            }
            else if (canAudience)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = new Vector3(0f, 6.05f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = "[E] Bicara Raja & Ratu";
            }
            else if (canExitShop)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = new Vector3(activeShopRoomX, -2.55f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = "[E] Keluar ke Kota";
            }
            else if (nearestInspectable != null)
            {
                actionPromptMarker.SetActive(true);
                actionPromptMarker.transform.position = nearestInspectable.root.position + new Vector3(0f, 1.32f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
                if (actionPromptTmp != null) actionPromptTmp.text = nearestInspectable.prompt;
            }
            else
            {
                actionPromptMarker.SetActive(false);
            }
        }

        if (Input.GetKeyDown(KeyCode.E) && Time.time >= actionLockUntil)
        {
            if (kusirPromptMarker != null) kusirPromptMarker.SetActive(false);
            if (hasNearestShopPortal)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionEnterShopRoutine(nearestShopPortal));
            }
            else if (nearestCarriage != null)
                StartCoroutine(BoardCarriageRoutine(nearestCarriage));
            else if (nearestSeat != null)
                StartCoroutine(SitDownRoutine(nearestSeat));
            else if (canAudience)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(PromptThroneAudienceChoiceRoutine());
            }
            else if (canExitShop)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionExitShopRoutine());
            }
            else if (nearestInspectable != null)
            {
                StartCoroutine(HandleInspectableRoutine(nearestInspectable));
            }
        }
    }

    private TownNpcEntry FindNearestTownNpc(Vector2 pPos, out float bestDist)
    {
        TownNpcEntry best = null;
        bestDist = 999f;
        for (int i = 0; i < townNpcs.Count; i++)
        {
            var n = townNpcs[i];
            if (n.zone != activeZone || n.tr == null || !n.tr.gameObject.activeInHierarchy) continue;
            float maxR = n.interactRadius > 0f ? n.interactRadius : 2.15f;
            float d = Vector2.Distance(pPos, n.tr.position);
            if (d <= maxR && d < bestDist)
            {
                bestDist = d;
                best = n;
            }
        }
        return best;
    }

    private sealed class DustPuff
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector3 vel;
        public float age;
        public float life;
    }
    private readonly List<DustPuff> carriageDusts = new List<DustPuff>();

    private void BindInteractiveEnvironment()
    {
        interactiveSeats.Clear();
        inspectableProps.Clear();
        rideableCarriages.Clear();
        ambientProps.Clear();

        ambFlagRoyalFrames     = LoadSpritePair("Story/Childhood/Env/flag_royal_1",     "Story/Childhood/Env/flag_royal_2");
        ambFortBrazierFrames   = LoadSpritePair("Story/Childhood/Town/fort_brazier_1",  "Story/Childhood/Town/fort_brazier_2");
        vfxFireOrangeFrames    = LoadSpriteSeries("Env", "vfx_fire_orange",  3, null);
        vfxFirePurpleFrames    = LoadSpriteSeries("Env", "vfx_fire_purple",  3, null);
        vfxWaterSplashFrames   = LoadSpriteSeries("Env", "vfx_water_splash", 3, null);

        if (actionPromptMarker == null)
        {
            actionPromptMarker = CreateWorldMarker(transform, "World_ActionPrompt", "[E] Duduk", Vector3.zero, 3.2f, 225);
            actionPromptTmp = actionPromptMarker.GetComponent<TextMeshPro>();
        }
        actionPromptMarker.SetActive(false);
        if (kusirPromptMarker == null)
            kusirPromptMarker = CreateWorldMarker(transform, "World_KusirPrompt", "[F] Bicara Kusir", Vector3.zero, 3.0f, 224);
        kusirPromptMarker.SetActive(false);

        ScanZoneInteractives(townRoot, 0);
        ScanZoneInteractives(courtyardRoot, 1);
        ScanZoneInteractives(interiorRoot, 2);
        ScanZoneInteractives(upperFloorRoot, 3);
        ScanZoneInteractives(shopsRoot, 4);
        PairNearbySingleStools();
        EnsureRoyalThroneMonarchs();
        if (riftVortexRoot != null) riftVortexRoot.SetActive(false);
    }

    private void PairNearbySingleStools()
    {
        for (int i = 0; i < interactiveSeats.Count; i++)
        {
            var a = interactiveSeats[i];
            if (a.root == null || !a.singleSeat || a.seatKind != "stool") continue;
            InteractiveSeat bestPartner = null;
            float bestD = 3.25f;
            for (int j = 0; j < interactiveSeats.Count; j++)
            {
                if (i == j) continue;
                var b = interactiveSeats[j];
                if (b.root == null || b.zone != a.zone || !b.singleSeat || b.seatKind != "stool") continue;
                float d = Vector2.Distance(a.root.position, b.root.position);
                if (d > 0.25f && d < bestD)
                {
                    bestD = d;
                    bestPartner = b;
                }
            }
            if (bestPartner != null)
            {
                a.singleSeat = false;
                bestPartner.singleSeat = false;
                Vector2 deltaAB = (Vector2)bestPartner.root.position - (Vector2)a.root.position;
                a.eloraOffset = deltaAB + bestPartner.aetherOffset;
                bestPartner.eloraOffset = -deltaAB + a.aetherOffset;
                a.seatKind = "cafe_table";
                bestPartner.seatKind = "cafe_table";
            }
        }
    }

    private Sprite[] LoadSpritePair(string pathA, string pathB)
    {
        Sprite a = Resources.Load<Sprite>(pathA);
        Sprite b = Resources.Load<Sprite>(pathB);
        if (a != null && b != null) return new[] { a, b };
        return null;
    }

    private void TryRegisterAmbientProp(SpriteRenderer sr, int zoneIdx, string sprKey)
    {
        if (sr == null || sr.gameObject.name == "AnimVfxOverlay") return;

        AmbientAnimKind kind;
        Sprite[] pair = null;
        Sprite[] ovFrames = null;
        Vector3 ovPos = Vector3.zero;
        Vector3 ovScale = new Vector3(0.32f, 0.32f, 1f);

        if (sprKey == "flag_royal_1" || sprKey == "flag_royal_2")
        {
            kind = AmbientAnimKind.FlagWind;
            pair = ambFlagRoyalFrames;
        }
        else if (sprKey == "fort_brazier_1" || sprKey == "fort_brazier_2")
        {
            kind = AmbientAnimKind.FlameFlicker;
            pair = ambFortBrazierFrames;
        }
        else if (sprKey == "shop_bakery_oven_brick")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFireOrangeFrames;
            ovPos = new Vector3(0f, -0.08f, 0f);
            ovScale = new Vector3(0.42f, 0.34f, 1f);
        }
        else if (sprKey == "bakery_oven")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFireOrangeFrames;
            ovPos = new Vector3(0f, -0.18f, 0f);
            ovScale = new Vector3(0.34f, 0.28f, 1f);
        }
        else if (sprKey == "shop_smith_forge")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFireOrangeFrames;
            ovPos = new Vector3(-0.12f, -0.30f, 0f);
            ovScale = new Vector3(0.72f, 0.58f, 1f);
        }
        else if (sprKey == "lux_fireplace")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFireOrangeFrames;
            ovPos = new Vector3(0f, -0.24f, 0f);
            ovScale = new Vector3(0.26f, 0.22f, 1f);
        }
        else if (sprKey == "brazier_bowl_1" || sprKey == "lux_brazier")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFirePurpleFrames;
            ovPos = new Vector3(0f, sprKey == "lux_brazier" ? 0.30f : 0.24f, 0f);
            ovScale = new Vector3(0.22f, 0.22f, 1f);
        }
        else if (sprKey == "brazier_purple_1" || sprKey == "brazier_purple_2")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFirePurpleFrames;
            ovPos = new Vector3(0f, 0.14f, 0f);
            ovScale = new Vector3(0.24f, 0.24f, 1f);
        }
        else if (sprKey == "fire_purple_1" || sprKey == "fire_purple_2")
        {
            kind = AmbientAnimKind.FlameFlicker;
            ovFrames = vfxFirePurpleFrames;
            ovPos = new Vector3(0f, 0.02f, 0f);
            ovScale = new Vector3(0.28f, 0.28f, 1f);
        }
        else if (sprKey == "fountain_purple" || sprKey == "fountain_noble")
        {
            kind = AmbientAnimKind.FountainWater;
            ovFrames = vfxWaterSplashFrames;
            bool isNoble = (sprKey == "fountain_noble");
            ovPos = new Vector3(0f, isNoble ? 0.12f : 0.16f, 0f);
            ovScale = isNoble ? new Vector3(0.30f, 0.25f, 1f) : new Vector3(0.36f, 0.30f, 1f);
        }
        else
        {
            return;
        }

        SpriteRenderer ovSr = null;
        if (ovFrames != null && ovFrames.Length > 0)
        {
            Transform oldOv = sr.transform.Find("AnimVfxOverlay");
            if (oldOv != null) Destroy(oldOv.gameObject);
            var ovGo = new GameObject("AnimVfxOverlay");
            ovGo.transform.SetParent(sr.transform, false);
            ovGo.transform.localPosition = ovPos;
            ovGo.transform.localScale = ovScale;
            ovSr = ovGo.AddComponent<SpriteRenderer>();
            ovSr.sprite = ovFrames[0];
            ovSr.color = new Color(1f, 1f, 1f, 0.88f);
            ovSr.sortingOrder = sr.sortingOrder + 2;
        }

        float ph = Mathf.Repeat(Mathf.Abs(sr.transform.position.x * 0.73f + sr.transform.position.y * 0.41f) + ambientProps.Count * 0.57f, 100f);
        ambientProps.Add(new AmbientPropAnim {
            tr = sr.transform,
            sr = sr,
            zone = zoneIdx,
            kind = kind,
            frames = pair,
            vfxOverlaySr = ovSr,
            vfxFrames = ovFrames,
            phase = ph,
            nextSplashTime = Time.time + 0.65f + (ambientProps.Count % 4) * 0.35f
        });
    }

    private void AnimateEnvironmentAmbience()
    {
        float t = Time.time;
        for (int i = 0; i < ambientProps.Count; i++)
        {
            var a = ambientProps[i];
            if (a.zone != activeZone || a.tr == null || a.sr == null || !a.tr.gameObject.activeInHierarchy) continue;

            float p = Mathf.Max(0f, t + a.phase);
            if (a.vfxOverlaySr != null && a.vfxFrames != null && a.vfxFrames.Length > 0)
            {
                int vf = Mathf.FloorToInt(p * (a.kind == AmbientAnimKind.FountainWater ? 4.8f : 6.4f)) % a.vfxFrames.Length;
                a.vfxOverlaySr.sprite = a.vfxFrames[vf];
                a.vfxOverlaySr.sortingOrder = a.sr.sortingOrder + 2;
            }

            if (a.kind == AmbientAnimKind.FlagWind)
            {
                if (a.frames != null && a.frames.Length >= 2)
                    a.sr.sprite = a.frames[Mathf.FloorToInt(p * 3.4f) & 1];
            }
            else if (a.kind == AmbientAnimKind.FlameFlicker)
            {
                if (a.frames != null && a.frames.Length >= 2)
                    a.sr.sprite = a.frames[Mathf.FloorToInt(p * 4.8f) & 1];
                if (a.vfxOverlaySr == null && t >= a.nextSplashTime)
                {
                    a.nextSplashTime = t + 1.85f;
                    float ox = Mathf.Sin(t * 1.9f + a.phase) * 0.14f;
                    SpawnFloatingWorldText(
                        a.tr.position + new Vector3(ox, 0.28f, 0f),
                        "+",
                        new Color(1.0f, 0.78f, 0.36f, 0.78f),
                        2.3f, 0.68f, 0.36f, null);
                }
            }
            else if (a.kind == AmbientAnimKind.FountainWater)
            {
                if (t >= a.nextSplashTime)
                {
                    a.nextSplashTime = t + 1.15f;
                    float ox = Mathf.Sin(t * 2.3f + a.phase) * 0.45f;
                    SpawnFloatingWorldText(
                        a.tr.position + new Vector3(ox, 0.44f, 0f),
                        "+",
                        new Color(0.74f, 0.92f, 1.0f, 0.85f),
                        2.6f, 0.72f, 0.46f, null);
                }
            }
        }
    }

    private void CreateShadowChild(Transform parent, Vector3 localPos, Vector3 localScale)
    {
        var sh = new GameObject("Shadow");
        sh.transform.SetParent(parent, false);
        sh.transform.localPosition = localPos;
        sh.transform.localScale = localScale;
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.50f);
        shSr.sortingOrder = -120;
    }

    private void EnsureRoyalThroneMonarchs()
    {
        if (interiorRoot == null) return;
        Transform hallParent = interiorRoot.transform.Find("Walls_ThroneAndArches") ?? interiorRoot.transform;

        Transform tKing = interiorRoot.transform.Find("NPC_Raja_Aldric");
        if (tKing == null) tKing = hallParent.Find("NPC_Raja_Aldric");
        if (tKing == null)
        {
            var go = new GameObject("NPC_Raja_Aldric");
            go.transform.SetParent(hallParent, false);
            go.transform.position = kingThroneSitPos;
            go.transform.localScale = kingQueenScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rajaSitIdleSpr ?? ((rajaSitFrames != null && rajaSitFrames.Length > 0) ? rajaSitFrames[0] : null);
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(-0.90f, 18, true);
            CreateShadowChild(go.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.55f, 0.18f, 1f));
            tKing = go.transform;
        }
        kingNpcTr = tKing;
        kingNpcSr = tKing.GetComponent<SpriteRenderer>();
        kingNpcYs = tKing.GetComponent<YSortSprite>();

        Transform tQueen = interiorRoot.transform.Find("NPC_Ratu_Sylvia");
        if (tQueen == null) tQueen = hallParent.Find("NPC_Ratu_Sylvia");
        if (tQueen == null)
        {
            var go = new GameObject("NPC_Ratu_Sylvia");
            go.transform.SetParent(hallParent, false);
            go.transform.position = queenThroneSitPos;
            go.transform.localScale = kingQueenScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ratuSitIdleSpr ?? ((ratuSitFrames != null && ratuSitFrames.Length > 0) ? ratuSitFrames[0] : null);
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(-0.90f, 18, true);
            CreateShadowChild(go.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.55f, 0.18f, 1f));
            tQueen = go.transform;
        }
        queenNpcTr = tQueen;
        queenNpcSr = tQueen.GetComponent<SpriteRenderer>();
        queenNpcYs = tQueen.GetComponent<YSortSprite>();
        kingQueenStanding = false;
        kingQueenDefending = false;
        isRoyalTalking = false;
    }

    private void AnimateKingAndQueen()
    {
        if (kingNpcTr == null || queenNpcTr == null) return;
        float ph = idleAnimPhase;
        int f = ((int)(ph * 1.4f)) % 2;

        if (kingQueenDefending)
        {
            int df = Mathf.FloorToInt(Mathf.Max(0f, ph) * 3.2f);
            if (kingNpcSr != null && rajaDefendFrames != null && rajaDefendFrames.Length > 0)
                kingNpcSr.sprite = rajaDefendFrames[df % rajaDefendFrames.Length];
            if (queenNpcSr != null && ratuDefendFrames != null && ratuDefendFrames.Length > 0)
                queenNpcSr.sprite = ratuDefendFrames[df % ratuDefendFrames.Length];
            float bK = Mathf.Sin(ph * 3.4f);
            float bQ = Mathf.Sin(ph * 3.4f + 0.9f);
            kingNpcTr.localScale  = new Vector3(kingQueenScale.x * (1f - bK * 0.018f), kingQueenScale.y * (1f + bK * 0.026f), 1f);
            queenNpcTr.localScale = new Vector3(kingQueenScale.x * (1f - bQ * 0.018f), kingQueenScale.y * (1f + bQ * 0.026f), 1f);
            return;
        }

        if (kingQueenStanding)
        {
            if (kingNpcSr != null && rajaActionStandSpr != null)  kingNpcSr.sprite  = rajaActionStandSpr;
            if (queenNpcSr != null && ratuActionSceptSpr != null) queenNpcSr.sprite = ratuActionSceptSpr;
            float bK = Mathf.Sin(ph * 2.1f);
            float bQ = Mathf.Sin(ph * 2.1f + 1.2f);
            kingNpcTr.localScale  = new Vector3(kingQueenScale.x * (1f - bK * 0.015f), kingQueenScale.y * (1f + bK * 0.024f), 1f);
            queenNpcTr.localScale = new Vector3(kingQueenScale.x * (1f - bQ * 0.015f), kingQueenScale.y * (1f + bQ * 0.024f), 1f);
            return;
        }

        if (!isRoyalTalking)
        {
            // Duduk diam tenang saat tidak diajak berbicara / tidak dalam narasi
            if (kingNpcSr != null && rajaSitIdleSpr != null) kingNpcSr.sprite = rajaSitIdleSpr;
            if (queenNpcSr != null && ratuSitIdleSpr != null) queenNpcSr.sprite = ratuSitIdleSpr;
            kingNpcTr.localScale  = kingQueenScale;
            queenNpcTr.localScale = kingQueenScale;
            return;
        }

        if (kingNpcSr != null && rajaSitFrames != null && rajaSitFrames.Length > 0)
            kingNpcSr.sprite = rajaSitFrames[f % rajaSitFrames.Length];
        if (queenNpcSr != null && ratuSitFrames != null && ratuSitFrames.Length > 0)
            queenNpcSr.sprite = ratuSitFrames[f % ratuSitFrames.Length];

        float talkK = Mathf.Sin(ph * 2.6f);
        float talkQ = Mathf.Sin(ph * 2.6f + 1.2f);
        kingNpcTr.localScale  = new Vector3(kingQueenScale.x * (1f - talkK * 0.014f), kingQueenScale.y * (1f + talkK * 0.022f), 1f);
        queenNpcTr.localScale = new Vector3(kingQueenScale.x * (1f - talkQ * 0.014f), kingQueenScale.y * (1f + talkQ * 0.022f), 1f);
    }

    private void ScanZoneInteractives(GameObject zoneGo, int zoneIdx)
    {
        if (zoneGo == null) return;
        foreach (var sr in zoneGo.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr == null || sr.sprite == null) continue;
            GameObject go = sr.gameObject;
            string n = go.name;
            string sprKey = sr.sprite.name.ToLowerInvariant();
            TryRegisterAmbientProp(sr, zoneIdx, sprKey);

            if (go.GetComponent<Collider2D>() == null && ShouldAttachRuntimeCollider(n, sprKey))
                AttachRuntimeCollider(go, sprKey, go.transform.localScale.x);

            if (sprKey == "bench_noble")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.42f, 0.24f), eloraOffset = new Vector2(0.42f, 0.24f),
                    interactRadius = 2.65f, orderDelta = 26, prompt = "[E] Duduk di Bangku", seatKind = "bench_city"
                });
            }
            else if (sprKey == "bench_purple_town")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.54f, 0.22f), eloraOffset = new Vector2(0.54f, 0.22f),
                    interactRadius = 2.75f, orderDelta = 26, prompt = "[E] Duduk di Bangku Pasar", seatKind = "bench_city"
                });
            }
            else if (sprKey == "bench_stone")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.44f, 0.24f), eloraOffset = new Vector2(0.44f, 0.24f),
                    interactRadius = 2.65f, orderDelta = 26, prompt = "[E] Duduk di Bangku Taman", seatKind = "bench_city"
                });
            }
            else if (sprKey == "table_banquet_chairs")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-1.18f, 0.76f), eloraOffset = new Vector2(0.06f, 0.76f),
                    interactRadius = 3.15f, orderDelta = 34, prompt = "[E] Duduk di Kursi Perjamuan", seatKind = "banquet"
                });
            }
            else if (sprKey == "lux_bench_marble")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.42f, 0.20f), eloraOffset = new Vector2(0.42f, 0.20f),
                    interactRadius = 2.65f, orderDelta = 26, prompt = "[E] Duduk di Bangku Marmer", seatKind = "bench_city"
                });
            }
            else if (sprKey == "lux_sofa_chaise")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.28f, 0.04f), eloraOffset = new Vector2(0.48f, 0.02f),
                    interactRadius = 2.75f, orderDelta = 28, prompt = "[E] Duduk di Sofa Elora"
                });
            }
            else if (sprKey == "lux_tea_chairs")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-1.12f, 0.12f), eloraOffset = new Vector2(1.14f, 0.12f),
                    interactRadius = 3.15f, orderDelta = 30, prompt = "[E] Duduk di Kursi Teh"
                });
            }
            else if (sprKey == "lux_desk_study")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.14f, -0.22f), eloraOffset = new Vector2(1.85f, -0.42f),
                    interactRadius = 2.85f, orderDelta = 28, singleSeat = true, prompt = "[E] Duduk di Meja Belajar"
                });
            }
            else if (sprKey == "shop_stool_wood")
            {
                interactiveSeats.Add(new InteractiveSeat {
                    root = go.transform, zone = zoneIdx,
                    aetherOffset = new Vector2(-0.02f, 0.26f), eloraOffset = new Vector2(-0.10f, -0.82f),
                    interactRadius = 2.15f, orderDelta = 26, singleSeat = true, prompt = "[E] Duduk di Bangku Kayu", seatKind = "stool"
                });
            }
            else if (sprKey == "carriage_royal" || sprKey == "town_carriage_side")
            {
                RegisterRideableCarriage(go, sr, zoneIdx, sprKey == "town_carriage_side");
            }
            else
            {
                TryRegisterInspectableProp(go, n, sprKey, zoneIdx);
            }
        }
    }

    private void AddInspectable(Transform root, int zone, string kind, string prompt, float radius = 2.40f)
    {
        inspectableProps.Add(new InspectableProp {
            root = root, zone = zone, inspectKind = kind, prompt = prompt, interactRadius = radius
        });
    }

    private void TryRegisterInspectableProp(GameObject go, string goName, string sprKey, int zoneIdx)
    {
        Transform tr = go.transform;
        if (sprKey == "lux_bed_single_a" || sprKey == "lux_bed_single_b")
        {
            if (zoneIdx == 3 && tr.position.x < 0f)
                AddInspectable(tr, zoneIdx, "bed_aether", "[E] Ranjang Aether", 2.45f);
            else if (zoneIdx == 3)
                AddInspectable(tr, zoneIdx, "bed_elora", "[E] Ranjang Elora", 2.45f);
            else
                AddInspectable(tr, zoneIdx, "bed_manor", "[E] Rebah di Ranjang", 2.45f);
        }
        else if (sprKey == "lux_portrait")
            AddInspectable(tr, zoneIdx, "portrait", "[E] Amati Lukisan Ratu", 2.70f);
        else if (sprKey == "dummy_2")
            AddInspectable(tr, zoneIdx, "dummy_spar", "[E] Latihan Pedang Bersama Elora", 2.50f);
        else if (zoneIdx == 4 && (sprKey == "bakery_counter_pie" || sprKey == "shop_bakery_showcase" || sprKey == "shop_bakery_cabinet" || sprKey == "shop_bakery_cake_stand" || sprKey.StartsWith("shop_bakery_basket") || sprKey == "shop_bakery_rack_trays"))
            AddInspectable(tr, zoneIdx, "bakery_pie", "[E] Cicipi Roti & Pai Hangat", 2.55f);
        else if (zoneIdx == 4 && (sprKey == "bakery_oven" || sprKey == "shop_bakery_oven_brick"))
            AddInspectable(tr, zoneIdx, "bakery_oven", "[E] Cek Tungku Pemanggang", 2.55f);
        else if (zoneIdx == 4 && sprKey == "shop_bakery_dough")
            AddInspectable(tr, zoneIdx, "bakery_dough", "[E] Amati Meja Adonan Roti", 2.45f);
        else if (zoneIdx == 4 && (sprKey == "table_tiara" || sprKey == "table_ribbons" || sprKey == "shop_ribbon_desk" || sprKey == "shop_craft_desk" || sprKey.StartsWith("shop_ribbon_rack_")))
            AddInspectable(tr, zoneIdx, "boutique_ribbon", "[E] Pilih Pita Untuk Elora", 2.55f);
        else if (zoneIdx == 4 && (sprKey.StartsWith("shop_flower_tier_") || sprKey == "shop_gift_pile" || sprKey == "shop_pot_lavender" || sprKey == "shop_pot_roses"))
            AddInspectable(tr, zoneIdx, "boutique_flowers", "[E] Hirup Wangi Bunga Butik", 2.45f);
        else if (sprKey == "lux_vanity")
        {
            if (zoneIdx == 3)
                AddInspectable(tr, zoneIdx, "vanity_elora", "[E] Amati Meja Rias Elora", 2.45f);
            else if (zoneIdx == 4 && tr.position.x >= 38f && tr.position.x <= 58f)
                AddInspectable(tr, zoneIdx, "boutique_ribbon", "[E] Coba Pita & Tiara di Cermin", 2.55f);
            else if (zoneIdx == 4)
                AddInspectable(tr, zoneIdx, "vanity_manor", "[E] Cermin Ukiran Bangsawan", 2.45f);
        }
        else if (zoneIdx == 4 && (sprKey == "jewel_table" || sprKey == "jewel_case" || sprKey.StartsWith("shop_cabinet_gems") || sprKey.StartsWith("shop_tray_gems_") || sprKey.StartsWith("shop_crystal_") || sprKey == "shop_gem_crate"))
            AddInspectable(tr, zoneIdx, "jewel", "[E] Amati Koleksi Permata", 2.55f);
        else if (zoneIdx == 4 && (sprKey == "shop_cabinet_pots" || sprKey.StartsWith("shop_pot_")))
            AddInspectable(tr, zoneIdx, "pottery", "[E] Amati Guci Tembikar Kota", 2.45f);
        else if (zoneIdx == 4 && sprKey == "shop_smith_anvil")
            AddInspectable(tr, zoneIdx, "smith_anvil", "[E] Ketuk Paron & Palu Besi", 2.50f);
        else if (zoneIdx == 4 && sprKey == "shop_smith_forge")
            AddInspectable(tr, zoneIdx, "smith_forge", "[E] Hangatkan Dekat Tungku Tempa", 2.65f);
        else if (zoneIdx == 4 && (sprKey == "armory_workbench" || sprKey == "fort_rack_axes" || sprKey == "fort_rack_spears" || sprKey == "rack_swords" || sprKey.StartsWith("shop_smith_ingots_") || sprKey == "shop_smith_bucket"))
            AddInspectable(tr, zoneIdx, "armory", "[E] Periksa Bilah & Bahan Baja", 2.55f);
        else if (sprKey == "lux_fireplace")
            AddInspectable(tr, zoneIdx, "fireplace", "[E] Hangatkan Tangan di Perapian", 2.55f);
        else if (sprKey == "lux_wardrobe")
            AddInspectable(tr, zoneIdx, "wardrobe", "[E] Buka Lemari Kerajaan", 2.40f);
        else if (sprKey == "lux_chest_purple")
            AddInspectable(tr, zoneIdx, "chest_purple", "[E] Buka Peti Kenangan", 2.35f);
        else if (sprKey == "book_pedestal_1" || sprKey == "book_pedestal_2")
            AddInspectable(tr, zoneIdx, "book_pedestal", "[E] Baca Kitab & Catatan Istana", 2.35f);
        else if (sprKey == "chest_gold")
            AddInspectable(tr, zoneIdx, "chest_gold", "[E] Periksa Peti Emas", 2.35f);
        else if (sprKey == "fountain_purple" || sprKey == "fountain_noble")
            AddInspectable(tr, zoneIdx, "fountain", "[E] Pandang Air Mancur", 3.10f);
        else if (sprKey == "well_stone")
            AddInspectable(tr, zoneIdx, "well", "[E] Tinjau Sumur Kota", 2.45f);
        else if (sprKey == "sundial")
            AddInspectable(tr, zoneIdx, "sundial", "[E] Amati Jam Matahari", 2.45f);
        else if (sprKey == "notice_board")
            AddInspectable(tr, zoneIdx, "notice_board", "[E] Baca Papan Pengumuman", 2.45f);
    }

    private void RegisterRideableCarriage(GameObject go, SpriteRenderer sr, int zoneIdx, bool baseRight)
    {
        var col = go.GetComponent<Collider2D>();
        if (col == null)
        {
            AttachRuntimeCollider(go, baseRight ? "town_carriage_side" : "carriage_royal", go.transform.localScale.x);
            col = go.GetComponent<Collider2D>();
        }
        var boxCol = col as BoxCollider2D;
        Vector2 bColSz  = boxCol != null ? boxCol.size   : (baseRight ? new Vector2(1.76f, 0.42f) : new Vector2(1.24f, 0.39f));
        Vector2 bColOff = boxCol != null ? boxCol.offset : new Vector2(0f, baseRight ? -0.18f : -0.12f);

        var rb = go.GetComponent<Rigidbody2D>();
        if (rb == null) rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.drag = 10f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var ys = go.GetComponent<YSortSprite>();
        if (ys == null)
        {
            ys = go.AddComponent<YSortSprite>();
            ys.Configure(baseRight ? -0.80f : -0.85f, 0, true);
        }

        Vector3 bScale = go.transform.localScale;
        float invSc = 1f / Mathf.Max(0.5f, Mathf.Abs(bScale.x));

        // 1. Roda berputar (Child Front & Rear Wheels)
        Transform oldWf = go.transform.Find("Wheel_Front");
        if (oldWf != null) Destroy(oldWf.gameObject);
        Transform oldWr = go.transform.Find("Wheel_Rear");
        if (oldWr != null) Destroy(oldWr.gameObject);

        Vector2 wfLocal = baseRight ? new Vector2(0.01f, -0.27f) : new Vector2(0.00f, -0.23f);
        Vector2 wrLocal = baseRight ? new Vector2(-0.79f, -0.24f) : new Vector2(0.60f, -0.20f);

        var wfGo = new GameObject("Wheel_Front");
        wfGo.transform.SetParent(go.transform, false);
        wfGo.transform.localPosition = new Vector3(wfLocal.x, wfLocal.y, 0f);
        var wfSr = wfGo.AddComponent<SpriteRenderer>();
        wfSr.sprite = baseRight ? townWheelFrontSpr : royalWheelFrontSpr;
        wfSr.sortingOrder = sr.sortingOrder + 1;

        var wrGo = new GameObject("Wheel_Rear");
        wrGo.transform.SetParent(go.transform, false);
        wrGo.transform.localPosition = new Vector3(wrLocal.x, wrLocal.y, 0f);
        var wrSr = wrGo.AddComponent<SpriteRenderer>();
        wrSr.sprite = baseRight ? townWheelRearSpr : royalWheelRearSpr;
        wrSr.sortingOrder = sr.sortingOrder + 1;

        // 2. Kusir yang duduk di bangku pengemudi sambil memegang tali kekang (aktif saat dinaiki)
        Transform oldDriver = go.transform.Find("KusirDriver");
        if (oldDriver != null) Destroy(oldDriver.gameObject);
        Vector2 drvSeat = baseRight ? new Vector2(0.18f, 0.14f) : new Vector2(-0.02f, 0.10f);
        var drvGo = new GameObject("KusirDriver");
        drvGo.transform.SetParent(go.transform, false);
        drvGo.transform.localPosition = new Vector3(drvSeat.x, drvSeat.y, 0f);
        float drvSc = 1.42f * invSc;
        drvGo.transform.localScale = new Vector3(drvSc, drvSc, 1f);
        var drvSr = drvGo.AddComponent<SpriteRenderer>();
        drvSr.sprite = kusirDriveDirs != null ? kusirDriveDirs[baseRight ? 2 : 1][0] : kusirWaitSpr;
        drvSr.sortingOrder = sr.sortingOrder + 2;
        drvGo.SetActive(false);

        // 3. Kusir berdiri menunggu di samping kereta (aktif saat kereta parkir)
        Transform zoneParent = go.transform.parent;
        string standName = "NPC_Kusir_" + go.name;
        Transform oldStand = zoneParent != null ? zoneParent.Find(standName) : null;
        if (oldStand != null) Destroy(oldStand.gameObject);
        var kStand = new GameObject(standName);
        if (zoneParent != null) kStand.transform.SetParent(zoneParent, false);
        Vector3 standPos = go.transform.position + new Vector3(baseRight ? 1.15f : -1.15f, -0.45f, 0f);
        kStand.transform.position = standPos;
        Vector3 kScale = new Vector3(1.52f, 1.52f, 1f);
        kStand.transform.localScale = kScale;
        var kStandSr = kStand.AddComponent<SpriteRenderer>();
        kStandSr.sprite = kusirWaitSpr ?? (kusirWalkDirs != null ? kusirWalkDirs[0][0] : null);
        var kStandYs = kStand.AddComponent<YSortSprite>();
        kStandYs.Configure(-0.82f, 4, true);
        CreateShadowChild(kStand.transform, new Vector3(0f, -0.40f, 0f), new Vector3(0.55f, 0.18f, 1f));

        // 4. Penumpang mini Aether & Elora di jendela kabin
        Transform oldRiders = go.transform.Find("CabinRiders");
        if (oldRiders != null) Destroy(oldRiders.gameObject);
        var ridersGo = new GameObject("CabinRiders");
        ridersGo.transform.SetParent(go.transform, false);

        Vector2 win = baseRight ? new Vector2(-0.35f, 0.11f) : new Vector2(0.28f, 0.10f);
        float rScaleAe = baseRight ? 0.118f : 0.082f;
        float rScaleEl = baseRight ? 0.114f : 0.078f;
        Sprite bustAe = CreateCabinBustSprite(sprAetherFront);
        Sprite bustEl = CreateCabinBustSprite(sprEloraFront);

        var rAe = new GameObject("Rider_Aether");
        rAe.transform.SetParent(ridersGo.transform, false);
        rAe.transform.localPosition = new Vector3(win.x - 0.11f, win.y, 0f);
        rAe.transform.localScale = new Vector3(rScaleAe, rScaleAe, 1f);
        var rAeSr = rAe.AddComponent<SpriteRenderer>();
        rAeSr.sprite = bustAe;
        rAeSr.color = new Color(0.92f, 0.88f, 1.0f, 0.96f);
        rAeSr.sortingOrder = sr.sortingOrder + 1;

        var rEl = new GameObject("Rider_Elora");
        rEl.transform.SetParent(ridersGo.transform, false);
        rEl.transform.localPosition = new Vector3(win.x + 0.11f, win.y, 0f);
        rEl.transform.localScale = new Vector3(rScaleEl, rScaleEl, 1f);
        var rElSr = rEl.AddComponent<SpriteRenderer>();
        rElSr.sprite = bustEl;
        rElSr.color = new Color(0.96f, 0.90f, 1.0f, 0.96f);
        rElSr.sortingOrder = sr.sortingOrder + 1;

        ridersGo.SetActive(false);

        if (col != null)
        {
            for (int n = 0; n < townNpcs.Count; n++)
            {
                if (townNpcs[n].tr == null) continue;
                var npcCol = townNpcs[n].tr.GetComponent<Collider2D>();
                if (npcCol != null) Physics2D.IgnoreCollision(col, npcCol, true);
            }
        }

        var carEntry = new RideableCarriage
        {
            tr = go.transform,
            sr = sr,
            ys = ys,
            rb = rb,
            col = col,
            boxCol = boxCol,
            zone = zoneIdx,
            dir = baseRight ? 2 : 1,
            isTownVariant = baseRight,
            baseFacesRight = baseRight,
            facingRight = baseRight,
            baseScale = bScale,
            baseColSize = bColSz,
            baseColOffset = bColOff,
            windowCenterLocal = win,
            driverSeatLocal = drvSeat,
            wheelFrontBaseLocal = wfLocal,
            wheelRearBaseLocal = wrLocal,
            cabinRiders = ridersGo,
            riderAetherSr = rAeSr,
            riderEloraSr = rElSr,
            wheelFrontTr = wfGo.transform,
            wheelRearTr = wrGo.transform,
            wheelFrontSr = wfSr,
            wheelRearSr = wrSr,
            kusirDriverTr = drvGo.transform,
            kusirDriverSr = drvSr,
            kusirStandTr = kStand.transform,
            kusirStandSr = kStandSr,
            kusirStandBaseScale = kScale,
            kusirStandPhase = rideableCarriages.Count * 1.1f
        };
        rideableCarriages.Add(carEntry);
        UpdateCarriageVisuals(carEntry, false, 0f);
    }

    private static bool ShouldAttachRuntimeCollider(string objName, string sprKey)
    {
        if (objName.StartsWith("NPC_") || objName.StartsWith("Shadow") || objName.StartsWith("PropHalo") ||
            objName.StartsWith("Marker_") || objName.Contains("EnterMarker") || objName.StartsWith("Rift") ||
            objName.StartsWith("Col_") || objName.Contains("Floor") || objName.StartsWith("Crest_") ||
            objName.Contains("Carpet") || objName.Contains("Mote") || objName.Contains("Backdrop") ||
            objName.Contains("Sky") || objName.Contains("Veil") || objName.StartsWith("HallStoneFrame") ||
            objName == "YoungAether" || objName == "YoungElora")
            return false;

        if (sprKey.StartsWith("tile_") || sprKey.StartsWith("carpet_") || sprKey.StartsWith("road_") ||
            sprKey.StartsWith("grass_") || sprKey.StartsWith("dirt_") || sprKey.StartsWith("dec_") ||
            sprKey.StartsWith("solid_") || sprKey.StartsWith("radial_") || sprKey.StartsWith("bridge") ||
            sprKey.StartsWith("drawbridge") || sprKey.StartsWith("stairs") || sprKey.StartsWith("town_bridge") ||
            sprKey.StartsWith("town_drawbridge") || sprKey.StartsWith("banner_") || sprKey.StartsWith("flag_") ||
            sprKey.StartsWith("spire_") || sprKey.StartsWith("curtain_") || sprKey.StartsWith("stained_") ||
            sprKey.StartsWith("wall_shield") || sprKey.StartsWith("fort_banner") || sprKey.StartsWith("chandelier") ||
            sprKey.StartsWith("lux_floor_") || sprKey.StartsWith("lux_carpet_") || sprKey == "lux_parquet" ||
            sprKey == "lux_rug_ornate" || sprKey == "lux_chandelier" || sprKey == "lux_portrait" ||
            sprKey == "lux_wall_arch_door" || sprKey == "lux_arch_open" || sprKey == "lux_bed_wall_door" ||
            sprKey.StartsWith("shop_floor_") || sprKey.StartsWith("shop_wall_") || sprKey.StartsWith("shop_rug_") ||
            sprKey.StartsWith("shop_arch_") || sprKey.StartsWith("shop_win_") || sprKey.StartsWith("shop_door_") ||
            sprKey.StartsWith("shop_lantern_wall_") || sprKey == "shop_wreath" || sprKey == "shop_bakery_jam_shelf" ||
            sprKey.StartsWith("shop_tray_gems_") || sprKey == "shop_bakery_pretzel" || sprKey == "shop_bakery_cake_stand" ||
            sprKey.StartsWith("shop_smith_hammer_") || sprKey == "shop_smith_tongs")
            return false;

        return true;
    }

    private static void AttachRuntimeCollider(GameObject go, string key, float scale)
    {
        if (go == null || string.IsNullOrEmpty(key) || go.GetComponent<Collider2D>() != null) return;
        key = key.ToLowerInvariant();
        if (!ShouldAttachRuntimeCollider(go.name, key)) return;

        if (key == "grand_stair_straight_up" || key == "grand_stair_top_down")
        {
            var cL = go.AddComponent<BoxCollider2D>(); cL.offset = new Vector2(-0.34f, 0f); cL.size = new Vector2(0.14f, 1.10f);
            var cR = go.AddComponent<BoxCollider2D>(); cR.offset = new Vector2( 0.34f, 0f); cR.size = new Vector2(0.14f, 1.10f);
            return;
        }
        if (key == "arch_wisteria" || key == "flower_trellis_arch")
        {
            var cL = go.AddComponent<BoxCollider2D>(); cL.offset = new Vector2(-0.39f, -0.26f); cL.size = new Vector2(0.16f, 0.30f);
            var cR = go.AddComponent<BoxCollider2D>(); cR.offset = new Vector2( 0.39f, -0.26f); cR.size = new Vector2(0.16f, 0.30f);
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

        if (key == "bldg_manor_city")    { off = new Vector2(0f, -0.60f); sz = new Vector2(3.85f, 1.25f); }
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

    private IEnumerator SitDownRoutine(InteractiveSeat seat)
    {
        if (seat == null || seat.root == null || playerTr == null) yield break;
        isActionHop = true;
        actionLockUntil = Time.time + 0.35f;
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        PlayOneShotClip(sfxHop, 0.40f, 1.12f);

        moveInput = Vector2.zero;
        isPlayerMoving = false;
        eloraIsMoving = false;
        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (playerCol != null) playerCol.enabled = false;
        eloraFollowingPlayer = false;
        seatReturnPos = playerTr.position;

        Vector3 aeStart = playerTr.position;
        Vector3 elStart = eloraTr != null ? eloraTr.position : aeStart;
        Vector3 aeTarget = seat.root.position + new Vector3(seat.aetherOffset.x, seat.aetherOffset.y, 0f);
        Vector3 elTarget = seat.root.position + new Vector3(seat.eloraOffset.x, seat.eloraOffset.y, 0f);

        if (playerYs != null) playerYs.Configure(-0.55f, seat.orderDelta, true);
        if (eloraYs != null)  eloraYs.Configure(-0.54f, seat.singleSeat ? 4 : seat.orderDelta - 1, true);

        float dur = 0.24f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            float hop = Mathf.Sin(u * Mathf.PI) * 0.42f;
            playerTr.position = Vector3.Lerp(aeStart, aeTarget, u) + new Vector3(0f, hop, 0f);
            if (eloraTr != null) eloraTr.position = Vector3.Lerp(elStart, elTarget, u) + new Vector3(0f, hop, 0f);
            yield return null;
        }

        playerTr.position = aeTarget;
        if (eloraTr != null) eloraTr.position = elTarget;
        playerDir = 0;
        eloraDir = seat.singleSeat ? 1 : 0;
        lastFacing = Vector2.down;
        if (playerSr != null && aetherSitFrames != null) { playerSr.sprite = aetherSitFrames[0]; playerSr.flipX = false; }
        if (eloraSr != null)
        {
            if (seat.singleSeat && eloraDirs != null && eloraDirs[1] != null)
            { eloraSr.sprite = eloraDirs[1][0]; eloraSr.flipX = false; }
            else if (eloraSitFrames != null)
            { eloraSr.sprite = eloraSitFrames[0]; eloraSr.flipX = false; }
        }

        activeSeat = seat;
        isActionHop = false;
        PlayOneShotClip(sfxLand, 0.36f, 1.06f);
        yield return MaybePlaySeatedStoryRoutine(seat);
    }

    private IEnumerator MaybePlaySeatedStoryRoutine(InteractiveSeat seat)
    {
        if (seat == null) yield break;
        string loc = GetCurrentZoneDisplayName();
        StoryDialogueUI.DialogueLine[] lines = null;

        if ((seat.seatKind == "bench_city" || seat.seatKind == "cafe_table") && hasGiftBread && !hadBreadPicnic)
        {
            hadBreadPicnic = true;
            string placePhrase = seat.seatKind == "cafe_table"
                ? "di meja toko kue ini"
                : "di bangku ini";
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", $"Roti madu hangat yang tadi kita beli akhirnya kita bagi dua {placePhrase}! Manis banget, Kak Aether!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.15f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Makan pelan-pelan, Tuan Putri. Sepotong roti berdua memang rasanya selalu jauh lebih hangat.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (seat.seatKind == "banquet" && !hadBanquetMoment)
        {
            hadBanquetMoment = true;
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Meja perjamuan ini biasanya penuh tamu kerajaan... tapi paling seru kalau kita duduk santai berdua begini sambil menunggu makan malam!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.15f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Istirahatlah sebentar di sini sebelum kita menghampiri Ayahanda & Ibunda di singgasana ya.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }

        if (lines == null) yield break;
        isCutscene = true;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        PlayOneShotClip(sfxChime, 0.42f, 1.12f);

        GameObject breadGo = null;
        Coroutine breadCo = null;
        if (seat.seatKind == "bench_city" && duoEatBreadFrames != null && duoEatBreadFrames.Length > 0 && duoEatBreadFrames[0] != null)
        {
            Vector3 midSeat = (playerTr != null && eloraTr != null)
                ? (playerTr.position + eloraTr.position) * 0.5f + new Vector3(0f, 0.12f, 0f)
                : seat.root.position + new Vector3(0f, 0.26f, 0f);
            SetPlayerAndEloraVisible(false);
            breadGo = new GameObject("EatBreadVignette");
            breadGo.transform.position = midSeat;
            breadGo.transform.localScale = new Vector3(0.80f, 0.80f, 1f);
            var bSr = breadGo.AddComponent<SpriteRenderer>();
            bSr.sprite = duoEatBreadFrames[0];
            var bYs = breadGo.AddComponent<YSortSprite>();
            bYs.Configure(-0.62f, seat.orderDelta + 4, true);
            breadCo = StartCoroutine(AnimateSimpleSpriteLoopRoutine(breadGo.transform, bSr, duoEatBreadFrames, 0.80f, 1.8f, 0f));
        }
        else if (seat.seatKind == "cafe_table" && playerTr != null && eloraTr != null)
        {
            Vector3 midTable = (playerTr.position + eloraTr.position) * 0.5f + new Vector3(0f, 0.45f, 0f);
            SpawnFloatingWorldText(midTable, "+", new Color(1.0f, 0.90f, 0.50f, 1f), 3.6f, 1.05f, 0.55f, null);
        }

        if (playerTr != null)
            SpawnFloatingWorldText(playerTr.position + new Vector3(0.28f, 0.92f, 0f), "+", new Color(1.0f, 0.90f, 0.56f, 1f), 3.6f, 0.95f, 0.52f, null);
        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines);
        if (breadCo != null) StopCoroutine(breadCo);
        if (breadGo != null) Destroy(breadGo);
        SetPlayerAndEloraVisible(true);
        actionLockUntil = Time.time + 0.25f;
        isCutscene = false;
    }

    private void UpdateSeatedState()
    {
        if (activeSeat == null || activeSeat.root == null)
        {
            StartCoroutine(StandUpRoutine());
            return;
        }

        int frameAe = (Mathf.FloorToInt(idleAnimPhase * 2.1f) % 2);
        int frameEl = (Mathf.FloorToInt((idleAnimPhase + 0.24f) * 2.1f) % 2);
        if (playerSr != null && aetherSitFrames != null) { playerSr.sprite = aetherSitFrames[frameAe]; playerSr.flipX = false; }
        if (eloraSr != null)
        {
            if (activeSeat.singleSeat && eloraDirs != null && eloraDirs[1] != null)
            { eloraSr.sprite = eloraDirs[1][0]; eloraSr.flipX = false; }
            else if (eloraSitFrames != null)
            { eloraSr.sprite = eloraSitFrames[frameEl]; eloraSr.flipX = false; }
        }

        float breathe = Mathf.Sin(idleAnimPhase * 2.4f);
        if (playerTr != null)
        {
            playerTr.localScale = new Vector3(playerBaseScale.x * (1f - breathe * 0.016f), playerBaseScale.y * (1f + breathe * 0.024f), 1f);
            playerTr.localRotation = Quaternion.identity;
        }
        if (eloraTr != null)
        {
            if (activeSeat.singleSeat)
            {
                eloraTr.localScale = new Vector3(eloraBaseScale.x * (1f + breathe * 0.014f), eloraBaseScale.y * (1f - breathe * 0.020f), 1f);
                eloraTr.localRotation = Quaternion.identity;
            }
            else
            {
                eloraTr.localScale = new Vector3(eloraBaseScale.x * (1f + breathe * 0.016f), eloraBaseScale.y * (1f - breathe * 0.024f), 1f);
                eloraTr.localRotation = Quaternion.identity;
            }
        }

        if (actionPromptMarker != null && !isCutscene)
        {
            actionPromptMarker.SetActive(true);
            actionPromptMarker.transform.position = playerTr.position + new Vector3(0.0f, 1.12f + Mathf.Sin(Time.time * 3.5f) * 0.04f, 0f);
            if (actionPromptTmp != null) actionPromptTmp.text = "[E / Gerak] Berdiri";
        }
        else if (actionPromptMarker != null && isCutscene)
        {
            actionPromptMarker.SetActive(false);
        }

        if (!isCutscene && Time.time >= actionLockUntil)
        {
            float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
            float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);
            if (Input.GetKeyDown(KeyCode.E) || Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
                StartCoroutine(StandUpRoutine());
        }
    }

    private IEnumerator StandUpRoutine()
    {
        if (activeSeat == null || isActionHop) yield break;
        isActionHop = true;
        actionLockUntil = Time.time + 0.30f;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        PlayOneShotClip(sfxHop, 0.36f, 1.18f);

        Vector3 aeStart = playerTr.position;
        Vector3 aeTarget = seatReturnPos;
        Vector3 elStart = eloraTr != null ? eloraTr.position : aeStart;
        Vector3 elTarget = FindClearFollowerLandingSpot(aeTarget);

        if (playerYs != null) playerYs.Configure(-0.55f, 5, true);
        if (eloraYs != null)  eloraYs.Configure(-0.54f, 4, true);

        float dur = 0.20f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            float hop = Mathf.Sin(u * Mathf.PI) * 0.30f;
            playerTr.position = Vector3.Lerp(aeStart, aeTarget, u) + new Vector3(0f, hop, 0f);
            if (eloraTr != null) eloraTr.position = Vector3.Lerp(elStart, elTarget, u) + new Vector3(0f, hop, 0f);
            yield return null;
        }

        playerTr.position = aeTarget;
        playerTr.localScale = playerBaseScale;
        playerTr.localRotation = Quaternion.identity;
        if (eloraTr != null)
        {
            eloraTr.position = elTarget;
            eloraTr.localScale = eloraBaseScale;
            eloraTr.localRotation = Quaternion.identity;
        }

        if (playerCol != null) playerCol.enabled = true;
        if (playerRb != null)
        {
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.velocity = Vector2.zero;
        }

        activeSeat = null;
        eloraFollowingPlayer = true;
        isActionHop = false;
        PlayOneShotClip(sfxLand, 0.34f, 1.02f);
    }

    private Vector3 FindClearFollowerLandingSpot(Vector3 anchorPos)
    {
        Vector2[] offs = { new Vector2(0.88f, 0f), new Vector2(-0.88f, 0f), new Vector2(0f, -0.78f), new Vector2(0f, 0.78f) };
        for (int i = 0; i < offs.Length; i++)
        {
            Vector2 cand = (Vector2)anchorPos + offs[i];
            if (!IsEloraSpotBlocked(cand))
                return new Vector3(cand.x, cand.y, 0f);
        }
        return anchorPos + new Vector3(0.88f, 0f, 0f);
    }

    private IEnumerator BoardCarriageRoutine(RideableCarriage car)
    {
        if (car == null || car.tr == null || playerTr == null) yield break;
        isActionHop = true;
        actionLockUntil = Time.time + 0.38f;
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);

        moveInput = Vector2.zero;
        isPlayerMoving = false;
        eloraIsMoving = false;
        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (playerCol != null) playerCol.enabled = false;
        eloraFollowingPlayer = false;

        Vector3 aeStart = playerTr.position;
        Vector3 elStart = eloraTr != null ? eloraTr.position : aeStart;
        Vector3 target = car.tr.position;

        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            float hop = Mathf.Sin(u * Mathf.PI) * 0.52f;
            playerTr.position = Vector3.Lerp(aeStart, target, u) + new Vector3(0f, hop, 0f);
            if (eloraTr != null) eloraTr.position = Vector3.Lerp(elStart, target, u) + new Vector3(0f, hop, 0f);
            yield return null;
        }

        SetPlayerAndEloraVisible(false);
        if (car.kusirStandTr != null) car.kusirStandTr.gameObject.SetActive(false);
        if (car.kusirDriverTr != null) car.kusirDriverTr.gameObject.SetActive(true);
        if (car.cabinRiders != null) car.cabinRiders.SetActive(true);
        UpdateCarriageVisuals(car, false, 0f);

        if (car.rb != null)
        {
            car.rb.bodyType = RigidbodyType2D.Dynamic;
            car.rb.velocity = Vector2.zero;
        }
        if (car.ys != null) car.ys.Configure(car.baseFacesRight ? -0.80f : -0.85f, 0, true);

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.55f);

        activeCarriage = car;
        isActionHop = false;
    }

    private void AnimateParkedCarriagesAndKusirs(float dt)
    {
        for (int i = 0; i < rideableCarriages.Count; i++)
        {
            var c = rideableCarriages[i];
            if (c == null || c.tr == null || !c.tr.gameObject.activeInHierarchy) continue;
            if (c != activeCarriage)
                UpdateCarriageVisuals(c, false, dt);

            if (c.kusirStandTr != null && c.kusirStandTr.gameObject.activeInHierarchy)
            {
                bool playerNear = playerTr != null && Vector2.Distance(playerTr.position, c.kusirStandTr.position) <= 3.1f;
                float ph = Time.time + c.kusirStandPhase;
                if (c.kusirStandSr != null)
                {
                    if (playerNear && kusirWaveSpr != null)
                        c.kusirStandSr.sprite = ((int)(ph * 2.5f) % 2 == 0) ? kusirWaveSpr : kusirSaluteSpr;
                    else if (kusirWaitSpr != null)
                        c.kusirStandSr.sprite = kusirWaitSpr;
                }
                float b = Mathf.Sin(ph * 2.3f);
                c.kusirStandTr.localScale = new Vector3(
                    c.kusirStandBaseScale.x * (1f - b * 0.015f),
                    c.kusirStandBaseScale.y * (1f + b * 0.025f), 1f);
            }
        }
    }

    private void UpdateCarriageVisuals(RideableCarriage car, bool isMoving, float dt)
    {
        if (car == null || car.tr == null || car.sr == null) return;
        bool mounted = (activeCarriage == car);

        if (isMoving) car.gaitPhase += dt * 9.5f;
        int trotIdx = isMoving ? (((int)car.gaitPhase) % 2) : 0;
        int kusirFrame = isMoving ? (((int)(car.gaitPhase * 1.4f)) % 4) : 0;

        bool isSide = (car.dir == 1 || car.dir == 2);
        bool flip = isSide && (car.facingRight != car.baseFacesRight);

        Sprite[] sideSet = car.isTownVariant ? townCarriageSide : royalCarriageSide;
        Sprite[] downSet = car.isTownVariant ? townCarriageDown : royalCarriageDown;
        Sprite[] upSet   = car.isTownVariant ? townCarriageUp   : royalCarriageUp;

        if (car.dir == 0 && downSet != null && downSet[0] != null)
        {
            car.sr.flipX = false;
            car.sr.sprite = downSet[trotIdx];
        }
        else if (car.dir == 3 && upSet != null && upSet[0] != null)
        {
            car.sr.flipX = false;
            car.sr.sprite = upSet[trotIdx];
        }
        else if (sideSet != null && sideSet[0] != null)
        {
            car.sr.flipX = flip;
            car.sr.sprite = sideSet[trotIdx];
        }

        if (car.boxCol != null)
        {
            if (isSide)
            {
                car.boxCol.size = car.baseColSize;
                car.boxCol.offset = car.baseColOffset;
            }
            else
            {
                car.boxCol.size = new Vector2(car.isTownVariant ? 0.68f : 0.56f, car.isTownVariant ? 0.72f : 0.64f);
                car.boxCol.offset = new Vector2(0f, -0.18f);
            }
        }

        if (isMoving && isSide)
            car.wheelAngle += (car.facingRight ? -420f : 420f) * dt;

        if (car.wheelFrontTr != null)
        {
            car.wheelFrontTr.gameObject.SetActive(isSide);
            if (isSide)
            {
                car.wheelFrontTr.localPosition = new Vector3(flip ? -car.wheelFrontBaseLocal.x : car.wheelFrontBaseLocal.x, car.wheelFrontBaseLocal.y, 0f);
                car.wheelFrontTr.localRotation = Quaternion.Euler(0f, 0f, car.wheelAngle);
            }
        }
        if (car.wheelRearTr != null)
        {
            car.wheelRearTr.gameObject.SetActive(isSide);
            if (isSide)
            {
                car.wheelRearTr.localPosition = new Vector3(flip ? -car.wheelRearBaseLocal.x : car.wheelRearBaseLocal.x, car.wheelRearBaseLocal.y, 0f);
                car.wheelRearTr.localRotation = Quaternion.Euler(0f, 0f, car.wheelAngle * 0.82f);
            }
        }

        if (car.kusirDriverTr != null && car.kusirDriverSr != null)
        {
            car.kusirDriverTr.gameObject.SetActive(mounted);
            if (mounted && kusirDriveDirs != null)
            {
                car.kusirDriverSr.sprite = kusirDriveDirs[car.dir][kusirFrame];
                car.kusirDriverSr.flipX = false;
                if (isSide)
                {
                    car.kusirDriverTr.localPosition = new Vector3(flip ? -car.driverSeatLocal.x : car.driverSeatLocal.x, car.driverSeatLocal.y, 0f);
                }
                else if (car.dir == 0)
                {
                    car.kusirDriverTr.localPosition = new Vector3(0f, 0.04f, 0f);
                }
                else
                {
                    car.kusirDriverTr.localPosition = new Vector3(0f, 0.16f, 0f);
                }
            }
        }

        if (car.cabinRiders != null)
        {
            bool showCabin = mounted && (car.dir != 3);
            car.cabinRiders.SetActive(showCabin);
            if (showCabin)
            {
                if (isSide)
                {
                    car.cabinRiders.transform.localPosition = Vector3.zero;
                    car.cabinRiders.transform.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
                }
                else
                {
                    float wSc = car.isTownVariant ? 0.72f : 0.92f;
                    car.cabinRiders.transform.localPosition = new Vector3(-car.windowCenterLocal.x * wSc, 0.12f - car.windowCenterLocal.y * wSc, 0f);
                    car.cabinRiders.transform.localScale = new Vector3(wSc, wSc, 1f);
                }
            }
        }

        SyncCarriageRidersSorting(car);
    }

    private void UpdateCarriageDriving()
    {
        if (activeCarriage == null || activeCarriage.tr == null) return;

        float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);
        Vector2 dirVec = new Vector2(h, v);
        if (dirVec.sqrMagnitude > 1f) dirVec.Normalize();
        moveInput = dirVec;
        isPlayerMoving = dirVec.sqrMagnitude > 0.01f;

        if (isPlayerMoving)
        {
            if (Mathf.Abs(dirVec.x) >= Mathf.Abs(dirVec.y) * 0.9f)
            {
                activeCarriage.dir = dirVec.x >= 0f ? 2 : 1;
                activeCarriage.facingRight = (dirVec.x >= 0f);
            }
            else
            {
                activeCarriage.dir = dirVec.y >= 0f ? 3 : 0;
            }
        }

        UpdateCarriageVisuals(activeCarriage, isPlayerMoving, Time.deltaTime);

        if (isPlayerMoving)
        {
            float trot = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.026f;
            float rock = (activeCarriage.dir == 1 || activeCarriage.dir == 2) ? Mathf.Sin(Time.time * 14f) * 1.15f : 0f;
            activeCarriage.tr.localScale = new Vector3(activeCarriage.baseScale.x, activeCarriage.baseScale.y + trot, 1f);
            activeCarriage.tr.localRotation = Quaternion.Euler(0f, 0f, rock);

            activeCarriage.dustTimer -= Time.deltaTime;
            if (activeCarriage.dustTimer <= 0f)
            {
                activeCarriage.dustTimer = 0.11f;
                SpawnCarriageDustPuff(activeCarriage, dirVec);
            }

            activeCarriage.hoofAudioTimer -= Time.deltaTime;
            if (activeCarriage.hoofAudioTimer <= 0f)
            {
                activeCarriage.hoofAudioTimer = 0.27f;
                AudioClip hoofClip = (carriageHoofIdx++ % 2 == 0) ? sfxStep1 : sfxStep2;
                PlayOneShotClip(hoofClip, 0.20f, 0.78f + (carriageHoofIdx % 2) * 0.09f);
            }
        }
        else
        {
            float breathe = Mathf.Sin(idleAnimPhase * 2.2f) * 0.012f;
            activeCarriage.tr.localScale = new Vector3(activeCarriage.baseScale.x, activeCarriage.baseScale.y + breathe, 1f);
            activeCarriage.tr.localRotation = Quaternion.identity;
        }

        playerTr.position = activeCarriage.tr.position;
        if (eloraTr != null) eloraTr.position = activeCarriage.tr.position;

        if (actionPromptMarker != null)
        {
            actionPromptMarker.SetActive(true);
            actionPromptMarker.transform.position = activeCarriage.tr.position + new Vector3(0f, 1.70f + Mathf.Sin(Time.time * 3.5f) * 0.04f, 0f);
            if (actionPromptTmp != null) actionPromptTmp.text = "[E] Turun Kereta";
        }

        if (Time.time >= actionLockUntil && Input.GetKeyDown(KeyCode.E))
            StartCoroutine(DismountCarriageRoutine());
    }

    private IEnumerator DismountCarriageRoutine()
    {
        if (activeCarriage == null || isActionHop) yield break;
        RideableCarriage car = activeCarriage;
        isActionHop = true;
        actionLockUntil = Time.time + 0.35f;
        moveInput = Vector2.zero;
        isPlayerMoving = false;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);

        if (car.rb != null)
        {
            car.rb.velocity = Vector2.zero;
            car.rb.bodyType = RigidbodyType2D.Kinematic;
        }
        car.tr.localScale = car.baseScale;
        car.tr.localRotation = Quaternion.identity;
        if (car.cabinRiders != null) car.cabinRiders.SetActive(false);
        if (car.kusirDriverTr != null) car.kusirDriverTr.gameObject.SetActive(false);
        activeCarriage = null;
        UpdateCarriageVisuals(car, false, 0f);

        Vector2 cPos = car.tr.position;
        Vector2 safeLand = FindClearSpotAroundCarriage(cPos, car);
        if (car.kusirStandTr != null)
        {
            car.kusirStandTr.position = new Vector3(cPos.x + (car.facingRight ? -1.1f : 1.1f), cPos.y - 0.55f, 0f);
            car.kusirStandTr.gameObject.SetActive(true);
        }

        playerTr.position = cPos;
        if (eloraTr != null) eloraTr.position = cPos;
        SetPlayerAndEloraVisible(true);

        Vector3 startPos = cPos;
        Vector3 aeTarget = safeLand;
        Vector3 elTarget = safeLand + new Vector2(0.88f, 0f);

        float dur = 0.24f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            float hop = Mathf.Sin(u * Mathf.PI) * 0.40f;
            playerTr.position = Vector3.Lerp(startPos, aeTarget, u) + new Vector3(0f, hop, 0f);
            if (eloraTr != null) eloraTr.position = Vector3.Lerp(startPos, elTarget, u) + new Vector3(0f, hop, 0f);
            yield return null;
        }

        playerTr.position = aeTarget;
        if (eloraTr != null) eloraTr.position = elTarget;
        if (playerCol != null) playerCol.enabled = true;
        if (playerRb != null)
        {
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.velocity = Vector2.zero;
        }

        eloraFollowingPlayer = true;
        isActionHop = false;
    }

    private Vector2 FindClearSpotAroundCarriage(Vector2 center, RideableCarriage car)
    {
        Vector2[] offsets =
        {
            new Vector2( 0.0f, -1.35f),
            new Vector2(-2.55f, -0.45f),
            new Vector2( 2.55f, -0.45f),
            new Vector2( 0.0f,  1.40f),
            new Vector2(-2.20f,  1.10f),
            new Vector2( 2.20f,  1.10f)
        };
        float minX = activeZone == 0 ? townMinX : outMinX;
        float maxX = activeZone == 0 ? townMaxX : outMaxX;
        float minY = activeZone == 0 ? townMinY : outMinY;
        float maxY = activeZone == 0 ? townMaxY : outMaxY;

        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 cand = new Vector2(
                Mathf.Clamp(center.x + offsets[i].x, minX, maxX),
                Mathf.Clamp(center.y + offsets[i].y, minY, maxY));
            var hits = Physics2D.OverlapBoxAll(cand + new Vector2(0f, -0.35f), new Vector2(0.55f, 0.45f), 0f);
            bool blocked = false;
            for (int h = 0; h < hits.Length; h++)
            {
                if (hits[h] == null || hits[h] == playerCol || (car != null && hits[h] == car.col)) continue;
                if (hits[h].isTrigger) continue;
                blocked = true;
                break;
            }
            if (!blocked) return cand;
        }
        return new Vector2(Mathf.Clamp(center.x, minX, maxX), Mathf.Clamp(center.y - 1.35f, minY, maxY));
    }

    private static Sprite CreateCabinBustSprite(Sprite src)
    {
        if (src == null || src.texture == null) return src;
        Rect r = src.rect;
        float keepH = r.height * 0.64f;
        Rect cropped = new Rect(r.x, r.y + r.height - keepH, r.width, keepH);
        return Sprite.Create(src.texture, cropped, new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
    }

    private void SyncCarriageRidersSorting(RideableCarriage car)
    {
        if (car == null || car.sr == null) return;
        int ord = car.sr.sortingOrder + 1;
        if (car.riderAetherSr != null) car.riderAetherSr.sortingOrder = ord;
        if (car.riderEloraSr  != null) car.riderEloraSr.sortingOrder  = ord;
        if (car.wheelFrontSr  != null) car.wheelFrontSr.sortingOrder  = ord;
        if (car.wheelRearSr   != null) car.wheelRearSr.sortingOrder   = ord;
        if (car.kusirDriverSr != null) car.kusirDriverSr.sortingOrder = (car.dir == 3) ? (car.sr.sortingOrder - 1) : (ord + 1);
    }

    private void SetPlayerAndEloraVisible(bool visible)
    {
        if (playerSr != null) playerSr.enabled = visible;
        if (playerTr != null)
        {
            Transform sh = playerTr.Find("Shadow");
            if (sh != null) sh.gameObject.SetActive(visible);
        }
        if (eloraSr != null) eloraSr.enabled = visible;
        if (eloraTr != null)
        {
            Transform sh = eloraTr.Find("Shadow");
            if (sh != null) sh.gameObject.SetActive(visible);
        }
    }

    private void SpawnCarriageDustPuff(RideableCarriage car, Vector2 moveDir)
    {
        Sprite glow = GetRadialGlowSprite();
        if (glow == null || car.tr == null) return;
        Transform parent = activeZone == 0 && townRoot != null ? townRoot.transform : (courtyardRoot != null ? courtyardRoot.transform : transform);
        Vector3 rearOff;
        if (car.dir == 3)      rearOff = new Vector3(0f, -1.25f, 0f);
        else if (car.dir == 0) rearOff = new Vector3(0f, -0.95f, 0f);
        else                   rearOff = new Vector3(car.facingRight ? -1.4f : 1.4f, -0.82f + Random.Range(-0.10f, 0.12f), 0f);
        var go = new GameObject("CarriageDust");
        go.transform.SetParent(parent, false);
        go.transform.position = car.tr.position + rearOff;
        go.transform.localScale = new Vector3(0.45f, 0.30f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = glow;
        sr.color = new Color(0.86f, 0.80f, 0.72f, 0.48f);
        sr.sortingOrder = (car.sr != null ? car.sr.sortingOrder : 0) - 2;
        carriageDusts.Add(new DustPuff
        {
            go = go, sr = sr,
            vel = new Vector3(-moveDir.x * 0.9f, 0.45f, 0f),
            age = 0f, life = 0.48f
        });
    }

    private void UpdateCarriageDustEffects(float dt)
    {
        for (int i = carriageDusts.Count - 1; i >= 0; i--)
        {
            var d = carriageDusts[i];
            if (d.go == null) { carriageDusts.RemoveAt(i); continue; }
            d.age += dt;
            if (d.age >= d.life)
            {
                Destroy(d.go);
                carriageDusts.RemoveAt(i);
                continue;
            }
            float u = d.age / d.life;
            d.go.transform.position += d.vel * dt;
            float sc = 0.45f + u * 0.55f;
            d.go.transform.localScale = new Vector3(sc, sc * 0.65f, 1f);
            Color c = d.sr.color;
            c.a = (1f - u) * 0.45f;
            d.sr.color = c;
        }
    }

    private void ForceEndSeatAndCarriageForCutscene()
    {
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        isActionHop = false;

        if (activeSeat != null)
        {
            if (playerYs != null) playerYs.Configure(-0.55f, 5, true);
            if (eloraYs != null)  eloraYs.Configure(-0.54f, 4, true);
            if (playerTr != null)
            {
                playerTr.position = seatReturnPos;
                playerTr.localScale = playerBaseScale;
                playerTr.localRotation = Quaternion.identity;
            }
            if (eloraTr != null)
            {
                eloraTr.position = seatReturnPos + new Vector3(0.95f, 0f, 0f);
                eloraTr.localScale = eloraBaseScale;
                eloraTr.localRotation = Quaternion.identity;
            }
            activeSeat = null;
        }

        if (activeCarriage != null)
        {
            var car = activeCarriage;
            activeCarriage = null;
            if (car.rb != null) { car.rb.velocity = Vector2.zero; car.rb.bodyType = RigidbodyType2D.Kinematic; }
            if (car.tr != null) { car.tr.localScale = car.baseScale; car.tr.localRotation = Quaternion.identity; }
            if (car.cabinRiders != null) car.cabinRiders.SetActive(false);
            if (car.kusirDriverTr != null) car.kusirDriverTr.gameObject.SetActive(false);
            UpdateCarriageVisuals(car, false, 0f);
            Vector2 cPos = car.tr != null ? (Vector2)car.tr.position : (Vector2)playerTr.position;
            if (car.kusirStandTr != null)
            {
                car.kusirStandTr.position = new Vector3(cPos.x + (car.facingRight ? -1.1f : 1.1f), cPos.y - 0.55f, 0f);
                car.kusirStandTr.gameObject.SetActive(true);
            }
            Vector2 safeLand = FindClearSpotAroundCarriage(cPos, car);
            SetPlayerAndEloraVisible(true);
            if (playerTr != null) playerTr.position = safeLand;
            if (eloraTr != null)  eloraTr.position  = safeLand + new Vector2(0.88f, 0f);
        }

        if (playerCol != null) playerCol.enabled = true;
        if (playerRb != null)  { playerRb.bodyType = RigidbodyType2D.Dynamic; playerRb.velocity = Vector2.zero; }
        eloraFollowingPlayer = true;
    }

    private IEnumerator TalkToTownNpcRoutine(TownNpcEntry npc)
    {
        isCutscene = true;
        activeTalkingNpc = npc;
        npc.saluteTimer = 0.78f;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        if (npc.tr != null && playerTr != null)
        {
            lastFacing = (npc.tr.position - playerTr.position).normalized;
            playerDir = VectorToDirIndex(lastFacing);
            UpdateKidSpriteDirection(lastFacing);
        }

        // Beri jeda sejenak agar animasi hormat seluruh NPC terlihat jelas sebelum kotak dialog muncul
        yield return new WaitForSeconds(0.42f);

        string[] srcLines = (townIsSunset && npc.sunsetLines != null && npc.sunsetLines.Length > 0)
            ? npc.sunsetLines
            : npc.dayLines;

        var seq = new StoryDialogueUI.DialogueLine[srcLines.Length];
        string loc;
        if (activeZone == 4) loc = GetActiveShopTitle();
        else if (activeZone == 1) loc = "Halaman Istana";
        else if (activeZone == 2) loc = "Dalam Istana";
        else if (activeZone == 3) loc = "Lorong Istana Mewah";
        else loc = townIsSunset ? "Kota Asteria - Senja" : "Kota Asteria";
        for (int i = 0; i < srcLines.Length; i++)
        {
            seq[i] = new StoryDialogueUI.DialogueLine(
                npc.displayName,
                srcLines[i],
                npc.portraitResource,
                loc,
                npc.badgeColor,
                isFlashbackTint: false,
                voicePitch: npc.isGuard ? 0.96f : 1.05f);
        }

        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(seq);
        activeTalkingNpc = null;
        isCutscene = false;
    }

    private RideableCarriage FindNearestKusirCarriage(float radius)
    {
        if (playerTr == null) return null;
        Vector2 pPos = playerTr.position;
        RideableCarriage best = null;
        float bestD = radius;
        for (int i = 0; i < rideableCarriages.Count; i++)
        {
            var c = rideableCarriages[i];
            if (c.zone != activeZone || c.kusirStandTr == null || !c.kusirStandTr.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pPos, c.kusirStandTr.position);
            if (d <= bestD)
            {
                bestD = d;
                best = c;
            }
        }
        return best;
    }

    private string GetCurrentZoneDisplayName()
    {
        if (activeZone == 4) return GetActiveShopTitle();
        if (activeZone == 1) return "Halaman Istana";
        if (activeZone == 2) return "Dalam Istana";
        if (activeZone == 3)
        {
            if (playerTr != null && playerTr.position.y > 2.4f && playerTr.position.x < -0.5f) return "Kamar Pangeran Aether";
            if (playerTr != null && playerTr.position.y > 2.4f && playerTr.position.x > 0.5f) return "Kamar Putri Elora";
            return "Lorong Istana Mewah";
        }
        return townIsSunset ? "Kota Asteria - Senja" : "Kota Asteria";
    }

    private IEnumerator PromptThroneAudienceChoiceRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);

        int choice = 1;
        yield return StoryDialogueUI.EnsureInstance().AskChoice(
            "Pangeran Aether",
            "Ayahanda Raja Aldric dan Ibunda Ratu Sylvia menatap ke arah kita dengan senyum lembut. Apakah kita siap menemui mereka di Singgasana sekarang?",
            "Dalam Istana - Ruang Tahta",
            ColAether,
            new[] { "Ya, Bicara dengan Raja & Ratu", "Belum, Jelajahi Lantai Atas & Istana Dulu" },
            idx => choice = idx
        );

        if (choice == 0)
        {
            yield return MemoryBeat4ThroneCollapseRoutine();
        }
        else
        {
            actionLockUntil = Time.time + 0.35f;
            isCutscene = false;
        }
    }

    private IEnumerator TalkToEloraRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        isPlayerMoving = false;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        if (eloraTr != null && playerTr != null)
        {
            Vector2 look = ((Vector2)eloraTr.position - (Vector2)playerTr.position).normalized;
            if (look.sqrMagnitude > 0.01f)
            {
                lastFacing = look;
                playerDir = VectorToDirIndex(look);
                UpdateKidSpriteDirection(look);
                eloraDir = VectorToDirIndex(-look);
                if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[eloraDir][0]; eloraSr.flipX = false; }
            }
        }

        string loc = GetCurrentZoneDisplayName();
        StoryDialogueUI.DialogueLine[] lines;
        if (activeZone == 0 && hasGiftBread && !townIsSunset)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Roti madu hangat di kantongmu masih wangi sekali, Kak Aether! Nanti kita bagi dua di bangku taman, ya?", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Setuju, Tuan Putri. Yang besar untukmu, yang ujungnya untuk penjagamu ini.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 0 && hasGiftRibbon)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Pita lavender baru ini pas sekali tertiup angin kota, ya kan, Kak?", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Cocok sekali. Jangan sampai terbang tertiup kereta kuda saja.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 0 && townIsSunset)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Langit senja Kota Asteria selalu kelihatan seperti bara keemasan... rasanya tenang kalau berjalan di samping Kak Aether.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Ayo, sebelum Ayahanda mencari kita di gerbang. Langkah pelan saja, Elora.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 1)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Halaman istana hari ini terasa lapang sekali! Kalau Kakak mau latihan di boneka kayu atau naik kereta kuda lagi, Elora ikut.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Baik. Jangan jauh-jauh dari sampingku di halaman ini.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 2)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Aula tahta ini megah sekali... Tangga menuju kamar kita di pojok timur laut juga sudah menanti di atas.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Kalau masih ingin mengecek kamar atas sebelum menemui Ayahanda & Ibunda, bilang saja ya.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 3)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Lorong lantai atas dan kamar kita masing-masing terasa hangat sekali... Rasanya aku ingin menyimpan hari ini selamanya.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Simpan baik-baik di ingatanmu, Elora. Aku selalu ada di kamar sebelah.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else if (activeZone == 4)
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Wah, di dalam sini rapi dan nyaman sekali! Jangan lupa sapa pemilik tempat atau periksa barang-barangnya ya, Kak!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Pelan-pelan saja kita lihat sekeliling sebelum keluar lagi.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }
        else
        {
            lines = new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Hari di Kota Asteria cerah sekali! Toko-toko, rumah bangsawan, sampai taman kota semua ramai!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Nikmati waktumu, Elora. Tidak usah buru-buru.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            };
        }

        PlayOneShotClip(sfxChime, 0.32f, 1.10f);
        ShowActorEmote(true, townIsSunset ? sprEloraOverSky : sprEloraOverHappy);
        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines, onLineStarted: idx =>
        {
            if (idx == 1) ShowActorEmote(false, sprAetherOverSmile);
        });
        ClearActorEmotes();
        actionLockUntil = Time.time + 0.25f;
        isCutscene = false;
    }

    private IEnumerator TalkToKusirRoutine(RideableCarriage car)
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        isPlayerMoving = false;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);

        if (car.kusirStandTr != null && playerTr != null)
        {
            Vector2 look = ((Vector2)car.kusirStandTr.position - (Vector2)playerTr.position).normalized;
            if (look.sqrMagnitude > 0.01f) { lastFacing = look; UpdateKidSpriteDirection(look); }
            Sprite kusirGreet = kusirSaluteSpr ?? (kusirWalkDirs != null && kusirWalkDirs.Length > 0 && kusirWalkDirs[0] != null ? kusirWalkDirs[0][0] : null);
            if (car.kusirStandSr != null && kusirGreet != null)
                car.kusirStandSr.sprite = kusirGreet;
        }

        string loc = GetCurrentZoneDisplayName();
        Color kusirCol = new Color(0.84f, 0.72f, 0.48f, 1f);
        var lines = activeZone == 1
            ? new[] {
                new StoryDialogueUI.DialogueLine("Kusir Istana", "Selamat sore, Yang Mulia Pangeran Aether dan Putri Elora! Kereta kuda halaman dalam keadaan prima dan kuda-kuda sudah kenyang jerami.", null, loc, kusirCol, isFlashbackTint: false, voicePitch: 0.94f),
                new StoryDialogueUI.DialogueLine("Kusir Istana", "Tekan [E] di dekat kereta kapan saja bila ingin berkeliling taman istana!", null, loc, kusirCol, isFlashbackTint: false, voicePitch: 0.94f)
            }
            : new[] {
                new StoryDialogueUI.DialogueLine("Kusir Kota Asteria", "Salam hormat, Pangeran Aether! Jalan batu kota hari ini mulus sekali buat roda kereta.", null, loc, kusirCol, isFlashbackTint: false, voicePitch: 0.94f),
                new StoryDialogueUI.DialogueLine("Putri Elora", "Hehe, nanti kalau kaki kami pegal, kita naik kereta kusir ya!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
            };

        PlayOneShotClip(sfxChime, 0.34f, 0.98f);
        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines);
        actionLockUntil = Time.time + 0.25f;
        isCutscene = false;
    }

    private IEnumerator PlayDuoPoseCutscene(
        Sprite[] duoFrames,
        float worldScale,
        StoryDialogueUI.DialogueLine[] lines,
        bool isSparring,
        Transform reactTarget = null,
        Vector3? customMidPos = null)
    {
        if (duoFrames == null || duoFrames.Length == 0 || duoFrames[0] == null)
        {
            yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines);
            yield break;
        }

        isCutscene = true;
        moveInput = Vector2.zero;
        isPlayerMoving = false;
        eloraIsMoving = false;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        Vector3 midPos;
        if (customMidPos.HasValue)
        {
            midPos = customMidPos.Value;
        }
        else
        {
            midPos = playerTr != null ? playerTr.position : Vector3.zero;
            if (eloraTr != null && eloraTr.gameObject.activeInHierarchy)
                midPos = (midPos + eloraTr.position) * 0.5f + new Vector3(0f, 0.08f, 0f);
        }

        Vector3 reactBasePos = reactTarget != null ? reactTarget.localPosition : Vector3.zero;
        Vector3 reactBaseScale = reactTarget != null ? reactTarget.localScale : Vector3.one;
        Quaternion reactBaseRot = reactTarget != null ? reactTarget.localRotation : Quaternion.identity;

        SetPlayerAndEloraVisible(false);

        var poseGo = new GameObject("DuoPoseVignette");
        poseGo.transform.position = midPos;
        poseGo.transform.localScale = new Vector3(worldScale * 0.6f, worldScale * 0.6f, 1f);
        var sr = poseGo.AddComponent<SpriteRenderer>();
        sr.sprite = duoFrames[0];
        var ys = poseGo.AddComponent<YSortSprite>();
        ys.Configure(-0.68f, 22, true);
        CreateShadowChild(poseGo.transform, new Vector3(0f, -0.68f, 0f), new Vector3(1.30f, 0.32f, 1f));

        var spawnedFx = new List<GameObject>();
        float tPop = 0f;
        while (tPop < 0.18f)
        {
            tPop += Time.deltaTime;
            float u = Mathf.Clamp01(tPop / 0.18f);
            float s = Mathf.Sin(u * Mathf.PI * 0.72f) * 1.08f;
            float k = Mathf.Lerp(0.65f, 1f, u) * Mathf.Max(1f, s);
            if (poseGo != null) poseGo.transform.localScale = new Vector3(worldScale * k, worldScale * k, 1f);
            yield return null;
        }
        if (poseGo != null) poseGo.transform.localScale = new Vector3(worldScale, worldScale, 1f);

        if (isSparring)
            PlayOneShotClip(sfxSpar, 0.50f, 1.05f);
        else
            PlayOneShotClip(sfxChime, 0.45f, 1.15f);

        Coroutine fxCo = StartCoroutine(AnimateDuoVignetteRoutine(
            poseGo.transform, sr, duoFrames, midPos, worldScale, isSparring, spawnedFx,
            reactTarget, reactBasePos, reactBaseScale, reactBaseRot));
        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines);
        if (fxCo != null) StopCoroutine(fxCo);
        if (reactTarget != null)
        {
            reactTarget.localPosition = reactBasePos;
            reactTarget.localScale = reactBaseScale;
            reactTarget.localRotation = reactBaseRot;
        }

        CleanupTempObjects(spawnedFx);
        if (poseGo != null) Destroy(poseGo);
        SetPlayerAndEloraVisible(true);
    }

    private IEnumerator AnimateDuoVignetteRoutine(
        Transform poseTr,
        SpriteRenderer poseSr,
        Sprite[] duoFrames,
        Vector3 basePos,
        float baseScale,
        bool isSparring,
        List<GameObject> spawnedFx,
        Transform reactTarget,
        Vector3 reactBasePos,
        Vector3 reactBaseScale,
        Quaternion reactBaseRot)
    {
        float t = 0f;
        float nextFx = isSparring ? 0.10f : 0.25f;
        float reactHitTimer = 0f;
        int clashCount = 0;
        Vector2 toReact = reactTarget != null
            ? ((Vector2)(reactTarget.position - basePos)).normalized
            : Vector2.left;
        if (toReact.sqrMagnitude < 0.01f) toReact = Vector2.left;

        while (poseTr != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            if (isSparring)
            {
                const float cycleDur = 1.20f;
                float cycle = t % cycleDur;
                float lunge = (cycle < 0.24f) ? Mathf.Sin((cycle / 0.24f) * Mathf.PI) : 0f;
                float parry = (cycle >= 0.54f && cycle <= 0.78f) ? Mathf.Sin(((cycle - 0.54f) / 0.24f) * Mathf.PI) * 0.45f : 0f;
                float breath = Mathf.Sin(t * 4.8f) * 0.022f;
                if (poseSr != null && duoFrames != null && duoFrames.Length >= 3)
                {
                    if (cycle < 0.26f) poseSr.sprite = duoFrames[2];
                    else if (cycle < 0.80f) poseSr.sprite = duoFrames[1];
                    else poseSr.sprite = duoFrames[0];
                }
                Vector2 pushDir = reactTarget != null ? toReact : Vector2.right;
                poseTr.position = basePos + new Vector3(pushDir.x * lunge * 0.16f - pushDir.x * parry * 0.08f, (lunge + parry) * 0.06f, 0f);
                poseTr.localScale = new Vector3(
                    baseScale * (1f + lunge * 0.085f - breath),
                    baseScale * (1f - lunge * 0.055f + breath),
                    1f);
                float tilt = (lunge * 4.5f - parry * 3.0f) * (pushDir.x >= 0f ? -1f : 1f);
                poseTr.localRotation = Quaternion.Euler(0f, 0f, tilt);

                if (reactHitTimer > 0f && reactTarget != null)
                {
                    reactHitTimer = Mathf.Max(0f, reactHitTimer - dt);
                    float u = reactHitTimer / 0.42f;
                    float wob = Mathf.Sin((1f - u) * 26f) * u;
                    reactTarget.localPosition = reactBasePos + new Vector3(toReact.x * u * 0.09f, Mathf.Abs(wob) * 0.03f, 0f);
                    reactTarget.localRotation = reactBaseRot * Quaternion.Euler(0f, 0f, wob * 9.5f);
                    reactTarget.localScale = new Vector3(
                        reactBaseScale.x * (1f + u * 0.06f),
                        reactBaseScale.y * (1f - u * 0.05f),
                        reactBaseScale.z);
                }
                else if (reactTarget != null)
                {
                    reactTarget.localPosition = reactBasePos;
                    reactTarget.localRotation = reactBaseRot;
                    reactTarget.localScale = reactBaseScale;
                }

                if (t >= nextFx)
                {
                    nextFx = t + cycleDur;
                    clashCount++;
                    reactHitTimer = 0.42f;
                    if (clashCount <= 4) PlayOneShotClip(sfxHit, 0.30f, 1.06f + (clashCount % 2) * 0.12f);
                    Vector3 sparkPos = reactTarget != null
                        ? Vector3.Lerp(poseTr.position, reactTarget.position, 0.52f) + new Vector3(0f, 0.25f, 0f)
                        : poseTr.position + new Vector3(0.02f, 0.36f, 0f);
                    SpawnFloatingWorldText(sparkPos, (clashCount % 2 == 1) ? "+" : "*", new Color(1.0f, 0.92f, 0.56f, 1f), 4.2f, 0.62f, 0.52f, spawnedFx);
                }
            }
            else
            {
                if (poseSr != null && duoFrames != null && duoFrames.Length >= 2)
                    poseSr.sprite = duoFrames[Mathf.FloorToInt(t * 2.2f) % duoFrames.Length];
                float pat = Mathf.Sin(t * 4.4f);
                poseTr.position = basePos + new Vector3(0f, Mathf.Abs(pat) * 0.028f, 0f);
                poseTr.localScale = new Vector3(baseScale * (1f - pat * 0.018f), baseScale * (1f + pat * 0.026f), 1f);
                poseTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f) * 1.4f);
                if (t >= nextFx)
                {
                    nextFx = t + 0.68f;
                    float rx = Mathf.Sin(t * 2.1f) * 0.18f;
                    SpawnFloatingWorldText(poseTr.position + new Vector3(0.28f + rx, 0.54f, 0f), "*", new Color(1.0f, 0.72f, 0.88f, 1f), 3.6f, 1.15f, 0.75f, spawnedFx);
                }
            }
            yield return null;
        }
    }

    private void SpawnFloatingWorldText(Vector3 startPos, string txt, Color col, float fontSize, float life, float rise, List<GameObject> tracker)
    {
        var go = CreateWorldMarker(transform, "VfxFloatText", txt, startPos, fontSize, 235);
        go.transform.position = startPos;
        if (tracker != null) tracker.Add(go);
        StartCoroutine(DriveFloatingTextRoutine(go, startPos, col, life, rise));
    }

    private IEnumerator DriveFloatingTextRoutine(GameObject go, Vector3 startPos, Color baseCol, float life, float rise)
    {
        var tmp = go != null ? go.GetComponent<TMP_Text>() : null;
        if (tmp != null) tmp.color = baseCol;
        float t = 0f;
        float swaySeed = Random.Range(0f, 6.28f);
        while (t < life && go != null)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / life);
            float sway = Mathf.Sin(u * 4.5f + swaySeed) * 0.12f;
            go.transform.position = startPos + new Vector3(sway, u * rise, 0f);
            float sc = Mathf.Lerp(0.85f, 1.15f, Mathf.Sin(u * Mathf.PI));
            go.transform.localScale = new Vector3(sc, sc, 1f);
            if (tmp != null) tmp.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - u * u);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void CleanupTempObjects(List<GameObject> objs)
    {
        if (objs == null) return;
        for (int i = 0; i < objs.Count; i++)
        {
            if (objs[i] != null) Destroy(objs[i]);
        }
        objs.Clear();
    }

    private IEnumerator PlayBedRestCutscene(InspectableProp prop, string kind, string loc)
    {
        Vector3 bedReturnPos = playerTr != null ? playerTr.position : Vector3.zero;
        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (playerCol != null) playerCol.enabled = false;
        eloraFollowingPlayer = false;

        Vector3 bedMid = prop.root.position + new Vector3(0f, -0.05f, 0f);
        Vector3 aeStart = playerTr != null ? playerTr.position : bedMid;
        Vector3 elStart = eloraTr != null ? eloraTr.position : aeStart;
        Vector3 aeTarget = bedMid + new Vector3(-0.22f, 0.02f, 0f);
        Vector3 elTarget = bedMid + new Vector3( 0.24f, 0.00f, 0f);

        if (playerYs != null) playerYs.Configure(-0.55f, 46, true);
        if (eloraYs != null)  eloraYs.Configure(-0.54f, 45, true);

        PlayOneShotClip(sfxHop, 0.42f, 1.10f);
        float hopDur = 0.26f;
        float t = 0f;
        while (t < hopDur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / hopDur);
            float arc = Mathf.Sin(u * Mathf.PI) * 0.56f;
            if (playerTr != null) playerTr.position = Vector3.Lerp(aeStart, aeTarget, u) + new Vector3(0f, arc, 0f);
            if (eloraTr != null)  eloraTr.position  = Vector3.Lerp(elStart, elTarget, u) + new Vector3(0f, arc, 0f);
            yield return null;
        }
        if (playerTr != null) playerTr.position = aeTarget;
        if (eloraTr != null)  eloraTr.position  = elTarget;
        PlayOneShotClip(sfxLand, 0.36f, 1.05f);

        GameObject restGo = null;
        SpriteRenderer restSr = null;
        Transform animTarget = playerTr;
        float restBaseScale = (duoSleepBedFrames != null && duoSleepBedFrames.Length > 0 && duoSleepBedFrames[0] != null) ? 0.76f : 0.66f;
        Sprite sleepFirstSpr = (duoSleepBedFrames != null && duoSleepBedFrames.Length > 0 && duoSleepBedFrames[0] != null) ? duoSleepBedFrames[0] : sprDuoSitting;
        if (sleepFirstSpr != null)
        {
            SetPlayerAndEloraVisible(false);
            restGo = new GameObject("BedRestDuoPose");
            restGo.transform.position = bedMid;
            restGo.transform.localScale = new Vector3(restBaseScale, restBaseScale, 1f);
            restSr = restGo.AddComponent<SpriteRenderer>();
            restSr.sprite = sleepFirstSpr;
            var rYs = restGo.AddComponent<YSortSprite>();
            rYs.Configure(-0.65f, 46, true);
            animTarget = restGo.transform;
        }
        else
        {
            if (playerSr != null && aetherDirs != null) playerSr.sprite = aetherDirs[0][0];
            if (eloraSr != null && eloraDirs != null) eloraSr.sprite = eloraDirs[0][0];
        }

        var zzzList = new List<GameObject>();
        Coroutine restCo = StartCoroutine(AnimateBedRestVignetteRoutine(animTarget, restSr, bedMid, restBaseScale, restGo != null, zzzList));

        PlayOneShotClip(sfxChime, 0.42f, 0.95f);
        yield return FadeScreenRoutine(0f, 0.56f, 0.34f);
        yield return new WaitForSeconds(0.55f);
        yield return FadeScreenRoutine(0.56f, 0f, 0.34f);

        var restLines = kind == "bed_elora"
            ? new[] {
                new StoryDialogueUI.DialogueLine("Putri Elora", "Empuk sekali... Jangan lupa bangunkan aku kalau lonceng makan malam istana berbunyi ya, Kak.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Selalu, Elora. Tenang saja, aku berjaga di dekat pintu.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            }
            : new[] {
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Sejenak bersandar di sini membuat napas terasa jauh lebih ringan...", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                new StoryDialogueUI.DialogueLine("Putri Elora", "Hehe, ayo lanjut berkeliling lagi kalau sudah segar, Kak!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
            };
        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(restLines);

        if (restCo != null) StopCoroutine(restCo);
        CleanupTempObjects(zzzList);
        if (restGo != null) Destroy(restGo);

        SetPlayerAndEloraVisible(true);
        if (playerTr != null) { playerTr.position = aeTarget; playerTr.localScale = playerBaseScale; }
        if (eloraTr != null)  { eloraTr.position  = elTarget; eloraTr.localScale  = eloraBaseScale; }

        PlayOneShotClip(sfxHop, 0.36f, 1.16f);
        Vector3 elReturn = bedReturnPos + new Vector3(0.90f, 0f, 0f);
        t = 0f;
        while (t < 0.22f)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / 0.22f);
            float arc = Mathf.Sin(u * Mathf.PI) * 0.40f;
            if (playerTr != null) playerTr.position = Vector3.Lerp(aeTarget, bedReturnPos, u) + new Vector3(0f, arc, 0f);
            if (eloraTr != null)  eloraTr.position  = Vector3.Lerp(elTarget, elReturn, u) + new Vector3(0f, arc, 0f);
            yield return null;
        }
        if (playerTr != null) playerTr.position = bedReturnPos;
        if (eloraTr != null)  eloraTr.position  = elReturn;
        PlayOneShotClip(sfxLand, 0.34f, 1.04f);

        if (playerYs != null) playerYs.Configure(-0.55f, 5, true);
        if (eloraYs != null)  eloraYs.Configure(-0.54f, 4, true);
        if (playerCol != null) playerCol.enabled = true;
        if (playerRb != null)
        {
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.velocity = Vector2.zero;
        }
        eloraFollowingPlayer = true;
    }

    private IEnumerator AnimateBedRestVignetteRoutine(Transform targetTr, SpriteRenderer targetSr, Vector3 basePos, float restScale, bool usingDuoSprite, List<GameObject> zzzList)
    {
        float t = 0f;
        float nextZ = 0.15f;
        int zIdx = 0;
        while (targetTr != null)
        {
            t += Time.deltaTime;
            float b = Mathf.Sin(t * 2.1f);
            if (usingDuoSprite)
            {
                if (targetSr != null && duoSleepBedFrames != null && duoSleepBedFrames.Length >= 2)
                    targetSr.sprite = t < 0.65f ? duoSleepBedFrames[0] : duoSleepBedFrames[1];
                targetTr.position = basePos + new Vector3(0f, b * 0.018f, 0f);
                targetTr.localScale = new Vector3(restScale * (1f - b * 0.018f), restScale * (1f + b * 0.030f), 1f);
            }
            else
            {
                targetTr.localScale = new Vector3(playerBaseScale.x * (1f - b * 0.018f), playerBaseScale.y * (1f + b * 0.028f), 1f);
                if (eloraTr != null)
                    eloraTr.localScale = new Vector3(eloraBaseScale.x * (1f + b * 0.018f), eloraBaseScale.y * (1f - b * 0.026f), 1f);
            }

            if (t >= nextZ)
            {
                nextZ = t + 0.56f;
                string glyph = (zIdx % 3 == 1) ? "Z" : "z";
                zIdx++;
                Vector3 zOff = new Vector3(Mathf.Sin(t * 1.4f) * 0.25f + 0.22f, 0.55f, 0f);
                SpawnFloatingWorldText(basePos + zOff, glyph, new Color(0.95f, 0.90f, 1.0f, 1f), 3.4f, 1.35f, 0.90f, zzzList);
            }
            yield return null;
        }
    }

    private IEnumerator PulsePropHighlightRoutine(Transform target)
    {
        if (target == null) yield break;
        Vector3 orig = target.localScale;
        float t = 0f;
        while (t < 0.24f && target != null)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / 0.24f);
            float bump = Mathf.Sin(u * Mathf.PI) * 0.06f;
            target.localScale = new Vector3(orig.x * (1f + bump), orig.y * (1f - bump * 0.5f), orig.z);
            yield return null;
        }
        if (target != null) target.localScale = orig;
    }

    private IEnumerator HandleInspectableRoutine(InspectableProp prop)
    {
        if (prop == null || prop.root == null) yield break;
        isCutscene = true;
        moveInput = Vector2.zero;
        isPlayerMoving = false;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (actionPromptMarker != null) actionPromptMarker.SetActive(false);
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        if (playerTr != null)
        {
            Vector2 look = ((Vector2)prop.root.position - (Vector2)playerTr.position).normalized;
            if (look.sqrMagnitude > 0.01f)
            {
                lastFacing = look;
                playerDir = VectorToDirIndex(look);
                UpdateKidSpriteDirection(look);
            }
        }

        string loc = GetCurrentZoneDisplayName();
        string k = prop.inspectKind;

        if (k == "bed_aether" || k == "bed_elora" || k == "bed_manor")
        {
            bool allowHeadpat = (k == "bed_aether" || k == "bed_elora") && sprDuoHeadpat != null;
            int choice = allowHeadpat ? 2 : 1;
            string[] opts = allowHeadpat
                ? new[] { "Beristirahat Sejenak", "Usap Kepala Elora", "Tetap Jelajah" }
                : new[] { "Beristirahat Sejenak", "Bangkit Kembali" };
            string askText = k == "bed_elora"
                ? "Ranjang kanopi ungu Putri Elora tertata rapi dengan bantal sutra yang harum. Apa yang ingin dilakukan?"
                : (k == "bed_aether"
                    ? "Ranjang Pangeran Aether menghadap jendela tinggi istana. Ingin beristirahat sebentar?"
                    : "Ranjang kayu berlapis beludru halus di kamar bangsawan. Ingin beristirahat sejenak?");

            yield return StoryDialogueUI.EnsureInstance().AskChoice("Pangeran Aether", askText, loc, ColAether, opts, idx => choice = idx);

            if (choice == 0)
            {
                yield return PlayBedRestCutscene(prop, k, loc);
            }
            else if (allowHeadpat && choice == 1)
            {
                yield return PlayDuoPoseCutscene(duoHeadpatFrames, 0.84f, new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Jangan terlalu banyak melamun sebelum turun ke ruang tahta, Elora.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Hehe... tangan Kakak hangat. Janji ya kita akan selalu saling menjaga di istana ini!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                }, false);
            }
        }
        else if (k == "dummy_spar")
        {
            Vector3 sparPos = prop.root.position + new Vector3(1.12f, -0.22f, 0f);
            yield return PlayDuoPoseCutscene(duoSparringFrames, 0.88f, new[] {
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Tahan pergelangan tanganmu, Elora! Ayunan pedang bukan soal kuat, tapi arah yang tepat.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                new StoryDialogueUI.DialogueLine("Putri Elora", "Hyaaa! Kena bahu baju Kakak kan?! Suatu hari aku bakal jago melindungimu balik!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                new StoryDialogueUI.DialogueLine("Pangeran Aether", "Haha, kuda-kudamu makin rapi, Putri Elora.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
            }, true, prop.root, sparPos);
        }
        else if (k == "bakery_pie")
        {
            StartCoroutine(PulsePropHighlightRoutine(prop.root));
            bool firstTaste = !hasGiftBread;
            hasGiftBread = true;
            PlayOneShotClip(sfxChime, 0.48f, 1.12f);
            SpawnFloatingWorldText(prop.root.position + new Vector3(0f, 0.85f, 0f), "+", new Color(1.0f, 0.90f, 0.50f, 1f), 3.6f, 0.95f, 0.55f, null);
            var lines = firstTaste
                ? new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Roti madu dan pai apelnya baru keluar dari tungku! Hangat sampai ujung jari!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f),
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "(Aether membeli dua potong roti madu hangat untuk dimakan bersama di perjalanan.)", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                }
                : new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Aroma mentega manisnya bikin betah berdiri terus di depan rak roti ini.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(lines);
        }
        else if (k == "boutique_ribbon")
        {
            StartCoroutine(PulsePropHighlightRoutine(prop.root));
            bool firstRibbon = !hasGiftRibbon;
            hasGiftRibbon = true;
            if (firstRibbon && duoHeadpatFrames != null && duoHeadpatFrames.Length > 0)
            {
                yield return PlayDuoPoseCutscene(duoHeadpatFrames, 0.84f, new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Pilih yang ungu tua bergaris emas ini saja, Elora. Cocok dengan warna matamu.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Kak Aether selalu paling tahu mana yang pas... Makasih sudah merapikan rambutku!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                }, false);
            }
            else
            {
                PlayOneShotClip(sfxChime, 0.38f, 1.08f);
                yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Pita di rambutku sudah cantik kok, Kak! Cermin di sini bikin semua sutra kelihatan berkilau.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                });
            }
        }
        else if (k == "smith_anvil")
        {
            StartCoroutine(PulsePropHighlightRoutine(prop.root));
            PlayOneShotClip(sfxHit, 0.52f, 1.32f);
            SpawnFloatingWorldText(prop.root.position + new Vector3(0f, 0.80f, 0f), "*", new Color(1.0f, 0.85f, 0.35f, 1f), 4.0f, 0.80f, 0.55f, null);
            yield return new WaitForSeconds(0.18f);
            PlayOneShotClip(sfxHit, 0.42f, 1.44f);
            SpawnFloatingWorldText(prop.root.position + new Vector3(0.18f, 0.92f, 0f), "+", new Color(1.0f, 0.94f, 0.62f, 1f), 3.6f, 0.75f, 0.50f, null);
            yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(BuildInspectDialogue(k, loc));
        }
        else
        {
            StartCoroutine(PulsePropHighlightRoutine(prop.root));
            SpawnFloatingWorldText(prop.root.position + new Vector3(0f, 0.90f, 0f), "*", new Color(0.96f, 0.90f, 0.65f, 1f), 3.4f, 0.85f, 0.45f, null);
            PlayOneShotClip(sfxChime, 0.36f, 1.04f);
            yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(BuildInspectDialogue(k, loc));
        }

        actionLockUntil = Time.time + 0.30f;
        isCutscene = false;
    }

    private StoryDialogueUI.DialogueLine[] BuildInspectDialogue(string kind, string loc)
    {
        switch (kind)
        {
            case "portrait":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Lukisan leluhur keluarga Asteria... Tatapannya tenang, seolah menjaga seluruh lorong lantai atas ini.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Katanya dulu beliau menyukai gaun hitam keemasan persis di bingkai itu. Indah tapi sedikit misterius...", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "bakery_oven":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Bara tungku batunya dijaga stabil sejak fajar agar roti bangsawan dan warga tetap renyah.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "bakery_dough":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Adonan rotinya ditaburi tepung putih halus... lucu banget lihat penggiling kayunya!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "boutique_flowers":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Bunga lavender, mawar merah muda, sampai aster putihnya segar semua! Wangi banget seluruh toko ini!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "pottery":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Guci tanah liat, vas hijau zaitun, dan tembikar biru buatan tangan tersusun rapi di rak kayu.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "smith_anvil":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Bunyi denting paron besi ini keras banget... Garrick tertawa melihatku mencoba mengangkat palu bengkelnya.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f),
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Hati-hati keberatan palu lho, Kak Aether!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "smith_forge":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Bara tungku tempa memerah terang... hawa panasnya membuat logam batangan lunak sebelum ditempa.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "jewel":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Lihat safir kecil di dalam kaca ini! Warnanya berkilau ungu biru seperti langit petang.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "armory":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Bilah pedang dan zirah pengawal istana terasah rapi tanpa noda. Suatu hari nanti aku juga harus memikul tanggung jawab sebesar ini.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "vanity_elora":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Botol parfum melati dan sisir gading hadiah ulang tahunku masih tersusun rapi di sini.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "vanity_manor":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Cermin berbingkai emas berukir khas para bangsawan Kota Asteria.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "fireplace":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Api perapian berderak pelan, membuat ruang dalam tetap hangat meski angin sore turun.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "wardrobe":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Jubah upacara kerajaan, kemeja harian, dan mantel musim hujan tergantung rapi sesuai warnanya.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "chest_purple":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Di dalam peti ini tersimpan gambar masa kecil, kerang dari pesisir timur, dan pita pertamaku!", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "book_pedestal":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Tambo Kerajaan Asteria mencatat sejarah berdirinya benteng ini... halaman terakhirnya masih terbuka lebar.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "chest_gold":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Peti berlapis emas berisi perkamen resmi dan segel kerajaan yang tersimpan aman.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "fountain":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Putri Elora", "Gemericik air mancur di halaman bikin suasana hati langsung tenang ya, Kak.", null, loc, ColElora, isFlashbackTint: false, voicePitch: 1.12f)
                };
            case "well":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Air sumur warga kota jernih dan sejuk — penjaga selalu memastikan talinya tetap kuat.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            case "sundial":
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Bayangan jarum jam matahari bergeser pelan ke timur, menandakan hari terus bergerak menuju senja.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
            default:
                return new[] {
                    new StoryDialogueUI.DialogueLine("Pangeran Aether", "Papan pengumuman kota memuat jadwal karnaval pasar dan pengawalan kereta bangsawan minggu ini.", null, loc, ColAether, isFlashbackTint: false, voicePitch: 1.02f)
                };
        }
    }

    private void FixedUpdate()
    {
        if (playerTr == null || playerRb == null) return;

        if (activeCarriage != null && activeCarriage.rb != null)
        {
            if (isCutscene || isActionHop || moveInput.sqrMagnitude < 0.001f)
            {
                activeCarriage.rb.velocity = Vector2.zero;
                return;
            }
            const float CarriageSpeed = 5.4f;
            Vector2 cNext = activeCarriage.rb.position + moveInput * CarriageSpeed * Time.fixedDeltaTime;
            if (activeZone == 0)
            {
                cNext.x = Mathf.Clamp(cNext.x, townMinX + 0.8f, townMaxX - 0.8f);
                cNext.y = Mathf.Clamp(cNext.y, townMinY + 0.5f, townMaxY - 0.5f);
            }
            else
            {
                cNext.x = Mathf.Clamp(cNext.x, outMinX + 1.0f, outMaxX - 1.0f);
                cNext.y = Mathf.Clamp(cNext.y, outMinY + 0.5f, outMaxY - 0.5f);
            }
            activeCarriage.rb.MovePosition(cNext);
            return;
        }

        if (isCutscene || isActionHop || activeSeat != null || moveInput.sqrMagnitude < 0.001f)
        {
            playerRb.velocity = Vector2.zero;
            return;
        }

        Vector2 nextPos = playerRb.position + moveInput * MoveSpeed * Time.fixedDeltaTime;
        if (activeZone == 0)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, townMinX, townMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, townMinY, townMaxY);
        }
        else if (activeZone == 1)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, outMinX, outMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, outMinY, outMaxY);
        }
        else if (activeZone == 2)
        {
            float effMaxY = (nextPos.x >= 13.3f && nextPos.x <= 16.5f) ? 5.05f : inMaxY;
            nextPos.x = Mathf.Clamp(nextPos.x, inMinX, inMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, inMinY, effMaxY);
        }
        else if (activeZone == 4)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, activeShopRoomX - 5.75f, activeShopRoomX + 5.75f);
            nextPos.y = Mathf.Clamp(nextPos.y, -3.95f, 3.30f);
        }
        else
        {
            nextPos.x = Mathf.Clamp(nextPos.x, upMinX, upMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, upMinY, upMaxY);
        }
        playerRb.MovePosition(nextPos);
    }

    private void ReadMovementInputAndVisuals()
    {
        float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);

        Vector2 dir = new Vector2(h, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        moveInput = dir;

        isPlayerMoving = dir.sqrMagnitude > 0.01f;
        if (isPlayerMoving)
        {
            lastFacing = dir;
            playerDir = VectorToDirIndex(dir);
            walkAnimPhase += Time.deltaTime * 6.4f;
            float bob = Mathf.Abs(Mathf.Sin(walkAnimPhase * Mathf.PI * 0.5f)) * 0.025f;
            playerTr.localScale = new Vector3(playerBaseScale.x, playerBaseScale.y + bob, 1f);
            playerTr.localRotation = Quaternion.identity;
            UpdateKidSpriteDirection(lastFacing);

            if (Time.time >= nextFootstepTime)
            {
                AudioClip stepClip = (footstepIndex % 3 == 0) ? sfxStep1 : ((footstepIndex % 3 == 1) ? sfxStep2 : sfxStep3);
                footstepIndex++;
                float pitch = (activeZone >= 2) ? 0.95f : 1.05f;
                float vol = (activeZone >= 2) ? 0.16f : 0.22f;
                PlayOneShotClip(stepClip, vol, pitch);
                nextFootstepTime = Time.time + 0.38f;
            }
        }
        else
        {
            AnimateAetherIdle();
        }
    }

    private int VectorToDirIndex(Vector2 dir)
    {
        if (Mathf.Abs(dir.y) > Mathf.Abs(dir.x) * 1.15f)
            return dir.y > 0f ? 3 : 0; // 3=Up, 0=Down
        if (Mathf.Abs(dir.x) > 0.05f)
            return dir.x < 0f ? 1 : 2; // 1=Left, 2=Right
        return 0;
    }

    private int GetCalmIdleFrame(int dir, bool altBeat)
    {
        // Pilih pose paling tenang berdiri (bukan langkah kaki lari) per arah
        switch (dir)
        {
            case 0: return altBeat ? 0 : 2;
            case 1: return 1;
            case 2: return 1;
            case 3: return altBeat ? 0 : 2;
            default: return 0;
        }
    }

    private void AnimateAetherIdle()
    {
        if (activeSeat != null)
        {
            UpdateSeatedState();
            return;
        }
        if (isCutsceneChoreoMoving || playerSr == null || aetherDirs == null) return;
        if (!aetherEmoteActive)
        {
            bool alt = (Mathf.FloorToInt(idleAnimPhase * 0.85f) % 2) == 1;
            int frame = GetCalmIdleFrame(playerDir, alt);
            Sprite s = aetherDirs[playerDir][frame];
            if (s != null) playerSr.sprite = s;
            playerSr.flipX = false;
        }
        if (playerTr != null)
        {
            float breath = Mathf.Sin(idleAnimPhase * 2.5f);
            playerTr.localScale = new Vector3(
                playerBaseScale.x * (1f - breath * 0.018f),
                playerBaseScale.y * (1f + breath * 0.028f),
                1f);
            playerTr.localRotation = Quaternion.identity;
        }
    }

    private void UpdateEloraCompanionFollow()
    {
        if (activeSeat != null || activeCarriage != null || isActionHop)
        {
            eloraIsMoving = false;
            return;
        }
        if (!eloraFollowingPlayer || isCutscene || eloraTr == null || !eloraTr.gameObject.activeInHierarchy || playerTr == null)
        {
            if (eloraFollowingPlayer && isCutscene) eloraIsMoving = false;
            return;
        }

        // Cek apakah Aether sedang berada di tangga istana (tangga Area 2 atau tangga turun Area 3)
        Vector2 aePos = playerTr.position;
        bool onStairs =
            (activeZone == 2 && aePos.x >= 13.0f && aePos.x <= 16.8f && aePos.y >= -0.6f) ||
            (activeZone == 3 && Mathf.Abs(aePos.x) <= 2.3f && aePos.y <= -2.1f);

        Vector2 desiredFlank;
        if (onStairs)
        {
            // Saat naik/turun tangga: Elora jalan beriringan rapi persis di belakang kakaknya!
            float behindY = (playerDir == 0) ? 0.92f : -0.92f;
            desiredFlank = new Vector2(0.0f, behindY);
        }
        else
        {
            // Pertahankan posisi di sisi kanan/serong tanpa melompat bolak-balik melewati Aether!
            desiredFlank = new Vector2(0.92f, -0.04f);
            if (playerDir == 2)      desiredFlank = new Vector2(-0.78f, 0.24f);
            else if (playerDir == 1) desiredFlank = new Vector2( 0.78f, 0.24f);
        }

        eloraFlankOffset = Vector2.Lerp(eloraFlankOffset, desiredFlank, Time.deltaTime * (onStairs ? 5.0f : 2.8f));
        Vector2 target = aePos + eloraFlankOffset;

        if (activeZone == 0)
        {
            target.x = Mathf.Clamp(target.x, townMinX, townMaxX);
            target.y = Mathf.Clamp(target.y, townMinY, townMaxY);
        }
        else if (activeZone == 1)
        {
            target.x = Mathf.Clamp(target.x, outMinX, outMaxX);
            target.y = Mathf.Clamp(target.y, outMinY, outMaxY);
        }
        else if (activeZone == 2)
        {
            float effMaxY = (target.x >= 13.3f && target.x <= 16.5f) ? 5.05f : inMaxY;
            target.x = Mathf.Clamp(target.x, inMinX, inMaxX);
            target.y = Mathf.Clamp(target.y, inMinY, effMaxY);
        }
        else if (activeZone == 4)
        {
            target.x = Mathf.Clamp(target.x, activeShopRoomX - 5.75f, activeShopRoomX + 5.75f);
            target.y = Mathf.Clamp(target.y, -3.95f, 3.30f);
        }
        else
        {
            target.x = Mathf.Clamp(target.x, upMinX, upMaxX);
            target.y = Mathf.Clamp(target.y, upMinY, upMaxY);
        }

        Vector2 cur = eloraTr.position;
        Vector2 toTgt = target - cur;
        float dist = toTgt.magnitude;
        if (dist > 0.14f)
        {
            float speed = dist > 2.2f
                ? MoveSpeed * 1.45f
                : (isPlayerMoving ? MoveSpeed * 1.02f : MoveSpeed * 0.85f);
            Vector2 next = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);

            if (!onStairs && (playerCol == null || playerCol.enabled))
            {
                if (IsEloraSpotBlocked(next))
                {
                    Vector2 candX = new Vector2(next.x, cur.y);
                    Vector2 candY = new Vector2(cur.x, next.y);
                    Vector2 candAe = Vector2.MoveTowards(cur, aePos, speed * Time.deltaTime);
                    if (!IsEloraSpotBlocked(candX)) next = candX;
                    else if (!IsEloraSpotBlocked(candY)) next = candY;
                    else if (!IsEloraSpotBlocked(candAe)) next = candAe;
                    else next = cur;
                }

                if (Vector2.Distance(next, aePos) > 4.2f)
                    next = FindClearFollowerLandingSpot(aePos);
            }

            if ((next - cur).sqrMagnitude <= 0.00001f)
            {
                eloraIsMoving = false;
                eloraDir = playerDir;
                return;
            }

            eloraIsMoving = true;
            eloraTr.position = new Vector3(next.x, next.y, 0f);

            // Kunci arah pandang ke arah langkah kakaknya agar tidak pernah muter-muter seperti baling-baling saat belok
            if (isPlayerMoving && dist < 2.2f)
            {
                eloraDir = playerDir;
            }
            else
            {
                Vector2 moveDelta = next - cur;
                if (moveDelta.sqrMagnitude > 0.00001f)
                {
                    if (Mathf.Abs(moveDelta.y) > Mathf.Abs(moveDelta.x) * 1.30f)
                        eloraDir = moveDelta.y > 0f ? 3 : 0;
                    else if (Mathf.Abs(moveDelta.x) > Mathf.Abs(moveDelta.y) * 1.30f)
                        eloraDir = moveDelta.x < 0f ? 1 : 2;
                }
            }
            eloraWalkPhase += Time.deltaTime * 6.4f;

            if (eloraSr != null && eloraDirs != null)
            {
                Sprite s = eloraDirs[eloraDir][Mathf.FloorToInt(eloraWalkPhase) % 4];
                if (s != null) eloraSr.sprite = s;
                eloraSr.flipX = false;
            }
            float bob = Mathf.Abs(Mathf.Sin(eloraWalkPhase * Mathf.PI * 0.5f)) * 0.025f;
            eloraTr.localScale = new Vector3(eloraBaseScale.x, eloraBaseScale.y + bob, 1f);
            eloraTr.localRotation = Quaternion.identity;
        }
        else
        {
            eloraIsMoving = false;
            eloraDir = playerDir;
        }
    }

    private bool IsEloraSpotBlocked(Vector2 pos)
    {
        var hits = Physics2D.OverlapBoxAll(pos + new Vector2(0f, -0.34f), new Vector2(0.42f, 0.28f), 0f);
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || col.isTrigger || col == playerCol) continue;
            return true;
        }
        return false;
    }

    private void AnimateEloraIdle()
    {
        if (activeSeat != null || activeCarriage != null || isActionHop) return;
        if (eloraIsMoving || isCutsceneChoreoMoving || eloraTr == null || !eloraTr.gameObject.activeInHierarchy) return;
        if (eloraSr == null || eloraDirs == null) return;

        if (!isCutscene && playerTr != null)
        {
            if (eloraFollowingPlayer)
            {
                eloraDir = playerDir;
            }
            else
            {
                float d = Vector2.Distance(playerTr.position, eloraTr.position);
                if (d < 3.4f)
                    eloraDir = VectorToDirIndex((Vector2)(playerTr.position - eloraTr.position));
                else if (d > 4.0f)
                    eloraDir = 0;
            }
        }

        if (!eloraEmoteActive)
        {
            // Elora baris bawah [0, 1] bergantian lembut (mulut/ekspresi halus, kaki diam rapi)
            int frame = (eloraDir == 0) ? (Mathf.FloorToInt((idleAnimPhase + 0.4f) * 0.9f) % 2) : 1;
            if (eloraDir == 3) frame = (Mathf.FloorToInt(idleAnimPhase * 0.8f) % 2) * 2;
            Sprite s = eloraDirs[eloraDir][frame];
            if (s != null) eloraSr.sprite = s;
            eloraSr.flipX = false;
        }

        float breath = Mathf.Sin((idleAnimPhase + 0.6f) * 2.45f);
        eloraTr.localScale = new Vector3(
            eloraBaseScale.x * (1f - breath * 0.018f),
            eloraBaseScale.y * (1f + breath * 0.028f),
            1f);
        eloraTr.localRotation = Quaternion.identity;
    }

    private void UpdateKidSpriteDirection(Vector2 dir)
    {
        if (playerSr == null || aetherDirs == null) return;
        playerDir = VectorToDirIndex(dir);
        int frame = isPlayerMoving ? (Mathf.FloorToInt(walkAnimPhase) % 4) : GetCalmIdleFrame(playerDir, false);
        Sprite s = aetherDirs[playerDir][frame];
        if (s != null) playerSr.sprite = s;
        playerSr.flipX = false;
    }

    private Vector3 ComputeClampedCameraTarget(Vector3 focusPos, int zone)
    {
        float halfH = mainCam != null ? mainCam.orthographicSize : 4.6f;
        float halfW = halfH * (mainCam != null ? mainCam.aspect : 1.7777f);

        float minX = zone == 0 ? townMinX : (zone == 1 ? outMinX : (zone == 2 ? inMinX : (zone == 4 ? activeShopRoomX - 6.8f : upMinX)));
        float maxX = zone == 0 ? townMaxX : (zone == 1 ? outMaxX : (zone == 2 ? inMaxX : (zone == 4 ? activeShopRoomX + 6.8f : upMaxX)));
        float minY = zone == 0 ? townMinY : (zone == 1 ? outMinY : (zone == 2 ? inMinY : (zone == 4 ? -4.6f : upMinY)));
        float maxY = zone == 0 ? townMaxY : (zone == 1 ? outMaxY : (zone == 2 ? inMaxY : (zone == 4 ? 5.4f : upMaxY)));

        float camMinX = zone == 3 ? (minX + halfW + 0.35f) : (minX + halfW - 2.4f);
        float camMaxX = zone == 3 ? (maxX - halfW - 0.35f) : (maxX - halfW + 2.4f);
        if (zone == 4 || camMinX > camMaxX) camMinX = camMaxX = (minX + maxX) * 0.5f;

        float camMinY = zone == 0 ? (minY + halfH - 4.2f) : (zone == 3 ? (minY + halfH - 0.55f) : (minY + halfH - 1.6f));
        float camMaxY = zone == 0 ? (maxY - halfH + 7.2f) : (zone == 3 ? (maxY - halfH + 1.35f) : (maxY - halfH + 6.2f));
        if (camMinY > camMaxY) camMinY = camMaxY = (minY + maxY) * 0.5f;

        float tx = Mathf.Clamp(focusPos.x, camMinX, camMaxX);
        float ty = Mathf.Clamp(focusPos.y + (zone == 3 ? 0.65f : 1.15f), camMinY, camMaxY);
        return new Vector3(tx, ty, -10f);
    }

    private void UpdateCameraFollow()
    {
        if (mainCam == null || playerTr == null) return;
        Vector3 focus = cutsceneCamFocus ?? ((activeCarriage != null && activeCarriage.tr != null) ? activeCarriage.tr.position : playerTr.position);
        Vector3 target = ComputeClampedCameraTarget(focus, activeZone);
        mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, target, Time.deltaTime * 5.2f);
    }

    private void CheckZoneTransitionsAndStory()
    {
        if (activeSeat != null || isActionHop) return;
        Vector2 pPos = (activeCarriage != null && activeCarriage.tr != null)
            ? (Vector2)activeCarriage.tr.position
            : (Vector2)playerTr.position;

        if (activeZone == 0 && storyStep >= 2)
        {
            bool atTownExit = Mathf.Abs(pPos.x - townEastGateDoorPos.x) <= 2.35f && Mathf.Abs(pPos.y - townEastGateDoorPos.y) <= 2.25f;
            if (atTownExit)
            {
                ForceEndSeatAndCarriageForCutscene();
                storyStep = 3;
                if (townGateBeaconMarker != null) townGateBeaconMarker.SetActive(false);
                StartCoroutine(TransitionTownToCourtyardRoutine());
                return;
            }
        }
        else if (activeZone == 1 && storyStep >= 5)
        {
            bool atKeepDoor = Mathf.Abs(pPos.x - castleKeepDoorPos.x) <= 2.15f && pPos.y >= castleKeepDoorPos.y - 0.85f;
            if (atKeepDoor)
            {
                ForceEndSeatAndCarriageForCutscene();
                storyStep = 6;
                if (gateBeaconMarker != null) gateBeaconMarker.SetActive(false);
                StartCoroutine(TransitionToInteriorPalaceRoutine());
                return;
            }
        }
        else if (activeZone == 2 && (storyStep == 6 || storyStep == 7))
        {
            bool atSouthExit = Mathf.Abs(pPos.x - interiorSouthDoorPos.x) <= 2.0f && pPos.y <= interiorSouthDoorPos.y + 0.35f;
            if (atSouthExit)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionBackToCourtyardRoutine());
                return;
            }
            bool atStairUp = Mathf.Abs(pPos.x - stairUpPos.x) <= 1.6f && pPos.y >= stairUpPos.y - 0.10f;
            if (atStairUp)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionInteriorToUpperFloorRoutine());
                return;
            }
        }
        else if (activeZone == 3)
        {
            bool atStairDown = Mathf.Abs(pPos.x - stairDownPos.x) <= 1.85f && pPos.y <= stairDownPos.y + 0.20f;
            if (atStairDown)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionUpperFloorToInteriorRoutine());
                return;
            }
        }
        else if (activeZone == 4)
        {
            bool atShopExit = Mathf.Abs(pPos.x - activeShopRoomX) <= 1.60f && pPos.y <= -3.50f;
            if (atShopExit)
            {
                ForceEndSeatAndCarriageForCutscene();
                StartCoroutine(TransitionExitShopRoutine());
                return;
            }
        }

        if (eloraTr == null || !eloraTr.gameObject.activeInHierarchy) return;

        if (activeZone == 0 && storyStep == 0 && (pPos.y >= -3.8f || Vector2.Distance(pPos, spotMarketPlay) <= 2.8f))
        { ForceEndSeatAndCarriageForCutscene(); StartCoroutine(MemoryBeat0MarketPlayRoutine()); }
        else if (activeZone == 0 && storyStep == 1 && pPos.y >= 11.4f)
        { ForceEndSeatAndCarriageForCutscene(); StartCoroutine(MemoryBeat0bSunsetReturnRoutine()); }
        else if (activeZone == 1 && storyStep == 3 && Vector2.Distance(pPos, spotGardenTraining) <= 3.2f)
        { ForceEndSeatAndCarriageForCutscene(); StartCoroutine(MemoryBeat1TrainingYardRoutine()); }
        else if (activeZone == 1 && storyStep == 4 && Vector2.Distance(pPos, spotFountainPlaza) <= 3.6f)
        { ForceEndSeatAndCarriageForCutscene(); StartCoroutine(MemoryBeat2FountainRoutine()); }
        else if (activeZone == 2 && storyStep == 6 && pPos.y >= 1.1f)
        { ForceEndSeatAndCarriageForCutscene(); StartCoroutine(MemoryBeat3RoyalHomecomingRoutine()); }
    }

    private IEnumerator MemoryBeat0MarketPlayRoutine()
    {
        isCutscene = true;
        storyStep = 1;
        eloraFollowingPlayer = false;

        SetActorFacing(false, Vector2.left);
        SetActorFacing(true, Vector2.left);
        if (eloraTr != null)
        {
            SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.30f, 0f), "*", new Color(1.0f, 0.90f, 0.56f, 1f), 3.4f, 0.72f, 0.45f, null);
            yield return PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.22f, 0.26f);
        }
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether, cium deh wanginya! Roti madu di toko kue dan pita lavender di toko bunga lagi ramai banget! Ayo kita keliling kota sama-sama!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Pasar & Toko Roti",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Boleh dong. Semua orang di pasar sibuk mengejar waktu... jadi biar kita berdua yang mencuri waktu sebentar buat bersenang-senang.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Pasar & Toko Roti",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Asyiik! Aku ikut jalan terus di sebelah Kakak ke sana kemari ya! Kalau udah puas ngobrol sama warga atau keliling pasar, nanti kita naik bareng ke Teras Utara!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Pasar & Toko Roti",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.27f)
        }, onLineStarted: idx =>
        {
            if (idx == 0 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverPoint);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.14f, 0.22f));
            }
            else if (idx == 1)
            {
                ShowActorEmote(false, sprAetherOverSmile);
            }
            else if (idx == 2 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverHappy);
                SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.32f, 0f), "+", new Color(1.0f, 0.82f, 0.90f, 1f), 3.4f, 0.68f, 0.42f, null);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.20f, 0.26f));
            }
        });

        ClearActorEmotes();
        eloraFollowingPlayer = true;
        SetObjectiveText("Keliling pasar bersama Elora, lalu naik ke Teras Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat0bSunsetReturnRoutine()
    {
        isCutscene = true;
        storyStep = 2;
        eloraFollowingPlayer = false;

        Vector2 baseP = playerTr != null ? (Vector2)playerTr.position : spotNoblePlaza;
        float cx = Mathf.Clamp(baseP.x, -2.4f, 2.4f);
        float cy = Mathf.Clamp(baseP.y + 0.75f, 11.6f, 14.4f);
        yield return MoveDuoTogetherRoutine(new Vector2(cx - 0.50f, cy), new Vector2(cx + 0.50f, cy), 2.35f, Vector2.up);

        cutsceneCamFocus = new Vector3(cx, cy + 2.6f, 0f);
        yield return StartCoroutine(TransitionTownToSunsetRoutine(1.7f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Wah... lihat deh, Kak! Langit di atas atap menara udah berubah oranye! Padahal rasanya baru sebentar kita berkeliling kota berdua...",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Plaza Bangsawan - Senja",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.24f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Waktu memang paling nakal saat kita lagi senang, Elora. Matahari nggak pernah benar-benar menunggu siapa pun, ia selalu tahu kapan harus pulang.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Plaza Bangsawan - Senja",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.14f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Lihat, sudah sore dan lentera marmer sepanjang poros istana mulai menyala. Ayo kita pulang berdua melewati Gerbang Teras Utara sekarang, nanti para pengawal mencari kita.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Teras Utara",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.13f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Siap, Kak! Ayo jalan bareng menaiki tangga Gerbang Istana di depan!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Teras Utara",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.28f)
        }, onLineStarted: idx =>
        {
            if (idx == 0 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverSky);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.16f, 0.24f));
            }
            else if (idx == 1)
            {
                cutsceneCamFocus = null;
                FaceEachOther();
                ShowActorEmote(false, sprAetherOverComfort);
            }
            else if (idx == 2)
            {
                SetActorFacing(false, Vector2.up);
                SetActorFacing(true, Vector2.up);
                ShowActorEmote(false, sprAetherOverPoint);
            }
            else if (idx == 3 && eloraTr != null)
            {
                FaceEachOther();
                ShowActorEmote(true, sprEloraOverHappy);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.20f, 0.26f));
            }
        });

        ClearActorEmotes();
        cutsceneCamFocus = null;
        eloraFollowingPlayer = true;
        if (townGateBeaconMarker != null) townGateBeaconMarker.SetActive(true);

        SetObjectiveText("Pulang bersama Elora melewati Gerbang Teras Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat1TrainingYardRoutine()
    {
        isCutscene = true;
        storyStep = 4;
        eloraFollowingPlayer = false;

        Vector2 aePos = new Vector2(-9.15f, -1.65f);
        Vector2 elPos = new Vector2(-7.85f, -1.55f);
        cutsceneCamFocus = new Vector3(-8.5f, -0.8f, 0f);
        yield return MoveDuoTogetherRoutine(aePos, elPos, 2.35f, Vector2.up);
        if (eloraTr != null)
        {
            SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.32f, 0f), "*", new Color(1.0f, 0.90f, 0.56f, 1f), 3.4f, 0.70f, 0.44f, null);
            yield return PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.20f, 0.25f);
        }

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether! Boneka latihannya udah siap tuh di halaman. Katanya ksatria istana paling hebat juga mulai dari pedang kayu. Ayo tanding sebentar sebelum makan malam!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Lapangan Latihan",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Ksatria sejati itu bukan yang pedangnya paling tajam, Elora. Tapi yang tahu siapa yang harus dijaga meski tangannya cuma memegang kayu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Lapangan Latihan",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Hmph, Kakak pintar banget memutar kata... Yuk kita lanjut jalan berdua ke Air Mancur Cahaya di sebelah timur!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Lapangan Latihan",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.25f)
        }, onLineStarted: idx =>
        {
            if (idx == 0)
            {
                ShowActorEmote(true, sprEloraOverPoint);
            }
            else if (idx == 1)
            {
                cutsceneCamFocus = null;
                FaceEachOther();
                ShowActorEmote(false, sprAetherOverSword);
            }
            else if (idx == 2 && eloraTr != null)
            {
                SetActorFacing(true, Vector2.right);
                ShowActorEmote(true, sprEloraOverHappy);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.16f, 0.24f));
            }
        });

        ClearActorEmotes();
        cutsceneCamFocus = null;
        eloraFollowingPlayer = true;
        SetObjectiveText("Jalan bersama Elora menuju Alun-Alun Air Mancur");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat2FountainRoutine()
    {
        isCutscene = true;
        storyStep = 5;
        eloraFollowingPlayer = false;

        cutsceneCamFocus = new Vector3(12.0f, -0.45f, 0f);
        yield return MoveDuoTogetherRoutine(new Vector2(11.35f, -2.05f), new Vector2(12.55f, -2.05f), 2.30f, Vector2.up);

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak... kalau suatu hari langit di atas halaman istana ini berubah gelap dan semua lentera padam, kakak nggak bakal ninggalin aku sendirian, kan?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Air Mancur Cahaya",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.22f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Dengar ya, Elora. Kalau malam terasa terlalu gelap, jangan tutup matamu. Justru di gelap itulah bintang berani kelihatan.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Halaman Istana",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.14f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Hehe... berarti selama aku masih bisa jalan di samping Kak Aether, malamnya nggak pernah benar-benar gelap! Ayo kita pulang masuk ke dalam istana sama-sama!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Halaman Istana",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Baik. Ayo masuk berdampingan. Takkan ada akhir yang boleh menyentuhmu sebelum aku berdiri di depanmu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.12f)
        }, onLineStarted: idx =>
        {
            if (idx == 0)
            {
                ShowActorEmote(true, sprEloraOverSad);
            }
            else if (idx == 1)
            {
                cutsceneCamFocus = null;
                FaceEachOther();
                ShowActorEmote(false, sprAetherOverComfort);
            }
            else if (idx == 2 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverHappy);
                SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.30f, 0f), "+", new Color(0.84f, 0.92f, 1.0f, 1f), 3.4f, 0.75f, 0.45f, null);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.18f, 0.25f));
            }
            else if (idx == 3)
            {
                SetActorFacing(false, Vector2.up);
                ShowActorEmote(false, sprAetherOverSword);
            }
        });

        ClearActorEmotes();
        cutsceneCamFocus = null;
        eloraFollowingPlayer = true;
        if (gateBeaconMarker != null) gateBeaconMarker.SetActive(true);

        SetObjectiveText("Masuk bersama lewat Gerbang Utama Istana di Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat3RoyalHomecomingRoutine()
    {
        isCutscene = true;
        storyStep = 7;
        eloraFollowingPlayer = false;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        if (riftVortexRoot != null) riftVortexRoot.SetActive(false);

        cutsceneCamFocus = new Vector3(0.0f, 3.10f, 0f);
        yield return MoveDuoTogetherRoutine(new Vector2(-0.65f, 2.30f), new Vector2(0.65f, 2.30f), 2.35f, Vector2.up);

        isRoyalTalking = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Ratu Sylvia",
                "Selamat pulang, Aether, Elora. Ibu melihat cahaya senja di jendela sejak tadi — sepertinya ada dua anak kecil yang keasyikan mencuri waktu di kota.",
                "Story/Childhood/Chars/ratu_portrait",
                "Singgasana Istana Asteria",
                new Color(0.95f, 0.78f, 0.90f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.06f),
            new StoryDialogueUI.DialogueLine(
                "Raja Aldric",
                "Ha-ha, biarkan saja, Sylvia. Tembok istana ini berdiri kokoh karena batu, tapi baru terasa hidup kalau langkah kaki kalian berdua terdengar lagi di lantai aula.",
                "Story/Childhood/Chars/raja_portrait",
                "Singgasana Istana Asteria",
                new Color(0.92f, 0.80f, 0.56f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.88f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Hehe, maaf Ayahanda, Ibunda! Tadi Kak Aether jagain aku terus dari pasar sampai halaman!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Singgasana Istana Asteria",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Ratu Sylvia",
                "Anak baik. Istirahatlah dulu kalau masih ingin duduk di ruang perjamuan atau berkeliling aula. Nanti hampiri singgasana lagi saat kalian siap mendengar amanat Ayahanda.",
                "Story/Childhood/Chars/ratu_portrait",
                "Singgasana Istana Asteria",
                new Color(0.95f, 0.78f, 0.90f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.05f)
        }, onLineStarted: idx =>
        {
            if (idx == 2 && eloraTr != null)
            {
                ShowActorEmote(true, sprEloraOverHappy);
                SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.30f, 0f), "+", new Color(1.0f, 0.84f, 0.90f, 1f), 3.4f, 0.72f, 0.42f, null);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.18f, 0.24f));
            }
        });

        ClearActorEmotes();
        cutsceneCamFocus = null;
        isRoyalTalking = false;
        AnimateKingAndQueen();
        eloraFollowingPlayer = true;
        SetObjectiveText("Nikmati istana & ruang perjamuan, atau tekan [E] di Tahta");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat4ThroneCollapseRoutine()
    {
        isCutscene = true;
        eloraFollowingPlayer = false;
        storyStep = 8;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);

        cutsceneCamFocus = new Vector3(0.0f, 3.25f, 0f);
        yield return MoveDuoTogetherRoutine(new Vector2(-0.65f, 2.35f), new Vector2(0.65f, 2.35f), 2.35f, Vector2.up);

        isRoyalTalking = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Raja Aldric",
                "Aether, Elora... dengar baik-baik. Tugas seorang pelindung bukan mencari cahaya saat siang terang, melainkan tetap berdiri ketika gelap datang tanpa permisi.",
                "Story/Childhood/Chars/raja_portrait",
                "Singgasana Istana Asteria",
                new Color(0.92f, 0.80f, 0.56f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.88f)
        });

        // Raja & Ratu bangkit waspada saat portal kehancuran tiba-tiba terbuka!
        isRoyalTalking = false;
        kingQueenStanding = true;
        kingQueenDefending = true;
        AnimateKingAndQueen();
        FaceEachOther();

        if (bgmSource != null)
        {
            bgmSource.Stop();
            if (bgmDarkCollapse != null)
            {
                bgmSource.clip = bgmDarkCollapse;
                bgmSource.volume = 0.50f;
                bgmSource.Play();
            }
        }

        AudioClip shockClip = Resources.Load<AudioClip>("Audio/star_3");
        if (shockClip != null && sfxSource != null) sfxSource.PlayOneShot(shockClip, 0.95f);

        if (riftVortexRoot != null) riftVortexRoot.SetActive(true);
        if (interiorBackdropSr != null) interiorBackdropSr.color = new Color(0.015f, 0.008f, 0.03f, 1f);
        cutsceneCamFocus = new Vector3(0.0f, 4.10f, 0f);
        StartCoroutine(ShakeCameraRoutine(0.24f, 0.55f));

        GameObject shieldGo = null;
        Coroutine shieldCo = null;
        Coroutine pullWaitCo = null;

        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Ratu Sylvia",
                "Aldric—langit di atas singgasana retak! Lindungi anak-anak!!",
                "Story/Childhood/Chars/ratu_portrait",
                "Ruang Tahta Asteria",
                new Color(0.95f, 0.72f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.08f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether...! Kaca patri dan atap ruang tahta terbelah! Kenapa seluruh cahaya Istana Asteria tersedot ke pusaran di atas singgasana?!",
                "Story/Childhood/Chars/elora_kid_expr_shock",
                "Ruang Tahta Asteria",
                new Color(0.95f, 0.72f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Lari ke belakangku, Elora! Pegang tanganku, JANGAN LEPASKAN!",
                "Story/Childhood/Chars/aether_kid_expr_angry",
                "Ruang Tahta Asteria",
                new Color(0.92f, 0.78f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.18f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Maaf, Kak... Ternyata yang padam duluan bukan lenteranya, tapi waktuku. Kalau suatu hari kakak bangun di dunia yang sudah hancur... jangan ikut berhenti bersama masa lalu, ya?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Ruang Tahta Asteria",
                new Color(0.95f, 0.72f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.20f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "ELORA!!",
                "Story/Childhood/Chars/aether_kid_expr_pain",
                "",
                new Color(0.92f, 0.78f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.10f)
        }, onLineStarted: idx =>
        {
            if (idx == 0)
            {
                if (kingNpcTr != null) kingNpcTr.position = kingThroneSitPos + new Vector3(0.32f, -0.35f, 0f);
                if (queenNpcTr != null) queenNpcTr.position = queenThroneSitPos + new Vector3(-0.32f, -0.35f, 0f);
                SetActorFacing(false, Vector2.up);
                SetActorFacing(true, Vector2.up);
            }
            else if (idx == 1 && eloraTr != null)
            {
                FaceEachOther();
                ShowActorEmote(true, sprEloraOverSad);
                ShowActorEmote(false, sprAetherOverSword);
                StartCoroutine(PlayExpressiveHopRoutine(eloraTr, eloraBaseScale, 0.14f, 0.22f));
            }
            else if (idx == 2)
            {
                cutsceneCamFocus = new Vector3(0.0f, 3.05f, 0f);
                if (duoShieldEloraFrames != null && duoShieldEloraFrames.Length > 0)
                {
                    SetPlayerAndEloraVisible(false);
                    if (playerTr != null) playerTr.position = new Vector3(-0.08f, 2.45f, 0f);
                    if (eloraTr != null) eloraTr.position = new Vector3(0.12f, 1.98f, 0f);
                    shieldGo = new GameObject("ShieldVignette");
                    shieldGo.transform.position = new Vector3(0.0f, 2.38f, 0f);
                    shieldGo.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
                    var sSr = shieldGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = duoShieldEloraFrames[0];
                    var sYs = shieldGo.AddComponent<YSortSprite>();
                    sYs.Configure(-0.68f, 24, true);
                    CreateShadowChild(shieldGo.transform, new Vector3(0f, -0.68f, 0f), new Vector3(1.25f, 0.30f, 1f));
                    shieldCo = StartCoroutine(AnimateSimpleSpriteLoopRoutine(shieldGo.transform, sSr, duoShieldEloraFrames, 0.86f, 4.2f, 0.03f));
                }
                else
                {
                    StartCoroutine(MoveDuoTogetherRoutine(new Vector2(-0.08f, 2.55f), new Vector2(0.08f, 1.92f), 3.1f, Vector2.up));
                }
            }
            else if (idx == 3 && eloraTr != null)
            {
                if (shieldCo != null) { StopCoroutine(shieldCo); shieldCo = null; }
                if (shieldGo != null) { Destroy(shieldGo); shieldGo = null; }
                SetPlayerAndEloraVisible(true);
                isCutsceneChoreoMoving = true;
                FaceEachOther();
                ShowActorEmote(false, sprAetherOverComfort);
                if (playerTr != null) playerTr.localScale = playerBaseScale;
                if (eloraVortexFrames != null && eloraVortexFrames.Length > 0 && eloraSr != null)
                {
                    eloraTr.localScale = new Vector3(0.78f, 0.78f, 1f);
                    pullWaitCo = StartCoroutine(AnimateSimpleSpriteLoopRoutine(eloraTr, eloraSr, new[] { eloraVortexFrames[0], eloraVortexFrames[Mathf.Min(1, eloraVortexFrames.Length - 1)] }, 0.78f, 4.0f, 0.04f));
                }
                SpawnFloatingWorldText(eloraTr.position + new Vector3(0f, 1.20f, 0f), "*", new Color(0.76f, 0.72f, 1.0f, 1f), 3.6f, 0.85f, 0.65f, null);
            }
            else if (idx == 4)
            {
                if (pullWaitCo != null) { StopCoroutine(pullWaitCo); pullWaitCo = null; }
                StartCoroutine(ShakeCameraRoutine(0.18f, 0.35f));
                if (aetherReachFrames != null && aetherReachFrames.Length > 0 && playerSr != null && playerTr != null)
                {
                    playerSr.sprite = aetherReachFrames[0];
                    playerSr.flipX = false;
                    playerTr.localScale = new Vector3(0.80f, 0.80f, 1f);
                }
            }
        });

        if (shieldCo != null) StopCoroutine(shieldCo);
        if (pullWaitCo != null) StopCoroutine(pullWaitCo);
        if (shieldGo != null) Destroy(shieldGo);
        SetPlayerAndEloraVisible(true);
        isCutsceneChoreoMoving = true;
        cutsceneCamFocus = new Vector3(0.0f, 3.45f, 0f);
        StartCoroutine(ShakeCameraRoutine(0.28f, 0.60f));

        if (eloraSr != null && eloraTr != null)
        {
            Vector3 elBase = eloraTr.position;
            Vector3 aeBase = playerTr != null ? playerTr.position : elBase;
            Vector3 elPullTarget = elBase + new Vector3(0f, 0.88f, 0f);
            Vector3 aeReachTarget = Vector3.Lerp(aeBase, elBase, 0.45f);
            Vector3 reachScale = new Vector3(0.80f, 0.80f, 1f);
            Vector3 pullScale = new Vector3(0.78f, 0.78f, 1f);
            float t = 0f;
            float nextSpark = 0.05f;
            while (t < 0.95f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.95f);
                float ease = u * u;
                if (eloraTr != null)
                {
                    float sway = Mathf.Sin(t * 28f) * (1f - u) * 0.06f;
                    eloraTr.position = Vector3.Lerp(elBase, elPullTarget, ease) + new Vector3(sway, 0f, 0f);
                    eloraTr.localScale = pullScale * Mathf.Lerp(1f, 0.84f, ease);
                    if (eloraVortexFrames != null && eloraVortexFrames.Length > 0)
                        eloraSr.sprite = eloraVortexFrames[Mathf.Min(eloraVortexFrames.Length - 1, (int)(u * eloraVortexFrames.Length))];
                }
                if (playerTr != null)
                {
                    playerTr.position = Vector3.Lerp(aeBase, aeReachTarget, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.5f)));
                    playerTr.localScale = reachScale;
                    if (playerSr != null && aetherReachFrames != null && aetherReachFrames.Length > 0)
                        playerSr.sprite = aetherReachFrames[Mathf.FloorToInt(t * 5.0f) % aetherReachFrames.Length];
                }
                Color c = eloraSr.color;
                c.a = 1f - ease;
                eloraSr.color = c;
                if (t >= nextSpark && eloraTr != null)
                {
                    nextSpark = t + 0.14f;
                    SpawnFloatingWorldText(eloraTr.position + new Vector3(Random.Range(-0.2f, 0.2f), 0.25f, 0f), "+", new Color(0.84f, 0.68f, 1.0f, 1f), 3.6f, 0.55f, 0.65f, null);
                }
                yield return null;
            }
            eloraSr.gameObject.SetActive(false);
        }
        ClearActorEmotes();
        isCutsceneChoreoMoving = false;
        cutsceneCamFocus = null;

        yield return FadeScreenRoutine(0f, 1f, 0.9f);

        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Orang-orang berjuang agar dunia tidak berakhir. Lucu ya... aku justru baru lahir setelah segalanya berakhir.",
                "Stage1/aether_pixel_portrait",
                "Sepuluh Tahun Kemudian",
                new Color(0.86f, 0.88f, 0.94f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Ruang tahta dan halaman istana tempat kita tertawa dulu kini tinggal reruntuhan dan bayangan. Tapi selama aku masih hidup... aku akan menjemput kembali gema yang tertinggal.",
                "Stage1/aether_pixel_portrait",
                "Sepuluh Tahun Kemudian",
                new Color(0.86f, 0.88f, 0.94f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        });

        if (titleCardRoot != null)
        {
            titleCardRoot.SetActive(true);
            float tt = 0f;
            while (tt < 0.85f)
            {
                tt += Time.deltaTime;
                float a = Mathf.Clamp01(tt / 0.85f);
                txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, a);
                txtTitleSub.color  = new Color(0.88f, 0.76f, 0.48f, a);
                yield return null;
            }
            yield return new WaitForSeconds(1.8f);
            tt = 0f;
            while (tt < 0.6f)
            {
                tt += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(tt / 0.6f);
                txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, a);
                txtTitleSub.color  = new Color(0.88f, 0.76f, 0.48f, a);
                yield return null;
            }
        }

        LoadNextStage();
    }

    private void ShowActorEmote(bool isElora, Sprite emoteSpr)
    {
        if (emoteSpr == null) return;
        if (isElora)
        {
            eloraEmoteActive = true;
            if (eloraSr != null) { eloraSr.sprite = emoteSpr; eloraSr.flipX = false; }
        }
        else
        {
            aetherEmoteActive = true;
            if (playerSr != null) { playerSr.sprite = emoteSpr; playerSr.flipX = false; }
        }
    }

    private IEnumerator AnimateSimpleSpriteLoopRoutine(Transform tr, SpriteRenderer sr, Sprite[] frames, float baseScale, float fps, float floatAmp)
    {
        if (tr == null || sr == null || frames == null || frames.Length == 0) yield break;
        Vector3 origin = tr.position;
        float t = 0f;
        while (tr != null && sr != null)
        {
            t += Time.deltaTime;
            sr.sprite = frames[Mathf.FloorToInt(t * fps) % frames.Length];
            if (floatAmp > 0f)
                tr.position = origin + new Vector3(0f, Mathf.Sin(t * 3.8f) * floatAmp, 0f);
            float b = Mathf.Sin(t * 4.2f) * 0.018f;
            tr.localScale = new Vector3(baseScale * (1f - b * 0.6f), baseScale * (1f + b), 1f);
            yield return null;
        }
    }

    private void ClearActorEmotes()
    {
        aetherEmoteActive = false;
        eloraEmoteActive = false;
    }

    private void SetActorFacing(bool isElora, Vector2 dirVec)
    {
        if (dirVec.sqrMagnitude < 0.0001f) return;
        int d = VectorToDirIndex(dirVec);
        if (isElora)
        {
            eloraEmoteActive = false;
            eloraDir = d;
            if (eloraSr != null && eloraDirs != null)
            {
                eloraSr.sprite = eloraDirs[d][GetCalmIdleFrame(d, false)];
                eloraSr.flipX = false;
            }
        }
        else
        {
            aetherEmoteActive = false;
            lastFacing = dirVec.normalized;
            playerDir = d;
            if (playerSr != null && aetherDirs != null)
            {
                playerSr.sprite = aetherDirs[d][GetCalmIdleFrame(d, false)];
                playerSr.flipX = false;
            }
        }
    }

    private IEnumerator PlayExpressiveHopRoutine(Transform tr, Vector3 baseScale, float height, float duration)
    {
        if (tr == null) yield break;
        bool prevChoreo = isCutsceneChoreoMoving;
        isCutsceneChoreoMoving = true;
        Vector3 origin = tr.position;
        PlayOneShotClip(sfxHop, 0.24f, 1.18f);
        float t = 0f;
        while (t < duration && tr != null)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duration);
            float arc = Mathf.Sin(u * Mathf.PI);
            tr.position = origin + new Vector3(0f, arc * height, 0f);
            tr.localScale = new Vector3(
                baseScale.x * (1f - arc * 0.05f),
                baseScale.y * (1f + arc * 0.07f),
                baseScale.z);
            yield return null;
        }
        if (tr != null)
        {
            tr.position = origin;
            tr.localScale = baseScale;
        }
        isCutsceneChoreoMoving = prevChoreo;
    }

    private IEnumerator MoveActorStepRoutine(Transform tr, Vector2 target, float speed, bool isElora, Vector2 endFacing)
    {
        if (tr == null) yield break;
        Vector3 baseScale = isElora ? eloraBaseScale : playerBaseScale;
        SpriteRenderer sr = isElora ? eloraSr : playerSr;
        Sprite[][] dirs = isElora ? eloraDirs : aetherDirs;
        float ph = 0f;
        while (tr != null && Vector2.Distance(tr.position, target) > 0.08f)
        {
            Vector2 cur = tr.position;
            Vector2 delta = target - cur;
            Vector2 next = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);
            tr.position = new Vector3(next.x, next.y, 0f);
            int d = VectorToDirIndex(delta);
            if (isElora) eloraDir = d; else playerDir = d;
            ph += Time.deltaTime * 6.0f;
            if (sr != null && dirs != null)
            {
                sr.sprite = dirs[d][Mathf.FloorToInt(ph) % 4];
                sr.flipX = false;
            }
            float bob = Mathf.Abs(Mathf.Sin(ph * Mathf.PI * 0.5f)) * 0.022f;
            tr.localScale = new Vector3(baseScale.x, baseScale.y + bob, baseScale.z);
            yield return null;
        }
        if (tr != null)
        {
            tr.position = new Vector3(target.x, target.y, 0f);
            tr.localScale = baseScale;
            SetActorFacing(isElora, endFacing);
        }
    }

    private IEnumerator MoveDuoTogetherRoutine(Vector2 aeTarget, Vector2 elTarget, float speed, Vector2 endFacing)
    {
        isCutsceneChoreoMoving = true;
        Coroutine elCo = (eloraTr != null && eloraTr.gameObject.activeInHierarchy)
            ? StartCoroutine(MoveActorStepRoutine(eloraTr, elTarget, speed, true, endFacing))
            : null;
        yield return MoveActorStepRoutine(playerTr, aeTarget, speed, false, endFacing);
        if (elCo != null) yield return elCo;
        SetActorFacing(false, endFacing);
        if (eloraTr != null && eloraTr.gameObject.activeInHierarchy) SetActorFacing(true, endFacing);
        isCutsceneChoreoMoving = false;
    }

    private void FaceEachOther()
    {
        if (playerTr == null || eloraTr == null) return;
        Vector2 delta = (Vector2)(eloraTr.position - playerTr.position);
        SetActorFacing(false, delta);
        SetActorFacing(true, -delta);
    }

    private IEnumerator MoveEloraPath(Vector2[] waypoints, float speed)
    {
        if (eloraTr == null || waypoints == null || waypoints.Length == 0) yield break;
        eloraIsMoving = true;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        eloraTr.localRotation = Quaternion.identity;

        float ePhase = 0f;
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector2 target = waypoints[i];
            while (Vector2.Distance(eloraTr.position, target) > 0.10f)
            {
                Vector2 cur = eloraTr.position;
                Vector2 to = (target - cur).normalized;
                eloraTr.position = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);

                ePhase += Time.deltaTime * 6.0f;
                eloraDir = VectorToDirIndex(to);
                if (eloraSr != null && eloraDirs != null)
                {
                    eloraSr.sprite = eloraDirs[eloraDir][Mathf.FloorToInt(ePhase) % 4];
                    eloraSr.flipX = false;
                }
                float bob = Mathf.Abs(Mathf.Sin(ePhase * Mathf.PI * 0.5f)) * 0.025f;
                eloraTr.localScale = new Vector3(eloraBaseScale.x, eloraBaseScale.y + bob, 1f);
                yield return null;
            }
        }

        eloraDir = 0;
        eloraIsMoving = false;
        eloraTr.localScale = eloraBaseScale;
        eloraTr.localRotation = Quaternion.identity;
        if (eloraSr != null && eloraDirs != null)
        {
            eloraSr.sprite = eloraDirs[0][0];
            eloraSr.flipX = false;
        }
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(true);
    }

    private IEnumerator ShakeCameraRoutine(float mag, float dur)
    {
        if (mainCam == null) yield break;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            Vector3 basePos = mainCam.transform.position;
            mainCam.transform.position = basePos + new Vector3(Random.Range(-mag, mag), Random.Range(-mag, mag), 0f);
            yield return null;
        }
    }

    private IEnumerator FadeScreenRoutine(float fromA, float toA, float dur)
    {
        if (fadeOverlay == null) yield break;
        float t = 0f;
        Color c = fadeOverlay.color;
        while (t < dur)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(fromA, toA, Mathf.Clamp01(t / dur));
            fadeOverlay.color = c;
            yield return null;
        }
        c.a = toA;
        fadeOverlay.color = c;
    }

    public void SkipToStage1Prologue()
    {
        if (isCutscene && storyStep >= 8) return;
        StopAllCoroutines();
        StartCoroutine(SkipRoutine());
    }

    private IEnumerator SkipRoutine()
    {
        isCutscene = true;
        yield return FadeScreenRoutine(fadeOverlay != null ? fadeOverlay.color.a : 0f, 1f, 0.35f);
        LoadNextStage();
    }

    private void LoadNextStage()
    {
        string target = PlayerPrefs.GetString("TargetSceneName", "Stage1_Prologue");
        if (string.IsNullOrEmpty(target) || target == "Next" || target == "CharacterSelect")
            target = "Stage1_Prologue";

        PlayerPrefs.SetString("SelectedCharacterName", "Aether");
        PlayerPrefs.Save();
        SceneManager.LoadScene(target);
    }

    private Sprite CreateSolidSprite()
    {
        Sprite s = Resources.Load<Sprite>("Story/Childhood/Env/solid_white_4x4");
        if (s != null) return s;

        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private Sprite GetRadialGlowSprite()
    {
        if (radialGlowSprite != null) return radialGlowSprite;
        Sprite pre = Resources.Load<Sprite>("Story/Childhood/Env/radial_glow_48");
        if (pre != null) { radialGlowSprite = pre; return radialGlowSprite; }

        const int sz = 48;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = (x - c) / c;
            float dy = (y - c) / c;
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
        }
        tex.Apply();
        radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        return radialGlowSprite;
    }
}
