# Pipeline notes: character sprite sheets (kimono B), for a future skill

Draft written during the work (2026-12-02). Order: concept → demo → sprite sheets (ChatGPT) → cut 512 frames → chain → Unity.

## 0. Rules from the art lead (keep)
- Only original designs; a reference image of a copyrighted character is looked at for the pose only, **never sent to ChatGPT**, the pose is described in words.
- ChatGPT costs subscription quota: count every call, batch independent jobs (`gpt_image.mjs batch --manifest`, concurrency ≤ 4).
- Generated images stay out of git. Commit only when asked.
- Sprite sheets are drawn by ChatGPT (art lead 2026-12-02: "ý tôi là làm sprite sheet bằng chat gpt"), not built from a Spine rig. (A Spine rig of layers from the demo was tried in `v3/` and dropped.)
- The sabre always points forward like the demo; attack / skill may swing it, rest and end poses = the demo.
- Frame 512×512, 12 fps base, transparent background, the same foot origin in every frame.

## 1. Concept and demo
- Concept: `../generated/kimono_swordsman_b_dao.png` (2 options generated, B chosen, then "sửa kiếm thành đao").
- Demo pose: ChatGPT edit of the concept never kept the long sabre (always drew a short knife). What worked: ChatGPT for body + hand (`sprite/gen/jobs_demo4.json`), then `scripts/demo_dao.py` pastes the approved dao layer (`layers/dao.png`) at the wanted angle under the fist, then one ChatGPT edit to clean the fist (`sprite/gen/jobs_demo_fix.json`).
- Mistakes on the way: blade edge facing up (dao layer mirrored the wrong way), sabre pointing back instead of forward, extra gold guard piece on the sash, charm left on the sash.
- Final master from the art lead: `source/demo_v3_master.png` (557×988).

## 2. Sprite sheets with ChatGPT (v3: `sprite_v3/gen/`)
- Every call: `mode generate`, reference = the master (`master.png`), one anim per image, ≤ 4 frames in ONE row so the character stays ~600+ px tall (3×2 grids gave ~400 px and lost sabre detail). Long anims are split over 2 images (`run_a/b`, `attack_a/b`, `skill_a/b`, `die_a/b`, `trans_start/stop`).
- Prompt template (verbatim in `sprite_v3/gen/jobs_v3.json`): names every detail to keep, says "sabre ALWAYS points FORWARD", "same size in every frame", "same thin grey ground line", "plain pure white background, no grid lines / numbers / text / shadows / motion lines", then the frame list. The first / last frame of a clip is "EXACTLY the pose of Image 1".
- Lessons from v1 / v2 sheets:
  - ChatGPT changes the hand holding the sabre between sheets → name the hand ("the arm with the flame crest") and fix single sheets with an edit + a grip reference.
  - It forgets removals (charm) in sheets it did not see edited → put "NO charm" in every prompt.
  - Run: ask for distinct leg phases (contact / down / passing / up), else all frames look alike. A sabre drawn small / wrongly assembled (guard on the wrong side of the fist) was fixed with an edit that lists the parts in order ("pommel, hilt in the fist, guard immediately left of the fist, blade…").
  - Tall heads in one sheet → scale by the standing height or the hair-block height, not one constant.

## 3. Cutting (`scripts/sprite_cut.py`, `SPRITE_V3=1` for v3)
- Cells: split on white gaps (`split_cells`), window = cell + 80 px each side, keep only blobs whose centroid is in the cell.
- Ground line: the longest thin horizontal grey line in the lower 40 % of the cell → its y = ground; painted white before matting.
- Matte from white (lo 170 / hi 248), inside always opaque; paper removal: halo band along the outline, big paper islands, white pockets next to red hair, paper touching the ground row. The sabre blade (big neutral grey area, mid tones, +5 px) is protected from all of these (else its bevel / outline vanish).
- Scale: idle = standing height → 306 px in the 512 frame; other parts = same hair-block height as idle (median over the part), die lying part uses the previous part's scale.
- Placement: per-frame x anchor = centre of the dark kimono pixels, y = ground → origin (274, 436) in the 512 frame.
- `defringe()` at final size: remove 1-px spikes (pixels with ≤ 2 opaque neighbours, twice), specks, and white halo only where the inner colour is dark; never an opening (it deleted the 1-px sabre outline).
- Chain: shared pose frames N (idle frame 0) and R1 (run frame 0) are copied byte-identical to every clip's first / last frame; `assert` checks it. Clips: idle, run_start, run, run_stop, attack, skill, hit, die (`chain.json`, `enter_pose` / `exit_pose` in each JSON).
- Durations per frame in the JSON: strikes slow wind-up, 33 ms cut, held follow-through ("nhịp nhanh lúc chém").

