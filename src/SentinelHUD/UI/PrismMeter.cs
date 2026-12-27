using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

// Draw in the module list so native-window clipping still applies. A shared
// finish is resolved only at draw time. Keep the saved HUD palette untouched.
internal static class PrismMeter
{
    public static readonly PrismBarPalette Standard = new(new(.045f, .05f, .065f, .92f),
        new(0f, 0f, 0f, .63f), default, default, default, -1);

    public static Vector4 ColourOr(uint? packed, Vector4 fallback) => packed is uint c
        ? new Vector4(c & 255, (c >> 8) & 255, (c >> 16) & 255, c >> 24) / 255f
        : fallback;

    public static bool HasFinish(HudLook? look) => look != null && (look.Background != null ||
        look.Border != null || look.Thickness != null || look.Rounding != null || look.Glass != null ||
        look.Frost != null || look.Gradient != null || look.Glow != null || look.Opacity != null);

    public static Vector4 Frost(Vector4 track, HudLook? look) => Vector4.Lerp(track,
        new(.93f, .97f, 1f, track.W), (look?.Frost ?? 0f) * .32f);

    public static void Draw(ImDrawListPtr draw, Vector2 min, Vector2 max, PrismBarPalette palette,
        ShieldBarLayout spans, Vector4 primary, Vector4 secondary, float opacity,
        HudLook? look = null, float globalOpacity = 1f)
    {
        var size = max - min;
        if (size.X < 2f || size.Y < 2f || opacity <= 0f) return;
        var linked = palette.Quality >= 0;
        var limit = Math.Min(size.Y, size.X) * .49f;
        var radius = Math.Min(limit, look?.Rounding ?? (linked ? limit : 2f));
        var track = Frost(ColourOr(look?.Background, palette.Track), look);
        var rim = ColourOr(look?.Border, palette.Rim);
        var thickness = look?.Thickness ?? 1f;
        var glass = look?.Glass ?? (linked ? 1f : 0f);
        var gradient = look?.Gradient ?? (palette.Quality > 0 ? 1f : 0f);
        uint Colour(Vector4 colour, float factor) =>
            ImGui.ColorConvertFloat4ToU32(colour with { W = colour.W * factor * opacity });

        // Background transparency must never hide the live value or shield.
        var alpha = look?.Opacity is float a ? a * globalOpacity : opacity;
        draw.AddRectFilled(min, max, ImGui.ColorConvertFloat4ToU32(track with
            { W = track.W * alpha * (linked && look?.Background == null ? .96f : 1f) }), radius);
        Span(0f, spans.HealthEnd, primary);
        Span(spans.ShieldOverlayStart, spans.ShieldExtensionEnd, secondary);
        if (look?.Glow is > 0f)
            draw.AddRect(min, max, Colour(rim, look.Glow.Value * .25f), radius, ImDrawFlags.None, thickness + 3f);
        if (thickness > 0f)
            draw.AddRect(min, max, Colour(rim, linked && look?.Border == null ? .78f : 1f),
                radius, ImDrawFlags.None, thickness);

        void Span(float begin, float end, Vector4 colour)
        {
            if (end <= begin || colour.W <= 0f) return;
            draw.PushClipRect(min + new Vector2(size.X * begin, 0f),
                new Vector2(min.X + size.X * end, max.Y), true);
            try
            {
                draw.AddRectFilled(min, max, Colour(colour, 1f), radius);
                var shine = new Vector4(1, 1, 1, colour.W);
                if (gradient > 0f)
                {
                    var shadow = new Vector4(.01f, .02f, .06f, colour.W);
                    draw.AddRectFilled(min + new Vector2(0f, size.Y * .56f), max,
                        Colour(shadow, .24f * gradient), radius);
                    draw.AddRectFilled(min + new Vector2(radius * .28f, size.Y * .08f),
                        max - new Vector2(radius * .28f, size.Y * .54f), Colour(shine, .22f * gradient), radius);
                }
                if (glass > 0f)
                    draw.AddRectFilled(min + new Vector2(radius * .62f, size.Y * .13f),
                        max - new Vector2(radius * .62f, size.Y * .76f), Colour(shine, .4f * glass), radius);
            }
            finally { draw.PopClipRect(); }
        }
    }
}
