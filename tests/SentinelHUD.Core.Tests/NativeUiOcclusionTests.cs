using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using SentinelHUD.Core;

internal static class NativeUiOcclusionTests
{
    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Native UI occlusion assertion failed"); }
    public static void Geometry()
    {
        var mask = new NativeUiOcclusionMask();
        var pieces = new List<ScreenRectangle>(); var scratch = new List<ScreenRectangle>();
        var source = new ScreenRectangle(10f, 10f, 110f, 110f);
        mask.Clip(source, pieces, scratch); Check(pieces.SequenceEqual(new[] { source }));
        mask.Add(new(40f, 40f, 70f, 80f)); mask.Clip(source, pieces, scratch);
        Check(pieces.Count == 4 && pieces.Sum(r => r.Width * r.Height) == 8800f);
        Check(!mask.FullyCovers(source) && mask.FullyCovers(new(51f, 42f, 64f, 70f)));
        Check(mask.Contains(new Vector2(50f, 50f)) && !mask.Contains(new Vector2(70f, 50f)));
        Check(!mask.Intersects(new(70f, 40f, 90f, 80f)));
        mask.Add(new(35f, 50f, 90f, 90f));
        mask.Add(new(float.NaN, 0f, 1f, 1f)); mask.Add(new(9f, 9f, 8f, 8f));
        Check(mask.Blockers.Count == 2);
        VerifyCoverage(mask, source, pieces, scratch);
        mask.Add(new(-10f, -10f, 200f, 200f)); mask.Clip(source, pieces, scratch);
        Check(mask.Blockers.Count == 1 && pieces.Count == 0);
        Check(mask.FullyCovers(source) && !mask.FullyCovers(default));
        mask.Clear(); mask.Add(new(10f, 10f, 60f, 110f)); mask.Add(new(61f, 10f, 110f, 110f));
        Check(!mask.FullyCovers(source));
        mask.Add(new(60f, 10f, 61f, 110f));
        Check(mask.FullyCovers(source));
        mask.Clear(); mask.Add(new(110f, 20f, 150f, 50f)); mask.Clip(source, pieces, scratch);
        Check(pieces.SequenceEqual(new[] { source }));
        var random = new Random(778);
        for (var trial = 0; trial < 60; trial++)
        {
            mask.Clear();
            for (var i = 0; i < 12; i++)
            {
                var x = random.Next(-20, 130); var y = random.Next(-20, 130);
                mask.Add(new(x, y, x + random.Next(1, 50), y + random.Next(1, 50)));
            }
            VerifyCoverage(mask, source, pieces, scratch);
        }
    }
    private static void VerifyCoverage(NativeUiOcclusionMask mask, ScreenRectangle source,
        List<ScreenRectangle> pieces, List<ScreenRectangle> scratch)
    {
        mask.Clip(source, pieces, scratch);
        Check(mask.FullyCovers(source) == (pieces.Count == 0));
        for (var i = 0; i < pieces.Count; i++)
        {
            Check(NativeUiOcclusionMask.Valid(pieces[i]) && !mask.Intersects(pieces[i]));
            for (var j = i + 1; j < pieces.Count; j++) Check(!pieces[i].Intersects(pieces[j]));
        }
        for (var x = 10.5f; x < 110f; x += 3f)
        for (var y = 10.5f; y < 110f; y += 3f)
        {
            var n = pieces.Count(r => x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom);
            Check(n == (mask.Contains(new(x, y)) ? 0 : 1));
        }
    }
    public static void Windows()
    {
        foreach (var name in new[] { "InventoryBuddy", "Inventory", "Character", "Achievement", "AreaMap", "ContentsFinder", "Currency", "Journal", "NewNativeWindow" })
            Check(NativeUiWindowPolicy.IsWindow(name, true, false));
        foreach (var name in new[] { "ContextMenu", "ContextSub", "SelectString", "ItemDetail", "ActionDetail" })
            Check(NativeUiWindowPolicy.IsWindow(name, false, false));
        foreach (var name in new[] { "_ParameterWidget", "_TargetInfo", "_ActionBar", "ChatLogPanel_0", "NamePlate", "FlyText", "ScreenLog", "" })
            Check(!NativeUiWindowPolicy.IsWindow(name, true, true));
        Check(!NativeUiWindowPolicy.IsWindow("ActorInWorld", false, false));
        Check(!NativeUiWindowPolicy.IsWindow("InvisibleInputHelper", false, true));
        foreach (var helper in new[] { "FadeMiddleBack", "FadeFront", "ScreenInfo_Countdown", "ScreenLogLarge", "ScreenFilter" })
            Check(!NativeUiWindowPolicy.IsWindow(helper, true, true));
    }

