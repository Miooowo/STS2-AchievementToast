using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace SteamAchievementToast;

/// <summary>
/// 每个存档位一份的解锁记录，存在账号目录的 mod_data 里，不写进游戏存档。
/// 目录就是 0.115.0 的 ModStorage 分给本模组的那个。更早的游戏没有 ModStorage，所以自己读写，
/// 这样 0.2.1 以前的记录还在，玩家切换游戏版本也共用同一份。
/// 原版成就记枚举名，其他模组的成就记“模组id:成就id”。
/// </summary>
internal static class UnlockRecord
{
    private static readonly Dictionary<int, HashSet<string>> Loaded = new();

    private static int Profile => SaveManager.Instance.CurrentProfileId;

    private const string Folder = "mod_data/steamachievementtoast-2d1d75390c5ddeff/data";

    public static bool Contains(string key) => Load(Profile).Contains(key);

    public static void Add(string key)
    {
        int profile = Profile;
        HashSet<string> keys = Load(profile);
        if (keys.Add(key))
        {
            Save(PathFor(profile), JsonSerializer.Serialize(keys.Order(StringComparer.Ordinal)));
        }
    }

    private static HashSet<string> Load(int profile)
    {
        if (!Loaded.TryGetValue(profile, out HashSet<string>? keys))
        {
            string path = PathFor(profile);
            string[] saved = File.Exists(path) ? JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? [] : [];
            Loaded[profile] = keys = new HashSet<string>(saved, StringComparer.OrdinalIgnoreCase);
        }
        return keys;
    }

    /// <summary>先写临时文件再替换，中途崩溃不会留下半截记录。</summary>
    private static void Save(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, path, overwrite: true);
    }

    private static string PathFor(int profile) => ProjectSettings.GlobalizePath(
        $"{UserDataPathProvider.GetAccountScopedBasePath(Folder)}/unlocked_profile{profile}.json");
}
