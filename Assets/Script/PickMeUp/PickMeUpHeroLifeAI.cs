using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickMeUp
{
    public partial class PickMeUpHubController
    {
        private enum HeroLifeActivity
        {
            Patrol = 0,
            Train = 1,
            Forge = 2,
            Sleep = 3,
            Eat = 4,
            Pray = 5,
            Chat = 6,
            Argue = 7,
            Duel = 8,
            HaveFun = 9,
            WalkAndTalk = 10
        }

        private class TownPropSpot
        {
            public string kind; // "dummy", "target", "rack", "table", "bench", "cot"
            public Vector2 pos;
            public Transform visualTr;
            public SpriteRenderer sr;
            public float shakeTimer;
        }

        private class TownHouseSpot
        {
            public string name;
            public string kind; // "house", "barracks", "tavern"
            public Vector2 doorPos;
            public Vector2 roofPos;
        }

        private partial class RoamingHero
        {
            public float baseScale = 1f;
            public float walkPace = 2.75f;
            public Transform visualTr;
            public SpriteRenderer shadowSr;
            public SpriteRenderer emoteSr;
            public SpriteRenderer personalPropSr;
            public GameObject bubbleGo;
            public SpriteRenderer bubbleBgSr;
            public TMP_Text bubbleTxt;

            public HeroLifeActivity activity = HeroLifeActivity.Patrol;
            public HeroLifeActivity postWalkTransition = HeroLifeActivity.Patrol;
            public float activityDuration = 6f;
            public float stateElapsed = 0f;
            public float walkElapsed = 0f;
            public float walkPauseTimer = 0f;
            public float walkGlanceCd = 3f;
            public float speechTimer = 0f;
            public float nextConvLineTimer = 0f;
            public float fxTimer = 0f;
            public float hitFlashTimer = 0f;
            public float emotePhase = 0f;
            public float bubbleAge = 0f;
            public float bubbleDuration = 2.4f;
            public float stepDustCd = 0f;
            public int convStep = 0;
            public int walkAxisDir = 0; // 0:Down, 1:Right, 2:Left, 3:Up
            public float topLocalY = 1.65f;

            public Vector2 smoothVel;
            public RoamingHero partner;
            public TownPropSpot targetProp;
            public TownHouseSpot targetHouse;
            public bool enterIndoorsOnArrival = false;
            public bool isIndoors = false;
            public bool isCurrentlySpeaking = false;
            public bool convSpeakerIsInit = true;

            public Vector2 pairAnchorPos;
            public Vector2 duelBasePos;
            public int duelRound = -1;
            public bool duelIsInitiator = false;
            public bool duelIsWinner = false;
            public bool duelResolved = false;
            public bool hasStartedAction = false;
            public bool hasBuiltInSleepBed = false;
            public float pairCooldownTimer = 0f;
            public float walkTalkSideSign = 1f;
            public Vector2 walkTalkGoal;
            public string lastSpokenLine = "";
        }

        private readonly List<TownPropSpot> lifePropSpots = new List<TownPropSpot>();
        private readonly List<TownHouseSpot> houseSpots = new List<TownHouseSpot>();
        private Transform lifePropsRoot;

        // Hybrid Master + Aether Auto-Idle & Kamera Spectate
        private float aetherIdleSeconds = 0f;
        private bool aetherInAutonomousMode = false;
        private RoamingHero spectatedHero = null;

        // Non-blocking Live Hero Inspector & Chronicle HUD
        private GameObject heroInspectorGo;
        private RoamingHero inspectedHero;
        private TMP_Text txtInspTitle, txtInspThought, txtInspNeeds, txtInspRelations, txtInspSpectateBtn;
        private Image imgInspPortrait, barEnergy, barHunger, barMood, barSocial;
        private GameObject chroniclePanelGo;
        private TMP_Text txtChronicleBody;
        private readonly List<Button> chronicleRosterBtns = new List<Button>();
        private readonly List<TMP_Text> chronicleRosterLbls = new List<TMP_Text>();
        private float inspectorRefreshTimer = 0f;
        private float lifePairScanTimer = 14.5f;
        private float worldSaveCooldown = 0f;

        // Cached pixel effects
        private Sprite[] fxSleepZ, fxAnger, fxHappy, fxFood, fxDuel, fxChat, fxHeart, fxClash;
        private Sprite fxSweat, fxShadow, fxBubbleBg, fxSlashGold, fxSmokePuff, fxTrainArrow;

        private void EnsureLifeEffectSprites()
        {
            if (fxShadow != null) return;
            fxSleepZ = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_sleep_z_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_sleep_z_1"),
                Resources.Load<Sprite>("Hub/Effects/fx_sleep_z_2")
            };
            fxAnger = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_angry_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_angry_1"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_angry_2")
            };
            fxHappy = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_happy_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_happy_1"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_happy_2")
            };
            fxFood = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_food_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_food_1")
            };
            fxDuel = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_duel_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_duel_1")
            };
            fxChat = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_chat_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_chat_1"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_chat_2")
            };
            fxHeart = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_emote_heart_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_emote_heart_1")
            };
            fxClash = new[]
            {
                Resources.Load<Sprite>("Hub/Effects/fx_duel_clash_0"),
                Resources.Load<Sprite>("Hub/Effects/fx_duel_clash_1"),
                Resources.Load<Sprite>("Hub/Effects/fx_duel_clash_2")
            };
            fxSweat      = Resources.Load<Sprite>("Hub/Effects/fx_emote_sweat_0");
            fxShadow     = Resources.Load<Sprite>("Hub/Effects/fx_ground_shadow");
            fxBubbleBg   = Resources.Load<Sprite>("Hub/Effects/fx_speech_bubble_bg");
            fxSlashGold  = Resources.Load<Sprite>("FX/fx_slash_arc_gold") ?? Resources.Load<Sprite>("FX/fx_slash_cross");
            fxSmokePuff  = Resources.Load<Sprite>("Hub/Effects/fx_smoke_puff");
            fxTrainArrow = Resources.Load<Sprite>("Hub/Effects/fx_train_arrow");
        }

        private void RebuildLifeProps()
        {
            Transform worldRoot = GameObject.Find("Townia_Root")?.transform;
            if (worldRoot == null) return;
            if (lifePropsRoot == null)
            {
                Transform existing = worldRoot.Find("Townia_LifeProps");
                if (existing != null) lifePropsRoot = existing;
                else
                {
                    var go = new GameObject("Townia_LifeProps");
                    go.transform.SetParent(worldRoot, false);
                    lifePropsRoot = go.transform;
                }
            }
            for (int i = lifePropsRoot.childCount - 1; i >= 0; i--)
                Destroy(lifePropsRoot.GetChild(i).gameObject);
            lifePropSpots.Clear();
            houseSpots.Clear();
            dynamicPropObstacles.Clear();

            var slots = PickMeUpSaveManager.Current.slots;
            IslandSlotData trainSlot = slots.Find(s => s.building == BuildingType.TrainingGround);
            IslandSlotData tavernSlot = slots.Find(s => s.building == BuildingType.Tavern);
            IslandSlotData barrackSlot = slots.Find(s => s.building == BuildingType.Barracks);

            // 1. Arena Latihan Lengkap di EastTerrace Square (Boneka + Target Panahan + Rak Senjata, aman tidak menutup NavNode/NavEdge)
            Vector2 trainCtr = trainSlot != null ? new Vector2(trainSlot.posX, trainSlot.posY) : new Vector2(28.5f, 21.5f);
            SpawnLifeProp("dummy",  "Hub/Props/prop_training_dummy", trainCtr + new Vector2(-3.2f, -1.6f), 0.72f);
            SpawnLifeProp("dummy",  "Hub/Props/prop_training_dummy", trainCtr + new Vector2( 3.2f, -2.7f), 0.72f);
            SpawnLifeProp("target", "Hub/Props/prop_archery_target", trainCtr + new Vector2( 5.0f,  1.1f), 0.72f);
            SpawnLifeProp("rack",   "Hub/Props/prop_weapon_rack",    trainCtr + new Vector2(-4.8f,  0.9f), 0.70f);

            // 2. Meja Makan Tavern + Meja Camilan Rumah Plaza (bebas jalur utama)
            Vector2 tavCtr = tavernSlot != null ? new Vector2(tavernSlot.posX, tavernSlot.posY) : new Vector2(43.8f, 17.5f);
            SpawnLifeProp("table", "Hub/Props/prop_tavern_feast", tavCtr + new Vector2(-2.9f, -2.5f), 0.70f);
            SpawnLifeProp("table", "Hub/Props/prop_tavern_table_sm", new Vector2(-17.8f, -40.2f), 0.68f);

            // 3. Bangku Taman & Halaman Barak + Dipan Camp (untuk duduk santai, baca, atau tidur siang terlihat jelas, aman dari jalur utama!)
            SpawnLifeProp("bench", "Hub/Props/prop_courtyard_bench", new Vector2(-20.2f, -13.6f), 0.70f);
            SpawnLifeProp("bench", "Hub/Props/prop_courtyard_bench", new Vector2( 25.8f, -26.5f), 0.70f);
            SpawnLifeProp("bench", "Hub/Props/prop_courtyard_bench", new Vector2(-25.5f,  19.2f), 0.70f);
            SpawnLifeProp("bench", "Hub/Props/prop_courtyard_bench", new Vector2( 34.8f,  16.2f), 0.70f);
            SpawnLifeProp("cot",   "Hub/Props/prop_camp_cot",        new Vector2( 15.8f,  28.4f), 0.68f);
            SpawnLifeProp("cot",   "Hub/Props/prop_camp_cot",        new Vector2(-27.8f,  36.8f), 0.68f);

            // 4. Daftarkan Teras / Pintu Depan Rumah Warga + Barak + Tavern agar Hero pulang ke teras rumah masing-masing secara terlihat!
            Vector2 barCtr = barrackSlot != null ? new Vector2(barrackSlot.posX, barrackSlot.posY) : new Vector2(-30.5f, 20.5f);
            Vector2[] houseAnchors = {
                new Vector2(-47.2f, -22.5f), new Vector2(-45.5f, -32.0f), new Vector2(-22.2f, -46.2f),
                new Vector2( -8.8f, -47.2f), new Vector2(  4.8f, -46.2f), new Vector2( 22.6f, -40.6f),
                new Vector2( 24.1f,  32.6f), new Vector2( 41.7f,  31.4f)
            };
            Vector2[] doorAnchors = {
                new Vector2(-42.5f, -21.8f), new Vector2(-41.2f, -31.5f), new Vector2(-22.0f, -42.4f),
                new Vector2( -8.8f, -43.2f), new Vector2(  4.8f, -42.4f), new Vector2( 17.8f, -37.0f),
                new Vector2( 24.1f,  29.2f), new Vector2( 39.2f,  27.8f)
            };
            string[] houseNames = {
                "Teras Barat Atas", "Teras Barat Bawah", "Teras Selatan I",
                "Teras Selatan II", "Teras Selatan III", "Teras Tenggara",
                "Teras Pelataran Timur", "Teras Gerbang Timur"
            };
            houseSpots.Add(new TownHouseSpot { name = "Pelataran Barak", kind = "barracks", doorPos = FindClosestWalkableOffset(barCtr + new Vector2(0f, -4.6f), 4.8f), roofPos = barCtr + new Vector2(0f, 3.6f) });
            houseSpots.Add(new TownHouseSpot { name = "Teras Tavern",    kind = "tavern",   doorPos = FindClosestWalkableOffset(tavCtr + new Vector2(-1.4f, -1.5f), 4.8f), roofPos = tavCtr + new Vector2(0f, 3.0f) });
            for (int hi = 0; hi < houseNames.Length; hi++)
            {
                Vector2 safeDoor = FindClosestWalkableOffset(doorAnchors[hi], 4.8f);
                if (IsPointWalkable(safeDoor))
                    houseSpots.Add(new TownHouseSpot { name = houseNames[hi], kind = "house", doorPos = safeDoor, roofPos = houseAnchors[hi] + new Vector2(0f, 1.4f) });
            }
        }

        private void SpawnLifeProp(string kind, string resPath, Vector2 desiredPos, float scale)
        {
            Vector2 safePos = FindClosestWalkableOffset(desiredPos, 5.5f);
            if (!IsPointWalkable(safePos)) return;

            Sprite spr = Resources.Load<Sprite>(resPath);
            if (spr == null) return;

            var root = new GameObject($"Prop_{kind}_{lifePropSpots.Count}");
            root.transform.SetParent(lifePropsRoot, false);
            root.transform.position = new Vector3(safePos.x, safePos.y, 0f);

            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            float halfH = spr.bounds.extents.y * scale;
            vis.transform.localPosition = new Vector3(0f, Mathf.Max(0.32f, halfH - (0.09f * scale)), 0f);
            vis.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = GetTowniaSortingOrder(safePos.x, safePos.y) + 2;

            // Daftarkan collider fisik properti agar hero berjalan mengelilingi meja/bangku/boneka, bukan menembusnya
            float rx = kind == "table" ? 1.15f : (kind == "cot" || kind == "bench" ? 1.00f : (kind == "rack" ? 0.92f : 0.72f));
            float ry = kind == "table" ? 0.56f : (kind == "cot" ? 0.52f : 0.44f);
            dynamicPropObstacles.Add(new BlockedEllipse { center = safePos + new Vector2(0f, 0.22f), rx = rx, ry = ry });

            lifePropSpots.Add(new TownPropSpot
            {
                kind = kind,
                pos = safePos,
                visualTr = vis.transform,
                sr = sr
            });
        }

        private Vector2 FindClosestWalkableOffset(Vector2 anchor, float maxRadius)
        {
            if (IsPointWalkable(anchor)) return anchor;
            for (float r = 0.6f; r <= maxRadius; r += 0.6f)
            {
                for (int a = 0; a < 12; a++)
                {
                    float ang = a * Mathf.PI * 2f / 12f;
                    Vector2 c = anchor + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.72f);
                    if (IsPointWalkable(c)) return c;
                }
            }
            return anchor;
        }

        private void AttachHeroLifeVisuals(RoamingHero rh, HeroInstanceData h, HeroAnimFrames anim, float sc, bool isHubHero)
        {
            EnsureLifeEffectSprites();

            rh.baseScale = sc;
            rh.walkPace = UnityEngine.Random.Range(2.45f, 3.05f);
            rh.walkGlanceCd = UnityEngine.Random.Range(2.8f, 5.5f);
            // Jaga root scale = 1 supaya TMP / Bubble tidak ikut gepeng saat animasi squash-stretch!
            rh.go.transform.localScale = Vector3.one;

            // Shadow
            var shGo = new GameObject("GroundShadow");
            shGo.transform.SetParent(rh.go.transform, false);
            shGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            shGo.transform.localScale = new Vector3(1.55f, 0.95f, 1f);
            rh.shadowSr = shGo.AddComponent<SpriteRenderer>();
            rh.shadowSr.sprite = fxShadow;
            rh.shadowSr.color = new Color(1f, 1f, 1f, 0.62f);

            // Visual Sprite child
            var visGo = new GameObject("SpriteVisual");
            visGo.transform.SetParent(rh.go.transform, false);
            visGo.transform.localScale = new Vector3(sc, sc, 1f);
            SpriteRenderer oldSr = rh.sr;
            if (oldSr != null) Destroy(oldSr);
            var sr = visGo.AddComponent<SpriteRenderer>();
            sr.sprite = anim.downWalk[0];
            rh.sr = sr;
            rh.visualTr = visGo.transform;

            float worldH = sr.sprite != null ? sr.sprite.bounds.size.y * sc : 2.1f;
            float footPad = h.templateId.StartsWith("town_") ? 0.11f : 0.05f;
            visGo.transform.localPosition = new Vector3(0f, Mathf.Max(0.45f, worldH * 0.5f - footPad), 0f);
            rh.topLocalY = Mathf.Max(1.65f, worldH - footPad * 2f + 0.08f);

            // Personal cot fallback (khusus hero yang sprite tidurnya duduk/tanpa ranjang seperti Kael!)
            rh.hasBuiltInSleepBed = (h.templateId != "spear_velkist");
            var bedGo = new GameObject("PersonalCot");
            bedGo.transform.SetParent(rh.go.transform, false);
            bedGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            bedGo.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            rh.personalPropSr = bedGo.AddComponent<SpriteRenderer>();
            rh.personalPropSr.sprite = Resources.Load<Sprite>("Hub/Props/prop_camp_cot");
            rh.personalPropSr.enabled = false;

            // Activity Tag (di atas semua hero termasuk Aether agar saat Auto-Idle terbaca!)
            Transform oldTag = rh.go.transform.Find("ActivityTag");
            if (oldTag != null) Destroy(oldTag.gameObject);
            var tagGo = new GameObject("ActivityTag");
            tagGo.transform.SetParent(rh.go.transform, false);
            tagGo.transform.localPosition = new Vector3(0f, rh.topLocalY + 0.12f, 0f);
            var stLbl = tagGo.AddComponent<TextMeshPro>();
            if (PickMeUpUIHelper.Font != null) stLbl.font = PickMeUpUIHelper.Font;
            stLbl.fontSize = 3.6f;
            stLbl.alignment = TextAlignmentOptions.Center;
            stLbl.color = h.isAether ? new Color(0.74f, 0.90f, 1f, 0.95f) : new Color(0.96f, 0.95f, 0.78f, 0.94f);
            stLbl.outlineWidth = 0.24f;
            stLbl.outlineColor = new Color(0.05f, 0.04f, 0.09f, 1f);
            stLbl.text = h.displayName;
            rh.statusTxt = stLbl;

            // Floating Emote Sprite
            var emGo = new GameObject("LifeEmote");
            emGo.transform.SetParent(rh.go.transform, false);
            emGo.transform.localPosition = new Vector3(0.55f, rh.topLocalY + 0.42f, 0f);
            emGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            rh.emoteSr = emGo.AddComponent<SpriteRenderer>();
            rh.emoteSr.enabled = false;

            // Comic In-World Speech Bubble
            var bGo = new GameObject("SpeechBubble");
            bGo.transform.SetParent(rh.go.transform, false);
            bGo.transform.localPosition = new Vector3(0f, rh.topLocalY + 0.98f, 0f);
            var bBg = bGo.AddComponent<SpriteRenderer>();
            bBg.sprite = fxBubbleBg ?? PickMeUpUIHelper.SolidSprite;
            bBg.drawMode = SpriteDrawMode.Sliced;
            bBg.size = new Vector2(3.6f, 0.95f);
            rh.bubbleBgSr = bBg;

            var btGo = new GameObject("BubbleText");
            btGo.transform.SetParent(bGo.transform, false);
            btGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var bt = btGo.AddComponent<TextMeshPro>();
            if (PickMeUpUIHelper.Font != null) bt.font = PickMeUpUIHelper.Font;
            bt.fontSize = 2.95f;
            bt.enableWordWrapping = true;
            bt.rectTransform.sizeDelta = new Vector2(3.25f, 0.85f);
            bt.alignment = TextAlignmentOptions.Center;
            bt.color = new Color(0.98f, 0.96f, 0.90f, 1f);
            bt.outlineWidth = 0.16f;
            bt.outlineColor = new Color(0.06f, 0.04f, 0.08f, 1f);
            rh.bubbleTxt = bt;
            rh.bubbleGo = bGo;
            bGo.SetActive(false);

            rh.postWalkTransition = HeroLifeActivity.Patrol;
        }

        private void ExitIndoors(RoamingHero rh)
        {
            if (rh == null || !rh.isIndoors) return;
            rh.isIndoors = false;
            if (rh.targetHouse != null && rh.go != null)
                rh.go.transform.position = new Vector3(rh.targetHouse.doorPos.x, rh.targetHouse.doorPos.y, 0f);
            rh.targetHouse = null;
            rh.enterIndoorsOnArrival = false;
            if (rh.sr != null) rh.sr.enabled = true;
            if (rh.shadowSr != null) rh.shadowSr.enabled = true;
        }

        private void OnManualAetherMoved()
        {
            aetherIdleSeconds = 0f;
            if (manualAetherHero != null) ExitIndoors(manualAetherHero);
            if (aetherInAutonomousMode && manualAetherHero != null)
            {
                aetherInAutonomousMode = false;
                BreakPairInteraction(manualAetherHero, "Ada perintah langsung dari Master!");
                manualAetherHero.activity = HeroLifeActivity.Patrol;
                manualAetherHero.postWalkTransition = HeroLifeActivity.Patrol;
                manualAetherHero.pathWaypoints.Clear();
                manualAetherHero.targetProp = null;
                manualAetherHero.targetHouse = null;
                manualAetherHero.enterIndoorsOnArrival = false;
                manualAetherHero.hasStartedAction = false;
                manualAetherHero.smoothVel = Vector2.zero;
                if (manualAetherHero.personalPropSr != null) manualAetherHero.personalPropSr.enabled = false;
                if (manualAetherHero.emoteSr != null) manualAetherHero.emoteSr.enabled = false;
                if (manualAetherHero.statusTxt != null) manualAetherHero.statusTxt.text = $"{manualAetherHero.data.displayName} [Kendali Master]";
                if (manualAetherHero.visualTr != null)
                {
                    manualAetherHero.visualTr.localScale = new Vector3(manualAetherHero.baseScale, manualAetherHero.baseScale, 1f);
                    manualAetherHero.visualTr.localRotation = Quaternion.identity;
                }
            }
        }

        private void UpdateHeroNeedsTick(RoamingHero rh, float dt)
        {
            var d = rh.data;
            switch (rh.activity)
            {
                case HeroLifeActivity.Sleep:
                    int barLv = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Barracks));
                    d.energy = Mathf.Clamp(d.energy + (7.5f + barLv * 1.1f) * dt, 0f, 100f);
                    d.fatigue = Mathf.Max(0, d.fatigue - Mathf.RoundToInt(dt * 3f));
                    d.hunger = Mathf.Clamp(d.hunger + 0.55f * dt, 0f, 100f);
                    break;
                case HeroLifeActivity.Eat:
                    d.hunger = Mathf.Clamp(d.hunger - 13.5f * dt, 0f, 100f);
                    d.energy = Mathf.Clamp(d.energy + 2.4f * dt, 0f, 100f);
                    d.mood   = Mathf.Clamp(d.mood + 4.5f * dt, 0f, 100f);
                    if (UnityEngine.Random.value < dt * 0.4f && d.fatigue > 0) d.fatigue = Mathf.Max(0, d.fatigue - 1);
                    break;
                case HeroLifeActivity.Train:
                case HeroLifeActivity.Duel:
                    d.hunger = Mathf.Clamp(d.hunger + 1.85f * dt, 0f, 100f);
                    d.energy = Mathf.Clamp(d.energy - 2.15f * dt, 0f, 100f);
                    break;
                case HeroLifeActivity.Chat:
                case HeroLifeActivity.WalkAndTalk:
                    d.social = Mathf.Clamp(d.social + 9.5f * dt, 0f, 100f);
                    d.mood   = Mathf.Clamp(d.mood + 3.4f * dt, 0f, 100f);
                    d.energy = Mathf.Clamp(d.energy - 0.35f * dt, 0f, 100f);
                    break;
                case HeroLifeActivity.Argue:
                    d.social = Mathf.Clamp(d.social + 3.0f * dt, 0f, 100f);
                    d.mood   = Mathf.Clamp(d.mood - 3.8f * dt, 0f, 100f);
                    break;
                case HeroLifeActivity.HaveFun:
                    int tavLv = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Tavern));
                    d.mood   = Mathf.Clamp(d.mood + (6.8f + tavLv * 0.8f) * dt, 0f, 100f);
                    d.social = Mathf.Clamp(d.social + 6.0f * dt, 0f, 100f);
                    d.hunger = Mathf.Clamp(d.hunger + 0.8f * dt, 0f, 100f);
                    if (UnityEngine.Random.value < dt * 0.5f && d.fatigue > 0) d.fatigue = Mathf.Max(0, d.fatigue - 1);
                    break;
                default:
                    d.hunger = Mathf.Clamp(d.hunger + 0.95f * dt, 0f, 100f);
                    d.energy = Mathf.Clamp(d.energy - 0.85f * dt, 0f, 100f);
                    d.social = Mathf.Clamp(d.social - 0.70f * dt, 0f, 100f);
                    break;
            }
        }

        private void UpdateLifeSystemGlobal(float dt)
        {
            // Goyang dummy latihan jika terkena tebasan
            for (int i = 0; i < lifePropSpots.Count; i++)
            {
                var p = lifePropSpots[i];
                if (p.shakeTimer > 0f && p.visualTr != null)
                {
                    p.shakeTimer -= dt;
                    float wob = p.shakeTimer > 0f ? Mathf.Sin(p.shakeTimer * 45f) * (p.shakeTimer * 68f) : 0f;
                    p.visualTr.localRotation = Quaternion.Euler(0f, 0f, wob);
                }
            }

            // Refresh inspector & panel kronik/warga secara live jika sedang dibuka
            inspectorRefreshTimer -= dt;
            if (inspectorRefreshTimer <= 0f)
            {
                inspectorRefreshTimer = 0.30f;
                if (heroInspectorGo != null && heroInspectorGo.activeSelf && inspectedHero != null)
                    RefreshHeroInspectorUI();
                if (chroniclePanelGo != null && chroniclePanelGo.activeSelf)
                    RefreshChroniclePanel();
            }

            // Pindai kesempatan ngobrol sambil jalan / ngobrol santai / bertengkar / duel antar hero yang bebas
            lifePairScanTimer -= dt;
            if (lifePairScanTimer <= 0f)
            {
                lifePairScanTimer = UnityEngine.Random.Range(12.0f, 18.0f);
                TrySpawnAutonomousPairEvent();
            }

            worldSaveCooldown -= dt;
            if (worldSaveCooldown <= 0f)
            {
                worldSaveCooldown = 8.0f;
                PickMeUpSaveManager.Save();
            }
        }

        private bool IsHeroFreeForPair(RoamingHero rh)
        {
            if (rh == null || rh.go == null || !rh.data.isAlive || rh.isIndoors) return false;
            if (rh == manualAetherHero && !aetherInAutonomousMode) return false;
            if (rh.partner != null || rh.pairCooldownTimer > 0f) return false;
            // Jangan membajak hero yang sedang punya tujuan aktivitas sendiri (Makan/Tidur/Latihan/Forge/Berdoa/Santai)!
            if (rh.activity != HeroLifeActivity.Patrol || rh.postWalkTransition != HeroLifeActivity.Patrol)
                return false;
            return true;
        }

        private void TrySpawnAutonomousPairEvent()
        {
            var freeList = new List<RoamingHero>();
            foreach (var rh in roamingHeroes)
                if (IsHeroFreeForPair(rh)) freeList.Add(rh);

            if (freeList.Count < 2) return;
            RoamingHero a = freeList[UnityEngine.Random.Range(0, freeList.Count)];
            freeList.Remove(a);

            // Cari partner dalam radius wajar supaya hero tidak lari menyeberangi separuh pulau hanya demi chat!
            RoamingHero b = null;
            float bestScore = -999f;
            foreach (var cand in freeList)
            {
                float d = Vector2.Distance(a.go.transform.position, cand.go.transform.position);
                if (d > 28f) continue;
                int aff = a.data.GetRelationAffinity(cand.data.uid);
                float s = (28f - d) * 0.9f + Mathf.Abs(aff) * 0.4f + UnityEngine.Random.Range(0f, 10f);
                if (s > bestScore) { bestScore = s; b = cand; }
            }
            if (b == null) return;

            int rel = a.data.GetRelationAffinity(b.data.uid);
            bool fierceInvolved = a.data.templateId == "spear_velkist" || b.data.templateId == "spear_velkist" || a.data.templateId == "scout_jenna";
            bool bothFit = a.data.energy >= 42f && b.data.energy >= 42f;

            float roll = UnityEngine.Random.value;
            if (bothFit && ((rel <= -10 && roll < 0.48f) || (fierceInvolved && roll < 0.24f)))
            {
                StartPairInteraction(a, b, UnityEngine.Random.value < 0.50f ? HeroLifeActivity.Argue : HeroLifeActivity.Duel);
            }
            else if (bothFit && UnityEngine.Random.value < 0.56f)
            {
                StartPairInteraction(a, b, HeroLifeActivity.WalkAndTalk);
            }
            else
            {
                StartPairInteraction(a, b, HeroLifeActivity.Chat);
            }
        }

        private Vector2 PickValidPairMeetingPlaza(Vector2 posA, Vector2 posB)
        {
            Vector2 mid = (posA + posB) * 0.5f;
            if (Vector2.Distance(posA, posB) < 22f && IsPointWalkable(mid))
                return mid;

            Vector2[] plazas = {
                new Vector2( -5.2f, -22.2f), // MainPlaza NE Square
                new Vector2(-11.5f, -35.8f), // MainPlaza Central
                new Vector2( 22.0f, -27.5f), // MainPlaza East Terrace
                new Vector2( 28.5f,  19.2f), // EastTerrace Training Plaza
                new Vector2( 11.5f,  21.5f), // EastTerrace West Plaza
                new Vector2(-30.5f,  15.2f), // WestLower Cathedral Plaza
                new Vector2(-32.0f,  39.0f), // WestUpper Courtyard
                new Vector2( 24.0f,  61.5f), // NorthSummit Plaza
            };
            Vector2 best = plazas[0];
            float bestD = float.MaxValue;
            foreach (var pl in plazas)
            {
                if (!IsPointWalkable(pl)) continue;
                float d = Vector2.Distance(posA, pl) + Vector2.Distance(posB, pl) * 0.55f;
                if (d < bestD) { bestD = d; best = pl; }
            }
            return best;
        }

        private void StartPairInteraction(RoamingHero a, RoamingHero b, HeroLifeActivity kind)
        {
            if (a == null || b == null || a == b) return;
            BreakPairInteraction(a, null);
            BreakPairInteraction(b, null);

            Vector2 centerDesired;
            float halfGap = kind == HeroLifeActivity.Duel ? 0.82f : 0.85f;
            if (kind == HeroLifeActivity.Duel)
            {
                var trainSlot = PickMeUpSaveManager.Current.slots.Find(s => s.building == BuildingType.TrainingGround);
                Vector2 arenaCtr = trainSlot != null ? new Vector2(trainSlot.posX, trainSlot.posY - 1.5f) : new Vector2(28.5f, 19.6f);
                float dToArena = Vector2.Distance(a.go.transform.position, arenaCtr);
                centerDesired = (dToArena < 34f && IsPointWalkable(arenaCtr)) ? arenaCtr : PickValidPairMeetingPlaza(a.go.transform.position, b.go.transform.position);
            }
            else
            {
                centerDesired = PickValidPairMeetingPlaza(a.go.transform.position, b.go.transform.position);
            }

            if (!TryFindPairStandPoints(centerDesired, halfGap, out Vector2 leftPt, out Vector2 rightPt))
            {
                if (!TryFindPairStandPoints(new Vector2(-5.8f, -22.5f), halfGap, out leftPt, out rightPt))
                    return;
            }

            ExitIndoors(a);
            ExitIndoors(b);
            a.partner = b; b.partner = a;
            a.targetProp = null; b.targetProp = null;
            a.targetHouse = null; b.targetHouse = null;
            a.enterIndoorsOnArrival = false; b.enterIndoorsOnArrival = false;
            if (a.personalPropSr != null) a.personalPropSr.enabled = false;
            if (b.personalPropSr != null) b.personalPropSr.enabled = false;

            a.postWalkTransition = kind; b.postWalkTransition = kind;
            a.activity = HeroLifeActivity.Patrol; b.activity = HeroLifeActivity.Patrol;
            a.hasStartedAction = false; b.hasStartedAction = false;
            a.walkElapsed = 0f; b.walkElapsed = 0f;
            a.waitTimer = 0f; b.waitTimer = 0f;
            a.convStep = 0; b.convStep = 0;
            a.duelRound = -1; b.duelRound = -1;
            a.duelResolved = false; b.duelResolved = false;
            a.duelIsInitiator = true; b.duelIsInitiator = false;

            // Beri titik terdekat bagi inisiator agar tidak saling menyilang saat datang berhadapan
            bool aTakesLeft = Vector2.Distance(a.go.transform.position, leftPt) <= Vector2.Distance(a.go.transform.position, rightPt);
            Vector2 posForA = aTakesLeft ? leftPt : rightPt;
            Vector2 posForB = aTakesLeft ? rightPt : leftPt;
            a.targetPos = posForA; b.targetPos = posForB;
            a.duelBasePos = posForA; b.duelBasePos = posForB;
            a.facingSign = aTakesLeft ? 1 : -1;
            b.facingSign = -a.facingSign;
            a.pairAnchorPos = (leftPt + rightPt) * 0.5f;
            b.pairAnchorPos = a.pairAnchorPos;

            BuildWaypointPath(a.go.transform.position, posForA, a.pathWaypoints);
            BuildWaypointPath(b.go.transform.position, posForB, b.pathWaypoints);

            string tagA = kind == HeroLifeActivity.Duel ? "Menantang Duel"
                        : (kind == HeroLifeActivity.Argue ? "Kesal!"
                        : (kind == HeroLifeActivity.WalkAndTalk ? "Ajak Jalan" : "Menghampiri"));
            a.data.currentThought = kind == HeroLifeActivity.Duel
                ? $"Mengajak {b.data.displayName} berduel mengasah jurus!"
                : (kind == HeroLifeActivity.Argue
                    ? $"Ada unek-unek yang mau dibahas keras dengan {b.data.displayName}!"
                    : (kind == HeroLifeActivity.WalkAndTalk
                        ? $"Mengajak {b.data.displayName} jalan santai keliling pulau sambil berbincang."
                        : $"Mau mengobrol sebentar dengan {b.data.displayName}."));
            b.data.currentThought = kind == HeroLifeActivity.Duel
                ? $"Menerima tantangan duel dari {a.data.displayName}!"
                : (kind == HeroLifeActivity.Argue
                    ? $"Bersiap adu argumen dengan {a.data.displayName}."
                    : (kind == HeroLifeActivity.WalkAndTalk
                        ? $"Berjalan beriringan dan mengobrol santai dengan {a.data.displayName}."
                        : $"Menyambut {a.data.displayName} untuk mengobrol."));

            if (a.statusTxt != null) a.statusTxt.text = $"{a.data.displayName} [{tagA}]";
            if (b.statusTxt != null) b.statusTxt.text = $"{b.data.displayName} [{tagA}]";

            if (kind == HeroLifeActivity.Duel)
                ShowSpeechBubble(a, $"Hei {b.data.displayName}, ayo adu jurus!", 2.5f);
            else if (kind == HeroLifeActivity.Argue)
                ShowSpeechBubble(a, $"{b.data.displayName}, tunggu sebentar!", 2.2f);
        }

        private bool TryFindPairStandPoints(Vector2 desiredCenter, float halfGap, out Vector2 leftPt, out Vector2 rightPt)
        {
            leftPt = Vector2.zero;
            rightPt = Vector2.zero;
            for (int tryIdx = 0; tryIdx < 24; tryIdx++)
            {
                Vector2 ctr = desiredCenter;
                if (tryIdx > 0)
                {
                    float ang = tryIdx * 0.78f;
                    float rad = 1.2f + (tryIdx / 6) * 1.4f;
                    ctr = desiredCenter + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.7f);
                }
                // Slight 3/4 diagonal stance feels natural in isometric top-down conversations
                Vector2 offset = new Vector2(halfGap, (tryIdx % 2 == 0) ? 0.16f : -0.16f);
                Vector2 l = ctr - offset;
                Vector2 r = ctr + offset;
                if (IsPointWalkable(ctr) && IsPointWalkable(l) && IsPointWalkable(r) && IsSegmentWalkable(l, r, 0.4f))
                {
                    leftPt = l; rightPt = r;
                    return true;
                }
            }
            return false;
        }

        private void BreakPairInteraction(RoamingHero rh, string bubbleMsg)
        {
            if (rh == null || rh.partner == null) return;
            var other = rh.partner;
            rh.partner = null;
            other.partner = null;
            float cd = UnityEngine.Random.Range(24f, 42f);
            rh.pairCooldownTimer = Mathf.Max(rh.pairCooldownTimer, cd);
            other.pairCooldownTimer = Mathf.Max(other.pairCooldownTimer, cd);
            rh.postWalkTransition = HeroLifeActivity.Patrol;
            other.postWalkTransition = HeroLifeActivity.Patrol;
            other.activity = HeroLifeActivity.Patrol;
            other.hasStartedAction = false;
            other.waitTimer = 0.6f;
            if (other.emoteSr != null) other.emoteSr.enabled = false;
            if (other.visualTr != null)
            {
                other.visualTr.localScale = new Vector3(other.baseScale, other.baseScale, 1f);
                other.visualTr.localRotation = Quaternion.identity;
            }
            if (other.shadowSr != null) other.shadowSr.transform.localScale = new Vector3(1.55f, 0.95f, 1f);
            if (!string.IsNullOrEmpty(bubbleMsg)) ShowSpeechBubble(other, bubbleMsg, 2.0f);
            other.data.currentThought = "Kembali berjalan di sekitar Townia.";
        }

        private void DecideNextAutonomousActivity(RoamingHero rh, int heroIdx, int seed, bool isInitialSpawn = false)
        {
            BreakPairInteraction(rh, null);
            ExitIndoors(rh);
            rh.targetProp = null;
            rh.targetHouse = null;
            rh.enterIndoorsOnArrival = false;
            rh.postWalkTransition = HeroLifeActivity.Patrol;
            rh.hasStartedAction = false;
            rh.walkElapsed = 0f;
            rh.walkPauseTimer = 0f;
            rh.stateElapsed = 0f;
            if (rh.personalPropSr != null) rh.personalPropSr.enabled = false;
            if (rh.emoteSr != null) rh.emoteSr.enabled = false;
            if (rh.visualTr != null)
            {
                rh.visualTr.localScale = new Vector3(rh.baseScale, rh.baseScale, 1f);
                rh.visualTr.localRotation = Quaternion.identity;
            }
            if (rh.shadowSr != null) rh.shadowSr.transform.localScale = new Vector3(1.55f, 0.95f, 1f);

            var d = rh.data;

            // Di awal scene: tiap hero langsung beraktivitas bebas & beragam agar tidak langsung berkumpul ngobrol!
            if (isInitialSpawn)
            {
                HeroLifeActivity[] starterActivities = {
                    HeroLifeActivity.Patrol,
                    HeroLifeActivity.Train,
                    HeroLifeActivity.Eat,
                    HeroLifeActivity.HaveFun,
                    HeroLifeActivity.Forge,
                    HeroLifeActivity.Pray,
                    HeroLifeActivity.Patrol,
                    HeroLifeActivity.HaveFun
                };
                HeroLifeActivity initPick;
                if (d.hunger >= 58f) initPick = HeroLifeActivity.Eat;
                else if (d.energy < 34f) initPick = HeroLifeActivity.Sleep;
                else if (d.mood < 62f) initPick = HeroLifeActivity.HaveFun;
                else initPick = starterActivities[Mathf.Abs(heroIdx) % starterActivities.Length];

                AssignSingleActivityDestination(rh, initPick, heroIdx, seed);
                return;
            }

            // 1. Utility Scoring bebas berdasarkan kebutuhan + kepribadian + keberagaman!
            float sleepScore  = (100f - d.energy) * 1.32f + d.fatigue * 0.80f + (d.energy < 28f ? 42f : 0f);
            float eatScore    = d.hunger * 1.30f + (d.templateId == "town_spear" || d.templateId == "shield_bram" ? 10f : 0f) + (d.hunger > 62f ? 38f : 0f);
            float funScore    = (95f - d.mood) * 1.15f + (100f - d.social) * 0.45f + (d.templateId == "shield_bram" || d.templateId == "cleric_lyse" || d.templateId == "town_scholar" ? 16f : 4f);
            float trainScore  = (d.energy > 42f ? 38f : 6f) + (d.templateId == "spear_velkist" ? 26f : (d.templateId == "aether" || d.templateId == "scout_jenna" ? 18f : 8f));
            float forgeScore  = (d.energy > 35f ? 26f : 4f) + (d.templateId == "shield_bram" || d.templateId == "town_shield" ? 14f : 0f);
            float prayScore   = (d.templateId == "cleric_lyse" || d.templateId == "town_scholar" || d.templateId == "aether" ? 28f : 14f);
            float patrolScore = 28f + UnityEngine.Random.Range(0f, 22f);

            sleepScore  += UnityEngine.Random.Range(0f, 16f);
            eatScore    += UnityEngine.Random.Range(0f, 16f);
            funScore    += UnityEngine.Random.Range(0f, 20f);
            trainScore  += UnityEngine.Random.Range(0f, 20f);
            forgeScore  += UnityEngine.Random.Range(0f, 16f);
            prayScore   += UnityEngine.Random.Range(0f, 16f);

            // Hanya pertimbangkan interaksi berpasangan kalau cooldown habis dan ada partner yang memang sedang santai patroli
            if (rh.pairCooldownTimer <= 0f && UnityEngine.Random.value < 0.18f && d.energy >= 40f)
            {
                var cands = new List<RoamingHero>();
                foreach (var o in roamingHeroes)
                    if (o != rh && IsHeroFreeForPair(o) && Vector2.Distance(rh.go.transform.position, o.go.transform.position) <= 28f)
                        cands.Add(o);
                if (cands.Count > 0)
                {
                    var p = cands[UnityEngine.Random.Range(0, cands.Count)];
                    int rel = d.GetRelationAffinity(p.data.uid);
                    if ((rel <= -14 || (d.templateId == "spear_velkist" && UnityEngine.Random.value < 0.40f)) && UnityEngine.Random.value < 0.45f)
                    {
                        StartPairInteraction(rh, p, UnityEngine.Random.value < 0.5f ? HeroLifeActivity.Argue : HeroLifeActivity.Duel);
                        return;
                    }
                    else if (d.social < 76f || UnityEngine.Random.value < 0.5f)
                    {
                        StartPairInteraction(rh, p, UnityEngine.Random.value < 0.58f ? HeroLifeActivity.WalkAndTalk : HeroLifeActivity.Chat);
                        return;
                    }
                }
            }

            HeroLifeActivity pick = HeroLifeActivity.Patrol;
            float best = patrolScore;
            if (sleepScore > best)  { best = sleepScore;  pick = HeroLifeActivity.Sleep; }
            if (eatScore > best)    { best = eatScore;    pick = HeroLifeActivity.Eat; }
            if (funScore > best)    { best = funScore;    pick = HeroLifeActivity.HaveFun; }
            if (trainScore > best)  { best = trainScore;  pick = HeroLifeActivity.Train; }
            if (forgeScore > best)  { best = forgeScore;  pick = HeroLifeActivity.Forge; }
            if (prayScore > best)   { pick = HeroLifeActivity.Pray; }

            AssignSingleActivityDestination(rh, pick, heroIdx, seed);
        }

        private void AssignSingleActivityDestination(RoamingHero rh, HeroLifeActivity pick, int heroIdx, int seed)
        {
            ExitIndoors(rh);
            rh.activity = HeroLifeActivity.Patrol; // berjalan dulu menuju lokasi aktivitas
            rh.postWalkTransition = pick;
            rh.hasStartedAction = false;
            rh.walkElapsed = 0f;
            rh.walkPauseTimer = 0f;
            rh.stateElapsed = 0f;
            rh.targetProp = null;
            rh.targetHouse = null;
            rh.enterIndoorsOnArrival = false;

            var slots = PickMeUpSaveManager.Current.slots;
            Vector2 dest = PickSafePatrolPoint(heroIdx, seed);

            switch (pick)
            {
                case HeroLifeActivity.Sleep:
                    // Pilih tempat istirahat terlihat: Dipan / Bangku / Teras Rumah & Barak (bukan menghilang di atap!)
                    var restHouses = houseSpots.FindAll(h => h.kind == "barracks" || h.kind == "house");
                    bool preferPropSpot = rh.data.templateId == "spear_velkist" || rh.data.templateId == "town_scholar" || UnityEngine.Random.value < 0.50f;
                    var napSpots = lifePropSpots.FindAll(p => p.kind == "cot" || p.kind == "bench");
                    if (preferPropSpot && napSpots.Count > 0)
                    {
                        var sp = napSpots[Mathf.Abs(seed + heroIdx) % napSpots.Count];
                        rh.targetProp = sp;
                        Vector2 seatOff = sp.kind == "cot" ? new Vector2(0f, -0.78f) : new Vector2(0f, -0.68f);
                        dest = FindClosestWalkableOffset(sp.pos + seatOff, 2.8f);
                        rh.activityKind = sp.kind == "cot" ? "Ke Dipan" : "Ke Bangku";
                        rh.idleActivityVerb = "Tidur Siang";
                        rh.data.currentThought = $"Berjalan menuju {(sp.kind == "cot" ? "dipan" : "bangku")} untuk tidur pulas.";
                    }
                    else if (restHouses.Count > 0)
                    {
                        var hSpot = restHouses[(heroIdx + Mathf.Abs(seed)) % restHouses.Count];
                        rh.targetHouse = hSpot;
                        rh.enterIndoorsOnArrival = false;
                        dest = hSpot.doorPos;
                        rh.activityKind = hSpot.kind == "barracks" ? "Ke Barak" : "Ke Teras Rumah";
                        rh.idleActivityVerb = $"Istirahat di {hSpot.name}";
                        rh.data.currentThought = $"Ngantuk... menuju {hSpot.name} untuk beristirahat.";
                    }
                    rh.activityDuration = UnityEngine.Random.Range(7.2f, 10.5f);
                    break;

                case HeroLifeActivity.Eat:
                    // Pergi makan terlihat di Meja Tavern / Meja Plaza / Teras Tavern & Rumah!
                    var tables = lifePropSpots.FindAll(p => p.kind == "table");
                    var foodHouses = houseSpots.FindAll(h => h.kind == "tavern" || h.kind == "house");
                    if (tables.Count > 0 && (foodHouses.Count == 0 || UnityEngine.Random.value < 0.65f))
                    {
                        var tbl = tables[Mathf.Abs(seed + heroIdx) % tables.Count];
                        rh.targetProp = tbl;
                        float sideX = (heroIdx % 2 == 0) ? -1.65f : 1.65f;
                        dest = FindClosestWalkableOffset(tbl.pos + new Vector2(sideX, -0.45f), 3.4f);
                        rh.activityKind = "Ke Meja Makan";
                        rh.idleActivityVerb = "Makan";
                        rh.data.currentThought = "Perut keroncongan... berjalan ke meja makan hidangan hangat.";
                    }
                    else if (foodHouses.Count > 0)
                    {
                        var fh = foodHouses[(heroIdx + Mathf.Abs(seed)) % foodHouses.Count];
                        rh.targetHouse = fh;
                        rh.enterIndoorsOnArrival = false;
                        dest = fh.doorPos;
                        rh.activityKind = fh.kind == "tavern" ? "Ke Tavern" : "Pulang Makan";
                        rh.idleActivityVerb = $"Makan di {fh.name}";
                        rh.data.currentThought = $"Lapar nih... makan hangat di {fh.name}.";
                    }
                    rh.activityDuration = UnityEngine.Random.Range(6.5f, 9.0f);
                    break;

                case HeroLifeActivity.Train:
                    // Pergi ke Arena Latihan Timur sesuai senjata hero! (Sera -> target panah; melee -> boneka / rak senjata)
                    var targets = lifePropSpots.FindAll(p => p.kind == "target");
                    var dummies = lifePropSpots.FindAll(p => p.kind == "dummy" || p.kind == "rack");
                    if (rh.data.templateId == "scout_jenna" && targets.Count > 0)
                    {
                        var tgt = targets[0];
                        rh.targetProp = tgt;
                        dest = FindClosestWalkableOffset(tgt.pos + new Vector2(-2.15f, -0.25f), 3.2f);
                    }
                    else if (dummies.Count > 0)
                    {
                        var dm = dummies[Mathf.Abs(seed + heroIdx) % dummies.Count];
                        rh.targetProp = dm;
                        dest = FindClosestWalkableOffset(dm.pos + new Vector2(-1.30f, -0.18f), 3.2f);
                    }
                    else
                    {
                        var tr = slots.Find(s => s.building == BuildingType.TrainingGround);
                        if (tr != null) dest = FindClosestWalkableOffset(new Vector2(tr.posX + UnityEngine.Random.Range(-1.8f, 1.8f), tr.posY - 2.0f), 4.0f);
                    }
                    rh.activityDuration = UnityEngine.Random.Range(6.8f, 9.6f);
                    rh.activityKind = "Ke Arena Latihan";
                    rh.idleActivityVerb = "Latihan";
                    rh.data.currentThought = "Menuju Arena Latihan Timur untuk mengasah jurus!";
                    break;

                case HeroLifeActivity.HaveFun:
                    var benches = lifePropSpots.FindAll(p => p.kind == "bench");
                    var tavFun = slots.Find(s => s.building == BuildingType.Tavern);
                    if (benches.Count > 0 && UnityEngine.Random.value < 0.50f)
                    {
                        var bn = benches[Mathf.Abs(seed + heroIdx) % benches.Count];
                        rh.targetProp = bn;
                        dest = FindClosestWalkableOffset(bn.pos + new Vector2(0f, -0.72f), 3.0f);
                    }
                    else if (tavFun != null && UnityEngine.Random.value < 0.6f)
                        dest = FindClosestWalkableOffset(new Vector2(tavFun.posX + UnityEngine.Random.Range(-2.5f, 2.0f), tavFun.posY - 2.0f), 4.0f);
                    else
                        dest = FindClosestWalkableOffset(new Vector2(-6.5f + UnityEngine.Random.Range(-4f, 4f), -22.5f + UnityEngine.Random.Range(-2.5f, 2.5f)), 4.5f);
                    rh.activityDuration = UnityEngine.Random.Range(5.5f, 8.0f);
                    rh.activityKind = "Cari Hiburan";
                    rh.idleActivityVerb = "Bersenang";
                    rh.data.currentThought = "Waktunya bersantai dan menikmati suasana Townia!";
                    break;

                case HeroLifeActivity.Forge:
                    var frg = slots.Find(s => s.building == BuildingType.Forge);
                    if (frg != null) dest = FindClosestWalkableOffset(new Vector2(frg.posX + UnityEngine.Random.Range(-1.5f, 1.5f), frg.posY - 1.5f), 4.0f);
                    rh.activityDuration = UnityEngine.Random.Range(5.0f, 7.0f);
                    rh.activityKind = "Ke Forge";
                    rh.idleActivityVerb = "Cek Senjata";
                    rh.data.currentThought = "Menuju Pandai Besi untuk merawat senjata & armor.";
                    break;

                case HeroLifeActivity.Pray:
                    var shr = slots.Find(s => s.building == BuildingType.SummonShrine);
                    if (shr != null) dest = FindClosestWalkableOffset(new Vector2(shr.posX + UnityEngine.Random.Range(-2.2f, 2.2f), shr.posY - 2.2f), 4.0f);
                    rh.activityDuration = UnityEngine.Random.Range(4.8f, 7.0f);
                    rh.activityKind = "Ke Altar";
                    rh.idleActivityVerb = "Berdoa";
                    rh.data.currentThought = "Berjalan menuju Altar Kubah untuk menenangkan pikiran.";
                    break;

                default:
                    rh.postWalkTransition = HeroLifeActivity.Patrol;
                    rh.activityDuration = UnityEngine.Random.Range(3.2f, 5.2f);
                    rh.activityKind = "Patroli";
                    rh.idleActivityVerb = "Patroli";
                    rh.data.currentThought = "Berkeliling menjaga keamanan tiap distrik Townia.";
                    break;
            }

            if (!IsPointWalkable(dest)) dest = PickSafePatrolPoint(heroIdx, seed);
            rh.targetPos = dest;
            Vector2 curP = rh.go != null ? (Vector2)rh.go.transform.position : dest;
            BuildWaypointPath(curP, dest, rh.pathWaypoints);
            if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [{rh.activityKind}]";
        }

        private void UpdateLivingHeroFrame(RoamingHero rh, int heroIdx, float dt)
        {
            UpdateLivingHeroNeedsAndTimers(rh, dt);

            Vector2 cur = rh.go.transform.position;

            // Bila masih berjalan di NavGraph menuju target (dengan smooth steering + string pulling + separation!)
            if (rh.activity == HeroLifeActivity.Patrol && (rh.pathWaypoints.Count > 0 || Vector2.Distance(cur, rh.targetPos) >= 0.42f))
            {
                if (rh.personalPropSr != null) rh.personalPropSr.enabled = false;

                // Brief natural glance pause ketika berpatroli (berhenti mantap, nol geseran!)
                if (rh.walkPauseTimer > 0f)
                {
                    rh.walkPauseTimer -= dt;
                    rh.animTime += dt;
                    rh.smoothVel = Vector2.zero;
                    rh.sr.sprite = (rh.walkAxisDir == 3 ? rh.anim.upWalk[0]
                                 : (rh.walkAxisDir == 1 || rh.walkAxisDir == 2 ? rh.anim.rightWalk[0] : rh.anim.downWalk[0])) ?? rh.anim.downWalk[0];
                    rh.sr.flipX = (rh.walkAxisDir == 2);
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    UpdateHeroSortingAndLabels(rh);
                    return;
                }

                rh.walkElapsed += dt;
                while (rh.pathWaypoints.Count > 0 && Vector2.Distance(cur, rh.pathWaypoints.Peek()) < 0.55f)
                    rh.pathWaypoints.Dequeue();

                // String-pulling: lewati waypoint perantara bila garis lurus sudah aman
                while (rh.pathWaypoints.Count >= 2)
                {
                    var en = rh.pathWaypoints.GetEnumerator();
                    en.MoveNext();
                    en.MoveNext();
                    Vector2 nextNext = en.Current;
                    if (Vector2.Distance(cur, nextNext) < 14f && IsSegmentWalkable(cur, nextNext, 0.55f))
                        rh.pathWaypoints.Dequeue();
                    else
                        break;
                }

                Vector2 nextGoal = rh.pathWaypoints.Count > 0 ? rh.pathWaypoints.Peek() : rh.targetPos;
                Vector2 diff = nextGoal - cur;
                if (diff.sqrMagnitude > 0.002f)
                {
                    Vector2 desiredDir = diff.normalized;

                    // Dorongan pemisah lembut supaya hero tidak menembus/menumpuk satu sama lain saat papasan
                    Vector2 sep = Vector2.zero;
                    for (int si = 0; si < roamingHeroes.Count; si++)
                    {
                        var o = roamingHeroes[si];
                        if (o == rh || o == null || o.go == null || o.isIndoors || o == rh.partner) continue;
                        Vector2 away = cur - (Vector2)o.go.transform.position;
                        float d = away.magnitude;
                        if (d > 0.02f && d < 1.25f)
                            sep += (away / d) * ((1.25f - d) * 0.9f);
                    }
                    Vector2 steerDir = (desiredDir + sep * 0.45f).normalized;
                    float spd = rh.postWalkTransition == HeroLifeActivity.Duel ? 3.85f
                              : (rh.postWalkTransition != HeroLifeActivity.Patrol ? Mathf.Max(3.25f, rh.walkPace) : rh.walkPace);
                    float distToTarget = Vector2.Distance(cur, rh.targetPos);
                    if (rh.pathWaypoints.Count == 0 && distToTarget <= 0.22f)
                    {
                        rh.smoothVel = Vector2.zero;
                        rh.go.transform.position = new Vector3(rh.targetPos.x, rh.targetPos.y, 0f);
                        UpdateHeroSortingAndLabels(rh);
                        return;
                    }
                    rh.smoothVel = Vector2.Lerp(rh.smoothVel, steerDir * spd, Mathf.Min(1f, dt * 18.0f));

                    Vector2 stepped = ClampWalkableMove(cur, rh.smoothVel * dt);
                    if ((stepped - cur).sqrMagnitude < 0.00004f)
                    {
                        stepped = ClampWalkableMove(cur, desiredDir * (spd * dt));
                    }
                    if ((stepped - cur).sqrMagnitude < 0.00004f || rh.walkElapsed > 36f)
                    {
                        DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                        return;
                    }
                    rh.go.transform.position = new Vector3(stepped.x, stepped.y, 0f);

                    Vector2 deltaMoved = stepped - cur;
                    float actualSpd = dt > 0.0001f ? (deltaMoved.magnitude / dt) : spd;
                    Vector2 faceVec = deltaMoved.sqrMagnitude > 0.0001f ? deltaMoved.normalized : desiredDir;
                    float animRate = Mathf.Clamp(actualSpd * 2.25f, 3.2f, 8.8f);
                    rh.animTime += dt;
                    int wf = Mathf.FloorToInt(rh.animTime * animRate) % 4;

                    // Histeresis arah agar karakter mantap menghadap Kiri/Kanan/Atas(Punggung)/Bawah
                    if (Mathf.Abs(faceVec.x) > Mathf.Abs(faceVec.y) * 1.15f && Mathf.Abs(faceVec.x) >= 0.24f)
                    {
                        rh.walkAxisDir = faceVec.x >= 0f ? 1 : 2;
                        rh.sr.sprite = rh.anim.rightWalk[wf] ?? rh.anim.downWalk[0];
                        rh.sr.flipX = (rh.walkAxisDir == 2);
                    }
                    else if (faceVec.y > 0.18f && rh.anim.upWalk != null && rh.anim.upWalk[wf] != null)
                    {
                        rh.walkAxisDir = 3;
                        rh.sr.sprite = rh.anim.upWalk[wf];
                        rh.sr.flipX = false;
                    }
                    else
                    {
                        rh.walkAxisDir = 0;
                        rh.sr.sprite = rh.anim.downWalk[wf] ?? rh.anim.downWalk[0];
                        rh.sr.flipX = false;
                    }

                    // Langkah bersih tanpa rotasi/goyang cardboard!
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);

                    rh.stepDustCd -= dt;
                    if (rh.stepDustCd <= 0f && actualSpd > 3.1f)
                    {
                        rh.stepDustCd = 0.34f;
                        SpawnStepDust(stepped);
                    }

                    // Sesekali berhenti menoleh santai saat patroli panjang
                    if (rh.postWalkTransition == HeroLifeActivity.Patrol)
                    {
                        rh.walkGlanceCd -= dt;
                        if (rh.walkGlanceCd <= 0f)
                        {
                            rh.walkGlanceCd = UnityEngine.Random.Range(4.8f, 8.5f);
                            rh.walkPauseTimer = UnityEngine.Random.Range(0.55f, 1.15f);
                        }
                    }
                }
                UpdateHeroSortingAndLabels(rh);
                return;
            }

            // Sampai tujuan: masuk ke state aktivitas sesungguhnya!
            if (rh.activity == HeroLifeActivity.Patrol && rh.postWalkTransition != HeroLifeActivity.Patrol)
            {
                if (rh.partner != null)
                {
                    float partnerDist = Vector2.Distance(rh.partner.go.transform.position, rh.partner.targetPos);
                    rh.waitTimer += dt;
                    rh.animTime += dt;
                    // Saat menunggu pasangan pakai pose berdiri rileks menghadap ramah ke arah datangnya pasangan + idle napas natural
                    float pDx = rh.partner.go.transform.position.x - cur.x;
                    Sprite waitPose = (rh.anim.talkFrames != null && rh.anim.talkFrames[1] != null) ? rh.anim.talkFrames[1]
                                    : ((rh.anim.rightWalk != null && rh.anim.rightWalk[0] != null) ? rh.anim.rightWalk[0] : rh.anim.downWalk[0]);
                    rh.sr.sprite = waitPose;
                    rh.sr.flipX = (pDx < 0f);
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    if (partnerDist > 0.65f && rh.waitTimer < 16f)
                    {
                        UpdateHeroSortingAndLabels(rh);
                        return;
                    }
                    if (partnerDist > 0.65f)
                    {
                        rh.waitTimer = 0f;
                        var oldP = rh.partner;
                        int oIdx = Mathf.Max(0, roamingHeroes.IndexOf(oldP));
                        BreakPairInteraction(rh, null);
                        DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                        if (oldP != null) DecideNextAutonomousActivity(oldP, oIdx, UnityEngine.Random.Range(10, 999));
                        return;
                    }
                    rh.waitTimer = 0f;
                    BeginSynchronizedPairActivity(rh, rh.partner, rh.postWalkTransition);
                }
                else
                {
                    BeginSingleActivityExecution(rh);
                }
            }

            // Jalankan animasi & logika aktivitas aktif
            rh.stateElapsed += dt;
            rh.animTime += dt;

            switch (rh.activity)
            {
                case HeroLifeActivity.Sleep:
                    AnimateSleeping(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.Eat:
                    AnimateEating(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.Train:
                case HeroLifeActivity.Forge:
                    AnimateTraining(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.HaveFun:
                case HeroLifeActivity.Pray:
                    AnimateHappyOrPray(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.Chat:
                case HeroLifeActivity.Argue:
                    AnimatePairTalkOrArgue(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.WalkAndTalk:
                    AnimateWalkAndTalk(rh, heroIdx, dt);
                    break;
                case HeroLifeActivity.Duel:
                    AnimatePairDuel(rh, heroIdx, dt);
                    break;
                default:
                    // Idle berdiri santai alami (frame sprite berganti pelan, nol goyangan!)
                    rh.activityDuration -= dt;
                    rh.sr.sprite = (rh.anim.talkFrames != null && rh.anim.talkFrames[1] != null && Mathf.FloorToInt(rh.animTime * 0.35f) % 3 == 1)
                        ? rh.anim.talkFrames[1]
                        : rh.anim.downWalk[0];
                    rh.sr.flipX = (rh.sr.sprite != rh.anim.downWalk[0]) && ((heroIdx + Mathf.FloorToInt(rh.animTime * 0.35f)) % 2 == 1);
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    if (rh.emoteSr != null) rh.emoteSr.enabled = false;
                    if (rh.statusTxt != null) rh.statusTxt.text = rh.data.displayName;
                    if (rh.activityDuration <= 0f)
                        DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                    break;
            }

            UpdateHeroSortingAndLabels(rh);
        }

        private void UpdateLivingHeroNeedsAndTimers(RoamingHero rh, float dt)
        {
            UpdateHeroNeedsTick(rh, dt);
            rh.emotePhase += dt;
            if (rh.pairCooldownTimer > 0f) rh.pairCooldownTimer = Mathf.Max(0f, rh.pairCooldownTimer - dt);

            if (rh.hitFlashTimer > 0f)
            {
                rh.hitFlashTimer -= dt;
                rh.sr.color = new Color(1f, 0.55f, 0.55f, 1f);
            }
            else if (rh.activity == HeroLifeActivity.Sleep)
            {
                rh.sr.color = new Color(0.88f, 0.90f, 1.0f, 1f);
            }
            else
            {
                rh.sr.color = Color.white;
            }

            if (rh.speechTimer > 0f && rh.bubbleGo != null)
            {
                rh.speechTimer -= dt;
                rh.bubbleAge += dt;
                float popIn = Mathf.Clamp01(rh.bubbleAge / 0.16f);
                float popOut = Mathf.Clamp01(rh.speechTimer / 0.18f);
                float bScale = popIn < 1f
                    ? Mathf.Lerp(0.35f, 1.08f, popIn)
                    : (popOut < 1f ? Mathf.Lerp(0.25f, 1f, popOut) : (rh.bubbleAge < 0.24f ? Mathf.Lerp(1.08f, 1f, (rh.bubbleAge - 0.16f) / 0.08f) : 1f));
                rh.bubbleGo.transform.localScale = new Vector3(bScale, bScale, 1f);

                int sortOrd = GetTowniaSortingOrder(rh.go.transform.position.x, rh.go.transform.position.y) + 60;
                if (rh.bubbleBgSr != null) rh.bubbleBgSr.sortingOrder = sortOrd;
                if (rh.bubbleTxt != null)
                {
                    var bmr = rh.bubbleTxt.GetComponent<MeshRenderer>();
                    if (bmr != null) bmr.sortingOrder = sortOrd + 2;
                }
                if (rh.speechTimer <= 0f) rh.bubbleGo.SetActive(false);
            }
        }

        private void BeginSingleActivityExecution(RoamingHero rh)
        {
            rh.activity = rh.postWalkTransition;
            rh.postWalkTransition = HeroLifeActivity.Patrol;
            rh.stateElapsed = 0f;
            rh.fxTimer = 0.25f;
            rh.hasStartedAction = true;

            if (rh.enterIndoorsOnArrival && rh.targetHouse != null &&
                (rh.activity == HeroLifeActivity.Sleep || rh.activity == HeroLifeActivity.Eat))
            {
                rh.isIndoors = true;
                rh.go.transform.position = new Vector3(rh.targetHouse.roofPos.x, rh.targetHouse.roofPos.y, 0f);
                if (rh.sr != null) rh.sr.enabled = false;
                if (rh.shadowSr != null) rh.shadowSr.enabled = false;
                if (rh.personalPropSr != null) rh.personalPropSr.enabled = false;
            }

            if (rh.activity == HeroLifeActivity.Sleep)
            {
                rh.data.currentThought = rh.targetHouse != null
                    ? $"Sedang istirahat tidur pulas di {rh.targetHouse.name}..."
                    : "Sedang tidur siang memulihkan tenaga...";
                ShowSpeechBubble(rh, "Hoaam... istirahat sebentar...", 2.1f);
            }
            else if (rh.activity == HeroLifeActivity.Eat)
            {
                rh.data.currentThought = rh.targetHouse != null
                    ? $"Menikmati santapan hangat di {rh.targetHouse.name}."
                    : "Sedang menikmati makanan di meja Tavern/Plaza.";
                ShowSpeechBubble(rh, PickFoodLine(rh.data), 2.3f);
            }
            else if (rh.activity == HeroLifeActivity.Train)
            {
                rh.data.currentThought = rh.targetProp != null && rh.targetProp.kind == "target"
                    ? "Berlatih membidik sasaran panah & belati!"
                    : "Fokus berlatih senjata di Arena Latihan Timur!";
                ShowSpeechBubble(rh, PickTrainLine(rh.data), 2.1f);
            }
            else if (rh.activity == HeroLifeActivity.HaveFun)
            {
                rh.data.currentThought = "Merasa senang & bersantai menikmati suasana Townia.";
                ShowSpeechBubble(rh, PickFunLine(rh.data), 2.3f);
            }
            else if (rh.activity == HeroLifeActivity.Forge)
            {
                rh.data.currentThought = "Memeriksa ketajaman senjata dan armor di Forge.";
                ShowSpeechBubble(rh, PickForgeLine(rh.data), 2.1f);
            }
            else if (rh.activity == HeroLifeActivity.Pray)
            {
                rh.data.currentThought = "Menenangkan diri dan membaca catatan di sekitar Altar Kubah.";
                if (UnityEngine.Random.value < 0.7f) ShowSpeechBubble(rh, PickPrayLine(rh.data), 2.2f);
            }
        }

        private void BeginSynchronizedPairActivity(RoamingHero caller, RoamingHero partner, HeroLifeActivity kind)
        {
            if (caller == null || partner == null) return;
            // Pertahankan pemilik status Initiator asli agar peran & arah duel tidak terbalik bila partner sampai lebih dulu!
            RoamingHero a = caller.duelIsInitiator ? caller : (partner.duelIsInitiator ? partner : caller);
            RoamingHero b = (a == caller) ? partner : caller;
            if (a.activity == kind && a.hasStartedAction) return;

            a.activity = kind; b.activity = kind;
            a.postWalkTransition = HeroLifeActivity.Patrol; b.postWalkTransition = HeroLifeActivity.Patrol;
            a.hasStartedAction = true; b.hasStartedAction = true;
            a.stateElapsed = 0f; b.stateElapsed = 0f;
            a.convStep = 0; b.convStep = 0;
            a.nextConvLineTimer = 0.2f; b.nextConvLineTimer = 99f;
            a.duelRound = -1; b.duelRound = -1;
            a.duelResolved = false; b.duelResolved = false;
            a.duelIsInitiator = true; b.duelIsInitiator = false;
            a.duelBasePos = a.go.transform.position;
            b.duelBasePos = b.go.transform.position;

            // Pastikan saling berhadapan menurut posisi riil di map
            float dx = b.go.transform.position.x - a.go.transform.position.x;
            if (Mathf.Abs(dx) < 0.05f) dx = 1f;
            a.facingSign = dx >= 0f ? 1 : -1;
            b.facingSign = -a.facingSign;

            if (kind == HeroLifeActivity.Chat)
            {
                a.activityDuration = 7.8f; b.activityDuration = 7.8f;
                a.data.currentThought = $"Asyik ngobrol dengan {b.data.displayName}.";
                b.data.currentThought = $"Mengobrol akrab dengan {a.data.displayName}.";
            }
            else if (kind == HeroLifeActivity.WalkAndTalk)
            {
                a.activityDuration = UnityEngine.Random.Range(12.5f, 15.5f);
                b.activityDuration = a.activityDuration;
                a.walkTalkSideSign = -1f;
                b.walkTalkSideSign = 1f;
                Vector2 curA = a.go.transform.position;
                Vector2 strollGoal = PickWalkAndTalkDestination(curA);
                a.walkTalkGoal = strollGoal;
                b.walkTalkGoal = strollGoal;
                a.targetPos = strollGoal;
                b.targetPos = strollGoal;
                BuildWaypointPath(curA, strollGoal, a.pathWaypoints);
                a.nextConvLineTimer = 0.25f;
                a.data.currentThought = $"Jalan santai berkeliling pulau sambil ngobrol dengan {b.data.displayName}.";
                b.data.currentThought = $"Menemani {a.data.displayName} jalan-jalan dan berbincang akrab.";
            }
            else if (kind == HeroLifeActivity.Argue)
            {
                a.activityDuration = 6.8f; b.activityDuration = 6.8f;
                a.data.currentThought = $"Sedang berdebat sengit dengan {b.data.displayName}!";
                b.data.currentThought = $"Kesal dengan ucapan {a.data.displayName}!";
                PickMeUpSaveManager.LogTownEvent($"{a.data.displayName} dan {b.data.displayName} sempat cekcok di Townia.");
            }
            else if (kind == HeroLifeActivity.Duel)
            {
                a.activityDuration = 8.4f; b.activityDuration = 8.4f;
                a.data.currentThought = $"Sedang berduel sengit melawan {b.data.displayName}!";
                b.data.currentThought = $"Berduel menghadapi {a.data.displayName}!";
                ShowSpeechBubble(a, "Siap?! Jangan tahan jurusmu!", 1.8f);
                ShowSpeechBubble(b, "Majulah! Aku siap menangkis!", 1.8f);
                PlaySfx(sfxHorn, 0.42f, 1.15f);
            }
        }

        private Vector2 PickWalkAndTalkDestination(Vector2 curPos)
        {
            Vector2[] scenicSpots = {
                new Vector2( -5.2f, -22.2f),
                new Vector2(-11.5f, -35.8f),
                new Vector2( 22.0f, -27.5f),
                new Vector2( 28.5f,  19.2f),
                new Vector2( 11.5f,  21.5f),
                new Vector2(-30.5f,  15.2f),
                new Vector2(-32.0f,  39.0f),
                new Vector2( 24.0f,  61.5f)
            };
            Vector2 best = scenicSpots[0];
            float bestScore = -999f;
            for (int i = 0; i < scenicSpots.Length; i++)
            {
                Vector2 pt = scenicSpots[i];
                if (!IsPointWalkable(pt)) continue;
                float d = Vector2.Distance(curPos, pt);
                if (d < 14f) continue;
                float score = (d <= 44f ? 30f : 12f) + UnityEngine.Random.Range(0f, 20f);
                if (score > bestScore) { bestScore = score; best = pt; }
            }
            return best;
        }

        private void AnimateSleeping(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.isIndoors && rh.targetHouse != null)
            {
                if (rh.sr != null) rh.sr.enabled = false;
                if (rh.shadowSr != null) rh.shadowSr.enabled = false;
                if (rh.personalPropSr != null) rh.personalPropSr.enabled = false;
                SetEmoteLoop(rh, fxSleepZ, 2.0f, new Vector3(0.35f, 1.05f + Mathf.Sin(rh.animTime * 2f) * 0.16f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Tidur @ {rh.targetHouse.name}]";
            }
            else
            {
                var sf = rh.anim.sleepFrames;
                int idx = Mathf.FloorToInt(rh.animTime * 1.1f) % sf.Length;
                rh.sr.sprite = sf[idx] ?? rh.anim.downWalk[0];
                rh.sr.flipX = false;

                if (rh.personalPropSr != null)
                {
                    bool needCot = !rh.hasBuiltInSleepBed && (rh.targetProp == null || rh.targetProp.kind != "cot");
                    rh.personalPropSr.enabled = needCot;
                    rh.personalPropSr.sortingOrder = GetTowniaSortingOrder(rh.go.transform.position.x, rh.go.transform.position.y) + 4;
                }
                ApplyVisualPose(rh, 0f, -0.02f, 1f, 1f, 0f, 1.12f);
                SetEmoteLoop(rh, fxSleepZ, 2.2f, new Vector3(0.45f, rh.topLocalY + 0.35f + Mathf.Sin(rh.animTime * 2f) * 0.14f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Tidur Zzz]";
            }

            if ((rh.stateElapsed >= rh.activityDuration && rh.data.energy >= 68f) || rh.data.energy >= 96f)
            {
                ExitIndoors(rh);
                rh.data.currentThought = "Bangun segar setelah tidur cukup!";
                ShowSpeechBubble(rh, "Huaaah... tidur yang nyenyak!", 2.0f);
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
            }
        }

        private void AnimateEating(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.isIndoors && rh.targetHouse != null)
            {
                if (rh.sr != null) rh.sr.enabled = false;
                if (rh.shadowSr != null) rh.shadowSr.enabled = false;
                SetEmoteLoop(rh, fxFood, 2.4f, new Vector3(0.28f, 1.05f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Makan @ {rh.targetHouse.name}]";
            }
            else
            {
                var ef = rh.anim.eatFrames;
                // Animasi mengunyah alami dari pergantian sprite makan (nol bangku miring/goyang!)
                float cycle = rh.animTime % 2.4f;
                bool activeBite = cycle < 1.55f;
                int idx = activeBite ? (Mathf.FloorToInt(cycle * 2.4f) % ef.Length) : 0;
                rh.sr.sprite = ef[idx] ?? rh.anim.downWalk[0];
                rh.sr.flipX = rh.targetProp != null && rh.targetProp.pos.x < rh.go.transform.position.x;

                ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1.04f);
                SetEmoteLoop(rh, fxFood, 2.4f, new Vector3(0.48f, rh.topLocalY + 0.36f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Makan]";
            }

            if (rh.stateElapsed >= rh.activityDuration || rh.data.hunger <= 8f)
            {
                ExitIndoors(rh);
                rh.data.currentThought = "Sudah kenyang! Tenaga kembali terisi.";
                ShowSpeechBubble(rh, "Nikmat sekali masakan hangatnya!", 2.0f);
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
            }
        }

        private void AnimateTraining(RoamingHero rh, int heroIdx, float dt)
        {
            int dirSign = (rh.targetProp != null && rh.targetProp.pos.x < rh.go.transform.position.x) ? -1 : 1;
            rh.sr.flipX = (dirSign < 0);
            bool isRangedTarget = rh.targetProp != null && rh.targetProp.kind == "target";

            // Ritme kombo natural bertumpu kokoh di tanah menggunakan frame serangan asli (nol geser / nol miring cardboard!)
            float cycle = rh.animTime % (isRangedTarget ? 1.85f : 2.15f);
            int af;
            if (isRangedTarget)
            {
                if (cycle < 0.45f)      af = 0;
                else if (cycle < 0.85f) af = 1;
                else if (cycle < 1.25f) af = 2;
                else                    af = 3;
            }
            else
            {
                if (cycle < 0.35f)      af = 0;
                else if (cycle < 0.68f) af = 1;
                else if (cycle < 1.05f) af = 2;
                else if (cycle < 1.42f) af = 3;
                else                    af = 0;
            }

            rh.sr.sprite = (rh.anim.atkFrames != null ? rh.anim.atkFrames[af] : null) ?? rh.anim.rightWalk[af % 4] ?? rh.anim.downWalk[0];
            ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);

            rh.fxTimer -= dt;
            if (rh.fxTimer <= 0f)
            {
                rh.fxTimer = isRangedTarget ? 1.85f : 1.08f;
                Vector2 origin = (Vector2)rh.go.transform.position + new Vector2(dirSign * 0.48f, 0.88f);
                Vector2 hitPos = (Vector2)rh.go.transform.position + new Vector2(dirSign * 0.95f, 0.8f);
                if (rh.targetProp != null)
                {
                    hitPos = rh.targetProp.pos + new Vector2(0f, 0.82f);
                    if (isRangedTarget)
                        StartCoroutine(FireTrainingShotRoutine(origin, hitPos, rh.targetProp));
                    else
                    {
                        rh.targetProp.shakeTimer = 0.28f;
                        SpawnSlashOrClashBurst(hitPos, rh.activity == HeroLifeActivity.Forge);
                    }
                }
                else
                {
                    SpawnSlashOrClashBurst(hitPos, rh.activity == HeroLifeActivity.Forge);
                }
            }

            if (rh.emoteSr != null) rh.emoteSr.enabled = false;
            if (rh.statusTxt != null) rh.statusTxt.text = rh.activity == HeroLifeActivity.Forge
                ? $"{rh.data.displayName} [Cek Senjata]"
                : (isRangedTarget ? $"{rh.data.displayName} [Bidik Target]" : $"{rh.data.displayName} [Latihan]");
            if (rh.stateElapsed >= rh.activityDuration)
            {
                if (rh.activity == HeroLifeActivity.Train)
                {
                    bool lvUp = rh.data.GrantTownExp(9);
                    SpawnFloatingWorldText((Vector2)rh.go.transform.position + Vector2.up * 1.9f,
                        lvUp ? "LEVEL UP!" : "+9 EXP",
                        lvUp ? new Color(1f, 0.90f, 0.25f, 1f) : new Color(0.55f, 0.95f, 0.72f, 1f));
                    if (lvUp)
                    {
                        PickMeUpSaveManager.LogTownEvent($"{rh.data.displayName} naik ke Lv.{rh.data.level} dari latihan mandiri!");
                        ShowSpeechBubble(rh, $"Makin kuat! (Lv.{rh.data.level})", 2.4f);
                    }
                }
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
            }
        }

        private System.Collections.IEnumerator FireTrainingShotRoutine(Vector2 from, Vector2 to, TownPropSpot targetProp)
        {
            EnsureLifeEffectSprites();
            var go = new GameObject("TrainArrow");
            go.transform.position = new Vector3(from.x, from.y, 0f);
            go.transform.localScale = fxTrainArrow != null ? new Vector3(1.15f, 1.15f, 1f) : new Vector3(0.52f, 0.14f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fxTrainArrow ?? PickMeUpUIHelper.SolidSprite;
            sr.color = fxTrainArrow != null ? Color.white : new Color(0.88f, 0.96f, 1f, 0.96f);
            sr.sortingOrder = GetTowniaSortingOrder(to.x, to.y) + 45;

            float el = 0f, dur = 0.22f;
            Vector2 prevP = from;
            while (el < dur && go != null)
            {
                el += Time.deltaTime;
                float u = Mathf.Clamp01(el / dur);
                Vector2 p = Vector2.Lerp(from, to, u) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 0.42f);
                Vector2 vel = p - prevP;
                if (vel.sqrMagnitude > 0.0001f)
                    go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                go.transform.position = new Vector3(p.x, p.y, 0f);
                prevP = p;
                yield return null;
            }
            if (targetProp != null) targetProp.shakeTimer = 0.26f;
            SpawnSlashOrClashBurst(to, false);
            if (go != null)
            {
                yield return new WaitForSeconds(0.18f);
                if (go != null) Destroy(go);
            }
        }

        private void AnimateHappyOrPray(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.activity == HeroLifeActivity.HaveFun)
            {
                bool onBench = rh.targetProp != null && rh.targetProp.kind == "bench";
                if (onBench && rh.anim.sitFrames != null && rh.anim.sitFrames.Length > 0 && rh.anim.sitFrames[0] != null)
                {
                    var stf = rh.anim.sitFrames;
                    int idx = Mathf.FloorToInt(rh.animTime * 1.15f) % stf.Length;
                    rh.sr.sprite = stf[idx] ?? stf[0];
                    rh.sr.flipX = false;
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    if (rh.data.templateId == "town_scholar" || rh.data.templateId == "cleric_lyse")
                    {
                        if (rh.emoteSr != null) rh.emoteSr.enabled = false;
                        if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Duduk Baca]";
                    }
                    else
                    {
                        SetEmoteLoop(rh, fxHappy, 2.2f, new Vector3(0.45f, rh.topLocalY + 0.42f, 0f));
                        if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Duduk Santai]";
                    }
                }
                else
                {
                    var hf = rh.anim.happyFrames;
                    float cycle = rh.animTime % 2.8f;
                    bool cheering = cycle < 1.55f;
                    int idx = cheering ? (Mathf.FloorToInt(cycle * 2.2f) % hf.Length) : 0;
                    rh.sr.sprite = hf[idx] ?? rh.anim.downWalk[0];
                    rh.sr.flipX = false;
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    SetEmoteLoop(rh, fxHappy, 2.6f, new Vector3(0.52f, rh.topLocalY + 0.45f, 0f));
                    if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Bersenang]";
                }
            }
            else
            {
                var stf = rh.anim.sitFrames;
                int idx = (stf != null && stf.Length > 0 && stf[0] != null) ? (Mathf.FloorToInt(rh.animTime * 0.95f) % stf.Length) : 0;
                rh.sr.sprite = (stf != null && stf[idx] != null) ? stf[idx] : rh.anim.downWalk[0];
                rh.sr.flipX = false;
                ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                if (rh.emoteSr != null) rh.emoteSr.enabled = false;
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Berdoa]";
            }

            if (rh.stateElapsed >= rh.activityDuration)
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
        }

        private void AnimateWalkAndTalk(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.partner == null)
            {
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                return;
            }
            var other = rh.partner;
            Vector2 cur = rh.go.transform.position;
            Vector2 desiredDest;

            if (rh.duelIsInitiator)
            {
                while (rh.pathWaypoints.Count > 0 && Vector2.Distance(cur, rh.pathWaypoints.Peek()) < 0.60f)
                    rh.pathWaypoints.Dequeue();
                desiredDest = rh.pathWaypoints.Count > 0 ? rh.pathWaypoints.Peek() : rh.walkTalkGoal;
                if (rh.pathWaypoints.Count == 0 && Vector2.Distance(cur, rh.walkTalkGoal) < 0.8f)
                {
                    Vector2 nextSpot = PickWalkAndTalkDestination(cur);
                    rh.walkTalkGoal = nextSpot;
                    other.walkTalkGoal = nextSpot;
                    BuildWaypointPath(cur, nextSpot, rh.pathWaypoints);
                    desiredDest = rh.pathWaypoints.Count > 0 ? rh.pathWaypoints.Peek() : nextSpot;
                }
            }
            else
            {
                Vector2 leaderPos = other.go.transform.position;
                Vector2 leaderDir = other.smoothVel.sqrMagnitude > 0.08f
                    ? other.smoothVel.normalized
                    : ((other.pathWaypoints.Count > 0 ? other.pathWaypoints.Peek() : other.walkTalkGoal) - leaderPos).normalized;
                if (leaderDir.sqrMagnitude < 0.01f) leaderDir = Vector2.right;
                Vector2 perp = new Vector2(-leaderDir.y, leaderDir.x);
                Vector2 sideSlot = leaderPos + perp * 0.68f - leaderDir * 0.14f;
                Vector2 rearSlot = leaderPos - leaderDir * 0.72f + perp * 0.30f;
                if (Vector2.Distance(cur, leaderPos) > 4.2f && !IsSegmentWalkable(cur, leaderPos, 0.5f))
                {
                    if (rh.pathWaypoints.Count == 0 || Vector2.Distance(rh.targetPos, leaderPos) > 3.5f)
                    {
                        rh.targetPos = leaderPos;
                        BuildWaypointPath(cur, leaderPos, rh.pathWaypoints);
                    }
                    while (rh.pathWaypoints.Count > 0 && Vector2.Distance(cur, rh.pathWaypoints.Peek()) < 0.55f)
                        rh.pathWaypoints.Dequeue();
                    desiredDest = rh.pathWaypoints.Count > 0 ? rh.pathWaypoints.Peek() : leaderPos;
                }
                else
                {
                    rh.pathWaypoints.Clear();
                    desiredDest = IsPointWalkable(sideSlot) ? sideSlot : (IsPointWalkable(rearSlot) ? rearSlot : leaderPos);
                }
            }

            Vector2 diff = desiredDest - cur;
            float dist = diff.magnitude;
            float moveSpd = rh.duelIsInitiator ? 2.65f : Mathf.Clamp(dist * 2.8f, 2.2f, 3.25f);
            Vector2 movedVec = Vector2.zero;
            if (dist > 0.14f)
            {
                Vector2 step = ClampWalkableMove(cur, diff.normalized * (moveSpd * dt));
                movedVec = step - cur;
                rh.go.transform.position = new Vector3(step.x, step.y, 0f);
                rh.smoothVel = movedVec / Mathf.Max(0.001f, dt);
            }
            else
            {
                rh.smoothVel = Vector2.zero;
            }

            float actualSpd = dt > 0.0001f ? (movedVec.magnitude / dt) : 0f;
            if (actualSpd > 0.35f)
            {
                float animRate = Mathf.Clamp(actualSpd * 2.25f, 3.4f, 7.6f);
                int wf = Mathf.FloorToInt(rh.animTime * animRate) % 4;
                Vector2 fVec = movedVec.normalized;
                if (Mathf.Abs(fVec.x) > Mathf.Abs(fVec.y) * 1.12f && Mathf.Abs(fVec.x) >= 0.22f)
                {
                    rh.walkAxisDir = fVec.x >= 0f ? 1 : 2;
                    rh.sr.sprite = rh.anim.rightWalk[wf] ?? rh.anim.downWalk[0];
                    rh.sr.flipX = (rh.walkAxisDir == 2);
                }
                else if (fVec.y > 0.18f && rh.anim.upWalk != null && rh.anim.upWalk[wf] != null)
                {
                    rh.walkAxisDir = 3;
                    rh.sr.sprite = rh.anim.upWalk[wf];
                    rh.sr.flipX = false;
                }
                else
                {
                    rh.walkAxisDir = 0;
                    rh.sr.sprite = rh.anim.downWalk[wf] ?? rh.anim.downWalk[0];
                    rh.sr.flipX = false;
                }
            }
            else
            {
                float dxPartner = other.go.transform.position.x - rh.go.transform.position.x;
                rh.sr.sprite = (rh.anim.talkFrames != null && rh.anim.talkFrames[1] != null) ? rh.anim.talkFrames[1] : rh.anim.downWalk[0];
                rh.sr.flipX = (dxPartner < 0f);
            }
            ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
            SetEmoteLoop(rh, fxChat, 2.4f, new Vector3(0.32f, rh.topLocalY + 0.42f, 0f));
            if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Ngobrol Sambil Jalan]";

            if (rh.duelIsInitiator)
            {
                rh.nextConvLineTimer -= dt;
                if (rh.nextConvLineTimer <= 0f)
                {
                    rh.nextConvLineTimer = 2.4f;
                    string line = PickWalkTalkLine(rh.data, other.data, rh.convStep);
                    RoamingHero speaker = (rh.convStep % 2 == 0) ? rh : other;
                    ShowSpeechBubble(speaker, line, 2.25f);
                    rh.convStep++;
                }

                if (rh.stateElapsed >= rh.activityDuration)
                {
                    rh.data.AdjustRelation(other.data, 6);
                    other.data.AdjustRelation(rh.data, 6);
                    SetEmoteSingle(rh, fxHeart != null ? fxHeart[0] : null);
                    SetEmoteSingle(other, fxHeart != null ? fxHeart[0] : null);
                    PickMeUpSaveManager.LogTownEvent($"{rh.data.displayName} & {other.data.displayName} jalan berkeliling Townia sambil mengobrol akrab (+Relasi).");
                    int oIdx = Mathf.Max(0, roamingHeroes.IndexOf(other));
                    BreakPairInteraction(rh, null);
                    DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                    DecideNextAutonomousActivity(other, oIdx, UnityEngine.Random.Range(10, 999));
                }
            }
        }

        private void AnimatePairTalkOrArgue(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.partner == null)
            {
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                return;
            }
            float dx = rh.partner.go.transform.position.x - rh.go.transform.position.x;
            rh.facingSign = dx >= 0f ? 1 : -1;
            bool isArgue = rh.activity == HeroLifeActivity.Argue;

            // Sinkronkan siapa yang sedang aktif berbicara (dipilih dari convStep milik Initiator)
            RoamingHero initHero = rh.duelIsInitiator ? rh : rh.partner;
            bool activeTurn = rh.duelIsInitiator ? (initHero.convStep % 2 == 1) : (initHero.convStep % 2 == 0);
            if (initHero.convStep == 0) activeTurn = rh.duelIsInitiator;

            if (isArgue)
            {
                var af = rh.anim.angryFrames;
                int idx = Mathf.FloorToInt(rh.animTime * 3.2f) % af.Length;
                Sprite listenCalm = (rh.anim.talkFrames != null && rh.anim.talkFrames[1] != null) ? rh.anim.talkFrames[1] : (af[0] ?? rh.anim.downWalk[0]);
                rh.sr.sprite = (activeTurn ? (af[idx] ?? af[0]) : listenCalm) ?? rh.anim.downWalk[0];
                rh.sr.flipX = (rh.facingSign < 0);
                ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                SetEmoteLoop(rh, fxAnger, 5.2f, new Vector3(0.42f * rh.facingSign, rh.topLocalY + 0.42f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Bertengkar!]";
            }
            else
            {
                // Ngobrol BERHADAPAN natural: pergantian talkFrames[0..1] jernih tanpa goyangan cardboard!
                var tk = rh.anim.talkFrames;
                Sprite talkSpr = (tk != null && tk.Length > 0 && tk[0] != null) ? tk[0] : (rh.anim.rightWalk[0] ?? rh.anim.downWalk[0]);
                Sprite listenSpr = (tk != null && tk.Length > 1 && tk[1] != null) ? tk[1] : talkSpr;
                bool gestureSwap = activeTurn && (Mathf.Sin(rh.animTime * 2.1f) > 0.35f);
                rh.sr.sprite = activeTurn ? (gestureSwap ? listenSpr : talkSpr) : listenSpr;
                rh.sr.flipX = (rh.facingSign < 0);

                ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                SetEmoteLoop(rh, fxChat, 2.8f, new Vector3(0.36f * rh.facingSign, rh.topLocalY + 0.40f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Ngobrol]";
            }

            // Hanya Initiator mengatur pergantian balon dialog dua arah biar sinkron!
            if (rh.duelIsInitiator)
            {
                rh.nextConvLineTimer -= dt;
                if (rh.nextConvLineTimer <= 0f && rh.convStep < 4)
                {
                    rh.nextConvLineTimer = 2.0f;
                    string line = PickPairLine(rh.data, rh.partner.data, isArgue, rh.convStep);
                    RoamingHero speaker = (rh.convStep % 2 == 0) ? rh : rh.partner;
                    ShowSpeechBubble(speaker, line, 2.1f);
                    rh.convStep++;
                }

                if (rh.stateElapsed >= rh.activityDuration)
                {
                    var p = rh.partner;
                    if (isArgue)
                    {
                        rh.data.AdjustRelation(p.data, -6);
                        p.data.AdjustRelation(rh.data, -6);
                        if (UnityEngine.Random.value < 0.56f && rh.data.energy >= 35f && p.data.energy >= 35f)
                        {
                            // Eskalasi bertengkar -> langsung DUEL!
                            EscalateArgueToDuel(rh, p);
                            return;
                        }
                        ShowSpeechBubble(rh, "Hah, terserah kau saja!", 2.0f);
                        ShowSpeechBubble(p, "Jangan ganggu aku lagi!", 2.0f);
                    }
                    else
                    {
                        rh.data.AdjustRelation(p.data, 6);
                        p.data.AdjustRelation(rh.data, 6);
                        SetEmoteSingle(rh, fxHeart != null ? fxHeart[0] : null);
                        SetEmoteSingle(p, fxHeart != null ? fxHeart[0] : null);
                        PickMeUpSaveManager.LogTownEvent($"{rh.data.displayName} & {p.data.displayName} mengobrol akrab (+Relasi).");
                    }
                    int pIdx = Mathf.Max(0, roamingHeroes.IndexOf(p));
                    BreakPairInteraction(rh, null);
                    DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                    DecideNextAutonomousActivity(p, pIdx, UnityEngine.Random.Range(10, 999));
                }
            }
        }

        private void EscalateArgueToDuel(RoamingHero a, RoamingHero b)
        {
            ShowSpeechBubble(a, "Sudahlah, buktikan saja dengan senjata!", 2.2f);
            ShowSpeechBubble(b, "Oke! Siapa takut!", 2.2f);
            StartPairInteraction(a, b, HeroLifeActivity.Duel);
        }

        private void AnimatePairDuel(RoamingHero rh, int heroIdx, float dt)
        {
            if (rh.partner == null)
            {
                DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                return;
            }
            var other = rh.partner;
            float t = rh.stateElapsed;
            // Selalu hadapkan duelis ke pasangan menurut posisi X riil (mencegah duel membelakangi!)
            float baseDx = other.duelBasePos.x - rh.duelBasePos.x;
            if (Mathf.Abs(baseDx) < 0.05f) baseDx = rh.duelIsInitiator ? 1f : -1f;
            float sign = baseDx >= 0f ? 1f : -1f;
            rh.facingSign = sign >= 0f ? 1 : -1;

            if (t < 1.2f)
            {
                // Phase 1: Stance siap duel mantap di posisi (nol goyang cardboard!)
                rh.sr.sprite = rh.anim.atkFrames[0] ?? rh.anim.rightWalk[0] ?? rh.anim.downWalk[0];
                rh.sr.flipX = (sign < 0f);
                SetEmoteLoop(rh, fxDuel, 4.0f, new Vector3(0f, rh.topLocalY + 0.45f, 0f));
                ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Siap Duel!]";
            }
            else if (t < 5.6f)
            {
                // Phase 2: 3 Ronde pertarungan berframe animasi tebasan tajam tanpa efek geser-geser meluncur!
                float fightT = t - 1.2f;
                int roundIdx = Mathf.FloorToInt(fightT / 1.45f);
                float inRound = (fightT % 1.45f) / 1.45f; // 0..1

                bool attacker = (roundIdx % 2 == 0) == rh.duelIsInitiator;
                int af;
                float lungeOffset = 0f;

                if (attacker)
                {
                    if (inRound < 0.25f)      af = 0;
                    else if (inRound < 0.50f) { af = 1; lungeOffset = 0.14f; }
                    else if (inRound < 0.78f) { af = 2; lungeOffset = 0.18f; }
                    else                      af = 3;
                }
                else
                {
                    af = (inRound > 0.42f && inRound < 0.72f) ? 3 : 0;
                }

                rh.sr.sprite = (rh.anim.atkFrames != null ? rh.anim.atkFrames[af] : null) ?? rh.anim.rightWalk[af % 4] ?? rh.anim.downWalk[0];
                rh.sr.flipX = (sign < 0f);
                ApplyVisualPose(rh, sign * lungeOffset, 0f, 1f, 1f, 0f, 1f);
                SetEmoteLoop(rh, fxDuel, 6.0f, new Vector3(0f, rh.topLocalY + 0.45f, 0f));
                if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [DUEL!]";

                if (rh.duelIsInitiator && roundIdx > rh.duelRound && inRound > 0.38f)
                {
                    rh.duelRound = roundIdx;
                    Vector2 mid = ((Vector2)rh.go.transform.position + (Vector2)other.go.transform.position) * 0.5f + new Vector2(0f, 0.85f);
                    SpawnSlashOrClashBurst(mid, false);
                    SpawnStepDust((Vector2)rh.go.transform.position);
                    string[] hits = { "CLANG!", "PARRY!", "STRIKE!", "CRIT!" };
                    SpawnFloatingWorldText(mid + new Vector2(0f, 0.45f), hits[roundIdx % hits.Length], new Color(1f, 0.85f, 0.32f, 1f));
                    RoamingHero defender = attacker ? other : rh;
                    defender.hitFlashTimer = 0.16f;
                    PlaySfx(sfxClick, 0.55f, UnityEngine.Random.Range(1.25f, 1.55f));
                }
            }
            else
            {
                // Phase 3: Hasil Duel
                if (rh.duelIsInitiator && !rh.duelResolved)
                {
                    rh.duelResolved = true;
                    other.duelResolved = true;
                    float powA = rh.data.EffectiveAtk + rh.data.level * 4 + rh.data.rarity * 5 + UnityEngine.Random.Range(0f, 14f);
                    float powB = other.data.EffectiveAtk + other.data.level * 4 + other.data.rarity * 5 + UnityEngine.Random.Range(0f, 14f);
                    bool aWins = powA >= powB;
                    rh.duelIsWinner = aWins;
                    other.duelIsWinner = !aWins;

                    var win = aWins ? rh : other;
                    var los = aWins ? other : rh;
                    win.data.duelsWon++; win.data.duelsFought++;
                    los.data.duelsFought++;
                    win.data.mood = Mathf.Clamp(win.data.mood + 14f, 0f, 100f);
                    los.data.mood = Mathf.Clamp(los.data.mood - 6f, 0f, 100f);
                    bool winLv = win.data.GrantTownExp(14);
                    bool losLv = los.data.GrantTownExp(7);
                    win.data.AdjustRelation(los.data, 3);
                    los.data.AdjustRelation(win.data, 3);

                    ShowSpeechBubble(win, winLv ? $"Menang & Naik Level Lv.{win.data.level}!" : "Latihan yang bagus! Aku menang!", 2.5f);
                    ShowSpeechBubble(los, "Hosh... berikutnya takkan kukalah!", 2.4f);
                    SpawnFloatingWorldText((Vector2)win.go.transform.position + Vector2.up * 2.0f, winLv ? "MENANG! +LV UP!" : "MENANG! +14 EXP", new Color(1f, 0.88f, 0.3f, 1f));
                    SpawnFloatingWorldText((Vector2)los.go.transform.position + Vector2.up * 2.0f, losLv ? "KALAH +LV UP!" : "+7 EXP", new Color(0.68f, 0.90f, 1f, 1f));

                    PickMeUpSaveManager.LogTownEvent($"{win.data.displayName} mengalahkan {los.data.displayName} dalam duel Townia!");
                }

                if (rh.duelIsWinner)
                {
                    var hf = rh.anim.happyFrames;
                    rh.sr.sprite = hf[Mathf.FloorToInt(rh.animTime * 2.4f) % hf.Length] ?? rh.anim.downWalk[0];
                    rh.sr.flipX = false;
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    SetEmoteLoop(rh, fxHappy, 3.2f, new Vector3(0.45f, rh.topLocalY + 0.45f, 0f));
                    if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Pemenang!]";
                }
                else
                {
                    rh.sr.sprite = (rh.anim.sitFrames != null && rh.anim.sitFrames[0] != null) ? rh.anim.sitFrames[0] : rh.anim.downWalk[0];
                    rh.sr.flipX = false;
                    ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                    SetEmoteSingle(rh, fxSweat);
                    if (rh.statusTxt != null) rh.statusTxt.text = $"{rh.data.displayName} [Napas...]";
                }

                if (rh.duelIsInitiator && t >= rh.activityDuration)
                {
                    int oIdx = Mathf.Max(0, roamingHeroes.IndexOf(other));
                    BreakPairInteraction(rh, null);
                    DecideNextAutonomousActivity(rh, heroIdx, UnityEngine.Random.Range(0, 999));
                    DecideNextAutonomousActivity(other, oIdx, UnityEngine.Random.Range(10, 999));
                }
            }
        }

        private void ApplyVisualPose(RoamingHero rh, float dx, float dy, float sxMult, float syMult, float rotDeg = 0f, float shadowScaleMult = 1f)
        {
            if (rh.visualTr == null) return;
            float halfH = rh.sr.sprite != null ? rh.sr.sprite.bounds.extents.y * rh.baseScale * syMult : 1.15f;
            float footPad = (rh.data != null && rh.data.templateId.StartsWith("town_")) ? 0.11f : 0.05f;
            rh.visualTr.localPosition = new Vector3(dx, Mathf.Max(0.45f, halfH - footPad) + dy, 0f);
            rh.visualTr.localScale = new Vector3(rh.baseScale * sxMult, rh.baseScale * syMult, 1f);
            rh.visualTr.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
            if (rh.shadowSr != null)
            {
                float ss = Mathf.Clamp(shadowScaleMult, 0.72f, 1.25f);
                rh.shadowSr.transform.localScale = new Vector3(1.55f * ss, 0.95f * ss, 1f);
            }
        }

        private void ApplyVisualOffsetAndSquash(RoamingHero rh, float dx, float dy, float sxMult, float syMult)
        {
            ApplyVisualPose(rh, dx, dy, sxMult, syMult, 0f, 1f);
        }

        private void UpdateHeroSortingAndLabels(RoamingHero rh)
        {
            Vector3 p = rh.go.transform.position;
            int baseSort = GetTowniaSortingOrder(p.x, p.y) + 5;
            if (rh.sr != null) rh.sr.sortingOrder = baseSort;
            if (rh.shadowSr != null) rh.shadowSr.sortingOrder = baseSort - 2;
            if (rh.emoteSr != null) rh.emoteSr.sortingOrder = baseSort + 16;
            if (rh.statusTxt != null)
            {
                var mr = rh.statusTxt.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = baseSort + 14;
            }
        }

        private void SetEmoteLoop(RoamingHero rh, Sprite[] frames, float fps, Vector3 localPos)
        {
            if (rh.emoteSr == null || frames == null || frames.Length == 0) return;
            Sprite s = frames[Mathf.FloorToInt(rh.emotePhase * fps) % frames.Length];
            if (s == null) { rh.emoteSr.enabled = false; return; }
            rh.emoteSr.enabled = true;
            rh.emoteSr.sprite = s;
            rh.emoteSr.transform.localPosition = localPos;
        }

        private void SetEmoteSingle(RoamingHero rh, Sprite s)
        {
            if (rh.emoteSr == null) return;
            rh.emoteSr.enabled = (s != null);
            rh.emoteSr.sprite = s;
        }

        private void ShowSpeechBubble(RoamingHero rh, string msg, float duration = 2.4f)
        {
            if (rh == null || rh.bubbleGo == null || rh.bubbleTxt == null || string.IsNullOrEmpty(msg)) return;
            rh.bubbleTxt.text = msg;
            rh.speechTimer = duration;
            rh.bubbleDuration = duration;
            rh.bubbleAge = 0f;
            rh.bubbleGo.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            rh.bubbleGo.SetActive(true);
            float w = Mathf.Clamp(msg.Length * 0.11f + 0.7f, 2.2f, 4.3f);
            float h = msg.Length > 28 ? 1.05f : 0.78f;
            if (rh.bubbleBgSr != null) rh.bubbleBgSr.size = new Vector2(w, h);
            rh.bubbleTxt.rectTransform.sizeDelta = new Vector2(w - 0.35f, h - 0.14f);
        }

        private void SpawnStepDust(Vector2 footPos)
        {
            EnsureLifeEffectSprites();
            if (fxSmokePuff == null) return;
            var go = new GameObject("StepDust");
            go.transform.position = new Vector3(footPos.x, footPos.y - 0.04f, 0f);
            go.transform.localScale = new Vector3(0.42f, 0.32f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fxSmokePuff;
            sr.color = new Color(0.90f, 0.88f, 0.80f, 0.42f);
            sr.sortingOrder = GetTowniaSortingOrder(footPos.x, footPos.y) - 1;
            StartCoroutine(DriftPuffRoutine(go, sr, 0.36f, new Vector2(UnityEngine.Random.Range(-0.25f, 0.25f), 0.38f), 1.75f));
        }

        private System.Collections.IEnumerator ChimneySmokeRoutine(Vector2 origin)
        {
            EnsureLifeEffectSprites();
            if (fxSmokePuff == null) yield break;
            var go = new GameObject("ChimneySmoke");
            go.transform.position = new Vector3(origin.x + UnityEngine.Random.Range(-0.18f, 0.18f), origin.y, 0f);
            go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fxSmokePuff;
            sr.color = new Color(0.92f, 0.90f, 0.88f, 0.36f);
            sr.sortingOrder = GetTowniaSortingOrder(origin.x, origin.y) + 25;
            yield return DriftPuffRoutine(go, sr, 1.95f, new Vector2(0.55f, 1.35f), 2.35f);
        }

        private System.Collections.IEnumerator DriftPuffRoutine(GameObject go, SpriteRenderer sr, float dur, Vector2 driftVel, float growMult)
        {
            float el = 0f;
            Vector3 sc0 = go.transform.localScale;
            Color c0 = sr.color;
            while (el < dur && go != null)
            {
                el += Time.deltaTime;
                float u = Mathf.Clamp01(el / dur);
                go.transform.position += new Vector3(driftVel.x * Time.deltaTime, driftVel.y * Time.deltaTime, 0f);
                go.transform.localScale = sc0 * Mathf.Lerp(1f, growMult, u);
                sr.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - u * u));
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void SpawnSlashOrClashBurst(Vector2 pos, bool forgeSpark)
        {
            var go = new GameObject("TowniaFx");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = new Vector3(forgeSpark ? 0.85f : 1.15f, forgeSpark ? 0.85f : 1.15f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = (fxClash != null && fxClash[0] != null) ? fxClash[0] : fxSlashGold;
            sr.color = forgeSpark ? new Color(1f, 0.78f, 0.35f, 0.95f) : Color.white;
            sr.sortingOrder = GetTowniaSortingOrder(pos.x, pos.y) + 45;
            StartCoroutine(AnimateBurstRoutine(go, sr, fxClash, fxSlashGold));
        }

        private System.Collections.IEnumerator AnimateBurstRoutine(GameObject go, SpriteRenderer sr, Sprite[] frames, Sprite slashFallback)
        {
            for (int f = 0; f < 3; f++)
            {
                if (go == null) yield break;
                if (frames != null && f < frames.Length && frames[f] != null) sr.sprite = frames[f];
                else if (slashFallback != null) sr.sprite = slashFallback;
                yield return new WaitForSeconds(0.07f);
            }
            if (go != null) Destroy(go);
        }

        private void SpawnFloatingWorldText(Vector2 pos, string msg, Color col)
        {
            var go = new GameObject("TowniaPop");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            if (PickMeUpUIHelper.Font != null) tmp.font = PickMeUpUIHelper.Font;
            tmp.text = msg;
            tmp.fontSize = 3.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color(0.04f, 0.03f, 0.08f, 1f);
            var mr = tmp.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 500;
            StartCoroutine(FloatWorldPopRoutine(go, tmp));
        }

        private System.Collections.IEnumerator FloatWorldPopRoutine(GameObject go, TMP_Text tmp)
        {
            float el = 0f;
            Color c0 = tmp.color;
            while (el < 0.95f && go != null)
            {
                el += Time.deltaTime;
                go.transform.position += new Vector3(0f, 0.75f * Time.deltaTime, 0f);
                tmp.color = new Color(c0.r, c0.g, c0.b, 1f - (el / 0.95f));
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // --- Bank Kalimat Beragam & Bebas Khas Kepribadian Pick Me Up ---
        private static string PickVaried(params string[] pool)
        {
            return (pool == null || pool.Length == 0) ? "..." : pool[UnityEngine.Random.Range(0, pool.Length)];
        }

        private string PickFoodLine(HeroInstanceData h)
        {
            if (h.templateId == "shield_bram")   return PickVaried("Daging panggang ini mantap betul!", "Setelah jaga perisai, sup buntut adalah surga!", "Porsi besar lagi dong, Koki!");
            if (h.templateId == "spear_velkist") return PickVaried("Makan cepat, lalu kembali latihan!", "Protein tinggi biar tusukan tombak makin tajam.", "Tidak butuh basa-basi saat makan, habiskan!");
            if (h.templateId == "town_spear")    return PickVaried("Sup hangat ini penyelamat hidup!", "Roti gandum Townia makin enak tiap naik level!", "Wah, aromanya sampai ke lapangan timur!");
            if (h.templateId == "town_shield")   return PickVaried("Makan dulu biar kuat menahan hantaman Goblin!", "Roti panggang hangat, pas sekali dengan selai madu.", "Hmm... perut kenyang, semangat pun penuh!");
            if (h.templateId == "town_scholar")  return PickVaried("Apel segar bantu otak fokus mencatat strategi.", "Makan teratur menjaga ketajaman analisis!", "Untung sempat istirahat menyantap roti hangat.");
            if (h.templateId == "cleric_lyse")   return PickVaried("Teh herbal ini sungguh menenangkan hati...", "Mari bersyukur atas rezeki hangat hari ini.", "Sup lembutnya memulihkan tenaga dengan baik.");
            if (h.templateId == "scout_jenna")   return PickVaried("Rotinya lumayan empuk buat isi tenaga cepat.", "Ringan tapi bergizi, cocok buat pengintai.", "Jangan makan kebanyakan nanti geraku melambat!");
            return PickVaried("Roti hangat untuk isi tenaga tim!", "Kita harus makan cukup sebelum masuk ke Menara lagi.", "Masakan Tavern selalu jadi penyemangat di pulau ini.");
        }

        private string PickTrainLine(HeroInstanceData h)
        {
            if (h.templateId == "spear_velkist") return PickVaried("Seribu tusukan belum cukup!", "Satu celah kecil di Menara berarti kematian. Fokus!", "Target berikutnya: lantai lebih tinggi!");
            if (h.templateId == "scout_jenna")   return PickVaried("Kecepatan adalah nyawaku di menara.", "Bidikan lurus, langkah senyap, tebas bersih!", "Jangan sampai anak panah meleset satu inci pun.");
            if (h.templateId == "town_spear")    return PickVaried("Huff... aku tidak mau ketinggalan dari para senior!", "Jaga jarak tombak, tahan kuda-kuda!", "Master pasti melihat latihanku hari ini!");
            if (h.templateId == "shield_bram")   return PickVaried("Benturan keras sekalipun takkan tembus perisai ini!", "Latih bahu dan kuda-kuda agar garis depan aman!");
            if (h.templateId == "town_shield")   return PickVaried("Perisai di depan, mata awas ke segala arah!", "Satu langkah pun takkan kuberi jalan bagi monster!");
            return PickVaried("Fokus! Jangan sampai lengah di lantai nanti!", "Asah refleks selagi kita masih aman di Townia!", "Setiap ayunan latihan menyelamatkan nyawa di Menara.");
        }

        private string PickFunLine(HeroInstanceData h)
        {
            if (h.templateId == "shield_bram")   return PickVaried("Hahaha! Angkat gelasmu, Kawan!", "Duduk di bangku begini nikmat juga sesekali!", "Minuman dingin setelah latihan keras, mantap!");
            if (h.templateId == "cleric_lyse")   return PickVaried("Indah sekali angin sore Townia ini~", "Membaca kitab tua di bangku taman terasa damai.", "Semoga ketenangan ini bisa kita jaga selamanya.");
            if (h.templateId == "town_scholar")  return PickVaried("Bab ketiga catatan sejarah Menara menarik sekali...", "Ketenangan bangku halaman membuatku cepat menghafal.", "Hmm... struktur batu Townia memang menakjubkan.");
            if (h.templateId == "scout_jenna")   return PickVaried("Sekali-kali bersantai dan mengasah belati tak masalah.", "Pemandangan awan dari benteng ini lumayan juga.", "Nyaman juga duduk di bangku batu sore-sore.");
            if (h.templateId == "town_spear")    return PickVaried("Haha! Senangnya melihat pulau makin berkembang!", "Istirahat di bangku sebelum jaga malam asyik juga.");
            return PickVaried("Suasana pulau terasa damai sejenak.", "Menikmati hembusan angin di langit Townia.", "Senang rasanya punya waktu santai di luar Menara.");
        }

        private string PickForgeLine(HeroInstanceData h)
        {
            return PickVaried(
                "Bilas minyak baja dan cek ketajaman sisi bilah.",
                "Pandai besi Townia bekerja sangat rapi hari ini!",
                "Kalau senjata diperkuat lagi di Forge, lantai nanti makin enteng.",
                "Armor yang terawat baik adalah pembeda hidup dan mati."
            );
        }

        private string PickPrayLine(HeroInstanceData h)
        {
            if (h.templateId == "cleric_lyse")
                return PickVaried("Semoga cahaya suci melindungi langkah seluruh party...", "Doa tulus untuk rekan yang gugur dan yang masih berjuang.", "Menenangkan jiwa di hadapan Altar Summon...");
            if (h.templateId == "town_scholar")
                return PickVaried("Mencatat getaran mana kristal Altar Summon Townia.", "Pola batu Altar ini menyerupai arsip kuno Niflheimr...", "Sangat menarik... energi portalnya stabil hari ini.");
            return PickVaried("Hening sejenak menata tekad sebelum ekspedisi berikutnya.", "Semoga tidak ada satu pun rekan yang tumbang.", "Langit heksagonal di atas Townia terasa megah sekaligus misterius.");
        }

        private string PickWalkTalkLine(HeroInstanceData a, HeroInstanceData b, int step)
        {
            string speakerName = (step % 2 == 0) ? a.displayName : b.displayName;
            string listenerName = (step % 2 == 0) ? b.displayName : a.displayName;
            string[][] topics =
            {
                new[] { $"Jalan-jalan memutari plaza bikin pikiran segar ya, {listenerName}.", "Benar! Angin di dekat jembatan batu atas juga sejuk.", "Tangga batu barat baru dibangun rapi banget sekarang!", "Haha iya, enak lewat sana daripada memanjat tebing!" },
                new[] { $"Menurutmu Master sedang memantau kita dari mana, {listenerName}?", "Pasti dari puncak kubah utama... perasaanku sih begitu!", "Berarti kita tidak boleh terlihat bermalas-malasan dong.", "Santai, jalan patroli berdua kan juga menjaga pulau!" },
                new[] { "Kalau ada kayu & besi lebih, sebaiknya upgrade Forge atau Barak dulu ya?", "Forge penting untuk senjata, tapi Barak bikin tidur makin pulih.", "Tavern juga enak kalau menunya ditambah daging panggang!", "Haha, pikiranmu soal makanan cepat sekali larinya!" },
                new[] { $"Di lantai menara berikutnya kita jaga formasi rapat ya, {listenerName}.", "Tentu! Jangan sampai terpisah lagi seperti waktu itu.", "Selama kita kompak saling jaga punggung, pasti tembus!", "Sip! Habis jalan ini kita cek perlengkapan lagi." }
            };
            int topicIdx = Mathf.Abs(a.uid.GetHashCode() + b.uid.GetHashCode() + (step / 4) * 7) % topics.Length;
            return topics[topicIdx][step % 4];
        }

        private string PickPairLine(HeroInstanceData a, HeroInstanceData b, bool isArgue, int step)
        {
            if (isArgue)
            {
                if ((a.templateId == "spear_velkist" && b.templateId == "scout_jenna") ||
                    (b.templateId == "spear_velkist" && a.templateId == "scout_jenna"))
                {
                    string[] kvS = {
                        "Kau hampir memotong langkahku lagi di koridor!",
                        "Jangan salahkan aku kalau ayunan tombakmu lambat!",
                        "Berisik, si angkuh pembawa tombak!",
                        "Bicara saja terus, buktikan saja di Arena Latihan!"
                    };
                    return kvS[step % kvS.Length];
                }
                string[][] argTopics =
                {
                    new[] { $"Hei {b.displayName}, cara kerjamu terlalu ceroboh!", $"Bicara yang jelas, {a.displayName}!", "Jangan mengatur-ngatur aku di luar Menara!", "Awas saja nanti di arena latihan!" },
                    new[] { $"Kenapa kau menggeser formasi barusan, {b.displayName}?!", "Karena posisimu terbuka dari sisi kanan!", "Itu malah merusak ritme seranganku!", "Coba buktikan kalau strategimu lebih hebat!" },
                    new[] { "Siapa yang menghabiskan jatah roti panggang pagi tadi?!", "Bukan aku! Tanya saja ke tukang jaga gerbang!", "Alasanmu selalu mencurigakan!", "Sudahlah, jangan memperpanjang hal sepele!" }
                };
                int aTopic = Mathf.Abs(a.uid.GetHashCode() ^ b.uid.GetHashCode() ^ (step / 4)) % argTopics.Length;
                return argTopics[aTopic][step % 4];
            }

            if (a.templateId == "aether" || b.templateId == "aether")
            {
                string[][] aTopics =
                {
                    new[] { "Bagaimana kondisimu hari ini? Jangan memaksakan diri.", "Masih bugar kok! Senjata juga sudah kubersihkan tadi.", "Bagus. Habis ini kita pantau rekan lain di Plaza Timur.", "Siap! Selama Master memantau, pulau ini terasa aman." },
                    new[] { "Suasana benteng terasa jauh lebih hidup sejak banyak fasilitas dibangun.", "Iya, semua jadi punya kesibukan sendiri tanpa kaku.", "Kalau lelah, jangan ragu istirahat di bangku atau dipan.", "Terima kasih perhatiannya, Aether!" }
                };
                int tIdx = Mathf.Abs(a.uid.GetHashCode() + b.uid.GetHashCode()) % aTopics.Length;
                return aTopics[tIdx][step % 4];
            }

            string[][] chats =
            {
                new[] { $"Hei {b.displayName}, menurutmu lantai Menara berikutnya seperti apa?", "Kudengar jebakan batunya makin rapat, jadi harus waspada.", "Untung tim kita rutin latihan di Arena Timur!", "Setuju! Tidak bakal kubiarkan siapa pun tumbang di dalam." },
                new[] { "Sup buatan Tavern tadi hangat banget ya rasanya!", "Parah, bikin pengin nambah dua mangkuk lagi!", "Hati-hati kekenyangan sebelum jam latihan sore!", "Haha, justru makin bertenaga buat mengayun senjata!" },
                new[] { $"Pemandangan dari pelataran atas lumayan menenangkan ya, {b.displayName}.", "Benar... walau di luar benteng ini hanya kehampaan heksagon.", "Di sinilah rumah kita selama berada di Townia.", "Mari jaga tempat ini dan semua penghuninya bersama-sama." },
                new[] { "Buku catatan taktik yang dibawa Mirel tebal sekali kemarin.", "Dia mencatat setiap pola monster yang kita temui di Menara!", "Wah, bermanfaat sekali untuk meminimalkan korban.", "Betul, nanti kita minta ringkasannya di dekat Altar." }
            };
            int cIdx = Mathf.Abs(a.uid.GetHashCode() * 3 + b.uid.GetHashCode()) % chats.Length;
            return chats[cIdx][step % 4];
        }

        // --- Live HUD: Roster Bar + Non-blocking Hero Mind Inspector + Kronik ---
        private void BuildLivingTowniaWidgets(Transform canvasTr)
        {
            // Tombol Log / Kronik Townia tertambat bersih di pojok kiri atas bawah TopMasterBar
            var chrBtn = PickMeUpUIHelper.CreateButton(canvasTr, "BtnChronicle", "Kronik Pulau", Vector2.zero, new Vector2(138f, 32f),
                new Color(0.24f, 0.36f, 0.56f, 0.94f), ToggleChroniclePanel, 13f);
            var crt = chrBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(0f, 1f);
            crt.anchoredPosition = new Vector2(88f, -78f);

            // Panel Kronik & Warga Townia (kiri atas: klik nama hero untuk pantau pikiran & ikuti kamera!)
            chroniclePanelGo = PickMeUpUIHelper.CreatePanel(canvasTr, "ChroniclePanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(196f, -310f), new Vector2(364f, 420f),
                new Color(0.06f, 0.05f, 0.12f, 0.94f), true);
            PickMeUpUIHelper.CreateOutlineBorder(chroniclePanelGo, new Color(0.74f, 0.62f, 0.34f, 0.85f), new Vector2(1f, 1f));
            var cTitle = PickMeUpUIHelper.CreateText(chroniclePanelGo.transform, "CTitle",
                "Warga & Kronik Townia (Klik Hero)", 14f, new Color(1f, 0.88f, 0.45f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            cTitle.GetComponent<RectTransform>().offsetMin = new Vector2(14f, 14f);
            cTitle.GetComponent<RectTransform>().offsetMax = new Vector2(-14f, -12f);

            chronicleRosterBtns.Clear();
            chronicleRosterLbls.Clear();
            for (int ri = 0; ri < 8; ri++)
            {
                int capIdx = ri;
                var rb = PickMeUpUIHelper.CreateButton(chroniclePanelGo.transform, "ChrHero_" + ri, "",
                    new Vector2(0f, 152f - ri * 28f), new Vector2(332f, 24f),
                    new Color(0.16f, 0.18f, 0.30f, 0.95f), () => JumpToRosterHero(capIdx), 11.5f);
                var rImg = rb.GetComponent<Image>();
                var rLbl = rb.GetComponentInChildren<TMP_Text>();
                if (rLbl != null) rLbl.alignment = TextAlignmentOptions.Left;
                rb.gameObject.SetActive(false);
                chronicleRosterBtns.Add(rb);
                chronicleRosterLbls.Add(rLbl);
            }

            txtChronicleBody = PickMeUpUIHelper.CreateText(chroniclePanelGo.transform, "CBody",
                "", 11.5f, new Color(0.88f, 0.92f, 0.98f, 1f), TextAlignmentOptions.TopLeft);
            var cbRt = txtChronicleBody.GetComponent<RectTransform>();
            cbRt.offsetMin = new Vector2(14f, 12f);
            cbRt.offsetMax = new Vector2(-14f, -274f);
            chroniclePanelGo.SetActive(false);

            // Floating Live Hero Mind Inspector (kanan layar, non-blocking agar keseharian tetap terlihat!)
            heroInspectorGo = PickMeUpUIHelper.CreatePanel(canvasTr, "HeroMindInspector",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-185f, 6f), new Vector2(342f, 466f),
                new Color(0.06f, 0.05f, 0.13f, 0.94f), true);
            PickMeUpUIHelper.CreateOutlineBorder(heroInspectorGo, new Color(0.78f, 0.64f, 0.32f, 0.9f), new Vector2(1.5f, 1.5f));

            PickMeUpUIHelper.CreateButton(heroInspectorGo.transform, "BtnCloseInsp", "X",
                new Vector2(144f, 204f), new Vector2(34f, 30f), new Color(0.65f, 0.22f, 0.28f, 1f),
                CloseHeroInspector, 13f);

            var pGo = new GameObject("Portrait");
            pGo.transform.SetParent(heroInspectorGo.transform, false);
            var prt = pGo.AddComponent<RectTransform>();
            prt.anchoredPosition = new Vector2(-115f, 148f);
            prt.sizeDelta = new Vector2(72f, 84f);
            imgInspPortrait = pGo.AddComponent<Image>();
            imgInspPortrait.preserveAspect = true;

            txtInspTitle = PickMeUpUIHelper.CreateText(heroInspectorGo.transform, "InspTitle", "", 13.5f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            var trt = txtInspTitle.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(34f, 146f);
            trt.sizeDelta = new Vector2(215f, 78f);

            var thBox = PickMeUpUIHelper.CreatePanel(heroInspectorGo.transform, "ThoughtBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(310f, 52f),
                new Color(0.11f, 0.09f, 0.22f, 0.96f));
            PickMeUpUIHelper.CreateOutlineBorder(thBox, new Color(0.45f, 0.62f, 0.90f, 0.65f), new Vector2(1f, 1f));
            txtInspThought = PickMeUpUIHelper.CreateText(thBox.transform, "ThoughtTxt", "", 12f, new Color(0.86f, 0.96f, 1f, 1f), TextAlignmentOptions.Center);
            txtInspThought.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 4f);
            txtInspThought.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -4f);

            barEnergy = CreateInspBar(heroInspectorGo.transform, "Energi",  24f, new Color(0.32f, 0.80f, 0.95f, 1f));
            barHunger = CreateInspBar(heroInspectorGo.transform, "Lapar",   -2f, new Color(0.95f, 0.62f, 0.28f, 1f));
            barMood   = CreateInspBar(heroInspectorGo.transform, "Mood",   -28f, new Color(0.42f, 0.88f, 0.52f, 1f));
            barSocial = CreateInspBar(heroInspectorGo.transform, "Sosial", -54f, new Color(0.92f, 0.58f, 0.82f, 1f));

            txtInspNeeds = PickMeUpUIHelper.CreateText(heroInspectorGo.transform, "NeedsTxt", "", 12f, new Color(0.95f, 0.88f, 0.66f, 1f), TextAlignmentOptions.TopLeft);
            var nrt = txtInspNeeds.GetComponent<RectTransform>();
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
            nrt.anchoredPosition = new Vector2(0f, -84f);
            nrt.sizeDelta = new Vector2(308f, 22f);

            txtInspRelations = PickMeUpUIHelper.CreateText(heroInspectorGo.transform, "RelTxt", "", 11.8f, new Color(0.88f, 0.88f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            var rrt = txtInspRelations.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, -126f);
            rrt.sizeDelta = new Vector2(308f, 54f);

            var spBtn = PickMeUpUIHelper.CreateButton(heroInspectorGo.transform, "BtnSpectate", "Ikuti Kamera",
                new Vector2(-78f, -172f), new Vector2(146f, 32f), new Color(0.20f, 0.52f, 0.68f, 1f),
                ToggleSpectateInspected, 12.5f);
            txtInspSpectateBtn = spBtn.GetComponentInChildren<TMP_Text>();

            PickMeUpUIHelper.CreateButton(heroInspectorGo.transform, "BtnPraise", "Puji (+Mood)",
                new Vector2(78f, -172f), new Vector2(146f, 32f), new Color(0.36f, 0.66f, 0.42f, 1f),
                MasterEncourageHero, 12.5f);

            PickMeUpUIHelper.CreateButton(heroInspectorGo.transform, "BtnNudgeRest", "Suruh Istirahat",
                new Vector2(-78f, -206f), new Vector2(146f, 28f), new Color(0.52f, 0.44f, 0.25f, 1f),
                () => MasterCommandActivity(HeroLifeActivity.Sleep, "Istirahat dulu ya!"), 11.5f);

            PickMeUpUIHelper.CreateButton(heroInspectorGo.transform, "BtnNudgeTrain", "Suruh Latihan",
                new Vector2(78f, -206f), new Vector2(146f, 28f), new Color(0.76f, 0.34f, 0.32f, 1f),
                () => MasterCommandActivity(HeroLifeActivity.Train, "Waktunya latihan keras!"), 11.5f);

            heroInspectorGo.SetActive(false);
        }

        private Image CreateInspBar(Transform parent, string lbl, float y, Color fillCol)
        {
            var t = PickMeUpUIHelper.CreateText(parent, "L_" + lbl, lbl, 11.8f, new Color(0.86f, 0.88f, 0.94f, 1f), TextAlignmentOptions.Left);
            var trt = t.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(-122f, y);
            trt.sizeDelta = new Vector2(66f, 20f);

            var bg = PickMeUpUIHelper.CreatePanel(parent, "B_" + lbl, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(36f, y), new Vector2(236f, 14f), new Color(0.14f, 0.12f, 0.22f, 1f));
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
            var img = fillGo.AddComponent<Image>();
            img.sprite = PickMeUpUIHelper.SolidSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = fillCol;
            return img;
        }

        private void OpenHeroInspector(RoamingHero rh)
        {
            if (rh == null || heroInspectorGo == null) return;
            inspectedHero = rh;
            inspectorRefreshTimer = 0f;
            heroInspectorGo.SetActive(true);
            RefreshHeroInspectorUI();
        }

        private void CloseHeroInspector()
        {
            if (heroInspectorGo != null) heroInspectorGo.SetActive(false);
        }

        private void RefreshHeroInspectorUI()
        {
            if (inspectedHero == null || inspectedHero.data == null) { CloseHeroInspector(); return; }
            var h = inspectedHero.data;
            if (PickMeUpCatalog.Templates.TryGetValue(h.templateId, out HeroTemplateInfo tpl))
            {
                imgInspPortrait.sprite = Resources.Load<Sprite>(tpl.portraitRes);
                txtInspTitle.color = tpl.nameColor;
            }
            string stAct = inspectedHero.activity == HeroLifeActivity.WalkAndTalk
                ? "Ngobrol Sambil Jalan"
                : (inspectedHero.activity == HeroLifeActivity.Patrol && inspectedHero.postWalkTransition != HeroLifeActivity.Patrol
                    ? $"Menuju {inspectedHero.postWalkTransition}"
                    : inspectedHero.activity.ToString());
            txtInspTitle.text = $"{h.displayName} (Lv.{h.level} | {h.rarity}*)\n{h.role}\nSifat: {h.personalityTrait}\nAksi: {stAct}";
            txtInspThought.text = $"Pikiran: \"{h.currentThought}\"";

            if (barEnergy != null) barEnergy.fillAmount = Mathf.Clamp01(h.energy / 100f);
            if (barHunger != null) barHunger.fillAmount = Mathf.Clamp01(1f - h.hunger / 100f); // Kenyang %
            if (barMood != null)   barMood.fillAmount   = Mathf.Clamp01(h.mood / 100f);
            if (barSocial != null) barSocial.fillAmount = Mathf.Clamp01(h.social / 100f);

            txtInspNeeds.text = $"Kondisi: {h.GetConditionSummary()}  |  Duel: {h.duelsWon}/{h.duelsFought}  |  Fatigue: {h.fatigue}%";

            if (h.relations != null && h.relations.Count > 0)
            {
                var relLines = new List<string>();
                for (int i = 0; i < h.relations.Count && i < 3; i++)
                {
                    var r = h.relations[i];
                    relLines.Add($"- {r.targetName}: {HeroInstanceData.GetRelationTag(r.affinity)} ({(r.affinity >= 0 ? "+" : "")}{r.affinity})");
                }
                txtInspRelations.text = "Relasi Pulau:\n" + string.Join("\n", relLines);
            }
            else
            {
                txtInspRelations.text = "Relasi Pulau:\nBelum ada ikatan kuat. Biarkan mengobrol atau duel!";
            }

            if (txtInspSpectateBtn != null)
                txtInspSpectateBtn.text = spectatedHero == inspectedHero ? "Stop Ikuti" : "Ikuti Kamera";
        }

        private void ToggleSpectateInspected()
        {
            if (inspectedHero == null) return;
            PlaySfx(sfxClick, 0.55f, 1.05f);
            if (spectatedHero == inspectedHero)
            {
                spectatedHero = null;
                followAether = true;
            }
            else
            {
                spectatedHero = inspectedHero;
                followAether = false;
                isOverviewMode = false;
                targetOrthoSize = 9.5f;
                if (txtCameraBtn != null) txtCameraBtn.text = "Ikuti Aether";
            }
            RefreshHeroInspectorUI();
        }

        private void MasterEncourageHero()
        {
            if (inspectedHero == null) return;
            PlaySfx(sfxUpgrade, 0.6f, 1.2f);
            inspectedHero.data.mood = Mathf.Clamp(inspectedHero.data.mood + 16f, 0f, 100f);
            inspectedHero.data.currentThought = "Master memperhatikanku! Semangat naik drastis!";
            ShowSpeechBubble(inspectedHero, "Terima kasih dukungannya, Master!", 2.5f);
            SetEmoteSingle(inspectedHero, fxHeart != null ? fxHeart[0] : null);
            RefreshHeroInspectorUI();
        }

        private void MasterCommandActivity(HeroLifeActivity act, string note)
        {
            if (inspectedHero == null) return;
            PlaySfx(sfxClick, 0.6f, 1.1f);
            if (inspectedHero == manualAetherHero) aetherInAutonomousMode = true;
            int idx = Mathf.Max(0, roamingHeroes.IndexOf(inspectedHero));
            BreakPairInteraction(inspectedHero, null);
            AssignSingleActivityDestination(inspectedHero, act, idx, UnityEngine.Random.Range(0, 999));
            ShowSpeechBubble(inspectedHero, $"Baik Master! {note}", 2.3f);
            RefreshHeroInspectorUI();
        }

        private void JumpToRosterHero(int idx)
        {
            if (idx < 0 || idx >= roamingHeroes.Count) return;
            var rh = roamingHeroes[idx];
            if (rh == null || rh.go == null) return;
            PlaySfx(sfxClick, 0.55f, 1.1f);
            spectatedHero = rh;
            followAether = false;
            isOverviewMode = false;
            targetOrthoSize = 9.5f;
            if (txtCameraBtn != null) txtCameraBtn.text = "Ikuti Aether";
            OpenHeroInspector(rh);
        }

        private void ToggleChroniclePanel()
        {
            if (chroniclePanelGo == null) return;
            PlaySfx(sfxClick, 0.55f, 1.05f);
            bool next = !chroniclePanelGo.activeSelf;
            chroniclePanelGo.SetActive(next);
            if (next) RefreshChroniclePanel();
        }

        private void RefreshChroniclePanel()
        {
            for (int i = 0; i < chronicleRosterBtns.Count; i++)
            {
                if (i < roamingHeroes.Count && roamingHeroes[i] != null && roamingHeroes[i].data.isAlive)
                {
                    var rh = roamingHeroes[i];
                    chronicleRosterBtns[i].gameObject.SetActive(true);
                    string act = rh == manualAetherHero && !aetherInAutonomousMode
                        ? "Kendali Master"
                        : (rh.activity == HeroLifeActivity.WalkAndTalk
                            ? "Ngobrol Jalan"
                            : (rh.activity == HeroLifeActivity.Patrol && rh.postWalkTransition != HeroLifeActivity.Patrol
                                ? $"Menuju {rh.postWalkTransition}"
                                : rh.activity.ToString()));
                    if (chronicleRosterLbls[i] != null)
                        chronicleRosterLbls[i].text = $"  {rh.data.displayName} (Lv.{rh.data.level}) - [{act}]";
                    var img = chronicleRosterBtns[i].GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = (rh.activity == HeroLifeActivity.Duel || rh.activity == HeroLifeActivity.Argue)
                            ? new Color(0.52f, 0.22f, 0.26f, 0.96f)
                            : (rh == inspectedHero ? new Color(0.24f, 0.44f, 0.58f, 0.96f) : new Color(0.16f, 0.18f, 0.30f, 0.95f));
                    }
                }
                else
                {
                    chronicleRosterBtns[i].gameObject.SetActive(false);
                }
            }

            if (txtChronicleBody == null) return;
            var log = PickMeUpSaveManager.Current.townEventsLog;
            if (log == null || log.Count == 0)
            {
                txtChronicleBody.text = "Klik salah satu warga di atas atau langsung di pulau untuk memantau pikirannya & mengikuti kamera.";
            }
            else
            {
                var lines = new List<string>();
                for (int i = log.Count - 1; i >= Mathf.Max(0, log.Count - 5); i--)
                    lines.Add("* " + log[i]);
                txtChronicleBody.text = string.Join("\n", lines);
            }
        }
    }
}