    public static void BoundsEvidence()
    {
        GaugePlacement();
        var viewport = new ScreenRectangle(0f, 0f, 2048f, 803f);
        var achievement = new ScreenRectangle(16f, 72f, 700f, 550f);
        Check(!Select(new("InvisibleInputHelper", false, null, viewport, viewport), out _, out _));
        Check(!Select(new("FadeMiddleBack", true, viewport, viewport, viewport), out _, out _));
        Check(!Select(new("ContextMenu", false, null, viewport, viewport), out _, out _));
        Check(NativeUiWindowPolicy.TryBounds(new("ContextMenu", false, null, viewport, viewport), viewport,
            out _, out _, out var rejection) == false && rejection == NativeUiBoundsRejection.UnsafeCanvasFallback);
        Check(Select(new("Achievement", true, achievement, viewport, viewport), out var selected, out var source));
        Check(selected == achievement && source == NativeUiBoundsSource.WindowFrame);
        Check(!Select(new("Achievement", true, viewport, viewport, viewport), out _, out _));
        Check(!Select(new("UnknownCanvasFrame", true, viewport, viewport, viewport), out _, out _));
        Check(Select(new("Achievement", true, viewport, achievement, viewport), out selected, out source));
        Check(selected == achievement && source == NativeUiBoundsSource.WindowCollision);
        var mask = new NativeUiOcclusionMask(); mask.Add(selected);
        Check(mask.Contains(new Vector2(560f, 500f)) && !mask.Contains(new Vector2(560f, 700f)));
        Check(Select(new("Achievement", false, null, viewport, achievement), out selected, out source));
        Check(selected == achievement && source == NativeUiBoundsSource.NamedPanelOrPopupRoot);
        Check(Select(new("NewNativeWindow", true, achievement, viewport, viewport), out selected, out source));
        Check(selected == achievement && source == NativeUiBoundsSource.WindowFrame);
        Check(Select(new("AreaMap", true, viewport, viewport, viewport), out selected, out source));
        Check(selected == viewport && source == NativeUiBoundsSource.WindowFrame); // Real full-screen panel stays valid.
        Check(!Select(new("UnknownAddon", false, null, achievement, achievement), out _, out _));
        Check(!Select(new("NewNativeWindow", true, new(-1000f, 0f, -800f, 400f), viewport, viewport), out _, out _));
        var popup = new ScreenRectangle(600f, 100f, 850f, 460f);
        Check(Select(new("ContextMenu", false, null, popup, viewport), out selected, out source) && selected == popup);
        Check(Select(new("ContextSub", false, null, null, popup), out selected, out source) && selected == popup);
        var wrapper = new ScreenRectangle(0f, 0f, 1750f, 803f);
        Check(Select(new("Achievement", true, wrapper, achievement, viewport, true), out selected, out source)
            && selected == achievement && source == NativeUiBoundsSource.WindowCollision);
        Check(Select(new("Achievement", true, wrapper, achievement, viewport), out selected, out source)
            && selected == wrapper && source == NativeUiBoundsSource.WindowFrame);
        Check(Select(new("Achievement", true, wrapper, new(20, 20, 550, 42), viewport, true), out selected, out source)
            && selected == wrapper && source == NativeUiBoundsSource.WindowFrame);
        Check(!NativeUiWindowPolicy.TryBounds(new("Character", true, achievement, null, null), default, out _, out _, out _));

        bool Select(NativeUiWindowEvidence evidence, out ScreenRectangle rectangle, out NativeUiBoundsSource selectedSource)
            => NativeUiWindowPolicy.TryBounds(evidence, viewport, out rectangle, out selectedSource, out _);
    }