## 4. Unity (Slot Five, branch checkout `AI_VFX`)
- Copy `sprite*/<clip>.png|json` → `Assets/SlotFive/Art/Characters/KimonoB/kb_<clip>.*`.
- Batch: `Unity -batchmode -projectPath … -executeMethod SlotFive.Editor.KimonoBSpriteImport.BuildBatch` (reads `frame_size` from the JSON, pivot = origin, writes `Resources/SlotFive/PlayerSpriteAnim.asset`).
- Check no prefab is open in Prefab Mode before tests (MCP) / editor closed for batch.
- Tests: EditMode (`SpriteSheetAnimatorTests`), PlayMode `SpriteAnimInGameCapture` (env `SF_CAPTURE_DIR`) → screenshots; GIFs must use the per-frame durations (a GIF at a flat 160 ms looked like "lost the fast strike").

## 5. Spine (kept for reference, not used for sheets)
- Spine 4.3 CLI silently drops a 4.2-style `"ik"` key: write `"constraints": [{"type": "ik", …}]` with `"spine": "4.3.26"`.
- Weighted mesh vertices need bone indices ascending, else "Index -2 out of bounds" on import.
- PNG export: `lastFrame: true` to get the end pose; fixed crop: `cropX/cropY` are world coords of the bottom-left corner, output px = world × scale%.

## 6. ChatGPT calls used (kimono B sprite work, approx.)
- See the per-step entries in `../notes.md`; v3 sheets: 12 calls (this run), plus fixes listed in the report.

## 7. Strong strikes (v3b, art lead: "các đòn tấn công đang chưa đủ lực, cần đổ người thêm về phía trước, vươn đao ra xa hơn")
- ChatGPT **edit** of the 4 strike sheets only (`sprite_v3b/gen/jobs_strong.json`, edit target = old sheet in `v_before_strong/`, reference = master). 5 calls (attack_b timed out once at 720 s, re-run alone). Prompt verbatim in the manifest: base "Make the attack feel much MORE POWERFUL, keep frames / layout / size / ground line, sabre always forward" + per-frame directions (anticipation: crouch lower, pull the sabre further back; cut: lunge ~30°, front knee bent, back leg straight, arm fully extended, tip far in front; first / last frame stay EXACTLY the master pose).
- Cut with the skill script: `cut_sheets.py sprite_v3b/character.json` (same config as v3). No frame touches the 512 frame.
- Review before Unity (art lead rule): `sprite_v3b/attack_old_vs_new.gif`, `skill_old_vs_new.gif`, `contact_strike_old_vs_new.png`. Not imported into Unity until approved.
- skill_b impact frames now have rock / dust debris drawn by ChatGPT (an effect in the sprite).
- Cutting fixes for far-reaching weapons: `window_margin` (config, px each side of a cell; 380 here, default 80) so a blade crossing into the next cell stays with its own frame and a neighbour's blade tip is not kept as a stray piece; `origin` x moved 274 → 236 so the extended blade fits the 512 frame (margins left 44 / right 28 px over all clips). The importer reads the origin from the JSON, so the game anchor follows.

## 8. v3c (art lead on v3b: attack "đổ người khi chém về phía trước chứ k phải ngồi và đổ về phía sau"; skill "khi về dáng đứng idle thì cần thêm frame ở giữa… bỏ phần đất đá bắn lên đi, skill này để chém vào người")
- 4 ChatGPT edits (`sprite_v3c/gen/jobs_v3c.json`, prompts verbatim also in the skill `references/prompts.md`): attack_a (anticipation upright, hips high), attack_b (lean forward, hips high, front foot carries the weight, arm extended), skill_b (no debris, blade ends at enemy waist-knee height in the air), skill_c (new 4-frame recovery made by editing the old skill_b sheet: lunge hold → rising → sabre to the hip → master stand).
- Clip assembly by frame ranges: `"skill": ["skill_a", "skill_b:0-2", "skill_c:1-3"]` (cut_sheets.py `split_ref`); durations skill = 83/200/100/183/33/33/300/167/167/167.
- Review files (not in Unity): `sprite_v3c/attack_v3b_vs_v3c.gif`, `skill_v3b_vs_v3c.gif` (both on one real-time timeline), `contact_strike_recovery.png`.

