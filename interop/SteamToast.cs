// 把这个文件复制进你的模组，改掉命名空间和 ModId 就能用，不需要引用 SteamAchievementToast.dll。
// 玩家没装“Steam 成就弹窗”时，所有调用都安静地什么也不做。
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;

namespace YourMod;

internal static class SteamToast
{
    private const string ModId = "YourModId"; // 和你的清单 id 一致

    private static readonly List<object?[]> Pending = new();
    private static MethodInfo? _register, _unlock, _isUnlocked;

    /// <summary>注册成就，放在模组初始化里。title 和 description 弹窗时才调用，可以直接读本地化文本。</summary>
    public static void Register(string id, Func<string> title, Func<string> description, Func<Texture2D?>? icon = null, bool gold = false)
    {
        Pending.Add(new object?[] { ModId, id, title, description, icon, gold });
        if (!Connect())
        {
            // 对方可能排在后面加载，等这一轮模组加载完再试
            Callable.From(() => { Connect(); }).CallDeferred();
        }
    }

    /// <summary>解锁成就。当前存档位第一次解锁时弹窗并返回 true。联机时只为本机玩家调用。</summary>
    public static bool Unlock(string id) => Connect() && (bool)_unlock!.Invoke(null, new object[] { ModId, id })!;

    /// <summary>当前存档位是否已解锁。没装弹窗模组时返回 false。</summary>
    public static bool IsUnlocked(string id) => Connect() && (bool)_isUnlocked!.Invoke(null, new object[] { ModId, id })!;

    private static bool Connect()
    {
        if (_register == null)
        {
            Type? api = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "SteamAchievementToast")
                ?.GetType("SteamAchievementToast.SteamToastApi");
            Type[] ids = { typeof(string), typeof(string) };
            _unlock = api?.GetMethod("Unlock", ids);
            _isUnlocked = api?.GetMethod("IsUnlocked", ids);
            _register = api?.GetMethod("Register", new[]
            {
                typeof(string), typeof(string), typeof(Func<string>), typeof(Func<string>), typeof(Func<Texture2D>), typeof(bool)
            });
            if (_register == null || _unlock == null || _isUnlocked == null)
            {
                _register = null;
                return false;
            }
        }
        foreach (object?[] args in Pending)
        {
            _register.Invoke(null, args);
        }
        Pending.Clear();
        return true;
    }
}
