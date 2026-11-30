using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Size / strength of one special-gem FX tier (art lead 2026-11-30: "fx của power và nova cần mạnh hơn, đổi màu và
    /// tăng độ dày lên theo từng loại"). Sizes in board cells, times in ms at normal speed (fast mode scales them).
    /// </summary>
    [Serializable]
    public sealed class SpecialFxTier
    {
        public string name;
        [Tooltip("Shockwave ring: final diameter in cells.")]
        [Range(0f, 20f)] public float ringCells;
        [Tooltip("Ring band thickness as a fraction of its radius (0.1 thin, 0.6 thick).")]
        [Range(0.05f, 0.8f)] public float ringWidth;
        [Tooltip("Soft outer glow: final diameter in cells (0 = none).")]
        [Range(0f, 20f)] public float glowCells;
        [Tooltip("Beam core width in px from the gem to every gem it clears (0 = no beams). The outer glow is 2.6x wider.")]
        [Range(0f, 40f)] public float beamWidth;
        [Tooltip("How long the ring / glow / beams stay, ms.")]
        [Range(100f, 1500f)] public float lingerMs;
        [Tooltip("Match pop strength on each cell it clears (stacked additive copies, like matchPopIntensity).")]
        [Range(0.5f, 3f)] public float popIntensity;
        [Tooltip("Board shake amplitude, px (0 = none).")]
        [Range(0f, 20f)] public float shakePx;
        [Tooltip("White flash over the board, alpha (0 = none).")]
        [Range(0f, 0.8f)] public float flash;

        public SpecialFxTier Clone() => (SpecialFxTier)MemberwiseClone();

        public const int Power = 0, Nova = 1, NovaCombo = 2, Power5 = 3, NovaNova = 4;

        /// <summary>normal pop &lt; Power 3x3 &lt; Nova &lt; Nova combos &lt; Power + Power 5x5 / Nova + Nova (biggest).</summary>
        public static SpecialFxTier[] Defaults() => new[]
        {
            new SpecialFxTier { name = "Sức mạnh 3x3", ringCells = 4.2f, ringWidth = 0.45f, glowCells = 5f, beamWidth = 0f, lingerMs = 420f, popIntensity = 1.2f, shakePx = 0f, flash = 0f },
            new SpecialFxTier { name = "Nova", ringCells = 3.2f, ringWidth = 0.35f, glowCells = 3.6f, beamWidth = 12f, lingerMs = 560f, popIntensity = 1.5f, shakePx = 4f, flash = 0.15f },
            new SpecialFxTier { name = "Combo Nova + thường / Sức mạnh", ringCells = 9f, ringWidth = 0.22f, glowCells = 6f, beamWidth = 16f, lingerMs = 640f, popIntensity = 1.3f, shakePx = 6f, flash = 0.2f },
            new SpecialFxTier { name = "Combo Sức mạnh + Sức mạnh 5x5", ringCells = 6.6f, ringWidth = 0.45f, glowCells = 8f, beamWidth = 0f, lingerMs = 620f, popIntensity = 1.1f, shakePx = 9f, flash = 0.22f },
            new SpecialFxTier { name = "Combo Nova + Nova", ringCells = 16f, ringWidth = 0.3f, glowCells = 12f, beamWidth = 0f, lingerMs = 850f, popIntensity = 0.9f, shakePx = 12f, flash = 0.3f },
        };
    }

    /// <summary>
    /// How strongly a cast hits the fighters, per chain FX tier (art lead 2026-11-30: "phần fx tác động lên nhân vật cũng
    /// cần thay đổi theo cấp độ"). Display only: battle values never change. Multipliers of the normal look.
    /// </summary>
    [Serializable]
    public sealed class HitFxTier
    {
        public string name;
        [Tooltip("Size of the impact on the target (hit / heal / shield prefab, sword impact, bolt ends).")]
        [Range(0.5f, 3f)] public float impactScale = 1f;
        [Tooltip("Thickness of the flying cast (sword, bolt width, projectile).")]
        [Range(0.5f, 3f)] public float trailScale = 1f;
        [Tooltip("Fighter hit shake amplitude.")]
        [Range(0.5f, 4f)] public float shakeScale = 1f;
        [Tooltip("Fighter hit flash strength.")]
        [Range(0.5f, 3f)] public float flashScale = 1f;
        [Tooltip("HP / shield number size.")]
        [Range(0.5f, 2.5f)] public float floatScale = 1f;
        [Tooltip("Sét: number of bolts from the board to the fighter (each its own path, start offset and stagger).")]
        [Range(1, 8)] public int boltCount = 1;
        [Tooltip("Sét: thickness of each bolt (the impact ends use impactScale).")]
        [Range(0.5f, 3f)] public float boltScale = 1f;
        [Tooltip("Sét: number of bolts linking the Sét cells on the board.")]
        [Range(1, 5)] public int linkCount = 1;
        [Tooltip("Sét: time between two bolts, ms (fast mode scales it).")]
        [Range(0f, 120f)] public float boltStaggerMs = 45f;

        public static HitFxTier[] Defaults() => new[]
        {
            // Art lead 2026-11-30: "size set của power và nova giảm về như bản đầu, tăng số lượng tia lên và đổi màu thôi":
            // every size stays at the normal look; tiers differ by colour (castColors) and the number of Sét bolts.
            // Kiếm (art lead "đổi màu theo cấp độ"): colour only, the sword count stays the original one per chain icon.
            new HitFxTier { name = "Thường", boltCount = 1, linkCount = 1 },
            new HitFxTier { name = "Sức mạnh", boltCount = 2, linkCount = 2 },
            new HitFxTier { name = "Nova", boltCount = 3, linkCount = 2 },
            new HitFxTier { name = "Combo Nova", boltCount = 4, linkCount = 3 },
            new HitFxTier { name = "Combo 5x5 / Nova + Nova", boltCount = 5, linkCount = 3 },
        };
    }

    /// <summary>
    /// Colours of one cast type at Power and Nova tier (art lead 2026-11-30: "sét đánh hiện tại đang màu tím thì power
    /// và nova sẽ đổi màu khác"). Normal keeps the prefab's own colours. Core = the white-hot parts, glow = the tinted rim.
    /// Nova combos and the big combos use the Nova pair.
    /// </summary>
    [Serializable]
    public sealed class CastTierColors
    {
        public string name;
        [Tooltip("Icon index of the cast (1 volt, 4 blade, 5 heal, 6 shield).")]
        public int icon;
        public Color powerCore = new Color(1f, 0.957f, 0.761f), powerGlow = new Color(1f, 0.69f, 0.125f);   // #FFF4C2 / #FFB020
        public Color novaCore = new Color(0.941f, 1f, 1f), novaGlow = new Color(0.212f, 0.878f, 1f);       // #F0FFFF / #36E0FF

        public static CastTierColors[] Defaults() => new[]
        {
            // Art lead 2026-11-30: "đổi màu sét của nova sang màu đỏ" (Nova + combos only; Power stays gold).
            new CastTierColors { name = "Sét", icon = 1, novaCore = new Color(1f, 0.878f, 0.878f), novaGlow = new Color(1f, 0.165f, 0.165f) },   // #FFE0E0 / #FF2A2A
            new CastTierColors { name = "Kiếm", icon = 4, novaCore = new Color(1f, 0.878f, 0.878f), novaGlow = new Color(1f, 0.165f, 0.165f) },   // red like Sét
            new CastTierColors { name = "Hồi máu", icon = 5 },
            new CastTierColors { name = "Khiên", icon = 6 },
        };
    }

    public sealed partial class SlotFiveGame
    {
        [Tooltip("Cast colours per type at Power / Nova tier (normal = the prefab's own look).")]
        public CastTierColors[] castColors = CastTierColors.Defaults();

        /// <summary>(core, glow) of a cast at a chain tier, or null for tier 0 (keep the prefab's colours).</summary>
        private (Color Core, Color Glow)? CastColors(int icon, int tier)
        {
            if (tier <= 0) return null;
            CastTierColors set = null;
            if (castColors != null) foreach (var c in castColors) if (c != null && c.icon == icon) { set = c; break; }
            if (set == null) set = new CastTierColors { icon = icon };
            return tier == Match3Rules.FxPower ? (set.powerCore, set.powerGlow) : (set.novaCore, set.novaGlow);
        }

        /// <summary>
        /// Recolours a spawned cast instance (never the asset) toward the tier colours, keeping each colour's brightness
        /// and alpha: white-hot parts go to `core`, tinted parts to `glow`. Particle startColor and colour-over-lifetime
        /// keys, and the bolt / glow-star / Coloso shader colours through a MaterialPropertyBlock (other block values,
        /// like the bolt's _Aspect, are kept).
        /// </summary>
        private static void RecolorInstance(GameObject go, (Color Core, Color Glow)? tierColors)
        {
            if (go == null || !tierColors.HasValue) return;
            var core = tierColors.Value.Core;
            var glow = tierColors.Value.Glow;
            Color Map(Color c)
            {
                float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (max <= 0.0001f) return c;
                float white = Mathf.Min(c.r, Mathf.Min(c.g, c.b)) / max;    // 1 = white, 0 = fully saturated
                var m = Color.Lerp(glow, core, white * white) * max;
                m.a = c.a;
                return m;
            }
            Gradient MapGradient(Gradient gr)
            {
                if (gr == null) return null;
                var keys = gr.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = Map(keys[i].color);
                var copy = new Gradient { mode = gr.mode };
                copy.SetKeys(keys, gr.alphaKeys);
                return copy;
            }
            ParticleSystem.MinMaxGradient MapMinMax(ParticleSystem.MinMaxGradient g)
            {
                switch (g.mode)
                {
                    case ParticleSystemGradientMode.Color: return new ParticleSystem.MinMaxGradient(Map(g.color));
                    case ParticleSystemGradientMode.TwoColors: return new ParticleSystem.MinMaxGradient(Map(g.colorMin), Map(g.colorMax));
                    case ParticleSystemGradientMode.Gradient: return new ParticleSystem.MinMaxGradient(MapGradient(g.gradient));
                    case ParticleSystemGradientMode.TwoGradients: return new ParticleSystem.MinMaxGradient(MapGradient(g.gradientMin), MapGradient(g.gradientMax));
                    default: { var r = new ParticleSystem.MinMaxGradient(MapGradient(g.gradient)); r.mode = g.mode; return r; }
                }
            }
            var block = new MaterialPropertyBlock();
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startColor = MapMinMax(main.startColor);
                var col = ps.colorOverLifetime;
                if (col.enabled) col.color = MapMinMax(col.color);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                var mat = r != null ? r.sharedMaterial : null;
                if (mat == null) continue;
                r.GetPropertyBlock(block);
                bool any = false;
                foreach (var prop in new[] { "_ColorCore", "_ColorRim", "_MainColor", "_EmissionColor", "_TintColor", "_Color" })
                {
                    if (!mat.HasProperty(prop)) continue;
                    var c = mat.GetColor(prop);
                    // Bolt shaders: the core keeps its white-hot brightness in the core colour, the rim takes the glow.
                    var mapped = prop == "_ColorCore" ? core * Mathf.Max(c.r, Mathf.Max(c.g, c.b))
                        : prop == "_ColorRim" ? glow * Mathf.Max(c.r, Mathf.Max(c.g, c.b)) : Map(c);
                    mapped.a = c.a;
                    block.SetColor(prop, mapped);
                    any = true;
                }
                if (any) r.SetPropertyBlock(block);
            }
            foreach (var lr in go.GetComponentsInChildren<LineRenderer>(true))
            {
                lr.startColor = Map(lr.startColor);
                lr.endColor = Map(lr.endColor);
            }
        }

        [Tooltip("Cast FX on the fighters per chain tier: 0 thường, 1 Sức mạnh, 2 Nova, 3 combo Nova, 4 combo 5x5 / Nova + Nova.")]
        public HitFxTier[] hitFx = HitFxTier.Defaults();

        private static readonly HitFxTier[] HitDefaults = HitFxTier.Defaults();

        private HitFxTier HitTier(int tier)
        {
            tier = Mathf.Clamp(tier, 0, HitDefaults.Length - 1);
            return hitFx != null && tier < hitFx.Length && hitFx[tier] != null ? hitFx[tier] : HitDefaults[tier];
        }

        /// <summary>
        /// Scales a spawned VFX instance (never the asset): the transform (Hierarchy layers follow), plus startSize of
        /// layers in Local scaling mode, which ignore the parent scale.
        /// </summary>
        private static void ScaleInstance(GameObject go, float scale)
        {
            if (go == null || Mathf.Approximately(scale, 1f)) return;
            go.transform.localScale *= scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.main.scalingMode != ParticleSystemScalingMode.Hierarchy)
                {
                    var main = ps.main;
                    main.startSizeMultiplier *= scale;
                }
        }

        [Header("Special gem FX (brief_match3 9.4)")]
        [Tooltip("0 Sức mạnh 3x3, 1 Nova, 2 combo Nova + thường / Sức mạnh, 3 combo 5x5, 4 combo Nova + Nova. Colour = the icon's " +
                 "SlotFiveColors.Accent (same as the match pop).")]
        public SpecialFxTier[] specialFx = SpecialFxTier.Defaults();

        private static readonly SpecialFxTier[] FxDefaults = SpecialFxTier.Defaults();

        private SpecialFxTier FxTier(int i) =>
            specialFx != null && i < specialFx.Length && specialFx[i] != null ? specialFx[i] : FxDefaults[i];

        // ------------------------------------------------------------ board shake

        private double _shakeStart, _shakeEnd = double.NegativeInfinity;
        private float _shakeAmp;
        private Vector2 _boardBase;
        private bool _boardBaseSet;

        private void Shake(double start, float amp, double ms)
        {
            if (amp <= 0f) return;
            if (Match.Clock < _shakeEnd && _shakeAmp >= amp && start + ms <= _shakeEnd) return;   // a stronger one runs
            _shakeStart = start;
            _shakeEnd = start + ms;
            _shakeAmp = amp;
        }

        /// <summary>Board offset of the shake (decaying wobble); the authored board position is the rest pose.</summary>
        private void ApplyShake(double now)
        {
            if (_boardRoot == null) return;
            if (!_boardBaseSet) { _boardBase = _boardRoot.anchoredPosition; _boardBaseSet = true; }
            var offset = Vector2.zero;
            if (now >= _shakeStart && now < _shakeEnd)
            {
                float p = (float)((now - _shakeStart) / (_shakeEnd - _shakeStart));
                float t = (float)(now - _shakeStart);
                offset = new Vector2(Mathf.Sin(t * 0.09f), Mathf.Cos(t * 0.113f)) * _shakeAmp * (1f - p);
            }
            _boardRoot.anchoredPosition = _boardBase + offset;
        }

        // ------------------------------------------------------------ sprites

        private static Sprite _softGlow;
        private static readonly Dictionary<int, Sprite> _rings = new Dictionary<int, Sprite>();

        /// <summary>Radial soft glow (alpha falls off smoothly to the edge), tinted per icon.</summary>
        private static Sprite SoftGlow
        {
            get
            {
                if (_softGlow != null) return _softGlow;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SF_SoftGlow" };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                        float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = (1f - r) * (1f - r);
                        px[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                return _softGlow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>White hollow ring whose band is `width` of the radius (cached per 5 %), tinted per icon.</summary>
        private static Sprite Ring(float width)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(width * 20f), 1, 18);
            if (_rings.TryGetValue(key, out var s) && s != null) return s;
            return _rings[key] = MakeRing(0f, 1f - key / 20f, 0f);
        }

        // ------------------------------------------------------------ blasts

        private static Color Bright(Color c, float toWhite, float alpha) =>
            new Color(Mathf.Lerp(c.r, 1f, toWhite), Mathf.Lerp(c.g, 1f, toWhite), Mathf.Lerp(c.b, 1f, toWhite), alpha);

        /// <summary>
        /// One special-gem blast at `at` (stage px): soft glow + thick coloured shockwave + thin white inner ring, beams to
        /// `beamTo` (core, wide glow, white centre), board flash and shake, all sized by the tier and coloured by the
        /// icon's Accent (rainbow = Nova + Nova). Starts at startMs (match clock).
        /// </summary>
        private void SpecialBlastFx(Vector2 at, int icon, int tierIndex, double startMs, IEnumerable<Vector2> beamTo, bool rainbow = false)
        {
            var tier = FxTier(tierIndex);
            float pitch = _pitch.x * BoardScale;
            double linger = Mathf.Max(50f, tier.lingerMs) * TimeScale;
            var col = icon >= 0 && icon < SlotFiveColors.Accent.Length ? SlotFiveColors.Accent[icon] : Color.white;
            if (tier.glowCells > 0f)
                SpawnFx(SoftGlow, at, pitch, tier.glowCells * pitch, rainbow ? Bright(Color.white, 0f, 0.7f) : Bright(col, 0.1f, 0.75f), linger, startMs);
            if (tier.ringCells > 0f)
            {
                SpawnFx(rainbow ? RainbowWave : Ring(tier.ringWidth), at, pitch * 0.5f, tier.ringCells * pitch,
                    rainbow ? Color.white : Bright(col, 0.05f, 1f), linger * 0.85, startMs);   // saturated: reads as the icon's colour
                SpawnFx(Ring(tier.ringWidth * 0.35f), at, pitch * 0.4f, tier.ringCells * pitch * 0.82f,
                    Bright(col, 0.85f, 0.9f), linger * 0.7, startMs);   // hot white core of the wave
            }
            if (tier.beamWidth > 0f && beamTo != null)
                foreach (var to in beamTo)
                {
                    SpawnBeam(at, to, tier.beamWidth * 2.6f, Bright(col, 0f, 0.4f), startMs, linger);        // outer glow
                    SpawnBeam(at, to, tier.beamWidth, Bright(col, 0.25f, 0.95f), startMs, linger * 0.9);       // core
                    SpawnBeam(at, to, tier.beamWidth * 0.35f, Bright(col, 0.9f, 1f), startMs, linger * 0.8);   // white centre
                }
            if (tier.flash > 0f)
            {
                var board = BoardRect;
                SpawnFx(SlotFiveUi.Rounded, board.center, board.width, board.width, new Color(1f, 1f, 1f, tier.flash), linger * 0.4, startMs);
            }
            Shake(startMs, tier.shakePx, linger * 0.6);
        }

        /// <summary>A bar from `from` to `to` (stage px), width grows from 40 % to full while it fades.</summary>
        private void SpawnBeam(Vector2 from, Vector2 to, float width, Color color, double startMs, double durationMs)
        {
            var d = to - from;
            float length = d.magnitude;
            if (length < 1f) return;
            var img = SlotFiveUi.Node("Beam", _fxLayer).gameObject.AddComponent<Image>();
            img.sprite = SlotFiveUi.Rounded;
            img.type = Image.Type.Sliced;
            img.color = new Color(color.r, color.g, color.b, 0f);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(from.x, -from.y);
            rt.sizeDelta = new Vector2(length, width * 0.4f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);   // stage px are y-down
            _fx.Add(new Fx { Img = img, Start = startMs, Duration = durationMs, From = width * 0.4f, To = width, Length = length, Alpha = color.a });
        }
    }
}
