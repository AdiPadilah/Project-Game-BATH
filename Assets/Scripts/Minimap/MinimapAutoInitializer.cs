using UnityEngine;
using UnityEngine.UI;

namespace BornAfterTheEnd.Minimap
{
    /// <summary>
    /// Runtime safety initializer so the enlarged player-following minimap and [M] World Map
    /// appear automatically on Play even before running 'Tools > Setup Minimap' in Editor.
    /// Does nothing if MinimapCamera / MinimapUI are already configured in the scene.
    /// </summary>
    public static class MinimapAutoInitializer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMinimapAtRuntime()
        {
            // Skip if the scene already has our configured minimap system
            if (Object.FindObjectOfType<MinimapCamera>() != null || Object.FindObjectOfType<MinimapUI>() != null)
                return;

            // Only initialize in gameplay scenes that have Aether and a Canvas
            GameObject player = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
            if (player == null) return;

            GameObject canvasGo = GameObject.Find("Canvas_HUD");
            Canvas canvas = canvasGo != null ? canvasGo.GetComponent<Canvas>() : Object.FindObjectOfType<Canvas>();
            if (canvas == null) return;

            // Hide legacy static top-right bar if present
            GameObject legacy = GameObject.Find("TopRight_Minimap");
            if (legacy != null)
                legacy.SetActive(false);

            // Detect map center and bounds cleanly
            Vector2 mapCenter = Vector2.zero;
            Vector2 worldMin = new Vector2(-52f, -13f);
            Vector2 worldMax = new Vector2(36f, 13f);
            GameObject ground = GameObject.Find("Courtyard_Ground");
            if (ground != null)
            {
                SpriteRenderer sr = ground.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    Bounds b = sr.bounds;
                    mapCenter = b.center;
                    worldMin = b.min;
                    worldMax = b.max;
                }
            }

            // Build MinimapSystem + following MinimapCamera (zoom 7.5f)
            var systemRoot = new GameObject("MinimapSystem");
            var mmCamGo = new GameObject("MinimapCamera");
            mmCamGo.transform.SetParent(systemRoot.transform, false);
            mmCamGo.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
            Camera rawMmCam = mmCamGo.AddComponent<Camera>();
            rawMmCam.depth = -2;
            MinimapCamera mmFollow = mmCamGo.AddComponent<MinimapCamera>();
            mmFollow.SetTarget(player.transform);
            mmFollow.SetZoom(7.5f);

            // Build FullMapCamera
            var fullCamGo = new GameObject("FullMapCamera");
            fullCamGo.transform.SetParent(systemRoot.transform, false);
            Camera fullCam = fullCamGo.AddComponent<Camera>();
            fullCam.depth = -3;
            Vector2 halfSize = (worldMax - worldMin) * 0.5f;
            float rtAspect = 512f / 192f;
            float wideOrthoSize = Mathf.Max(halfSize.y + 1.5f, (halfSize.x + 2f) / rtAspect);
            fullCam.enabled = false;

            // Only attach Minimap layer icons & fog if 'Minimap' layer already exists
            if (LayerMask.NameToLayer(MinimapCamera.MinimapLayerName) >= 0)
            {
                systemRoot.AddComponent<MinimapDynamicTracker>();
                var fogGo = new GameObject("MinimapFogOfWar");
                fogGo.transform.SetParent(systemRoot.transform, false);
                fogGo.AddComponent<SpriteRenderer>();
                fogGo.AddComponent<MinimapFogOfWar>();
            }

            // Build Top-Right 256x256 MinimapUI panel
            MinimapUI miniUi = BuildRuntimeMinimapUI(canvas.transform, mmFollow);

