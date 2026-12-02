---
name: noel-giftbox-open-vfx
description: "VFX_UI_NoelGiftOpen (pastel magic gift-box opening VFX for Spine BoxNoel) - how it is built, placed in RPG_UI, pitfalls"
metadata:
  node_type: memory
  type: project
  originSessionId: 523a2675-3a55-4be8-bea1-81455cc8a38d
  modified: 2026-12-02T04:25:54.965Z
---

Built 2026-12-02 from a user ref image (pastel "magic gift box": warm mouth glow, fan of soft light rays, 4-point sparkles, colourful bokeh, glitter). Prefab `Assets/RPG_VFX/Duong/PrefabRPG2/VFX_UI_NoelGiftOpen.prefab` (18 layers, Coffee UIParticle on root, Scale3D 100, authored in canvas px, unit = 100 px, root origin = box mouth). Builder: `VFX_New/UI_ChestOpen/Editor/UINoelGiftOpenBuilder.cs` (menu Tools/VFX/Rebuild UI Noel Gift Open; adds UIParticle by reflection; reuses Steady/Looping/Decel/Budget/ToUnits which were made `internal` in UIChestOpenLoopBuilder). New assets: T_UI_RayNeutral, T_UI_Bokeh, M_UI_RayNeutral, M_UI_Bokeh, M_UI_NoelGlow.
Scene RPG_UI (unsaved): `Canvas_UI/BoxNoel_NoLid_Demo` (sprite `Duong/Texture/BoxNoel_NoLid_Demo.png`, composite of atlas body_in+body_front) and the VFX instance at anchoredPosition (0,-158) right after it. Mouth = centre of the box opening. Canvas is ScreenSpace-Camera 1920x1080 with canvas scale ~0.0065.
Sandbox render of it: `halo_run.sh BuildNoel` / `RenderNoel` (env HALO_TIMES, HALO_ONLY, HALO_NOBOX) in ~/.cache/rpg-vfx-sandbox; contact sheet /tmp/sheetn.py.

**Why:** user asked for the Noel gift-box opening VFX after the no-lid demo image.
**How to apply:** DO NOT call B.MakeMaterial on the shared M_UI_Glow / M_UI_Star / M_UI_Streak - the user re-pointed M_UI_Glow to TX_VFX_Radials12 and MakeMaterial overwrites the texture (I did it once and had to `git checkout` the file). Use dedicated materials or B.Load. Additive pastel over a dark UI washes to white: big soft shapes need the deeper colours (DPink/DCyan...). Bursts start at Pop=0.06s because UIParticle drops time-0 bursts. Related: [[noel-giftbox-spine]], [[ui-chest-open-vfx]], [[vfx-version-archive-rule]].

**Update 2026-12-02 (optimise + fit the mouth + inside light):** opening outline measured on the demo sprite (`Opening` polygon in the builder, ~300x46 px, middle line y~0, rel. to mouth (0,-158)); ray origins on that line (x=c*3.5, +-20 box), glows no wider than the opening, cones radius 130. New `BoxFill` layer (T_UI_NoelFill 256x64 + M_UI_NoelFill alpha-blended, drawn first): soft light shaped like the opening, orange-gold at the rim -> white centre, ramps over 32 px (user wanted soft "light from inside like the ref", a hard-edged white patch was rejected before it was shown). Optimisation: layers sorted by material (6 materials; all additive except the fill), maxParticles 368 -> 298, noise removed, ray tex 512, bokeh tex 128. Prior versions: `VFX_Versions~/noel_giftopen_v1` (first), `_v2` (optimised, before the fill). The scene instance of the prefab disappears from the unsaved RPG_UI scene after prefab rebuild/refresh: re-add it (Canvas_UI, after BoxNoel_NoLid_Demo, anchoredPosition (0,-158), scale 1).

**Update 2026-12-02 (later):** rays now = 5 bands x (stream `RayN` + burst `RayN_Open`, pre-aged life) for a CONSTANT ~11-12 live rays (measured with SandboxRender.CountNoel), widths 380-860 px with the chest-open wedge (hw 0.09+0.25t), life 2.3-4.5 s; particle tempo via FlySpeed/LifeK/RateK; light patch sits at the front rim. Prior versions up to `VFX_Versions~/noel_giftopen_v10`. The user saved RPG_UI at 13:43 WITH the demo box + the VFX instance (overrides: UIParticle zeroes root scale and disables renderers - normal, not a bug) and then opened scene RPG; the saved instance follows rebuilds of the prefab (all override fileIDs still exist), so do NOT re-instantiate it in whichever scene is open. Pitfall hit: a `//` comment placed mid-line swallowed the rest of the line in the builder (startSizeY never set -> invisible rays) - put comments at line end, and always render before building in the real project.
