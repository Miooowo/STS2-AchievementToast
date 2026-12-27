using System;
using System.Reflection;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;

namespace SteamAchievementToast;

/// <summary>
/// 这一局计不计成就（每日挑战和自定义局不计），由各版本游戏自己的方法判断。
/// 不直接比较 GameMode：同一个数值在 0.111.1 是 Custom，在 0.115.0 是 Dread。
/// </summary>
internal static class RunCompat
{
    private static readonly Func<IRunState, bool> Locked = Bind();

    public static bool AreAchievementsLocked(IRunState run) => Locked(run);

    private static Func<IRunState, bool> Bind()
    {
        Assembly game = typeof(IRunState).Assembly;

        // 0.115.0
        MethodInfo? byRun = game.GetType("MegaCrit.Sts2.Core.Helpers.GameModeHelper")
            ?.GetMethod("AreAchievementsAndEpochsLockedForRun", [typeof(IRunState)]);
        if (byRun != null)
        {
            return byRun.CreateDelegate<Func<IRunState, bool>>();
        }

        // 0.111.1
        MethodInfo? byMode = game.GetType("MegaCrit.Sts2.Core.Runs.GameModeExtension")
            ?.GetMethod("AreAchievementsAndEpochsLocked", [typeof(GameMode)]);
        if (byMode != null)
        {
            Func<GameMode, bool> locked = byMode.CreateDelegate<Func<GameMode, bool>>();
            return run => locked(run.GameMode);
        }

        Log.Error($"[{ModEntry.ModId}] can't tell daily and custom runs apart on this game version, counting every run");
        return _ => false;
    }
}
