using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Settings popup (Chơi lại / Về Home / Đóng) and the Home panel (2026-12-03, Docs/UI/match3-settings/ux-spec.md).
    /// View only: replay goes through Match.LoadEncounter / LoadLevel / NewMatch; while the popup or Home is open the match
    /// is not ticked. The UI lives in the scene under Stage (EnsureSettingsUi makes only what is missing, so hand edits
    /// are kept) and is found by name in BindSettings.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        public const string SettingsBtnName = "sf-settings", SettingsName = "Settings", HomeName = "Home", HomePathBgName = "PathBg";

        /// <summary>Initial captions for the saved hierarchy and the legacy Home.</summary>
        public static class SettingsText
        {
            public const string Title = "CÀI ĐẶT", Replay = "CHƠI LẠI", Home = "VỀ HOME", Close = "ĐÓNG";
            public const string Play = "CHƠI", Boss = "Trùm";
            public static string Stage(int stage) => $"Màn 1-{stage + 1}";
            public static string Hero(int level) => $"Hero Lv {level}";
        }

        [Header("Settings + Home (2026-12-03); empty = placeholder shapes")]
        [Tooltip("On: Play opens on the Home panel; off: straight into the match (old behaviour).")]
        public bool startAtHome = true;
        public Sprite settingsBtnSprite;
        [Tooltip("Popup / Home card frame (9-slice).")]
        public Sprite popupFrameSprite;
        [Tooltip("Header plate on the popup / Home card (title, map name).")]
        public Sprite popupHeaderSprite;
        [Tooltip("Diamond stud put on the left, right and bottom edge of the frame (kit B).")]
        public Sprite popupStudSprite;
        [Tooltip("Gold ornament put on the top / bottom centre of the frame (v3, cut from T_SF_A_Panel).")]
        public Sprite popupStudTopSprite, popupStudBottomSprite;
        [Tooltip("Buttons: Chơi lại, Về Home, Đóng (popup), Chơi (Home).")]
        public Sprite replayBtnSprite, homeBtnSprite, closeBtnSprite, playBtnSprite;
        [Tooltip("Chơi lại / Về Home art carries an icon on the left: their captions start at this fraction of the art width, " +
                 "left-aligned so both lines start at the same x (art lead 2026-12-03 \"xếp chữ bị lệch\"). 0 = centred caption.")]
        [Range(0f, 0.6f)] public float iconCaptionStart = 0f;
        [Tooltip("Dark caption on the Chơi button (gold art, like the old QUAY / GỢI Ý button).")]
        public bool playCaptionDark = true;
        [Tooltip("Home background (forest path); empty = the stage background.")]
        public Sprite homeBgSprite;
        [Tooltip("Soft white ellipse (T_SF_SoftEllipse): the monster's ground shadow and the mist over its feet.")]
        public Sprite softEllipseSprite;
        [Tooltip("Home monster grading (art lead \"chưa hòa nhập với môi trường\"): multiplies the portrait by the forest light.")]
        public Color homeMonsterTint = new Color(0.94f, 0.92f, 1f);   // art lead: 0.80 / 0.74 / 0.94 was too dark
        public Color homeMonsterShadow = new Color(0.05f, 0f, 0.1f, 0.67f);
        public Color homeMonsterMist = new Color(0.67f, 0.59f, 0.9f, 0.27f);
        [Header("Home flow (2026-12-03): after a match, back to Home; a win walks deeper and shows the next monster")]
        public bool autoHomeAfterMatch = true;
        [Tooltip("Time (ms, real time) the match result stays on screen before going back to Home.")]
        [Range(0f, 5000f)] public float resultHoldMs = 1800f;
        [Tooltip("Walk-deeper animation length (ms) and how far it zooms into the path.")]
        [Range(300f, 4000f)] public float advanceMs = 1600f;
        [Range(1f, 3f)] public float advanceZoom = 1.8f;

        public bool SettingsOpen { get; private set; }
        public bool HomeOpen { get; private set; }
        /// <summary>The match is frozen while the popup or Home is up.</summary>
        public bool MatchPaused => SettingsOpen || HomeOpen;

        private RectTransform _settings, _home, _homePath, _monsterBox;
        private Image _homePathImg, _monsterArt;
        private Text _monsterName, _monsterInfo;
        private CanvasGroup _monsterGroup;
        private Button _playBtn;
        private float _homeAt = -1f;            // real time to go back to Home after a match, -1 = none
        private bool _homeAfterWin;
        private float _advanceStart = -1f;      // real time the walk-deeper animation started, -1 = none
        private bool _advanceSwapped;
        private Text _settingsInfo, _homeMap, _homeStage, _homeHero;

        private static readonly Color CaptionColor = new Color(1f, 0.98f, 0.92f);
        private static readonly Color CaptionOutline = new Color(0.12f, 0.04f, 0.24f, 0.95f);

        // ------------------------------------------------------------ build (edit time or first play)

        /// <summary>Creates the gear button, the popup and Home under Stage where missing. Returns objects made.</summary>
        public int EnsureSettingsUi()
        {
            int made = 0;
            if (Stage == null) Stage = transform.Find(CanvasName + "/Stage") as RectTransform;
            if (Stage == null) return 0;

            if (Stage.Find(SettingsBtnName) == null)
            {
                MakeButton(SettingsBtnName, Stage, SlotFiveLayout.SettingsBtn, settingsBtnSprite, settingsBtnSprite == null ? "⚙" : "", 26);
                made++;
            }

            if (Stage.Find(SettingsName) == null)
            {
                var dim = SlotFiveUi.Box(SettingsName, Stage, new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.Height), new Color(0.03f, 0.01f, 0.08f, 0.68f));
                dim.raycastTarget = true;
                dim.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // tap outside = close
                var win = Frame("Window", dim.transform, SlotFiveLayout.SettingsWindow);
                Header("Title", win, SlotFiveLayout.SettingsTitle, SettingsText.Title);
                MakeButton("sf-replay", win, SlotFiveLayout.ReplayBtn, replayBtnSprite, SettingsText.Replay, 26, true);
                MakeButton("sf-home", win, SlotFiveLayout.HomeBtn, homeBtnSprite, SettingsText.Home, 26, true);
                MakeButton("sf-settings-close", win, SlotFiveLayout.SettingsCloseBtn, closeBtnSprite, SettingsText.Close, 22);
                Caption("Info", win, SlotFiveLayout.SettingsInfo, "", 17, new Color(0.85f, 0.8f, 1f));
                dim.gameObject.SetActive(false);
                made++;
            }

            if (Stage.Find(HomeName) == null)
            {
                var bg = SlotFiveUi.Box(HomeName, Stage, new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.Height), Color.white, homeBgSprite != null ? homeBgSprite : stageBgSprite);
                bg.raycastTarget = true;
                if (bg.sprite == null) bg.color = SlotFiveColors.Bg;
                var shade = SlotFiveUi.Box("Shade", bg.transform, new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.Height), new Color(0.08f, 0.02f, 0.2f, 0.35f));
                shade.raycastTarget = false;
                // No game title (art lead 2026-12-03: "bỏ tên slot five đi").
                var card = Frame("Card", bg.transform, SlotFiveLayout.HomeCard);
                Header("MapTag", card, SlotFiveLayout.HomeMapTag, "");
                Caption("Stage", card, SlotFiveLayout.HomeStageText, "", 34, CaptionColor);
                Caption("Hero", card, SlotFiveLayout.HomeHeroText, "", 20, new Color(0.85f, 0.8f, 1f));
                var play = MakeButton("sf-play", bg.transform, SlotFiveLayout.PlayBtn, playBtnSprite, SettingsText.Play, 40);
                if (playBtnSprite != null && playCaptionDark)
                {
                    play.color = new Color(0.27f, 0.11f, 0.04f);
                    play.GetComponent<Outline>().effectColor = new Color(1f, 0.91f, 0.59f, 0.9f);
                }
                bg.gameObject.SetActive(false);
                made++;
            }
            made += EnsureHomeV2(Stage.Find(HomeName) as RectTransform);
            made += EnsureForestUi();          // forest walk Home (SlotFiveGame.Forest.cs), kept in the Hierarchy
            made += EnsureStatusHud();         // fight status HUD v3 (SlotFiveGame.Hud.cs)
            made += EnsureMetaUi();            // meta tabs + Equip / Upgrade / Shop / MetaReward (SlotFiveGame.Meta.cs)
            made += ApplyForestV3(FindForest());   // slot frame v2, % only progress (after the forest moved under HomeRoot)
            made += ApplyProgressV2(FindForest());
            made += ApplyProgressCompact(FindForest());  // compact card: map tag + bar, no "ĐỘ SÂU" (2026-12-04)
            made += EnsureReelPortraits(FindForest());   // reel centre portrait (SlotFiveGame.Forest.cs)
            made += EnsureForestStory(FindForest());     // story box under the slot, in the Hierarchy (plan 2026-12-05 1)
            made += EnsureForestEventArt(FindForest());  // floating event icon on the path (plan 2026-12-05 2)
            made += EnsureForestBagFit(FindForest());    // bag line fits with stones / recipes (plan 2026-12-05 4)
            made += ApplyHomeHud(FindForest());          // Home HUD v2 + background B (SlotFiveGame.HomeHud.cs, 2026-12-04)
            made += EnsureCurrencyIcons();               // Gold / Diamond icons in Home texts (InlineIconText)
            made += EnsureFoeArt();                      // foe monster portrait in fights (SlotFiveGame.cs)
            ApplyEditPreview();                          // sample fight shown in the scene (SlotFiveGame.Hud.cs)
            return made;
        }

        /// <summary>
        /// Home v2 (2026-12-03, art lead "phối cảnh dạng đường mòn tiến vào rừng"): the background moves to its own child
        /// "PathBg" (so it can zoom while the card / monster / button stay), and the "Monster" box (portrait, name, level)
        /// is added. Only what is missing is made; an old Home keeps its hand edits.
        /// </summary>
        private int EnsureHomeV2(RectTransform home)
        {
            if (home == null) return 0;
            int made = 0;
            var root = home.GetComponent<Image>();
            if (home.Find(HomePathBgName) == null)
            {
                var path = SlotFiveUi.Box(HomePathBgName, home, new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.Height), Color.white,
                    homeBgSprite != null ? homeBgSprite : root.sprite);
                path.transform.SetSiblingIndex(0);
                root.sprite = null;
                root.color = SlotFiveColors.Bg;     // shows only while the path zooms / fades
                made++;
            }
            if (home.Find("Monster") == null)
            {
                var box = SlotFiveUi.Node("Monster", home);
                SlotFiveUi.Place(box, SlotFiveLayout.HomeMonster);
                // Bottom-centre pivot: the walk-in scale grows the monster from its feet.
                var mr = SlotFiveLayout.HomeMonster;
                box.pivot = new Vector2(0.5f, 0f);
                box.anchoredPosition = new Vector2(mr.x + mr.width / 2f, -mr.yMax);
                var shadow = SlotFiveUi.Box("Shadow", box, SlotFiveLayout.HomeMonsterShadow, homeMonsterShadow, softEllipseSprite != null ? softEllipseSprite : SlotFiveUi.Circle);
                shadow.raycastTarget = false;
                var art = SlotFiveUi.Box("Art", box, SlotFiveLayout.HomeMonsterArt, Color.white);
                art.preserveAspect = true;
                // Bottom pivot: preserveAspect then keeps the feet on the shadow whatever the portrait's shape.
                var ar = SlotFiveLayout.HomeMonsterArt;
                art.rectTransform.pivot = new Vector2(0.5f, 0f);
                art.rectTransform.anchoredPosition = new Vector2(ar.x + ar.width / 2f, -ar.yMax);
                art.enabled = false;
                art.color = homeMonsterTint;
                var mist = SlotFiveUi.Box("Mist", box, SlotFiveLayout.HomeMonsterMist, homeMonsterMist, softEllipseSprite != null ? softEllipseSprite : SlotFiveUi.Circle);
                mist.raycastTarget = false;
                Caption("Name", box, SlotFiveLayout.HomeMonsterName, "", 26, CaptionColor);
                Caption("Info", box, SlotFiveLayout.HomeMonsterInfo, "", 18, new Color(0.88f, 0.82f, 1f));
                var play = home.Find("sf-play");
                if (play != null) box.SetSiblingIndex(play.GetSiblingIndex());
                made++;
            }
            return made;
        }

        private RectTransform Frame(string name, Transform parent, Rect r)
        {
            var img = SlotFiveUi.Box(name, parent, r, popupFrameSprite != null ? Color.white : SlotFiveColors.Hex(0x1E0C46), popupFrameSprite != null ? popupFrameSprite : SlotFiveUi.Rounded);
            img.raycastTarget = true;   // taps on the window do not reach the dim layer
            if (popupStudSprite != null)
            {
                var size = SlotFiveLayout.PopupStud;
                var at = new[] { new Vector2(0, r.height / 2), new Vector2(r.width, r.height / 2), new Vector2(r.width / 2, r.height) };
                string[] names = { "StudL", "StudR", "StudB" };
                for (int i = 0; i < 3; i++)
                {
                    var stud = SlotFiveUi.Box(names[i], img.transform, new Rect(0, 0, size.x, size.y), Color.white, popupStudSprite);
                    SlotFiveUi.Center(stud.rectTransform, at[i], size);
                    if (i == 2) stud.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
                }
            }
            var edge = SlotFiveLayout.PopupEdgeStud;
            if (popupStudTopSprite != null)
                SlotFiveUi.Center(SlotFiveUi.Box("StudT", img.transform, default, Color.white, popupStudTopSprite).rectTransform, new Vector2(r.width / 2, edge.y / 2), edge);
            if (popupStudBottomSprite != null)
                SlotFiveUi.Center(SlotFiveUi.Box("StudB2", img.transform, default, Color.white, popupStudBottomSprite).rectTransform, new Vector2(r.width / 2, r.height - edge.y / 2), edge);
            return img.rectTransform;
        }

        private void Header(string name, Transform parent, Rect r, string text)
        {
            var img = SlotFiveUi.Box(name, parent, r, popupHeaderSprite != null ? Color.white : SlotFiveColors.Player, popupHeaderSprite != null ? popupHeaderSprite : SlotFiveUi.Rounded);
            img.preserveAspect = popupHeaderSprite != null && img.type == Image.Type.Simple;
            Caption("Text", img.transform, new Rect(0, 0, r.width, r.height), text, 26, CaptionColor);
        }

        private Text Caption(string name, Transform parent, Rect r, string text, int size, Color color)
        {
            var holder = SlotFiveUi.Node(name, parent);
            SlotFiveUi.Place(holder, r);
            var t = SlotFiveUi.Label("Label", holder, text, size, color);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = CaptionOutline;
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private Text MakeButton(string name, Transform parent, Rect r, Sprite art, string caption, int size, bool iconOnLeft = false)
        {
            var b = SlotFiveUi.Button(name, parent, r, caption, size, art != null ? Color.white : SlotFiveColors.Button, CaptionColor, out var label, out var img);
            // Centre pivot: preserveAspect fits the art around the pivot, so a top-left pivot pushed the art up / left of
            // the centred caption (art lead 2026-12-03 "chữ ko nằm trong khung chữ").
            SlotFiveUi.Center(img.rectTransform, r.center, r.size);
            if (art != null)
            {
                img.sprite = art;
                img.type = art.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.preserveAspect = img.type == Image.Type.Simple;
            }
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = CaptionOutline;
            o.effectDistance = new Vector2(2f, -2f);
            if (iconOnLeft && art != null && iconCaptionStart > 0f)
            {
                // Width the art takes in the tap box (preserveAspect, centred), then the free stone right of the icon.
                var px = art.rect.size;
                float aw = px.x * Mathf.Min(r.width / px.x, r.height / px.y);
                float side = (r.width - aw) / 2f;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(side + aw * iconCaptionStart, 0f);
                label.rectTransform.offsetMax = new Vector2(-(side + aw * 0.06f), 0f);
            }
            return label;
        }

        // ------------------------------------------------------------ bind (play)

        private void BindSettings()
        {
            LoadLanguagePreference();
            EnsureSettingsUi();
            Need<Button>(Stage, SettingsBtnName).onClick.AddListener(OpenSettings);
            _settings = Need<RectTransform>(Stage, SettingsName);
            _settings.GetComponent<Button>().onClick.AddListener(CloseSettings);
            Need<Button>(_settings, "Window/sf-replay").onClick.AddListener(ReplayStage);
            Need<Button>(_settings, "Window/sf-home").onClick.AddListener(GoHome);
            Need<Button>(_settings, "Window/sf-settings-close").onClick.AddListener(CloseSettings);
            _settingsInfo = Need<Text>(_settings, "Window/Info/Label");
            _home = Need<RectTransform>(Stage, HomeName);
            Need<Button>(_home, "sf-play").onClick.AddListener(PlayFromHome);
            _homeMap = Need<Text>(_home, "Card/MapTag/Text/Label");
            _homeStage = Need<Text>(_home, "Card/Stage/Label");
            _homeHero = Need<Text>(_home, "Card/Hero/Label");
            _homePath = Need<RectTransform>(_home, HomePathBgName);
            _homePathImg = _homePath != null ? _homePath.GetComponent<Image>() : null;
            _monsterBox = Need<RectTransform>(_home, "Monster");
            if (_monsterBox != null)
            {
                _monsterGroup = _monsterBox.GetComponent<CanvasGroup>();   // not ??: Unity's fake null
                if (_monsterGroup == null) _monsterGroup = _monsterBox.gameObject.AddComponent<CanvasGroup>();
                _monsterArt = Need<Image>(_monsterBox, "Art");
                _monsterName = Need<Text>(_monsterBox, "Name/Label");
                _monsterInfo = Need<Text>(_monsterBox, "Info/Label");
            }
            _playBtn = Need<Button>(_home, "sf-play");
            Match.MatchEnded += status =>
            {
                if (!autoHomeAfterMatch) return;
                _homeAt = Time.unscaledTime + resultHoldMs / 1000f;
                _homeAfterWin = status == BattleStatus.Won;
            };
            // Overlays draw over the board, fighters and HUD.
            _settings.SetAsLastSibling();
            _home.SetAsLastSibling();
            BindForest();                       // forest walk Home (SlotFiveGame.Forest.cs) replaces _home when on
            BindLanguageOptions();
            SetSettings(false);
            SetHome(startAtHome);
        }

        // ------------------------------------------------------------ actions

        public void OpenSettings()
        {
            if (!HomeOpen || (ForestOn && !ForestSpinning && !PopupOpen && !RewardOpen))
                SetSettings(true);
        }
        public void CloseSettings() => SetSettings(false);

        /// <summary>Chơi lại: the same map stage (or level) from the start, through the normal load path.</summary>
        public void ReplayStage()
        {
            SetSettings(false);
            StartStage();
        }

        public void GoHome()
        {
            SetSettings(false);
            SetHome(true);
        }

        public void PlayFromHome()
        {
            if (_advanceStart >= 0f) return;    // still walking deeper
            ReleaseEventArt();                  // QA 2026-12-05: held forest event art / story must not outlive Home
            HidePopup();
            SetHome(false);
            StartStage();
        }

        /// <summary>Loads the selected fight: map stage → LoadEncounter, else level → LoadLevel, else a new match.</summary>
        private void StartStage()
        {
            if (ForestOn && _forestEncounter != null) { Match.LoadEncounter(_forestEncounter, FreshBoardSeed()); return; }   // replay the forest fight
            if (map != null) Match.LoadEncounter(SelectedEncounter());
            else if (level != null) Match.LoadLevel(level);
            else Match.NewMatch();
        }

        private MapStage SelectedMapStage => mapStage < 0 || mapStage >= map.stages.Length ? map.boss : map.stages[mapStage];
        private bool SelectedIsBoss => mapStage < 0 || mapStage >= map.stages.Length;

        private Encounter SelectedEncounter()
        {
            var st = SelectedMapStage;
            return new Encounter(progression != null ? progression.rules : null, new HeroProfile(heroLevel), st.monster, st.level, SelectedIsBoss, st.title);
        }

        private string StageName => map == null ? (level != null ? level.name : "") : SelectedIsBoss ? SettingsText.Boss : SettingsText.Stage(mapStage);

        private void SetSettings(bool open)
        {
            SettingsOpen = open;
            if (_settings == null) return;
            bool homeSettings = HomeOpen && ForestOn;
            _settings.Find("Window/sf-replay").gameObject.SetActive(!homeSettings);
            _settings.Find("Window/sf-home").gameObject.SetActive(!homeSettings);
            if (_languageOptions != null) _languageOptions.gameObject.SetActive(homeSettings);
            _settings.gameObject.SetActive(open);
            if (open && _settingsInfo != null)
                _settingsInfo.text = homeSettings ? L("forest.map") : map != null ? $"{map.title} · {StageName}" : StageName;
            if (open)
            {
                _settings.SetAsLastSibling();
                Match.CloseLegend();
            }
            SetVfxPaused(MatchPaused);
        }

        private void SetHome(bool open)
        {
            HomeOpen = open;
            if (ForestOn)
            {
                if (_home != null) _home.gameObject.SetActive(false);
                if (HomeRootT != null) HomeRootT.gameObject.SetActive(open);     // whole Home group off in a fight
                _forest.gameObject.SetActive(open);
                if (open) { RefreshForest(); Match.CloseLegend(); }
                else _homeAt = -1f;
                MetaOnSetHome(open);            // tab bar hidden in a fight; back at Home = tab Home, before the WIN / LOSS popup
                SetVfxPaused(MatchPaused);
                return;
            }
            if (_home == null) return;
            _home.gameObject.SetActive(open);
            if (open)
            {
                if (_homeMap != null) _homeMap.text = map != null ? map.title : "";
                if (_homeStage != null) _homeStage.text = StageName;
                if (_homeHero != null) _homeHero.text = map != null ? SettingsText.Hero(heroLevel) : "";
                ShowHomeMonster();
                Match.CloseLegend();
            }
            else _homeAt = -1f;
            SetVfxPaused(MatchPaused);
        }

        /// <summary>Particle VFX draw over the canvas, so they are hidden (and frozen) under the popup / Home.</summary>
        private void SetVfxPaused(bool paused)
        {
            if (_vfxLayer == null) return;
            _vfxLayer.gameObject.SetActive(!paused);
        }

        /// <summary>Portrait, name and "Lv n · band" of the selected stage's monster in the Home box.</summary>
        private void ShowHomeMonster()
        {
            if (_monsterBox == null) return;
            if (map == null) { _monsterBox.gameObject.SetActive(false); return; }
            _monsterBox.gameObject.SetActive(true);
            var st = SelectedMapStage;
            var mon = st.monster;
            if (_monsterArt != null)
            {
                _monsterArt.sprite = mon != null ? mon.portrait : null;
                _monsterArt.enabled = _monsterArt.sprite != null;
            }
            if (_monsterName != null) _monsterName.text = mon != null && mon.title.Length > 0 ? mon.title : st.title;
            if (_monsterInfo != null)
            {
                string band = progression != null ? progression.rules.BandOf(st.level - heroLevel).title : "";
                _monsterInfo.text = band.Length > 0 ? $"Lv {st.level} · {band}" : $"Lv {st.level}";
            }
        }

        /// <summary>Next stage after a win: 1-1 → … → last stage → boss; the boss stays selected once beaten.</summary>
        private void AdvanceStage()
        {
            if (map == null || mapStage < 0) return;
            mapStage = mapStage + 1 < map.stages.Length ? mapStage + 1 : -1;
        }

        /// <summary>Back to Home after the result, and the walk-deeper animation after a win (real time, not paused).</summary>
        private void TickHome()
        {
            if (ForestOn)
            {
                if (_homeAt >= 0f && Time.unscaledTime >= _homeAt && !HomeOpen)
                {
                    _homeAt = -1f;
                    SetSettings(false);
                    SetHome(true);
                    ForestFightEnded(_homeAfterWin);
                }
                TickMeta();
                TickForest();
                return;
            }
            if (_homeAt >= 0f && Time.unscaledTime >= _homeAt && !HomeOpen)
            {
                _homeAt = -1f;
                SetSettings(false);
                SetHome(true);                  // still shows the beaten monster
                if (_homeAfterWin && map != null && mapStage >= 0)
                {
                    _advanceStart = Time.unscaledTime;
                    _advanceSwapped = false;
                }
            }
            if (_advanceStart < 0f || _homePath == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - _advanceStart) / (advanceMs / 1000f));
            const float split = 0.55f;
            float zoom, alpha, box, boxScale;
            if (t < split)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / split);       // walk in: zoom to the vanishing point, fade out
                zoom = 1f + (advanceZoom - 1f) * e;
                alpha = 1f - 0.85f * e;
                box = 1f - e;
                boxScale = 1f;
            }
            else
            {
                if (!_advanceSwapped)
                {
                    _advanceSwapped = true;
                    AdvanceStage();
                    SetHome(true);              // card text + next monster
                }
                float u = Mathf.SmoothStep(0f, 1f, (t - split) / (1f - split));   // new spot: settle in, monster comes close
                zoom = 1f + 0.15f * (1f - u);
                alpha = 0.15f + 0.85f * u;
                box = u;
                boxScale = 0.7f + 0.3f * u;
            }
            ZoomHomePath(zoom);
            if (_homePathImg != null) _homePathImg.color = new Color(1f, 1f, 1f, alpha);
            if (_monsterGroup != null) _monsterGroup.alpha = box;
            if (_monsterBox != null) _monsterBox.localScale = Vector3.one * boxScale;
            if (_playBtn != null) _playBtn.interactable = t >= 1f;
            if (t >= 1f) _advanceStart = -1f;
        }

        /// <summary>Scales the path background around SlotFiveLayout.HomePathVanish (its rect is anchored top-left).</summary>
        private void ZoomHomePath(float k)
        {
            var v = SlotFiveLayout.HomePathVanish;
            var p = new Vector2(v.x * SlotFiveLayout.Width, -v.y * SlotFiveLayout.Height);
            _homePath.localScale = new Vector3(k, k, 1f);
            _homePath.anchoredPosition = -p * (k - 1f);
        }

        /// <summary>Esc: legend first, then the popup; Enter / Space on Home plays. Returns true when the key was used.</summary>
        private bool HandleSettingsKeys()
        {
            if (HomeOpen && SettingsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
                return true;
            }
            TickHome();
            if (HomeOpen)
            {
                if (ForestOn) ForestKeys();
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) PlayFromHome();
                return true;   // nothing else reacts under Home
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Match.LegendOpen) Match.CloseLegend();
                else SetSettings(!SettingsOpen);
                return true;
            }
            if (SettingsOpen)
            {
                if (Input.GetKeyDown(KeyCode.R)) ReplayStage();
                return true;
            }
            return false;
        }
    }
}
