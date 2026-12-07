using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Membangun otomatis seluruh 247+ sprite objek 2.5D (pohon, rumah runtuh, batu nisan,
/// pilar patah, gerbang, kristal, lentera, kabut, kunang-kunang) beserta BoxCollider2D
/// pada alas masing-masing objek serta YSortSprite agar karakter bisa lewat belakang/depan
/// secara alami (bukan gambar datar gepeng).
/// </summary>
public class LevelMapBuilder : MonoBehaviour
{
    [Serializable]
    public class PropEntry
    {
        public string name;
        public string sprite;
        public float x;
        public float y;
        public float scale;
        public bool flipX;
        public float cw;
        public float ch;
        public float cox;
        public float coy;
        public float footOffset;
        public int orderOffset;
        public string anim;
    }

    [Serializable]
    private class LayoutData
    {
        public PropEntry[] props = Array.Empty<PropEntry>();
    }

    private struct AnimatedProp
    {
        public Transform tr;
        public SpriteRenderer sr;
        public Vector3 basePos;
        public Color baseColor;
        public string kind;
        public float phase;
    }

    private readonly List<AnimatedProp> animatedProps = new List<AnimatedProp>();

    private void Awake()
    {
        if (transform.Find("MapProps_Auto") == null)
        {
            BuildAllProps();
        }
        else
        {
            CacheAnimatedProps();
        }
    }

    private void CacheAnimatedProps()
    {
        animatedProps.Clear();
        Transform root = transform.Find("MapProps_Auto");
        if (root == null) return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform ch = root.GetChild(i);
            string n = ch.name;
            string kind = "";
            if (n.Contains("_Firefly_")) kind = "firefly";
            else if (n.Contains("_Fog_")) kind = "fog";
            else if (n.Contains("_Brazier_") || n.Contains("_Torch_") || n.Contains("_Lantern_")) kind = "flicker";

            if (!string.IsNullOrEmpty(kind))
            {
                var sr = ch.GetComponent<SpriteRenderer>();
                animatedProps.Add(new AnimatedProp
                {
                    tr = ch,
                    sr = sr,
                    basePos = ch.localPosition,
                    baseColor = sr != null ? sr.color : Color.white,
                    kind = kind,
                    phase = (i * 0.73f) % (Mathf.PI * 2f)
                });
            }
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || animatedProps.Count == 0) return;

        float t = Time.time;
        for (int i = 0; i < animatedProps.Count; i++)
        {
            var ap = animatedProps[i];
            if (ap.tr == null) continue;

            if (ap.kind == "firefly")
            {
                float ox = Mathf.Sin(t * 1.4f + ap.phase) * 0.35f;
                float oy = Mathf.Cos(t * 1.9f + ap.phase * 1.3f) * 0.22f;
                ap.tr.localPosition = ap.basePos + new Vector3(ox, oy, 0f);
                if (ap.sr != null)
                {
                    float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * 3.1f + ap.phase));
                    ap.sr.color = new Color(ap.baseColor.r, ap.baseColor.g, ap.baseColor.b, pulse);
                }
            }
            else if (ap.kind == "fog")
            {
                float drift = Mathf.Sin(t * 0.32f + ap.phase) * 0.45f;
                ap.tr.localPosition = ap.basePos + new Vector3(drift, 0f, 0f);
            }
            else if (ap.kind == "flicker" && ap.sr != null)
            {
                float f = 0.92f + 0.08f * Mathf.Sin(t * 13.5f + ap.phase) * Mathf.Cos(t * 7.2f);
                ap.sr.color = new Color(f, f * 0.97f, 1f, ap.baseColor.a);
            }
        }
    }

    [ContextMenu("Rebuild 7-Area Map Props")]
    public void BuildAllProps()
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>("Stage1/level_map_layout");
        if (jsonAsset == null)
        {
            Debug.LogWarning("[LevelMapBuilder] Missing Resources/Stage1/level_map_layout.json");
            return;
        }

        LayoutData data = JsonUtility.FromJson<LayoutData>(jsonAsset.text);
        if (data == null || data.props == null) return;

        Transform existing = transform.Find("MapProps_Auto");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject rootGo = new GameObject("MapProps_Auto");
        rootGo.transform.SetParent(transform, false);

        var spriteCache = new Dictionary<string, Sprite>();
        int built = 0;

        foreach (PropEntry p in data.props)
        {
            if (string.IsNullOrEmpty(p.sprite)) continue;
            if (!spriteCache.TryGetValue(p.sprite, out Sprite spr))
            {
                spr = Resources.Load<Sprite>("Stage1/" + p.sprite);
                spriteCache[p.sprite] = spr;
            }
            if (spr == null) continue;

            GameObject go = new GameObject(p.name);
            go.transform.SetParent(rootGo.transform, false);
            go.transform.localPosition = new Vector3(p.x, p.y, 0f);
            float sc = p.scale > 0.001f ? p.scale : 1f;
            go.transform.localScale = new Vector3(sc, sc, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.flipX = p.flipX;

            var ysort = go.AddComponent<YSortSprite>();
            ysort.Configure(p.footOffset, p.orderOffset, false);

            if (p.cw > 0.01f && p.ch > 0.01f)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.offset = new Vector2(p.cox, p.coy);
                col.size = new Vector2(p.cw, p.ch);
            }

            built++;
        }

        CacheAnimatedProps();
        Debug.Log($"[LevelMapBuilder] Built {built} Y-sorted 2.5D sprites & colliders.");
    }

#if UNITY_EDITOR
    [MenuItem("Tools/REBUILD 7-AREA LEVEL PROPS")]
    private static void RebuildMenuCommand()
    {
        var env = GameObject.Find("Environment_Courtyard");
        if (env == null)
        {
            Debug.LogWarning("[LevelMapBuilder] Environment_Courtyard tidak ditemukan di scene aktif!");
            return;
        }
        var builder = env.GetComponent<LevelMapBuilder>();
        if (builder == null) builder = env.AddComponent<LevelMapBuilder>();
        builder.BuildAllProps();
        EditorSceneManager.MarkSceneDirty(env.scene);
    }
#endif
}
