using System;
using Godot;

namespace SteamAchievementToast;

/// <summary>一张弹窗。先在独立的 SubViewport 里按物理像素画好，再贴到画面上，避免被游戏的拉伸弄糊。</summary>
internal sealed class ToastCard
{
    // Steam 客户端样式里的数值，单位 px（100% 缩放）
    private const float Width = 283, Height = 70;
    private const float IconX = 10, IconY = 13, IconSize = 44;
    private const float TextX = 70, TextWidth = 203;
    private const float FontSize = 12, LineHeight = 16;
    private const int MaxLines = 3, MaxTitleLines = 2;
    private const float LogoTopFirst = -10, LogoTopMiddle = -77, LogoTopLast = -148;
    private const double LogoMoveMs = 300;
    private static readonly Color TitleColor = Colors.White;
    private static readonly Color DescriptionColor = new("8b929a");

    private readonly SubViewport _viewport;
    private readonly Sprite2D _sprite;
    private readonly ShaderMaterial _material;
    private readonly double _born = Time.GetTicksUsec() / 1000.0;

    private float _logoFrom;
    private float? _logoTo;
    private double _logoSince;

    public Vector2 Size { get; }

    public ToastCard(Node parent, Toast toast, float scale)
    {
        Vector2I pixels = new(Mathf.RoundToInt(Width * scale), Mathf.RoundToInt(Height * scale));
        Size = pixels;
        _viewport = new SubViewport
        {
            Size = pixels,
            Disable3D = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };

        _material = ToastArt.CreateCardMaterial(toast.Gold);
        _viewport.AddChild(new ColorRect { Size = pixels, Material = _material });

        if (toast.Icon != null)
        {
            _viewport.AddChild(new Sprite2D
            {
                Texture = ToastArt.FitIcon(toast.Icon, Mathf.RoundToInt(IconSize * scale)),
                Centered = false,
                Position = (new Vector2(IconX, IconY) * scale).Round()
            });
        }

        Control text = new() { Size = pixels };
        TextParagraph title = Layout(toast.Title, 400, MaxTitleLines, scale);
        int titleLines = VisibleLines(title);
        TextParagraph description = Layout(toast.Description, 300, MaxLines - titleLines, scale);
        int lines = titleLines + VisibleLines(description);
        text.Draw += () =>
        {
            float top = (Height - lines * LineHeight) / 2;
            DrawLines(text, title, top, TitleColor, scale);
            DrawLines(text, description, top + titleLines * LineHeight, DescriptionColor, scale);
        };
        _viewport.AddChild(text);

        _sprite = new Sprite2D
        {
            Texture = _viewport.GetTexture(),
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Visible = false
        };
        parent.AddChild(_viewport);
        parent.AddChild(_sprite);
    }

    /// <summary>右侧 Steam 标志跨多张卡片拼成一个，所以它的位置取决于卡片在堆里的次序。</summary>
    public void Update(Vector2 position, int index, int count, double now)
    {
        _sprite.Position = position;
        _sprite.Visible = true;

        float logoTop = count > 2 && index == count - 1 ? LogoTopLast : count > 1 && index == 0 ? LogoTopFirst : LogoTopMiddle;
        if (_logoTo == null)
        {
            _logoFrom = logoTop;
            _logoTo = logoTop;
        }
        else if (logoTop != _logoTo)
        {
            _logoFrom = LogoTop(now);
            _logoTo = logoTop;
            _logoSince = now;
        }
        _material.SetShaderParameter("logo_top", LogoTop(now));
        _material.SetShaderParameter("seconds", (float)((now - _born) / 1000.0));
    }

    private float LogoTop(double now)
    {
        float t = (float)Math.Clamp((now - _logoSince) / LogoMoveMs, 0, 1);
        return Mathf.Lerp(_logoFrom, _logoTo ?? _logoFrom, Mathf.SmoothStep(0f, 1f, t));
    }

    public void Free()
    {
        _sprite.QueueFree();
        _viewport.QueueFree();
    }

    private static TextParagraph Layout(string content, int weight, int maxLines, float scale)
    {
        TextParagraph paragraph = new()
        {
            Width = TextWidth * scale,
            BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive,
            MaxLinesVisible = maxLines,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
        };
        paragraph.AddString(content, ToastArt.GetFont(weight), Mathf.RoundToInt(FontSize * scale));
        return paragraph;
    }

    private static int VisibleLines(TextParagraph paragraph) => Math.Min(paragraph.GetLineCount(), paragraph.MaxLinesVisible);

    private static void DrawLines(Control target, TextParagraph paragraph, float top, Color color, float scale)
    {
        // 浏览器按首选字体（Arial 类）的升降部把基线放在 16px 行高的第 12px 处
        const float baseline = 12;
        for (int line = 0; line < VisibleLines(paragraph); line++)
        {
            float y = MathF.Floor((top + line * LineHeight + baseline) * scale + 0.5f);
            paragraph.DrawLine(target.GetCanvasItem(), new Vector2(MathF.Round(TextX * scale), y - paragraph.GetLineAscent(line)), line, color);
        }
    }
}