## 9. v3d (art lead on v3c: "anim attack đang là dáng đâm rồi, không phải chém, làm lại / anim skill ổn rồi")
- Skill v3c locked (copied unchanged). Attack: attack_a kept (stand, raise, wound up); attack_b redrawn with `generate` (refs: master + attack_a sheet, 4 frames: mid-arc, cut, end of arc low in front, master stand); attack_c = recovery by `edit` of the new attack_b (end pose → rising → sabre to the hip → master stand). 2 calls.
- Clip: `"attack": ["attack_a", "attack_b:0-2", "attack_c:1-3"]`, durations 83/100/233/33/33/200/167/167/167.
- Review (not in Unity): `sprite_v3d/attack_v3c_vs_v3d.gif`, `contact_attack_v3d.png`.

## 10. v3e (art lead drew the blade direction per frame in magenta on the v3d contact: "ngoài việc đổ thêm người thì cần vung kiếm như các line tím tôi vẽ"; note saved `source/attack_arc_notes.png`)
- The art lead's own note image is sent to ChatGPT as Image 2 ("the MAGENTA lines show the direction and reach of the blade, from the hand, per frame") + per-frame wording (`sprite_v3e/gen/jobs_v3e.json`). attack_a frame 2 came out pointing forward → 1 edit to swing it back (`jobs_v3e_2.json`, with the recovery attack_c in the same batch). 4 calls.
- Raised blade went over the top of the 512 frame → origin y 436 → 476 (margins L 44 / R 36 / T ~35 / B ~35 over all clips).
- Review: `sprite_v3e/contact_attack_v3e_arc.png` (same magenta directions drawn from the guard on the new frames), `attack_v3d_vs_v3e.gif`.

## 11. v3f (art lead: "frame 1 đang k tương đồng với các frame còn lại")
- Frame 1 v3e vs 0 / 2: wide stance (legs apart, frames 0 / 2 narrow), taller hair block (108 vs 90 px), body turned more frontal, held by the far hand at the right side of the head (frames 0 / 2: near hand, picture left), longer-looking sabre.
- Edit only the middle frame of attack_a, refs master + `ref_f0_f2.png` (cut frames 0 and 2 on white) (`jobs_v3f.json`): stance now narrow and the body matches; a 2nd edit (`jobs_v3f_2.json`) asking for the other hand returned the frame unchanged. 2 calls. Lesson: "frame lấy đà vẽ riêng dễ lệch style, luôn gửi frame kề làm tham chiếu".