            // Build [M] FullMap overlay
            BuildRuntimeFullMapOverlay(canvas.transform, systemRoot, fullCam, miniUi, mapCenter, wideOrthoSize);
        }

        private static MinimapUI BuildRuntimeMinimapUI(Transform canvasTr, MinimapCamera mmCam)
        {
            Sprite frameSprite = CreateBorderFrameSprite();
            Sprite maskSprite = CreateWhiteSquareSprite();

            var panelGo = new GameObject("MinimapUI_Panel", typeof(RectTransform));
            panelGo.transform.SetParent(canvasTr, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(1f, 1f);
            panelRt.anchorMax = new Vector2(1f, 1f);
            panelRt.pivot = new Vector2(1f, 1f);
            panelRt.anchoredPosition = new Vector2(-24f, -20f);
            panelRt.sizeDelta = new Vector2(256f, 256f);

            var bgGo = new GameObject("Minimap_Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(panelGo.transform, false);
            Stretch(bgGo.GetComponent<RectTransform>(), 8f);
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.02f, 0.08f, 0.95f);
            bgImg.raycastTarget = false;

            var maskGo = new GameObject("Minimap_Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.transform.SetParent(panelGo.transform, false);
            Stretch(maskGo.GetComponent<RectTransform>(), 8f);
            Image maskImg = maskGo.GetComponent<Image>();
            maskImg.sprite = maskSprite;
            maskImg.raycastTarget = false;
            maskGo.GetComponent<Mask>().showMaskGraphic = false;

            var rawGo = new GameObject("Minimap_RawImage", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(maskGo.transform, false);
            Stretch(rawGo.GetComponent<RectTransform>(), 0f);
            RawImage rawImg = rawGo.GetComponent<RawImage>();
            rawImg.raycastTarget = false;

            var frameGo = new GameObject("Minimap_Frame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(panelGo.transform, false);
            Stretch(frameGo.GetComponent<RectTransform>(), 0f);
            Image frameImg = frameGo.GetComponent<Image>();
            frameImg.sprite = frameSprite;
            frameImg.raycastTarget = false;

            var labelGo = new GameObject("Txt_MinimapHint", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(panelGo.transform, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0f, 0f);
            labelRt.pivot = new Vector2(0f, 1f);
            labelRt.anchoredPosition = new Vector2(4f, -6f);
            labelRt.sizeDelta = new Vector2(180f, 24f);
            Text hintTxt = labelGo.GetComponent<Text>();
            hintTxt.text = "[M] World Map";
            hintTxt.font = GetSafeFont();
            hintTxt.fontSize = 15;
            hintTxt.fontStyle = FontStyle.Bold;
            hintTxt.alignment = TextAnchor.MiddleLeft;
            hintTxt.color = new Color(0.88f, 0.80f, 1f, 0.95f);
            hintTxt.raycastTarget = false;

            Button zoomOut = CreateZoomButton(panelGo.transform, "Btn_MinimapZoomOut", "-", new Vector2(-34f, -6f));
            Button zoomIn = CreateZoomButton(panelGo.transform, "Btn_MinimapZoomIn", "+", new Vector2(-4f, -6f));

            MinimapUI ui = panelGo.AddComponent<MinimapUI>();
            ui.SetZoomButtons(zoomIn, zoomOut);
            ui.Configure(rawImg, maskImg, frameImg, mmCam, maskSprite, frameSprite, maskSprite, frameSprite);
            return ui;
        }

        private static void BuildRuntimeFullMapOverlay(
            Transform canvasTr,
            GameObject systemRoot,
            Camera fullCam,
            MinimapUI miniUi,
            Vector2 mapCenter,
            float orthoSize)
        {
            var overlayGo = new GameObject("FullMap_Overlay", typeof(RectTransform), typeof(Image));
            overlayGo.transform.SetParent(canvasTr, false);
            Stretch(overlayGo.GetComponent<RectTransform>(), 0f);
            Image dimImg = overlayGo.GetComponent<Image>();
            dimImg.color = new Color(0.02f, 0.01f, 0.05f, 0.84f);

            var winGo = new GameObject("FullMap_Window", typeof(RectTransform), typeof(Image));
            winGo.transform.SetParent(overlayGo.transform, false);
            RectTransform winRt = winGo.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(1280f, 520f);
            winGo.GetComponent<Image>().color = new Color(0.16f, 0.10f, 0.25f, 0.98f);

            var rawGo = new GameObject("FullMap_RawImage", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(winGo.transform, false);
            Stretch(rawGo.GetComponent<RectTransform>(), 16f);
            RawImage mapRaw = rawGo.GetComponent<RawImage>();

            var titleGo = new GameObject("Txt_FullMapTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(winGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 0f);
            titleRt.anchoredPosition = new Vector2(0f, 10f);
            titleRt.sizeDelta = new Vector2(700f, 38f);
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.text = "WORLD MAP  —  PRESS [M] OR [ESC] TO CLOSE";
            titleTxt.font = GetSafeFont();
            titleTxt.fontSize = 22;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.92f, 0.86f, 1f, 1f);

            FullMapController controller = systemRoot.AddComponent<FullMapController>();
            controller.Configure(overlayGo, mapRaw, fullCam, miniUi, mapCenter, orthoSize);
            overlayGo.SetActive(false);
        }

        private static Button CreateZoomButton(Transform parent, string name, string label, Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(26f, 24f);
            Image bg = go.GetComponent<Image>();
            bg.color = new Color(0.14f, 0.08f, 0.24f, 0.94f);
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;

            var txtGo = new GameObject("Txt_Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            Stretch(txtGo.GetComponent<RectTransform>(), 0f);
            Text txt = txtGo.GetComponent<Text>();
            txt.text = label;
            txt.font = GetSafeFont();
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.92f, 0.86f, 1f, 1f);
            txt.raycastTarget = false;
            return btn;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Font GetSafeFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Sprite CreateWhiteSquareSprite()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32[] cols = new Color32[256];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite CreateBorderFrameSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32 outer = new Color32(22, 12, 36, 255);
            Color32 mid = new Color32(118, 72, 185, 255);
            Color32 inner = new Color32(180, 130, 240, 255);
            Color32 clear = new Color32(0, 0, 0, 0);

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int dist = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                if (dist == 0) tex.SetPixel(x, y, outer);
                else if (dist == 1 || dist == 2) tex.SetPixel(x, y, mid);
                else if (dist == 3) tex.SetPixel(x, y, inner);
                else tex.SetPixel(x, y, clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
