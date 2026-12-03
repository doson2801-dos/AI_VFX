"""Gameplay background from the approved Home forest (art lead 2026-12-03: "background của gameplay cần gen lại theo
bg home"): the side-view forest Docs/UI/forest-slot/generated/forest_side_v1.png fills the arena at the top (scaled
so its walking path sits under the fighters' feet, y ~610 of 1920), then fades into the dark area behind the board
(bottom of the current T_SF_StageBg_Swap.png, tinted darker purple). Output 1080 x 1920:
Docs/UI/match3-settings/generated/bg_forest_battle_v1.png (not imported until the art lead approves).
    python3 -I tools/slotfive_ui/bg_forest_battle.py"""
from pathlib import Path
from PIL import Image
ROOT = Path(__file__).resolve().parents[2]
W, H = 1080, 1920
BAND = 780                                  # forest height; path centre lands at ~609
FADE = 140
forest = Image.open(ROOT / 'Docs/UI/forest-slot/generated/forest_side_v1.png').convert('RGB')
fw = round(forest.width * BAND / forest.height)
forest = forest.resize((fw, BAND), Image.LANCZOS).crop(((fw - W) // 2, 0, (fw - W) // 2 + W, BAND))
old = Image.open(ROOT / 'Assets/SlotFive/Art_Local/UISheet/T_SF_StageBg_Swap.png').convert('RGB')
out = old.copy()
out.paste(forest.crop((0, 0, W, BAND - FADE)), (0, 0))
for i in range(FADE):
    y = BAND - FADE + i; t = i / (FADE - 1)
    out.paste(Image.blend(forest.crop((0, y, W, y + 1)), old.crop((0, y, W, y + 1)), t), (0, y))
out.save(ROOT / 'Docs/UI/match3-settings/generated/bg_forest_battle_v1.png')
print(out.size)
