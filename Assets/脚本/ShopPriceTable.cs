using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 价格/商品表读取（启动时读一次）：
/// 读 Resources/价格表.txt，格式「物件ID|等级|售价|名称|图标路径|介绍」；
/// 兼容旧格式「物件ID,等级,价格」。
/// ShopItem 用 GetEntry 取价格/名称/图标/介绍；难度系统用 TotalPoints / CurrentPoints。
/// 注意：txt 必须在 Resources 下，否则打包后读不到。
/// </summary>
public static class ShopPriceTable
{
    public struct Entry
    {
        public string id;
        public int level;
        public int price;
        public string name;
        public string icon;
        public string description;
    }

    static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
    static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoLoad() => Load();

    public static void Load()
    {
        if (loaded) return;
        loaded = true;

        TextAsset asset = Resources.Load<TextAsset>("价格表");
        if (asset == null)
        {
            Debug.LogWarning("[ShopPriceTable] Resources/价格表.txt 不存在，商品价格全部用 ShopItem 里的默认值");
            return;
        }

        int count = 0;
        foreach (string rawLine in asset.text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;

            Entry e = new Entry();

            if (line.Contains("|"))
            {
                string[] p = line.Split('|');
                if (p.Length < 3) { Warn(line); continue; }
                e.id = p[0].Trim();
                if (!int.TryParse(p[1].Trim(), out e.level)) { Warn(line); continue; }
                if (!int.TryParse(p[2].Trim(), out e.price)) { Warn(line); continue; }
                e.name = p.Length > 3 ? p[3].Trim() : e.id;
                e.icon = p.Length > 4 ? p[4].Trim() : "";
                e.description = p.Length > 5 ? p[5].Trim() : "";
            }
            else
            {
                string[] p = line.Split(',', '，');
                if (p.Length < 2) { Warn(line); continue; }
                e.id = p[0].Trim();
                if (p.Length >= 3 && int.TryParse(p[1].Trim(), out int lv))
                {
                    e.level = lv;
                    if (!int.TryParse(p[2].Trim(), out e.price)) { Warn(line); continue; }
                }
                else
                {
                    e.level = 1;
                    if (!int.TryParse(p[1].Trim(), out e.price)) { Warn(line); continue; }
                }
                e.name = e.id;
                e.icon = "";
                e.description = "";
            }

            if (string.IsNullOrEmpty(e.id) || e.level < 1) { Warn(line); continue; }
            entries[Key(e.id, e.level)] = e;
            count++;
        }

        Debug.Log($"[ShopPriceTable] 已读取 {count} 条商品");
    }

    static void Warn(string line) => Debug.LogWarning("[ShopPriceTable] 跳过无法解析的行：" + line);

    /// <summary>取条目；没有则用 fallback 价格 + 空名称/图标/介绍</summary>
    public static Entry GetEntry(string id, int level, int fallbackPrice)
    {
        Load();
        if (id != null && entries.TryGetValue(Key(id, Mathf.Max(1, level)), out Entry e))
            return e;

        return new Entry { id = id, level = level, price = fallbackPrice, name = id, icon = "", description = "" };
    }

    public static int GetPrice(string id, int level, int fallback)
        => GetEntry(id, level, fallback).price;

    public static bool Has(string id, int level)
    {
        Load();
        return id != null && entries.ContainsKey(Key(id, Mathf.Max(1, level)));
    }

    /// <summary>商店里可购买的升级点总数（表里所有条目数）</summary>
    public static int TotalPoints
    {
        get { Load(); return entries.Count; }
    }

    /// <summary>当前已购买的升级点数（已拥有条目数）</summary>
    public static int CurrentPoints
    {
        get
        {
            Load();
            int n = 0;
            foreach (Entry e in entries.Values)
                if (GameTimeStore.GetMachineLevel(e.id, 1) >= e.level) n++;
            return n;
        }
    }

    /// <summary>当前升级进度 0~1</summary>
    public static float Progress
    {
        get
        {
            int total = TotalPoints;
            return total <= 0 ? 0f : Mathf.Clamp01((float)CurrentPoints / total);
        }
    }

    static string Key(string id, int level) => id + "@" + level;
}
