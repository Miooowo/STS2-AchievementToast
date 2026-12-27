using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace SteamAchievementToast;

/// <summary>
/// 每个存档位一份的解锁记录，存在游戏给模组的数据目录里，不写进游戏存档。
/// 原版成就记枚举名，其他模组的成就记“模组id:成就id”。
/// </summary>
internal static class UnlockRecord
{
    private static readonly Dictionary<int, HashSet<string>> Loaded = new();

    private static int Profile => SaveManager.Instance.CurrentProfileId;

    private static ModStorage Storage => ModStorage.For(ModEntry.ModId);

    public static bool Contains(string key) => Load(Profile).Contains(key);

    public static void Add(string key)
    {
        int profile = Profile;
        HashSet<string> keys = Load(profile);
        if (keys.Add(key))
        {
            Storage.WriteText(FileName(profile), JsonSerializer.Serialize(keys.Order(StringComparer.Ordinal)));
        }
    }

    private static HashSet<string> Load(int profile)
    {
        if (!Loaded.TryGetValue(profile, out HashSet<string>? keys))
        {
            string? json = Storage.ReadText(FileName(profile));
            string[] saved = json == null ? [] : JsonSerializer.Deserialize<string[]>(json) ?? [];
            Loaded[profile] = keys = new HashSet<string>(saved, StringComparer.OrdinalIgnoreCase);
        }
        return keys;
    }

    private static string FileName(int profile) => $"unlocked_profile{profile}.json";
}
