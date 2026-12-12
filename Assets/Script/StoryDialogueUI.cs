using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// StoryDialogueUI - Sistem kotak dialog RPG 2D klasik (bingkai kayu/batu & piksel)
/// untuk StoryScene, Stage1_Prologue, dan GameScene.
/// </summary>
public class StoryDialogueUI : MonoBehaviour
{
    public struct DialogueLine
    {
        public string Speaker;
        public string Subtitle;
        public string Text;
        public string PortraitResource;
        public string CenterCGResource;
        public Color AccentColor;
        public bool IsFlashbackTint;
        public float VoicePitch;

        public DialogueLine(
            string speaker,
            string text,
            string portraitResource = null,
            string subtitle = "",
            Color? accentColor = null,
            bool isFlashbackTint = false,
            string centerCGResource = null,
            float voicePitch = 1.0f)
        {
            Speaker = speaker;
            Text = text;
            PortraitResource = portraitResource;
            Subtitle = subtitle;
            AccentColor = accentColor ?? new Color(0.92f, 0.80f, 0.56f, 1f);
            IsFlashbackTint = isFlashbackTint;
            CenterCGResource = centerCGResource;
            VoicePitch = voicePitch;
        }
    }

    public static StoryDialogueUI Instance { get; private set; }
    public bool IsPlaying { get; private set; }

    private static readonly Color WarmParchmentText = new Color(0.95f, 0.92f, 0.86f, 1f);
    private static readonly Color WarmCreamGold = new Color(0.95f, 0.87f, 0.68f, 1f);
    private static readonly Color MutedStoneLabel = new Color(0.76f, 0.71f, 0.64f, 0.95f);
    private static readonly Color SubtleHintColor = new Color(0.62f, 0.57f, 0.50f, 0.88f);
    private static readonly Regex RichColorTagRegex = new Regex("</?color(?:=[^>]*)?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private Canvas dialogueCanvas;
    private GameObject rootPanel;
    private Image screenDimVignette;

    private GameObject dialogueBox;
    private GameObject nameTabGo;
    private Image nameTabBg;
    private RectTransform nameTabRT;
    private TMP_Text txtSpeaker;

    private GameObject locationTabGo;
    private TMP_Text txtLocation;

    private TMP_Text txtBody;
    private GameObject continueGroup;
    private RectTransform arrowRT;
    private Vector2 arrowBasePos;

    private TMP_FontAsset rpgFont;
    private TMP_FontAsset fallbackFont;
    private Sprite boxSprite;
    private Sprite nameTabSprite;
    private Sprite hudStripSprite;
    private Sprite nextArrowSprite;
    private Sprite vignetteSprite;
    private AudioClip sfxBlip;
    private AudioClip sfxClick;
    private AudioSource audioSource;

    private bool advanceRequested;
    private bool skipRequested;

    public static StoryDialogueUI EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindFirstObjectByType<StoryDialogueUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var go = new GameObject("StoryDialogueUI_Manager");
        Instance = go.AddComponent<StoryDialogueUI>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        LoadResources();
        BuildUI();
    }

    private void LoadResources()
    {
        rpgFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF");
        fallbackFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (rpgFont == null) rpgFont = fallbackFont;

        boxSprite = Resources.Load<Sprite>("UI/rpg_dialogue_box")
                 ?? Resources.Load<Sprite>("UI/panel_fantasy_modal");
        nameTabSprite = Resources.Load<Sprite>("UI/rpg_name_tab")
                     ?? Resources.Load<Sprite>("UI/btn_fantasy_normal");
        hudStripSprite = Resources.Load<Sprite>("UI/rpg_hud_strip")
                      ?? Resources.Load<Sprite>("UI/btn_fantasy_normal");
        nextArrowSprite = Resources.Load<Sprite>("UI/rpg_arrow_next");
        vignetteSprite = Resources.Load<Sprite>("UI/screen_vignette");

        sfxBlip = Resources.Load<AudioClip>("Audio/sfx_dialogue_blip");
        if (sfxBlip == null) sfxBlip = Resources.Load<AudioClip>("Audio/ui_hover");
        sfxClick = Resources.Load<AudioClip>("Audio/ui_click");
    }

