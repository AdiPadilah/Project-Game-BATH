using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickMeUp
{
    public struct HeroAnimFrames
    {
        public Sprite[] downWalk;
        public Sprite[] rightWalk;
        public Sprite[] upWalk;
        public Sprite[] atkFrames;
        public Sprite skillFrame;
        public Sprite[] sleepFrames;
        public Sprite[] eatFrames;
        public Sprite[] happyFrames;
        public Sprite[] angryFrames;
        public Sprite[] sitFrames;
        public Sprite[] talkFrames;
    }

    public static class PickMeUpUIHelper
    {
        private static TMP_FontAsset _cachedFont;
        private static Sprite _panelSpr, _btnNorm, _btnHover, _btnPress, _starGold, _starEmpty, _solidSpr;
        private static readonly Dictionary<string, HeroAnimFrames> _heroAnimCache = new Dictionary<string, HeroAnimFrames>();

        public static TMP_FontAsset Font
        {
            get
            {
                if (_cachedFont == null)
                    _cachedFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                return _cachedFont;
            }
        }

        public static Sprite SolidSprite
        {
            get
            {
                if (_solidSpr == null)
                    _solidSpr = Resources.Load<Sprite>("Story/Childhood/Env/solid_white_4x4");
                if (_solidSpr == null)
                {
                    var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var cs = new Color[16];
                    for (int i = 0; i < 16; i++) cs[i] = Color.white;
                    t.SetPixels(cs); t.Apply();
                    _solidSpr = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                }
                return _solidSpr;
            }
        }

        public static void EnsureFantasySprites()
        {
            if (_panelSpr  == null) _panelSpr  = Resources.Load<Sprite>("UI/panel_fantasy_modal");
            if (_btnNorm   == null) _btnNorm   = Resources.Load<Sprite>("UI/btn_fantasy_normal");
            if (_btnHover  == null) _btnHover  = Resources.Load<Sprite>("UI/btn_fantasy_hover");
            if (_btnPress  == null) _btnPress  = Resources.Load<Sprite>("UI/btn_fantasy_pressed");
            if (_starGold  == null) _starGold  = Resources.Load<Sprite>("UI/ui_star_gold");
            if (_starEmpty == null) _starEmpty = Resources.Load<Sprite>("UI/ui_star_empty");
        }

        public static Sprite StarGold  { get { EnsureFantasySprites(); return _starGold; } }
        public static Sprite StarEmpty { get { EnsureFantasySprites(); return _starEmpty; } }

        public static HeroAnimFrames GetHeroAnimFrames(string templateId)
        {
            if (_heroAnimCache.TryGetValue(templateId, out HeroAnimFrames cached))
                return cached;

            var f = new HeroAnimFrames
            {
                downWalk    = new Sprite[4],
                rightWalk   = new Sprite[4],
                upWalk      = new Sprite[4],
                atkFrames   = new Sprite[4],
                sleepFrames = new Sprite[2],
                eatFrames   = new Sprite[2],
                happyFrames = new Sprite[2],
                angryFrames = new Sprite[2],
                sitFrames   = new Sprite[2],
                talkFrames  = new Sprite[2]
            };

            if (!PickMeUpCatalog.Templates.TryGetValue(templateId, out HeroTemplateInfo tpl))
                tpl = PickMeUpCatalog.Templates["town_spear"];

            if (tpl.usesHubSheet && !string.IsNullOrEmpty(tpl.spritePrefix))
            {
                for (int i = 0; i < 4; i++)
                {
                    f.downWalk[i]  = Resources.Load<Sprite>(tpl.spritePrefix + "_down_"  + i);
                    f.rightWalk[i] = Resources.Load<Sprite>(tpl.spritePrefix + "_right_" + i);
                    f.atkFrames[i] = Resources.Load<Sprite>(tpl.spritePrefix + "_atk_"   + i);
                }
                Sprite up0 = Resources.Load<Sprite>(tpl.spritePrefix + "_up_0");
                Sprite up1 = Resources.Load<Sprite>(tpl.spritePrefix + "_up_1");
                Sprite up2 = Resources.Load<Sprite>(tpl.spritePrefix + "_up_2");
                Sprite up3 = Resources.Load<Sprite>(tpl.spritePrefix + "_up_3");
                f.upWalk[0] = up0 ?? f.downWalk[0];
                f.upWalk[1] = up1 ?? up0 ?? f.downWalk[1];
                f.upWalk[2] = up2 ?? up0 ?? f.downWalk[2];
                f.upWalk[3] = up3 ?? up1 ?? up0 ?? f.downWalk[3];
                f.skillFrame = Resources.Load<Sprite>(tpl.spritePrefix + "_skill_0") ?? f.atkFrames[1];
            }
            else if (!string.IsNullOrEmpty(tpl.townPrefix))
            {
                for (int i = 0; i < 4; i++)
                {
                    f.downWalk[i]  = Resources.Load<Sprite>(tpl.townPrefix + "_down_"  + i) ?? Resources.Load<Sprite>(tpl.townPrefix + "_down_0");
                    f.rightWalk[i] = Resources.Load<Sprite>(tpl.townPrefix + "_right_" + i) ?? f.downWalk[0];
                    f.upWalk[i]    = Resources.Load<Sprite>(tpl.townPrefix + "_up_"    + i) ?? f.downWalk[0];
                    f.atkFrames[i] = Resources.Load<Sprite>(tpl.townPrefix + "_action_" + i)
                                  ?? Resources.Load<Sprite>(tpl.townPrefix + "_work_" + (i % 2))
                                  ?? f.rightWalk[0];
                }
            }

            string lifeKey = templateId switch
            {
                "aether"        => "Hub/Heroes/Life/hero_aether",
                "scout_jenna"   => "Hub/Heroes/Life/hero_scout",
                "spear_velkist" => "Hub/Heroes/Life/hero_spear",
                "shield_bram"   => "Hub/Heroes/Life/hero_shield",
                "cleric_lyse"   => "Hub/Heroes/Life/hero_cleric",
                "town_spear"    => "Hub/Heroes/Life/town_spear",
                "town_scholar"  => "Hub/Heroes/Life/town_scholar",
                "town_shield"   => "Hub/Heroes/Life/town_shield",
                _               => ""
            };

            Sprite saluteFallback = !string.IsNullOrEmpty(tpl.townPrefix)
                ? (Resources.Load<Sprite>(tpl.townPrefix + "_work_0") ?? f.downWalk[0])
                : null;

            if (!string.IsNullOrEmpty(lifeKey))
            {
                Sprite s0 = Resources.Load<Sprite>(lifeKey + "_sleep_0");
                Sprite s1 = Resources.Load<Sprite>(lifeKey + "_sleep_1") ?? s0;
                f.sleepFrames[0] = s0 ?? f.downWalk[0];
                f.sleepFrames[1] = s1 ?? f.sleepFrames[0];

                Sprite e0 = Resources.Load<Sprite>(lifeKey + "_eat_0");
                Sprite e1 = Resources.Load<Sprite>(lifeKey + "_eat_1") ?? e0;
                f.eatFrames[0] = e0 ?? f.downWalk[0];
                f.eatFrames[1] = e1 ?? f.eatFrames[0];

                Sprite h0 = Resources.Load<Sprite>(lifeKey + "_happy_0") ?? saluteFallback;
                Sprite h1 = Resources.Load<Sprite>(lifeKey + "_happy_1") ?? h0 ?? f.downWalk[1];
                f.happyFrames[0] = h0 ?? f.downWalk[0];
                f.happyFrames[1] = h1 ?? f.happyFrames[0];

                Sprite a0 = Resources.Load<Sprite>(lifeKey + "_angry_0") ?? f.atkFrames[0];
                Sprite a1 = Resources.Load<Sprite>(lifeKey + "_angry_1") ?? a0 ?? f.atkFrames[1];
                f.angryFrames[0] = a0 ?? f.downWalk[0];
                f.angryFrames[1] = a1 ?? f.angryFrames[0];

                Sprite st0 = Resources.Load<Sprite>(lifeKey + "_sit_0") ?? f.eatFrames[0];
                Sprite st1 = Resources.Load<Sprite>(lifeKey + "_sit_1") ?? st0;
                f.sitFrames[0] = st0 ?? f.downWalk[0];
                f.sitFrames[1] = st1 ?? f.sitFrames[0];

                Sprite tk0 = Resources.Load<Sprite>(lifeKey + "_talk_0");
                Sprite tk1 = Resources.Load<Sprite>(lifeKey + "_talk_1");
                f.talkFrames[0] = tk0 ?? tk1 ?? f.rightWalk[0] ?? f.downWalk[0];
                f.talkFrames[1] = tk1 ?? tk0 ?? f.rightWalk[0] ?? f.downWalk[0];
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    f.sleepFrames[i] = f.downWalk[0];
                    f.eatFrames[i]   = f.downWalk[i];
                    f.happyFrames[i] = saluteFallback ?? f.downWalk[i];
                    f.angryFrames[i] = f.atkFrames[i] ?? f.downWalk[0];
                    f.sitFrames[i]   = f.downWalk[0];
                    f.talkFrames[i]  = f.rightWalk[i % 4] ?? f.downWalk[0];
                }
            }

            _heroAnimCache[templateId] = f;
            return f;
        }

        public static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgCol, bool useModalFrame = false)
        {
            EnsureFantasySprites();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = bgCol;
            if (useModalFrame && _panelSpr != null)
            {
                img.sprite = _panelSpr;
                img.type = Image.Type.Sliced;
            }
            else
            {
                img.sprite = SolidSprite;
            }
            return go;
        }

        public static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, Color col, TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = col;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color tintCol, UnityEngine.Events.UnityAction onClick, float fontSize = 16f)
        {
            EnsureFantasySprites();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = _btnNorm != null ? _btnNorm : SolidSprite;
            img.type = _btnNorm != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = tintCol;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (_btnHover != null && _btnPress != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                var ss = new SpriteState { highlightedSprite = _btnHover, pressedSprite = _btnPress, selectedSprite = _btnHover };
                btn.spriteState = ss;
            }
            if (onClick != null) btn.onClick.AddListener(onClick);

            var txt = CreateText(go.transform, "Lbl", label, fontSize, new Color(0.98f, 0.94f, 0.84f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 4f);
            txt.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -4f);
            return btn;
        }

        public static void CreateOutlineBorder(GameObject target, Color col, Vector2 dist)
        {
            var ol = target.AddComponent<Outline>();
            ol.effectColor = col;
            ol.effectDistance = dist;
        }

        public static void CreateStarRow(Transform parent, Vector2 anchoredPos, int rarity, int maxStars = 4, float starSize = 18f)
        {
            EnsureFantasySprites();
            var row = new GameObject("StarsRow");
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            float totalW = maxStars * (starSize + 2f);
            rt.sizeDelta = new Vector2(totalW, starSize);

            for (int i = 0; i < maxStars; i++)
            {
                var st = new GameObject("Star_" + i);
                st.transform.SetParent(row.transform, false);
                var srt = st.AddComponent<RectTransform>();
                srt.sizeDelta = new Vector2(starSize, starSize);
                srt.anchoredPosition = new Vector2(-totalW * 0.5f + starSize * 0.5f + i * (starSize + 2f), 0f);
                var img = st.AddComponent<Image>();
                img.sprite = (i < rarity) ? (_starGold ?? SolidSprite) : (_starEmpty ?? SolidSprite);
                img.color = (i < rarity) ? Color.white : new Color(0.45f, 0.42f, 0.50f, 0.6f);
                img.raycastTarget = false;
            }
        }
    }
}
