using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

// Draw in the existing module list so native-window clipping still applies.
// Clip the same rounded track for every span so narrow fills stay proportional.
internal static class PrismMeter
{
    public static void Draw(ImDrawListPtr draw, Vector2 min, Vector2 max, PrismBarPalette palette,
        ShieldBarLayout spans, Vector4 primary, Vector4 secondary, float opacity)
    {
        var size = max - min;
        if (size.X < 2f || size.Y < 2f || opacity <= 0f) return;
        var radius = Math.Min(size.Y, size.X) * .49f;
        uint Colour(Vector4 colour, float factor) =>
            ImGui.ColorConvertFloat4ToU32(colour with { W = colour.W * factor * opacity });

        draw.AddRectFilled(min, max, Colour(palette.Track, .96f), radius);
        Span(0f, spans.HealthEnd, primary);
        Span(spans.ShieldOverlayStart, spans.ShieldExtensionEnd, secondary);
        draw.AddRect(min, max, Colour(palette.Rim, .78f), radius);

        void Span(float begin, float end, Vector4 colour)
        {
            if (end <= begin || colour.W <= 0f) return;
            draw.PushClipRect(min + new Vector2(size.X * begin, 0f),
                new Vector2(min.X + size.X * end, max.Y), true);
            try
            {
                draw.AddRectFilled(min, max, Colour(colour, 1f), radius);
                var shine = new Vector4(1, 1, 1, colour.W);
                if (palette.Quality > 0)
                {
                    var shadow = new Vector4(.01f, .02f, .06f, colour.W);
                    draw.AddRectFilled(min + new Vector2(0f, size.Y * .56f), max, Colour(shadow, .24f), radius);
                    draw.AddRectFilled(min + new Vector2(radius * .28f, size.Y * .08f),
                        max - new Vector2(radius * .28f, size.Y * .54f), Colour(shine, .22f), radius);
                }
                draw.AddRectFilled(min + new Vector2(radius * .62f, size.Y * .13f),
                    max - new Vector2(radius * .62f, size.Y * .76f), Colour(shine, .4f), radius);
            }
            finally { draw.PopClipRect(); }
        }
    }
}
