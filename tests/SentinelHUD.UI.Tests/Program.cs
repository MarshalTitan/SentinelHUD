using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.UI;

internal static partial class Program
{
    private static int passed;
    private static readonly Vector2 Position = new(145f, 95f);

    public static int Main()
    {
        var dalamud = Environment.GetEnvironmentVariable("DALAMUD_HOME")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "XIVLauncher", "addon", "Hooks", "dev");
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(dalamud, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        try
        {
            Test("wide/medium/narrow Modern minimize geometry at three UI scales", TestGeometry);
            Test("Core pointer minimize/expand/close controls", TestPointerControls);
            Test("Core keyboard restore control", () => TestNavigation(ImGuiKey.Space));
            Test("Core controller restore control", () => TestNavigation(ImGuiKey.GamepadFaceDown));
            Test("minimized reload and command reopening restore expanded dimensions", TestReload);
            Test("minimized Core header dragging retains expanded size", TestDragging);
            Test("Classic native collapse and theme switching retain geometry", TestClassic);
            Test("Embedded HUD themes, control colours, first-open order and restoration", TestEmbeddedThemes);
            Test("Player windows, casts, XP, arc and automatic fallback", TestPlayerWindows);
            Test("Shared HUD ownership, material overrides and fallback", TestSharedHud);
            Test("Prism meter rendering and proportional clipped fills", TestPrismMeters);
            Test("arc paths, shields and wrapped text render at three widths/scales", TestArcRendering);
            Test("arc upper totals, lower values and independent text scaling", TestArcResourceText);
            Test("arc islands pass empty space through and preserve bar clicks", TestArcInputs);
            Test("currency compact/full layouts wrap at narrow widths", TestCurrencyLayouts);
            Test("optional companion cards, discovery changes and actions", CompanionCardTests.Run);
            Test("goal tracker motion, preview, native cutouts and click-through", NativeUiRenderingTests.Tracker);
            Test("opt-in goal pins are bounded and reset when unavailable", TestGoalPins);
            Test("native omen ABI memory validation and colour restoration", EncounterInteropTests.Memory);
            Test("Splatoon public API mapping, lifetime and scoped removal", EncounterInteropTests.SplatoonContract);
            Test("native-window scissors preserve geometry and partial visibility", NativeUiRenderingTests.Commands);
            Test("native-window shared-list clipping preserves foreign drawing", NativeUiRenderingTests.SharedLists);
            Test("native-window input priority and restored interaction", NativeUiRenderingTests.Input);
            Test("native-window editor drag resize and input priority", NativeUiRenderingTests.Editor);
            Test("full-screen helper canvases cannot hide lower arc or input", NativeUiRenderingTests.HelperCanvas);
            Test("Obsidian defaults, configuration migration and theme round trips", TestThemes);
            Test("Dalamud JSON save/reload preserves disabled currencies, empty selection and custom order", CurrencyConfigPersistenceTests.Run);
            Console.WriteLine($"{passed} HUD UI and configuration test groups passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static void TestThemes()
    {
        var config = SentinelHUD.Configuration.CreateNew();
        if (config.Appearance.ConfigurationTheme != ConfigurationWindowTheme.Obsidian)
            throw new InvalidOperationException("New installations must use Obsidian.");

        config.Design.TextScale = 1.28f;
        config.Design.IconRail = true;
        config.Appearance.WindowOpacity = .66f;
        config.Appearance.PlayerHealth.Red = .83f;
        config.Appearance.FollowPrismHp = config.Appearance.FollowPrismXp = true;
        config.Player.ShowExperience = true;
        config.Appearance.Experience.Alpha = .56f;
        var glass = ThemeSpec.LiquidCrystal;
        Check(ThemeSpec.TryImport(glass.Export(), out var loaded) && loaded == glass,
            "The Hub Liquid Crystal payload must round trip.");
        InContext(() =>
        {
            using var shell = new SentinelModernStyleScope();
            foreach (var saved in Enum.GetValues<ConfigurationWindowTheme>())
            {
                config.Appearance.ConfigurationTheme = saved;
                using (Appearance.Preview(loaded))
                {
                    var choice = Appearance.Resolve((int)saved);
                    Check(choice == Obsidian.Theme && Appearance.Caption == ThemeSpec.LiquidCrystalName,
                        "Liquid Crystal must use the shared custom window.");
                    ImGui.NewFrame();
                    using (ObsidianStyle.Push(config.Design))
                    {
                        shell.PushAppShell(1f);
                        ImGui.Begin("HUD appearance");
                        Check(!ObsidianStyle.SelectTheme(ref choice), "Opening the selector changed the theme.");
                        ImGui.End();
                        shell.Pop();
                    }
                    ImGui.Render();
                }
                Check(Appearance.Resolve((int)saved) == (int)saved && config.Appearance.ConfigurationTheme == saved,
                    "A shared appearance preview changed the local theme.");
            }
        });
        foreach (var theme in Enum.GetValues<ConfigurationWindowTheme>())
        {
            config.Appearance.ConfigurationTheme = theme;
            var typed = Newtonsoft.Json.JsonConvert.DeserializeObject<SentinelHUD.Configuration>(
                Newtonsoft.Json.JsonConvert.SerializeObject(config))!;
            var fallback = JsonSerializer.Deserialize<SentinelHUD.Configuration>(JsonSerializer.Serialize(config))!;
            foreach (var read in new[] { typed, fallback })
            {
                HudConfigurationMigrator.Normalize(read);
                if (read.Appearance.ConfigurationTheme != theme || read.Design.TextScale != 1.28f ||
                    !read.Design.IconRail || read.Appearance.WindowOpacity != .66f ||
                    read.Appearance.PlayerHealth.Red != .83f || !read.Appearance.FollowPrismHp ||
                    read.Appearance.FollowPrismMp || !read.Appearance.FollowPrismXp ||
                    !read.Player.ShowExperience || read.Appearance.Experience.Alpha != .56f)
                    throw new InvalidOperationException("Changing themes lost saved appearance settings.");
            }
        }
    }

    private static void Test(string name, Action run)
    {
        run();
        passed++;
        Console.WriteLine("PASS: " + name);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static unsafe void InContext(Action run)
    {
        var context = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.IniFilename = null;
            io.LogFilename = null;
            io.DisplaySize = new Vector2(3000f, 2400f);
            io.DeltaTime = 1f / 60f;
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard | ImGuiConfigFlags.NavEnableGamepad;
            io.BackendFlags |= ImGuiBackendFlags.HasGamepad;
            io.Fonts.AddFontDefault();
            Check(io.Fonts.Build(), "Font atlas did not build.");
            run();
        }
        finally { ImGui.DestroyContext(context); }
    }

    private static unsafe ImGuiWindowPtr FindWindow(string name, string? child = null)
    {
        var windows = ImGui.GetCurrentContext().Windows;
        for (var index = 0; index < windows.Size; index++)
        {
            var window = windows[index];
            var title = Marshal.PtrToStringUTF8((nint)window.Name)!;
            if (child is null ? title == name : title.StartsWith(name + "/", StringComparison.Ordinal) && title.Contains(child))
                return window;
        }
        throw new InvalidOperationException("Missing native window: " + name + "/" + child);
    }

    private static readonly HudLook TestFinish = new()
    {
        Background = 0xD0201100, Foreground = 0xFF41CE86, Text = 0xFFEEEEFF, Border = 0xFFF84280,
        Glass = .8f, Frost = .4f, Glow = .3f, Gradient = .6f, Thickness = 2, Rounding = 4, Opacity = .55f,
    };

    private static void TestSharedHud()
    {
        foreach (var mode in Enum.GetValues<HudMode>())
        foreach (var prismReady in new[] { true, false })
        foreach (var hudActive in new[] { true, false })
        {
            var saved = new HudLook { Mode = mode, Foreground = 0xFF873D28 };
            var decision = HudStudio.Resolve(saved, hudActive, prismReady, true, prismReady ? TestFinish : null);
            Check(decision.AllowHud == (mode is HudMode.Automatic or HudMode.Hud or HudMode.Combined),
                "Incorrect replacement permission.");
            Check(decision.UsePrism == (prismReady && mode != HudMode.Native && !(hudActive && decision.AllowHud)),
                "Native and replacement styles were both active, or fallback was lost.");
            Check(decision.Look.Foreground == saved.Foreground && saved.Border == null,
                "Shared palette overwrote a saved override.");
            if (mode == HudMode.Combined && prismReady && hudActive)
                Check(decision.Look.Border == TestFinish.Border, "Combined mode missed its palette.");
        }
        Check(!PrismMeter.HasFinish(new()) && PrismMeter.HasFinish(TestFinish),
            "An unconfigured resource lost its saved style.");
        Check(PrismMeter.ColourOr(null, Vector4.UnitX) == Vector4.UnitX &&
            PrismMeter.ColourOr(0xFF0000FF, Vector4.Zero) == new Vector4(1, 0, 0, 1), "ABGR conversion failed.");
        InContext(() =>
        {
            ImGui.NewFrame();
            ImGui.SetNextWindowSize(new Vector2(520f, 420f));
            ImGui.Begin("Shared HUD finishes", ImGuiWindowFlags.NoSavedSettings);
            var draw = ImGui.GetWindowDrawList();
            var pos = ImGui.GetCursorScreenPos();
            foreach (var look in new[] { TestFinish, TestFinish with { Opacity = 0f, Thickness = 0f, Glass = 0f } })
            {
                var count = draw.VtxBuffer.Size;
                PrismMeter.Draw(draw, pos, pos + new Vector2(260, 20), PrismMeter.Standard,
                    ShieldBarPolicy.Calculate(.4f, .25f), Vector4.One, Vector4.UnitW, 1f, look);
                Check(draw.VtxBuffer.Size > count, "Transparent background suppressed the live meter.");
                pos.Y += 30;
            }
            ImGui.End();
            ImGui.Render();
        });
    }

    private static void TestPrismMeters()
    {
        InContext(() =>
        {
            foreach (var quality in new[] { 0, 1, 2, 3 })
            {
                var palette = PrismBarPalette.Parse($"5266CD|0898FF|{quality}")!.Value;
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(new Vector2(20f, 20f));
                ImGui.SetNextWindowSize(new Vector2(440f, 520f));
                ImGui.Begin("Prism bars", ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoSavedSettings);
                var draw = ImGui.GetWindowDrawList();
                var min = ImGui.GetCursorScreenPos();
                foreach (var fraction in new[] { 0f, .01f, .45f, .97f, 1f })
                {
                    var before = draw.VtxBuffer.Size;
                    var boundary = min.X + fraction * 320f;
                    PrismMeter.Draw(draw, min, min + new Vector2(320, 20), palette,
                        ShieldBarPolicy.Calculate(fraction, 0), palette.Xp, Vector4.Zero, .92f);
                    Check(draw.VtxBuffer.Size > before, "Missing Prism meter.");
                    if (fraction > 0 && fraction < 1)
                    {
                        var clipped = false;
                        for (var i = 0; i < draw.CmdBuffer.Size; i++)
                            if (Math.Abs(draw.CmdBuffer[i].ClipRect.Z - boundary) < .01f)
                                clipped = true;
                        Check(clipped, "Prism changed the fractional span.");
                    }
                    min.Y += 30f;
                    PrismMeter.Draw(draw, min, min + new Vector2(320, 8), palette,
                        ShieldBarPolicy.Calculate(fraction, .28f), palette.Hp, palette.Mp, .45f);
                    min.Y += 20f;
                }
                ImGui.End();
                ImGui.Render();
            }
        });
    }

    private static void TestArcRendering()
    {
        foreach (var width in new[] { 180f, 320f, 640f })
        foreach (var scale in new[] { 0.65f, 1f, 1.75f })
        foreach (var orientation in new[] { ArcOrientation.Left, ArcOrientation.Right })
        InContext(() =>
        {
            var renderer = new ArcHudRenderer();
            var module = new PlayerModuleConfiguration
            {
                BarStyle = HudBarStyle.Arc, Width = width, ArcOrientation = orientation,
                ArcHeight = 240f, BarHeight = 34f,
            };
            var savedModule = JsonSerializer.Serialize(module);
            for (var frame = 0; frame < 4; frame++)
            {
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(new Vector2(40f, 40f));
                ImGui.SetNextWindowSize(new Vector2(width, 1200f * scale));
                ImGui.Begin("Arc rendering test", ImGuiWindowFlags.NoSavedSettings);
                ImGui.SetWindowFontScale(scale);
                var start = ImGui.GetCursorScreenPos();
                renderer.Draw(module, HudModuleKind.Player, scale, 0.8f,
                    frame == 0 ? 0f : frame == 1 ? 0.75f : 1f, 0.3f, 0.6f, true,
                    new ArcReadout("A long combatant name for wrapping", "Lv.100",
                        "120,000", "8,000 / 10,000", "Shield 30%", "10.0y", "80.0%", "80.0%", "150,000"),
                    new Vector4(0.2f, 0.8f, 0.3f, 1f), new Vector4(0.2f, 0.4f, 1f, 1f),
                    new Vector4(0.2f, 0.6f, 1f, 1f),
                    frame == 1 ? PrismBarPalette.Parse("5266CD|0898FF|1") : null,
                    frame == 2 ? PrismBarPalette.Parse("22282D|23CC99|3") : null,
                    frame == 3 ? TestFinish : null);
                Check(savedModule == JsonSerializer.Serialize(module), "A shared finish mutated the saved HUD layout.");
                Check(ImGui.GetCursorScreenPos().Y >= start.Y + 240f * scale,
                    "Arc rendering did not reserve its full height.");
                Check(renderer.HeaderBounds.Visible, "Integrated name/level header disappeared.");
                Check(renderer.HpMaximumBounds.Visible && renderer.HpMaximumBounds.Maximum.Y < renderer.HpTextBounds.Minimum.Y,
                    "Total HP must be above current HP.");
                Check(renderer.HeaderBounds.Maximum.Y <= renderer.HpTextBounds.Minimum.Y,
                    "Header overlaps the HP readout.");
                var centre = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X * 0.5f;
                Check(orientation == ArcOrientation.Left
                    ? renderer.HpTextBounds.Maximum.X < centre && renderer.HpPercentageBounds.Minimum.X > centre
                    : renderer.HpPercentageBounds.Maximum.X < centre && renderer.HpTextBounds.Minimum.X > centre,
                    "Outer side values and inner side percentage are not mirrored correctly.");
                Check(renderer.HpTextBounds.Maximum.Y < renderer.MpTextBounds.Minimum.Y,
                    "HP and MP readouts overlap.");
                var rightEdge = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X - ImGui.GetStyle().WindowPadding.X;
                Check(renderer.HpTextBounds.Maximum.X <= rightEdge + 1f
                    && renderer.MpTextBounds.Maximum.X <= rightEdge + 1f, "Resource readout overflows the module.");
                if (frame > 0)
                {
                    var sharedText = new Vector4(1f, 238f / 255f, 238f / 255f, .8f);
                    var hp = frame == 3 ? sharedText : new Vector4(0.2f, 0.8f, 0.3f, 0.8f);
                    var mp = frame == 3 ? sharedText : new Vector4(0.2f, 0.4f, 1f, 0.8f);
                    AssertTextColour(renderer.HpTextBounds, hp);
                    AssertTextColour(renderer.HpPercentageBounds, hp);
                    AssertTextColour(renderer.MpTextBounds, mp);
                    AssertTextColour(renderer.MpPercentageBounds, mp);
                    var fringe = false;
                    var band = renderer.GetHitBand(12);
                    var vertices = ImGui.GetWindowDrawList().VtxBuffer;
                    for (var i = 0; i < vertices.Size; i++)
                        if ((vertices[i].Col >> 24) == 0 && band.Contains(vertices[i].Pos)) fringe = true;
                    Check(fringe, "Smooth tube edge has no transparent antialiasing fringe.");
                }
                ImGui.End();
                ImGui.Render();
                if (frame > 0) Check(ImGui.GetDrawData().TotalVtxCount > 0, "Arc paths produced no render data.");
            }
        });
    }

    private static void TestArcResourceText()
    {
        foreach (var kind in new[] { HudModuleKind.Player, HudModuleKind.Target })
        {
            var heights = new Dictionary<float, float>();
            Vector2? bandSize = null;
            foreach (var textScale in new[] { 0.5f, 1f, 2f })
            InContext(() =>
            {
                const float scale = 1.25f;
                var renderer = new ArcHudRenderer();
                var module = new PlayerModuleConfiguration
                { BarStyle = HudBarStyle.Arc, ArcHeight = 300f, BarHeight = 20f, ArcTextScale = textScale };
                for (var frame = 0; frame < 3; frame++)
                {
                    ImGui.NewFrame(); ImGui.SetNextWindowPos(new Vector2(40f, 40f));
                    ImGui.SetNextWindowSize(new Vector2(640f, 1200f));
                    ImGui.Begin("Arc resource text", ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoInputs);
                    ImGui.SetWindowFontScale(scale);
                    var baseFontSize = ImGui.GetFontSize();
                    var start = ImGui.GetCursorScreenPos();
                    var readout = new ArcReadout("Combatant", "Lv.100", "120,000", "8,000 / 10,000",
                        "", "", "80.0%", "80.0%", frame == 2 ? "" : "150,000");
                    renderer.Draw(module, kind, scale, 0.8f, 0.8f, 0f, 0.8f, true, readout,
                        new Vector4(0.2f, 0.8f, 0.3f, 1f), new Vector4(0.2f, 0.4f, 1f, 1f), Vector4.One);
                    Check(Math.Abs(ImGui.GetFontSize() - baseFontSize) < 0.01f, "Resource scale leaked into other text.");
                    Check(module.ArcHeight == 300f && module.BarHeight == 20f, "Text scaling changed bar dimensions.");
                    Check(renderer.HpTextBounds.Minimum.Y >= start.Y + module.ArcHeight * scale * 0.65f,
                        "Current HP remains too high on the arc.");
                    Check(Math.Abs(renderer.HpTextBounds.Minimum.Y - renderer.HpPercentageBounds.Minimum.Y) < 1f,
                        "Lower HP percentage no longer aligns with current HP.");
                    Check(renderer.HpTextBounds.Maximum.Y < renderer.MpTextBounds.Minimum.Y, "Lower resource rows overlap.");
                    var centre = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X * 0.5f;
                    Check(kind == HudModuleKind.Player
                        ? renderer.HpTextBounds.Maximum.X < centre && renderer.HpPercentageBounds.Minimum.X > centre
                        : renderer.HpTextBounds.Minimum.X > centre && renderer.HpPercentageBounds.Maximum.X < centre,
                        "Default Player/Target side mirroring changed.");
                    if (frame == 2) Check(!renderer.HpMaximumBounds.Visible, "Disabled total HP retained its old readout.");
                    else
                    {
                        Check(renderer.HpMaximumBounds.Visible && renderer.HpMaximumBounds.Maximum.Y < renderer.HpTextBounds.Minimum.Y,
                            "Total HP is not on the upper side.");
                        Check(kind == HudModuleKind.Player ? renderer.HpMaximumBounds.Maximum.X < centre
                            : renderer.HpMaximumBounds.Minimum.X > centre, "Total HP is not on the outer side.");
                    }
                    if (frame == 1)
                    {
                        heights[textScale] = renderer.HpTextBounds.Maximum.Y - renderer.HpTextBounds.Minimum.Y;
                        var band = renderer.GetHitBand(12); var currentBand = band.Maximum - band.Minimum;
                        if (bandSize is { } previous) Check(Vector2.Distance(previous, currentBand) < 0.01f,
                            "Text scaling changed the visible track hit region.");
                        bandSize = currentBand;
                        AssertTextColour(renderer.HpMaximumBounds, new Vector4(0.2f, 0.8f, 0.3f, 0.8f));
                    }
                    ImGui.End(); ImGui.Render();
                }
            });
            Check(heights[2f] > heights[0.5f] * 2f, "Independent resource text scale has no effect.");
        }
    }

    private static void TestArcInputs()
    {
        foreach (var side in new[] { ArcOrientation.Left, ArcOrientation.Right })
        InContext(() =>
        {
            var renderer = new ArcHudRenderer();
            var module = new PlayerModuleConfiguration { BarStyle = HudBarStyle.Arc, ArcOrientation = side };
            var io = ImGui.GetIO();
            var leftClicks = 0;
            var rightClicks = 0;
            var fullRectangle = false;
            var nativeUi = new NativeUiOcclusionMask();
            var mp = true;
            for (var i = 0; i < 4; i++) Frame(new Vector2(-100f, -100f));
            var hpBand = renderer.GetHitBand(12);
            var hpPoint = (hpBand.Minimum + hpBand.Maximum) * 0.5f;
            Settle(hpPoint);
            Check(io.WantCaptureMouse, "Visible HP bar is not interactive.");
            io.AddMouseButtonEvent(0, true); Frame(hpPoint);
            io.AddMouseButtonEvent(0, false); Frame(hpPoint);
            Check(leftClicks == 1, "Visible HP bar did not deliver exactly one left click.");
            io.AddMouseButtonEvent(1, true); Frame(hpPoint);
            io.AddMouseButtonEvent(1, false); Frame(hpPoint);
            Check(rightClicks == 1, "Visible HP bar did not deliver exactly one right click.");
            nativeUi.Add(ScreenRectangle.FromPositionSize(hpPoint - new Vector2(12f), new Vector2(24f)));
            Settle(hpPoint);
            Check(!io.WantCaptureMouse, "Native window over HP band still captures actor input.");
            io.AddMouseButtonEvent(0, true); Frame(hpPoint);
            io.AddMouseButtonEvent(0, false); Frame(hpPoint);
            Check(leftClicks == 1, "Occluded HP band still targets actor.");
            nativeUi.Clear(); Settle(hpPoint);
            Check(io.WantCaptureMouse, "Closing native window did not restore HP band input.");
            var mpBand = renderer.GetHitBand(ArcHitRegions.BandsPerTrack + 12);
            var mpPoint = (mpBand.Minimum + mpBand.Maximum) * 0.5f;
            Settle(mpPoint); Check(io.WantCaptureMouse, "Visible MP bar is not interactive.");
            mp = false; Settle(mpPoint);
            Check(!io.WantCaptureMouse, "Hidden MP bar retained an input region.");
            var empty = side == ArcOrientation.Left ? new Vector2(310f, 120f) : new Vector2(50f, 120f);
            Settle(empty); Check(!io.WantCaptureMouse, "Empty module interior blocks world mouse input.");
            var footer = (renderer.HpTextBounds.Minimum + renderer.HpTextBounds.Maximum) * 0.5f;
            Settle(footer); Check(!io.WantCaptureMouse, "Resource text blocks world mouse input.");
            var percentage = (renderer.HpPercentageBounds.Minimum + renderer.HpPercentageBounds.Maximum) * 0.5f;
            Settle(percentage); Check(!io.WantCaptureMouse, "Percentage blocks world mouse input.");
            fullRectangle = true; Settle(empty);
            Check(io.WantCaptureMouse, "Full rectangle selection for Standard/edit regions changed.");

            void Settle(Vector2 point) { for (var i = 0; i < 4; i++) Frame(point); }
            void Frame(Vector2 mouse)
            {
                io.AddMousePosEvent(mouse.X, mouse.Y);
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(new Vector2(40f, 40f));
                ImGui.SetNextWindowSize(new Vector2(320f, 600f));
                ImGui.Begin("Arc input visual", ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoDecoration
                    | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground);
                renderer.Draw(module, HudModuleKind.Player, 1f, 1f, 0.8f, 0.2f, 0.5f, mp,
                    new ArcReadout("Player", "Lv.100", "58,500 / 58,500", mp ? "10,000 / 10,000" : "", "", "", "100.0%"),
                    Vector4.One, Vector4.One, Vector4.One);
                ImGui.End();
                var count = fullRectangle ? 1 : renderer.HitBandCount;
                for (var i = 0; i < count; i++)
                {
                    var band = fullRectangle ? new ArcHitBand(new Vector2(40f, 40f), new Vector2(360f, 640f))
                        : renderer.GetHitBand(i);
                    var clicked = ActorInputRegionRenderer.Draw("Arc input band " + i, band.Minimum, band.Maximum, true, false, nativeUi);
                    if (clicked.Left) leftClicks++;
                    if (clicked.Right) rightClicks++;
                }
                ImGui.Render();
            }
        });
    }

    private static void TestGoalPins()
    {
        var settings = SentinelHUD.Configuration.CreateNew();
        int calls = 0;
        string payload = "Big Fish  11/12  +2 today";
        var pins = new GoalReadout(() => { calls++; return payload; });
        Check(pins.Sample(settings.ShowGoalPins, 100) == "" && calls == 0, "Readout should start off");
        Check(pins.Sample(true, 110) == payload && pins.Sample(true, 999) == payload && calls == 1, "Sample should be cached");
        Check(pins.Sample(false, 1000) == "", "Disabling must clear the cache");
        payload = "invalid\nextra\nlines";
        Check(pins.Sample(true, 1100) == "", "Refuse more than two lines");
        payload = new string('x', 161);
        Check(pins.Sample(true, 2200) == "", "Refuse oversized summaries");
        Check(new GoalReadout(() => throw new InvalidOperationException()).Sample(true, 1) == "", "Provider failure must be isolated");
        InContext(() =>
        {
            settings.ShowGoalPins = true;
            payload = "Big Fish  11/12  +2 today\nHunts  88/99  +3 today";
            ImGui.NewFrame();
            var bg = ImGui.GetBackgroundDrawList();
            var before = bg.IdxBuffer.Size;
            pins.Draw(settings, false, true);
            Check(bg.IdxBuffer.Size == before, "Hidden HUD should remain clear");
            pins.Draw(settings, true, true);
            Check(bg.IdxBuffer.Size > before, "Visible pins should add clipped background graphics");
            ImGui.Render();
        });
    }

    private static void TestCurrencyLayouts()
    {
        foreach (var width in new[] { 64f, 120f, 180f, 480f, 640f })
        foreach (var scale in new[] { 0.75f, 1.5f })
        foreach (var full in new[] { false, true })
        foreach (var orientation in new[] { CurrencyOrientation.Horizontal, CurrencyOrientation.Vertical })
        foreach (var alignment in new[] { CurrencyAlignment.Left, CurrencyAlignment.Right })
        foreach (var showIcons in new[] { false, true })
        InContext(() =>
        {
            var renderer = new CurrencyTrackerRenderer(null);
            var config = HudConfigurationDefaults.CreateCurrencyTracker();
            config.Enabled = true; config.ShowNames = full; config.Orientation = orientation;
            config.Alignment = alignment; config.ShowIcons = showIcons;
            CurrencyBalance[] balances =
            [
                new(new CurrencyDefinition(1, "Gil", 0, null, false), 123456789, null),
                new(new CurrencyDefinition(90001, "Allagan Tomestone of Mnemonics", 0, 2000, true), 1989, 2000),
                new(new CurrencyDefinition(90002, "Bicolor Gemstones", 0, 1500, false), 782, 1500),
                new(new CurrencyDefinition(90003, "Wolf Marks", 0, 20000, false), 7825, 20000),
            ];
            for (var frame = 0; frame < 3; frame++)
            {
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(new Vector2(40f, 40f));
                ImGui.SetNextWindowSize(new Vector2(width, 2000f));
                ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
                ImGui.Begin("Currency layout", ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoInputs);
                ImGui.SetWindowFontScale(scale);
                var startVertex = ImGui.GetWindowDrawList().VtxBuffer.Size;
                renderer.Draw(config, balances, scale, 0.8f, false);
                Check(renderer.EntryCount == 4, "Selected currencies disappeared.");
                Check(renderer.RowCount is >= 1 and <= 4, "Unexpected currency row count.");
                if (orientation == CurrencyOrientation.Vertical) Check(renderer.RowCount == 4, "Vertical orientation did not stack entries.");
                var edge = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X - ImGui.GetStyle().WindowPadding.X;
                Check(ImGui.GetItemRectMax().X <= edge + 1f, "Currency entries overflow the module width.");
                var vertices = ImGui.GetWindowDrawList().VtxBuffer;
                var lastX = float.MinValue;
                for (var vertex = startVertex; vertex < vertices.Size; vertex++)
                {
                    lastX = Math.Max(lastX, vertices[vertex].Pos.X);
                    Check(vertices[vertex].Pos.X <= edge + 2f, "Currency glyphs extend past the right edge.");
                }
                // Narrow forced wrapping can leave a partial character's advance unused.
                // Check glyph flush where every full entry fits on one line.
                if (alignment == CurrencyAlignment.Right && width >= 640f)
                    Check(lastX >= edge - 4f * scale, $"Right alignment leaves an unused gutter: width={width}, scale={scale}, full={full}, orientation={orientation}, icons={showIcons}, last={lastX}, edge={edge}, frame={frame}.");
                ImGui.End(); ImGui.PopStyleVar(); ImGui.Render();
            }
        });
    }

    private static void AssertTextColour(ArcTextBounds bounds, Vector4 expected)
    {
        var colour = ImGui.ColorConvertFloat4ToU32(expected);
        var vertices = ImGui.GetWindowDrawList().VtxBuffer;
        var count = 0;
        for (var i = 0; i < vertices.Size; i++)
        {
            var vertex = vertices[i];
            if (vertex.Col == colour && vertex.Pos.X >= bounds.Minimum.X && vertex.Pos.X <= bounds.Maximum.X
                && vertex.Pos.Y >= bounds.Minimum.Y && vertex.Pos.Y <= bounds.Maximum.Y) count++;
        }
        Check(count >= 4, "Resource glyph vertices do not use the expected resource colour/opacity.");
    }

    private static unsafe void TestGeometry()
    {
        foreach (var scale in new[] { 1f, 1.25f, 1.5f })
        foreach (var size in new[] { new Vector2(720f, 560f), new Vector2(920f, 720f), new Vector2(1440f, 900f) })
            InContext(() =>
            {
                using var window = new Fixture(size, scale);
                window.Settle();
                var native = FindWindow(window.WindowName);
                var before = native.Pos;
                window.ToggleMinimize();
                window.Settle();
                Check(native.Size == new Vector2(size.X, SentinelModernAppLayoutOptions.Compact.HeaderHeight) * scale, "Minimized size does not match the Core header.");
                Check(native.Pos == before && !native.Collapsed, "Minimize moved or natively collapsed the window.");
                Check(SentinelModernWindowChrome.HasSingleCustomHeader(native.Flags), "Minimize lost the Core custom chrome.");
                var header = FindWindow(window.WindowName, "##Modern2Header");
                Check(header.Size.Y == SentinelModernAppLayoutOptions.Compact.HeaderHeight * scale && !header.ScrollbarX && !header.ScrollbarY, "Header clipped or acquired scrollbars.");
                var calls = window.BodyCalls;
                window.Settle();
                Check(window.BodyCalls == calls && window.HeaderCalls > 0, "Settings rendered while minimized, or header disappeared.");
                window.ToggleMinimize();
                window.Settle();
                Check(native.Size == size * scale && native.Pos == before, "Restore lost expanded geometry.");
                Check(window.Size is null, "One-shot size request was left active.");
            });
    }

    private static unsafe void TestPointerControls() => InContext(() =>
    {
        using var window = new Fixture(new Vector2(1120f, 860f));
        window.Settle();
        for (var cycle = 0; cycle < 5; cycle++)
        {
            Click(window, window.MinimizePoint());
            window.Settle();
            Check(window.State.IsMinimized, "Core minimize did not activate.");
            Click(window, window.MinimizePoint());
            window.Settle();
            Check(!window.State.IsMinimized && FindWindow(window.WindowName).Size == new Vector2(1120f, 860f), "Core Expand did not restore.");
        }
        Click(window, window.MinimizePoint());
        window.Settle();
        var header = FindWindow(window.WindowName, "##Modern2Header");
        Click(window, header.Pos + new Vector2(header.Size.X - 29f, header.Size.Y / 2f));
        Check(!window.IsOpen, "Core close did not work while minimized.");
    });

    private static unsafe void TestNavigation(ImGuiKey key) => InContext(() =>
    {
        using var window = new Fixture(new Vector2(920f, 720f));
        window.Settle();
        Click(window, window.MinimizePoint());
        window.Settle();
        Check(window.LastCollapseId != 0, "Core collapse button ID was not captured.");
        ImGui.GetIO().AddMousePosEvent(-100f, -100f);
        window.Frame();
        var context = ImGui.GetCurrentContext();
        context.NavWindow = FindWindow(window.WindowName, "##Modern2Header");
        context.NavId = window.LastCollapseId;
        context.NavDisableHighlight = false;
        context.NavDisableMouseHover = true;
        window.Frame();
        ImGui.GetIO().AddKeyEvent(key, true);
        window.Frame();
        ImGui.GetIO().AddKeyEvent(key, false);
        window.Settle();
        Check(!window.State.IsMinimized && FindWindow(window.WindowName).Size == new Vector2(920f, 720f), "Navigation did not restore the window.");
    });

    private static unsafe void TestReload() => InContext(() =>
    {
        using var original = new Fixture(new Vector2(1120f, 860f), 1.25f);
        original.Settle();
        original.ToggleMinimize();
        original.Settle();
        var saved = new ModernWindowConfiguration();
        original.State.SaveTo(saved);
        var reloaded = JsonSerializer.Deserialize<ModernWindowConfiguration>(JsonSerializer.Serialize(saved))!;
        using var restored = new Fixture(new Vector2(920f, 720f), 1.25f, reloaded);
        restored.Settle();
        var native = FindWindow(restored.WindowName);
        Check(native.Size == new Vector2(1120f, SentinelModernAppLayoutOptions.Compact.HeaderHeight) * 1.25f && native.Pos == Position, "Reload lost minimized placement.");
        restored.State.Expand(); // Same state operation used by /shud and Open Config.
        restored.Settle();
        Check(native.Size == new Vector2(1120f, 860f) * 1.25f, "Reopening restored the header size instead of the expanded size.");
    });

    private static unsafe void TestDragging() => InContext(() =>
    {
        using var window = new Fixture(new Vector2(1120f, 860f));
        window.Settle();
        window.ToggleMinimize();
        window.Settle();
        var header = FindWindow(window.WindowName, "##Modern2Header");
        var start = header.Pos + new Vector2(650f, header.Size.Y / 2f);
        var io = ImGui.GetIO();
        io.AddMousePosEvent(start.X, start.Y);
        window.Frame();
        io.AddMouseButtonEvent(0, true);
        window.Frame();
        io.AddMousePosEvent(start.X + 40f, start.Y + 25f);
        window.Frame();
        io.AddMouseButtonEvent(0, false);
        window.Settle();
        var moved = FindWindow(window.WindowName).Pos;
        Check(moved == Position + new Vector2(40f, 25f), "The minimized Core header did not drag.");
        window.ToggleMinimize();
        window.Settle();
        Check(FindWindow(window.WindowName).Pos == moved && FindWindow(window.WindowName).Size == new Vector2(1120f, 860f), "Restore lost dragged placement or expanded size.");
    });

    private static unsafe void TestClassic() => InContext(() =>
    {
        using var window = new Fixture(new Vector2(920f, 720f));
        window.Modern = false;
        window.Settle();
        ImGui.SetWindowCollapsed(window.WindowName, true);
        window.Frame();
        Check(FindWindow(window.WindowName).Collapsed, "Classic native collapse was disabled.");
        window.State.Expand();
        window.Settle();
        Check(!FindWindow(window.WindowName).Collapsed, "Classic Open Config did not expand.");
        window.Modern = true;
        window.Settle();
        window.ToggleMinimize();
        window.Settle();
        window.Modern = false;
        window.Settle();
        var native = FindWindow(window.WindowName);
        Check(native.Size == new Vector2(920f, 720f) && (native.Flags & ImGuiWindowFlags.NoTitleBar) == 0,
            "Switching to Classic retained the minimized height or custom chrome.");
    });

    private static void Click(Fixture window, Vector2 point)
    {
        var io = ImGui.GetIO();
        io.AddMousePosEvent(point.X, point.Y);
        window.Frame();
        io.AddMouseButtonEvent(0, true);
        window.Frame();
        io.AddMouseButtonEvent(0, false);
        window.Frame();
    }

    private sealed class Fixture : Window, IDisposable
    {
        private readonly SentinelModernStyleScope style = new();
        private readonly SentinelModernAppShellState shell = new();
        private readonly float scale;
        public SentinelHudModernWindowState State { get; }
        public bool Modern { get; set; } = true;
        public int BodyCalls { get; private set; }
        public int HeaderCalls { get; private set; }
        public uint LastCollapseId { get; private set; }

        public Fixture(Vector2 size, float scale = 1f, ModernWindowConfiguration? saved = null) : base("HUD chrome test##HUD")
        {
            this.scale = scale;
            ImGui.GetIO().FontGlobalScale = scale;
            State = new SentinelHudModernWindowState(saved, SentinelModernAppLayoutOptions.Default.HeaderHeight);
            Size = size;
            SizeCondition = ImGuiCond.FirstUseEver;
            IsOpen = true;
        }

        public override void PreDraw()
        {
            if (!Modern && State.IsMinimized) State.Expand();
            ModernWindowPresentation.Prepare(this, State, Modern, ImGuiWindowFlags.None, new Vector2(720f, 560f));
            if (Modern) style.PushAppShell(scale);
        }

        public override void Draw()
        {
            if (!Modern) { ImGui.TextUnformatted("Classic"); return; }
            ModernWindowPresentation.DrawShell(new SentinelModernAppShellOptions("Test", "Sentinel HUD", "General")
            {
                Scale = scale, ReducedMotion = true, EnableWindowDragging = true,
                ContextLabel = "General", DrawPluginIcon = _ => HeaderCalls++,
                RequestCollapse = ToggleMinimize, RequestClose = () => IsOpen = false,
                Status = new SentinelModernStatusPillOptions("HUD LOCKED", SentinelModernPillTone.Ready),
            }, State, shell, [new SentinelModernNavItem("General", "G", "General")],
                _ => { }, () => BodyCalls++, () => BodyCalls++, () => BodyCalls++);
        }

        public void Frame()
        {
            ImGui.NewFrame();
            if (IsOpen)
            {
                PreDraw();
                try
                {
                    // Match Dalamud WindowHost's public property application order and scaling.
                    ImGui.SetNextWindowPos(Program.Position, ImGuiCond.FirstUseEver);
                    if (Size is { } size) ImGui.SetNextWindowSize(size * scale, SizeCondition);
                    if (Collapsed is { } collapsed) ImGui.SetNextWindowCollapsed(collapsed, CollapsedCondition);
                    if (SizeConstraints is { } constraints)
                        ImGui.SetNextWindowSizeConstraints(constraints.MinimumSize * scale, constraints.MaximumSize * scale);
                    var open = IsOpen;
                    if (ImGui.Begin(WindowName, ref open, Flags)) Draw();
                    ImGui.End();
                    IsOpen &= open;
                }
                finally { style.Pop(); }
            }
            ImGui.Render();
        }

        public void Settle() { for (var index = 0; index < 3; index++) Frame(); }

        public unsafe void ToggleMinimize()
        {
            LastCollapseId = ImGui.GetCurrentContext().LastItemData.ID;
            if (State.IsMinimized) State.Expand();
            else State.Minimize(SentinelModernAppLayoutOptions.Default.HeaderHeight);
        }

        public unsafe Vector2 MinimizePoint()
        {
            var header = FindWindow(WindowName, "##Modern2Header");
            return header.Pos + new Vector2(header.Size.X - 65f * scale, header.Size.Y / 2f);
        }

        public void Dispose() => style.Dispose();
    }
}
