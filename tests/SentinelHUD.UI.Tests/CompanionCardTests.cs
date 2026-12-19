using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.UI;

internal static class CompanionCardTests
{
    public static void Run()
    {
        foreach (var (width, scale) in new[] { (300f, 1f), (720f, 1.25f), (1400f, 2f) })
            Program.InContext(() => Verify(width, scale));
    }

    private static void Verify(float width, float scale)
    {
        var live = SentinelEcosystemRegistry.Resolve(
            [new("SRankSentinel", true, "1.0", true), new("SentinelRelay", false, "1.1")]);
        var unloaded = SentinelEcosystemRegistry.Resolve([new("SRankSentinel", false, "1.0")]);
        SentinelPluginStatus? result = null;
        var cards = new CompanionCards(status => result = status);
        var io = ImGui.GetIO();
        io.AddMousePosEvent(-100, -100);
        Frame(live, true, true);
        var button = Frame(live, true, true);
        io.AddMousePosEvent(button.X, button.Y);
        Frame(live, true, true, true);
        io.AddMouseButtonEvent(0, true);
        Frame(live, true, true, true);
        io.AddMouseButtonEvent(0, false);
        Frame(live, true, true, true);
        if (result != live[0]) throw new InvalidOperationException("Settings action opened the wrong plugin.");
        io.AddMousePosEvent(-100, -100);
        Frame(live, false, false);
        Frame(unloaded, true, false);
        Frame(live, true, true);

        Vector2 Frame(IReadOnlyList<SentinelPluginStatus> snapshot, bool available, bool loaded, bool hover = false)
        {
            ImGui.NewFrame();
            ImGui.SetNextWindowPos(new Vector2(50f));
            ImGui.SetNextWindowSize(new Vector2(width, 1800f));
            Vector2 centre;
            using (ObsidianStyle.Push(null, panelScale: scale))
            {
                ImGui.Begin("Plugins", ImGuiWindowFlags.NoSavedSettings);
                cards.Draw(snapshot, available, scale);
                var vertices = ImGui.GetWindowDrawList().VtxBuffer;
                var emerald = false;
                var neutral = false;
                var settings = Obsidian.Paint(0x20483c);
                var first = new Vector2(float.MaxValue);
                var last = Vector2.Zero;
                for (var i = 0; i < vertices.Size; ++i)
                {
                    var point = vertices[i];
                    if (point.Col == Obsidian.Paint(0x3b1e23))
                        throw new InvalidOperationException("An optional companion appeared required.");
                    emerald |= point.Col == Obsidian.Paint(0x12362c);
                    neutral |= point.Col == Obsidian.Paint(0x1b1d1f);
                    if (point.Col != settings) continue;
                    first = Vector2.Min(first, point.Pos);
                    last = Vector2.Max(last, point.Pos);
                }
                ImGui.End();
                if (!hover && (!neutral || emerald != loaded || (last.X > 0) != loaded))
                    throw new InvalidOperationException("Unexpected live, disabled or stale companion colors and actions.");
                centre = (first + last) / 2;
            }
            ImGui.Render();
            return centre;
        }
    }
}
