using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace SteamAchievementToast;

[ModInitializer("Initialize")]
public static class ModEntry
{
    public const string ModId = "SteamAchievementToast";

    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;

        Harmony harmony = new Harmony("ClockCycas.SteamAchievementToast");
        Type[] patches =
        {
            typeof(UnlockPatch),
            typeof(RunEndedPatch),
            typeof(BossDefeatedPatch),
            typeof(ActEnemiesPatch),
            typeof(ConsolePreviewPatch)
        };
        foreach (Type patch in patches)
        {
            try
            {
                harmony.CreateClassProcessor(patch).Patch();
            }
            catch (Exception e)
            {
                Log.Error($"[{ModId}] patch {patch.Name} failed: {e}");
            }
        }
        Log.Info($"[{ModId}] loaded");
    }
}
