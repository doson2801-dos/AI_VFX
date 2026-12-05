using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>QA đợt C (2026-12-05): vi and en tables have the same keys, so no screen falls back to the other language.</summary>
    public class LanguageTableTests
    {
        private static string[] Keys(string lang)
        {
            var asset = Resources.Load<TextAsset>("SlotFive/Language/" + lang);
            Assert.IsNotNull(asset, lang);
            return Regex.Matches(asset.text, "\"key\"\\s*:\\s*\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
        }

        [Test]
        public void ViAndEn_HaveTheSameKeys_WithoutDuplicates()
        {
            var vi = Keys("vi");
            var en = Keys("en");
            CollectionAssert.AllItemsAreUnique(vi, "vi duplicates");
            CollectionAssert.AllItemsAreUnique(en, "en duplicates");
            CollectionAssert.AreEquivalent(vi, en, "missing: " + string.Join(", ", vi.Except(en).Concat(en.Except(vi))));
            foreach (var k in new[] { "meta.bag.header", "meta.toast.sold", "mat.stones.plus", "mat.stones.plus.one", "meta.shop.paid" })
                CollectionAssert.Contains(en, k);
        }
    }
}
