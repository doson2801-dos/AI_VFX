using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>Home HUD v2 + background B (2026-12-04, Docs/UI/home-hud-art/notes.md): layout, imported art and the
    /// inline currency icons (MetaText.Sym / InlineIconText). Pure data, no scene.</summary>
    public class HomeHudTests
    {
        private const string Art = "Assets/SlotFive/Resources/SlotFive/Home/";

        [Test]
        public void Layout_HudFitsAboveTheMapTag()
        {
            var tagTop = SlotFiveLayout.ForestCardCompact.y + SlotFiveLayout.ForestCardTag.y;
            foreach (var r in new[] { SlotFiveLayout.HomeHudPlate, SlotFiveLayout.HomeHudBadge, SlotFiveLayout.HomeHudPortrait,
                         SlotFiveLayout.HomeWalletGold, SlotFiveLayout.HomeWalletDiamond, SlotFiveLayout.HomeIconGold, SlotFiveLayout.HomeIconDiamond })
            {
                Assert.LessOrEqual(r.yMax, tagTop, r.ToString());
                Assert.GreaterOrEqual(r.x, 0f, r.ToString());
                Assert.LessOrEqual(r.xMax, SlotFiveLayout.Width, r.ToString());
            }
            Assert.IsTrue(SlotFiveLayout.ForestHeroChip.Contains(SlotFiveLayout.HomeHudPlate.min) && SlotFiveLayout.ForestHeroChip.Contains(SlotFiveLayout.HomeHudPlate.max - Vector2.one));
            Assert.IsFalse(SlotFiveLayout.HomeHudPlate.Overlaps(SlotFiveLayout.HomeIconGold), "plate / wallet");
            var t = SlotFiveLayout.HomeHudExpTrack; var f = SlotFiveLayout.HomeHudExpFill;
            Assert.IsTrue(f.x >= t.x && f.xMax <= t.xMax && f.y >= t.y && f.yMax <= t.yMax, "EXP fill inside the track");
            Assert.AreEqual(516f, SlotFiveLayout.HomeWalletGold.x + SlotFiveLayout.HomeWalletText.xMax, 0.01f, "wallet number right edge (notes)");
        }

        [Test]
        public void Art_ImportedAsSpritesWithNotesBorders()
        {
            var border = new Dictionary<string, Vector4>
            {
                ["T_SF_PlateProfile"] = new Vector4(150, 36, 70, 36), ["T_SF_ExpTrack"] = new Vector4(14, 10, 14, 10),
                ["T_SF_ExpFill"] = new Vector4(10, 6, 10, 6), ["T_SF_ChipWallet"] = new Vector4(60, 20, 60, 20),
            };
            foreach (var n in new[] { "T_SF_PlateProfile", "T_SF_Portrait_KimonoB", "T_SF_BadgeLevel", "T_SF_ExpTrack", "T_SF_ExpFill",
                         "T_SF_ChipWallet", "T_SF_Icon_Gold", "T_SF_Icon_Diamond", "T_SF_BgHome_Mist" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(Art + n + ".png");
                Assert.IsNotNull(ti, n);
                Assert.AreEqual(TextureImporterType.Sprite, ti.textureType, n);
                Assert.IsFalse(ti.mipmapEnabled, n);
                Assert.AreEqual(border.TryGetValue(n, out var b) ? b : Vector4.zero, ti.spriteBorder, n);
            }
        }

        [Test]
        public void Art_SlicedBordersFitTheirRects()
        {
            void Fits(string n, Rect r, float ppu)
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + n + ".png");
                Assert.LessOrEqual((s.border.x + s.border.z) / ppu, r.width + 0.01f, n + " width");
                Assert.LessOrEqual((s.border.y + s.border.w) / ppu, r.height + 0.01f, n + " height");
            }
            Fits("T_SF_PlateProfile", SlotFiveLayout.HomeHudPlate, SlotFiveLayout.HomeHudPlatePpu);
            Fits("T_SF_ExpTrack", SlotFiveLayout.HomeHudExpTrack, SlotFiveLayout.HomeHudBarPpu);
            Fits("T_SF_ExpFill", new Rect(0, 0, SlotFiveLayout.HomeHudExpFillMin, SlotFiveLayout.HomeHudExpFill.height), SlotFiveLayout.HomeHudBarPpu);
            Fits("T_SF_ChipWallet", SlotFiveLayout.HomeWalletGold, SlotFiveLayout.HomeWalletPpu);
        }

        [Test]
        public void Currency_SymIsAnIconTokenNotText()
        {
            var price = MetaText.Price(new MetaPrice(Currency.Diamond, 150));
            StringAssert.Contains(InlineIconText.MarkerHex[1], price);
            StringAssert.DoesNotContain("KC", price);
            StringAssert.DoesNotContain("$", MetaText.Sym(Currency.Gold));
            StringAssert.Contains(InlineIconText.MarkerHex[0], MetaText.Wallet(new MetaWallet()));
            Assert.AreEqual("$", MetaText.PlainSym(Currency.Gold), "logs keep the plain mark");
        }

        [Test]
        public void InlineIcons_FindMarkerGlyphRuns()
        {
            UIVertex V(float x, float y, Color32 c) { var v = UIVertex.simpleVert; v.position = new Vector3(x, y); v.color = c; return v; }
            var white = new Color32(255, 255, 255, 255);
            var gold = InlineIconText.Marker[0]; var dia = InlineIconText.Marker[1];
            var verts = new List<UIVertex>
            {
                V(0, 0, white), V(5, 0, white), V(5, 5, white), V(0, 5, white),
                V(10, 0, gold), V(20, 0, gold), V(20, 12, gold), V(10, 12, gold),          // quad stream
                V(30, 0, white), V(35, 0, white), V(35, 5, white), V(30, 5, white),
                V(40, 2, dia), V(50, 2, dia), V(50, 14, dia), V(50, 14, dia), V(40, 14, dia), V(40, 2, dia),   // triangle stream
                V(60, 0, new Color32(1, 2, 3, 255)),                                       // marker rgb but visible: not a marker
            };
            var found = InlineIconText.FindMarkers(verts);
            Assert.AreEqual(2, found.Count);
            Assert.AreEqual(0, found[0].kind); Assert.AreEqual(new Rect(10, 0, 10, 12), found[0].rect);
            Assert.AreEqual(1, found[1].kind); Assert.AreEqual(new Rect(40, 2, 10, 12), found[1].rect);
        }
    }
}
