using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>Inline currency icons for legacy uGUI Text (2026-12-04, Docs/UI/home-hud-art/notes.md: "$" / "KC" become the
    /// Gold / Diamond icons everywhere). MetaText.Sym writes an invisible placeholder glyph whose vertex colour is a marker
    /// (alpha 0, so the glyph and any Outline / Shadow copy of it never show); this mesh effect finds the marker glyphs and
    /// an Image icon is laid over each one. Works with rich text, wrapping, best fit and any font size, and needs no TMP.
    /// Icons are pooled children (not saved, made at play), always active and hidden with scale 0, so nothing is enabled
    /// or re-sprited inside the graphic rebuild loop.</summary>
    [RequireComponent(typeof(Text))]
    public class InlineIconText : BaseMeshEffect
    {
        /// <summary>Placeholder glyph: wide enough for the icon (about 0.9 em in bold Arial).</summary>
        public const string Glyph = "W";
        /// <summary>Marker colours (Color32, alpha 0). Index = icon kind.</summary>
        /// <summary>0 Gold, 1 Diamond, 2 upgrade Stone, 3 upgrade Recipe (stone / recipe: plan_2026-12-05_todo.md 5, gear-tier-art).</summary>
        public static readonly Color32[] Marker = { new Color32(1, 2, 3, 0), new Color32(1, 2, 4, 0), new Color32(1, 2, 5, 0), new Color32(1, 2, 6, 0) };
        public static readonly string[] MarkerHex = { "#01020300", "#01020400", "#01020500", "#01020600" };
        public static readonly string[] SpritePath =
            { "SlotFive/Home/T_SF_Icon_Gold", "SlotFive/Home/T_SF_Icon_Diamond", "SlotFive/Meta/T_SF_Icon_Stone_64", "SlotFive/Meta/T_SF_Icon_Recipe_64" };

        [Tooltip("Icon size as a multiple of the placeholder glyph height (cap height).")]
        public float sizeOfGlyph = 1.6f;
        [Tooltip("Icon offset in font-size units (x right, y up).")]
        public Vector2 offset = new Vector2(0f, 0.02f);

        private struct Spot { public int kind; public Vector2 center; public float size; }
        private readonly List<Spot> _spots = new List<Spot>();
        private readonly List<RectTransform>[] _pool = { new List<RectTransform>(), new List<RectTransform>(), new List<RectTransform>(), new List<RectTransform>() };
        private static Sprite[] _sprites;
        private bool _dirty;
        private readonly List<UIVertex> _verts = new List<UIVertex>();

        /// <summary>Rich text for an icon of the given kind (0 Gold, 1 Diamond, 2 Stone, 3 Recipe).</summary>
        public static string Token(int kind) => $"<color={MarkerHex[kind]}>{Glyph}</color>";

        private static Sprite IconSprite(int kind)
        {
            if (_sprites == null) _sprites = new Sprite[SpritePath.Length];
            if (_sprites[kind] == null) _sprites[kind] = Resources.Load<Sprite>(SpritePath[kind]);
            return _sprites[kind];
        }

        private static int KindOf(Color32 c)
        {
            if (c.a != 0) return -1;
            for (int k = 0; k < Marker.Length; k++)
                if (c.r == Marker[k].r && c.g == Marker[k].g && c.b == Marker[k].b) return k;
            return -1;
        }

        /// <summary>Finds the marker glyphs: each run of consecutive marker vertices is one glyph (quad or triangle
        /// stream, whatever effect ran before). Public static so EditMode tests can check it without a canvas.</summary>
        public static List<(int kind, Rect rect)> FindMarkers(List<UIVertex> verts)
        {
            var found = new List<(int, Rect)>();
            int i = 0;
            while (i < verts.Count)
            {
                int k = KindOf(verts[i].color);
                if (k < 0) { i++; continue; }
                Vector2 min = verts[i].position, max = verts[i].position;
                int j = i + 1;
                while (j < verts.Count && KindOf(verts[j].color) == k)
                {
                    min = Vector2.Min(min, verts[j].position); max = Vector2.Max(max, verts[j].position);
                    j++;
                }
                // QA đợt D: a lone degenerate vertex (0 x 0) can carry a marker colour; only a whole glyph quad (>= 4 vertices,
                // non-zero area) is a marker, otherwise a stray icon appears (seen over "max Lv100" in English)
                var rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                if (j - i >= 4 && rect.width > 0.01f && rect.height > 0.01f) found.Add((k, rect));
                i = j;
            }
            return found;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            _spots.Clear();
            _verts.Clear();
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); _verts.Add(v); }
            var text = (Text)graphic;
            float em = text != null ? (text.resizeTextForBestFit ? text.cachedTextGenerator.fontSizeUsedForBestFit : text.fontSize) : 16f;
            foreach (var (kind, r) in FindMarkers(_verts))
                _spots.Add(new Spot { kind = kind, center = r.center + offset * em, size = Mathf.Max(r.height, em * 0.6f) * sizeOfGlyph });
            _dirty = true;
            if (Application.isPlaying) Place(false);     // transform only: no Graphic is dirtied inside the rebuild loop
        }

        /// <summary>LateUpdate runs before the canvas rebuild of the same frame: the pool is grown here for the text set
        /// this frame, so ModifyMesh can place every icon on the first frame.</summary>
        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Prewarm();
            if (_dirty) Place(true);
        }

        private string _scanned;

        private void Prewarm()
        {
            var text = graphic as Text;
            if (text == null || ReferenceEquals(text.text, _scanned)) return;
            _scanned = text.text;
            if (string.IsNullOrEmpty(_scanned)) return;
            for (int k = 0; k < MarkerHex.Length; k++)
            {
                int n = 0, at = 0;
                while ((at = _scanned.IndexOf(MarkerHex[k], at, System.StringComparison.Ordinal)) >= 0) { n++; at++; }
                while (_pool[k].Count < n) _pool[k].Add(MakeIcon(k));
            }
        }

        /// <summary>Text set while hidden: make its icons now (outside the rebuild), so they show on the first frame.</summary>
        protected override void OnEnable()
        {
            base.OnEnable();
            if (Application.isPlaying) Prewarm();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _dirty = true;
        }

        /// <summary>Lays the pooled icons over the spots; grows the pool only outside the rebuild (grow = true).</summary>
        private void Place(bool grow)
        {
            var used = new int[_pool.Length];
            bool missing = false;
            foreach (var s in _spots)
            {
                var pool = _pool[s.kind];
                if (used[s.kind] >= pool.Count)
                {
                    if (!grow) { missing = true; continue; }
                    pool.Add(MakeIcon(s.kind));
                }
                var rt = pool[used[s.kind]++];
                rt.localPosition = new Vector3(s.center.x, s.center.y, 0f);
                rt.localScale = Vector3.one * (s.size / 100f);
            }
            for (int k = 0; k < _pool.Length; k++)
                for (int i = used[k]; i < _pool[k].Count; i++)
                    if (_pool[k][i] != null) _pool[k][i].localScale = Vector3.zero;
            _dirty = missing;
        }

        private RectTransform MakeIcon(int kind)
        {
            var go = new GameObject("InlineIcon" + kind, typeof(RectTransform), typeof(Image));
            go.hideFlags = HideFlags.DontSave;
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(100f, 100f);
            rt.localScale = Vector3.zero;
            var img = go.GetComponent<Image>();
            img.sprite = IconSprite(kind);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }
    }
}
