"""Home v2 art (2026-12-03, art lead: forest path into Rừng Sương, monster shown in the middle box).
1) Home background: Docs/UI/match3-settings/generated/home_path_bg_simple.png (ChatGPT, 1024 x 1536) cropped to 9:16 around
   its centre (path vanishing point stays at x 0.5, y 0.35) and scaled to 1080 x 1920
   → Assets/SlotFive/Art/UI/T_SF_HomePath.png.
3) Soft ellipse (white, blurred edge) for the monster's ground shadow and the mist over its feet, tinted in code
   → Assets/SlotFive/Art/UI/T_SF_SoftEllipse.png.
2) Monster portraits: Docs/UI/match3-settings/generated/<name>_simple.png (else monsters-map01/<name>.png) trimmed and fitted in 512 px
   → Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_<Name>.png.

    python3 -I tools/slotfive_ui/home_path.py [--out-root DIR]
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(sys.argv[sys.argv.index("--out-root") + 1]) if "--out-root" in sys.argv else ROOT / "Assets/SlotFive"
MONSTERS = {"mistcap": "MistCap", "wispfly": "WispFly", "mossshell": "MossShell", "thornwolf": "ThornWolf",
            "leafmantis": "LeafMantis", "boss_miststag": "Boss_MistStag"}

# home_path_bg_simple.png = ChatGPT edit with less detail (art lead: "giảm chi tiết chứ k phải làm mờ, để bớt rối hơn")
src = Image.open(ROOT / "Docs/UI/match3-settings/generated/home_path_bg_simple.png").convert("RGB")
w = round(src.height * 9 / 16)
x0 = (src.width - w) // 2
(OUT / "Art/UI").mkdir(parents=True, exist_ok=True)
src.crop((x0, 0, x0 + w, src.height)).resize((1080, 1920), Image.LANCZOS).save(OUT / "Art/UI/T_SF_HomePath.png")
print("T_SF_HomePath (1080, 1920)")

(OUT / "Art/Monsters/Map01").mkdir(parents=True, exist_ok=True)
for name, key in MONSTERS.items():
    # Simplified redraws (art lead 2026-12-03, style of the simplified Home background): <name>_simple.png,
    # Nấm Sương = mistcap_simple_v2.png (drips removed); falls back to the original concept art.
    gen = ROOT / "Docs/UI/match3-settings/generated"
    # Hero-style redraw (art lead 2026-12-03, approved): <simple>_hero.png.
    simple = gen / ("mistcap_simple_v2_hero.png" if name == "mistcap" else f"{name}_simple_hero.png")
    img = Image.open(simple if simple.exists() else ROOT / "Docs/UI/monsters-map01/generated" / f"{name}.png").convert("RGBA")
    a = img.split()[3].point(lambda v: 255 if v > 24 else 0)
    img = img.crop(a.getbbox())
    k = min(1.0, 512 / max(img.size))
    img = img.resize((round(img.width * k), round(img.height * k)), Image.LANCZOS)
    img.save(OUT / "Art/Monsters/Map01" / f"T_SF_Mon_{key}.png")
    print(f"T_SF_Mon_{key}", img.size)

e = Image.new("L", (256, 64), 0)
ImageDraw.Draw(e).ellipse((24, 10, 232, 54), fill=255)
e = e.filter(ImageFilter.GaussianBlur(9))
soft = Image.new("RGBA", e.size, (255, 255, 255, 0))
soft.putalpha(e)
soft.save(OUT / "Art/UI/T_SF_SoftEllipse.png")
print("T_SF_SoftEllipse", soft.size)
