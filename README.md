English | [中文](README_CN.md)

# SteamAchievementToast

A Slay the Spire 2 mod that pops up a Steam-style achievement notification in the bottom-right corner when you unlock an achievement. It plays the Steam notification sound, and the hardest achievements get a rotating golden glow.

![Preview](cover.gif)

## Features

- Size, animation, stacking and queueing are modeled on the Steam client. Up to 3 notifications show at once, and the text follows the game language.
- The game currently has achievement unlocking disabled, so this mod restores the checks. Daily runs and custom runs don't count.
- Unlocks are recorded separately for each profile and your game saves are never modified. This means achievements on the in-game stats screen won't light up.
- Other mods can add their own achievements through a soft dependency. See [interop/README.md](interop/README.md).

Achievements with the golden glow: Unnecessary Clutter, The Perfect Deck, A Lot of Stairs, Heaviest Blade, Already Dead, and Blade Fit for a Monarch.

## Installation

Requires game version 0.115.0 or later. Download the zip from Releases and extract it into the `mods` folder in your game directory:

```
Slay the Spire 2/mods/SteamAchievementToast/
├── SteamAchievementToast.dll
└── SteamAchievementToast.json
```

To preview a notification, enter `achievement unlock no_relic_win` in the game console. This only shows the notification and doesn't record an unlock.

## Building

Requires the .NET 9 SDK and a copy of the game. A successful build copies the mod into the game's `mods` folder automatically.

```powershell
dotnet build -c Release -p:Sts2Dir="your game directory"
```

To build without copying, add `-p:DeployToGame=false`.

## Assets

The notification sound, Steam logo and golden glow textures in `assets` come from the Steam client and are the property of Valve. This mod is not affiliated with Valve or Mega Crit.
