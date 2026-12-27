using System;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Achievements;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace SteamAchievementToast;

// 游戏 0.107.1 到 0.115.0 都把下面这几个方法清空了，但调用处还在。
// 战斗技巧类成就（一回合 20 张牌、999 伤害等）的判定完好，会自己调 Unlock；
// 通关、Boss、图鉴、层数类的判定在 AchievementsHelper 里，需要按成就描述补回来。

[HarmonyPatch(typeof(AchievementsUtil), nameof(AchievementsUtil.Unlock))]
internal static class UnlockPatch
{
    private static void Postfix(Achievement achievement, Player? localPlayer) => Unlocks.Grant(achievement, localPlayer);
}

[HarmonyPatch(typeof(AchievementsHelper), nameof(AchievementsHelper.AfterRunEnded))]
internal static class RunEndedPatch
{
    private const long FloorGoal = 10000;

    private static void Postfix(Player player, bool isVictory) => Unlocks.Guard(nameof(RunEndedPatch), () =>
    {
        if (SaveManager.Instance.Progress.FloorsClimbed >= FloorGoal)
        {
            Unlocks.Grant(Achievement.FloorTenThousand, player);
        }
        if (!isVictory)
        {
            return;
        }

        Achievement? characterWin = player.Character switch
        {
            Ironclad => Achievement.IroncladWin,
            Silent => Achievement.SilentWin,
            Regent => Achievement.RegentWin,
            Necrobinder => Achievement.NecrobinderWin,
            Defect => Achievement.DefectWin,
            _ => null
        };
        if (characterWin.HasValue)
        {
            Unlocks.Grant(characterWin.Value, player);
        }

        // 初始遗物不算“获得”
        if (player.Relics.All(relic => player.Character.StartingRelics.Any(starter => starter.Id == relic.Id)))
        {
            Unlocks.Grant(Achievement.NoRelicWin, player);
        }

        // 无法升级的牌（诅咒等）不计入
        var upgradable = player.Deck.Cards.Where(card => card.MaxUpgradeLevel > 0).ToList();
        if (upgradable.Count > 0 && upgradable.All(card => card.IsUpgraded))
        {
            Unlocks.Grant(Achievement.AllCardsUpgraded, player);
        }
    });
}

[HarmonyPatch(typeof(AchievementsHelper), nameof(AchievementsHelper.AfterBossDefeated))]
internal static class BossDefeatedPatch
{
    private static void Postfix(Player localPlayer) => Unlocks.Grant(Achievement.DefeatOneBoss, localPlayer);
}

[HarmonyPatch(typeof(AchievementsHelper), nameof(AchievementsHelper.CheckForDefeatedAllEnemiesAchievement))]
internal static class ActEnemiesPatch
{
    private static void Postfix(ActModel act, Player localPlayer) => Unlocks.Guard(nameof(ActEnemiesPatch), () =>
    {
        // 模组新增的章节没有对应成就
        if (!Enum.TryParse($"Defeat{act.GetType().Name}Enemies", out Achievement achievement))
        {
            return;
        }
        var stats = SaveManager.Instance.Progress.EnemyStats;
        if (act.AllMonsters.All(monster => stats.TryGetValue(monster.Id, out EnemyStats? s) && s.TotalWins > 0))
        {
            Unlocks.Grant(achievement, localPlayer);
        }
    });
}

/// <summary>
/// 控制台 achievement unlock 只用来看效果：总是弹窗，不写记录。
/// 其他模组注册的成就用 achievement unlock 模组id:成就id。
/// </summary>
[HarmonyPatch(typeof(AchievementConsoleCmd), nameof(AchievementConsoleCmd.Process))]
internal static class ConsolePreviewPatch
{
    private static bool Prefix(string[] args, ref CmdResult __result)
    {
        if (args.Length >= 2 && args[0] == "unlock" && SteamToastApi.Preview(args[1]))
        {
            __result = new CmdResult(success: true, $"Previewed {args[1]}");
            return false;
        }
        Unlocks.PreviewOnly = true;
        return true;
    }

    private static void Finalizer() => Unlocks.PreviewOnly = false;
}