## 12. v3g (art lead: "vẽ lại frame 1. đưa kiếm và tay ra phía ngoài. frame 2 thì đưa kiếm thẳng ra"; note `source/attack_f1f2_notes.png`)
- Frame 1: redrawn from scratch by ONE ChatGPT edit of attack_a (`sprite_v3g/gen/jobs_v3g.json`, refs master + `ref_f0_f2.png`): held by the flame-crest arm (picture left), arm out away from the head, blade up-back ~45°, crest on the sleeve, narrow stance. OK first time: naming the arm by its visible mark and saying "Redraw ONLY the MIDDLE frame completely from scratch" worked where "fix the hand" did not.
- Frame 2: no ChatGPT call. `kimono_b/scripts/rotate_blade.py` cuts the blade + guard above the fist (hair excluded by colour), whitens the old blade (incl. faint AA rim / grey leftovers), rotates it around the grip (33° CCW) and pastes it back; then tiny leftover specks (< 150 px components) near the guard were whitened. Blade now near vertical, slightly back, as the magenta line.
- Review: `sprite_v3g/frames0123_v3f_vs_v3g.png` (art lead's frame-2 line drawn from the guard), `attack_v3f_vs_v3g.gif`. 1 ChatGPT call.

## 13. v3h (art lead on v3g: "đổ thêm người về phía trước, tăng tốc độ chém")
- attack_b re-edited (`sprite_v3h/gen/jobs_v3h_b.json`, refs master + `ref_f2.png` = cut frame 2) for a much deeper forward lean with the same blade directions; recovery attack_c re-made from it (`jobs_v3h_c.json`). 2 calls.
- Durations 83/67/133/33/33/133/133/133/133 = 881 ms (v3g 1183 ms). Edit only `durations.attack` in `character.json` and re-cut, no ChatGPT.
- Review: `sprite_v3h/contact_attack_v3g_vs_v3h.png`, `attack_v3g_vs_v3h.gif` (both on one real-time timeline), `attack.gif`.

## 14. v3i (art lead on v3h frame 4, magenta body line + arrow: "đẩy hông lên trước 1 chút. hông cứng quá"; note `source/attack_hip_notes.png`)
- attack_b edited with the note image as a reference (`sprite_v3i/gen/jobs_v3i_b.json`, prompt "push hips forward under the torso, weight shifting onto front leg, fluid line from back foot through hips to shoulders, not bent at the waist with hips left behind"), recovery attack_c re-made (`jobs_v3i_c.json`). 2 calls.
- Measured on frame 4 (sash centre vs mid-point of the feet): v3h +85 px in front, v3i +99 px — the hips moved forward only a little; the back-leg-to-shoulder line is smoother. Review: `sprite_v3i/contact_attack_v3h_vs_v3i.png` (body line drawn on frame 4), `attack_v3h_vs_v3i.gif`.

## 15. v3j (art lead on v3i: "chân trước giữ nguyên vị trí, kéo chân sau theo")
- attack_b edited: front foot planted in place, back foot dragged forward frame by frame (narrowing stance), hips over the front leg (`sprite_v3j/gen/jobs_v3j_b.json`); recovery attack_c re-made with the front foot kept (`jobs_v3j_c.json`). 2 calls.
- New cut option `anchor_front_foot: ["attack"]` (+ `foot_color`): those frames are placed by the rightmost sandal on the ground at the x of the front foot of the stand pose N, instead of the costume centre. Front-foot x over the 9 attack frames: v3i 268–305 px (slides), v3j 267–273 px (frames 3–5: 269.3–270.0).
- Review: `sprite_v3j/contact_attack_v3i_vs_v3j.png` (vertical magenta line at the front foot), `attack_v3i_vs_v3j.gif`.

## 16. v3k (art lead on v3j: "thân và mông tiến và đổ thêm về phía trước, vẫn giữ vị trí chân trước")
- v3j frames 4–5 squatted (body upright, short reach). attack_b edited from the v3j sheet with the v3i strike sheet as Image 3 for the lean only ("copy its torso lean and reach, but NOT its long back leg"; `sprite_v3k/gen/jobs_v3k_b.json`): hips high over the planted front foot, torso far forward, back leg trailing on its toes. Recovery re-made (`jobs_v3k_c.json`). 2 calls.
- Front foot x frames 3–5: 271.6 / 269.6 / 270.1 (≤ 2 px). Review: `sprite_v3k/contact_attack_v3i_v3j_v3k.png`, `attack_v3j_vs_v3k.gif`.

## 17. v3l (art lead on v3k: "từ frame 3 đến 5 đẩy hông lên gần bằng với chân trước")
- Script warp of the upper body was not tried: the legs, hakama and sash are one drawing, a warp would tear the cel lines. 1 ChatGPT edit (`sprite_v3l/gen/jobs_v3l_b.json`: "move the hips forward until they are almost directly above the planted front foot … hips stay high … front foot does not move") + recovery (`jobs_v3l_c.json`). 2 calls.
- `scripts/hip_measure.py`: front foot = rightmost sandal on the ground; hip centre = middle of the body pixels in a band just below the white sash (blade excluded). Front foot − hip (px, 512 frame): v3k f3 43 / f4 47 / f5 12 → v3l f3 23 / f4 24 / f5 −11 (f5 hip over / just past the foot; the low sword arm can bias that frame). Front foot x v3l f3–5: 271.8 / 271.2 / 273.7.
- Review: `sprite_v3l/contact_attack_v3k_vs_v3l.png` (magenta line = front foot, cyan dot = hip centre), `attack_v3k_vs_v3l.gif`.

## 18. v3m (art lead on v3l frame 4, magenta stick figure + arrow down-forward at the hips: "hạ thấp hông, đừng chỉ gập người"; note `source/attack_lunge_notes.png`)
- attack_b edited with the note as Image 3 (`sprite_v3m/gen/jobs_v3m_b.json`: "deep forward lunge: front knee strongly bent with thigh nearly parallel to the ground, hips LOW and forward over the front foot, back leg extended straight behind, torso leaning forward in one line with the back leg, not just bending at the waist, not squatting on both knees, front foot stays in place") + recovery (`jobs_v3m_c.json`). 2 calls.
- Hip height above the ground (px, 512 frame) f3 / f4 / f5: v3l 90 / 88 / 86 → v3m 67 / 65 / 64. Front foot − hip: v3m 41 / 47 / 18 (a low lunge puts the hips just behind the front foot). Front foot x f3–5: 274.8 / 274.3 / 274.8.
- Review: `sprite_v3m/contact_attack_v3l_vs_v3m.png` (front-foot line, hip dot, hip height), `attack_v3l_vs_v3m.gif`.

## 19. v3n (art lead: "dáng ok rồi, đoạn chém nhanh hơn là được"; v3m pose locked, no ChatGPT)
- Timing only (repacked the v3m attack sheet + JSON): A = 83/67/83/33/33/100/133/133/133 (798 ms, strike after the wind-up 166 ms); B = frame 3 dropped, 83/67/83/33/100/133/133/133 (765 ms, strike 133 ms). v3m 881 ms (strike 199 ms).
- Note for Unity: `SpriteSheetAnimator.Tick` advances by the real dt and loops over frame durations, so a 33 ms frame at 60 fps shows for ~2 ticks; at 30 fps it can be skipped entirely (one tick = 33 ms) — fine for the arc frame, never put a key pose at 33 ms.
- Review: `sprite_v3n_A/attack_v3m_vs_v3nA_vs_v3nB.gif` (three in sync).

## 20. v3o sketch (art lead: "chọn B nhưng đổi kiểu chém thành chém chéo"; v3n-B timing kept)
- Cheap direction sketch, no ChatGPT: `scripts/rotate_blade_rgba.py` rotates the blade + guard of a finished 512 RGBA frame around the grip (transparent background, nothing to patch). Frame 2 (wind-up) +35° (blade up-back ~45° over the shoulder), frame 3 (mid-arc) −40° (blade down-forward). Frame 4 unchanged. Blade tips f2 / f3 / f4: (62, 91) / (475, 428) / (459, 463), close to one diagonal line.
- Review: `sprite_v3o/contact_attack_diag_sketch.png` (diagonal through the tips), `attack_v3nB_vs_v3o_sketch.gif`. Waiting for the direction to be approved before a clean ChatGPT pass (arm / shoulders must turn with the diagonal).

## 21. v3p (art lead approved the v3o direction: "Duyệt, vẽ sạch")
- 2 ChatGPT edits in one batch (`sprite_v3p/gen/jobs_v3p.json`, refs master + `ref_diag_sketch.png` = the 3 sketched frames on white): attack_a frame 3 = wind-up with the sabre tilted back ~45° over the shoulder; attack_b frames 2–3 = middle of the diagonal (steep, hand at chest) and end (low in front). Clip `["attack_a", "attack_b:1-2", "attack_c:1-3"]`, v3n-B timing 83/67/83/33/100/133/133/133 (765 ms).
- Blade tips f2 / f3 / f4: (62, 83) / (394, 438) / (464, 462): frame 3 sits ~40 px below the straight line f2→f4 (steeper, shorter blade in view). Front foot x f3 / f4: 274.7 / 273.9.
- Review: `sprite_v3p/contact_attack_v3o_vs_v3p.png`, `attack_v3o_vs_v3p.gif`.

## 22. Pack for another machine (art lead: "đóng pack anim và file hướng dẫn sử dụng rồi gửi cho tôi… làm xong thì ghép thử luôn ở máy này")
- Final set = `sprite_v3p/` (attack v3p diagonal + v3n-B timing, skill v3c, others v3). `kimono_b/pack/KimonoB_SpriteAnim.zip` (~5 MB): `Sprites/kb_*.png|json` + `kb_chain.json`, `Unity/Runtime|Editor|Tests`, `Unity/SlotFiveGame.cs.patch`, `Preview/*.gif` + contact, `HUONG_DAN.md` (steps for Slot Five and for other projects).
- Tried on this machine from the unzipped pack, following the guide: sprites copied to `Assets/SlotFive/Art/Characters/KimonoB/`, code identical, patch already applied; batch import "8 clips" (frame 512, origin 236,476, stand 306); EditMode 155/155; PlayMode capture passed → `kimono_b/ingame/ingame_pack_trial.gif`, `ingame_pack_strip.png`.
