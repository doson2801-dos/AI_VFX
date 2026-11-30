using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Fighter stats on screen (brief_match3 14): MP bar under each HP / shield bar, crit and dodge feedback.
    /// Display only: battle values never change. Spawned instances are scaled / tinted, never the prefab assets.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        public const string MpBarName = "Mp";

        [Header("Fighter stats view (brief_match3 14)")]
        [Tooltip("Crit: extra size of the impact (hit prefab, sword impact, bolt ends), on top of the chain tier.")]
        [Range(1f, 3f)] public float critImpactScale = 1.5f;
        [Tooltip("Crit: extra fighter shake / red flash, on top of the chain tier.")]
        [Range(1f, 4f)] public float critShakeScale = 2.2f;
        [Range(1f, 3f)] public float critFlashScale = 1.8f;
        [Tooltip("Crit: size of the damage number (x the tier's float size).")]
        [Range(1f, 3f)] public float critFloatScale = 1.8f;
        public Color critColor = new Color(1f, 0.78f, 0.18f);       // #FFC72E
        [Tooltip("Dodge: how far the target steps back (stage px) and how long the step takes (ms, fast mode scales it).")]
        [Range(0f, 80f)] public float dodgeStepPx = 34f;
        [Range(100f, 900f)] public float dodgeMs = 420f;
        [Tooltip("Dodge: the step starts this long before the cast lands (ms), so the cast passes through an empty spot.")]
        [Range(0f, 300f)] public float dodgeLeadMs = 140f;
        public Color dodgeColor = new Color(0.78f, 0.93f, 1f);        // #C7EDFF
        [Tooltip("MP bar fill colour (track is the dark rounded box).")]
        public Color mpColor = new Color(0.25f, 0.82f, 0.95f);        // #40D1F2

        private readonly Image[] _mpFill = new Image[2];
        private readonly Text[] _mpText = new Text[2];
        private readonly RectTransform[] _mpBar = new RectTransform[2];
        private readonly float[] _mpShown = new float[2];      // animated fill ratio
        private readonly float[] _mpFlash = new float[2];      // 1 when mana lands, decays
        private readonly double[] _dodgeAt = { double.MinValue, double.MinValue };

        /// <summary>MP bar rect inside a HUD of size (w, h): a thin bar just under the HP track.</summary>
        public static Rect MpBarRect(float w, float h) => new Rect(10, h + 3, w - 20, 13);

        /// <summary>
        /// "Mp" bar under each fighter HUD (track, Fill, Text). Creates only what is missing, so hand edits are kept; a
        /// hidden HUD stays hidden (the bar is its child). Called by Build Scene and by Bind at runtime. Returns objects made.
        /// </summary>
        public int EnsureMpBars()
        {
            int made = 0;
            if (Stage == null) Stage = transform.Find(CanvasName + "/Stage") as RectTransform;
            if (Stage == null) return 0;
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                var hud = Stage.Find(HudName(side)) as RectTransform;
                if (hud == null) continue;
                var bar = hud.Find(MpBarName) as RectTransform;
                if (bar == null)
                {
                    var track = SlotFiveUi.Box(MpBarName, hud, MpBarRect(hud.rect.width, hud.rect.height), new Color(0.04f, 0.06f, 0.1f, 0.92f), SlotFiveUi.Rounded);
                    track.raycastTarget = false;
                    bar = track.rectTransform;
                    made++;
                }
                if (bar.Find("Fill") == null)
                {
                    var fill = SlotFiveUi.Box("Fill", bar, new Rect(2, 2, bar.rect.width - 4, bar.rect.height - 4), mpColor, SlotFiveUi.Rounded);
                    fill.raycastTarget = false;
                    made++;
                }
                if (bar.Find("Text") == null)
                {
                    var t = SlotFiveUi.Label("Text", bar, "0/100", 11, SlotFiveColors.Text);
                    var o = t.gameObject.AddComponent<Outline>();
                    o.effectColor = new Color(0, 0, 0, 0.9f);
                    o.effectDistance = new Vector2(1f, -1f);
                    made++;
                }
            }
            return made;
        }

        private void BindMpBars()
        {
            EnsureMpBars();
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                _mpBar[i] = _hud[i] != null ? _hud[i].Find(MpBarName) as RectTransform : null;
                _mpFill[i] = _mpBar[i] != null ? Need<Image>(_mpBar[i], "Fill") : null;
                _mpText[i] = _mpBar[i] != null ? Need<Text>(_mpBar[i], "Text") : null;
                _mpShown[i] = 0f;
            }
        }

        private void PlaceMpBar(RectTransform hud)
        {
            var bar = hud != null ? hud.Find(MpBarName) as RectTransform : null;
            if (bar == null) return;
            var r = MpBarRect(hud.rect.width, hud.rect.height);
            SlotFiveUi.Place(bar, r);
            var fill = bar.Find("Fill") as RectTransform;
            if (fill != null) SlotFiveUi.Place(fill, new Rect(2, 2, r.width - 4, r.height - 4));
        }

        private void RenderMp(Side side)
        {
            int i = (int)side;
            if (_mpFill[i] == null) return;
            var f = side == Side.Player ? Match.State.Player : Match.State.Foe;
            int max = f.MaxMp, mp = Match.DisplayMp(side);
            float target = max > 0 ? Mathf.Clamp01((float)mp / max) : 0f;
            // Fills smoothly (about 0.25 s), drops at once (a new match / a skill later).
            float speed = _dtMs / Mathf.Max(1f, 250f * TimeScale);
            _mpShown[i] = target < _mpShown[i] ? target : Mathf.MoveTowards(_mpShown[i], target, speed);
            _mpFlash[i] = Mathf.Max(0f, _mpFlash[i] - _dtMs / Mathf.Max(1f, 380f * TimeScale));

            var bar = _mpBar[i];
            float w = bar.rect.width - 4, h = bar.rect.height - 4;
            float fw = w * _mpShown[i];
            // The player fills from the left, the foe from the right (like the HP bars).
            SlotFiveUi.Place(_mpFill[i].rectTransform, new Rect(side == Side.Player ? 2 : 2 + w - fw, 2, fw, h));
            _mpFill[i].gameObject.SetActive(fw >= 1f);
            bool full = max > 0 && mp >= max;
            var c = Color.Lerp(mpColor, Color.white, Mathf.Max(_mpFlash[i] * 0.85f, full ? 0.25f + 0.2f * Mathf.Sin((float)Match.Clock * 0.008f) : 0f));
            _mpFill[i].color = c;
            if (_mpText[i] != null) _mpText[i].text = $"MP {mp}/{max}";
        }

        // ------------------------------------------------------------ crit / dodge

        private static bool IsDodge(Cast c) => c.Kind == Kind.Damage && c.Dodged;
        private static bool IsCrit(Cast c) => c.Kind == Kind.Damage && c.Crit && !c.Dodged;

        /// <summary>Impact size factor of a cast: crits hit bigger.</summary>
        private float CritImpact(Cast c) => IsCrit(c) ? critImpactScale : 1f;

        /// <summary>A dodged cast: the target starts stepping back just before it lands.</summary>
        private void ScheduleDodge(Cast c)
        {
            if (!IsDodge(c)) return;
            double flight = c.ImpactMs - c.LaunchMs;                       // already scaled
            _dodgeAt[(int)c.Target] = Match.Clock + System.Math.Max(0.0, flight - dodgeLeadMs * TimeScale);
        }

        /// <summary>Dodge step offset (stage px, y up) of a fighter: back away from the foe and a small hop, then return.</summary>
        private Vector2 DodgeOffset(Side side)
        {
            float p = (float)((Match.Clock - _dodgeAt[(int)side]) / Mathf.Max(1f, dodgeMs * TimeScale));
            if (p < 0f || p >= 1f) return Vector2.zero;
            // Quick out (first 25 %), hold, ease back.
            float k = p < 0.25f ? Mathf.SmoothStep(0f, 1f, p / 0.25f) : p < 0.55f ? 1f : Mathf.SmoothStep(1f, 0f, (p - 0.55f) / 0.45f);
            float away = side == Side.Player ? -1f : 1f;
            return new Vector2(away * dodgeStepPx * k, 8f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, p / 0.55f)) * (p < 0.55f ? 1f : 0f));
        }

        /// <summary>Miss: a light swoosh ring through the empty spot, no impact, no shake.</summary>
        private void SpawnWhiff(Cast c, Vector2 at, double tail)
        {
            SpawnFx(SlotFiveUi.Circle, at, 30, 90, new Color(dodgeColor.r, dodgeColor.g, dodgeColor.b, 0.35f), tail * 0.7);
            var beam = new Color(1f, 1f, 1f, 0.45f);
            var from = CastFrom(c);
            var d = at - from;
            float angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            // Streak continuing past the fighter's spot: the cast flies on and fades.
            SpawnStreak(at + d.normalized * 40f, angle, 120f, 6f, beam, tail * 0.6);
        }

        private void SpawnStreak(Vector2 at, float angleDeg, float length, float width, Color color, double durationMs)
        {
            var img = SlotFiveUi.Box("Fx", _fxLayer, new Rect(0, 0, 0, 0), color, SlotFiveUi.Rounded);
            img.raycastTarget = false;
            SlotFiveUi.Center(img.rectTransform, at, new Vector2(length, width));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            _fx.Add(new Fx { Img = img, Start = Match.Clock, Duration = durationMs, From = width, To = width * 0.3f, Length = length, Alpha = color.a });
        }

        /// <summary>Crit: a hot gold ring and a white core flash on top of the normal impact.</summary>
        private void SpawnCritBurst(Vector2 at, double tail)
        {
            SpawnFx(SlotFiveUi.Circle, at, 50, 230, new Color(critColor.r, critColor.g, critColor.b, 0.7f), tail);
            SpawnFx(SlotFiveUi.Circle, at, 30, 130, new Color(1f, 1f, 1f, 0.95f), tail * 0.55);
        }

        /// <summary>The damage number: crits are big, gold and punch in; dodges show a light "Né!".</summary>
        private void SpawnHitFloat(Cast c, int hpDelta, float tierScale)
        {
            if (c.Dodged) { SpawnFloat(c.Target, "Né!", dodgeColor, tierScale * 1.25f, punch: true); return; }
            if (hpDelta >= 0) return;
            if (c.Crit) SpawnFloat(c.Target, $"<size={Mathf.RoundToInt(15 * tierScale)}>CHÍ MẠNG</size> -{-hpDelta}", critColor, tierScale * critFloatScale, punch: true);
            else SpawnFloat(c.Target, $"-{-hpDelta}", SlotFiveColors.HpLow, tierScale);
        }

        /// <summary>Float scale over its life: punch floats pop in big and settle.</summary>
        private static float FloatPunch(float p) =>
            p < 0.08f ? Mathf.Lerp(0.3f, 1.45f, p / 0.08f) : p < 0.22f ? Mathf.Lerp(1.45f, 1.2f, (p - 0.08f) / 0.14f) : 1.2f;
    }
}
