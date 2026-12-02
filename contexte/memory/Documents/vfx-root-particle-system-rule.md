---
name: vfx-root-particle-system-rule
description: Art-lead rule for every VFX prefab - the root must also be an (empty) ParticleSystem, Scaling Mode Hierarchy, no scale on transforms
metadata:
  type: feedback
---

Every VFX prefab I build must have a **ParticleSystem on the root** (art lead 2026-11-04 / 2026-11-19; written in ~/Documents/AI_Anim/.claude/skills/vfx-shader/SKILL.md "Mặc định của art lead" and Docs/VFX/Reward_Chest/Plan.md). If the root is only a container: empty system (emission off, renderer off, duration ~3.5, no loop), all ParticleSystems Scaling Mode = Hierarchy, no scale on any transform.

**Why:** user pointed it out ("không nhớ luật prefab mẹ phải có particle system trống à") after I built VFX_UI_NoelGiftOpen with only a Transform + UIParticle on the root; the rule lives in the AI_Anim repo docs, not in my rpg-game notes, so I missed it.
**How to apply:** before finishing any VFX prefab, check the root has a ParticleSystem (UIParticle root too: add the empty system, keep it out of the layer list). Skim ~/Documents/AI_Anim/.claude/skills/vfx-shader/SKILL.md defaults first. Related: [[ai-anim-vfx-knowledge]], [[noel-giftbox-open-vfx]].

Saved (2026-12-02, user request) in the vfx-shader skill of the AI_VFX repo: `~/Documents/AI_VFX/.claude/skills/vfx-shader/SKILL.md` section 6 (not as a global CLAUDE.md / global skill - the user rejected that and I deleted them).
