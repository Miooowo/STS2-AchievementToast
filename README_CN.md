[English](README.md) | 中文

# Steam 成就弹窗（SteamAchievementToast）

《杀戮尖塔2》模组：解锁成就时，从右下角弹出仿 Steam 样式的成就弹窗，带 Steam 提示音，高难度成就带旋转金光。

![效果](cover.gif)

## 功能

- 弹窗的尺寸、动画、堆叠和排队方式仿照 Steam 客户端，同屏最多 3 个，文案跟随游戏语言。
- 游戏目前停用了成就解锁，本模组补回判定。每日挑战和自定义局不计入。
- 解锁记录按存档位单独保存，不改动游戏存档，所以游戏统计页里的成就不会跟着点亮。
- 其他模组可以通过软依赖接口加入自己的成就，见 [interop/README_CN.md](interop/README_CN.md)。

带金光的成就：身无杂物、完美牌组、好多楼梯、最重之刃、已经死了、王者之刃。

## 安装

需要游戏 0.115.0 或以上。从 Releases 下载 zip，解压到游戏目录的 `mods` 文件夹：

```
Slay the Spire 2/mods/SteamAchievementToast/
├── SteamAchievementToast.dll
└── SteamAchievementToast.json
```

想先看效果，在游戏控制台输入 `achievement unlock no_relic_win`，只弹窗，不写记录。

## 编译

需要 .NET 9 SDK 和游戏本体。编译成功会自动复制到游戏的 `mods` 目录。

```powershell
dotnet build -c Release -p:Sts2Dir="你的游戏目录"
```

只编译、不复制：加上 `-p:DeployToGame=false`。

## 素材

`assets` 里的提示音、Steam 标志和金光贴图来自 Steam 客户端，版权归 Valve 所有。本模组与 Valve、Mega Crit 没有关联。
