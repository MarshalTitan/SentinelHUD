using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD;
using SentinelHUD.Core;
using SentinelHUD.UI;

internal static partial class Program
{
    private static unsafe void TestEmbeddedThemes() => InContext(() =>
    {
        var config = Configuration.CreateNew();
        config.Design.TextScale = 1.31f;
        config.Appearance.ConfigurationTheme = ConfigurationWindowTheme.SentinelModern;
        var saved = JsonSerializer.Serialize(config);
        var io = ImGui.GetIO();
        io.AddMousePosEvent(-200, -200);
        var ctx = ImGui.GetCurrentContext();
        var custom = ThemeSpec.LiquidCrystal with
        {
            Accent = 0xec9730, Toggle = 0xd256cd, BackgroundOpacity = .63f, InterfaceScale = 1.1f
        };

        // Recreate the window state as on reload. A cold inspector must work without
        // ever calling the standalone PreDraw path. Also seed deliberately stale layouts.
        foreach (var first in new[] { "Prism", "Hub", "HUD" })
        {
            using var shell = new SentinelModernMotion();
            using var controls = new HudControlTheme(shell);
            if (first == "HUD") controls.PrepareWindow(config.Appearance.ConfigurationTheme);
            foreach (var (layout, useCustom) in new[] { (2, false), (1, false), (0, false), (2, true), (2, false) })
            {
                var hostName = first == "Hub" ? "Hub" : "Prism";
                var scale = hostName == "Prism" ? .86f : 1f;
                io.FontGlobalScale = first == "HUD" ? 1.5f : 1f;
                var prior = (controls.Modern, controls.Obsidian);
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(new Vector2(40, 40));
                ImGui.SetNextWindowSize(new Vector2(940, 770));
                using (useCustom ? Appearance.Preview(custom) : default)
                using (layout == 2 ? ObsidianStyle.Push(new() { TextScale = 1.08f }, panelScale: scale) : default)
                using (var style = new SentinelModernStyleScope())
                {
                    if (layout != 0) style.PushAppShell(ObsidianStyle.Scale);
                    ImGui.Begin(hostName);
                    try
                    {
                        using var opacity = SentinelWindowOpacity.PushForeground(.76f);
                        using var publication = EmbeddedTheme.Publish(layout, reducedMotion: true);
                        var hostScale = ObsidianStyle.Scale;
                        var track = ImGui.GetColorU32(layout == 2
                            ? Obsidian.Color(useCustom ? custom.Toggle : Obsidian.Mint)
                            : SentinelModernPalette.Accent);
                        var title = ImGui.GetColorU32(SentinelThemePalette.SurfaceRaised);
                        var slider = ImGui.GetColorU32(ImGuiCol.SliderGrab);
                        var field = ImGui.GetColorU32(ImGuiCol.FrameBg);
                        var border = ImGui.GetColorU32(SentinelWindowOpacity.Background(SentinelThemePalette.Border));
                        var stack = (ctx.StyleVarStack.Size, ctx.ColorStack.Size, ctx.FontStack.Size,
                            ctx.CurrentWindowStack.Size, ImGui.GetID("sentinel"));
                        // Simulate the receiver's private palette disagreeing with the host.
                        using var owner = Appearance.Preview(ThemeSpec.BuiltIns[4]);
                        Check(controls.Inspect("parameters", config, null, false, id =>
                        {
                            Check(id == "parameters" && controls.Inspecting, "Missing inspector state");
                            Check(controls.Modern == (layout > 0) && controls.Obsidian == (layout >= 2) &&
                                ObsidianStyle.Active == controls.Obsidian, "Inspector used a stale layout");
                            Check(controls.Scale == hostScale && controls.Motion.ReducedMotion &&
                                controls.Motion != shell, "Inspector did not inherit scale or motion");
                            Check(!controls.Inspect(id, config, null, false, _ => throw new Exception()),
                                "Reentrant inspector succeeded");
                            if (!controls.Modern) return;

                            var start = ImGui.GetWindowDrawList().VtxBuffer.Size;
                            SentinelModernControls.CollapsingSection("Visibility");
                            Check(HasColour(start, title), "Section title used another theme");
                            start = ImGui.GetWindowDrawList().VtxBuffer.Size;
                            bool painted = false;
                            SentinelModernSettingsRow.Draw("visibility", "Enable module", null, () =>
                            {
                                var firstVertex = ImGui.GetWindowDrawList().VtxBuffer.Size;
                                var enabled = true;
                                controls.DrawSwitch("Enable module", ref enabled);
                                painted = HasColour(firstVertex, track);
                            }, 100f, controls.Scale);
                            Check(painted, "Enabled HUD switch did not use the host track colour");
                            if (controls.Obsidian)
                                Check(HasColour(start, border), "Obsidian row used a tinted border or wrong opacity");

                            start = ImGui.GetWindowDrawList().VtxBuffer.Size;
                            var amount = .7f;
                            ImGui.SliderFloat("Opacity", ref amount, 0f, 1f);
                            Check(HasColour(start, slider), "Slider thumb lost the host colour");
                            start = ImGui.GetWindowDrawList().VtxBuffer.Size;
                            var mode = 1;
                            string[] choices = ["Standard", "Curved / Arc"];
                            ImGui.Combo("Layout style", ref mode, choices, choices.Length);
                            Check(HasColour(start, field), "Dropdown lost the host background");
                        }), "Inspector rejected a valid draw");
                        Check(stack == (ctx.StyleVarStack.Size, ctx.ColorStack.Size, ctx.FontStack.Size,
                            ctx.CurrentWindowStack.Size, ImGui.GetID("sentinel")), "Inspector changed the host stacks");
                        Check(!controls.Inspecting && prior == (controls.Modern, controls.Obsidian) &&
                            controls.Motion == shell && !shell.ReducedMotion && Appearance.Current == ThemeSpec.BuiltIns[4],
                            "Host appearance leaked into the HUD window");
                    }
                    finally { ImGui.End(); }
                }
                ImGui.Render();
                controls.PrepareWindow(layout == 1 ? ConfigurationWindowTheme.Classic : ConfigurationWindowTheme.Obsidian);
            }
        }

        // No publication: local Studio and older hosts must fall back safely, even
        // when the save says Modern 2 but a local Obsidian style is already active.
        using var localMotion = new SentinelModernMotion();
        using var local = new HudControlTheme(localMotion);
        ImGui.NewFrame();
        ImGui.Begin("Local HUD");
        try
        {
            using (ObsidianStyle.Push(config.Design))
                local.Inspect("target", config, null, false, _ => Check(local.Obsidian,
                    "Active local Obsidian scope was replaced by saved Modern 2"));
            using (Appearance.Preview(ThemeSpec.LiquidCrystal))
            {
                var before = ImGui.GetID("scope");
                try
                {
                    local.Inspect("target", config, null, true, _ =>
                    {
                        Check(ObsidianStyle.Active && local.Obsidian && local.Motion.ReducedMotion,
                            "Legacy host did not initialize a cold HUD inspector");
                        throw new OperationCanceledException();
                    });
                    throw new InvalidOperationException("Inspector swallowed a draw error");
                }
                catch (OperationCanceledException) { }
                Check(!ObsidianStyle.Active && !local.Inspecting && before == ImGui.GetID("scope"),
                    "Inspector leaked a style or ID after an exception");
            }
        }
        finally { ImGui.End(); }
        ImGui.Render();
        Check(saved == JsonSerializer.Serialize(config), "Inspecting changed HUD preferences");
    });

    private static bool HasColour(int start, uint expected)
    {
        var vertices = ImGui.GetWindowDrawList().VtxBuffer;
        for (var i = start; i < vertices.Size; i++)
            if (vertices[i].Col == expected) return true;
        return false;
    }
}
