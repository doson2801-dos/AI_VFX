---
name: chest-vfx-request
description: Pending request (2026-12-04) - 3D chest VFX: idle glow loop + opening light-burst, using EVT_Noel_GiftBox.fbx as the chest mesh
metadata:
  type: project
---

User spec (table image): (1) "Phát sáng vàng bao quanh" = soft yellow glow around the chest, LOOP for the whole idle state, default yellow, colour and brightness adjustable per chest type. (2) "Loé sáng khi mở" = light flashing out as the lid pops, plays ONCE during the open animation.

**Why:** the project has no real 3D treasure-chest mesh; user picked `Assets/3D_Art/Event Noel/EVT_Noel_GiftBox.fbx` (gift box with lid) as the stand-in. User said no complex demo for now (just the chest + the two effects).

**How to apply:** build as 2 prefabs in `Duong/PrefabRPG2/` (e.g. VFX_Chest_IdleGlow, VFX_Chest_OpenFlash), empty PS on root, colour/intensity exposed via start colour so devs can tint per chest type. Needs Unity MCP (was ECONNREFUSED on 2026-12-04; not built yet). Follows [[vfx-prefab-root-and-timeline-rule]].

## Status 2026-12-04: BUILT (first version)
Builder `FrostBuilder.Chest.cs` (menu Tools/VFX/Rebuild Chest VFX, backup `backup_FrostBuilder.Chest.cs.txt`), prefabs VFX_Chest_IdleGlow + VFX_Chest_OpenFlash in Duong/PrefabRPG2, demo group LightningSkills_Batch7_Chest (chest 6 m to the right of the hero, per user).
Lessons: master shader with no texture = white fill, so a fresnel-only rim needs `_Color` = (0,0,0,0) (else the whole mesh turns gold); camera-facing flash low over ground needs ZTest Always (own material M_Chest_Flash). unity-mcp native tools were down; use `~/.claude/scripts/mcpcall.py <tool> '<json>'` over HTTP (set_active_instance first).

## Round 2 (2026-12-04)
User: idle glow must work for ANY chest (no mesh-based rim: removed), add rays turning round it; open flash gold, nicer texture, particles shooting UP.
Done: IdleGlow = Halo + Rays/RaysB (library glow_flare_003, counter-rotating 15/-18 deg/s, life 60 s so the 18-deg-periodic loop point is invisible) + GroundGlow + Motes (flare_010 stars). OpenFlash = Flash (flare_002 = Hovl Flare3.png) + Star (flare_010) + Core + Streaks/Stars/Dust via ConeUp + GroundFlash. New textures copied: Duong/Texture/Lightning/glow_flare_003.png, glow_flare_010.png.
Caveat: rays use ZTest Always (a camera-facing disc reaches below ground), so they also overlay the chest body (alpha kept low).

## Round 3 (2026-12-04)
User: open particles flew too high/lived too long; flash must be ONE layer (two stacked looked bad); idle glow smaller; more varied rays.
Done: open = single Flash (flare_002) only (Star + Core removed); Streaks speed 5-9 life .22-.36, Stars 2.5-5.5 / .35-.65, Dust 1-3 / .45-.85, gravity slightly down. Idle: Halo 3.2, GroundGlow 2.6, three different rotating ray discs: Rays (flare_003 sunburst 4.6 m, 15 deg/s), RaysStreaks (flare_009 = Hovl Flash3.png, 4.0 m, -22), RaysCross (flare_005 = Texture/Flare_SoftCross.png, 4.4 m, 9). All ZTest Always.

## Round 4 (2026-12-04)
User: open particles must burst out bigger, another star texture similar to the current, faster rhythm.
Done (OpenFlash only): Stars use library spark_star_008 (= Duong/Texture/Shared/FX_TX_Star_01.png, mat M_Chest_Star2), size 0.5-1.0, cone 42, life .3-.5; Streaks size .28-.5, cone 28, life .16-.28; Dust size .2-.38, cone 46, life .35-.65; Flash life .25, GroundFlash .3. Everything is gone by ~0.5 s. Idle motes still use flare_010.

