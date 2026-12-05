using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace SlotFive
{
    /// <summary>Key / value storage seam: PlayerPrefs at runtime (SlotFiveGame.PrefsStore), memory in tests.</summary>
    public interface ISaveStore
    {
        bool HasKey(string key);
        string GetString(string key, string fallback = "");
        void SetString(string key, string value);
        int GetInt(string key, int fallback = 0);
        void SetInt(string key, int value);
        void DeleteKey(string key);
    }

    public sealed class MemorySaveStore : ISaveStore
    {
        public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        public bool HasKey(string key) => Data.ContainsKey(key);
        public string GetString(string key, string fallback = "") => Data.TryGetValue(key, out var v) ? v : fallback;
        public void SetString(string key, string value) => Data[key] = value;
        public int GetInt(string key, int fallback = 0) =>
            Data.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : fallback;
        public void SetInt(string key, int value) => Data[key] = value.ToString(CultureInfo.InvariantCulture);
        public void DeleteKey(string key) => Data.Remove(key);
    }

    public enum MetaLoad { Fresh, Loaded, NewerVersion, Corrupt }

    /// <summary>
    /// Meta save (ux-spec 12 "Lưu trữ"): one JSON key SF.Forest.meta (version, gold, diamond, trained, alloc, items, worn
    /// ids, nextId, shop) next to the forest's int keys; bag chests in SF.Forest.bagChests ("tier:level:min,...").
    /// No unopened chest is ever stored in meta. Old keys: SF.Forest.chest0..2 (owned chests, never opened) move into the
    /// bag at the hero's level once and are deleted; SF.Forest.bagChest0..2 (counts) become list entries.
    /// </summary>
    public static class MetaSave
    {
        /// <summary>2 (2026-12-05, plan item 4): + stone, recipe. A v1 save reads with 0 of each.
        /// 3 (2026-12-05, plan items 5 + 6): items + art (set 0..2), subBases (Lv1 sub values); levels kept under the rarity cap.
        /// A v1 / v2 item gets OldArt(id) and, when its level is above the cap, is set back to the cap (lines recomputed).</summary>
        public const int Version = 3;
        public const string Prefix = "SF.Forest.";
        public const string MetaKey = Prefix + "meta";
        public const string BagChestsKey = Prefix + "bagChests";

        [Serializable] private sealed class ItemData
        {
            public int id, slot, rarity, level, mainKind;
            public float mainValue;
            public int[] subKinds = new int[0];
            public float[] subValues = new float[0];
            public float[] subBases = new float[0];   // v3
            public int art;                           // v3
            public bool isNew;
        }

        [Serializable] private sealed class ShopData
        {
            public string day = "";
            public int[] counts = new int[4];
            public bool daily;
        }

        [Serializable] private sealed class Data
        {
            public int version;
            public int gold, diamond;
            public int stone, recipe;   // v2
            public int[] trained = new int[3];
            public int[] alloc = new int[3];
            public List<ItemData> items = new List<ItemData>();
            public List<ItemData> worn = new List<ItemData>();
            public int[] equipped = new int[6];
            public int nextId = 1;
            public ShopData shop = new ShopData();
        }

        private static ItemData ToData(GearItem it)
        {
            var d = new ItemData
            {
                id = it.Id, slot = (int)it.Slot, rarity = (int)it.Rarity, level = it.Level, mainKind = (int)it.Main.Kind,
                mainValue = it.Main.Value, isNew = it.IsNew, subKinds = new int[it.Subs.Count], subValues = new float[it.Subs.Count],
                subBases = new float[it.Subs.Count], art = it.Art,
            };
            for (int i = 0; i < it.Subs.Count; i++) { d.subKinds[i] = (int)it.Subs[i].Kind; d.subValues[i] = it.Subs[i].Value; d.subBases[i] = it.Subs[i].Base; }
            return d;
        }

        /// <summary>Art set of an item saved before v3: fixed per id (Knuth hash, so ids 1, 2, 3 ... do not just cycle 1, 2, 0).</summary>
        public static int OldArt(int id) => (int)((uint)id * 2654435761u >> 16) % GearItem.ArtCount;

        private static GearItem FromData(ItemData d, int version, GearFactory factory)
        {
            var it = new GearItem
            {
                Id = d.id, Slot = (GearSlot)Mathf.Clamp(d.slot, 0, 5), Rarity = (GearRarity)Mathf.Clamp(d.rarity, 0, 4), Level = Math.Max(1, d.level),
                Main = new GearLine((GearStatKind)d.mainKind, d.mainValue), IsNew = d.isNew,
                Art = version >= 3 ? Mathf.Clamp(d.art, 0, GearItem.ArtCount - 1) : OldArt(d.id),
            };
            int n = Math.Min(d.subKinds?.Length ?? 0, d.subValues?.Length ?? 0);
            for (int i = 0; i < n; i++)
            {
                float b = d.subBases != null && i < d.subBases.Length ? d.subBases[i] : 0f;
                it.Subs.Add(new GearLine((GearStatKind)d.subKinds[i], d.subValues[i], b));
            }
            int cap = factory.Cap(it.Rarity);
            if (it.Level > cap) factory.ApplyLevel(it, cap);      // old drops above the cap (plan Q7): back to the cap
            return it;
        }

        public static string ToJson(MetaState s)
        {
            var d = new Data { version = Version, gold = s.Wallet.Gold, diamond = s.Wallet.Diamond, stone = s.Wallet.Stone, recipe = s.Wallet.Recipe, nextId = s.NextId };
            for (int i = 0; i < 3; i++) { d.trained[i] = s.Hero.Trained[i]; d.alloc[i] = s.Hero.Allocated[i]; }
            foreach (var it in s.Inventory.Items) d.items.Add(ToData(it));
            for (int k = 0; k < 6; k++)
            {
                var w = s.Loadout.Worn[k];
                d.equipped[k] = w != null ? w.Id : 0;
                if (w != null) d.worn.Add(ToData(w));
            }
            d.shop.day = s.Shop.Day ?? "";
            d.shop.counts = (int[])s.Shop.Bought.Clone();
            d.shop.daily = s.Shop.DailyClaimed;
            return JsonUtility.ToJson(d);
        }

        /// <summary>Fills a fresh MetaState from JSON. NewerVersion / Corrupt leave it at default and set SaveBlocked.</summary>
        public static MetaLoad FromJson(MetaState s, string json)
        {
            if (string.IsNullOrEmpty(json)) return MetaLoad.Fresh;
            Data d;
            try { d = JsonUtility.FromJson<Data>(json); }
            catch (Exception) { d = null; }
            if (d == null) { s.SaveBlocked = true; return MetaLoad.Corrupt; }
            if (d.version > Version) { s.SaveBlocked = true; return MetaLoad.NewerVersion; }
            s.Wallet.Set(Currency.Gold, d.gold);
            s.Wallet.Set(Currency.Diamond, d.diamond);
            s.Wallet.Set(Currency.Stone, d.stone);     // v1: missing -> 0
            s.Wallet.Set(Currency.Recipe, d.recipe);
            for (int i = 0; i < 3; i++)
            {
                s.Hero.Trained[i] = d.trained != null && i < d.trained.Length ? Math.Max(0, d.trained[i]) : 0;
                s.Hero.Allocated[i] = d.alloc != null && i < d.alloc.Length ? Math.Max(0, d.alloc[i]) : 0;
            }
            int maxId = 0;
            s.Inventory.Items.Clear();
            Array.Clear(s.Loadout.Worn, 0, 6);
            if (d.worn != null)
                foreach (var wd in d.worn)
                {
                    var w = FromData(wd, d.version, s.Factory);
                    if (d.equipped != null && Array.IndexOf(d.equipped, w.Id) < 0) continue;
                    s.Loadout.Worn[(int)w.Slot] = w;
                    maxId = Math.Max(maxId, w.Id);
                }
            if (d.items != null)
                foreach (var idata in d.items)
                {
                    var it = FromData(idata, d.version, s.Factory);
                    s.Inventory.Items.Add(it);   // keeps every saved item even above the cap
                    maxId = Math.Max(maxId, it.Id);
                }
            s.NextId = Math.Max(d.nextId, maxId + 1);
            if (d.shop != null)
            {
                s.Shop.Day = d.shop.day ?? "";
                Array.Clear(s.Shop.Bought, 0, s.Shop.Bought.Length);
                if (d.shop.counts != null)
                    for (int i = 0; i < Math.Min(d.shop.counts.Length, s.Shop.Bought.Length); i++) s.Shop.Bought[i] = d.shop.counts[i];
                s.Shop.DailyClaimed = d.shop.daily;
            }
            return MetaLoad.Loaded;
        }

        public static void Save(MetaState s, ISaveStore store)
        {
            if (s == null || s.SaveBlocked) return;
            store.SetString(MetaKey, ToJson(s));
        }

        /// <summary>Loads meta, then moves old owned chests (SF.Forest.chest0..2) into the bag at the hero's level (one time).</summary>
        public static MetaLoad Load(MetaState s, ISaveStore store, ForestBag bag)
        {
            var r = store.HasKey(MetaKey) ? FromJson(s, store.GetString(MetaKey)) : MetaLoad.Fresh;
            MigrateOldChests(store, bag, s.Hero.Level);
            return r;
        }

        /// <summary>Old SF.Forest.chest0..2 (counts of unopened chests) -> bag entries at `level`, keys deleted. Returns how many.</summary>
        public static int MigrateOldChests(ISaveStore store, ForestBag bag, int level)
        {
            int n = 0;
            for (int t = 0; t < 3; t++)
            {
                string k = Prefix + "chest" + t;
                if (!store.HasKey(k)) continue;
                int c = store.GetInt(k);
                for (int i = 0; i < c; i++) { bag?.ChestList.Add(new ChestEntry((ForestChest)t, Math.Max(1, level))); n++; }
                store.DeleteKey(k);
            }
            return n;
        }

        // ------------------------------------------------------------ bag chests

        public static string EncodeChests(IList<ChestEntry> list)
        {
            var sb = new StringBuilder();
            foreach (var c in list)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append((int)c.Tier).Append(':').Append(c.Level).Append(':').Append((int)c.MinRarity);
            }
            return sb.ToString();
        }

        public static List<ChestEntry> DecodeChests(string s)
        {
            var list = new List<ChestEntry>();
            if (string.IsNullOrEmpty(s)) return list;
            foreach (var part in s.Split(','))
            {
                var f = part.Split(':');
                if (f.Length < 2 || !int.TryParse(f[0], out int t) || !int.TryParse(f[1], out int lv)) continue;
                int min = f.Length > 2 && int.TryParse(f[2], out int m) ? m : 0;
                list.Add(new ChestEntry((ForestChest)Mathf.Clamp(t, 0, 2), Math.Max(1, lv), (GearRarity)Mathf.Clamp(min, 0, 4)));
            }
            return list;
        }

        public static void SaveBagChests(ForestBag bag, ISaveStore store) => store.SetString(BagChestsKey, EncodeChests(bag.ChestList));

        /// <summary>Bag chests from SF.Forest.bagChests, or from the old counts bagChest0..2 (default levels), old keys deleted.</summary>
        public static void LoadBagChests(ForestBag bag, ISaveStore store)
        {
            bag.ChestList.Clear();
            if (store.HasKey(BagChestsKey)) bag.ChestList.AddRange(DecodeChests(store.GetString(BagChestsKey)));
            else
                for (int t = 0; t < 3; t++) bag.Chests[t] = store.GetInt(Prefix + "bagChest" + t);
            for (int t = 0; t < 3; t++) store.DeleteKey(Prefix + "bagChest" + t);
        }

        /// <summary>ResetForest: drops the meta and the bag chest keys.</summary>
        public static void Delete(ISaveStore store)
        {
            store.DeleteKey(MetaKey);
            store.DeleteKey(BagChestsKey);
            for (int t = 0; t < 3; t++) { store.DeleteKey(Prefix + "bagChest" + t); store.DeleteKey(Prefix + "chest" + t); }
        }
    }
}
