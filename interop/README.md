English | [中文](README_CN.md)

# Add Steam-style achievement notifications to your mod

This is a soft dependency. Players who have SteamAchievementToast (0.2.0 or later) see the notifications, and your mod works normally for everyone else.

## Setup

1. Copy [SteamToast.cs](SteamToast.cs) into your project, then change the namespace and `ModId` (it must match the id in your manifest).
2. Register your achievements in your mod initializer:

   ```csharp
   SteamToast.Register(
       "first_tea",
       () => new LocString("achievements", "MYMOD_FIRST_TEA.title").GetFormattedText(),
       () => new LocString("achievements", "MYMOD_FIRST_TEA.description").GetFormattedText(),
       () => ResourceLoader.Load<Texture2D>("res://MyMod/images/first_tea.png"),
       gold: true);
   ```

   Put the text in your own pck at `res://YourModId/localization/eng/achievements.json`. The game merges it into the base table automatically.
   If you don't need localization, a plain `() => "First Tea"` works too.

3. Unlock an achievement when the player earns it:

   ```csharp
   SteamToast.Unlock("first_tea");
   ```

**Do not** list `SteamAchievementToast` under `dependencies` in your manifest. That makes it a hard dependency, and the game will refuse to load your mod for players who don't have it.
The two mods can load in either order.

## Parameters

| Parameter | Description |
|---|---|
| `id` | Unique within your mod. Don't change it after release, because unlock records rely on it |
| `title`, `description` | Read only when the notification is shown. Together they can take up to 3 lines, and anything longer is cut off with an ellipsis |
| `icon` | Square, 176×176 or larger recommended. Defaults to the game icon |
| `gold` | Rotating golden glow, meant for hard achievements |

## Rules

- Each achievement shows once per profile. `Unlock` returns `true` the first time and `false` after that, so it is safe to call repeatedly.
- Without SteamAchievementToast installed, `Unlock` and `IsUnlocked` both return `false` and nothing is recorded. Don't use them to control gameplay or grant rewards.
- In multiplayer, the same logic runs on every player's machine. Check that the local player earned the achievement before you call `Unlock`.
- Daily runs and custom runs are not excluded automatically. To exclude them, check it yourself with `GameModeHelper.AreAchievementsAndEpochsLockedForRun(player.RunState)` on 0.115.0, or `player.RunState.GameMode.AreAchievementsAndEpochsLocked()` on 0.111.1.
- Call everything from the main thread.

## Testing

Enter `achievement unlock YourModId:achievement_id` in the game console. This only shows the notification and doesn't record an unlock.