## Round 5 (2026-12-04)
User: fewer stars/dust but faster, raise Limit Velocity over Lifetime so they burst out very fast then slow down quickly.
Done (OpenFlash Stars + Dust only, Streaks untouched): helper `Brake(p, dampen, keys)` = limitVelocityOverLifetime with a FALLING limit curve. Stars 16->8, speed 9-16, limit (0,16)(0.2,3)(1,0.4) dampen .35; Dust 26->12, speed 5-10, limit (0,10)(0.2,2)(1,0.3) dampen .3. Frames: out in ~0.08 s, nearly stopped by 0.22 s.

## Round 6 (2026-12-04)
User: slow stars/dust a little and lower the limit with it; add a glow right under the flash when opening.
Done: Stars speed 7-12, limit (0,12)(0.2,2.3)(1,0.3); Dust speed 4-7.5, limit (0,7.5)(0.2,1.5)(1,0.25) (about x0.75). New OpenFlash layer FlashGlow (M_Chest_Glow = T_Frost_Glow, ZTest Always, size 5 m, life .4, sortingFudge 10 = drawn behind the Flash, same centre). "Under" interpreted as drawn beneath/behind the flash, not lower in height.

## Round 7 (2026-12-04)
User: more stars, smaller overall size, fly farther, "giam muc gioi han velocity xuong de khong bi qua cham" (interpreted: WEAKER braking, i.e. higher limit floor + lower dampen, because it was too slow; if the user meant a lower number, ask).
Done: Stars 8->15, size .35-.7, speed 8-14, life .4-.7, limit (0,14)(0.2,5)(1,1.5) dampen .2; Dust size .14-.27, speed 4.5-8, life .4-.75, limit (0,8)(0.2,3)(1,0.8) dampen .2; Streaks size .2-.35. Stars now reach ~2 chest heights above at 0.4 s (maybe too high, previous complaint in round 3 was "too high").

## Round 8 (2026-12-04)
User: idle glow ring must be big and clear; drop the rays, add particles flying round; demo = idle a few seconds then open.
Done: IdleGlow = Halo 6.4 m + HaloRing (camera-facing gold ring, lib ring_thin_013, 4.6 m, ZTest Always, M_Chest_Ring) + GroundRing (5.2 m flat) + GroundGlow 4.4 + OrbitStars (flare_010, torus Ring() + Orbit() orbitalY 1.5) + OrbitDots (other way). Rays removed (deleted M_Chest_Rays*, M_Chest_Rim, glow_flare_003 copy). Demo: idle 0-4 s, open at 4.0 s (5.6 s total). Gift box has NO separate lid / no clips, so the "opening" is only the flash; each Timeline clip carries its own model copy (a Control clip hides its children when it ends -> model vanished otherwise).

## Round 9 (2026-12-04) - user: idle was WRONG, only wants simple light round the chest, not a sphere/ring shape
Rings removed (HaloRing, GroundRing, M_Chest_Ring deleted). Idle now = Halo (5.2 m soft gold) + HaloWarm (3.2 m) + GroundGlow 3.8 + a few orbiting sparkles/dots (6 + 8 per s, torus 1.3-1.4 m). LESSON: for this user "light round X" = plain soft glow; do not add ring outlines / shells. Deleting a material the prefab uses right before a rebuild gave a transient magenta quad (gone after the rebuild). The python `rep` assert aborts the whole write, check the output.

## Round 10 (2026-12-04)
Idle particles now drift gently UP (LocalVelocity y 0.5 stars / 0.4 dots) with Noise (0.35 f0.6 / 0.3 f0.7), no orbit; counts -20%: stars 4.8/s, dots 6.4/s. Orbit()/Ring() helpers remain (Orbit unused).

## Round 11: idle noise cut to 0.07 (stars) / 0.06 (dots), freq 0.4 - user wants VERY little noise.

## Video demo (2026-12-04)
'Quay video' = render the Timeline frame by frame in ONE execute_code call (Camera.Render to RT, PNG to /tmp, Evaluate per 1/30 s), then /opt/frolvy/ffmpeg/ffmpeg (libx264) -> ~/Documents/VFX_Demo_Videos/Chest_VFX_demo.mp4 (outside the project, so the EOD screenshot cleanup does not touch it). No system ffmpeg; Unity Recorder 5.1.7 is installed but needs Play mode. Camera pos (-13.2,3.6,12.6) look (-17.9,1.3,7.2). Sky renders grey in this path (clear flags), not the blue of manage_camera shots.
