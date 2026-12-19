using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;

namespace SentinelHUD.UI;

// This is a passive drawing on the HUD's existing clipped background layer.
// No extra windows, inputs, persisted provider data or dependency on Goals.
internal sealed class GoalReadout(Func<string?> read)
{
    private string cached = "";
    private long nextRead;

    internal string Sample(bool enabled, long now)
    {
        if (!enabled)
        {
            cached = "";
            nextRead = 0;
        }
        else if (now >= nextRead)
        {
            nextRead = now + 1000;
            try
            {
                var response = read();
                cached = response is { Length: > 0 and <= 160 }
                    && response.Count(ch => ch == '\n') <= 1
                    && !response.Any(ch => char.IsControl(ch) && ch != '\n')
                    ? response : "";
            }
            catch { cached = ""; }
        }
        return cached;
    }

    internal void Draw(Configuration settings, bool visible, bool obsidian)
    {
        var text = Sample(visible && settings.ShowGoalPins, Environment.TickCount64);
        if (text.Length == 0) return;
        var viewport = ImGui.GetMainViewport();
        var draw = ImGui.GetBackgroundDrawList();
        float scale = Math.Clamp(settings.GlobalScale, .65f, 1.75f);
        var measured = ImGui.CalcTextSize(text);
        var size = measured * scale + new Vector2(32, 18) * scale;
        if (size.X > viewport.WorkSize.X - 12 || size.Y > viewport.WorkSize.Y - 12) return;
        var min = viewport.WorkPos + new Vector2(MathF.Round((viewport.WorkSize.X - size.X) / 2), 12);
        var max = min + size;
        float opacity = Math.Clamp(settings.GlobalOpacity, .2f, 1f);
        draw.AddRectFilled(min, max, Obsidian.Paint(Obsidian.Panel, .91f * opacity), 7 * scale);
        draw.AddRect(min, max, Obsidian.Paint(obsidian ? Obsidian.Mint : Obsidian.Gold, .7f * opacity), 7 * scale);
        draw.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, min + new Vector2(16, 9) * scale,
            Obsidian.Paint(Obsidian.Ink, opacity), text);
    }
}
