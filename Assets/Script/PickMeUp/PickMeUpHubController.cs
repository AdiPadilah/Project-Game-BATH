using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickMeUp
{
    public class PickMeUpHubController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            Scene s = SceneManager.GetActiveScene();
            if (s.name == "Hub_Island" && FindFirstObjectByType<PickMeUpHubController>() == null)
                new GameObject("PickMeUpHubController").AddComponent<PickMeUpHubController>();

            SceneManager.sceneLoaded += (scene, mode) =>
            {
                if (scene.name == "Hub_Island" && FindFirstObjectByType<PickMeUpHubController>() == null)
                    new GameObject("PickMeUpHubController").AddComponent<PickMeUpHubController>();
            };
        }

        private class SlotVisual
        {
            public IslandSlotData data;
            public GameObject rootGo;
            public SpriteRenderer sr;
            public SpriteRenderer highlightSr;
            public TMP_Text labelTxt;
        }

        private class RoamingHero
        {
            public HeroInstanceData data;
            public HeroAnimFrames anim;
            public GameObject go;
            public SpriteRenderer sr;
            public Vector2 targetPos;
            public float waitTimer;
            public float animTime;
            public int facingSign = 1;
        }

        private Camera mainCam;
        private AudioSource sfxSource;
        private AudioSource bgmSource;
        private AudioClip sfxClick, sfxUpgrade, sfxSummon, sfxHorn;

        private readonly List<SlotVisual> slotVisuals = new List<SlotVisual>();
        private readonly List<RoamingHero> roamingHeroes = new List<RoamingHero>();
        private readonly List<Transform> cloudMotes = new List<Transform>();

        private Canvas uiCanvas;
        private TMP_Text txtResGold, txtResSoul, txtResOre, txtResFloor, txtResClues, txtLayoutBanner;
        private GameObject modalRoot, modalContent;
        private GameObject relocateBannerGo;

        private bool isRelocating = false;
        private int relocateSourceSlotId = -1;
        private int selectedHeroIndexInModal = 0;
        private bool memorialTabActive = false;
        private string activeModalKind = "";
        private int activeSlotModalId = -1;
        private float summonAnimLockUntil = 0f;

        private void Start()
        {
            PickMeUpSaveManager.LoadOrCreate();
            SetupCameraAndAudio();
            BuildIslandWorld();
            RefreshSlotVisuals();
            RebuildRoamingHeroes();
            BuildMasterHUD();
            StartCoroutine(CheckAftermathAndIntroRoutine());
        }

        private void SetupCameraAndAudio()
        {
            mainCam = Camera.main ?? FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                mainCam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 4.65f;
            mainCam.backgroundColor = new Color(0.05f, 0.03f, 0.09f, 1f);
            mainCam.transform.position = new Vector3(0f, 0.15f, -10f);

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.28f;

            sfxClick   = Resources.Load<AudioClip>("Audio/ui_click")       ?? Resources.Load<AudioClip>("Audio/sfx_door_chime");
            sfxUpgrade = Resources.Load<AudioClip>("Audio/sfx_anvil_clang") ?? Resources.Load<AudioClip>("Audio/star_3");
            sfxSummon  = Resources.Load<AudioClip>("Audio/sfx_magic_rift")  ?? Resources.Load<AudioClip>("Audio/star_3");
            sfxHorn    = Resources.Load<AudioClip>("Audio/star_3");

            AudioClip bgm = Resources.Load<AudioClip>("Audio/bgm_town_market") ?? Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");
            if (bgm != null) { bgmSource.clip = bgm; bgmSource.Play(); }
        }

        private void PlaySfx(AudioClip clip, float vol = 0.65f, float pitch = 1f)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.pitch = pitch;
                sfxSource.PlayOneShot(clip, vol);
            }
        }

        private void BuildIslandWorld()
        {
            var worldRoot = new GameObject("HubIsland_World").transform;

            // Dasar pulau terapung (1024x576 scaled 1.55x -> 15.87 x 8.93 units)
            Sprite islSpr = Resources.Load<Sprite>("Hub/Env/hub_island_base");
            if (islSpr != null)
            {
                var bgGo = new GameObject("Island_Base");
                bgGo.transform.SetParent(worldRoot, false);
                bgGo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = islSpr;
                sr.sortingOrder = -500;
            }

            // Partikel kabut bintang pelan di sekitar awan pulau
            Sprite dotSpr = PickMeUpUIHelper.SolidSprite;
            for (int i = 0; i < 24; i++)
            {
                var mg = new GameObject("SkyMote_" + i);
                mg.transform.SetParent(worldRoot, false);
                mg.transform.position = new Vector3(UnityEngine.Random.Range(-7.8f, 7.8f), UnityEngine.Random.Range(-4.2f, 4.2f), 0f);
                float sz = UnityEngine.Random.Range(0.05f, 0.11f);
                mg.transform.localScale = new Vector3(sz, sz, 1f);
                var msr = mg.AddComponent<SpriteRenderer>();
                msr.sprite = dotSpr;
                msr.color = new Color(0.76f, 0.54f, 1f, UnityEngine.Random.Range(0.22f, 0.55f));
                msr.sortingOrder = -450;
                cloudMotes.Add(mg.transform);
            }

            // Spawn 8 slot interaktif pulau
            Sprite glowSpr = GetOrBuildGlowSprite();
            foreach (var sd in PickMeUpSaveManager.Current.slots)
            {
                var sv = new SlotVisual { data = sd };
                sv.rootGo = new GameObject($"IslandSlot_{sd.slotId}_{sd.label}");
                sv.rootGo.transform.SetParent(worldRoot, false);
                sv.rootGo.transform.position = new Vector3(sd.posX, sd.posY, 0f);

                var bGo = new GameObject("BuildingSprite");
                bGo.transform.SetParent(sv.rootGo.transform, false);
                sv.sr = bGo.AddComponent<SpriteRenderer>();

                var hGo = new GameObject("SlotHighlightRing");
                hGo.transform.SetParent(sv.rootGo.transform, false);
                hGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                hGo.transform.localScale = new Vector3(1.65f, 0.90f, 1f);
                sv.highlightSr = hGo.AddComponent<SpriteRenderer>();
                sv.highlightSr.sprite = glowSpr;
                sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, 0f);
                sv.highlightSr.sortingOrder = -210;

                var lblGo = new GameObject("Label");
                lblGo.transform.SetParent(sv.rootGo.transform, false);
                lblGo.transform.localPosition = new Vector3(0f, -0.28f, 0f);
                var tmp = lblGo.AddComponent<TextMeshPro>();
                if (PickMeUpUIHelper.Font != null) tmp.font = PickMeUpUIHelper.Font;
                tmp.fontSize = 2.65f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.96f, 0.91f, 0.74f, 0.95f);
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = new Color(0.06f, 0.04f, 0.10f, 1f);
                var mr = tmp.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 190;
                sv.labelTxt = tmp;

                slotVisuals.Add(sv);
            }
        }

        private float GetTargetScaleForBuilding(BuildingType b)
        {
            switch (b)
            {
                case BuildingType.TowerGate:      return 0.275f;
                case BuildingType.SummonShrine:   return 0.285f;
                case BuildingType.Tavern:         return 0.265f;
                case BuildingType.Forge:          return 0.235f;
                case BuildingType.Barracks:       return 0.385f;
                case BuildingType.TrainingGround: return 0.265f;
                default:                          return 0.365f;
            }
        }

        private void RefreshSlotVisuals()
        {
            foreach (var sv in slotVisuals)
            {
                var sd = sv.data;
                string path = PickMeUpCatalog.GetBuildingSpritePath(sd.building, sd.level, sd.plotLevel);
                Sprite spr = Resources.Load<Sprite>(path);
                sv.sr.sprite = spr;
                float sc = GetTargetScaleForBuilding(sd.building);
                sv.sr.transform.localScale = new Vector3(sc, sc, 1f);

                float halfH = spr != null ? spr.bounds.extents.y * sc : 0.4f;
                sv.sr.transform.localPosition = new Vector3(0f, halfH, 0f);
                sv.sr.sortingOrder = Mathf.RoundToInt(-sd.posY * 20f);

                if (sd.building == BuildingType.None)
                    sv.labelTxt.text = $"[Slot Kosong Lv.{sd.plotLevel}]";
                else
                    sv.labelTxt.text = $"{PickMeUpCatalog.GetBuildingTitle(sd.building).Split(' ')[0]} Lv.{sd.level}";

                sv.labelTxt.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            }
        }

        private void RebuildRoamingHeroes()
        {
            foreach (var r in roamingHeroes)
                if (r.go != null) Destroy(r.go);
            roamingHeroes.Clear();

            var parent = GameObject.Find("HubIsland_World")?.transform;
            int idx = 0;
            foreach (var h in PickMeUpSaveManager.Current.heroes)
            {
                if (!h.isAlive) continue;
                var anim = PickMeUpUIHelper.GetHeroAnimFrames(h.templateId);
                var go = new GameObject("IslandHero_" + h.displayName);
                if (parent != null) go.transform.SetParent(parent, false);
                Vector2 start = PickSafePatrolPoint(idx);
                go.transform.position = new Vector3(start.x, start.y, 0f);

                float sc = h.isAether ? 1.05f : (PickMeUpCatalog.Templates.TryGetValue(h.templateId, out var t) && t.usesHubSheet ? 0.42f : 1.05f);
                go.transform.localScale = new Vector3(sc, sc, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = anim.downWalk[0];

                var rh = new RoamingHero
                {
                    data = h, anim = anim, go = go, sr = sr,
                    targetPos = PickSafePatrolPoint(idx + 3),
                    waitTimer = UnityEngine.Random.Range(0.4f, 1.8f),
                    animTime = UnityEngine.Random.Range(0f, 4f)
                };
                roamingHeroes.Add(rh);
                idx++;
            }
        }

        private Vector2 PickSafePatrolPoint(int seed)
        {
            Vector2[] patrolPts =
            {
                new Vector2(-1.65f,  0.40f),
                new Vector2( 1.65f,  0.40f),
                new Vector2(-1.80f, -1.25f),
                new Vector2( 1.80f, -1.25f),
                new Vector2( 0.00f,  1.25f),
                new Vector2( 0.00f, -2.05f),
                new Vector2(-2.90f, -0.55f),
                new Vector2( 2.90f, -0.55f)
            };
            Vector2 p = patrolPts[Mathf.Abs(seed) % patrolPts.Length];
            return p + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(-0.25f, 0.25f));
        }

        private void BuildMasterHUD()
        {
            var cGo = new GameObject("MasterHub_Canvas");
            uiCanvas = cGo.AddComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 100;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Top Resource & Command Strip
            var topBar = PickMeUpUIHelper.CreatePanel(cGo.transform, "TopMasterBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), new Vector2(0f, 56f),
                new Color(0.06f, 0.04f, 0.11f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(topBar, new Color(0.76f, 0.60f, 0.28f, 0.85f), new Vector2(1f, 1f));

            txtResGold   = MakeBarLabel(topBar.transform, -500f, 155f, new Color(1f, 0.85f, 0.35f, 1f));
            txtResSoul   = MakeBarLabel(topBar.transform, -335f, 175f, new Color(0.80f, 0.56f, 1f, 1f));
            txtResOre    = MakeBarLabel(topBar.transform, -165f, 155f, new Color(0.72f, 0.86f, 0.98f, 1f));
            txtResFloor  = MakeBarLabel(topBar.transform,   20f, 195f, new Color(0.98f, 0.64f, 0.52f, 1f));
            txtResClues  = MakeBarLabel(topBar.transform,  215f, 185f, new Color(0.74f, 0.95f, 0.82f, 1f));

            PickMeUpUIHelper.CreateButton(topBar.transform, "BtnLayout", "Tata Layout", new Vector2(390f, 0f), new Vector2(125f, 36f),
                new Color(0.75f, 0.58f, 0.25f, 1f), () => ToggleRelocateMode(-1), 13.5f);
            PickMeUpUIHelper.CreateButton(topBar.transform, "BtnMenu", "Menu Utama", new Vector2(540f, 0f), new Vector2(130f, 36f),
                new Color(0.35f, 0.28f, 0.45f, 1f), () => { PickMeUpSaveManager.Save(); SceneManager.LoadScene("Main Menu"); }, 13.5f);

            // Bottom Quick Command Bar
            var botBar = PickMeUpUIHelper.CreatePanel(cGo.transform, "BottomActionBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(860f, 52f),
                new Color(0.06f, 0.04f, 0.11f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(botBar, new Color(0.76f, 0.60f, 0.28f, 0.85f), new Vector2(1f, 1f));

            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnTower",   "Menara Rift",   new Vector2(-325f, 0f), new Vector2(150f, 36f), new Color(0.85f, 0.28f, 0.38f, 1f), OpenTowerModal, 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnSummon",  "Altar Summon",  new Vector2(-162f, 0f), new Vector2(150f, 36f), new Color(0.58f, 0.30f, 0.88f, 1f), () => OpenSummonModal(), 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnBarracks","Barak & Party", new Vector2(   0f, 0f), new Vector2(150f, 36f), new Color(0.32f, 0.54f, 0.82f, 1f), () => OpenBarracksModal(false), 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnForge",   "Forge & Latih", new Vector2( 162f, 0f), new Vector2(150f, 36f), new Color(0.84f, 0.48f, 0.24f, 1f), OpenForgeTrainModal, 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnTavern",  "Tavern & Kisah",new Vector2( 325f, 0f), new Vector2(150f, 36f), new Color(0.38f, 0.66f, 0.46f, 1f), OpenTavernModal, 14f);

            // Relocate Instruction Banner
            relocateBannerGo = PickMeUpUIHelper.CreatePanel(cGo.transform, "RelocateBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(680f, 38f),
                new Color(0.28f, 0.14f, 0.06f, 0.94f));
            PickMeUpUIHelper.CreateOutlineBorder(relocateBannerGo, new Color(1f, 0.78f, 0.26f, 1f), new Vector2(1.5f, 1.5f));
            txtLayoutBanner = PickMeUpUIHelper.CreateText(relocateBannerGo.transform, "TxtBanner",
                "MODE TATA LAYOUT AKTIF: Klik bangunan asal lalu klik slot tujuan untuk pindah/tukar. Klik 'Tata Layout' lagi untuk batal.",
                13.5f, new Color(1f, 0.92f, 0.66f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            relocateBannerGo.SetActive(false);

            // Reusable Modal Backdrop
            modalRoot = PickMeUpUIHelper.CreatePanel(cGo.transform, "ModalBackdrop",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.01f, 0.05f, 0.74f));
            var modalBtn = modalRoot.AddComponent<Button>();
            modalBtn.transition = Selectable.Transition.None;
            modalBtn.onClick.AddListener(() => { if (Time.time > summonAnimLockUntil) CloseModal(); });
            modalRoot.SetActive(false);

            RefreshResourceLabels();
        }

        private TMP_Text MakeBarLabel(Transform parent, float x, float w, Color col)
        {
            var go = new GameObject("Lbl");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(w, 40f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (PickMeUpUIHelper.Font != null) tmp.font = PickMeUpUIHelper.Font;
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void RefreshResourceLabels()
        {
            var st = PickMeUpSaveManager.Current;
            if (txtResGold  != null) txtResGold.text  = $"Gold: {st.gold}";
            if (txtResSoul  != null) txtResSoul.text  = $"Soul Stone: {st.soulStones}";
            if (txtResOre   != null) txtResOre.text   = $"Iron Ore: {st.ironOre}";
            if (txtResFloor != null) txtResFloor.text = $"Menara: Lt.{st.highestFloorCleared}/5";
            if (txtResClues != null) txtResClues.text = $"Jejak Elora: {st.eloraClues}/2";
        }

        private void Update()
        {
            if (StoryDialogueUI.Instance != null && StoryDialogueUI.Instance.IsPlaying) return;

            UpdateAmbientAndHeroes();
            HandleWorldClickAndHover();
        }

        private void UpdateAmbientAndHeroes()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < cloudMotes.Count; i++)
            {
                if (cloudMotes[i] == null) continue;
                cloudMotes[i].position += new Vector3(0.14f * dt, Mathf.Sin(Time.time * 1.4f + i) * 0.08f * dt, 0f);
                if (cloudMotes[i].position.x > 8.2f)
                    cloudMotes[i].position = new Vector3(-8.2f, UnityEngine.Random.Range(-4.2f, 4.2f), 0f);
            }

            foreach (var rh in roamingHeroes)
            {
                if (rh.go == null) continue;
                Vector2 cur = rh.go.transform.position;
                Vector2 diff = rh.targetPos - cur;
                if (diff.sqrMagnitude < 0.04f)
                {
                    rh.waitTimer -= dt;
                    rh.animTime += dt;
                    int idf = Mathf.FloorToInt(rh.animTime * 2.5f) % 4;
                    rh.sr.sprite = rh.anim.downWalk[idf] ?? rh.anim.downWalk[0];
                    rh.sr.flipX = false;
                    if (rh.waitTimer <= 0f)
                    {
                        rh.targetPos = PickSafePatrolPoint(UnityEngine.Random.Range(0, 999));
                        rh.waitTimer = UnityEngine.Random.Range(1.2f, 3.2f);
                    }
                }
                else
                {
                    Vector2 dir = diff.normalized;
                    cur += dir * (1.25f * dt);
                    rh.go.transform.position = new Vector3(cur.x, cur.y, 0f);
                    rh.animTime += dt;
                    int wf = Mathf.FloorToInt(rh.animTime * 6.5f) % 4;
                    if (Mathf.Abs(dir.x) >= 0.25f)
                    {
                        rh.sr.sprite = rh.anim.rightWalk[wf] ?? rh.anim.downWalk[0];
                        rh.sr.flipX = dir.x < 0f;
                    }
                    else
                    {
                        rh.sr.sprite = rh.anim.downWalk[wf] ?? rh.anim.downWalk[0];
                        rh.sr.flipX = false;
                    }
                }
                rh.sr.sortingOrder = Mathf.RoundToInt(-rh.go.transform.position.y * 20f) + 5;
            }
        }

        private void HandleWorldClickAndHover()
        {
            if (modalRoot != null && modalRoot.activeSelf) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector3 wp = mainCam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 p2 = new Vector2(wp.x, wp.y);

            SlotVisual hovered = null;
            float bestD = 1.25f;
            foreach (var sv in slotVisuals)
            {
                float d = Vector2.Distance(p2, new Vector2(sv.data.posX, sv.data.posY + 0.55f));
                if (d < bestD) { bestD = d; hovered = sv; }
            }

            foreach (var sv in slotVisuals)
            {
                bool isSrc = isRelocating && sv.data.slotId == relocateSourceSlotId;
                bool isHov = sv == hovered;
                if (isSrc)
                    sv.highlightSr.color = new Color(0.32f, 0.92f, 1f, 0.72f);
                else if (isRelocating && isHov)
                    sv.highlightSr.color = new Color(0.45f, 1f, 0.45f, 0.72f);
                else if (isHov)
                    sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, 0.62f);
                else
                    sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, isRelocating ? 0.22f : 0f);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (hovered != null)
                {
                    OnSlotClicked(hovered.data);
                    return;
                }

                // Cek klik langsung Hero yang sedang jalan di pulau!
                foreach (var rh in roamingHeroes)
                {
                    if (rh.go != null && Vector2.Distance(p2, rh.go.transform.position) <= 0.65f)
                    {
                        PlaySfx(sfxClick, 0.55f, 1.05f);
                        StartCoroutine(TalkToHeroRoutine(rh.data));
                        return;
                    }
                }
            }
        }

        private void OnSlotClicked(IslandSlotData slot)
        {
            PlaySfx(sfxClick, 0.65f, 1.0f);
            if (isRelocating)
            {
                if (relocateSourceSlotId < 0)
                {
                    if (slot.building == BuildingType.None)
                    {
                        txtLayoutBanner.text = "Slot ini masih kosong! Pilih bangunan yang ingin dipindah, atau klik 'Tata Layout' untuk keluar.";
                        return;
                    }
                    relocateSourceSlotId = slot.slotId;
                    txtLayoutBanner.text = $"Memindah [{PickMeUpCatalog.GetBuildingTitle(slot.building)}] -> Klik slot mana pun untuk memindah atau bertukar posisi!";
                    return;
                }

                if (relocateSourceSlotId == slot.slotId)
                {
                    ToggleRelocateMode(-1);
                    return;
                }

                IslandSlotData src = PickMeUpSaveManager.Current.slots.Find(s => s.slotId == relocateSourceSlotId);
                if (src != null)
                {
                    BuildingType tb = src.building;
                    int tl = src.level;
                    src.building = slot.building;
                    src.level = slot.level;
                    slot.building = tb;
                    slot.level = tl;
                    PickMeUpSaveManager.Save();
                    RefreshSlotVisuals();
                    PlaySfx(sfxUpgrade, 0.65f, 1.15f);
                }
                ToggleRelocateMode(-1);
                return;
            }

            OpenSlotModal(slot.slotId);
        }

        private void ToggleRelocateMode(int startSlotId)
        {
            PlaySfx(sfxClick, 0.6f, 1f);
            if (startSlotId >= 0)
            {
                CloseModal();
                isRelocating = true;
                relocateSourceSlotId = startSlotId;
                var s = PickMeUpSaveManager.Current.slots.Find(x => x.slotId == startSlotId);
                string nm = s != null ? PickMeUpCatalog.GetBuildingTitle(s.building) : "Bangunan";
                txtLayoutBanner.text = $"Memindah [{nm}] -> Klik slot tujuan di pulau untuk menukar/memindah posisinya!";
                relocateBannerGo.SetActive(true);
                return;
            }

            isRelocating = !isRelocating;
            relocateSourceSlotId = -1;
            if (isRelocating) CloseModal();
            txtLayoutBanner.text = "MODE TATA LAYOUT: Klik bangunan asal lalu klik slot tujuan untuk pindah/tukar posisi!";
            relocateBannerGo.SetActive(isRelocating);
        }

        private void ClearModalContent(float width, float height, string title)
        {
            if (modalContent != null) Destroy(modalContent);
            modalRoot.SetActive(true);

            modalContent = PickMeUpUIHelper.CreatePanel(modalRoot.transform, "ModalWindow",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height),
                new Color(0.09f, 0.06f, 0.14f, 0.98f), true);
            // Tangkap klik di dalam modal supaya tidak menutup modal
            var blocker = modalContent.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            var hdr = PickMeUpUIHelper.CreateText(modalContent.transform, "Header", title, 21f, new Color(0.98f, 0.85f, 0.44f, 1f), TextAlignmentOptions.Top, FontStyles.Bold);
            var hrt = hdr.GetComponent<RectTransform>();
            hrt.offsetMin = new Vector2(20f, 0f);
            hrt.offsetMax = new Vector2(-50f, -18f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnCloseX", "X",
                new Vector2(width * 0.5f - 28f, height * 0.5f - 26f), new Vector2(36f, 32f),
                new Color(0.62f, 0.18f, 0.24f, 1f), CloseModal, 15f);
        }

        private void CloseModal()
        {
            PlaySfx(sfxClick, 0.5f, 0.9f);
            activeModalKind = "";
            if (modalContent != null) Destroy(modalContent);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OpenSlotModal(int slotId)
        {
            IslandSlotData sd = PickMeUpSaveManager.Current.slots.Find(s => s.slotId == slotId);
            if (sd == null) return;
            activeModalKind = "Slot";
            activeSlotModalId = slotId;

            ClearModalContent(640f, 440f, $"{sd.label} - {PickMeUpCatalog.GetBuildingTitle(sd.building)}");

            // Preview gambar bangunan
            var imgBox = PickMeUpUIHelper.CreatePanel(modalContent.transform, "PreviewBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, 25f), new Vector2(210f, 210f),
                new Color(0.05f, 0.03f, 0.09f, 0.95f));
            PickMeUpUIHelper.CreateOutlineBorder(imgBox, new Color(0.6f, 0.48f, 0.25f, 0.8f), new Vector2(1.5f, 1.5f));
            var pImg = new GameObject("BuildingArt").AddComponent<Image>();
            pImg.transform.SetParent(imgBox.transform, false);
            var prt = pImg.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(180f, 180f);
            pImg.preserveAspect = true;
            pImg.sprite = Resources.Load<Sprite>(PickMeUpCatalog.GetBuildingSpritePath(sd.building, sd.level, sd.plotLevel));

            var desc = PickMeUpUIHelper.CreateText(modalContent.transform, "Desc",
                PickMeUpCatalog.GetBuildingDesc(sd.building, sd.level), 15.5f, new Color(0.90f, 0.88f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            var drt = desc.GetComponent<RectTransform>();
            drt.offsetMin = new Vector2(265f, 150f);
            drt.offsetMax = new Vector2(-28f, -68f);

            if (sd.building == BuildingType.None)
            {
                // Petak kosong -> Opsi bangun fasilitas baru atau upgrade estetika pondasi plot
                var lbl = PickMeUpUIHelper.CreateText(modalContent.transform, "BuildPrompt",
                    "Pilih fasilitas baru untuk dibangun di petak ini (Biaya: 200 Gold, 10 Ore):",
                    14.5f, new Color(0.95f, 0.82f, 0.48f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
                var lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
                lrt.anchoredPosition = new Vector2(95f, -55f);
                lrt.sizeDelta = new Vector2(360f, 40f);

                BuildingType[] buildOpts = { BuildingType.Barracks, BuildingType.Forge, BuildingType.TrainingGround, BuildingType.Tavern };
                string[] shortLabels = { "Bangun Barak", "Bangun Forge", "Bangun Latihan", "Bangun Tavern" };
                for (int i = 0; i < buildOpts.Length; i++)
                {
                    BuildingType bType = buildOpts[i];
                    float bx = (i % 2 == 0) ? -115f : 115f;
                    float by = (i < 2) ? -125f : -174f;
                    PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnBuild_" + bType, shortLabels[i],
                        new Vector2(bx, by), new Vector2(210f, 38f), new Color(0.32f, 0.58f, 0.42f, 1f),
                        () => TryBuildOnSlot(sd, bType), 14f);
                }

                if (sd.plotLevel < 3)
                {
                    int pg = PickMeUpCatalog.GetUpgradeCostGold(BuildingType.None, sd.plotLevel);
                    int po = PickMeUpCatalog.GetUpgradeCostOre(BuildingType.None, sd.plotLevel);
                    PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnUpPlot", $"Upgrade Pondasi ({pg}G, {po} Ore)",
                        new Vector2(-180f, -150f), new Vector2(210f, 36f), new Color(0.65f, 0.48f, 0.22f, 1f),
                        () => TryUpgradeSlot(sd), 13f);
                }
            }
            else
            {
                // Aksi bangunan aktif
                PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnOpenFunc", "Buka Menu Fasilitas",
                    new Vector2(105f, -58f), new Vector2(280f, 42f), new Color(0.28f, 0.52f, 0.84f, 1f),
                    () => OpenFunctionalModalFor(sd.building), 15.5f);

                int cg = PickMeUpCatalog.GetUpgradeCostGold(sd.building, sd.level);
                int co = PickMeUpCatalog.GetUpgradeCostOre(sd.building, sd.level);
                string upLbl = sd.level >= 5 ? "Level Maksimal (Lv.5)" : $"Upgrade ke Lv.{sd.level + 1} ({cg}G, {co} Ore)";
                var upBtn = PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnUpgrade", upLbl,
                    new Vector2(105f, -110f), new Vector2(280f, 40f),
                    sd.level >= 5 ? new Color(0.35f, 0.35f, 0.40f, 0.8f) : new Color(0.82f, 0.54f, 0.18f, 1f),
                    () => TryUpgradeSlot(sd), 14f);
                upBtn.interactable = sd.level < 5;

                PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnMoveSlot", "Pindah / Tukar Lokasi",
                    new Vector2(105f, -162f), new Vector2(280f, 38f), new Color(0.45f, 0.34f, 0.65f, 1f),
                    () => ToggleRelocateMode(sd.slotId), 14f);
            }
        }

        private void TryBuildOnSlot(IslandSlotData sd, BuildingType bType)
        {
            var st = PickMeUpSaveManager.Current;
            if (st.gold < 200 || st.ironOre < 10)
            {
                PlaySfx(sfxClick, 0.4f, 0.7f);
                return;
            }
            st.gold -= 200;
            st.ironOre -= 10;
            sd.building = bType;
            sd.level = 1;
            PickMeUpSaveManager.Save();
            RefreshSlotVisuals();
            RefreshResourceLabels();
            PlaySfx(sfxUpgrade, 0.8f, 1.05f);
            OpenSlotModal(sd.slotId);
        }

        private void TryUpgradeSlot(IslandSlotData sd)
        {
            var st = PickMeUpSaveManager.Current;
            int curLvl = sd.building == BuildingType.None ? sd.plotLevel : sd.level;
            if ((sd.building == BuildingType.None && curLvl >= 3) || curLvl >= 5) return;

            int cg = PickMeUpCatalog.GetUpgradeCostGold(sd.building, curLvl);
            int co = PickMeUpCatalog.GetUpgradeCostOre(sd.building, curLvl);
            if (st.gold < cg || st.ironOre < co)
            {
                PlaySfx(sfxClick, 0.4f, 0.65f);
                return;
            }

            st.gold -= cg;
            st.ironOre -= co;
            if (sd.building == BuildingType.None) sd.plotLevel++;
            else sd.level++;

            PickMeUpSaveManager.Save();
            RefreshSlotVisuals();
            RefreshResourceLabels();
            PlaySfx(sfxUpgrade, 0.85f, 1.18f);
            OpenSlotModal(sd.slotId);
        }

        private void OpenFunctionalModalFor(BuildingType b)
        {
            switch (b)
            {
                case BuildingType.TowerGate:      OpenTowerModal(); break;
                case BuildingType.SummonShrine:   OpenSummonModal(); break;
                case BuildingType.Barracks:       OpenBarracksModal(false); break;
                case BuildingType.Forge:          OpenForgeTrainModal(); break;
                case BuildingType.TrainingGround: OpenForgeTrainModal(); break;
                case BuildingType.Tavern:         OpenTavernModal(); break;
            }
        }

        private void OpenSummonModal(HeroInstanceData justSummoned = null, bool wasDuplicateBoost = false)
        {
            activeModalKind = "Summon";
            var st = PickMeUpSaveManager.Current;
            int shrineLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.SummonShrine));
            int cap = PickMeUpSaveManager.GetBarracksCapacity();
            int alive = PickMeUpSaveManager.AliveHeroCount();

            ClearModalContent(660f, 470f, $"Altar Summon Dimensi (Lv.{shrineLvl}) - Barak {alive}/{cap}");

            var rates = PickMeUpUIHelper.CreateText(modalContent.transform, "Rates",
                $"Biaya Summon: 100 Soul Stone  |  Bonus Rate Altar: +{shrineLvl * 8}% Peluang 3*-4*  |  Soul Stone kamu: {st.soulStones}",
                14f, new Color(0.84f, 0.78f, 0.96f, 1f), TextAlignmentOptions.Top);
            rates.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -64f);

            if (justSummoned != null)
            {
                var card = PickMeUpUIHelper.CreatePanel(modalContent.transform, "SummonCard",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(560f, 240f),
                    new Color(0.14f, 0.09f, 0.22f, 0.98f));
                PickMeUpUIHelper.CreateOutlineBorder(card, new Color(0.95f, 0.80f, 0.35f, 1f), new Vector2(2f, 2f));

                var tpl = PickMeUpCatalog.Templates[justSummoned.templateId];
                var portImg = new GameObject("Portrait").AddComponent<Image>();
                portImg.transform.SetParent(card.transform, false);
                var prt = portImg.GetComponent<RectTransform>();
                prt.anchoredPosition = new Vector2(-180f, 0f);
                prt.sizeDelta = new Vector2(150f, 200f);
                portImg.preserveAspect = true;
                portImg.sprite = Resources.Load<Sprite>(tpl.portraitRes);

                PickMeUpUIHelper.CreateStarRow(card.transform, new Vector2(45f, 80f), justSummoned.rarity, 4, 22f);

                string tag = wasDuplicateBoost ? " [RESONANSI +1 LEVEL!]" : " [REKRUT BARU!]";
                var nmTxt = PickMeUpUIHelper.CreateText(card.transform, "HeroName", justSummoned.displayName + tag,
                    19f, tpl.nameColor, TextAlignmentOptions.Left, FontStyles.Bold);
                var nrt = nmTxt.GetComponent<RectTransform>();
                nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
                nrt.anchoredPosition = new Vector2(75f, 44f);
                nrt.sizeDelta = new Vector2(330f, 34f);

                var stTxt = PickMeUpUIHelper.CreateText(card.transform, "HeroStats",
                    $"{justSummoned.role}  |  Lv.{justSummoned.level}\nHP: {justSummoned.EffectiveMaxHp}   ATK: {justSummoned.EffectiveAtk}   DEF: {justSummoned.EffectiveDef}\n\n\"{tpl.introQuote}\"",
                    14f, new Color(0.92f, 0.90f, 0.96f, 1f), TextAlignmentOptions.TopLeft);
                var srt = stTxt.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(75f, -35f);
                srt.sizeDelta = new Vector2(330f, 130f);
            }
            else
            {
                var shrineArt = new GameObject("ShrineArt").AddComponent<Image>();
                shrineArt.transform.SetParent(modalContent.transform, false);
                shrineArt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
                shrineArt.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 210f);
                shrineArt.preserveAspect = true;
                shrineArt.sprite = Resources.Load<Sprite>("Hub/Env/hub_summon_shrine");
            }

            bool canSummon = st.soulStones >= 100 && (alive < cap || alive >= cap);
            var sumBtn = PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnDoSummon",
                st.soulStones >= 100 ? "Panggil Hero dari Celah (100 Soul Stone)" : "Soul Stone Tidak Cukup (Butuh 100)",
                new Vector2(0f, -172f), new Vector2(360f, 44f),
                canSummon ? new Color(0.62f, 0.28f, 0.92f, 1f) : new Color(0.32f, 0.28f, 0.38f, 0.8f),
                DoSummonHero, 15.5f);
            sumBtn.interactable = st.soulStones >= 100;
        }

        private void DoSummonHero()
        {
            var st = PickMeUpSaveManager.Current;
            if (st.soulStones < 100) return;

            st.soulStones -= 100;
            int shrineLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.SummonShrine));

            // Weighted gacha ala Pick Me Up!
            float roll = UnityEngine.Random.value;
            float fourStarChance = 0.20f + (shrineLvl - 1) * 0.08f;
            float threeStarChance = 0.30f;

            string chosenTpl;
            if (roll < fourStarChance)
            {
                string[] ssr = { "scout_jenna", "spear_velkist", "cleric_lyse" };
                // Prioritaskan hero 4* yang belum dimiliki!
                var unowned = new List<string>();
                foreach (var id in ssr)
                    if (!st.heroes.Exists(h => h.isAlive && h.templateId == id)) unowned.Add(id);
                chosenTpl = unowned.Count > 0 ? unowned[UnityEngine.Random.Range(0, unowned.Count)] : ssr[UnityEngine.Random.Range(0, ssr.Length)];
            }
            else if (roll < fourStarChance + threeStarChance)
            {
                chosenTpl = "shield_bram";
            }
            else
            {
                string[] low = { "town_spear", "town_shield", "town_scholar" };
                chosenTpl = low[UnityEngine.Random.Range(0, low.Length)];
            }

            // Jika sudah punya hero unik ini yang masih hidup -> Resonansi (+1 Lv & bonus EXP); jika barak penuh -> juga Resonansi / ganti fodder
            HeroInstanceData existing = st.heroes.Find(h => h.isAlive && h.templateId == chosenTpl && h.rarity >= 3);
            HeroInstanceData resultHero;
            bool wasDup = false;
            if (existing != null)
            {
                existing.level++;
                resultHero = existing;
                wasDup = true;
            }
            else if (PickMeUpSaveManager.AliveHeroCount() >= PickMeUpSaveManager.GetBarracksCapacity())
            {
                // Barak penuh -> Resonansi acak hero hidup
                var party = PickMeUpSaveManager.GetPartyHeroes();
                resultHero = party[UnityEngine.Random.Range(0, party.Count)];
                resultHero.level++;
                wasDup = true;
            }
            else
            {
                resultHero = PickMeUpSaveManager.InstantiateHero(chosenTpl);
                int curParty = PickMeUpSaveManager.GetPartyHeroes().Count;
                if (curParty < 4) resultHero.inParty = true;
                st.heroes.Add(resultHero);
            }

            PickMeUpSaveManager.Save();
            RefreshResourceLabels();
            RebuildRoamingHeroes();
            PlaySfx(sfxSummon, 0.85f, resultHero.rarity >= 4 ? 1.15f : 0.95f);
            OpenSummonModal(resultHero, wasDup);
        }

        private void OpenBarracksModal(bool memorialTab)
        {
            activeModalKind = "Barracks";
            memorialTabActive = memorialTab;
            var st = PickMeUpSaveManager.Current;
            int cap = PickMeUpSaveManager.GetBarracksCapacity();
            int partyCount = PickMeUpSaveManager.GetPartyHeroes().Count;

            ClearModalContent(780f, 520f, $"Barak Pulau ({PickMeUpSaveManager.AliveHeroCount()}/{cap} Hero)  |  Party Aktif: {partyCount}/4");

            PickMeUpUIHelper.CreateButton(modalContent.transform, "TabAlive", $"Hero Hidup ({PickMeUpSaveManager.AliveHeroCount()})",
                new Vector2(-120f, 192f), new Vector2(180f, 34f),
                !memorialTab ? new Color(0.32f, 0.56f, 0.86f, 1f) : new Color(0.22f, 0.20f, 0.28f, 1f),
                () => OpenBarracksModal(false), 14f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "TabFallen", $"Monumen Gugur ({st.fallenMemorial.Count})",
                new Vector2(120f, 192f), new Vector2(200f, 34f),
                memorialTab ? new Color(0.58f, 0.22f, 0.28f, 1f) : new Color(0.22f, 0.20f, 0.28f, 1f),
                () => OpenBarracksModal(true), 14f);

            if (!memorialTab)
            {
                var aliveList = st.heroes.FindAll(h => h.isAlive);
                int show = Mathf.Min(aliveList.Count, 6);
                for (int i = 0; i < show; i++)
                {
                    var h = aliveList[i];
                    var tpl = PickMeUpCatalog.Templates[h.templateId];
                    float rowY = 122f - i * 62f;

                    var row = PickMeUpUIHelper.CreatePanel(modalContent.transform, "HRow_" + i,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(710f, 54f),
                        h.inParty ? new Color(0.14f, 0.16f, 0.28f, 0.96f) : new Color(0.10f, 0.08f, 0.16f, 0.92f));
                    PickMeUpUIHelper.CreateOutlineBorder(row, h.inParty ? new Color(0.95f, 0.78f, 0.34f, 0.9f) : new Color(0.38f, 0.32f, 0.48f, 0.7f), new Vector2(1f, 1f));

                    var img = new GameObject("Thumb").AddComponent<Image>();
                    img.transform.SetParent(row.transform, false);
                    img.GetComponent<RectTransform>().anchoredPosition = new Vector2(-322f, 0f);
                    img.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 46f);
                    img.preserveAspect = true;
                    img.sprite = Resources.Load<Sprite>(tpl.portraitRes);

                    PickMeUpUIHelper.CreateStarRow(row.transform, new Vector2(-248f, 13f), h.rarity, 4, 13f);
                    var infoTxt = PickMeUpUIHelper.CreateText(row.transform, "Info",
                        $"{h.displayName}  ({h.role})  -  Lv.{h.level}\nHP:{h.EffectiveMaxHp}  ATK:{h.EffectiveAtk}  DEF:{h.EffectiveDef}  |  Wpn+{h.weaponTier} Arm+{h.armorTier}  |  Kill:{h.kills}",
                        13f, Color.white, TextAlignmentOptions.Left);
                    var irt = infoTxt.GetComponent<RectTransform>();
                    irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = new Vector2(-5f, -2f);
                    irt.sizeDelta = new Vector2(455f, 44f);

                    string btnLbl = h.isAether ? "Komandan" : (h.inParty ? "Di Party [Lepas]" : "Cadangan [Masuk]");
                    Color btnCol = h.isAether ? new Color(0.45f, 0.45f, 0.52f, 0.8f) : (h.inParty ? new Color(0.75f, 0.45f, 0.22f, 1f) : new Color(0.28f, 0.60f, 0.42f, 1f));
                    var ptBtn = PickMeUpUIHelper.CreateButton(row.transform, "BtnParty", btnLbl,
                        new Vector2(272f, 0f), new Vector2(138f, 36f), btnCol, () => ToggleHeroParty(h), 12.5f);
                    ptBtn.interactable = !h.isAether;
                }
            }
            else
            {
                if (st.fallenMemorial.Count == 0)
                {
                    PickMeUpUIHelper.CreateText(modalContent.transform, "EmptyMem",
                        "Belum ada rekan yang gugur di Menara.\nJaga nyawa mereka dengan upgrade Forge & Arena Latihan sebelum naik lantai!",
                        16f, new Color(0.84f, 0.82f, 0.90f, 1f));
                }
                else
                {
                    int show = Mathf.Min(st.fallenMemorial.Count, 5);
                    for (int i = 0; i < show; i++)
                    {
                        var f = st.fallenMemorial[st.fallenMemorial.Count - 1 - i];
                        var row = PickMeUpUIHelper.CreatePanel(modalContent.transform, "MRow_" + i,
                            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 115f - i * 64f), new Vector2(680f, 54f),
                            new Color(0.14f, 0.08f, 0.10f, 0.95f));
                        PickMeUpUIHelper.CreateText(row.transform, "FallTxt",
                            $"[Gugur di Lantai {f.floorNumber}] {f.heroName} ({f.rarity}*)  -  \"{f.farewellNote}\"",
                            14f, new Color(0.95f, 0.72f, 0.76f, 1f));
                    }
                }
            }
        }

        private void ToggleHeroParty(HeroInstanceData h)
        {
            if (h.isAether) return;
            if (h.inParty)
            {
                h.inParty = false;
            }
            else
            {
                if (PickMeUpSaveManager.GetPartyHeroes().Count >= 4) return;
                h.inParty = true;
            }
            PickMeUpSaveManager.Save();
            PlaySfx(sfxClick, 0.6f, 1.05f);
            OpenBarracksModal(false);
        }

        private void OpenForgeTrainModal()
        {
            activeModalKind = "ForgeTrain";
            var st = PickMeUpSaveManager.Current;
            var alive = st.heroes.FindAll(h => h.isAlive);
            if (alive.Count == 0) return;
            selectedHeroIndexInModal = Mathf.Clamp(selectedHeroIndexInModal, 0, alive.Count - 1);
            HeroInstanceData h = alive[selectedHeroIndexInModal];
            var tpl = PickMeUpCatalog.Templates[h.templateId];

            int forgeLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Forge));
            int trainLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.TrainingGround));

            ClearModalContent(760f, 500f, $"Forge (Lv.{forgeLvl}) & Arena Latihan (Lv.{trainLvl})");

            // Tab selector hero di kiri
            for (int i = 0; i < Mathf.Min(alive.Count, 6); i++)
            {
                int capIdx = i;
                var hh = alive[i];
                PickMeUpUIHelper.CreateButton(modalContent.transform, "HSel_" + i, $"{hh.displayName} (Lv.{hh.level})",
                    new Vector2(-248f, 145f - i * 48f), new Vector2(188f, 38f),
                    i == selectedHeroIndexInModal ? new Color(0.75f, 0.56f, 0.22f, 1f) : new Color(0.22f, 0.20f, 0.30f, 1f),
                    () => { selectedHeroIndexInModal = capIdx; OpenForgeTrainModal(); }, 13.5f);
            }

            // Detail hero terpilih di kanan
            var card = PickMeUpUIHelper.CreatePanel(modalContent.transform, "HeroDetail",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 15f), new Vector2(465f, 325f),
                new Color(0.11f, 0.08f, 0.17f, 0.96f));
            PickMeUpUIHelper.CreateOutlineBorder(card, new Color(0.66f, 0.54f, 0.28f, 0.85f), new Vector2(1.5f, 1.5f));

            var pImg = new GameObject("Port").AddComponent<Image>();
            pImg.transform.SetParent(card.transform, false);
            pImg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-155f, 70f);
            pImg.GetComponent<RectTransform>().sizeDelta = new Vector2(115f, 150f);
            pImg.preserveAspect = true;
            pImg.sprite = Resources.Load<Sprite>(tpl.portraitRes);

            var statTxt = PickMeUpUIHelper.CreateText(card.transform, "Stats",
                $"{h.displayName}  |  Lv.{h.level} (EXP {h.exp}/{h.level * 100})\n{h.role}\n\nMax HP: {h.EffectiveMaxHp}\nATK: {h.EffectiveAtk}  (Senjata +{h.weaponTier}/{forgeLvl})\nDEF: {h.EffectiveDef}  (Armor +{h.armorTier}/{forgeLvl})",
                14.5f, Color.white, TextAlignmentOptions.TopLeft);
            var srt = statTxt.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(65f, 65f);
            srt.sizeDelta = new Vector2(280f, 155f);

            int wCostG = 120 + h.weaponTier * 95;
            int wCostO = 6 + h.weaponTier * 6;
            bool canW = h.weaponTier < forgeLvl && st.gold >= wCostG && st.ironOre >= wCostO;
            var btnW = PickMeUpUIHelper.CreateButton(card.transform, "BtnForgeW",
                h.weaponTier >= forgeLvl ? $"Senjata Maks (Upgrade Forge Lv.{forgeLvl + 1})" : $"Tempa Senjata +{h.weaponTier + 1} ({wCostG}G, {wCostO} Ore)",
                new Vector2(0f, -35f), new Vector2(420f, 38f),
                canW ? new Color(0.84f, 0.44f, 0.18f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (h.weaponTier < forgeLvl && st.gold >= wCostG && st.ironOre >= wCostO)
                    {
                        st.gold -= wCostG; st.ironOre -= wCostO; h.weaponTier++;
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxUpgrade, 0.8f, 1.1f); OpenForgeTrainModal();
                    }
                }, 13.5f);
            btnW.interactable = h.weaponTier < forgeLvl;

            int aCostG = 110 + h.armorTier * 90;
            int aCostO = 6 + h.armorTier * 6;
            bool canA = h.armorTier < forgeLvl && st.gold >= aCostG && st.ironOre >= aCostO;
            var btnA = PickMeUpUIHelper.CreateButton(card.transform, "BtnForgeA",
                h.armorTier >= forgeLvl ? $"Armor Maks (Upgrade Forge Lv.{forgeLvl + 1})" : $"Tempa Armor +{h.armorTier + 1} ({aCostG}G, {aCostO} Ore)",
                new Vector2(0f, -80f), new Vector2(420f, 38f),
                canA ? new Color(0.28f, 0.56f, 0.78f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (h.armorTier < forgeLvl && st.gold >= aCostG && st.ironOre >= aCostO)
                    {
                        st.gold -= aCostG; st.ironOre -= aCostO; h.armorTier++;
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxUpgrade, 0.8f, 0.95f); OpenForgeTrainModal();
                    }
                }, 13.5f);
            btnA.interactable = h.armorTier < forgeLvl;

            int tCostG = Mathf.Max(45, 90 - (trainLvl - 1) * 10);
            int gainExp = 55 + trainLvl * 15;
            PickMeUpUIHelper.CreateButton(card.transform, "BtnTrain",
                $"Latihan Sparring (+{gainExp} EXP | Biaya: {tCostG} Gold)",
                new Vector2(0f, -128f), new Vector2(420f, 40f),
                st.gold >= tCostG ? new Color(0.32f, 0.65f, 0.42f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (st.gold >= tCostG)
                    {
                        st.gold -= tCostG;
                        h.exp += gainExp;
                        while (h.exp >= h.level * 100) { h.exp -= h.level * 100; h.level++; }
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxHorn, 0.75f, 1.15f); OpenForgeTrainModal();
                    }
                }, 14f);
        }

        private void OpenTavernModal()
        {
            activeModalKind = "Tavern";
            int tavLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Tavern));
            ClearModalContent(640f, 410f, $"Tavern & Aula Pulau (Lv.{tavLvl})");

            var tImg = new GameObject("TavernArt").AddComponent<Image>();
            tImg.transform.SetParent(modalContent.transform, false);
            tImg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-175f, 20f);
            tImg.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 200f);
            tImg.preserveAspect = true;
            tImg.sprite = Resources.Load<Sprite>("Hub/Env/hub_tavern");

            var txt = PickMeUpUIHelper.CreateText(modalContent.transform, "TavDesc",
                "Di sini para hero beristirahat sejenak, berbagi cerita dunia asal mereka, dan meredam ketakutan sebelum mendaki lantai menara berikutnya.",
                15f, new Color(0.92f, 0.90f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            var rt = txt.GetComponent<RectTransform>();
            rt.offsetMin = new Vector2(265f, 160f);
            rt.offsetMax = new Vector2(-28f, -72f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnCampTalk", "Dengarkan Obrolan Party Sekarang",
                new Vector2(105f, -55f), new Vector2(290f, 44f), new Color(0.36f, 0.64f, 0.45f, 1f),
                () => { CloseModal(); StartCoroutine(PlayCampBanterRoutine()); }, 14.5f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnRest", "Istirahatkan Semua Hero (Pulih 100%)",
                new Vector2(105f, -112f), new Vector2(290f, 40f), new Color(0.55f, 0.45f, 0.25f, 1f),
                () => {
                    foreach (var hh in PickMeUpSaveManager.Current.heroes) hh.fatigue = 0;
                    PickMeUpSaveManager.Save(); PlaySfx(sfxClick, 0.6f, 1.1f); CloseModal();
                }, 14f);
        }

        private void OpenTowerModal()
        {
            activeModalKind = "Tower";
            var st = PickMeUpSaveManager.Current;
            int maxUnlocked = Mathf.Clamp(st.highestFloorCleared + 1, 1, PickMeUpCatalog.Floors.Length);
            st.selectedFloor = Mathf.Clamp(st.selectedFloor, 1, maxUnlocked);
            FloorConfig fc = PickMeUpCatalog.GetFloor(st.selectedFloor);

            ClearModalContent(760f, 510f, "Gerbang Menara Rift - Pilih Lantai Ekspedisi");

            for (int i = 0; i < PickMeUpCatalog.Floors.Length; i++)
            {
                FloorConfig f = PickMeUpCatalog.Floors[i];
                bool unlocked = f.floorNumber <= maxUnlocked;
                bool selected = f.floorNumber == st.selectedFloor;
                var btn = PickMeUpUIHelper.CreateButton(modalContent.transform, "FlBtn_" + f.floorNumber,
                    unlocked ? $"Lantai {f.floorNumber}{(f.hasGolemBoss ? " [BOSS]" : "")}" : $"Lantai {f.floorNumber} [Terkunci]",
                    new Vector2(-240f, 140f - i * 56f), new Vector2(200f, 44f),
                    selected ? new Color(0.84f, 0.28f, 0.36f, 1f) : (unlocked ? new Color(0.28f, 0.22f, 0.36f, 1f) : new Color(0.16f, 0.14f, 0.20f, 0.7f)),
                    () => { st.selectedFloor = f.floorNumber; OpenTowerModal(); }, 14.5f);
                btn.interactable = unlocked;
            }

            var detail = PickMeUpUIHelper.CreatePanel(modalContent.transform, "FloorDetail",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(105f, 15f), new Vector2(465f, 330f),
                new Color(0.12f, 0.07f, 0.16f, 0.96f));
            PickMeUpUIHelper.CreateOutlineBorder(detail, new Color(0.82f, 0.34f, 0.44f, 0.9f), new Vector2(1.5f, 1.5f));

            var party = PickMeUpSaveManager.GetPartyHeroes();
            string pNames = "";
            foreach (var ph in party) pNames += $"{ph.displayName} (Lv.{ph.level}), ";
            if (pNames.Length > 2) pNames = pNames.Substring(0, pNames.Length - 2);

            string info = $"{fc.title}\n\n{fc.subtitle}\n\nAncaman: {fc.goblinCount} Goblin, {fc.hobgoblinCount} Hobgoblin"
                        + (fc.hasGolemBoss ? ", 1x BOSS Stone Golem" : "")
                        + $"\nJebakan Duri: {fc.spikeTrapCount}\nHadiah: {fc.rewardGold} Gold  |  {fc.rewardSoulStones} Soul Stone  |  {fc.rewardIronOre} Ore"
                        + $"\n\nParty ({party.Count}/4): {pNames}\n[PERINGATAN: Rekan yang HP=0 di Menara gugur PERMANEN!]";

            var dTxt = PickMeUpUIHelper.CreateText(detail.transform, "FlInfo", info, 14.5f, Color.white, TextAlignmentOptions.TopLeft);
            var drt = dTxt.GetComponent<RectTransform>();
            drt.offsetMin = new Vector2(18f, 65f);
            drt.offsetMax = new Vector2(-18f, -18f);

            PickMeUpUIHelper.CreateButton(detail.transform, "BtnDeploy", "BERANGKAT KE LANTAI " + fc.floorNumber,
                new Vector2(0f, -125f), new Vector2(360f, 44f), new Color(0.86f, 0.24f, 0.34f, 1f),
                () => {
                    PickMeUpSaveManager.Save();
                    PlaySfx(sfxSummon, 0.8f, 0.85f);
                    SceneManager.LoadScene("Tower_Floor");
                }, 16f);
        }

        private IEnumerator CheckAftermathAndIntroRoutine()
        {
            var st = PickMeUpSaveManager.Current;
            var ui = StoryDialogueUI.EnsureInstance();

            if (!st.triggeredStoryIds.Contains("hub_intro"))
            {
                st.triggeredStoryIds.Add("hub_intro");
                PickMeUpSaveManager.Save();
                yield return new WaitForSeconds(0.45f);
                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Suara Sistem", "[Inisialisasi Pulau Terapung 'Townia-Asteria' selesai. Selamat datang, Master.]", null, "Pulau Terapung", new Color(0.76f, 0.62f, 1f, 1f), voicePitch: 0.92f),
                    new StoryDialogueUI.DialogueLine("Aether", "Reruntuhan istana tadi... dan pulau melayang ini. Jika menara di gerbang utara ini memang menghubungkan ke markas Raja Iblis, maka aku akan memanjat sampai puncak!", "Stage1/aether_pixel_portrait", "Pulau Terapung", new Color(0.84f, 0.88f, 0.98f, 1f), voicePitch: 0.92f),
                    new StoryDialogueUI.DialogueLine("Garin", "A-aku cuma penjaga gerbang bintang satu... Master, tolong perkuat Forge atau panggil rekan lain di Altar sebelum menyuruh kami masuk ke Lantai 1 ya!", "Story/Childhood/Town/npc_guard_spear_down_0", "Pulau Terapung", new Color(0.82f, 0.84f, 0.88f, 1f), voicePitch: 1.04f)
                });
                yield break;
            }

            // Reaksi setelah kalah/kemenangan dengan rekan gugur permanen!
            if (st.pendingDeadHeroNames != null && st.pendingDeadHeroNames.Count > 0)
            {
                string lostNames = string.Join(", ", st.pendingDeadHeroNames);
                int lastFl = st.lastRunFloor;
                st.pendingDeadHeroNames.Clear();
                st.lastRunFloor = 0;
                PickMeUpSaveManager.Save();
                yield return new WaitForSeconds(0.4f);

                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Aether", $"Lantai {lastFl} menelan nyawa {lostNames}... Tidak ada kebangkitan di menara ini. Kami tidak boleh lengah lagi, Master.", "Stage1/aether_pixel_portrait", "Monumen Pulau", new Color(0.86f, 0.84f, 0.94f, 1f), voicePitch: 0.86f),
                    new StoryDialogueUI.DialogueLine("Suara Sistem", "[Catatan Kematian tersimpan di Monumen Barak. Tingkatkan Senjata di Forge dan berlatihlah sebelum mendaki lagi.]", null, "Sistem", new Color(0.76f, 0.62f, 1f, 1f), voicePitch: 0.92f)
                });
            }
            else if (st.lastRunVictory && st.lastRunFloor >= 4 && !st.triggeredStoryIds.Contains("clue_floor_" + st.lastRunFloor))
            {
                int fl = st.lastRunFloor;
                st.triggeredStoryIds.Add("clue_floor_" + fl);
                st.eloraClues = Mathf.Min(2, st.eloraClues + 1);
                st.lastRunFloor = 0;
                PickMeUpSaveManager.Save();
                RefreshResourceLabels();
                yield return new WaitForSeconds(0.4f);

                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Aether", fl == 4
                        ? "Kristal dari Stone Golem itu memancarkan sihir ungu yang sama dengan malam penyerangan istana... Elora benar-benar dibawa jauh ke atas menara ini!"
                        : "Gerbang puncak lantai 5 terbuka! Suara Elora terasa semakin dekat di balik kabut... Aku pasti menjemputmu, Elora!",
                        "Stage1/aether_pixel_portrait", "Pulau Terapung", new Color(0.86f, 0.92f, 1f, 1f), voicePitch: 0.94f)
                });
            }
        }

        private IEnumerator TalkToHeroRoutine(HeroInstanceData h)
        {
            var ui = StoryDialogueUI.EnsureInstance();
            var tpl = PickMeUpCatalog.Templates[h.templateId];
            yield return ui.PlayDialogueSequence(new[]
            {
                new StoryDialogueUI.DialogueLine(h.displayName, $"{tpl.introQuote} (Lv.{h.level} | Wpn+{h.weaponTier} Arm+{h.armorTier} | Kill: {h.kills})", tpl.portraitRes, "Pulau Terapung", tpl.nameColor, voicePitch: 1.0f)
            });
        }

        private IEnumerator PlayCampBanterRoutine()
        {
            var ui = StoryDialogueUI.EnsureInstance();
            var party = PickMeUpSaveManager.GetPartyHeroes();
            var lines = new List<StoryDialogueUI.DialogueLine>();

            lines.Add(new StoryDialogueUI.DialogueLine("Aether", "Bagaimana keadaan kalian setelah latihan hari ini? Master terus mengamati kesiapan kita dari atas.", "Stage1/aether_pixel_portrait", "Tavern Pulau", new Color(0.84f, 0.88f, 0.98f, 1f), voicePitch: 0.92f));
            foreach (var h in party)
            {
                if (h.isAether) continue;
                var tpl = PickMeUpCatalog.Templates[h.templateId];
                string msg = h.templateId == "scout_jenna" ? "Busur dan belatiku siap. Asal tidak ada yang bertindak ceroboh, kita bisa pulang hidup-hidup."
                           : h.templateId == "spear_velkist" ? "Lebih banyak latihan, lebih sedikit bicara. Lantai berikutnya menunggu ujung tombakku."
                           : h.templateId == "shield_bram" ? "Jangan lupa mampir ke Pandai Besi ya, Master! Perisai penyok tidak bisa menahan pukulan Hobgoblin."
                           : h.templateId == "cleric_lyse" ? "Cahaya doaku siap menopang formasi kita. Berjanjilah kita semua pulang bersama."
                           : tpl.introQuote;
                lines.Add(new StoryDialogueUI.DialogueLine(h.displayName, msg, tpl.portraitRes, "Tavern Pulau", tpl.nameColor, voicePitch: 1.02f));
            }
            yield return ui.PlayDialogueSequence(lines.ToArray());
        }

        private Sprite GetOrBuildGlowSprite()
        {
            Sprite pre = Resources.Load<Sprite>("Story/Childhood/Env/radial_glow_48");
            if (pre != null) return pre;
            const int sz = 48;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        }
    }
}
