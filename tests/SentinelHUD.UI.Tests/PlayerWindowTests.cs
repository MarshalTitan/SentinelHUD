using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.UI;

internal static partial class Program
{
    private static void TestPlayerWindows() => InContext(() =>
    {
        var io = ImGui.GetIO();
        var player = HudConfigurationDefaults.CreatePlayer();
        player.Width = 320;
        player.ArcHeight = 240;
        player.ShowExperience = true;
        var renderer = new ArcHudRenderer();
        var clipper = new NativeUiDrawClipper();
        var xp = ExperienceGauge.Read(23,23,4600,10000,1200)!.Value;
        var cast = CastSnapshot.Create(1,true,10,1,1.2f,2f);
        int frames=0;
        foreach (var (width,height,scale) in new[]{(1280,720,1f),(1920,1080,1.25f),(3440,1440,1.5f),(5120,1440,2f)})
        foreach (var style in new[]{HudBarStyle.Standard,HudBarStyle.Arc})
        foreach (var opacity in new[]{0f,.25f,.5f,.75f,1f})
        foreach (bool prism in new[]{false,true})
        {
            io.DisplaySize = new Vector2(width,height);
            io.FontGlobalScale = scale;
            player.BarStyle = style;
            var before = JsonSerializer.Serialize(player);
            var selected = HudStudio.Resolve(new HudLook { Opacity=opacity,Enabled=false },true,prism,true,prism?TestFinish:null);
            Check(selected.AllowHud && !selected.UsePrism,"Automatic suppressed the replacement");
            var look = selected.Look;
            for(int pass=0;pass<4;pass++)
            {
                ImGui.NewFrame();
                var origin = new Vector2(66,46);
                ImGui.SetNextWindowPos(origin,ImGuiCond.Always);
                ImGui.SetNextWindowSize(new Vector2(player.Width,0f),ImGuiCond.Always);
                ImGui.SetNextWindowBgAlpha(opacity);
                var began = ImGui.Begin("Player##SentinelHUD-Player",ImGuiWindowFlags.AlwaysAutoResize |
                    ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar |
                    ImGuiWindowFlags.NoSavedSettings | (style==HudBarStyle.Arc ? ImGuiWindowFlags.NoBackground : 0));
                var draw=ImGui.GetWindowDrawList();
                var start = draw.IdxBuffer.Size;
                void Meter(float progress, Vector4 colour)
                {
                    var pos = ImGui.GetCursorScreenPos();
                    var size = new Vector2(260,20);
                    ImGui.Dummy(size);
                    var count = draw.IdxBuffer.Size;
                    PrismMeter.Draw(draw,pos,pos+size,PrismMeter.Standard,ShieldBarPolicy.Calculate(progress,0),
                        colour,Vector4.Zero,.92f,look);
                    Check(draw.IdxBuffer.Size>count,"Meter emitted no visible artwork");
                }
                if (style==HudBarStyle.Arc)
                    renderer.Draw(player,HudModuleKind.Player,scale,.92f,.82f,0f,.74f,true,
                        new ArcReadout("Player","Job","82","74","","","82%","74%","100"),
                        Vector4.One,Vector4.One,Vector4.Zero,look:look);
                else
                {
                    Meter(.82f,Vector4.One);
                    Meter(.74f,Vector4.One);
                }
                Check(draw.IdxBuffer.Size>start,"Player display was empty");
                Meter(xp.Fraction,Vector4.One);
                Meter(cast.Progress,Vector4.One);
                var bounds = ScreenRectangle.FromPositionSize(ImGui.GetWindowPos(),ImGui.GetWindowSize());
                ImGui.End();
                clipper.Mask.Clear();
                if (pass==2)
                {
                    clipper.Mask.Add(new ScreenRectangle(0,0,width,68));
                    Check(clipper.Apply(draw) && !clipper.Mask.FullyCovers(bounds),"Partial overlap hid player");
                }
                if (pass>=2)
                {
                    Check(began && bounds.Width==player.Width && bounds.Height>70 && bounds.Bottom<=height,
                        "Player footprint failed to converge in the viewport");
                    var state = PlayerVisibility.Result(began,draw.IdxBuffer.Size>start,true,false,
                        clipper.Mask.Intersects(bounds),false);
                    Check(state==(pass==2 ? BarState.Clipped : BarState.Rendered),"Stale clip after closing a menu");
                }
                ImGui.Render();
                frames++;
            }
            Check(before==JsonSerializer.Serialize(player),"The display changed a saved layout");
        }
        Console.WriteLine($"PASS {frames} player window frames at four display sizes, five opacities, both styles and Prism presence states");
    });
}