    private void BuildUI()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var cgo = new GameObject("Canvas_StoryDialogue");
        cgo.transform.SetParent(transform, false);
        dialogueCanvas = cgo.AddComponent<Canvas>();
        dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        dialogueCanvas.sortingOrder = 190;

        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        rootPanel = new GameObject("DialogueRoot", typeof(RectTransform));
        rootPanel.transform.SetParent(cgo.transform, false);
        var rootRT = rootPanel.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;

        // 1. Vignette tepi layar tipis & natural (tanpa kabut ungu menutupi dunia pixel)
        var vigGo = new GameObject("EdgeVignette", typeof(RectTransform), typeof(Image));
        vigGo.transform.SetParent(rootPanel.transform, false);
        var vrt = vigGo.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        screenDimVignette = vigGo.GetComponent<Image>();
        if (vignetteSprite != null) screenDimVignette.sprite = vignetteSprite;
        screenDimVignette.color = new Color(0.05f, 0.04f, 0.04f, 0f);
        screenDimVignette.raycastTarget = false;

        // 2. Click-anywhere catcher untuk memajukan dialog
        var clickCatcher = new GameObject("ClickCatcher", typeof(RectTransform), typeof(Image), typeof(Button));
        clickCatcher.transform.SetParent(rootPanel.transform, false);
        var ccrt = clickCatcher.GetComponent<RectTransform>();
        ccrt.anchorMin = Vector2.zero;
        ccrt.anchorMax = Vector2.one;
        ccrt.offsetMin = Vector2.zero;
        ccrt.offsetMax = Vector2.zero;
        clickCatcher.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var ccBtn = clickCatcher.GetComponent<Button>();
        ccBtn.transition = Selectable.Transition.None;
        ccBtn.onClick.AddListener(() => advanceRequested = true);

