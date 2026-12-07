using System.IO;
using BornAfterTheEnd.Minimap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BornAfterTheEnd.Minimap.Editor
{
    /// <summary>
    /// One-click Editor setup tool ("Tools > Setup Minimap") that creates the Minimap layer,
    /// Render Textures, Icon Prefabs, Minimap/FullMap cameras, top-right masked RawImage UI,
    /// full-screen M-toggle map overlay, optional Fog of War, and scene wiring automatically.
    /// </summary>
    public static class MinimapSetup
    {
        private const string ScriptsFolder = "Assets/Scripts/Minimap";
        private const string ArtFolder = "Assets/Art/UI/Minimap";
        private const string PrefabsFolder = "Assets/Art/UI/Minimap/Prefabs";
        private const string MinimapRtPath = ArtFolder + "/MinimapRenderTexture.renderTexture";
        private const string FullMapRtPath = ArtFolder + "/FullMapRenderTexture.renderTexture";

        [MenuItem("Tools/Setup Minimap")]
        public static void SetupMinimap()
        {
            // 1. Ensure folders exist
            EnsureFolder(ScriptsFolder);
            EnsureFolder(ArtFolder);
            EnsureFolder(PrefabsFolder);

            // 2. Ensure dedicated 'Minimap' layer exists in TagManager
            int minimapLayer = EnsureMinimapLayer();
            if (minimapLayer < 0)
            {
                Debug.LogError("[MinimapSetup] No free User Layer slots available (8..31) in TagManager!");
                return;
            }

            // 3. Enforce crisp Point-filtered sprite import settings & load UI/Icon sprites
            Sprite sqFrame = LoadCrispSprite(ArtFolder + "/minimap_frame_square.png", 64f);
            Sprite sqMask = LoadCrispSprite(ArtFolder + "/minimap_mask_square.png", 64f);
            Sprite cirFrame = LoadCrispSprite(ArtFolder + "/minimap_frame_circle.png", 96f);
            Sprite cirMask = LoadCrispSprite(ArtFolder + "/minimap_mask_circle.png", 96f);

            Sprite playerIcon = LoadCrispSprite(ArtFolder + "/icon_player.png", 16f);
            Sprite enemyIcon = LoadCrispSprite(ArtFolder + "/icon_enemy.png", 16f);
            Sprite bossIcon = LoadCrispSprite(ArtFolder + "/icon_boss.png", 16f);
            Sprite portalIcon = LoadCrispSprite(ArtFolder + "/icon_portal.png", 16f);
            Sprite chestIcon = LoadCrispSprite(ArtFolder + "/icon_chest.png", 16f);
            Sprite checkpointIcon = LoadCrispSprite(ArtFolder + "/icon_checkpoint.png", 16f);

            // 4. Create or update Render Textures (Point filter, depth = 0 -> no depth issues)
            RenderTexture minimapRT = EnsureRenderTextureAsset(MinimapRtPath, 256, 256);
            RenderTexture fullMapRT = EnsureRenderTextureAsset(FullMapRtPath, 512, 192);

            // 5. Create ready-to-use Icon Prefabs in Assets/Art/UI/Minimap/Prefabs
            CreateIconPrefab("MinimapIcon_Player", MinimapIconType.Player, playerIcon, Color.white, 1.65f);
            CreateIconPrefab("MinimapIcon_Enemy", MinimapIconType.Enemy, enemyIcon, Color.white, 1.25f);
            CreateIconPrefab("MinimapIcon_Boss", MinimapIconType.Boss, bossIcon, Color.white, 2.4f);
            CreateIconPrefab("MinimapIcon_Portal", MinimapIconType.Portal, portalIcon, Color.white, 1.85f);
            CreateIconPrefab("MinimapIcon_Chest", MinimapIconType.Chest, chestIcon, Color.white, 1.45f);
            CreateIconPrefab("MinimapIcon_Checkpoint", MinimapIconType.Checkpoint, checkpointIcon, Color.white, 1.45f);

            // 6. Exclude 'Minimap' layer from Main Camera so main view stays clean
            Camera mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            if (mainCam != null)
            {
                mainCam.cullingMask &= ~(1 << minimapLayer);
                EditorUtility.SetDirty(mainCam);
            }

            // Detect map world bounds cleanly (defaults to Courtyard_Ground bounds if present)
            Vector2 mapCenter = Vector2.zero;
            Vector2 worldMin = new Vector2(-52f, -13f);
            Vector2 worldMax = new Vector2(52f, 13f);
            GameObject ground = GameObject.Find("Courtyard_Ground");
            if (ground != null)
            {
                SpriteRenderer groundSr = ground.GetComponent<SpriteRenderer>();
                if (groundSr != null && groundSr.sprite != null)
                {
                    Bounds b = groundSr.bounds;
                    mapCenter = b.center;
                    worldMin = b.min;
                    worldMax = b.max;
                }
            }

            // 7. Create/reuse MinimapSystem root holding cameras, tracker, and fog of war
            GameObject systemRoot = FindOrCreateRootObject("MinimapSystem");
            GameObject playerObj = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");

            // MinimapCamera (orthographic follower)
            GameObject mmCamGo = FindOrCreateChild(systemRoot.transform, "MinimapCamera");
            Camera mmCam = GetOrAddComponent<Camera>(mmCamGo);
            mmCam.orthographic = true;
            mmCam.orthographicSize = 7.5f;
            mmCam.depth = -2;
            mmCam.clearFlags = CameraClearFlags.SolidColor;
            mmCam.backgroundColor = new Color(0.043f, 0.024f, 0.082f, 1f);
            mmCam.allowMSAA = false;
            mmCam.cullingMask = ~(1 << 5) | (1 << minimapLayer);
            mmCam.targetTexture = minimapRT;
            mmCamGo.transform.position = new Vector3(
                playerObj != null ? playerObj.transform.position.x : mapCenter.x,
                playerObj != null ? playerObj.transform.position.y : mapCenter.y,
                -10f);
            mmCamGo.transform.rotation = Quaternion.identity;

            MinimapCamera mmFollow = GetOrAddComponent<MinimapCamera>(mmCamGo);
            mmFollow.SetZoom(7.5f);
            if (playerObj != null)
                mmFollow.SetTarget(playerObj.transform);

            // FullMapCamera (wider orthographic camera toggled by M)
            GameObject fullCamGo = FindOrCreateChild(systemRoot.transform, "FullMapCamera");
            Camera fullCam = GetOrAddComponent<Camera>(fullCamGo);
            float rtAspect = (float)fullMapRT.width / Mathf.Max(1, fullMapRT.height);
            Vector2 halfSize = (worldMax - worldMin) * 0.5f;
            float wideOrthoSize = Mathf.Max(halfSize.y + 1.5f, (halfSize.x + 2f) / rtAspect);
            fullCam.orthographic = true;
            fullCam.orthographicSize = wideOrthoSize;
            fullCam.depth = -3;
            fullCam.clearFlags = CameraClearFlags.SolidColor;
            fullCam.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 1f);
            fullCam.allowMSAA = false;
            fullCam.cullingMask = ~(1 << 5) | (1 << minimapLayer);
            fullCam.targetTexture = fullMapRT;
            fullCam.enabled = false;
            fullCamGo.transform.position = new Vector3(mapCenter.x, mapCenter.y, -10f);
            fullCamGo.transform.rotation = Quaternion.identity;

            // Fog of War (optional layer-only grid revealed around Aether)
            GameObject fogGo = FindOrCreateChild(systemRoot.transform, "MinimapFogOfWar");
            fogGo.layer = minimapLayer;
            GetOrAddComponent<SpriteRenderer>(fogGo);
            GetOrAddComponent<MinimapFogOfWar>(fogGo);

            // Dynamic Tracker (auto-tags wave enemies/bosses/barriers spawned at runtime)
            MinimapDynamicTracker tracker = GetOrAddComponent<MinimapDynamicTracker>(systemRoot);
            tracker.SetSprites(playerIcon, enemyIcon, bossIcon, portalIcon, chestIcon, checkpointIcon);

            EditorUtility.SetDirty(systemRoot);
            EditorUtility.SetDirty(mmCamGo);
            EditorUtility.SetDirty(fullCamGo);
            EditorUtility.SetDirty(fogGo);

            // 8. Setup Canvas HUD elements (Top-Right Minimap UI + Full-Screen Map Overlay)
            Canvas canvas = FindOrCreateHUDCanvas();
            DisableLegacyStaticMinimap();

            MinimapUI minimapUi = BuildOrUpdateMinimapUI(
                canvas.transform, mmFollow, minimapRT, sqMask, sqFrame, cirMask, cirFrame);
            BuildOrUpdateFullMapOverlay(
                canvas.transform, systemRoot, fullCam, fullMapRT, minimapUi, mapCenter, wideOrthoSize, sqFrame);

            // 9. Wire MinimapIcon onto existing scene objects (Aether, Portal, Enemies, etc.)
            AttachSceneIcons(playerObj, playerIcon, enemyIcon, bossIcon, portalIcon, chestIcon, checkpointIcon);

            // Mark scene dirty, save assets AND save the open scene so ForceReloadMenu won't revert it
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Scene activeScene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            if (!string.IsNullOrEmpty(activeScene.path))
                EditorSceneManager.SaveScene(activeScene);
            Selection.activeGameObject = systemRoot;

            Debug.Log("[MinimapSetup] Complete! Minimap layer=" + minimapLayer +
                      ", RenderTextures & Prefabs created in '" + ArtFolder + "', cameras and HUD wired & saved.");
        }

        private static int EnsureMinimapLayer()
        {
            int existing = LayerMask.NameToLayer(MinimapCamera.MinimapLayerName);
            if (existing >= 0) return existing;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return -1;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray) return -1;

            for (int i = 8; i < layersProp.arraySize; i++)
            {
                SerializedProperty sp = layersProp.GetArrayElementAtIndex(i);
                if (sp != null && string.IsNullOrEmpty(sp.stringValue))
                {
                    sp.stringValue = MinimapCamera.MinimapLayerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            return -1;
        }

        private static RenderTexture EnsureRenderTextureAsset(string assetPath, int width, int height)
        {
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(assetPath);
            if (rt == null)
            {
                rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    filterMode = FilterMode.Point,
                    useMipMap = false,
                    autoGenerateMips = false,
                    wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1
                };
                AssetDatabase.CreateAsset(rt, assetPath);
            }
            else
            {
                rt.Release();
                rt.width = width;
                rt.height = height;
                rt.depth = 0;
                rt.format = RenderTextureFormat.ARGB32;
                rt.filterMode = FilterMode.Point;
                rt.useMipMap = false;
                rt.autoGenerateMips = false;
                rt.wrapMode = TextureWrapMode.Clamp;
                rt.antiAliasing = 1;
                rt.Create();
                EditorUtility.SetDirty(rt);
            }
            return rt;
        }

        private static Sprite LoadCrispSprite(string path, float ppu)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.1f)
                {
                    importer.spritePixelsPerUnit = ppu;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
                if (dirty)
                    importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void CreateIconPrefab(string prefabName, MinimapIconType type, Sprite spr, Color tint, float worldSize)
        {
            string prefabPath = PrefabsFolder + "/" + prefabName + ".prefab";
            var temp = new GameObject(prefabName);
            MinimapIcon icon = temp.AddComponent<MinimapIcon>();
            icon.Configure(type, spr, tint, worldSize);
            PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
        }

        private static Canvas FindOrCreateHUDCanvas()
        {
            GameObject named = GameObject.Find("Canvas_HUD");
            if (named != null)
            {
                Canvas existingNamed = named.GetComponent<Canvas>();
                if (existingNamed != null) return existingNamed;
            }

            Canvas anyCanvas = Object.FindObjectOfType<Canvas>();
            if (anyCanvas != null) return anyCanvas;

            var go = new GameObject("Canvas_HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return c;
        }

        private static void DisableLegacyStaticMinimap()
        {
            GameObject legacy = GameObject.Find("TopRight_Minimap");
            if (legacy != null && legacy.activeSelf)
            {
                legacy.SetActive(false);
                EditorUtility.SetDirty(legacy);
            }
        }

        private static MinimapUI BuildOrUpdateMinimapUI(
            Transform canvasTransform,
            MinimapCamera mmCam,
            RenderTexture rt,
            Sprite sqMask,
            Sprite sqFrame,
            Sprite cirMask,
            Sprite cirFrame)
        {
            GameObject panelGo = FindOrCreateChild(canvasTransform, "MinimapUI_Panel");
            RectTransform panelRt = GetOrAddComponent<RectTransform>(panelGo);
            panelRt.anchorMin = new Vector2(1f, 1f);
            panelRt.anchorMax = new Vector2(1f, 1f);
            panelRt.pivot = new Vector2(1f, 1f);
            panelRt.anchoredPosition = new Vector2(-24f, -20f);
            panelRt.sizeDelta = new Vector2(256f, 256f);

            // Background backing (rendered first / behind)
            GameObject bgGo = FindOrCreateChild(panelGo.transform, "Minimap_Background");
            StretchRect(GetOrAddComponent<RectTransform>(bgGo), 8f);
            Image bgImg = GetOrAddComponent<Image>(bgGo);
            bgImg.color = new Color(0.04f, 0.02f, 0.08f, 0.95f);
            bgImg.raycastTarget = false;

            // Mask container holding RawImage (rendered in front of background, behind frame)
            GameObject maskGo = FindOrCreateChild(panelGo.transform, "Minimap_Mask");
            StretchRect(GetOrAddComponent<RectTransform>(maskGo), 8f);
            Image maskImg = GetOrAddComponent<Image>(maskGo);
            maskImg.sprite = sqMask;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            Mask maskComp = GetOrAddComponent<Mask>(maskGo);
            maskComp.showMaskGraphic = false;

            GameObject rawGo = FindOrCreateChild(maskGo.transform, "Minimap_RawImage");
            StretchRect(GetOrAddComponent<RectTransform>(rawGo), 0f);
            RawImage rawImg = GetOrAddComponent<RawImage>(rawGo);
            rawImg.texture = rt;
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            // Decorative frame rendered on top of the RawImage border
            GameObject frameGo = FindOrCreateChild(panelGo.transform, "Minimap_Frame");
            StretchRect(GetOrAddComponent<RectTransform>(frameGo), 0f);
            Image frameImg = GetOrAddComponent<Image>(frameGo);
            frameImg.sprite = sqFrame;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;

            // Small '[M] World Map' caption and +/- zoom buttons underneath the minimap frame
            GameObject labelGo = FindOrCreateChild(panelGo.transform, "Txt_MinimapHint");
            RectTransform labelRt = GetOrAddComponent<RectTransform>(labelGo);
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0f, 0f);
            labelRt.pivot = new Vector2(0f, 1f);
            labelRt.anchoredPosition = new Vector2(4f, -6f);
            labelRt.sizeDelta = new Vector2(180f, 24f);
            Text hintTxt = GetOrAddComponent<Text>(labelGo);
            hintTxt.text = "[M] World Map";
            hintTxt.font = GetSafeBuiltinFont();
            hintTxt.fontSize = 15;
            hintTxt.fontStyle = FontStyle.Bold;
            hintTxt.alignment = TextAnchor.MiddleLeft;
            hintTxt.color = new Color(0.88f, 0.80f, 1f, 0.95f);
            hintTxt.raycastTarget = false;

            Button zoomOutBtn = CreateSmallMinimapButton(panelGo.transform, "Btn_MinimapZoomOut", "-", new Vector2(-34f, -6f));
            Button zoomInBtn = CreateSmallMinimapButton(panelGo.transform, "Btn_MinimapZoomIn", "+", new Vector2(-4f, -6f));

            // Guarantee deterministic draw order: Background -> Mask/RawImage -> Frame -> Caption/Buttons
            bgGo.transform.SetSiblingIndex(0);
            maskGo.transform.SetSiblingIndex(1);
            frameGo.transform.SetSiblingIndex(2);
            labelGo.transform.SetSiblingIndex(3);
            zoomOutBtn.transform.SetSiblingIndex(4);
            zoomInBtn.transform.SetSiblingIndex(5);

            MinimapUI ui = GetOrAddComponent<MinimapUI>(panelGo);
            ui.Configure(rawImg, maskImg, frameImg, mmCam, sqMask, sqFrame, cirMask, cirFrame);
            ui.SetZoomButtons(zoomInBtn, zoomOutBtn);
            EditorUtility.SetDirty(panelGo);
            return ui;
        }

        private static void BuildOrUpdateFullMapOverlay(
            Transform canvasTransform,
            GameObject systemRoot,
            Camera fullCam,
            RenderTexture fullRt,
            MinimapUI miniUi,
            Vector2 mapCenter,
            float orthoSize,
            Sprite frameSprite)
        {
            GameObject overlayGo = FindOrCreateChild(canvasTransform, "FullMap_Overlay");
            StretchRect(GetOrAddComponent<RectTransform>(overlayGo), 0f);
            Image dimImg = GetOrAddComponent<Image>(overlayGo);
            dimImg.color = new Color(0.02f, 0.01f, 0.05f, 0.84f);
            dimImg.raycastTarget = true;

            GameObject windowGo = FindOrCreateChild(overlayGo.transform, "FullMap_Window");
            RectTransform winRt = GetOrAddComponent<RectTransform>(windowGo);
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.anchoredPosition = Vector2.zero;
            winRt.sizeDelta = new Vector2(1280f, 520f);
            Image winBg = GetOrAddComponent<Image>(windowGo);
            winBg.sprite = frameSprite;
            winBg.type = Image.Type.Simple;
            winBg.color = new Color(0.16f, 0.10f, 0.25f, 0.98f);

            GameObject mapRawGo = FindOrCreateChild(windowGo.transform, "FullMap_RawImage");
            StretchRect(GetOrAddComponent<RectTransform>(mapRawGo), 16f);
            RawImage mapRaw = GetOrAddComponent<RawImage>(mapRawGo);
            mapRaw.texture = fullRt;
            mapRaw.color = Color.white;

            GameObject titleGo = FindOrCreateChild(windowGo.transform, "Txt_FullMapTitle");
            RectTransform titleRt = GetOrAddComponent<RectTransform>(titleGo);
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 0f);
            titleRt.anchoredPosition = new Vector2(0f, 10f);
            titleRt.sizeDelta = new Vector2(700f, 38f);
            Text titleTxt = GetOrAddComponent<Text>(titleGo);
            titleTxt.text = "WORLD MAP  —  PRESS [M] OR [ESC] TO CLOSE";
            titleTxt.font = GetSafeBuiltinFont();
            titleTxt.fontSize = 22;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.92f, 0.86f, 1f, 1f);

            GameObject legendGo = FindOrCreateChild(windowGo.transform, "Txt_FullMapLegend");
            RectTransform legRt = GetOrAddComponent<RectTransform>(legendGo);
            legRt.anchorMin = new Vector2(0.5f, 0f);
            legRt.anchorMax = new Vector2(0.5f, 0f);
            legRt.pivot = new Vector2(0.5f, 1f);
            legRt.anchoredPosition = new Vector2(0f, -10f);
            legRt.sizeDelta = new Vector2(900f, 32f);
            Text legTxt = GetOrAddComponent<Text>(legendGo);
            legTxt.text = "Cyan: Aether   |   Red: Enemy   |   Crimson Crown: Boss   |   Violet: Portal   |   Green: Checkpoint";
            legTxt.font = GetSafeBuiltinFont();
            legTxt.fontSize = 17;
            legTxt.alignment = TextAnchor.MiddleCenter;
            legTxt.color = new Color(0.82f, 0.78f, 0.94f, 0.95f);

            FullMapController controller = GetOrAddComponent<FullMapController>(systemRoot);
            controller.Configure(overlayGo, mapRaw, fullCam, miniUi, mapCenter, orthoSize);
            overlayGo.transform.SetAsLastSibling();
            overlayGo.SetActive(false);
            EditorUtility.SetDirty(overlayGo);
            EditorUtility.SetDirty(controller);
        }

        private static void AttachSceneIcons(
            GameObject playerObj,
            Sprite playerSpr,
            Sprite enemySpr,
            Sprite bossSpr,
            Sprite portalSpr,
            Sprite chestSpr,
            Sprite checkpointSpr)
        {
            if (playerObj != null)
            {
                MinimapIcon icon = GetOrAddComponent<MinimapIcon>(playerObj);
                icon.Configure(MinimapIconType.Player, playerSpr, Color.white, 1.65f);
                EditorUtility.SetDirty(playerObj);
            }

            foreach (GameObject go in Object.FindObjectsOfType<GameObject>(true))
            {
                if (go == null) continue;
                string lower = go.name.ToLowerInvariant();
                if (lower.Contains("portalarch") || lower == "portal")
                {
                    MinimapIcon icon = GetOrAddComponent<MinimapIcon>(go);
                    icon.Configure(MinimapIconType.Portal, portalSpr, Color.white, 1.85f);
                    EditorUtility.SetDirty(go);
                }
                else if (lower.Contains("chest"))
                {
                    MinimapIcon icon = GetOrAddComponent<MinimapIcon>(go);
                    icon.Configure(MinimapIconType.Chest, chestSpr, Color.white, 1.45f);
                    EditorUtility.SetDirty(go);
                }
                else if (lower.Contains("checkpoint"))
                {
                    MinimapIcon icon = GetOrAddComponent<MinimapIcon>(go);
                    icon.Configure(MinimapIconType.Checkpoint, checkpointSpr, Color.white, 1.45f);
                    EditorUtility.SetDirty(go);
                }
            }

            foreach (DemonEnemy enemy in Object.FindObjectsOfType<DemonEnemy>(true))
            {
                if (enemy == null) continue;
                string lower = enemy.gameObject.name.ToLowerInvariant();
                bool isBoss = lower.Contains("boss") || lower.Contains("king") || lower.Contains("queen");
                MinimapIcon icon = GetOrAddComponent<MinimapIcon>(enemy.gameObject);
                icon.Configure(
                    isBoss ? MinimapIconType.Boss : MinimapIconType.Enemy,
                    isBoss ? bossSpr : enemySpr,
                    Color.white,
                    isBoss ? 2.4f : 1.25f);
                EditorUtility.SetDirty(enemy.gameObject);
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static GameObject FindOrCreateRootObject(string objName)
        {
            GameObject go = GameObject.Find(objName);
            return go != null ? go : new GameObject(objName);
        }

        private static GameObject FindOrCreateChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static RectTransform StretchRect(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        private static Button CreateSmallMinimapButton(Transform parent, string name, string label, Vector2 anchoredPos)
        {
            GameObject btnGo = FindOrCreateChild(parent, name);
            RectTransform rt = GetOrAddComponent<RectTransform>(btnGo);
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(26f, 24f);

            Image bg = GetOrAddComponent<Image>(btnGo);
            bg.color = new Color(0.14f, 0.08f, 0.24f, 0.94f);
            Button btn = GetOrAddComponent<Button>(btnGo);
            btn.targetGraphic = bg;

            GameObject txtGo = FindOrCreateChild(btnGo.transform, "Txt_Label");
            StretchRect(GetOrAddComponent<RectTransform>(txtGo), 0f);
            Text txt = GetOrAddComponent<Text>(txtGo);
            txt.text = label;
            txt.font = GetSafeBuiltinFont();
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.92f, 0.86f, 1f, 1f);
            txt.raycastTarget = false;

            return btn;
        }

        private static Font GetSafeBuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f != null) return f;
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
