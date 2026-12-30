using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelHUD.Core;
using SentinelHUD.UI;
using SentinelCore.Configuration;

internal static class NativeUiRenderingTests
{
    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
    private static unsafe void Context(Action test)
    {
        var context = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO(); io.IniFilename = null; io.LogFilename = null;
            io.DisplaySize = new Vector2(1000f, 800f); io.DeltaTime = 1f / 60f;
            io.Fonts.AddFontDefault(); Check(io.Fonts.Build(), "Font atlas failed");
            test();
        }
        finally { ImGui.DestroyContext(context); }
    }

    public static void Commands()
    {
        Context(PartialWindowClipping);
        foreach (var full in new[] { false, true })
        Context(() =>
        {
            var clipper = new NativeUiDrawClipper();
            clipper.Mask.Add(full ? new(0f, 0f, 1000f, 800f) : new(240f, 140f, 350f, 330f));
            if (!full) clipper.Mask.Add(new(300f, 200f, 420f, 360f));
            for (var frame = 0; frame < 3; frame++)
            {
                ImGui.NewFrame(); ImGui.SetNextWindowPos(new(100f, 100f)); ImGui.SetNextWindowSize(new(400f, 300f));
                ImGui.Begin("HUD clipping", ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoSavedSettings);
                var list = ImGui.GetWindowDrawList();
                list.AddRectFilled(new(110f, 110f), new(490f, 390f), 0xFF55AA77, 12f);
                list.AddText(new(120f, 145f), 0xFFFFFFFF, "Health 205,960 100.0%");
                var vertices = Enumerable.Range(0, list.VtxBuffer.Size).Select(i => list.VtxBuffer[i]).ToArray();
                var indices = Enumerable.Range(0, list.IdxBuffer.Size).Select(i => list.IdxBuffer[i]).ToArray();
                ImGui.End();
                Check(clipper.Apply(list), "Expected overlap was not clipped");
                Check(list.IdxBuffer.Size == indices.Length && list.VtxBuffer.Size == vertices.Length, "Clipping duplicated geometry");
                for (var i = 0; i < indices.Length; i++) Check(indices[i] == list.IdxBuffer[i], "Index changed");
                for (var i = 0; i < vertices.Length; i++)
                    Check(vertices[i].Pos == list.VtxBuffer[i].Pos && vertices[i].Col == list.VtxBuffer[i].Col, "Vertex changed");
                var visible = 0;
                foreach (var cmd in list.CmdBuffer)
                {
                    if (cmd.ElemCount == 0) continue;
                    var r = new ScreenRectangle(cmd.ClipRect.X, cmd.ClipRect.Y, cmd.ClipRect.Z, cmd.ClipRect.W);
                    Check(!clipper.Mask.Intersects(r), "Visible command crosses native window");
                    Check((ulong)cmd.IdxOffset + cmd.ElemCount <= (ulong)indices.Length, "Invalid draw range");
                    visible++;
                }
                Check(full ? visible == 0 : visible > 1, "Partial/full occlusion lost visible regions");
                ImGui.Render();
            }
        });
    }

    private static void PartialWindowClipping()
    {
        var io = ImGui.GetIO();
        var clipper = new NativeUiDrawClipper();
        var input = new NativeUiInputPartition();
        foreach (var size in new[] { new Vector2(1280,720), new Vector2(3440,1440), new Vector2(5120,1440) })
        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 2f })
        {
            io.DisplaySize = size;
            io.FontGlobalScale = scale;
            ImGui.NewFrame();
            var viewport = ScreenRectangle.FromPositionSize(Vector2.Zero, size);
            var panel = new ScreenRectangle(0, 0, size.X / 2, size.Y / 2);
            var wrapper = new ScreenRectangle(0, 0, size.X * .875f, size.Y);
            var progress = new ScreenRectangle(size.X / 2 - 160 * scale, size.Y / 2 - 80 * scale,
                size.X / 2 + 160 * scale, size.Y / 2 - 60 * scale);
            Check(NativeUiWindowPolicy.TryBounds(new("Character", true, wrapper, panel, viewport, true),
                viewport, out var region, out _, out _) && region == panel, "Hidden wrapper obscures the bar");
            clipper.Mask.Clear();
            clipper.Mask.Add(region);
            Check(clipper.Mask.Intersects(progress) && !clipper.Mask.FullyCovers(progress), "Partial bar reported as hidden");
            var min = new Vector2(progress.Left, progress.Top);
            var max = new Vector2(progress.Right, progress.Bottom);
            var list = ImGui.GetBackgroundDrawList();
            list.PushClipRect(min, max, true);
            list.AddRectFilled(min, max, 0xFF44EE77);
            list.PopClipRect();
            var regions = input.Split(min, max, clipper.Mask);
            Check(regions.Count == 1 && regions[0] == (progress with { Left = panel.Right }),
                "Input clipped beyond the actual menu");
            Check(clipper.Apply(list), "Partial bar missing its clip");
            var emitted = 0;
            foreach (var cmd in list.CmdBuffer)
            {
                if (cmd.ElemCount == 0) continue;
                emitted++;
                Check(new ScreenRectangle(cmd.ClipRect.X,cmd.ClipRect.Y,cmd.ClipRect.Z,cmd.ClipRect.W) == regions[0],
                    "Drawing and input no longer agree");
            }
            Check(emitted == 1, "Visible bar missing or duplicated");
            ImGui.Render();
        }
    }

    public static void SharedLists() => Context(() =>
    {
        var clipper = new NativeUiDrawClipper(); clipper.Mask.Add(new(200f, 100f, 350f, 300f));
        ImGui.NewFrame();
        var list = ImGui.GetForegroundDrawList();
        list.AddRectFilled(new(20f), new(80f), 0xFFFFFFFF);
        var firstIndex = (uint)list.IdxBuffer.Size;
        var original = list.CmdBuffer[0];
        list.AddRectFilled(new(150f, 120f), new(400f, 350f), 0xFF2277AA);
        Check(clipper.Apply(list, firstIndex), "Shared drawing not clipped");
        Check(list.CmdBuffer[0].ElemCount == firstIndex && list.CmdBuffer[0].ClipRect == original.ClipRect,
            "Earlier foreign geometry was clipped");
        var afterHud = (uint)list.IdxBuffer.Size;
        list.AddRectFilled(new(450f, 100f), new(600f, 250f), 0xFFFFFFFF);
        var suffix = list.CmdBuffer[list.CmdBuffer.Size - 1];
        Check(suffix.IdxOffset == afterHud && suffix.ElemCount > 0 && suffix.ClipRect == original.ClipRect,
            "Later configuration/foreign drawing inherited the HUD mask");
        ImGui.Render();
    });

    public static void HelperCanvas() => Context(() =>
    {
        var viewport = new ScreenRectangle(0f, 0f, 1000f, 800f);
        var panel = new ScreenRectangle(20f, 60f, 550f, 400f);
        var mask = new NativeUiOcclusionMask();
        NativeUiWindowEvidence[] evidence =
        [
            new("InvisibleInputHelper", false, null, viewport, viewport),
            new("FadeMiddleBack", true, viewport, viewport, viewport),
            new("UnknownCanvasFrame", true, viewport, viewport, viewport),
            new("Achievement", true, panel, viewport, viewport),
        ];
        foreach (var item in evidence)
            if (NativeUiWindowPolicy.TryBounds(item, viewport, out var bounds, out _, out _)) mask.Add(bounds);
        Check(mask.Blockers.Count == 1 && mask.Blockers[0] == panel, "Generic helper became a screen-wide blocker");
        var clipper = new NativeUiDrawClipper { Mask = mask };
        var renderer = new ArcHudRenderer();
        var module = new PlayerModuleConfiguration { BarStyle = HudBarStyle.Arc, Width = 320f, ArcHeight = 240f };
        var io = ImGui.GetIO();
        for (var frame = 0; frame < 5; frame++)
        {
            io.AddMousePosEvent(430f, 550f); ImGui.NewFrame();
            ImGui.SetNextWindowPos(new(400f, 290f)); ImGui.SetNextWindowSize(new(320f, 450f));
            ImGui.Begin("Arc behind Achievement", ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoSavedSettings);
            var draw = ImGui.GetWindowDrawList();
            renderer.Draw(module, HudModuleKind.Player, 1f, 1f, 1f, 0f, 1f, true,
                new ArcReadout("Player", "Lv.100", "44,996", "10,000", "", "", "100.0%"),
                Vector4.One, Vector4.One, Vector4.One);
            ImGui.End();
            Check(clipper.Apply(draw), "Expected partial panel overlap was not clipped");
            Check(draw.CmdBuffer.Any(cmd => cmd.ElemCount > 0 && cmd.ClipRect.W > 550f), "Lower visible arc was discarded");
            ActorInputRegionRenderer.Draw("Lower uncovered region", new(410f, 520f), new(460f, 580f), true, false, mask);
            ImGui.Render();
        }
        Check(io.WantCaptureMouse, "Full-screen helper disabled uncovered actor input");
        mask.Clear();
        Check(mask.Blockers.Count == 0 && !mask.Contains(new Vector2(430f, 550f)), "Closing windows left a stale blocker");
    });

    public static void Tracker() => Context(() =>
    {
        var io=ImGui.GetIO();
        var config=new SentinelHUD.Configuration { ShowGoalPins=true };
        var t=config.Tracker.Current();
        var mask=new NativeUiOcclusionMask();
        const string json="""[{"Title":"Example badge","Current":4,"Target":20,"Today":2,"Complete":false}]""";
        var rows=GoalReadout.Decode(json);
        Check(rows.Length==1 && GoalReadout.Decode(json.Replace("20","0")).Length==0 &&
            GoalReadout.Decode(json.Replace("Title","Unknown")).Length==0,"Tracker payload validation failed");
        t.Bars=true;
        var line=GoalReadout.Describe(rows[0],t);
        Check(line.Head=="Example badge" && line.Detail=="4 / 20 · Today +2" && line.Fraction==.2f,"Incorrect measured progress");
        t.Names=t.Progress=t.Daily=false;
        line=GoalReadout.Describe(rows[0],t);
        Check(line.Head=="" && line.Detail=="" && line.Fraction==.2f,"Bar-only display leaked labels");
        t.Names=t.Progress=t.Daily=true;
        var tracker=new GoalReadout(()=>json);
        void Frame(Vector2 p)
        {
            io.AddMousePosEvent(p.X,p.Y);
            ImGui.NewFrame();
            tracker.Draw(config,true,true,mask,pos=>{ t.X=pos.X; t.Y=pos.Y; });
            ImGui.Render();
        }
        void Settle(Vector2 p) { for (int i=0;i<4;i++) Frame(p); }
        Settle(new(80,80));
        var center=tracker.Minimum+tracker.Size*.5f;
        Settle(center);
        Check(!io.WantCaptureMouse,"Locked readout intercepts clicks");
        config.SetHudLock(false);
        Settle(center);
        Check(io.WantCaptureMouse,"Unlocked readout cannot receive a drag");
        io.AddMouseButtonEvent(0,true); Frame(center);
        var dest=center+new Vector2(95,80);
        Frame(dest); io.AddMouseButtonEvent(0,false); Frame(dest);
        Check(t.X>.55f && t.Y>.08f,"Dragging the middle did not move the tracker");
        var before=new Vector2(t.X,t.Y);
        mask.Add(new(dest.X-15,dest.Y-15,dest.X+15,dest.Y+15));
        Settle(dest); Check(!io.WantCaptureMouse,"Input leaked over a native menu");
        io.AddMouseButtonEvent(0,true); Frame(dest); Frame(center);
        io.AddMouseButtonEvent(0,false); Frame(center);
        Check(before==new Vector2(t.X,t.Y),"Native menu click moved the tracker");
        mask.Clear();
        config.SetHudLock(true);
        Settle(dest); Check(!io.WantCaptureMouse,"Re-locking left an active input region");
        var reads=0;
        tracker=new GoalReadout(()=>{ reads++; return null; });
        config.SetHudLock(false);
        config.Tracker.Preview(true,true);
        Settle(dest);
        var midpoint=tracker.Minimum+tracker.Size*.5f;
        Settle(midpoint);
        Check(io.WantCaptureMouse && reads==0,"Explicit sample preview read pins or lost drag region");
        config.Tracker.Preview(false);
        Settle(midpoint);
        Check(!io.WantCaptureMouse && reads>0,"Stopped empty preview still intercepts input");
        config.SetHudLock(true);
        config.Tracker.Preview(true);
        foreach (var theme in SentinelCore.UI.ThemeSpec.BuiltIns)
        foreach (float scale in new[]{1f,1.25f,2f})
        {
            using var preview=SentinelCore.UI.Appearance.Preview(theme);
            t.Compact=scale==1; t.Scale=2; t.TextSize=1.8f;
            io.FontGlobalScale=scale; io.DisplaySize=new(400,200); Settle(new(100,20));
            var end=tracker.Minimum+tracker.Size;
            Check(ImGui.GetDrawData().TotalVtxCount>0 && end.X<=400.1f && end.Y<=200.1f &&
                !io.WantCaptureMouse,"Preview missing, outside screen or interactive");
        }
    });

    public static void Editor() => Context(() =>
    {
        using var configuration = new ConfigurationCoordinator<SentinelHUD.Configuration>(new MemoryStore(),
            () => new() { Locked = false }, value => { HudConfigurationMigrator.Normalize(value); return value; }, saveAfterLoad: false);
        var editor = new HudEditorInteractionRenderer(configuration);
        var mask = new NativeUiOcclusionMask(); mask.Add(new(150f, 100f, 250f, 220f));
        var io = ImGui.GetIO();
        Settle(new(200f, 150f)); Check(!io.WantCaptureMouse, "Editor blocks native window");
        var original = configuration.Current.Player.Layout.AnchorX;
        io.AddMouseButtonEvent(0, true); Frame(new(200f, 150f)); Frame(new(220f, 160f));
        io.AddMouseButtonEvent(0, false); Frame(new(220f, 160f));
        Check(configuration.Current.Player.Layout.AnchorX == original, "Occluded editor drag moved module");
        Settle(new(60f, 60f)); Check(io.WantCaptureMouse, "Visible editor is not draggable");
        io.AddMouseButtonEvent(0, true); Frame(new(60f, 60f)); Frame(new(80f, 80f));
        Check(configuration.Current.Player.Layout.AnchorX != original, "Visible editor drag failed");
        var moved = configuration.Current.Player.Layout.AnchorX;
        Frame(new(200f, 150f)); Frame(new(300f, 250f));
        Check(configuration.Current.Player.Layout.AnchorX == moved, "Editor drag resumed through native window");
        io.AddMouseButtonEvent(0, false); Frame(new(300f, 250f));
        var width = configuration.Current.Player.Width;
        Settle(new(355f, 60f)); io.AddMouseButtonEvent(0, true); Frame(new(355f, 60f)); Frame(new(375f, 60f));
        io.AddMouseButtonEvent(0, false); Frame(new(375f, 60f));
        Check(configuration.Current.Player.Width > width, "Visible original editor edge did not resize");
        mask.Clear(); Settle(new(200f, 150f)); Check(io.WantCaptureMouse, "Editor retained native window hole");

        void Settle(Vector2 p) { for (var i = 0; i < 4; i++) Frame(p); }
        void Frame(Vector2 p)
        {
            io.AddMousePosEvent(p.X, p.Y); ImGui.NewFrame(); editor.BeginFrame();
            editor.Register(HudModuleKind.Player, new(40f, 40f), new(360f, 280f), configuration.Current.Player.Width, 22f, 2);
            editor.Draw(mask); ImGui.Render();
        }
    });
    private sealed class MemoryStore : IConfigurationStore<SentinelHUD.Configuration>
    {
        public SentinelHUD.Configuration? Load() => null;
        public void Save(SentinelHUD.Configuration configuration) { }
    }

    public static void Input() => Context(() =>
    {
        var mask = new NativeUiOcclusionMask(); mask.Add(new(150f, 100f, 250f, 220f));
        var io = ImGui.GetIO(); var clicks = 0; var rightClicks = 0;
        var fractional = new NativeUiOcclusionMask(); fractional.Add(new(40.25f, 40f, 360f, 280f));
        var partition = new NativeUiInputPartition();
        Check(partition.Split(new(40f, 40f), new(360f, 280f), fractional).Count == 0,
            "Subpixel input fragment can expand back into native window");
        Settle(new(60f, 60f)); Check(io.WantCaptureMouse, "Visible actor region is not interactive");
        io.AddMouseButtonEvent(0, true); Frame(new(60f, 60f));
        io.AddMouseButtonEvent(0, false); Frame(new(60f, 60f));
        Check(clicks == 1, "Uncovered actor click failed");
        Settle(new(200f, 150f)); Check(!io.WantCaptureMouse, "Native window is blocked by invisible HUD rectangle");
        io.AddMouseButtonEvent(0, true); Frame(new(200f, 150f));
        io.AddMouseButtonEvent(0, false); Frame(new(200f, 150f));
        io.AddMouseButtonEvent(1, true); Frame(new(200f, 150f));
        io.AddMouseButtonEvent(1, false); Frame(new(200f, 150f));
        Check(clicks == 1 && rightClicks == 0, "Occluded region delivered actor action");
        mask.Clear(); Settle(new(200f, 150f)); Check(io.WantCaptureMouse, "Closing native window left stale input hole");
        io.AddMouseButtonEvent(1, true); Frame(new(200f, 150f));
        io.AddMouseButtonEvent(1, false); Frame(new(200f, 150f));
        Check(rightClicks == 1, "Native actor context interaction did not return");

        void Settle(Vector2 point) { for (var i = 0; i < 4; i++) Frame(point); }
        void Frame(Vector2 point)
        {
            io.AddMousePosEvent(point.X, point.Y); ImGui.NewFrame();
            var clicked = ActorInputRegionRenderer.Draw("Occluded interaction", new(40f, 40f), new(360f, 280f), true, false, mask);
            if (clicked.Left) clicks++; if (clicked.Right) rightClicks++;
            ImGui.Render();
        }
    });
}
