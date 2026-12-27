[English](README.md) | 中文

# 给你的模组加 Steam 风格成就弹窗

软依赖：玩家装了“Steam 成就弹窗”（0.2.0 以上）就弹窗，没装也不影响你的模组。

## 接入

1. 把 [SteamToast.cs](SteamToast.cs) 复制进你的项目，改掉命名空间和 `ModId`（和你的清单 id 一致）。
2. 在模组初始化里注册成就：

   ```csharp
   SteamToast.Register(
       "first_tea",
       () => new LocString("achievements", "MYMOD_FIRST_TEA.title").GetFormattedText(),
       () => new LocString("achievements", "MYMOD_FIRST_TEA.description").GetFormattedText(),
       () => ResourceLoader.Load<Texture2D>("res://MyMod/images/first_tea.png"),
       gold: true);
   ```

   文案放在你自己 pck 的 `res://你的模组id/localization/zhs/achievements.json`，游戏会自动合并进原版的表。
   不做多语言时，直接写 `() => "第一次茶会"` 也行。

3. 达成时解锁：

   ```csharp
   SteamToast.Unlock("first_tea");
   ```

**不要**把 `SteamAchievementToast` 写进清单的 `dependencies`。那是硬依赖，玩家没装时游戏会拒绝加载你的模组。
两个模组谁先加载都可以。

## 参数

| 参数 | 说明 |
|---|---|
| `id` | 模组内唯一，发布后不要改，解锁记录靠它识别 |
| `title`、`description` | 弹窗时才读取。两项合计最多显示 3 行，放不下会省略 |
| `icon` | 正方形，建议不小于 176×176。不传就用游戏图标 |
| `gold` | 旋转金光，适合高难度成就 |

## 规则

- 每个存档位只弹一次。`Unlock` 第一次返回 `true`，之后返回 `false`，可以放心重复调用。
- 没装弹窗模组时，`Unlock` 和 `IsUnlocked` 都返回 `false`，也不会留下记录。不要用它们控制玩法或发奖励。
- 联机时同一段逻辑会在每个玩家的机器上运行，调用前先判断是不是本机玩家达成的。
- 每日挑战和自定义局不会自动排除，需要的话自己判断：0.115.0 用 `GameModeHelper.AreAchievementsAndEpochsLockedForRun(player.RunState)`，0.111.1 用 `player.RunState.GameMode.AreAchievementsAndEpochsLocked()`。
- 在主线程调用。

## 测试

游戏控制台输入 `achievement unlock 你的模组id:成就id`，只弹窗，不写记录。
