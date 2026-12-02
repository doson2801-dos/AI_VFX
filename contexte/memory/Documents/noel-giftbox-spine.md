---
name: noel-giftbox-spine
description: "Noel gift-box VFX work - the box the user means is the Spine SkeletonGraphic BoxNoel (not the 3D XmasGiftBox), its animations and Timeline limits"
metadata:
  node_type: memory
  type: project
  originSessionId: 523a2675-3a55-4be8-bea1-81455cc8a38d
  modified: 2026-12-02T04:05:01.798Z
---

The user's "hộp quà Noel" in scene `RPG_UI` is `Canvas_UI/BoxNoel`: prefab `Assets/_Game/Animation/Hero_RPG2/2D_Anim/prefab/BoxNoel.prefab`, a **Spine 4.2.43 SkeletonGraphic** (data `.../2D_Anim/Noel/BoxNoel_SkeletonData.asset`, 30 fps, slots body_in / body_front / lid, bones root/body/lid/bow_L/bow_R). It is NOT the 3D mesh `XmasGiftBox.prefab` (`_Game/V/BaseSystem/BaseSystem`, used by NoelGiftBox.cs on the map) - I wrongly worked on that one first and had to undo everything.
Animations: `static` (1.0s, closed) and `open` (1.983s): body shakes 0-0.67s, lid flies out 0.67-1.0s and its slot alpha goes to 0 at t>=1.0 (lid hidden = "opened"). The scene instance has startingAnimation='open', loop=true; freeze=true freezes at track time 0 = the CLOSED pose. The project has no Spine Timeline tracks (no SpineAnimationStateTrack), so Timeline cannot drive it directly.

**Why:** user wants a Noel gift-box opening VFX and needs the box shown in its opened state (freeze) and/or opened via Timeline.
**How to apply:** always confirm which file/object the user means (they correct quickly: "sai file rồi"); read the scene object via unity-mcp (find_gameobjects + execute_code, codedom = C# 6, no local functions with generic types, `UnityEngine.Object` must be fully qualified; `AssetDatabase.DeleteAsset` is blocked in execute_code - use manage_asset delete). Do not modify the user's open (dirty) scene without asking. Related: [[vfx-version-archive-rule]].
