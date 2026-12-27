using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteamAchievementToast;

internal sealed record Toast(string Title, string Description, Image? Icon, bool Gold);

/// <summary>
/// 右下角的弹窗堆，时序和位置算法与 Steam 客户端一致：滑入 300ms、停留 5s、滑出 300ms，
/// 同屏最多 3 个，其余排队，最新的在最下面。
/// </summary>
internal static class ToastStack
{
    private const double SlideMs = 300;
    private const double HoldMs = 5000;
    private const int MaxVisible = 3;
    private const int LayerIndex = 1000;

    private enum Phase { In, Hold, Out }

    private sealed class Entry(ToastCard card, double now)
    {
        public readonly ToastCard Card = card;
        public Phase Phase = Phase.In;
        public double Since = now;
        public double Shown;
    }

    private static readonly Queue<Toast> Waiting = new();
    private static readonly List<Entry> Active = new();

    private static CanvasLayer? _layer;
    private static AudioStreamPlayer? _sound;
    private static bool _ticking;

    public static void Show(Toast toast)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        Callable.From(() =>
        {
            Waiting.Enqueue(toast);
            if (!_ticking)
            {
                _ticking = true;
                Tree.ProcessFrame += Tick;
            }
        }).CallDeferred();
    }

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private static void Tick()
    {
        try
        {
            Advance(Time.GetTicksUsec() / 1000.0);
        }
        catch (Exception e)
        {
            GD.PushError($"[SteamAchievementToast] {e}");
            Active.ForEach(entry => entry.Card.Free());
            Active.Clear();
            Waiting.Clear();
        }
        if (Active.Count == 0 && Waiting.Count == 0)
        {
            Tree.ProcessFrame -= Tick;
            _ticking = false;
        }
    }

    private static void Advance(double now)
    {
        CanvasLayer layer = EnsureLayer();
        while (Active.Count < MaxVisible && Waiting.TryDequeue(out Toast? toast))
        {
            // 按显示器缩放放大，和 Steam 桌面弹窗一样；不跟随游戏分辨率
            float scale = Math.Clamp(DisplayServer.ScreenGetDpi(Tree.Root.CurrentScreen) / 96f, 1f, 4f);
            Active.Add(new Entry(new ToastCard(layer, toast, scale), now));
            _sound!.Play();
        }

        foreach (Entry entry in Active)
        {
            double elapsed = now - entry.Since;
            if (entry.Phase == Phase.In && elapsed >= SlideMs)
            {
                (entry.Phase, entry.Since) = (Phase.Hold, now);
            }
            else if (entry.Phase == Phase.Hold && elapsed >= HoldMs)
            {
                (entry.Phase, entry.Since) = (Phase.Out, now);
            }
            double progress = Math.Clamp((now - entry.Since) / SlideMs, 0, 1);
            entry.Shown = entry.Phase switch { Phase.In => progress, Phase.Out => 1 - progress, _ => 1 };
        }
        foreach (Entry done in Active.Where(entry => entry.Phase == Phase.Out && entry.Shown <= 0).ToList())
        {
            done.Card.Free();
            Active.Remove(done);
        }

        // 抵消游戏的画面拉伸，让弹窗按屏幕物理像素 1:1 显示
        Transform2D stretch = Tree.Root.GetFinalTransform();
        layer.Transform = stretch.AffineInverse();
        Vector2 corner = (stretch * Tree.Root.GetVisibleRect().End).Round();

        float y = corner.Y - Active.Sum(entry => MathF.Ceiling(entry.Card.Size.Y * (float)entry.Shown));
        for (int i = 0; i < Active.Count; i++)
        {
            Entry entry = Active[i];
            float hidden = MathF.Floor(entry.Card.Size.Y * (1 - (float)entry.Shown));
            entry.Card.Update(new Vector2(corner.X - entry.Card.Size.X, y + hidden), i, Active.Count, now);
            y += entry.Card.Size.Y - hidden;
        }
    }

    private static CanvasLayer EnsureLayer()
    {
        if (GodotObject.IsInstanceValid(_layer))
        {
            return _layer!;
        }
        _layer = new CanvasLayer { Name = "SteamAchievementToast", Layer = LayerIndex, ProcessMode = Node.ProcessModeEnum.Always };
        _sound = new AudioStreamPlayer
        {
            Stream = AudioStreamWav.LoadFromBuffer(ToastArt.ReadAsset("desktop_toast_default.wav")),
            MaxPolyphony = MaxVisible
        };
        _layer.AddChild(_sound);
        Tree.Root.AddChild(_layer);
        return _layer;
    }
}
