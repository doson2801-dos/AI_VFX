"""Add sample animations (idle, attack) to the hero Spine JSON so the joints can be checked in motion.

usage: python add_anims.py <in hero_x.json> <out hero_x_anim.json>
Keys are sampled every STEP seconds from smooth curves (linear between samples), values are relative to the
setup pose as Spine expects. Bone names come from build_parts.py (hip, torso, head, arm_upper_R ...).
Sign notes (character faces right): a positive rotation turns a bone counter-clockwise, so torso + leans back
(left) and torso - leans forward (toward the foe).
"""
import json
import math
import sys

STEP = 0.05


def r(v):
    return round(v, 3)


def sample(duration, fn):
    n = int(round(duration / STEP))
    return [(r(i * STEP), fn(i * STEP)) for i in range(n + 1)]


def rot(duration, fn):
    return [{"time": t, "value": r(v)} for t, v in sample(duration, fn)]


def move(duration, fn):
    return [{"time": t, "x": r(v[0]), "y": r(v[1])} for t, v in sample(duration, fn)]


def wave(period, amp, phase=0.0):
    return lambda t: amp * math.sin(2 * math.pi * (t / period) + phase)


def idle(bones):
    d = 1.2
    w = lambda amp, ph=0.0: wave(d, amp, ph)
    bob = lambda t: (0.0, -6.0 * (0.5 - 0.5 * math.cos(2 * math.pi * t / d)))   # breathe: down and back up
    knee = lambda amp: (lambda t: amp * (0.5 - 0.5 * math.cos(2 * math.pi * t / d)))
    a = {
        "hip": {"translate": move(d, bob)},
        "torso": {"rotate": rot(d, w(1.2))},
        "head": {"rotate": rot(d, w(-1.8, 0.6))},
        "hair_back": {"rotate": rot(d, w(3.0, 1.2))},
        "hair_front": {"rotate": rot(d, w(1.2, 1.0))},
        "arm_upper_L": {"rotate": rot(d, w(3.0, 0.8))},
        "arm_lower_L": {"rotate": rot(d, w(2.0, 1.4))},
        "arm_upper_R": {"rotate": rot(d, w(-2.0, 0.5))},
        "coat_front": {"rotate": rot(d, w(0.8, 1.5))},
        "coat_back": {"rotate": rot(d, w(-0.8, 1.5))},
        "gourd": {"rotate": rot(d, w(5.0, 1.8))},
        "leg_upper_L": {"rotate": rot(d, knee(2.0))},
        "leg_lower_L": {"rotate": rot(d, knee(-4.0))},
        "foot_L": {"rotate": rot(d, knee(2.0))},
        "leg_upper_R": {"rotate": rot(d, knee(2.0))},
        "leg_lower_R": {"rotate": rot(d, knee(-4.0))},
        "foot_R": {"rotate": rot(d, knee(2.0))},
    }
    return {k: v for k, v in a.items() if k in bones}


def keys(points):
    """Piecewise smooth (smoothstep) curve through (time, value) points."""
    def f(t):
        for (t0, v0), (t1, v1) in zip(points, points[1:]):
            if t0 <= t <= t1:
                u = (t - t0) / (t1 - t0) if t1 > t0 else 1.0
                u = u * u * (3 - 2 * u)
                return v0 + (v1 - v0) * u
        return points[-1][1]
    return f