        // 3. Kotak Dialog RPG Utama (bawah-tengah, bingkai kayu & kuningan klasik)
        dialogueBox = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image));
        dialogueBox.transform.SetParent(rootPanel.transform, false);
        var dRT = dialogueBox.GetComponent<RectTransform>();
        dRT.anchorMin = new Vector2(0.5f, 0f);
        dRT.anchorMax = new Vector2(0.5f, 0f);
        dRT.pivot = new Vector2(0.5f, 0f);
        dRT.anchoredPosition = new Vector2(0f, 26f);
        dRT.sizeDelta = new Vector2(1040f, 178f);

        var dbImg = dialogueBox.GetComponent<Image>();
        if (boxSprite != null)
        {
            dbImg.sprite = boxSprite;
            dbImg.type = Image.Type.Sliced;
            dbImg.color = Color.white;
        }
        else
        {
            dbImg.color = new Color(0.11f, 0.10f, 0.11f, 0.95f);
        }

        // 4. Papan Nama Pembicara menempel rapi di tepi kiri atas bingkai dialog
        nameTabGo = new GameObject("SpeakerNameTab", typeof(RectTransform), typeof(Image));
        nameTabGo.transform.SetParent(dialogueBox.transform, false);
        nameTabRT = nameTabGo.GetComponent<RectTransform>();
        nameTabRT.anchorMin = new Vector2(0f, 1f);
        nameTabRT.anchorMax = new Vector2(0f, 1f);
        nameTabRT.pivot = new Vector2(0f, 0f);
        nameTabRT.anchoredPosition = new Vector2(26f, -6f);

        nameTabBg = nameTabGo.GetComponent<Image>();
        if (nameTabSprite != null)
        {
            nameTabBg.sprite = nameTabSprite;
            nameTabBg.type = Image.Type.Sliced;
            nameTabBg.color = Color.white;
        }
        else
        {
            nameTabBg.color = new Color(0.16f, 0.13f, 0.12f, 0.97f);
        }
        nameTabBg.raycastTarget = false;

        var hlg = nameTabGo.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(22, 22, 6, 8);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var csf = nameTabGo.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        txtSpeaker = CreateTMP(nameTabGo.transform, "TxtSpeaker", 26f, FontStyles.Normal, WarmCreamGold, TextAlignmentOptions.Center);
        txtSpeaker.enableWordWrapping = false;
        var spShadow = txtSpeaker.gameObject.AddComponent<Shadow>();
        spShadow.effectColor = new Color(0.06f, 0.04f, 0.04f, 0.92f);
        spShadow.effectDistance = new Vector2(1.5f, -1.5f);

        // 5. Tag Lokasi tenang di tepi kanan atas bingkai (di luar area teks agar tidak bentrok)
        locationTabGo = new GameObject("LocationTab", typeof(RectTransform), typeof(Image));
        locationTabGo.transform.SetParent(dialogueBox.transform, false);
        var locRT = locationTabGo.GetComponent<RectTransform>();
        locRT.anchorMin = new Vector2(1f, 1f);
        locRT.anchorMax = new Vector2(1f, 1f);
        locRT.pivot = new Vector2(1f, 0f);
        locRT.anchoredPosition = new Vector2(-26f, -3f);

        var locImg = locationTabGo.GetComponent<Image>();
        if (hudStripSprite != null)
        {
            locImg.sprite = hudStripSprite;
            locImg.type = Image.Type.Sliced;
            locImg.color = new Color(1f, 1f, 1f, 0.92f);
        }
        else
        {
            locImg.color = new Color(0.11f, 0.10f, 0.11f, 0.88f);
        }
        locImg.raycastTarget = false;

        var locHlg = locationTabGo.AddComponent<HorizontalLayoutGroup>();
        locHlg.padding = new RectOffset(16, 16, 4, 5);
        locHlg.childAlignment = TextAnchor.MiddleCenter;
        locHlg.childControlWidth = true;
        locHlg.childControlHeight = true;
        locHlg.childForceExpandWidth = false;
        locHlg.childForceExpandHeight = false;

        var locCsf = locationTabGo.AddComponent<ContentSizeFitter>();
        locCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        locCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        txtLocation = CreateTMP(locationTabGo.transform, "TxtLocation", 19f, FontStyles.Normal, MutedStoneLabel, TextAlignmentOptions.Center);
        txtLocation.enableWordWrapping = false;

        // 6. Isi Teks Dialog Utama
        txtBody = CreateTMP(dialogueBox.transform, "TxtBody", 28f, FontStyles.Normal, WarmParchmentText, TextAlignmentOptions.TopLeft);
        txtBody.rectTransform.anchorMin = Vector2.zero;
        txtBody.rectTransform.anchorMax = Vector2.one;
        txtBody.rectTransform.offsetMin = new Vector2(36f, 44f);
        txtBody.rectTransform.offsetMax = new Vector2(-38f, -24f);
        txtBody.enableAutoSizing = true;
        txtBody.fontSizeMin = 22f;
        txtBody.fontSizeMax = 29f;
        txtBody.lineSpacing = 8f;
        var bodyShadow = txtBody.gameObject.AddComponent<Shadow>();
        bodyShadow.effectColor = new Color(0.05f, 0.04f, 0.04f, 0.85f);
        bodyShadow.effectDistance = new Vector2(1.5f, -1.5f);

        // 7. Tombol Lewati diskret di pojok kiri bawah kotak
        var skipGo = new GameObject("BtnSkipDialogue", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Button));
        skipGo.transform.SetParent(dialogueBox.transform, false);
        var sRT = skipGo.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0f, 0f);
        sRT.anchorMax = new Vector2(0f, 0f);
        sRT.pivot = new Vector2(0f, 0f);
        sRT.anchoredPosition = new Vector2(36f, 20f);
        sRT.sizeDelta = new Vector2(140f, 24f);

        var skipTmp = skipGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) skipTmp.font = rpgFont;
        skipTmp.fontSize = 18f;
        skipTmp.color = SubtleHintColor;
        skipTmp.alignment = TextAlignmentOptions.Left;
        skipTmp.text = "Lewati [Tab]";

        var skipBtn = skipGo.GetComponent<Button>();
        skipBtn.transition = Selectable.Transition.None;
        skipBtn.onClick.AddListener(() => skipRequested = true);

        // 8. Kursor Panah Lanjut RPG di pojok kanan bawah
        continueGroup = new GameObject("ContinueCursor", typeof(RectTransform));
        continueGroup.transform.SetParent(dialogueBox.transform, false);
        var cgRT = continueGroup.GetComponent<RectTransform>();
        cgRT.anchorMin = new Vector2(1f, 0f);
        cgRT.anchorMax = new Vector2(1f, 0f);
        cgRT.pivot = new Vector2(1f, 0f);
        cgRT.anchoredPosition = new Vector2(-30f, 20f);
        cgRT.sizeDelta = new Vector2(150f, 22f);

        var hintTxt = CreateTMP(continueGroup.transform, "TxtNextHint", 18f, FontStyles.Normal, SubtleHintColor, TextAlignmentOptions.Right);
        hintTxt.rectTransform.anchorMin = Vector2.zero;
        hintTxt.rectTransform.anchorMax = Vector2.one;
        hintTxt.rectTransform.offsetMin = Vector2.zero;
        hintTxt.rectTransform.offsetMax = new Vector2(-26f, 0f);
        hintTxt.text = "Spasi / Klik";

        if (nextArrowSprite != null)
        {
            var arrGo = new GameObject("PixelArrow", typeof(RectTransform), typeof(Image));
            arrGo.transform.SetParent(continueGroup.transform, false);
            arrowRT = arrGo.GetComponent<RectTransform>();
            arrowRT.anchorMin = new Vector2(1f, 0.5f);
            arrowRT.anchorMax = new Vector2(1f, 0.5f);
            arrowRT.pivot = new Vector2(1f, 0.5f);
            arrowRT.sizeDelta = new Vector2(18f, 14f);
            arrowBasePos = new Vector2(0f, -1f);
            arrowRT.anchoredPosition = arrowBasePos;

            var arrImg = arrGo.GetComponent<Image>();
            arrImg.sprite = nextArrowSprite;
            arrImg.preserveAspect = true;
            arrImg.raycastTarget = false;
        }
        else
        {
            hintTxt.rectTransform.offsetMax = Vector2.zero;
            hintTxt.text = "Lanjut [Spasi]";
        }

        rootPanel.SetActive(false);
    }

    private TMP_Text CreateTMP(Transform parent, string name, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) t.font = rpgFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    private void Update()
    {
        if (!IsPlaying) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            advanceRequested = true;
        else if (Input.GetKeyDown(KeyCode.Tab))
            skipRequested = true;

        if (continueGroup != null && continueGroup.activeSelf && arrowRT != null)
        {
            float step = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5.5f)) * 2f;
            arrowRT.anchoredPosition = arrowBasePos + new Vector2(0f, step);
        }
    }

    public IEnumerator PlayDialogueSequence(
        IList<DialogueLine> lines,
        GameSceneManager mgr = null,
        bool manageCutsceneControl = false,
        System.Action<int> onLineStarted = null)
    {
        if (lines == null || lines.Count == 0) yield break;

        var filtered = new List<DialogueLine>(lines.Count);
        for (int i = 0; i < lines.Count; i++)
        {
            string sp = lines[i].Speaker != null ? lines[i].Speaker.Trim() : "";
            if (string.IsNullOrEmpty(sp) || sp.Equals("NARASI", System.StringComparison.OrdinalIgnoreCase))
                continue;
            filtered.Add(lines[i]);
        }
        if (filtered.Count == 0) yield break;

        while (IsPlaying) yield return null;

        IsPlaying = true;
        skipRequested = false;
        advanceRequested = false;

        if (manageCutsceneControl && mgr != null)
            mgr.BeginEndingCutscene();

        rootPanel.SetActive(true);
        yield return null; // Buang input tombol di frame pemicu

        for (int i = 0; i < filtered.Count; i++)
        {
            if (skipRequested) break;
            onLineStarted?.Invoke(i);
            yield return RunSingleLineRoutine(filtered[i]);
        }

        if (screenDimVignette != null)
            screenDimVignette.color = new Color(0.05f, 0.04f, 0.04f, 0f);
        rootPanel.SetActive(false);

        if (manageCutsceneControl && mgr != null)
            mgr.EndCutsceneControl();

        IsPlaying = false;
    }

    public IEnumerator AskChoice(
        string speaker,
        string promptText,
        string location,
        Color accentColor,
        string[] options,
        System.Action<int> onChosen)
    {
        if (options == null || options.Length == 0)
        {
            onChosen?.Invoke(0);
            yield break;
        }
        while (IsPlaying) yield return null;

        IsPlaying = true;
        skipRequested = false;
        advanceRequested = false;
        rootPanel.SetActive(true);
        yield return null;

        string speakerDisplay = FormatSpeakerName(speaker);
        txtSpeaker.text = SanitizeRpgText(speakerDisplay);
        txtSpeaker.color = Color.Lerp(WarmCreamGold, accentColor, 0.30f);
        LayoutRebuilder.ForceRebuildLayoutImmediate(nameTabRT);

        string cleanLoc = SanitizeRpgText(location ?? "").Trim();
        if (locationTabGo != null)
        {
            bool showLoc = !string.IsNullOrEmpty(cleanLoc);
            locationTabGo.SetActive(showLoc);
            if (showLoc)
            {
                txtLocation.text = cleanLoc;
                LayoutRebuilder.ForceRebuildLayoutImmediate(locationTabGo.GetComponent<RectTransform>());
            }
        }
        if (screenDimVignette != null)
            screenDimVignette.color = new Color(0.04f, 0.03f, 0.04f, 0.14f);
        if (continueGroup != null) continueGroup.SetActive(false);

        Vector2 origOffsetMin = txtBody.rectTransform.offsetMin;
        txtBody.rectTransform.offsetMin = new Vector2(36f, 68f);
        txtBody.text = SanitizeRpgText(promptText ?? "");

        var choiceContainer = new GameObject("ChoiceGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        choiceContainer.transform.SetParent(dialogueBox.transform, false);
        var ccRT = choiceContainer.GetComponent<RectTransform>();
        ccRT.anchorMin = new Vector2(0.5f, 0f);
        ccRT.anchorMax = new Vector2(0.5f, 0f);
        ccRT.pivot = new Vector2(0.5f, 0f);
        ccRT.anchoredPosition = new Vector2(0f, 18f);
        ccRT.sizeDelta = new Vector2(940f, 44f);
        var hlg = choiceContainer.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 22f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        int chosen = -1;
        int hoverIdx = 0;
        var btnBgs = new Image[options.Length];
        var btnLbls = new TMP_Text[options.Length];
        for (int i = 0; i < options.Length; i++)
        {
            int capIdx = i;
            var bGo = new GameObject("ChoiceBtn_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            bGo.transform.SetParent(choiceContainer.transform, false);
            var img = bGo.GetComponent<Image>();
            if (hudStripSprite != null) { img.sprite = hudStripSprite; img.type = Image.Type.Sliced; }
            img.color = capIdx == 0 ? new Color(1.0f, 0.94f, 0.78f, 1f) : new Color(0.84f, 0.80f, 0.76f, 0.92f);
            btnBgs[i] = img;

            var lbl = CreateTMP(bGo.transform, "Lbl", 21f, FontStyles.Normal, WarmCreamGold, TextAlignmentOptions.Center);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = new Vector2(10f, 2f);
            lbl.rectTransform.offsetMax = new Vector2(-10f, -2f);
            lbl.text = SanitizeRpgText($"[{capIdx + 1}] {options[capIdx]}");
            btnLbls[i] = lbl;

            bGo.GetComponent<Button>().onClick.AddListener(() => chosen = capIdx);
        }

        while (chosen < 0)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) chosen = 0;
            else if (options.Length >= 2 && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))) chosen = 1;
            else if (options.Length >= 3 && (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))) chosen = 2;
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                hoverIdx = (hoverIdx - 1 + options.Length) % options.Length;
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                hoverIdx = (hoverIdx + 1) % options.Length;
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
                chosen = hoverIdx;
            else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
                chosen = options.Length - 1;

            for (int i = 0; i < options.Length; i++)
            {
                bool sel = (i == hoverIdx);
                if (btnBgs[i] != null) btnBgs[i].color = sel ? new Color(1.0f, 0.94f, 0.78f, 1f) : new Color(0.82f, 0.78f, 0.75f, 0.88f);
                if (btnLbls[i] != null) btnLbls[i].color = sel ? WarmCreamGold : MutedStoneLabel;
            }
            yield return null;
        }

        if (sfxClick != null && audioSource != null)
            audioSource.PlayOneShot(sfxClick, 0.45f);

        Destroy(choiceContainer);
        txtBody.rectTransform.offsetMin = origOffsetMin;
        if (screenDimVignette != null)
            screenDimVignette.color = new Color(0.05f, 0.04f, 0.04f, 0f);
        rootPanel.SetActive(false);
        IsPlaying = false;
        onChosen?.Invoke(chosen);
    }

    private IEnumerator RunSingleLineRoutine(DialogueLine line)
    {
        advanceRequested = false;

        string speakerDisplay = FormatSpeakerName(line.Speaker);
        txtSpeaker.text = SanitizeRpgText(speakerDisplay);
        txtSpeaker.color = Color.Lerp(WarmCreamGold, line.AccentColor, 0.30f);
        LayoutRebuilder.ForceRebuildLayoutImmediate(nameTabRT);

        string cleanLoc = SanitizeRpgText(line.Subtitle ?? "").Trim();
        if (locationTabGo != null)
        {
            bool showLoc = !string.IsNullOrEmpty(cleanLoc);
            locationTabGo.SetActive(showLoc);
            if (showLoc)
            {
                txtLocation.text = cleanLoc;
                LayoutRebuilder.ForceRebuildLayoutImmediate(locationTabGo.GetComponent<RectTransform>());
            }
        }

        if (screenDimVignette != null)
        {
            screenDimVignette.color = line.IsFlashbackTint
                ? new Color(0.05f, 0.04f, 0.04f, 0.18f)
                : new Color(0.04f, 0.03f, 0.04f, 0.05f);
        }

        if (continueGroup != null) continueGroup.SetActive(false);

        string full = SanitizeRpgText(line.Text ?? "");
        txtBody.text = "";

        int visibleCharCount = 0;
        const float baseDelay = 0.023f;
        for (int idx = 0; idx < full.Length; idx++)
        {
            if (skipRequested) yield break;
            if (advanceRequested)
            {
                advanceRequested = false;
                break;
            }

            if (full[idx] == '<')
            {
                int close = full.IndexOf('>', idx);
                if (close > idx)
                {
                    idx = close;
                    txtBody.text = full.Substring(0, idx + 1);
                    continue;
                }
            }

            char ch = full[idx];
            txtBody.text = full.Substring(0, idx + 1);
            visibleCharCount++;

            if (visibleCharCount % 3 == 1 && !char.IsWhiteSpace(ch))
                PlayVoiceBlip(line.VoicePitch);

            float waitTarget = baseDelay;
            if (ch == ',' || ch == ';') waitTarget += 0.05f;
            else if (ch == '.' || ch == '!' || ch == '?') waitTarget += 0.11f;

            float waited = 0f;
            while (waited < waitTarget)
            {
                if (skipRequested) yield break;
                if (advanceRequested)
                {
                    advanceRequested = false;
                    idx = full.Length;
                    break;
                }
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        txtBody.text = full;
        if (continueGroup != null) continueGroup.SetActive(true);

        advanceRequested = false;
        while (!advanceRequested && !skipRequested)
            yield return null;

        if (!skipRequested && sfxClick != null && audioSource != null)
            audioSource.PlayOneShot(sfxClick, 0.40f);
    }

    private void PlayVoiceBlip(float pitch)
    {
        if (sfxBlip == null || audioSource == null) return;
        audioSource.pitch = Mathf.Clamp(pitch + Random.Range(-0.04f, 0.04f), 0.72f, 1.45f);
        audioSource.PlayOneShot(sfxBlip, 0.11f);
    }

    public static string FormatSpeakerName(string rawSpeaker)
    {
        if (string.IsNullOrEmpty(rawSpeaker)) return "";
        string s = rawSpeaker.Trim();
        s = Regex.Replace(s, @"\s*\((?:KECIL|GEMA INGATAN|MASA LALU)\)", "", RegexOptions.IgnoreCase).Trim();

        bool allUpper = true;
        bool hasLetter = false;
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsLetter(s[i]))
            {
                hasLetter = true;
                if (!char.IsUpper(s[i])) { allUpper = false; break; }
            }
        }
        if (hasLetter && allUpper)
            s = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());

        return s;
    }

    public static string SanitizeRpgText(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string s = RichColorTagRegex.Replace(raw, "");
        s = s.Replace(" — ", " - ")
             .Replace("—", ", ")
             .Replace(" – ", " - ")
             .Replace("–", "-")
             .Replace("…", "...")
             .Replace('“', '"')
             .Replace('”', '"')
             .Replace('‘', '\'')
             .Replace('’', '\'')
             .Replace("✦", "")
             .Replace("•", "-")
             .Replace("▶", "")
             .Replace("►", "")
             .Replace("◄", "");
        return s.Trim();
    }
}
