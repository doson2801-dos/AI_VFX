---
name: ai-vfx-texture-library
description: "External VFX texture library at ~/Documents/AI_VFX/Assets/Library (categorised PNG/PSD), where it is and how to use it from rpg-game"
metadata:
  node_type: memory
  type: reference
  originSessionId: e9d38cb3-26e0-462a-bbdc-1305eace63cc
  modified: 2026-12-01T01:06:53.675Z
---

`/home/duonghh/Documents/AI_VFX/Assets/Library` (user, 2026-12-01) = texture library of another Unity project (AI_VFX / VFX_LIb), ~496 files, 163 MB. Categories: beam, glow (flare/halo/soft_*), ground (crack_*, indicator, scorch, splat), impact (flash_spiky, flipbook, radial_ring, shard), **lightning (arc_sheet x7, arc_single, bolt_sheet x13)**, mask, noise (97), ring (flipbook/ragged/soft/swirl/thin/Uv_mesh), rune, Slash, smoke, spark (dot_sheet/shard/star/streak), trail, water. Its own docs (`MAP.md`, `AGENTS.md`, `Docs/VFX/_Library/LIBRARY.md`, `tools/library_props.py --contact <group>/<role>` for contact sheets) describe how it is organised.

It is outside the rpg-game project, so Unity cannot reference it: pick textures by contact sheet, then COPY the chosen files into `Assets/RPG_VFX/Duong/Texture/<Set>/` (keep the source name in a comment in the builder) and set import settings there. Read-only: never edit the library. Complements the "search the whole RPG_VFX folder" rule in [[vfx-prefab-root-and-timeline-rule]]; used for [[lightning-hammer-vfx-batches]].
