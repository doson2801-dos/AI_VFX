"""char-sprite: write the ChatGPT batch manifest for the sprite sheets of one character.

usage: python3 make_jobs.py <prompts.json> <gen_dir>
prompts.json (see ../assets/prompts.example.json):
  master      file name of the approved demo inside gen_dir (sent as Image 1 with EVERY call)
  details     list of details that must stay in every frame (costume, marks, hair tie, "NO charm" ...)
  weapon      one sentence: the weapon as in the demo, its hand, and where it must point
  facing      "RIGHT" or "LEFT"
  stand       wording of the demo stand pose (used as "EXACTLY the pose of Image 1 (...)" in first / last frames)
  parts       part name -> [frame count (<= 4), frame list text]; use {N} in the text for the demo stand pose
Writes <gen_dir>/jobs_sheets.json and grid.json (part -> frames). Run the manifest with
  python -I tools/gpt_image.py batch --manifest <gen_dir>/jobs_sheets.json --concurrency 4
"""
import json
import sys
from pathlib import Path

TEMPLATE = (
    "Image 1 is the master design of this character. Draw a 2D game animation sprite sheet of EXACTLY this character: the same "
    "character, same art style, same colours, same proportions and head size, same line weight and cel shading, and do not add "
    "or remove any detail. Details that must stay in every frame: {details}. {weapon} He faces {facing} in the same 3/4 view as "
    "Image 1. Full body in every frame, nothing cut off. Layout: {n} frames side by side in ONE row, every cell the same width "
    "with wide empty margins between them, the character as LARGE as possible and the same size in every frame, all frames "
    "standing on the same thin grey ground line, plain pure white background, no grid lines, no numbers, no text, no shadows, "
    "no motion lines, no effects. Frames left to right: {frames}")


def main():
    cfg = json.load(open(sys.argv[1])); gen = Path(sys.argv[2])
    N = f"EXACTLY the pose of Image 1 ({cfg['stand']})"
    jobs, grid = [], {}
    for part, (n, frames) in cfg["parts"].items():
        assert n <= 4, f"{part}: at most 4 frames per image (else the character gets too small)"
        prompt = TEMPLATE.format(details="; ".join(cfg["details"]), weapon=cfg["weapon"], facing=cfg["facing"], n=n,
                                 frames=frames.replace("{N}", N))
        jobs.append({"id": part, "mode": "generate", "references": [cfg["master"]], "prompt": prompt, "out": f"sheet_{part}.png"})
        grid[part] = n
    json.dump({"version": 1, "jobs": jobs}, open(gen / "jobs_sheets.json", "w"), indent=1)
    json.dump(grid, open(gen / "grid.json", "w"), indent=1)
    print(len(jobs), "jobs ->", gen / "jobs_sheets.json")


if __name__ == "__main__":
    main()
