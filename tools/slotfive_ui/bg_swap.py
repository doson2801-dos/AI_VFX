"""Background for the swapped layout (2026-12-03, arena on top, board at the bottom): the ChatGPT image
Docs/UI/match3-settings/generated/bg_layout_swap.png (1024 x 1536, 2:3) is scaled to 1080 wide and its dark bottom
(behind the board) is stretched down to 1920 (9:16), so nothing is squashed and the torches at the edges stay.
Output: Assets/SlotFive/Art_Local/UISheet/T_SF_StageBg_Swap.png.

    python3 -I tools/slotfive_ui/bg_swap.py [generated image name, default bg_layout_swap_v2.png]
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
import sys
name = sys.argv[1] if len(sys.argv) > 1 else "bg_layout_swap_v2.png"   # v2 = compact arena (art lead 2026-12-03)
src = Image.open(ROOT / "Docs/UI/match3-settings/generated" / name).convert("RGB")
W, H = 1080, 1920
top = src.resize((W, round(src.height * W / src.width)), Image.LANCZOS)   # 1080 x 1620
keep = 900                                     # rows kept as is (arena + start of the dark wall)
out = Image.new("RGB", (W, H))
out.paste(top.crop((0, 0, W, keep)), (0, 0))
out.paste(top.crop((0, keep, W, top.height)).resize((W, H - keep), Image.LANCZOS), (0, keep))
out.save(ROOT / "Assets/SlotFive/Art_Local/UISheet/T_SF_StageBg_Swap.png")
print(out.size)
