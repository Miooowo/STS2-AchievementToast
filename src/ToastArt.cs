using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Godot;

namespace SteamAchievementToast;

/// <summary>贴图、字体和背景着色器。</summary>
internal static class ToastArt
{
    private static readonly Dictionary<int, Font> Fonts = new();
    private static Shader? _shader;
    private static Texture2D? _logo, _squareMask, _starMask;

    public static byte[] ReadAsset(string name)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"missing embedded asset {name}");
        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    public static ShaderMaterial CreateCardMaterial(bool gold)
    {
        _shader ??= new Shader { Code = CardShader };
        ShaderMaterial material = new() { Shader = _shader };
        material.SetShaderParameter("logo", _logo ??= LoadTexture("steam_logo.png"));
        material.SetShaderParameter("square_mask", _squareMask ??= LoadTexture("square_mask.png"));
        material.SetShaderParameter("star_mask", _starMask ??= LoadTexture("star_mask.png"));
        material.SetShaderParameter("gold", gold);
        return material;
    }

    /// <summary>Steam 用 Motiva Sans，没装就退到 Arial；中日韩文字用系统字体。</summary>
    public static Font GetFont(int weight)
    {
        if (!Fonts.TryGetValue(weight, out Font? font))
        {
            SystemFont cjk = CreateFont(weight, "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC");
            SystemFont latin = CreateFont(weight, "Motiva Sans", "Arial", "Helvetica", "Liberation Sans");
            latin.Fallbacks = new Godot.Collections.Array<Font> { cjk };
            Fonts[weight] = font = latin;
        }
        return font;
    }

    public static Texture2D FitIcon(Image source, int size)
    {
        Image image = (Image)source.Duplicate();
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        image.Resize(size, size, Image.Interpolation.Lanczos);
        return ImageTexture.CreateFromImage(image);
    }

    private static SystemFont CreateFont(int weight, params string[] names) => new()
    {
        FontNames = names,
        FontWeight = weight,
        Antialiasing = TextServer.FontAntialiasing.Gray,
        Hinting = TextServer.Hinting.Light,
        SubpixelPositioning = TextServer.SubpixelPositioning.Auto,
        AllowSystemFallback = true
    };

    private static Texture2D LoadTexture(string name)
    {
        Image image = new();
        image.LoadPngFromBuffer(ReadAsset(name));
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    // 逐项对应 Steam 客户端的样式：径向渐变背景、5% 的标志、图标阴影，
    // 稀有成就再加两层外发光和两层反向旋转的锥形渐变光芒。坐标单位是 100% 缩放下的 px。
    private const string CardShader = """
        shader_type canvas_item;

        uniform sampler2D logo : filter_linear_mipmap;
        uniform sampler2D square_mask : filter_linear_mipmap;
        uniform sampler2D star_mask : filter_linear_mipmap;
        uniform bool gold = false;
        uniform float logo_top = -77.0;
        uniform float seconds = 0.0;

        const vec2 CARD = vec2(283.0, 70.0);
        const vec2 ICON_CENTER = vec2(32.0, 35.0);
        const float ICON_HALF = 22.0;

        float erf_approx(float x) {
            float a = abs(x);
            float d = 1.0 + a * (0.278393 + a * (0.230389 + a * (0.000972 + a * 0.078108)));
            d *= d;
            return sign(x) * (1.0 - 1.0 / (d * d));
        }

        // CSS box-shadow：高斯模糊的 sigma 是 blur 的一半
        float box_shadow(vec2 p, float half_size, float blur) {
            float k = 1.0 / (sqrt(2.0) * blur * 0.5);
            vec2 a = vec2(erf_approx((p.x + half_size) * k), erf_approx((p.y + half_size) * k));
            vec2 b = vec2(erf_approx((p.x - half_size) * k), erf_approx((p.y - half_size) * k));
            vec2 c = 0.5 * (a - b);
            return c.x * c.y;
        }

        vec2 unrotate(vec2 p, float angle) {
            float c = cos(angle);
            float s = sin(angle);
            return vec2(c * p.x + s * p.y, -s * p.x + c * p.y);
        }

        float inside(vec2 uv) {
            vec2 e = step(vec2(0.0), uv) * step(uv, vec2(1.0));
            return e.x * e.y;
        }

        // 预乘透明度的锥形渐变，从正上方顺时针
        vec4 conic(vec2 p) {
            const vec3 A = vec3(1.0, 0.851, 0.0);
            const vec3 B = vec3(1.0, 0.7216, 0.3059);
            vec4 dim = vec4(A * 0.1765, 0.1765);
            vec4 lit = vec4(B, 1.0);
            float t = fract(atan(p.x, -p.y) / TAU);
            if (t < 0.06) return mix(dim, vec4(0.0), t / 0.06);
            if (t < 0.10) return mix(vec4(0.0), dim, (t - 0.06) / 0.04);
            if (t < 0.26) return mix(dim, lit, (t - 0.10) / 0.16);
            if (t < 0.35) return mix(lit, dim, (t - 0.26) / 0.09);
            if (t < 0.40) return mix(dim, lit, (t - 0.35) / 0.05);
            if (t < 0.60) return mix(lit, dim, (t - 0.40) / 0.20);
            if (t < 0.82) return mix(dim, lit, (t - 0.60) / 0.22);
            return mix(lit, dim, (t - 0.82) / 0.18);
        }

        void fragment() {
            vec2 px = UV * CARD;

            float shade = clamp(length(UV / vec2(1.5542, 1.0)), 0.0, 1.0);
            vec3 color = mix(vec3(35.0, 38.0, 46.0), vec3(14.0, 20.0, 27.0), shade) / 255.0;

            vec2 logo_uv = (px - vec2(131.6, logo_top)) / 226.4;
            color = mix(color, vec3(150.0 / 255.0), texture(logo, logo_uv).a * inside(logo_uv) * 0.05);

            vec2 p = px - ICON_CENTER;
            float outside_icon = 1.0 - step(max(abs(p.x), abs(p.y)), ICON_HALF);
            if (gold) {
                float star_angle = -seconds * TAU / 18.0;
                vec2 square_uv = p / 61.6 + 0.5;
                vec2 star_p = unrotate(p, star_angle);
                vec2 star_uv = star_p / 86.24 + 0.5;
                float mask = texture(square_mask, square_uv).a * inside(square_uv)
                    * texture(star_mask, star_uv).a * inside(star_uv);
                vec4 rays = conic(unrotate(star_p, seconds * TAU / 6.0)) * mask;
                color = rays.rgb + color * (1.0 - rays.a);

                const vec3 GLOW = vec3(1.0, 0.7216, 0.3059);
                color = mix(color, GLOW, box_shadow(p, ICON_HALF + 1.0, 16.0) * 0.4 * outside_icon);
                color = mix(color, GLOW, box_shadow(p, ICON_HALF + 1.0, 2.0) * 0.6 * outside_icon);
            } else {
                color = mix(color, vec3(0.0), box_shadow(p, ICON_HALF, 3.0) * 0.3333 * outside_icon);
            }
            COLOR = vec4(color, 1.0);
        }
        """;
}
