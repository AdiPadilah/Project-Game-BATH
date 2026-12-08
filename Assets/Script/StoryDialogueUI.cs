using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// StoryDialogueUI — Sistem dialog visual-novel & kilas balik (flashback) reusable
/// untuk StoryScene (Aether Kecil), Stage1_Prologue, dan GameScene.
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
            AccentColor = accentColor ?? new Color(0.72f, 0.45f, 1.0f, 1f);
            IsFlashbackTint = isFlashbackTint;
            CenterCGResource = centerCGResource;
            VoicePitch = voicePitch;
        }
    }

    public static StoryDialogueUI Instance { get; private set; }
    public bool IsPlaying { get; private set; }

    private Canvas dialogueCanvas;
    private GameObject rootPanel;
    private Image flashbackVignette;
    private GameObject centerCGFrame;
    private Image centerCGImage;
    private RectTransform centerCGRT;

    private GameObject dialogueBox;
    private GameObject portraitFrame;
    private Image portraitBorder;
    private Image portraitImg;
    private RectTransform portraitRT;
    private RectTransform textAreaRT;

    private Image speakerPillBg;
    private TMP_Text txtSpeaker;
    private TMP_Text txtSubtitle;
    private TMP_Text txtBody;
    private TMP_Text txtContinuePrompt;

    private TMP_FontAsset tmpFont;
    private Sprite modalSprite;
    private Sprite btnSprite;
    private Sprite vignetteSprite;
    private AudioClip sfxBlip;
    private AudioClip sfxClick;
    private AudioSource audioSource;

    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private bool advanceRequested = false;
    private bool skipRequested = false;
    private string lastPortraitKey = "";
    private string lastCGKey = "";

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
        tmpFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        modalSprite = Resources.Load<Sprite>("UI/panel_fantasy_modal");
        btnSprite = Resources.Load<Sprite>("UI/btn_fantasy_normal");
        vignetteSprite = Resources.Load<Sprite>("UI/screen_vignette");
        sfxBlip = Resources.Load<AudioClip>("Audio/sfx_dialogue_blip");
        if (sfxBlip == null) sfxBlip = Resources.Load<AudioClip>("Audio/ui_hover");
        sfxClick = Resources.Load<AudioClip>("Audio/ui_click");
    }

    private Sprite GetCachedSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (spriteCache.TryGetValue(path, out Sprite s)) return s;
        s = Resources.Load<Sprite>(path);
        spriteCache[path] = s;
        return s;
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
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        rootPanel = new GameObject("DialogueRoot", typeof(RectTransform));
        rootPanel.transform.SetParent(cgo.transform, false);
        var rootRT = rootPanel.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;

        // 1. Flashback Screen Vignette Overlay
        var vigGo = new GameObject("FlashbackVignette", typeof(RectTransform), typeof(Image));
        vigGo.transform.SetParent(rootPanel.transform, false);
        var vrt = vigGo.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        flashbackVignette = vigGo.GetComponent<Image>();
        if (vignetteSprite != null) flashbackVignette.sprite = vignetteSprite;
        flashbackVignette.color = new Color(0.55f, 0.35f, 0.90f, 0f);
        flashbackVignette.raycastTarget = false;

        // 2. Invisible full-screen click catcher (allows click anywhere to advance text)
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

        // 3. Center Memory CG Card (optional per line)
        centerCGFrame = new GameObject("CenterCGFrame", typeof(RectTransform), typeof(Image));
        centerCGFrame.transform.SetParent(rootPanel.transform, false);
        centerCGRT = centerCGFrame.GetComponent<RectTransform>();
        centerCGRT.anchorMin = new Vector2(0.5f, 0.5f);
        centerCGRT.anchorMax = new Vector2(0.5f, 0.5f);
        centerCGRT.pivot = new Vector2(0.5f, 0.5f);
        centerCGRT.anchoredPosition = new Vector2(0f, 125f);
        centerCGRT.sizeDelta = new Vector2(460f, 300f);

        var cgBg = centerCGFrame.GetComponent<Image>();
        cgBg.color = new Color(0.08f, 0.05f, 0.16f, 0.94f);
        cgBg.raycastTarget = false;
        var cgOutline = centerCGFrame.AddComponent<Outline>();
        cgOutline.effectColor = new Color(0.88f, 0.68f, 1f, 0.92f);
        cgOutline.effectDistance = new Vector2(2.5f, -2.5f);

        var cgImgGo = new GameObject("CenterCGImage", typeof(RectTransform), typeof(Image));
        cgImgGo.transform.SetParent(centerCGFrame.transform, false);
        var cgImgRT = cgImgGo.GetComponent<RectTransform>();
        cgImgRT.anchorMin = Vector2.zero;
        cgImgRT.anchorMax = Vector2.one;
        cgImgRT.offsetMin = new Vector2(12f, 12f);
        cgImgRT.offsetMax = new Vector2(-12f, -12f);
        centerCGImage = cgImgGo.GetComponent<Image>();
        centerCGImage.preserveAspect = true;
        centerCGImage.raycastTarget = false;
        centerCGFrame.SetActive(false);

        // 4. Bottom Dialogue Box
        dialogueBox = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image));
        dialogueBox.transform.SetParent(rootPanel.transform, false);
        var dRT = dialogueBox.GetComponent<RectTransform>();
        dRT.anchorMin = new Vector2(0.5f, 0f);
        dRT.anchorMax = new Vector2(0.5f, 0f);
        dRT.pivot = new Vector2(0.5f, 0f);
        dRT.anchoredPosition = new Vector2(0f, 26f);
        dRT.sizeDelta = new Vector2(1140f, 224f);

        var dbImg = dialogueBox.GetComponent<Image>();
        if (modalSprite != null)
        {
            dbImg.sprite = modalSprite;
            dbImg.type = Image.Type.Sliced;
        }
        dbImg.color = new Color(0.06f, 0.04f, 0.13f, 0.96f);
        var dbOut = dialogueBox.AddComponent<Outline>();
        dbOut.effectColor = new Color(0.75f, 0.45f, 1f, 0.78f);
        dbOut.effectDistance = new Vector2(1.5f, -1.5f);

        CreateGoldDivider(dialogueBox.transform, 1f);
        CreateGoldDivider(dialogueBox.transform, 0f);

        // Portrait Frame (Left)
        portraitFrame = new GameObject("PortraitFrame", typeof(RectTransform), typeof(Image));
        portraitFrame.transform.SetParent(dialogueBox.transform, false);
        var pfRT = portraitFrame.GetComponent<RectTransform>();
        pfRT.anchorMin = new Vector2(0f, 0.5f);
        pfRT.anchorMax = new Vector2(0f, 0.5f);
        pfRT.pivot = new Vector2(0f, 0.5f);
        pfRT.anchoredPosition = new Vector2(22f, 0f);
        pfRT.sizeDelta = new Vector2(174f, 174f);
        portraitBorder = portraitFrame.GetComponent<Image>();
        portraitBorder.color = new Color(0.11f, 0.07f, 0.22f, 0.95f);
        var pfOut = portraitFrame.AddComponent<Outline>();
        pfOut.effectColor = new Color(0.95f, 0.78f, 0.35f, 0.90f);
        pfOut.effectDistance = new Vector2(1.6f, -1.6f);

        var pImgGo = new GameObject("PortraitImg", typeof(RectTransform), typeof(Image));
        pImgGo.transform.SetParent(portraitFrame.transform, false);
        portraitRT = pImgGo.GetComponent<RectTransform>();
        portraitRT.anchorMin = Vector2.zero;
        portraitRT.anchorMax = Vector2.one;
        portraitRT.offsetMin = new Vector2(6f, 6f);
        portraitRT.offsetMax = new Vector2(-6f, -6f);
        portraitImg = pImgGo.GetComponent<Image>();
        portraitImg.preserveAspect = true;
        portraitImg.raycastTarget = false;

        // Text Area Container
        var textAreaGo = new GameObject("TextArea", typeof(RectTransform));
        textAreaGo.transform.SetParent(dialogueBox.transform, false);
        textAreaRT = textAreaGo.GetComponent<RectTransform>();
        textAreaRT.anchorMin = Vector2.zero;
        textAreaRT.anchorMax = Vector2.one;
        textAreaRT.offsetMin = new Vector2(216f, 16f);
        textAreaRT.offsetMax = new Vector2(-24f, -16f);

        // Speaker Name Pill
        var pillGo = new GameObject("SpeakerPill", typeof(RectTransform), typeof(Image));
        pillGo.transform.SetParent(textAreaGo.transform, false);
        var pRT = pillGo.GetComponent<RectTransform>();
        pRT.anchorMin = new Vector2(0f, 1f);
        pRT.anchorMax = new Vector2(0f, 1f);
        pRT.pivot = new Vector2(0f, 1f);
        pRT.anchoredPosition = new Vector2(0f, 0f);
        pRT.sizeDelta = new Vector2(280f, 34f);

        speakerPillBg = pillGo.GetComponent<Image>();
        if (btnSprite != null)
        {
            speakerPillBg.sprite = btnSprite;
            speakerPillBg.type = Image.Type.Sliced;
        }
        speakerPillBg.color = new Color(0.55f, 0.25f, 0.85f, 0.95f);

        txtSpeaker = CreateTMP(pillGo.transform, "TxtSpeaker", 15f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        txtSpeaker.rectTransform.anchorMin = Vector2.zero;
        txtSpeaker.rectTransform.anchorMax = Vector2.one;
        txtSpeaker.rectTransform.offsetMin = new Vector2(10f, 0f);
        txtSpeaker.rectTransform.offsetMax = new Vector2(-10f, 0f);
        txtSpeaker.characterSpacing = 1.5f;

        // Subtitle next to speaker pill
        txtSubtitle = CreateTMP(textAreaGo.transform, "TxtSubtitle", 14f, FontStyles.Italic, new Color(0.86f, 0.80f, 0.98f, 0.92f), TextAlignmentOptions.Left);
        txtSubtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        txtSubtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        txtSubtitle.rectTransform.pivot = new Vector2(0f, 1f);
        txtSubtitle.rectTransform.anchoredPosition = new Vector2(294f, -4f);
        txtSubtitle.rectTransform.sizeDelta = new Vector2(-420f, 28f);

        // Skip Button top-right of dialogue box
        var skipGo = new GameObject("BtnSkipDialogue", typeof(RectTransform), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(textAreaGo.transform, false);
        var sRT = skipGo.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(1f, 1f);
        sRT.anchorMax = new Vector2(1f, 1f);
        sRT.pivot = new Vector2(1f, 1f);
        sRT.anchoredPosition = Vector2.zero;
        sRT.sizeDelta = new Vector2(118f, 30f);

        var sImg = skipGo.GetComponent<Image>();
        if (btnSprite != null)
        {
            sImg.sprite = btnSprite;
            sImg.type = Image.Type.Sliced;
        }
        sImg.color = new Color(0.22f, 0.14f, 0.34f, 0.92f);
        skipGo.GetComponent<Button>().onClick.AddListener(() => skipRequested = true);

        var skipTxt = CreateTMP(skipGo.transform, "Lbl", 11.5f, FontStyles.Bold, new Color(0.95f, 0.88f, 0.65f, 1f), TextAlignmentOptions.Center);
        skipTxt.rectTransform.anchorMin = Vector2.zero;
        skipTxt.rectTransform.anchorMax = Vector2.one;
        skipTxt.rectTransform.offsetMin = Vector2.zero;
        skipTxt.rectTransform.offsetMax = Vector2.zero;
        skipTxt.text = "LEWATI [TAB]";

        // Body Text
        txtBody = CreateTMP(textAreaGo.transform, "TxtBody", 20f, FontStyles.Normal, new Color(0.98f, 0.96f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
        txtBody.rectTransform.anchorMin = Vector2.zero;
        txtBody.rectTransform.anchorMax = Vector2.one;
        txtBody.rectTransform.offsetMin = new Vector2(4f, 32f);
        txtBody.rectTransform.offsetMax = new Vector2(-8f, -46f);
        txtBody.enableAutoSizing = true;
        txtBody.fontSizeMin = 15f;
        txtBody.fontSizeMax = 21f;
        txtBody.lineSpacing = 4f;
        txtBody.richText = true;

        // Continue Prompt bottom-right
        txtContinuePrompt = CreateTMP(textAreaGo.transform, "TxtContinue", 13f, FontStyles.Bold, new Color(1f, 0.86f, 0.38f, 1f), TextAlignmentOptions.Right);
        txtContinuePrompt.rectTransform.anchorMin = new Vector2(0f, 0f);
        txtContinuePrompt.rectTransform.anchorMax = new Vector2(1f, 0f);
        txtContinuePrompt.rectTransform.pivot = new Vector2(1f, 0f);
        txtContinuePrompt.rectTransform.anchoredPosition = new Vector2(0f, 0f);
        txtContinuePrompt.rectTransform.sizeDelta = new Vector2(0f, 24f);
        txtContinuePrompt.text = "▶  Lanjut [SPASI / KLIK]";

        rootPanel.SetActive(false);
    }

    private void CreateGoldDivider(Transform parent, float anchorY)
    {
        var line = new GameObject("GoldDivider", typeof(RectTransform), typeof(Image));
        line.transform.SetParent(parent, false);
        var rt = line.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, anchorY);
        rt.anchorMax = new Vector2(1f, anchorY);
        rt.pivot = new Vector2(0.5f, anchorY);
        rt.sizeDelta = new Vector2(0f, 2.5f);
        rt.anchoredPosition = Vector2.zero;
        var img = line.GetComponent<Image>();
        img.color = new Color(0.98f, 0.78f, 0.32f, 0.88f);
        img.raycastTarget = false;
    }

    private TMP_Text CreateTMP(Transform parent, string name, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) t.font = tmpFont;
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

        if (txtContinuePrompt != null && txtContinuePrompt.gameObject.activeSelf)
        {
            float pulse = 0.52f + 0.48f * Mathf.Sin(Time.unscaledTime * 5.2f);
            Color c = txtContinuePrompt.color;
            c.a = pulse;
            txtContinuePrompt.color = c;
        }
    }

    public IEnumerator PlayDialogueSequence(IList<DialogueLine> lines, GameSceneManager mgr = null, bool manageCutsceneControl = false)
    {
        if (lines == null || lines.Count == 0) yield break;

        while (IsPlaying) yield return null;

        IsPlaying = true;
        skipRequested = false;
        advanceRequested = false;
        lastPortraitKey = "";
        lastCGKey = "";

        if (manageCutsceneControl && mgr != null)
            mgr.BeginEndingCutscene();

        rootPanel.SetActive(true);
        yield return null; // Flush input key from triggering frame

        for (int i = 0; i < lines.Count; i++)
        {
            if (skipRequested) break;
            yield return RunSingleLineRoutine(lines[i]);
        }

        if (centerCGFrame != null) centerCGFrame.SetActive(false);
        if (flashbackVignette != null) flashbackVignette.color = new Color(0.55f, 0.35f, 0.90f, 0f);
        rootPanel.SetActive(false);

        if (manageCutsceneControl && mgr != null)
            mgr.EndCutsceneControl();

        IsPlaying = false;
    }

    private IEnumerator RunSingleLineRoutine(DialogueLine line)
    {
        advanceRequested = false;

        // Speaker & colors
        txtSpeaker.text = string.IsNullOrEmpty(line.Speaker) ? "NARASI" : line.Speaker.ToUpper();
        speakerPillBg.color = line.AccentColor;
        txtSubtitle.text = line.Subtitle ?? "";

        // Portrait
        Sprite portSpr = GetCachedSprite(line.PortraitResource);
        if (portSpr != null)
        {
            portraitFrame.SetActive(true);
            portraitImg.sprite = portSpr;
            textAreaRT.offsetMin = new Vector2(216f, 16f);
            if (lastPortraitKey != line.PortraitResource)
            {
                lastPortraitKey = line.PortraitResource;
                StartCoroutine(PopScaleRoutine(portraitRT, 0.86f, 1.0f, 0.16f));
            }
        }
        else
        {
            portraitFrame.SetActive(false);
            textAreaRT.offsetMin = new Vector2(28f, 16f);
            lastPortraitKey = "";
        }

        // Optional Center Memory CG Card
        Sprite cgSpr = GetCachedSprite(line.CenterCGResource);
        if (cgSpr != null)
        {
            centerCGFrame.SetActive(true);
            centerCGImage.sprite = cgSpr;
            if (lastCGKey != line.CenterCGResource)
            {
                lastCGKey = line.CenterCGResource;
                StartCoroutine(PopScaleRoutine(centerCGRT, 0.92f, 1.0f, 0.22f));
            }
        }
        else
        {
            centerCGFrame.SetActive(false);
            lastCGKey = "";
        }

        // Flashback Vignette
        if (flashbackVignette != null)
        {
            flashbackVignette.color = line.IsFlashbackTint
                ? new Color(0.62f, 0.36f, 0.96f, 0.45f)
                : new Color(0.04f, 0.02f, 0.08f, 0.22f);
        }

        // Rich-text-safe typewriter
        txtContinuePrompt.gameObject.SetActive(false);
        string full = line.Text ?? "";
        txtBody.text = "";

        int visibleCharCount = 0;
        float charDelay = 0.022f;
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

            txtBody.text = full.Substring(0, idx + 1);
            visibleCharCount++;

            if (visibleCharCount % 3 == 1 && !char.IsWhiteSpace(full[idx]))
                PlayVoiceBlip(line.VoicePitch);

            float waited = 0f;
            while (waited < charDelay)
            {
                if (skipRequested) yield break;
                if (advanceRequested)
                {
                    advanceRequested = false;
                    idx = full.Length; // Finish immediately
                    break;
                }
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        txtBody.text = full;
        txtContinuePrompt.gameObject.SetActive(true);

        // Wait for click / Space / Enter
        advanceRequested = false;
        while (!advanceRequested && !skipRequested)
            yield return null;

        if (!skipRequested && sfxClick != null && audioSource != null)
            audioSource.PlayOneShot(sfxClick, 0.45f);
    }

    private void PlayVoiceBlip(float pitch)
    {
        if (sfxBlip == null || audioSource == null) return;
        audioSource.pitch = Mathf.Clamp(pitch + Random.Range(-0.04f, 0.04f), 0.7f, 1.5f);
        audioSource.PlayOneShot(sfxBlip, 0.16f);
    }

    private IEnumerator PopScaleRoutine(RectTransform rt, float from, float to, float duration)
    {
        if (rt == null) yield break;
        float t = 0f;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.SmoothStep(from, to, Mathf.Clamp01(t / duration));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (rt != null) rt.localScale = new Vector3(to, to, 1f);
    }
}
