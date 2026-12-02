---
name: vfx-version-archive-rule
description: Standing rule - before changing/overwriting any rpg-game VFX prefab, save the previous version into the VFX_Versions~ archive so the user can revert alone
metadata:
  type: feedback
---

For rpg-game VFX work (chest open loop = "VFX1", pet summon = "VFX2"): **before every change that overwrites a VFX prefab (or its builder/texture), first save the current version into the archive folder** `/home/duonghh/Documents/GitHub/rpg-game/Assets/RPG_VFX/VFX_Versions~/` (folder name ends with `~` so Unity ignores it - no GUID clashes). Use `VFX_Versions~/save_version.sh <vfx1|vfx2> <short_name> "<mô tả tiếng Việt>"` (copies the current prefab as the next NN_*.prefab and appends to CHANGELOG.md). The user reverts with `VFX_Versions~/revert.sh <vfx1|vfx2> <NN>` (it first saves the current prefab into `_auto_backups_truoc_khi_revert/`).

**Why:** the user repeatedly asked to go back to a previous version ("quay lại bản trước", 3 times in a session) and I had only loose files in /tmp and ~/.cache; they asked for a dedicated folder and said "đây là luật cho sau này" (this is the rule from now on).

**How to apply:** (1) before overwriting a VFX prefab, call save_version.sh with a short description of what the version is; (2) also snapshot the user's own edits (check `cmp` against my last install first - the user edits prefabs in prefab mode and I must not lose those); (3) when the user says "quay lại bản trước" use revert.sh on the previous NN and tell them where the discarded version is; (4) tell the user the version number just archived. Old pet versions 01-09 are px-authored (no UIParticle) so revert.sh refuses them. See [[ui-chest-open-vfx]], [[ui-pet-summon-vfx]].
