"""Approved map 1 concept art -> in-game monster portraits (2026-12-04, art lead "ghép những art quái còn thiếu vào").
Each approved concept (Docs/UI/monsters-map01/forest_v2/, versions chosen in Docs/SlotFive/brief_forest_slot.md 4) is
cropped to its alpha box and scaled so the long side is 512, like the existing T_SF_Mon_*.png. Writes
Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_<id>.png; Thần Lộc Sương v4 replaces T_SF_Mon_Boss_MistStag.png
(old one kept in Docs/UI/monsters-map01/backup/).
    python3 -I tools/slotfive_ui/monster_portraits.py"""
from pathlib import Path
import shutil
from PIL import Image
ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'Docs/UI/monsters-map01/forest_v2'
OUT = ROOT / 'Assets/SlotFive/Art/Monsters/Map01'
APPROVED = {   # monster id -> approved file in forest_v2
    'n03_tho_bong_suong': 'n03_tho_bong_suong_v2', 'n04_oc_sen_den': 'n04_oc_sen_den_v2',
    'n05_chuot_hat_de': 'n05_chuot_hat_de_v2', 'n06_ech_la_sen': 'n06_ech_la_sen_v2',
    'n07_buom_phan_tim': 'n07_buom_phan_tim_v2', 'n08_sau_ken_ngu': 'n08_sau_ken_ngu_v2',
    'n11_cu_mat_ngoc': 'n11_cu_mat_ngoc', 'n12_nhim_gai_reu': 'n12_nhim_gai_reu', 'n13_doi_suong': 'n13_doi_suong',
    'n14_ran_day_leo': 'n14_ran_day_leo', 'n15_goc_cay_biet_di': 'n15_goc_cay_biet_di', 'n16_cao_lua_ma': 'n16_cao_lua_ma',
    'n18_nhen_to_bac': 'n18_nhen_to_bac', 'n19_qua_bong': 'n19_qua_bong', 'n20_bo_canh_cung_da': 'n20_bo_canh_cung_da',
    'n21_hoa_an_thit': 'n21_hoa_an_thit', 'n22_hon_den_long': 'n22_hon_den_long', 'n23_lon_rung_reu': 'n23_lon_rung_reu',
    'n24_ma_suong_ao_choang': 'n24_ma_suong_ao_choang',
    'e25_soi_dau_dan_suong': 'e25_soi_dau_dan_suong_v4', 'e26_ba_nam_co_thu': 'e26_ba_nam_co_thu_v3',
    'e27_ung_gio_bac': 'e27_ung_gio_bac_v4',
    'b29_gau_co_thu': 'b29_gau_co_thu_v4', 'b30_nhen_chua_to_suong': 'b30_nhen_chua_to_suong_v2',
    'y31_hac_moc_yeu_vuong': 'y31_hac_moc_yeu_vuong',
    'Boss_MistStag': 'b28_than_loc_suong_v4',
}
def portrait(src):
    im = Image.open(src).convert('RGBA')
    a = im.getchannel('A').point(lambda v: 255 if v > 8 else 0)
    im = im.crop(a.getbbox())
    k = 512 / max(im.size)
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
bk = ROOT / 'Docs/UI/monsters-map01/backup'; bk.mkdir(parents=True, exist_ok=True)
old = OUT / 'T_SF_Mon_Boss_MistStag.png'
if old.exists() and not (bk / old.name).exists(): shutil.copy2(old, bk / old.name)
for mid, f in APPROVED.items():
    p = portrait(SRC / f'{f}.png'); p.save(OUT / f'T_SF_Mon_{mid}.png'); print(mid, p.size)
