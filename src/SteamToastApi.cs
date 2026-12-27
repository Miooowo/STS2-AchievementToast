using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace SteamAchievementToast;

/// <summary>
/// 给其他模组用的接口：注册自己的成就，达成时调用 <see cref="Unlock"/>，就会弹窗并按存档位记录。
/// 所有方法都在主线程调用，不会向调用方抛异常，出错写日志。已发布的方法签名不再改动。
/// </summary>
public static class SteamToastApi
{
    private sealed record Entry(Func<string> Title, Func<string> Description, Func<Texture2D?>? Icon, bool Gold);

    private const string DefaultIcon = "res://images/icon_1024.png";

    private static readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>注册一个成就，一般放在模组初始化里。重复注册会覆盖前一次。</summary>
    /// <param name="modId">你的模组 id，和清单一致，用来避免不同模组重名。</param>
    /// <param name="id">成就 id，模组内唯一。发布后不要改，记录靠它识别。</param>
    /// <param name="title">成就名。弹窗时才调用，所以能跟随游戏当前语言。</param>
    /// <param name="description">描述。成就名和描述合计最多显示 3 行。</param>
    /// <param name="icon">正方形图标，建议不小于 176×176。不传就用游戏图标。</param>
    /// <param name="gold">是否带旋转金光。</param>
    public static void Register(string modId, string id, Func<string> title, Func<string> description, Func<Texture2D?>? icon = null, bool gold = false)
    {
        if (string.IsNullOrWhiteSpace(modId) || string.IsNullOrWhiteSpace(id) || title == null || description == null)
        {
            Log.Error($"[{ModEntry.ModId}] Register('{modId}', '{id}') ignored: modId, id, title and description are required");
            return;
        }
        string key = Key(modId, id);
        if (!Entries.TryAdd(key, new Entry(title, description, icon, gold)))
        {
            Log.Warn($"[{ModEntry.ModId}] achievement {key} registered twice, using the latest");
            Entries[key] = new Entry(title, description, icon, gold);
        }
    }

    /// <summary>
    /// 解锁成就。当前存档位第一次解锁时弹窗并返回 true，之后再调用什么都不做，返回 false。
    /// 联机时每个玩家的机器都会跑到同一段逻辑，调用前自己判断是不是本机玩家达成的。
    /// </summary>
    public static bool Unlock(string modId, string id)
    {
        bool unlocked = false;
        string key = Key(modId, id);
        Unlocks.Guard($"unlock {key}", () =>
        {
            if (!Entries.TryGetValue(key, out Entry? entry))
            {
                Log.Error($"[{ModEntry.ModId}] {key} is not registered");
                return;
            }
            unlocked = Unlocks.GrantOnce(key, () => ToToast(entry));
        });
        return unlocked;
    }

    /// <summary>当前存档位是否已解锁。</summary>
    public static bool IsUnlocked(string modId, string id)
    {
        bool unlocked = false;
        Unlocks.Guard("read record", () => unlocked = UnlockRecord.Contains(Key(modId, id)));
        return unlocked;
    }

    /// <summary>只弹窗不记录，供控制台测试用。没注册过返回 false。</summary>
    internal static bool Preview(string key)
    {
        if (!Entries.TryGetValue(key, out Entry? entry))
        {
            return false;
        }
        Unlocks.Guard($"preview {key}", () => ToastStack.Show(ToToast(entry)));
        return true;
    }

    private static string Key(string modId, string id) => $"{modId}:{id}";

    private static Toast ToToast(Entry entry)
    {
        Texture2D? icon = entry.Icon?.Invoke() ?? ResourceLoader.Load<Texture2D>(DefaultIcon);
        return new Toast(entry.Title(), entry.Description(), icon?.GetImage(), entry.Gold);
    }
}