    private static void GaugePlacement()
    {
        var origin = new Vector2(100f, 40f);
        var gauges = new NativeGaugeBounds();
        HudReplacements[] bits = [HudReplacements.Parameters, HudReplacements.Experience, HudReplacements.Casts];
        string[] names = ["_ParameterWidget", "_Exp", "_CastBar", "_TargetInfoCastBar", "_FocusTargetInfo", "CastBarEnemy"];
        foreach (var size in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(3440, 1440), new Vector2(5120, 1440) })
        foreach (var dpi in new[] { .8f, 1f, 1.25f, 1.5f, 2f })
        {
            var viewport = ScreenRectangle.FromPositionSize(origin, size);
            gauges.Clear();
            gauges.Add("_Exp", viewport, viewport);
            gauges.Add("_CastBar", new(-100, -100, -10, -10), viewport);
            gauges.Add("Inventory", new(200, 100, 400, 300), viewport);
            Check(gauges.Obstacles(HudReplacements.None).IsEmpty);
            for (var i = 0; i < names.Length; i++)
                gauges.Add(names[i], ScreenRectangle.FromPositionSize(new(150 + i * 60, 140), new Vector2(40,20) * dpi), viewport);
            for (var subset = 0; subset < 8; subset++)
            {
                var hidden = HudReplacements.Target | HudReplacements.Focus;
                for (var i = 0; i < bits.Length; i++) if ((subset & (1 << i)) != 0) hidden |= bits[i];
                var remaining = gauges.Obstacles(hidden);
                var index = 0;
                for (var i = 0; i < names.Length; i++)
                    if (i >= bits.Length || (hidden & bits[i]) == 0)
                        Check(remaining[index++].Left == 150 + i * 60);
                Check(remaining.Length == index);
            }
            var layout = new ModuleLayoutConfiguration { AnchorX = 1, AnchorY = 1 };
            var panel = new Vector2(320, 240) * dpi;
            var first = LayoutPolicy.ToPixelPosition(layout, origin, size, new(panel.X, float.NaN));
            Check(first.X == viewport.Right - panel.X);
            var settled = LayoutPolicy.ToPixelPosition(layout, origin, size, panel);
            Check(settled + panel == origin + size);
            Check(SharedHudPolicy.AvoidNative(origin + size * 2, panel, origin, size, []) == settled);
            Check(layout.AnchorX == 1 && layout.AnchorY == 1);
        }
        ScreenRectangle[] cross = [new(410, 40, 480, 640), new(100, 330, 900, 390)];
        var position = SharedHudPolicy.AvoidNative(new(390, 310), new(120, 80), origin, new(800, 600), cross);
        Check(!cross.Any(g => g.Intersects(ScreenRectangle.FromPositionSize(position, new(120, 80)))));
        Check(position.X >= origin.X && position.Y >= origin.Y && position.X + 120 <= 900 && position.Y + 80 <= 640);
    }
    public static void Persistence()
    {
        var config = HudConfigurationMigrator.Normalize(new HudConfigurationData());
        config.Version = 15; config.Player.BarStyle = HudBarStyle.Arc; config.Player.ArcTextScale = 1.4f;
        config.CurrencyTracker.Alignment = CurrencyAlignment.Right; config.TargetCast.Layout.AnchorY = 0.61f;
        config.EncounterAwareness.NativeColours.Enabled = true; config.EncounterAwareness.Palette.Enabled = true;
        var before = JsonSerializer.SerializeToNode(config)!.AsObject(); before.Remove("RespectNativeWindows");
        var next = HudConfigurationMigrator.Normalize(JsonSerializer.Deserialize<HudConfigurationData>(before.ToJsonString())!);
        Check(next.Version == HudConfigurationData.CurrentVersion && next.RespectNativeWindows);
        var after = JsonSerializer.SerializeToNode(next)!.AsObject();
        before.Remove("Version"); after.Remove("Version"); after.Remove("RespectNativeWindows");
        Check(JsonNode.DeepEquals(before, after));
        next.RespectNativeWindows = false;
        var saved = JsonSerializer.Serialize(next);
        var restored = HudConfigurationMigrator.Normalize(JsonSerializer.Deserialize<HudConfigurationData>(saved)!);
        Check(!restored.RespectNativeWindows && saved == JsonSerializer.Serialize(restored));
    }
}
