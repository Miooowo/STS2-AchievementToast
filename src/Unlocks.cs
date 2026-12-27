using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Achievements;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.StatsScreen;
using MegaCrit.Sts2.Core.Platform;

namespace SteamAchievementToast;

/// <summary>判断成就是不是第一次解锁，是就记下来并弹窗。</summary>
internal static class Unlocks
{
    /// <summary>带旋转金光的高难度成就，要增减改这里。</summary>
    private static readonly HashSet<Achievement> Gold = new()
    {
        Achievement.NoRelicWin,             // 身无杂物
        Achievement.AllCardsUpgraded,       // 完美牌组
        Achievement.FloorTenThousand,       // 好多楼梯
        Achievement.CharacterSkillIronclad2,    // 最重之刃
        Achievement.CharacterSkillNecrobinder1, // 已经死了
        Achievement.CharacterSkillRegent1       // 王者之刃
    };

    public static bool PreviewOnly { get; set; }

    public static void Grant(Achievement achievement, Player? player) => Guard($"unlock {achievement}", () =>
    {
        if (PreviewOnly)
        {
            ToastStack.Show(ToToast(achievement));
            return;
        }
        if (player != null && GameModeHelper.AreAchievementsAndEpochsLockedForRun(player.RunState))
        {
            return;
        }
        if (!AchievementsUtil.IsUnlocked(achievement))
        {
            GrantOnce(achievement.ToString(), () => ToToast(achievement));
        }
    });

    /// <summary>没记录过就记录并弹窗，返回 true。先备好弹窗内容再记录，内容出错时不会白白占掉这次解锁。</summary>
    public static bool GrantOnce(string key, Func<Toast> createToast)
    {
        if (UnlockRecord.Contains(key))
        {
            return false;
        }
        Toast toast = createToast();
        UnlockRecord.Add(key);
        ToastStack.Show(toast);
        Log.Info($"[{ModEntry.ModId}] unlocked {key}");
        return true;
    }

    /// <summary>弹窗出错不能影响战斗和结算。</summary>
    public static void Guard(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Log.Error($"[{ModEntry.ModId}] {what} failed: {e}");
        }
    }

    private static Toast ToToast(Achievement achievement)
    {
        string key = StringHelper.SnakeCase(achievement.ToString()).ToUpperInvariant();
        string title = new LocString("achievements", key + ".title").GetRawText();
        string description = new LocString("achievements", key + ".description").GetFormattedText();
        Image? icon = ResourceLoader.Load<Texture2D>(NAchievementHolder.GetPathForAchievement(achievement))?.GetImage();
        return new Toast(title, description, icon, Gold.Contains(achievement));
    }
}
