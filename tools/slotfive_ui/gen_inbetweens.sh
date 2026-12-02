#!/usr/bin/env bash
# Generate Kimono B in-between frames through ChatGPT (tools/gpt_image.py), one image per call.
# Usage (from project root): bash tools/slotfive_ui/gen_inbetweens.sh <id> [<id>...]   ids: att_0_1 att_2_3 att_4_5 sk_1_2 sk_3_4 sk_4_5 sk_6_7
cd "$(dirname "$0")/../.."
PY=C:/Users/PC/AppData/Local/Programs/Python/Python312/python.exe
F=Docs/UI/kimono-b-inbetween/frames
G=Docs/UI/kimono-b-inbetween/generated
BASE_IB="Hand-drawn in-between animation frame for a 2D game sprite sheet. Draw the exact same character as the two reference images, which are the animation frames just before and just after this one: chibi young swordsman with spiky messy red hair and a small braid, golden eyes, black short-sleeve kimono top with a small red crest on the sleeve, white sash belt tied in a bow at the hip, black baggy hakama pants, white socks and straw sandals, dark brown wrist wraps, one curved single-edged sabre with a square gold guard and a brown wrapped hilt. Keep the identical design, proportions, colours, clean line art, cel shading and lighting of the references. Same camera: side view, facing right, full body, whole sword visible, nothing cropped. Pose exactly halfway between the two reference frames:"
TAIL="Transparent background, single character only, no text, no ground shadow, no motion lines, no slash effect."
declare -A P R
P[att_2_3]="the diagonal downward slash halfway through. He steps forward into the lunge: front knee bending, back leg sliding back, torso leaning forward and lower than standing. Both hands grip the hilt in front of his head at shoulder height, the sword swinging down from overhead, blade pointing forward and up at about 45 degrees ahead of him."
R[att_2_3]="attack_f2 attack_f3"
P[att_4_5]="recovering from the deep low lunge. He is rising halfway, the back leg drawing in, both knees bent, torso tilting back up, the sword held low in front of him with the blade pointing forward and down toward the ground."
R[att_4_5]="attack_f4 attack_f5"
P[sk_1_2]="the explosive take-off of a jump. Legs pushing off the ground, the back foot still touching the ground on its toes, the front knee driving up, body rising and stretching up and forward. Both hands bring the sword up from low behind him to shoulder height behind his head, blade pointing back and slightly up."
R[sk_1_2]="skill_f1 skill_f2"
P[sk_3_4]="mid-air at the top of the jump, starting the overhead downward chop. Legs tucked under him, body beginning to tilt forward. Both hands hold the hilt high above his head and the blade points straight up, vertical, as it swings from behind his head over to the front."
R[sk_3_4]="skill_f3 skill_f4"
P[sk_4_5]="the end of the falling chop, just before landing. He drops down: front foot reaching for the ground, knees bending to absorb the landing, torso leaning forward. Arms swing down in front of his chest, the blade pointing forward and slightly up, about 20 degrees above horizontal."
R[sk_4_5]="skill_f4 skill_f5"
P[att_0_1]="the start of the wind-up. Still standing upright with both feet on the ground. His sword arm lifts the sabre from low at his side up in front of him: the hilt at shoulder height in front of his chest, the blade pointing straight up beside his head, the other hand a loose fist at his side."
R[att_0_1]="attack_f0 attack_f1"
P[sk_6_7]="halfway up out of the low landing lunge: clearly LOWER than the second reference and higher than the first. Feet wide apart, the back leg still stretched out behind him but starting to slide in, front knee deeply bent, torso leaning forward, head at about the height of the second reference's shoulders. The sword held forward at hip height, blade pointing forward, horizontal."
R[sk_6_7]="skill_f6 skill_f7"
P[sk_fix_4]="this is a corrected redraw of the third reference image (the old dive-slash frame): keep that body pose exactly (mid-air, falling forward toward the right, torso tilted forward, legs trailing below, both hands gripping the hilt above his forehead with arms reaching forward), but fix the sabre. The sabre points forward to the right and slightly up, about 30 degrees above horizontal, swinging down onto the target. Its curve must match the first and second reference images: the cutting edge faces DOWN toward the target, the back of the blade faces up, and the tip curves slightly UPWARD. Not the curve of the third reference."
R[sk_fix_4]="sk_3_4 sk_4_5 skill_f4"
P[run_1_2]="a running stride in between the two references: one leg passing under the body, the other foot pushing off, body leaning slightly forward, the sabre held low in the near hand trailing behind and down as in the references, the other arm swinging."
R[run_1_2]="run_f1 run_f2"
P[run_2_3]="a running stride in between the two references: the front leg reaching forward, the back leg pushing off and lifting, body leaning forward, the sabre held low in the near hand pointing forward and down as in the references, the other fist swinging."
R[run_2_3]="run_f2 run_f3"
P[run_3_4]="a running stride in between the two references: legs closing from the wide stride, the back leg swinging forward under the body, body leaning forward, the sabre held low in the near hand as in the references, the other fist swinging."
R[run_3_4]="run_f3 run_f4"
P[rs_0_1]="the first step of starting to run from standing: weight shifting forward, one knee starting to bend and lift, torso beginning to lean forward, the sabre still held low at his side pointing down and forward as in the references."
R[rs_0_1]="run_start_f0 run_start_f1"
P[rsp_0_1]="slowing down from a run to a stop: the back leg swinging forward to plant beside the front foot, knees bent, torso straightening from the forward lean, the sabre held low at his side pointing down and forward as in the references."
R[rsp_0_1]="run_stop_f0 run_stop_f1"
P[hit_0_1]="the very first instant of getting hit, much closer to the first reference than to the second: body still nearly upright, only tilted back by about 8 degrees, head jerking back a little, eyes squeezed shut, mouth tight, the free arm just starting to lift away from his side to about 30 degrees, feet planted where they are in the first reference, the sabre still hanging low at his side pointing down and forward exactly as in the first reference."
R[hit_0_1]="hit_f0 hit_f1"
P[hit_1_2]="recovering from the hit: still leaning back but less than the first reference, wincing, the free arm coming back down, feet planted, the sabre held low at his side as in the references."
R[hit_1_2]="hit_f1 hit_f2"
P[die_1_2]="collapsing after a fatal blow: knees buckling, body sinking down halfway between standing and kneeling, head drooping, eyes shut in pain, the sabre held low with its tip dropping toward the ground."
R[die_1_2]="die_f1 die_f2"
P[die_2_3]="falling over backward from a kneel: rising slightly from the kneel and tipping backward, body leaning back, one arm starting to swing out, eyes shut, the sabre held low and loose in his hand."
R[die_2_3]="die_f2 die_f3"
P[die_3_4]="falling flat on his back: body halfway between the falling pose and lying on the ground, tilted far back at about 45 degrees, feet lifting, head going down toward the ground on the left, arms loose, the sabre slipping from his hand, eyes shut."
R[die_3_4]="die_f3 die_f4"
# die, forward fall (2026-12-02 user: "sau khi quỳ xuống thì ngã úp mặt xuống"): new frames after the kneel (die f2)
BASE_DIE="Hand-drawn animation frame for a 2D game sprite sheet, part of a death animation. Draw the exact same character as the reference images: chibi young swordsman with spiky messy red hair and a small braid, black short-sleeve kimono top with a small red crest on the sleeve, white sash belt tied in a bow at the hip, black baggy hakama pants, white socks and straw sandals, dark brown wrist wraps, one curved single-edged sabre with a square gold guard and a brown wrapped hilt. Keep the identical design, proportions, colours, clean line art, cel shading and lighting of the references. Same camera: side view, he faces right, full body, whole sword visible, nothing cropped. The first reference is him kneeling, defeated, just before this. Pose:"
P[dief_1]="still kneeling on one knee with the other foot on the ground, he slumps and pitches FORWARD toward the right: upper body leaning far forward over his knee, head dropping forward and down, eyes shut, arms hanging loose in front of him, the sabre still in his hand with its tip resting on the ground in front of him."
R[dief_1]="die_f2 die_f1"
P[dief_2]="toppling forward face-down toward the right: the whole body tipping over forward at about 45 degrees, knees sliding back, both arms reaching forward and down to catch the fall, the sabre slipping out of his open hand and falling to the ground in front of him, eyes shut."
R[dief_2]="die_f2 dief_1"
P[dief_3]="has just slammed onto the ground lying face-down (prone), stretched out horizontally toward the right: head on the right, face down against the ground, chest on the ground, legs stretched out straight behind him to the left, arms out in front beside the head, the sabre lying flat on the ground in front of his hand. A small bounce: shoulders, hair and feet lifted slightly off the ground. Side view."
R[dief_3]="die_f2 dief_2"
P[dief_4]="lying completely still face-down (prone) on the ground, stretched out horizontally: head on the right resting face-down on the ground, red hair spread, body flat on the ground, legs straight behind him to the left with the soles of the sandals facing up, arms limp in front, the sabre lying flat on the ground just in front of his hand. Motionless, side view."
R[dief_4]="die_f2 dief_3"
# idle (2026-12-02 user: "anim idle cần mượt hơn"): one in-between per gap incl. f3 -> f4 (f4 == f0, the loop seam).
# Idle barely moves (breathing, hair / sleeve sway): the new frame is almost a copy of the two references.
BASE_IDLE="Hand-drawn in-between animation frame for a 2D game sprite sheet, part of a calm standing IDLE loop (breathing). Draw the exact same character as the two reference images, which are the idle frames just before and just after this one: chibi young swordsman with spiky messy red hair and a small braid tied with a gold ring, golden eyes, confident smile, black short-sleeve kimono top with a small red flame crest on the sleeve, white sash belt tied in a bow at the front, black baggy pleated hakama pants, white socks and straw sandals, dark brown wrist wraps, one large curved single-edged sabre with a square gold guard and a brown wrapped hilt held low in his right hand, the blade pointing down and forward with its tip near the ground at the right. Keep the identical design, proportions, size, colours, clean line art, cel shading and lighting of the references. Same camera: side three-quarter view, facing right, full body, whole sword visible, nothing cropped. The two references are almost identical: the motion between them is tiny. Draw the pose EXACTLY HALFWAY between them, nearly standing still: the feet and sandals planted in exactly the same place and shape as in both references (they must not move), legs and hakama unchanged, the sabre in the same place, only"
P[idle_0_1]="the head, shoulders and chest sinking very slightly (about half as much as in the second reference) as he breathes out, head tilting down a tiny bit, the hair tips and braid swaying gently down, sleeves settling."
R[idle_0_1]="idle_f0 idle_f1"
P[idle_1_2]="the head, shoulders and chest rising back very slightly from the lowest breathing-out point toward the upright pose of the second reference, head lifting a tiny bit, hair and braid swaying gently."
R[idle_1_2]="idle_f1 idle_f2"
P[idle_2_3]="the chest, shoulders and head lifting very slightly as he breathes in (about half as much as in the second reference), standing a little taller, hair tips and braid swaying gently up, sleeves lifting a little. The body does not lean or shift sideways: hips, white sash bow, chest and face stay exactly above the feet at the same horizontal position as in both references (v2: the first draw had the body shifted forward to the right)."
R[idle_2_3]="idle_f2 idle_f3"
P[idle_3_4]="the chest, shoulders and head settling back down very slightly from the breathed-in pose of the first reference toward the relaxed pose of the second reference, hair and braid swaying gently back. The body does not lean or shift sideways: hips, white sash bow, chest and face stay exactly above the feet at the same horizontal position as in both references (v3: earlier draws put the white sash bow too far right: the bow hangs at the same spot as in the references, just left of the front of the belly, the hakama front edge and the right arm at the same place)."
R[idle_3_4]="idle_f3 idle_f4"
for id in "$@"; do
  refs=(); for r in ${R[$id]}; do refs+=(--reference "$F/$r.png"); done
  out="$G/kb_${id}.png"; n=2; while [ -e "$out" ]; do out="$G/kb_${id}_v$n.png"; n=$((n+1)); done
  BASE="$BASE_IB"; [ "$id" = sk_fix_4 ] && BASE="${BASE_IB%%Pose exactly*}Pose:"; [ "${id#dief_}" != "$id" ] && BASE="$BASE_DIE"; [ "${id#idle_}" != "$id" ] && BASE="$BASE_IDLE"
  echo "=== $id -> $out"
  "$PY" -I tools/gpt_image.py generate --prompt "$BASE ${P[$id]} $TAIL" "${refs[@]}" --background transparent --out "$out"
done