def sword_keys(setup, torso_keys):
    """Rotate keys (relative to setup) of the sword arm for world-angle targets, computed from this skeleton's setup.

    World targets (degrees, 0 = toward the foe, 90 = up) for wind up / strike / hold, then back to setup (0).
    Hip is 90 in world; upper goes clockwise over the top, so its key is unwrapped to keep decreasing."""
    targets = [(150, 100, 150), (-20, -30, -35), (-30, -40, -45)]   # (upper, lower, katana)
    out = {"upper": [], "lower": [], "hand": []}
    prev = 0.0
    for (up, lo, kat), dt in zip(targets, torso_keys):
        torso_w = 90 + setup["torso"] + dt
        up_key = (up - torso_w) - setup["arm_upper_R"]
        while up_key > prev:          # keep turning clockwise
            up_key -= 360
        prev = up_key
        hand_w = kat - setup["katana"]
        out["upper"].append(up_key)
        out["lower"].append(((lo - up) - setup["arm_lower_R"] + 180) % 360 - 180)
        out["hand"].append(((hand_w - lo) - setup["hand_R"]) % 360)
    for key in out:
        out[key].append(0)
    return out


def attack(bones, setup):
    d = 0.9
    sword = sword_keys(setup, [10, -16, -14])
    # wind up 0-0.25, strike 0.25-0.38, hold to 0.55, recover to 0.9
    T = [0.0, 0.25, 0.38, 0.55, 0.9]
    k = lambda *v: keys(list(zip(T, v)))
    hipx, hipy = k(0, -15, 45, 40, 0), k(0, -8, -14, -12, 0)
    a = {
        "hip": {"translate": move(d, lambda t: (hipx(t), hipy(t)))},
        "torso": {"rotate": rot(d, k(0, 10, -16, -14, 0))},
        "head": {"rotate": rot(d, k(0, -4, 8, 6, 0))},
        "hair_back": {"rotate": rot(d, k(0, -6, 10, 4, 0))},
        # sword arm, from world angles measured on Spine Live (hero_m setup: torso 86.9, upper -118.9, lower 120.7,
        # hand 96.5, katana 11.2 = katana local -85.4 on the hand). Targets in world degrees:
        #   wind up  F8 : upper 150 (raised back), lower 100, katana 150 (blade back over the head)
        #   strike  F11 : upper -20, lower -30, katana -35 (arm out toward the foe, blade forward-down)
        #   hold    F16 : upper -30, lower -40, katana -45
        # key = (world - parent world) - setup local; upper goes clockwise over the top (-102 -> -246).
        "arm_upper_R": {"rotate": rot(d, k(0, *sword["upper"]))},
        "arm_lower_R": {"rotate": rot(d, k(0, *sword["lower"]))},
        "hand_R": {"rotate": rot(d, k(0, *sword["hand"]))},
        "arm_upper_L": {"rotate": rot(d, k(0, 15, -30, -25, 0))},
        "arm_lower_L": {"rotate": rot(d, k(0, 10, -15, -12, 0))},
        "coat_front": {"rotate": rot(d, k(0, 4, -8, -5, 0))},
        "coat_back": {"rotate": rot(d, k(0, 4, -10, -6, 0))},
        "gourd": {"rotate": rot(d, k(0, 10, -18, 8, 0))},
        # near leg steps toward the foe, far leg pushes back
        "leg_upper_R": {"rotate": rot(d, k(0, -6, 18, 16, 0))},
        "leg_lower_R": {"rotate": rot(d, k(0, 8, -14, -12, 0))},
        "leg_upper_L": {"rotate": rot(d, k(0, 4, -12, -10, 0))},
        "leg_lower_L": {"rotate": rot(d, k(0, -4, 10, 8, 0))},
    }
    return {k2: v for k2, v in a.items() if k2 in bones}


def main():
    src, dst = sys.argv[1:3]
    with open(src, encoding="utf-8") as f:
        data = json.load(f)
    bones = {b["name"] for b in data["bones"]}
    setup = {b["name"]: b.get("rotation", 0.0) for b in data["bones"]}
    data["skeleton"]["spine"] = "4.3.26"
    anims = data.get("animations") or {}
    anims.update({"idle": {"bones": idle(bones)}, "attack": {"bones": attack(bones, setup)}})
    data["animations"] = anims   # other animations in the file are kept
    with open(dst, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    print(dst, "animations:", list(data["animations"]))


if __name__ == "__main__":
    main()
