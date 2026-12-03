using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Menu Slot Five → Build Scene: creates or updates the portrait game scene and the tuning asset.
    /// Layout v7 (2026-11-27): the UI is saved in the scene under SlotFive/SlotFiveCanvas, so it can be edited in the
    /// Hierarchy. Build Scene keeps an existing scene and its UI (only the art / VFX fields of SlotFiveGame are
    /// re-assigned); Rebuild UI throws the UI away and builds it again from SlotFiveLayout, after a backup.
    /// </summary>
    public static class SlotFiveSceneBuild
    {
        public const string Root = "Assets/SlotFive";
        public const string ScenePath = Root + "/Scenes/SlotFive_Match3.unity";
        /// <summary>Scene backups live outside Assets/ (project root SceneBackups/SlotFive) so Unity never imports them.</summary>
        public static string BackupDir => System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "SceneBackups", "SlotFive");
        public const string TuningPath = Root + "/SlotFiveTuning.asset";
        public const string GeneratedRoot = Root + "/Art/Generated";

        [MenuItem("Slot Five/Build Scene")]
        public static void Build() => BuildInternal(rebuildUi: false);

        [MenuItem("Slot Five/Rebuild UI (ghi đè chỉnh tay)")]
        public static void RebuildUi()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Slot Five",
                    "Xoá UI đang có trong scene SlotFive (kể cả chỉnh tay trong Hierarchy) và dựng lại từ SlotFiveLayout?\n\n" +
                    "Scene hiện tại được sao lưu vào " + BackupDir + " trước.", "Dựng lại", "Huỷ"))
                return;
            BuildInternal(rebuildUi: true);
        }

        [MenuItem("Slot Five/Apply Layout")]
        public static void ApplyLayout()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước khi áp layout."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var game = Object.FindObjectOfType<SlotFiveGame>();
            if (game == null || game.transform.Find(SlotFiveGame.CanvasName) == null)
            {
                Debug.LogError("[SlotFive] Scene chưa có UI, chạy Slot Five → Build Scene trước.");
                return;
            }
            Backup();
            AssignUiSheet(game);
            AssignGenerated(game);
            game.ApplyLayout();
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SlotFive] Layout applied: " + ScenePath);
        }

        private static void BuildInternal(bool rebuildUi)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước khi build scene."); return; }
            if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");

            var tuning = AssetDatabase.LoadAssetAtPath<SlotFiveTuningAsset>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<SlotFiveTuningAsset>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }

            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            if (exists && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                var cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SlotFiveColors.Letterbox;
                camGo.transform.position = new Vector3(0, 0, -10);
            }
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

            var game = Object.FindObjectOfType<SlotFiveGame>();
            if (game == null) game = new GameObject("SlotFive").AddComponent<SlotFiveGame>();
            game.tuningAsset = tuning;
            AssignVfx(game);
            AssignUiSheet(game);
            AssignGenerated(game);

            var canvas = game.transform.Find(SlotFiveGame.CanvasName);
            string what;
            if (canvas != null && rebuildUi)
            {
                Backup();
                Object.DestroyImmediate(canvas.gameObject);
                canvas = null;
                what = "UI dựng lại từ đầu (bản cũ đã sao lưu)";
            }
            else what = canvas != null ? "giữ UI có sẵn trong Hierarchy" : "dựng UI mới";
            if (canvas == null) game.BuildHierarchy();
            what += "; " + EnsureMatch3Board(game);

            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[SlotFive] Scene built: {ScenePath} ({what})");
        }

        /// <summary>
        /// Slot Five → Add Board UI (match-3): only adds the missing parts of the 7 x 7 board to the saved scene and hides
        /// the old 4 x 4 reel UI; nothing else in the scene or on SlotFiveGame is touched.
        /// </summary>
        /// <summary>Meta tabs (Docs/UI/slotfive-meta-tabs/ux-spec.md 12): builds the missing Stage/MetaTabs, MetaEquip,
        /// MetaUpgrade, MetaShop, MetaReward and moves the Home bottom, keeping hand edits; then checks every MetaUiNames path.</summary>
        [MenuItem("Slot Five/Build Meta UI (tabs)")]
        public static void BuildMetaUi()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var game = Object.FindObjectOfType<SlotFiveGame>();
            if (game == null || game.transform.Find(SlotFiveGame.CanvasName) == null)
            {
                Debug.LogError("[SlotFive] Scene chưa có UI, chạy Slot Five → Build Scene trước.");
                return;
            }
            SlotFiveUi.UseAssets(game.roundedSprite, game.circleSprite);
            int made = game.EnsureSettingsUi();
            var stage = game.transform.Find(SlotFiveGame.CanvasName + "/Stage");
            var missing = new System.Collections.Generic.List<string>();
            foreach (var path in MetaUiNames.All) if (stage.Find(SlotFiveGame.HomeRootName + "/" + path) == null) missing.Add(path);
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SlotFive] Meta UI: {made} khối mới / dời; thiếu {missing.Count} đường dẫn" + (missing.Count > 0 ? ": " + string.Join(", ", missing) : ""));
        }

        [MenuItem("Slot Five/Add Board UI (match-3)")]
        public static void AddBoardUi()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước."); return; }
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("[SlotFive] Đóng prefab đang mở trước.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var game = Object.FindObjectOfType<SlotFiveGame>();
            if (game == null || game.transform.Find(SlotFiveGame.CanvasName) == null)
            {
                Debug.LogError("[SlotFive] Scene chưa có UI, chạy Slot Five → Build Scene trước.");
                return;
            }
            SlotFiveUi.UseAssets(game.roundedSprite, game.circleSprite);
            string what = EnsureMatch3Board(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[SlotFive] " + what);
        }

        /// <summary>
        /// Match-3 board in the Hierarchy (art lead 2026-11-30, "đưa ui mới ra hiarachy luôn"): Board / Gems / Gem_x_y
        /// with their parts, made only where missing (hand edits kept); the old 4 x 4 reel UI is set inactive, not deleted.
        /// </summary>
        public static string EnsureMatch3Board(SlotFiveGame game)
        {
            int made = game.EnsureBoard();
            int mp = game.EnsureMpBars();
            int settings = game.EnsureSettingsUi();
            var stage = game.transform.Find(SlotFiveGame.CanvasName + "/Stage");
            int hidden = 0;
            foreach (var name in new[] { "ReelFrame", "GridFrame" })
            {
                var t = stage != null ? stage.Find(name) : null;
                if (t != null && t.gameObject.activeSelf) { t.gameObject.SetActive(false); hidden++; }
            }
            return $"board match-3: {made} object mới, ẩn {hidden} object reel cũ; thanh MP: {mp} object mới; Setting / Home: {settings} khối mới";
        }

        private static void Backup()
        {
            System.IO.Directory.CreateDirectory(BackupDir);
            string dst = System.IO.Path.Combine(BackupDir, $"SlotFive_{System.DateTime.Now:yyyyMMdd_HHmmss}.unity");
            System.IO.File.Copy(ScenePath, dst, true);
            // Keep the 5 newest backups.
            var old = System.IO.Directory.GetFiles(BackupDir, "SlotFive_*.unity");
            System.Array.Sort(old);
            for (int i = 0; i < old.Length - 5; i++) System.IO.File.Delete(old[i]);
            Debug.Log("[SlotFive] Backup: " + dst);
        }

        /// <summary>
        /// Writes the procedural rounded box / disc as PNG assets (once) so UI saved in the scene can reference them.
        /// </summary>
        public static void AssignGenerated(SlotFiveGame game)
        {
            if (!AssetDatabase.IsValidFolder(GeneratedRoot)) AssetDatabase.CreateFolder(Root + "/Art", "Generated");
            game.roundedSprite = WritePng(GeneratedRoot + "/T_SF_Rounded.png", SlotFiveUi.RoundedTexture(),
                Vector4.one * SlotFiveUi.RoundedRadius);
            game.circleSprite = WritePng(GeneratedRoot + "/T_SF_Circle.png", SlotFiveUi.CircleTexture(), Vector4.zero);
            SlotFiveUi.UseAssets(game.roundedSprite, game.circleSprite);
        }

        private static Sprite WritePng(string path, Texture2D tex, Vector4 border)
        {
            if (!System.IO.File.Exists(path))
            {
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border || importer.mipmapEnabled
                || importer.filterMode != FilterMode.Bilinear)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public const string VfxRoot = "Assets/VFX/SF_Cast/Prefabs/";

        /// <summary>Hooks the SF_Cast prefabs (demo set: volt, blade, heal, shield) into the game view.</summary>
        public static void AssignVfx(SlotFiveGame game)
        {
            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(VfxRoot + "VFX_SF_" + n + ".prefab");
            var keys = new[] { null, "Volt", null, null, "Blade", "Heal", "Shield", null };
            game.projectilePrefabs = new GameObject[keys.Length];
            game.hitPrefabs = new GameObject[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                game.projectilePrefabs[i] = P("Proj" + keys[i]);
                game.hitPrefabs[i] = P("Hit" + keys[i]);
            }
            game.blockPrefab = P("Block");
            game.chainFlashPrefab = P("ChainFlash");
            game.voltLinkPrefab = P("VoltLink");
            game.matchPopPrefab = P("MatchPop");
            // Volt cast = bolt strike from the chain (Docs/VFX/SF_VoltStrike/Plan.md); replaces ProjVolt / HitVolt in play.
            game.voltStrikePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/SF_VoltStrike/Prefabs/VFX_SF_VoltStrike.prefab");
            // Blade cast = one sword per matched icon stabbing the fighter (Docs/VFX/SF_SwordRain/Plan.md).
            GameObject Sw(string n) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/SF_SwordRain/Prefabs/VFX_SF_" + n + ".prefab");
            game.swordProjPrefab = Sw("SwordProj");
            game.swordImpactPrefab = Sw("SwordImpact");
            game.swordAppearPrefab = Sw("SwordAppear");
            game.swordFinalPrefab = Sw("SwordFinal");
        }

        public const string IconRoot = "Assets/SlotFive/Art/Icons/";

        /// <summary>Icon art (art lead's fantasy-slot-assets pack, 2026-11-27, 256 x 320): volt, blade, heal, shield, lucky star.</summary>
        public static void AssignIcons(SlotFiveGame game)
        {
            var keys = new[] { null, "Volt", null, null, "Blade", "Heal", "Shield", "Lucky" };
            game.iconSprites = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                string path = IconRoot + "T_SF_Icon_" + keys[i] + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[SlotFive] missing icon " + path); continue; }
                if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.maxTextureSize != 512)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = 512;
                    importer.SaveAndReimport();
                }
                game.iconSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }

        public const string SheetRoot = "Assets/SlotFive/Art/UISheet/";
        public const string BoardArt = "Assets/SlotFive/Art/UI/T_SF_Board7.png";

        /// <summary>
        /// Layout v6 (2026-11-27): every piece of the art lead's UI sheet + demo mock-up, cut by
        /// tools/slotfive_ui/slice.py into Art/UISheet. Icons: volt, blade, heal, shield, lucky star.
        /// </summary>
        public static void AssignUiSheet(SlotFiveGame game)
        {
            Sprite S(string n, Vector4 border = default) => LoadSprite(SheetRoot + "T_SF_" + n + ".png", 1024, border);

            var keys = IconKeys;
            game.iconSprites = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++)
                if (keys[i] != null) game.iconSprites[i] = S("IconSq_" + keys[i]);

            // v6.2: square grid with the slots drawn in, so no separate cell art (T_SF_ReelGrid / T_SF_Cell of v6.1
            // and the sheet icons T_SF_Icon_* stay in the folder, unused).
            game.reelBgSprite = S("ReelGridSq");
            // Match-3 (2026-11-30, art lead picked variant A): 7 x 7 board with the slots drawn in.
            game.boardSprite = LoadSprite(BoardArt, 1024);
            AssignSpecialIcons(game);
            game.cellSprite = null;
            game.reelFrameSprite = null;
            // Layout 2 (2026-11-29): arena background, stone panel and buttons (set A), cleaned hero cut-outs.
            // The previous art (StageBg, PanelBottom, Banner, Vs, Btn*, Hero*) stays in the folder.
            Sprite Big(string n) => LoadSprite(SheetRoot + "T_SF_" + n + ".png", 2048);
            game.stageBgSprite = Big("StageBg_B");
            game.panelSprite = Big("A_Panel");
            game.legendSprite = S("PanelLegend", new Vector4(44, 44, 44, 44));
            game.bannerSprite = null;
            game.fighterSprites = new[] { S("HeroPlayer_Clean"), S("HeroFoe_Clean") };
            game.vsSprite = null;
            game.hpTrackSprite = S("HpTrack", new Vector4(22, 22, 22, 22));
            game.hpBarSprite = S("HpBar");
            game.hpBarLowSprite = S("HpBarLow");
            game.shieldBarSprite = S("ShieldBar");
            game.tagSprites = new[] { S("TagPlayer"), S("TagFoe") };
            game.helpBtnSprite = S("A_Help");
            game.fastBtnSprite = S("A_Fast");
            game.spinBtnSprite = S("A_Spin");
            game.newBtnSprite = S("A_New");
            game.buttonArtHasCaption = false;
            AssignSettingsArtV3(game);   // art lead approved 2026-12-03 (kit B + C set: AssignSettingsArt, kept for reference)
            AssignHomeArt(game);
        }

        /// <summary>
        /// Settings popup + Home art (2026-12-03, Docs/UI/match3-settings/): frame / header / stud from ChatGPT kit B, buttons
        /// and gear from kit C, cut by tools/slotfive_ui/settings_kit.py at half the kit size, imported at 200 px per unit.
        /// </summary>
        public static void AssignSettingsArt(SlotFiveGame game)
        {
            Sprite S(string n, Vector4 border = default)
            {
                string path = SheetRoot + "T_SF_" + n + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[SlotFive] missing " + path); return null; }
                if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.spritePixelsPerUnit != 200f
                    || importer.spriteBorder != border || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = border;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            game.settingsBtnSprite = S("BtnSettings");
            game.popupFrameSprite = S("PopupFrame", new Vector4(60, 60, 60, 60));
            game.popupHeaderSprite = S("PopupHeader");
            game.popupStudSprite = S("PopupStud");
            game.replayBtnSprite = S("BtnPrimary");
            game.homeBtnSprite = S("BtnSecondary");
            game.closeBtnSprite = S("BtnClose");
            game.playBtnSprite = S("BtnPrimary");
            game.popupStudTopSprite = game.popupStudBottomSprite = null;
            game.iconCaptionStart = 0f;
            game.playCaptionDark = false;
        }

        /// <summary>
        /// Home v2 art (2026-12-03, approved): forest path background, soft ellipse for the monster shadow / mist, and the
        /// hero-style monster portraits on the Map01 MonsterDef assets (tools/slotfive_ui/home_path.py).
        /// </summary>
        public static void AssignHomeArt(SlotFiveGame game)
        {
            Sprite S(string path, int maxSize, bool compress)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[SlotFive] missing " + path); return null; }
                var comp = compress ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
                if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.maxTextureSize != maxSize
                    || importer.textureCompression != comp)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = maxSize;
                    importer.textureCompression = comp;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            game.homeBgSprite = S(Root + "/Art/UI/T_SF_HomePath.png", 2048, true);
            game.softEllipseSprite = S(Root + "/Art/UI/T_SF_SoftEllipse.png", 256, false);
            foreach (var key in new[] { "MistCap", "WispFly", "MossShell", "ThornWolf", "LeafMantis", "Boss_MistStag" })
            {
                var mon = AssetDatabase.LoadAssetAtPath<MonsterDef>(Root + "/Progression/Monsters/Map01/M_" + key + ".asset");
                var art = S(Root + "/Art/Monsters/Map01/T_SF_Mon_" + key + ".png", 512, false);
                if (mon == null || art == null) continue;
                mon.portrait = art;
                EditorUtility.SetDirty(mon);
            }
        }

        /// <summary>
        /// Settings / Home art v3 (2026-12-03, art lead "bố cục ổn nhưng cần vẽ lại asset"): built from the button set in
        /// use (Art_Local: violet stone, gold filigree corners) by tools/slotfive_ui/settings_kit_v3.py. Approved 2026-12-03;
        /// AssignUiSheet assigns it.
        /// </summary>
        public static void AssignSettingsArtV3(SlotFiveGame game)
        {
            Sprite S(string n, Vector4 border = default)
            {
                string path = SheetRoot + "T_SF_Set_" + n + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[SlotFive] missing " + path); return null; }
                if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.spritePixelsPerUnit != 200f
                    || importer.spriteBorder != border || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.spritePixelsPerUnit = 200f;
                    importer.spriteBorder = border;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            game.settingsBtnSprite = S("Gear");
            game.popupFrameSprite = S("Frame", new Vector4(77, 77, 77, 77));
            game.popupHeaderSprite = S("Header", new Vector4(32, 0, 32, 0));
            game.popupStudSprite = null;
            game.popupStudTopSprite = S("StudTop");
            game.popupStudBottomSprite = S("StudBottom");
            // Art lead 2026-12-03 ("chữ ko nằm trong khung chữ, bỏ mấy cái icon đi"): plain stone, centred caption.
            // "làm cho 3 nút này khác biệt nhau": same stone, recoloured (green replay, blue home, red close).
            game.replayBtnSprite = S("BtnGreen");
            game.homeBtnSprite = S("BtnBlue");
            game.closeBtnSprite = S("BtnRed");
            game.playBtnSprite = S("Play");
            game.iconCaptionStart = 0f;
            game.playCaptionDark = true;
        }

        /// <summary>Art key per board icon index (fire, volt, frost, earth, blade, heal, shield, lucky, mana); null = no art.</summary>
        public static readonly string[] IconKeys = { null, "Volt", null, null, "Blade", "Heal", "Shield", "Lucky", "Mana" };

        public const string SpecialIconRoot = "Assets/SlotFive/Art/Icons/Special/";

        /// <summary>
        /// Match-3 special gem art (brief_match3 8), when present: Special/T_SF_IconPower_&lt;Key&gt;.png and
        /// T_SF_IconNova_&lt;Key&gt;.png. Missing files leave the slot empty (the game draws a code placeholder).
        /// </summary>
        public static void AssignSpecialIcons(SlotFiveGame game)
        {
            var keys = IconKeys;
            game.powerIcons = new Sprite[keys.Length];
            game.novaIcons = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                game.powerIcons[i] = LoadIfPresent(SpecialIconRoot + "T_SF_IconPower_" + keys[i] + ".png");
                game.novaIcons[i] = LoadIfPresent(SpecialIconRoot + "T_SF_IconNova_" + keys[i] + ".png");
            }

            Sprite LoadIfPresent(string path) => AssetImporter.GetAtPath(path) is TextureImporter ? LoadSprite(path, 512) : null;
        }

        /// <summary>Imports a UI texture as a single Sprite (no mipmaps, optional 9-slice border) and loads it.</summary>
        public static Sprite LoadSprite(string path, int maxSize, Vector4 border = default)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("[SlotFive] missing " + path); return null; }
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled
                || importer.maxTextureSize != maxSize || importer.spriteBorder != border)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = maxSize;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void AddToBuildSettings()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Batch entry: Unity -batchmode -executeMethod SlotFive.Editor.SlotFiveSceneBuild.BuildBatch -quit</summary>
        public static void BuildBatch() => Build();
    }
}
