---
name: rpg-game-vfx-asset-locations
description: "Default folders for new VFX assets in the rpg-game Unity project (textures, materials, prefabs) and demo scene"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 0b2a48b6-8f97-4206-8d17-9016caec848b
  modified: 2026-11-19T08:59:05.247Z
---

For the rpg-game project (`/home/duonghh/Documents/GitHub/rpg-game`), put new VFX assets in these folders by default:
- Textures -> `Assets/RPG_VFX/Duong/Texture`
- Materials -> `Assets/RPG_VFX/Duong/Material`
- Prefabs -> `Assets/RPG_VFX/Duong/PrefabRPG2`
- Runtime scripts -> `Assets/RPG_VFX/Duong/Script` (asmdef `RPGVFX.Runtime`)
- UI VFX demo scene -> `Assets/RPG_VFX/RPG_UI.unity`; world VFX demo scene `Assets/RPG_VFX/RPG.unity` (placed in the row at z=7.36, y=0.131, x stepping by 3 from -21.99).

**Why:** the user asked to move the Revive Halo VFX there and "save as default for this project"; the other VFX of the project live in these folders.

**How to apply:** when creating or importing any VFX for rpg-game, write textures/materials/prefabs to the folders above (move with their `.meta` so GUIDs stay valid) instead of making a new per-effect folder.

Environment notes: the open Unity editor (6000.3.25f1, Linux) cannot compile editor scripts because `Assets/_Game/Tools/Editor/IOSBuildToolWindow.cs` needs the iOS module. To verify VFX, build a minimal URP sandbox project in /tmp and render frames in batchmode (see [[revive-halo-vfx]]).
