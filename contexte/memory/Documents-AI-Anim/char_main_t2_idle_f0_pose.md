---
name: char_main_t2_idle_f0_pose
description: "Frame-0 pose of the char_main_t2 idle scene (user-edited) that the attack scene's first frame must match; saved as JSON"
metadata:
  node_type: memory
  type: project
  originSessionId: 7410c371-46be-46b8-976b-bd14b62da256
  modified: 2026-11-26T08:47:25.211Z
---

The user's idle scene (char_main_t2_fight_idle, 72 frames) now has a hand-edited frame-0 pose: right fist moved (IKWrist_R t = 36.4, -15.4, 21.8), left wrist turned (IKWrist_L euler 166.1, -44.9, 153.9, from the f32 edit). Full control values (all 69 CTL_) and key world positions are saved in `work/char_main_t2/rig/idle_pose_f0.json` (copy in /tmp/idle_pose_f0.json).

**Why:** the user said (2026-11-26) "remember that pose, I will switch to the attack scene so you fix its first frame". The attack scene (char_main_t2_straight_punch, 48 frames) must start (frame 0) and end (frame 48) on this same pose so it blends with the idle.

**Status (2026-11-26):** DONE in the attack scene (v22): frames 0 and 48 now equal this pose, user's hand-keyed poses at frames 8 and 15 untouched. Re-apply only if the idle frame-0 pose changes again.

**How to apply:** when the user switches to the attack scene, load that JSON, compare with the attack scene's frame 0, and shift the changed channels at every key by the same delta (IK wrist rotations: apply the world-rotation difference, not the euler difference). Details of the attack build are in `work/char_main_t2/rig/punch_t2_v5.py`; the user's hand-keyed poses at frames 8 and 14 are in `punch_user_poses_f8_f14.json`.
