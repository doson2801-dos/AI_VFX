import json
DET = ("messy red hair with the small ponytail and its gold hair tie; amber eyes; black kimono with the red flame crest on the sleeve; "
       "white inner collar; white sash with its knot and hanging ends; brown leather wrist guards with gold studs; black hakama; "
       "white tabi socks and straw sandals; NO charm or tassel on the sash")
SWORD = ("The sabre is exactly the one in Image 1: round gold pommel, dark leather-wrapped hilt, ONE square gold guard with its spiral "
         "pattern, long broad steel blade with a thick black outline, a bright cutting-edge bevel and a darker spine line, curved edge "
         "facing down, the same length as in Image 1. It stays in the SAME hand as in Image 1 (the arm with the red flame crest on the "
         "sleeve, on the LEFT of the picture), never switching hands. While running he carries it low at his side: the fist near the "
         "back hip, the blade pointing FORWARD (toward the right of the picture) and nearly LEVEL with the ground, only slightly "
         "tilted down, the tip at knee height in front of him, NEVER pointing down at the ground and never touching the ground. "
         "The sabre arm swings only a little; the other arm (no crest) pumps freely, bent at the elbow, fist closed, swinging "
         "opposite to the legs.")
BODY = ("Running posture: torso upright and leaning only slightly forward (about 10 degrees), head and chest a little in front of the "
        "hips, hips HIGH, back straight, NOT crouching, NOT hunched, NOT bent at the waist, NOT gliding, NOT leaning back. "
        "Clear knee lift and long stride. Hair, ponytail, sash ends and kimono sleeves bounce with each step (they lift when "
        "the body drops, flow back behind him).")
HEAD = ("Image 1 is the master design of this character. Draw a 2D game animation sprite sheet of EXACTLY this character: the same "
        "character, same art style, same colours, same proportions and head size, same line weight and cel shading, and do not add "
        "or remove any detail. Details that must stay in every frame: " + DET + ". " + SWORD + " He faces RIGHT in the same 3/4 view as "
        "Image 1. ")
LAY = ("Full body in every frame, nothing cut off. Layout: 4 frames side by side in ONE row, every cell the same width with wide "
       "empty margins between them, the character as LARGE as possible and the same size in every frame, all frames standing on "
       "the same thin grey ground line, plain pure white background, no grid lines, no numbers, no text, no shadows, no motion "
       "lines. Do NOT add any effects: no dust, no rocks, no debris, no sparks, no speed lines. ")
P = {}
P["run_a"] = HEAD + BODY + " " + LAY + (
    "This is the FIRST HALF of a smooth looping run cycle (the second half repeats it on the other leg). Frames left to right: "
    "1 CONTACT: the right (near) leg reaches forward, its heel just touching the ground in front, the left leg extended behind "
    "pushing off, the free arm swung back; "
    "2 DOWN: the right foot planted under the body, knee bent to absorb, body at its LOWEST, left leg folding behind, hair and sash "
    "ends lifted up; "
    "3 PASSING: standing on the straight right leg, the left knee swinging forward past it, foot tucked under, body rising; "
    "4 UP: pushing off the right toes, body at its HIGHEST, the left knee lifted high in front, right leg extended behind, "
    "the free arm swung forward.")
P["run_b"] = HEAD + "Image 2 is the first half of his run cycle: match its size, sabre angle, posture and style exactly. " + BODY + " " + LAY + (
    "This is the SECOND HALF of the looping run cycle: the same 4 phases as Image 2 but on the OTHER leg. Frames left to right: "
    "1 CONTACT: the left (far) leg reaches forward, its heel just touching the ground in front, the right leg extended behind "
    "pushing off, the free arm swung forward; "
    "2 DOWN: the left foot planted under the body, knee bent, body at its LOWEST, right leg folding behind, hair and sash ends lifted; "
    "3 PASSING: standing on the straight left leg, the right knee swinging forward past it, body rising; "
    "4 UP: pushing off the left toes, body at its HIGHEST, the right knee lifted high in front, left leg extended behind, "
    "the free arm swung back.")
json.dump(P, open("prompts_v4.json", "w"), indent=1)
SW2 = ("The sabre is exactly the one in Image 1: round gold pommel, dark leather-wrapped hilt, ONE square gold guard with its spiral "
       "pattern, long broad steel blade with a thick black outline, a bright cutting-edge bevel and a darker spine line, curved edge "
       "facing down, the same length as in Image 1. It stays in the SAME hand in every frame (the arm with the red flame crest on the "
       "sleeve, on the LEFT of the picture), never switching hands, the fist always low near the back hip, and the blade ALWAYS "
       "points FORWARD (toward the right of the picture), never backward.")
HEAD2 = ("Image 1 is the master design of this character and his standing pose. Image 2 is his run cycle. Draw a 2D game animation "
         "sprite sheet of EXACTLY this character: the same character, same art style, same colours, same proportions and head size "
         "as Images 1 and 2, same line weight and cel shading, do not add or remove any detail. Details that must stay in every frame: "
         + DET + ". " + SW2 + " He faces RIGHT in the same 3/4 view. Posture: hips HIGH, back straight, NOT crouching, NOT hunched. ")
P["start"] = HEAD2 + LAY + (
    "Starting to run, frames left to right: 1 EXACTLY the standing pose of Image 1 (relaxed stand, the sabre held low at the hip "
    "pointing diagonally down and forward, tip near the front sandal); 2 anticipation: body leaning a little forward, weight on the "
    "front foot, knees slightly bent, the sabre tip rising up off the ground, the free arm starting to swing back; 3 first push-off "
    "step: the back foot pushing off, the other knee driving forward, torso leaning forward about 10 degrees, the sabre now almost "
    "level pointing forward; 4 EXACTLY the first frame of Image 2 (running stride, the sabre level, pointing forward at knee height).")
P["stop"] = HEAD2 + LAY + (
    "Stopping from a run, frames left to right: 1 EXACTLY the first frame of Image 2 (running stride, the sabre level, pointing "
    "forward at knee height); 2 braking: the front foot planted flat ahead, torso straightening up and leaning very slightly back, "
    "knees bent, hair and sash ends swinging forward, the sabre still nearly level; 3 settling: feet coming together, body rising, "
    "the sabre lowering, tip going down toward the front sandal; 4 EXACTLY the standing pose of Image 1 (relaxed stand, the sabre "
    "held low at the hip pointing diagonally down and forward, tip near the front sandal).")
json.dump(P, open("prompts_v4.json", "w"), indent=1)
