using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Fight status HUD, style 3 (art lead 2026-12-04, Docs/UI/hud-bars/generated/hud_bars_3options.png bottom option,
    /// "scale nhỏ lại 1 chút; ô tròn để số level; quái bỏ khung exp"): a gold ring with the level, then HP (red),
    /// MP (blue) and, for the hero only, EXP (green) pills. Lives in the Hierarchy under Stage/PlayerStatus and
    /// Stage/FoeStatus (made by EnsureSettingsUi when missing, bound by name). The old PlayerHud / FoeHud / tags stay in
    /// the scene (the rest of the code still drives them) but are hidden while statusHudV3 is on.
    /// Art: Resources/SlotFive/Hud (tools/slotfive_ui/hud_bars.py).
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        [Header("Status HUD v3 (2026-12-04)")]
        [Tooltip("On: ring + HP / MP / EXP pills; off: the old HP track + MP bar + BẠN / ĐỊCH tags.")]
        public bool statusHudV3 = true;
        [Tooltip("Bar length follows the real stat (art lead 2026-12-04): a small max HP / MP / EXP-to-next gives a short bar, a big one a long bar. px at 0 .. px at the reference value and above.")]
        public float hudBarMinLen = 130f, hudBarMaxLen = 230f;   // ~30 px of each bar sits under the ring
        [Tooltip("One scale for HP, MP and EXP-to-next (art lead 2026-12-04: MP 100 must not be longer than HP 487): this value gives the full-length bar; length grows with the square root so small early stats still differ.")]
        public float hudStatRef = 2000f;

        private static readonly string[] StatusName = { "PlayerStatus", "FoeStatus" };
        private readonly Text[] _stLevel = new Text[2], _stHpText = new Text[2], _stMpText = new Text[2];
        private readonly Image[] _stHp = new Image[2], _stMp = new Image[2];
        private Image _stExp;
        private Text _stExpText;
        private readonly float[] _stHpShown = { 1f, 1f };

        private static Sprite HudArt(string n) => Resources.Load<Sprite>("SlotFive/Hud/T_SF_Hud_" + n);

        // layout inside a 260 x 64 box (player); the foe box is mirrored (ring on the right, bars fill from the right)
        private const float StW = 256, StH = 62, StRing = 58, StBarX = 36, StBarW = 216;   // 2026-12-04: bars start further under the ring (was x 50, w 202)
        private static readonly float[] StBarY = { 6, 26, 44 }, StBarH = { 18, 15, 12 };
        private static Rect StatusBox(Side side) => side == Side.Player ? new Rect(8, 326, StW, StH) : new Rect(540 - 8 - StW, 326, StW, StH);

        /// <summary>Old HP track + MP bar + BẠN / ĐỊCH tag: turned off (art lead 2026-12-04 "xóa ui hp cũ đi"). The objects stay
        /// in the scene, inactive, because the rest of the fight code still writes to them.</summary>
        private int HideOldHud(Side side)
        {
            int n = 0;
            foreach (var old in new[] { HudName(side), side == Side.Player ? "PlayerTag" : "FoeTag" })
            {
                var t = Stage.Find(old);
                if (t == null || !t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(false);
                n++;
            }
            return n;
        }

        private int EnsureStatusHud()
        {
            if (!statusHudV3 || Stage == null) return 0;
            int made = HideOldHud(Side.Player) + HideOldHud(Side.Foe);
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                var r = Stage.Find(StatusName[(int)side]) as RectTransform;
                if (r != null) RelayoutStatus(r, side);
            }
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                if (Stage.Find(StatusName[(int)side]) != null) continue;
                BuildStatus(side);
                made++;
            }
            return made;
        }

        private void BuildStatus(Side side)
        {
            bool foe = side == Side.Foe;
            var root = SlotFiveUi.Node(StatusName[(int)side], Stage);
            SlotFiveUi.Place(root, StatusBox(side));
            int bars = foe ? 2 : 3;
            string[] names = { "Hp", "Mp", "Exp" };
            for (int b = 0; b < bars; b++)
            {
                float x = foe ? StW - StBarX - StBarW : StBarX;
                var track = SlotFiveUi.Box(names[b] + "Track", root, new Rect(x, StBarY[b], StBarW, StBarH[b]), Color.white, HudArt("Track"));
                track.type = Image.Type.Sliced;
                var fill = SlotFiveUi.Box("Fill", track.transform, new Rect(2, 2, StBarW - 4, StBarH[b] - 4), Color.white, HudArt(names[b]));
                fill.type = Image.Type.Sliced;
                var lbl = SlotFiveUi.Label("Text", track.transform, "", b == 0 ? 13 : 10, Color.white);
                AddOutline(lbl, 1.2f);
            }
            float rx = foe ? StW - StRing : 0;
            var ring = SlotFiveUi.Box("Ring", root, new Rect(rx, (StH - StRing) / 2f, StRing, StRing), Color.white, HudArt("Ring"));
            ring.preserveAspect = true;
            var lv = SlotFiveUi.Label("Lv", ring.transform, "Lv", 10, new Color(1f, 0.86f, 0.55f));
            lv.rectTransform.offsetMin = new Vector2(0, 30); lv.rectTransform.offsetMax = new Vector2(0, -6);
            AddOutline(lv, 1f);
            var num = SlotFiveUi.Label("Level", ring.transform, "1", 22, Color.white);
            num.rectTransform.offsetMin = new Vector2(0, 4); num.rectTransform.offsetMax = new Vector2(0, -10);
            AddOutline(num, 1.5f);
        }

        private void BindStatusHud()
        {
            if (!statusHudV3 || Stage == null) return;
            EnsureStatusHud();
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                var root = Need<RectTransform>(Stage, StatusName[i]);
                _stLevel[i] = Need<Text>(root, "Ring/Level");
                _stHp[i] = Need<Image>(root, "HpTrack/Fill");
                _stHpText[i] = Need<Text>(root, "HpTrack/Text");
                _stMp[i] = Need<Image>(root, "MpTrack/Fill");
                _stMpText[i] = Need<Text>(root, "MpTrack/Text");
                RelayoutStatus(root, side);
                root.SetAsLastSibling();
                HideOldHud(side);
            }
            var p = Need<RectTransform>(Stage, StatusName[0]);
            _stExp = Need<Image>(p, "ExpTrack/Fill");
            _stExpText = Need<Text>(p, "ExpTrack/Text");
        }

        /// <summary>Bars of a status box: the 2026-12-04 layout (further under the ring) for bars still at the old place,
        /// and round ends matched to each track's height.</summary>
        private void RelayoutStatus(RectTransform root, Side side)
        {
            bool foe = side == Side.Foe;
            string[] names = { "HpTrack", "MpTrack", "ExpTrack" };
            for (int b = 0; b < 3; b++)
            {
                var t = root.Find(names[b]) as RectTransform;
                if (t == null) continue;
                float oldX = foe ? StW - 50f - 202f : 50f;
                if (Mathf.Abs(t.anchoredPosition.x - oldX) < 1f && Mathf.Abs(t.sizeDelta.x - 202f) < 1f)
                    SlotFiveUi.Place(t, new Rect(foe ? StW - StBarX - StBarW : StBarX, StBarY[b], StBarW, StBarH[b]));
                RoundEnds(t.GetComponent<Image>(), t.rect.height);
            }
        }

        /// <summary>Track length from the stat's max: hudBarMinLen at 0 .. hudBarMaxLen at reference and above. The ring end
        /// stays put (player: left edge under the ring; foe: right edge under the ring), the far end moves.</summary>
        private void SetTrackLen(Image fill, float max, float reference, bool foe)
        {
            var track = (RectTransform)fill.transform.parent;
            float len = Mathf.Round(Mathf.Lerp(hudBarMinLen, hudBarMaxLen, Mathf.Sqrt(Mathf.Clamp01(max / Mathf.Max(1f, reference)))));
            if (Mathf.Abs(track.sizeDelta.x - len) < 0.5f) return;
            float ringEdge = foe ? track.anchoredPosition.x + track.sizeDelta.x : track.anchoredPosition.x;   // stays fixed
            track.sizeDelta = new Vector2(len, track.sizeDelta.y);
            track.anchoredPosition = new Vector2(foe ? ringEdge - len : ringEdge, track.anchoredPosition.y);
        }

        /// <summary>Sets a pill fill to ratio of its track (player from the left, foe from the right); hidden at 0.</summary>
        private static void SetPill(Image fill, float ratio, bool fromRight)
        {
            var track = (RectTransform)fill.transform.parent;
            float w = track.rect.width - 4, h = track.rect.height - 4;
            float fw = ratio <= 0f ? 0f : Mathf.Max(h, w * Mathf.Clamp01(ratio));   // a sliced pill needs at least its height
            SlotFiveUi.Place(fill.rectTransform, new Rect(fromRight ? 2 + w - fw : 2, 2, fw, h));
            fill.enabled = fw > 0f;
            RoundEnds(fill, h);
        }

        /// <summary>Same round ends on every pill (art lead 2026-12-04 "2 đầu không bo góc giống nhau"): the sprite's
        /// 9-slice end is half its height, so scale it to half the drawn height.</summary>
        private static void RoundEnds(Image img, float drawnHeight)
        {
            if (img.sprite == null || drawnHeight <= 0f) return;
            img.pixelsPerUnitMultiplier = img.sprite.rect.height / drawnHeight;   // shown end = border / multiplier = half the height
        }

        private void RenderStatusHud()
        {
            if (!statusHudV3 || _stHp[0] == null || Match == null) return;
            var s = Match.State;
            var enc = Match.Encounter;
            for (int i = 0; i < 2; i++)
            {
                var side = (Side)i;
                bool foe = side == Side.Foe;
                var f = foe ? s.Foe : s.Player;
                int max = f.MaxHp, hp = Match.DisplayHp(side), sh = Match.DisplayShield(side);
                float target = Mathf.Clamp01((float)hp / Mathf.Max(1, max));
                _stHpShown[i] = Mathf.MoveTowards(_stHpShown[i], target, _dtMs / 400f);
                SetTrackLen(_stHp[i], max, hudStatRef, foe);
                SetPill(_stHp[i], _stHpShown[i], foe);
                _stHpText[i].text = sh > 0 ? $"{hp}/{max}  +{sh}" : $"{hp}/{max}";
                int mpMax = f.MaxMp, mp = Match.DisplayMp(side);
                SetTrackLen(_stMp[i], mpMax, hudStatRef, foe);
                SetPill(_stMp[i], mpMax > 0 ? (float)mp / mpMax : 0f, foe);
                _stMpText[i].text = $"{mp}/{mpMax}";
                int lv = enc != null ? (foe ? enc.MonsterLevel : enc.Hero.Level) : (foe ? 1 : heroLevel);
                if (!foe && _fhero != null) lv = _fhero.Level;
                _stLevel[i].text = lv.ToString();
            }
            if (_stExp != null)
            {
                float er = _fhero != null ? (float)_fhero.Exp / Mathf.Max(1, _fhero.ExpToNext) : 0f;
                if (_fhero != null) SetTrackLen(_stExp, _fhero.ExpToNext, hudStatRef, false);
                SetPill(_stExp, er, false);
                _stExpText.text = _fhero != null ? $"{_fhero.Exp}/{_fhero.ExpToNext}" : "";
            }
        }

        /// <summary>Edit-time preview (art lead 2026-12-04 "vẫn thế mà ?": the scene must show the new gameplay without Play):
        /// the first map stage's monster as the foe (portrait, Spine hero off), real levels in the rings and the bars sized
        /// from the real stats. Play overwrites all of it from the running match.</summary>
        public int ApplyEditPreview()
        {
            if (Application.isPlaying || Stage == null || !statusHudV3) return 0;
            var rules = progression != null ? progression.rules : new ProgressionRules();
            var t = tuningAsset != null ? tuningAsset.tuning : new SlotFiveTuning();
            int heroLv = Mathf.Max(1, PlayerPrefs.GetInt("SF.Forest.lv", heroLevel));
            MonsterDef mon = null; int monLv = heroLv;
            if (map != null && map.stages.Length > 0) { mon = map.stages[0].monster; monLv = map.stages[0].level; }
            var hero = rules.HeroStats(t, heroLv);
            var foeSt = rules.MonsterStats(t, monLv, mon);
            int n = 0;
            for (int i = 0; i < 2; i++)
            {
                var root = Stage.Find(StatusName[i]);
                if (root == null) continue;
                bool foe = i == 1;
                var st = foe ? foeSt : hero;
                var lv = root.Find("Ring/Level/Label") ?? root.Find("Ring/Level");
                var lvText = lv != null ? lv.GetComponent<Text>() : null;
                if (lvText != null) lvText.text = (foe ? monLv : heroLv).ToString();
                void Bar(string name, float max, float ratio, string text)
                {
                    var fill = root.Find(name + "/Fill");
                    if (fill == null) return;
                    var img = fill.GetComponent<Image>();
                    SetTrackLen(img, max, hudStatRef, foe);
                    SetPill(img, ratio, foe);
                    var tx = root.Find(name + "/Text");
                    if (tx != null && tx.GetComponent<Text>() != null) tx.GetComponent<Text>().text = text;
                }
                Bar("HpTrack", st.maxHp, 1f, $"{st.maxHp}/{st.maxHp}");
                Bar("MpTrack", st.maxMp, 0f, $"0/{st.maxMp}");                   // a fight starts with 0 MP
                int exp = PlayerPrefs.GetInt("SF.Forest.exp", 0), need = Mathf.Max(1, forestExpPerLevel) * Mathf.Max(1, heroLv);
                if (!foe) Bar("ExpTrack", need, (float)exp / need, $"{exp}/{need}");
                n++;
            }
            var foeImg = Stage.Find("FoeFighter") != null ? Stage.Find("FoeFighter").GetComponent<Image>() : null;
            if (foeImg != null && foeUsesMonsterPortrait && mon != null && mon.portrait != null)
            {
                var art = FoeArtImage(foeImg);
                PlaceFoeArt(foeImg, art, mon.portrait);
                art.gameObject.SetActive(true);
                foeImg.enabled = false;
                var skel = foeImg.transform.Find("HeroSpine");
                if (skel != null) skel.gameObject.SetActive(false);   // Play turns it back on for monsters without a portrait
                n++;
            }
            return n;
        }
    }
}
